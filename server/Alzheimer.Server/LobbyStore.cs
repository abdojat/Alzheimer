using Alzheimer.Core;
using System.Security.Cryptography;
using System.Globalization;
using System.Text;

namespace Alzheimer.Server;

public sealed record LobbyPlayer(
    string PlayerId,
    string DisplayName,
    bool IsHost,
    bool IsConnected = true,
    int ConnectionGeneration = 0);
public sealed record LobbySnapshot(
    string Code,
    int DeckCount,
    int MaxPlayers,
    IReadOnlyList<LobbyPlayer> Players,
    string? LocalPlayerId = null,
    string? ReconnectToken = null,
    string? MatchId = null,
    bool IsPaused = false,
    DateTimeOffset? RecoveryDeadlineUtc = null,
    long UpdateSequence = 0);

internal sealed class Lobby
{
    public Queue<ChatLine> Chat { get; } = new();
    public required string Code { get; init; }
    public required RoomSettings Settings { get; init; }
    public List<RoomPlayer> Players { get; } = new();
    public required string HostPlayerId { get; set; }
    public SemaphoreSlim ActionGate { get; } = new(1, 1);
    public AlzheimerRoundEngine? Engine { get; set; }
    public Guid? MatchId { get; set; }
    public bool IsPaused { get; set; }
    public DateTimeOffset? PauseStartedUtc { get; set; }
    public DateTimeOffset? RecoveryDeadlineUtc { get; set; }
    public Queue<DateTimeOffset> ResumeAttempts { get; } = new();
    public HashSet<(string PlayerId, Guid CommandId)> ProcessedCommandIds { get; } = new();
    public long UpdateSequence { get; set; }

    public LobbySnapshot Snapshot(string? localPlayerId = null) => new(
        Code,
        Settings.DeckCount,
        Settings.MaxPlayers,
        Players.Select(p => new LobbyPlayer(
            p.PlayerId,
            p.DisplayName,
            p.PlayerId == HostPlayerId,
            p.IsConnected,
            p.ConnectionGeneration)).ToArray(),
        localPlayerId,
        null,
        MatchId?.ToString("N"),
        IsPaused,
        RecoveryDeadlineUtc,
        UpdateSequence);
}

internal sealed class RoomPlayer
{
    public required string? ConnectionId { get; set; }
    public required string PlayerId { get; init; }
    public required string DisplayName { get; init; }
    public bool IsConnected { get; set; } = true;
    public int ConnectionGeneration { get; set; }
    public byte[] ReconnectTokenHash { get; set; } = Array.Empty<byte>();
    public byte[] PreviousReconnectTokenHash { get; set; } = Array.Empty<byte>();
    public DateTimeOffset ReconnectTokenExpiresUtc { get; set; }
    public DateTimeOffset PreviousReconnectTokenExpiresUtc { get; set; }
    public DateTimeOffset? DisconnectedUtc { get; set; }
}
internal sealed record LeaveRoomResult(
    string Code,
    LobbySnapshot? Snapshot,
    IReadOnlyList<string> ConnectionIdsToRemove);

internal sealed record DisconnectResult(
    string Code,
    LobbySnapshot? Snapshot,
    IReadOnlyList<string> ConnectionIdsToRemove,
    bool ActiveMatchPreserved);

internal sealed record RecoveryTimeoutResult(
    string Code,
    IReadOnlyList<string> ConnectionIdsToRemove);

public sealed partial class LobbyStore
{
    private readonly IGameClock _clock;
    private readonly Func<Random> _randomFactory;
    private readonly TimeSpan _recoveryGrace;
    private readonly object _sync = new();
    private readonly Dictionary<string, Lobby> _rooms = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Lobby> _roomsByConnection = new(StringComparer.Ordinal);

    public LobbyStore(IGameClock clock, Func<Random>? randomFactory = null, TimeSpan? recoveryGrace = null)
    {
        _clock = clock;
        _randomFactory = randomFactory ?? (() => new Random());
        _recoveryGrace = recoveryGrace is { } grace && grace > TimeSpan.Zero
            ? grace
            : TimeSpan.FromSeconds(90);
    }

    private static string NormalizeName(string name) =>
        !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 24
            ? name.Trim()
            : throw new ArgumentException("Player name must be 1–24 characters.");

    public LobbySnapshot Create(string connectionId, int deckCount, int maxPlayers, string playerName)
    {
        var settings = new RoomSettings(maxPlayers, deckCount);
        var name = NormalizeName(playerName);
        lock (_sync)
        {
            if (_roomsByConnection.ContainsKey(connectionId))
                throw new InvalidOperationException("Leave your current room first.");
            // Codes stay strings so a leading zero is never lost. Check collisions under the room lock.
            if (_rooms.Count >= 1_000_000)
                throw new InvalidOperationException("No room codes available. Try again later.");
            string code;
            do { code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture); }
            while (_rooms.ContainsKey(code));
            var playerId = Guid.NewGuid().ToString("N");
            var room = new Lobby { Code = code, Settings = settings, HostPlayerId = playerId };
            var reconnectToken = IssueReconnectToken(room, null, playerId, name, connectionId);
            room.Players.Add(reconnectToken.Player);
            _rooms.Add(code, room);
            _roomsByConnection.Add(connectionId, room);
            return room.Snapshot(playerId) with { ReconnectToken = reconnectToken.Token };
        }
    }

    public async Task<LobbySnapshot> JoinAsync(string connectionId, string code, string playerName, Guid? invitation = null)
    {
        var name = NormalizeName(playerName);
        var normalizedCode = (code ?? "").Trim();
        if (normalizedCode.Length != 6 || normalizedCode.Any(c => c < '0' || c > '9'))
            throw new KeyNotFoundException("Room not found.");
        Lobby room;
        lock (_sync)
        {
            if (_roomsByConnection.ContainsKey(connectionId))
                throw new InvalidOperationException("Leave your current room first.");
            if (!_rooms.TryGetValue(normalizedCode, out var foundRoom))
                throw new KeyNotFoundException("Room not found.");
            room = foundRoom;
        }

        await room.ActionGate.WaitAsync();
        try
        {
            lock (_sync)
            {
                if (!_rooms.TryGetValue(room.Code, out var currentRoom) || !ReferenceEquals(room, currentRoom))
                    throw new KeyNotFoundException("Room not found.");
                if (_roomsByConnection.ContainsKey(connectionId))
                    throw new InvalidOperationException("Leave your current room first.");
                if (room.Engine is not null)
                    throw new InvalidOperationException("Joining an active match is not supported.");
                if (room.Players.Count >= room.Settings.MaxPlayers)
                    throw new InvalidOperationException("Room is full.");
                if (invitation is Guid id)
                {
                    if (!_invites.TryGetValue(id, out var pending) || pending.Recipient != name
                        || pending.Code != room.Code || !IsOpen(pending))
                        throw new Microsoft.AspNetCore.SignalR.HubException("InviteExpired");
                    _invites.Remove(id);
                }
                var playerId = Guid.NewGuid().ToString("N");
                var reconnectToken = IssueReconnectToken(room, null, playerId, name, connectionId);
                room.Players.Add(reconnectToken.Player);
                _roomsByConnection.Add(connectionId, room);
                return room.Snapshot(playerId) with { ReconnectToken = reconnectToken.Token };
            }
        }
        finally
        {
            room.ActionGate.Release();
        }
    }

    internal async Task<(ReconnectSessionResponseV1 Response, GameStateUpdateBundle? Update)> ResumeSessionAsync(
        string connectionId,
        ReconnectSessionRequestV1 request)
    {
        if (request.ProtocolVersion != 1
            || string.IsNullOrWhiteSpace(request.RoomCode)
            || request.RoomCode.Length != 6
            || string.IsNullOrWhiteSpace(request.PlayerId)
            || string.IsNullOrWhiteSpace(request.ReconnectToken)
            || request.ReconnectToken.Length > 128)
        {
            return (new ReconnectSessionResponseV1(
                1, false, "InvalidReconnectRequest", null, null, null, null, null, null, null), null);
        }

        Lobby? room;
        lock (_sync)
            _rooms.TryGetValue(request.RoomCode, out room);
        if (room is null)
            return (new ReconnectSessionResponseV1(
                1, false, "SessionExpired", null, null, null, null, null, null, null), null);

        await room.ActionGate.WaitAsync();
        try
        {
            lock (_sync)
            {
                if (!_rooms.TryGetValue(request.RoomCode, out var currentRoom) || !ReferenceEquals(room, currentRoom))
                    return (new ReconnectSessionResponseV1(
                        1, false, "SessionExpired", null, null, null, null, null, null, null), null);
                if (room.Engine is null || room.MatchId is null)
                    return (new ReconnectSessionResponseV1(
                        1, false, "SessionExpired", null, null, null, null, null, null, null), null);
                if (_roomsByConnection.ContainsKey(connectionId))
                    return (new ReconnectSessionResponseV1(
                        1, false, "AlreadyInRoom", null, null, null, null, null, null, null), null);

                var now = _clock.UtcNow.ToUniversalTime();
                while (room.ResumeAttempts.Count > 0
                    && now - room.ResumeAttempts.Peek() > TimeSpan.FromMinutes(1))
                    room.ResumeAttempts.Dequeue();
                if (room.ResumeAttempts.Count >= 5)
                    return (new ReconnectSessionResponseV1(
                        1, false, "ReconnectRateLimited", null, null, null, null, null, null, null), null);
                room.ResumeAttempts.Enqueue(now);

                var player = room.Players.SingleOrDefault(candidate =>
                    string.Equals(candidate.PlayerId, request.PlayerId, StringComparison.Ordinal));
                if (player is null)
                    return (new ReconnectSessionResponseV1(
                        1, false, "InvalidReconnectCredential", null, null, null, null, null, null, null), null);
                if (player.IsConnected)
                    return (new ReconnectSessionResponseV1(
                        1, false, "AlreadyConnected", null, null, null, null, null, null, null), null);
                if (room.RecoveryDeadlineUtc is not { } recoveryDeadline || now >= recoveryDeadline)
                    return (new ReconnectSessionResponseV1(
                        1, false, "SessionExpired", null, null, null, null, null, null, null), null);

                var suppliedHash = HashToken(request.ReconnectToken);
                var currentValid = FixedTimeEquals(suppliedHash, player.ReconnectTokenHash)
                    && now < player.ReconnectTokenExpiresUtc;
                var previousValid = FixedTimeEquals(suppliedHash, player.PreviousReconnectTokenHash)
                    && now < player.PreviousReconnectTokenExpiresUtc;
                if (!currentValid && !previousValid)
                    return (new ReconnectSessionResponseV1(
                        1, false, "InvalidReconnectCredential", null, null, null, null, null, null, null), null);

                var oldConnectionId = player.ConnectionId;
                if (!string.IsNullOrEmpty(oldConnectionId))
                    _roomsByConnection.Remove(oldConnectionId);
                player.ConnectionId = connectionId;
                player.IsConnected = true;
                player.DisconnectedUtc = null;
                player.ConnectionGeneration++;

                var issued = CreateReconnectToken(player, now);

                if (room.Players.All(candidate => candidate.IsConnected))
                {
                    if (room.IsPaused)
                    {
                        if (room.PauseStartedUtc is { } pauseStarted)
                            room.Engine.ExtendActiveDeadlines(now - pauseStarted);
                    }
                    room.IsPaused = false;
                    room.PauseStartedUtc = null;
                    room.RecoveryDeadlineUtc = null;
                }

                _roomsByConnection[connectionId] = room;
                var update = CreateUpdate(room, Array.Empty<GameEvent>());
                var lobby = room.Snapshot(player.PlayerId);

                return (new ReconnectSessionResponseV1(
                        1,
                        true,
                        null,
                        issued.Token,
                        lobby,
                        update.PublicUpdate.View,
                        room.Engine.GetPlayerView(player.PlayerId),
                        room.MatchId?.ToString("N"),
                        room.UpdateSequence,
                        room.RecoveryDeadlineUtc),
                    update);
            }
        }
        finally
        {
            room.ActionGate.Release();
        }
    }

    internal async Task<LeaveRoomResult?> LeaveAsync(string connectionId)
    {
        Lobby? room;
        lock (_sync)
            _roomsByConnection.TryGetValue(connectionId, out room);
        if (room is null)
            return null;

        await room.ActionGate.WaitAsync();
        try
        {
            lock (_sync)
            {
                if (!_roomsByConnection.TryGetValue(connectionId, out var currentRoom)
                    || !ReferenceEquals(room, currentRoom))
                    return null;

                if (room.Engine is not null)
                {
                    var roomConnections = room.Players
                        .Where(player => !string.IsNullOrEmpty(player.ConnectionId))
                        .Select(player => player.ConnectionId!)
                        .ToArray();
                    foreach (var player in room.Players)
                        if (!string.IsNullOrEmpty(player.ConnectionId))
                            _roomsByConnection.Remove(player.ConnectionId);
                    _rooms.Remove(room.Code);
                    return new LeaveRoomResult(room.Code, null, roomConnections);
                }

                var leavingPlayer = room.Players.Single(player => player.ConnectionId == connectionId);
                room.Players.Remove(leavingPlayer);
                _roomsByConnection.Remove(connectionId);
                if (room.Players.Count == 0)
                {
                    _rooms.Remove(room.Code);
                    return new LeaveRoomResult(room.Code, null, new[] { connectionId });
                }
                if (room.HostPlayerId == leavingPlayer.PlayerId)
                    room.HostPlayerId = room.Players[0].PlayerId;
                return new LeaveRoomResult(room.Code, room.Snapshot(), new[] { connectionId });
            }
        }
        finally
        {
            room.ActionGate.Release();
        }
    }

    internal async Task<DisconnectResult?> HandleDisconnectAsync(string connectionId)
    {
        Lobby? room;
        lock (_sync)
            _roomsByConnection.TryGetValue(connectionId, out room);
        if (room is null)
            return null;

        await room.ActionGate.WaitAsync();
        try
        {
            lock (_sync)
            {
                if (!_roomsByConnection.TryGetValue(connectionId, out var currentRoom)
                    || !ReferenceEquals(room, currentRoom))
                    return null;

                var player = room.Players.SingleOrDefault(candidate => candidate.ConnectionId == connectionId);
                if (player is null)
                    return null;

                _roomsByConnection.Remove(connectionId);

                if (room.Engine is null)
                {
                    room.Players.Remove(player);
                    if (room.Players.Count == 0)
                    {
                        _rooms.Remove(room.Code);
                        return new DisconnectResult(room.Code, null, new[] { connectionId }, false);
                    }
                    if (room.HostPlayerId == player.PlayerId)
                        room.HostPlayerId = room.Players[0].PlayerId;
                    return new DisconnectResult(room.Code, room.Snapshot(), Array.Empty<string>(), false);
                }

                player.ConnectionId = null;
                player.IsConnected = false;
                player.DisconnectedUtc = _clock.UtcNow.ToUniversalTime();

                if (!room.IsPaused)
                {
                    room.IsPaused = true;
                    room.PauseStartedUtc = _clock.UtcNow.ToUniversalTime();
                    room.RecoveryDeadlineUtc = room.PauseStartedUtc.Value.Add(_recoveryGrace);
                }
                else
                {
                    room.RecoveryDeadlineUtc = room.PauseStartedUtc!.Value.Add(_recoveryGrace);
                }

                return new DisconnectResult(
                    room.Code,
                    room.Snapshot(),
                    new[] { connectionId },
                    true);
            }
        }
        finally
        {
            room.ActionGate.Release();
        }
    }

    internal async Task<(StartMatchResponseV1 Response, GameStateUpdateBundle? Update)> StartMatchAsync(string connectionId)
    {
        var (room, player) = FindMembership(connectionId);
        if (room is null || player is null)
            return (new StartMatchResponseV1(1, null, false, "NotInRoom", null, null), null);

        await room.ActionGate.WaitAsync();
        try
        {
            if (!IsCurrentMembership(room, connectionId))
                return (new StartMatchResponseV1(1, null, false, "NotInRoom", null, null), null);
            if (room.Engine is not null && !room.Engine.GetPublicView().MatchCompleted)
                return (new StartMatchResponseV1(1, room.UpdateSequence, false, "MatchAlreadyStarted", null, null), null);
            if (player.PlayerId != room.HostPlayerId)
                return (new StartMatchResponseV1(1, null, false, "HostOnly", null, null), null);
            if (room.Players.Count < 2)
                return (new StartMatchResponseV1(1, null, false, "AtLeastTwoPlayersRequired", null, null), null);

            room.Engine = AlzheimerRoundEngine.StartNewRound(
                room.Players.Select(member => new PlayerDefinition(member.PlayerId, member.DisplayName)).ToArray(),
                room.HostPlayerId,
                room.Settings,
                random: _randomFactory(),
                clock: _clock);
            room.MatchId = Guid.NewGuid();
            room.IsPaused = false;
            room.PauseStartedUtc = null;
            room.RecoveryDeadlineUtc = null;
            var update = CreateUpdate(room, Array.Empty<GameEvent>());
            var response = new StartMatchResponseV1(
                1,
                update.PublicUpdate.Sequence,
                true,
                null,
                update.PublicUpdate.View,
                room.Engine.GetPlayerView(player.PlayerId));
            return (response, update);
        }
        finally
        {
            room.ActionGate.Release();
        }
    }

    internal async Task<GameCommandOutcome> ExecuteCommandAsync(string connectionId, GameplayCommandV1? command)
    {
        var (room, player) = FindMembership(connectionId);
        if (room is null || player is null)
            return new GameCommandOutcome(
                new GameCommandResponseV1(1, null, command?.CommandId, false, "NotInRoom", Array.Empty<GameEvent>(), null, null),
                null);

        await room.ActionGate.WaitAsync();
        try
        {
            if (!IsCurrentMembership(room, connectionId))
                return new GameCommandOutcome(
                    new GameCommandResponseV1(1, null, command?.CommandId, false, "NotInRoom", Array.Empty<GameEvent>(), null, null),
                    null);
            if (room.Engine is null)
                return new GameCommandOutcome(
                    new GameCommandResponseV1(1, null, command?.CommandId, false, "MatchNotStarted", Array.Empty<GameEvent>(), null, null),
                    null);
            if (room.IsPaused)
                return new GameCommandOutcome(
                    new GameCommandResponseV1(
                        1,
                        room.UpdateSequence,
                        command?.CommandId,
                        false,
                        "MatchPaused",
                        Array.Empty<GameEvent>(),
                        room.Engine.GetPublicView(),
                        room.Engine.GetPlayerView(player.PlayerId)),
                    null);
            if (command is null)
                return CreateRejectedOutcome(room, player, null, "InvalidCommand");
            if (!GameplayCommandMapperV1.TryMap(command, out var action, out var validationError))
                return CreateRejectedOutcome(room, player, command.CommandId, validationError!);
            if (room.ProcessedCommandIds.Contains((player.PlayerId, command.CommandId)))
                return CreateRejectedOutcome(room, player, command.CommandId, "DuplicateCommand");

            var transition = room.Engine.ProcessAction(player.PlayerId, action);
            if (transition.Accepted || transition.Events.Count > 0)
                room.ProcessedCommandIds.Add((player.PlayerId, command.CommandId));
            var update = transition.Events.Count > 0
                ? CreateUpdate(room, transition.Events, transition.Accepted
                    ? new PresentationActionV1(command.Action, player.PlayerId, command.HandIndex,
                        command.TargetPlayerId, command.TargetHandIndex) : null)
                : null;
            var response = new GameCommandResponseV1(
                1,
                room.UpdateSequence,
                command.CommandId,
                transition.Accepted,
                transition.ErrorCode?.ToString(),
                transition.Events,
                room.Engine.GetPublicView(),
                room.Engine.GetPlayerView(player.PlayerId));
            return new GameCommandOutcome(response, update);
        }
        finally
        {
            room.ActionGate.Release();
        }
    }

    internal async Task<GameStateUpdateBundle?> GetCurrentGameSnapshotAsync(string connectionId)
    {
        var (room, player) = FindMembership(connectionId);
        if (room is null || player is null)
            return null;

        await room.ActionGate.WaitAsync();
        try
        {
            if (!IsCurrentMembership(room, connectionId) || room.Engine is null)
                return null;

            var engine = room.Engine;
            var publicUpdate = new GamePublicUpdateV1(
                1,
                room.UpdateSequence,
                engine.GetPublicView(),
                Array.Empty<GameEvent>());
            var privateUpdate = new GamePrivateUpdateV1(
                1,
                room.UpdateSequence,
                engine.GetPlayerView(player.PlayerId));
            return new GameStateUpdateBundle(
                room.Code,
                publicUpdate,
                new[] { (connectionId, privateUpdate) });
        }
        finally
        {
            room.ActionGate.Release();
        }
    }

    internal async Task<IReadOnlyList<RecoveryTimeoutResult>> ProcessRecoveryTimeoutsAsync()
    {
        Lobby[] rooms;
        lock (_sync)
            rooms = _rooms.Values.ToArray();

        var closed = new List<RecoveryTimeoutResult>();
        foreach (var room in rooms)
        {
            await room.ActionGate.WaitAsync();
            try
            {
                lock (_sync)
                {
                    if (!IsRoomPresent(room)
                        || room.Engine is null
                        || !room.IsPaused
                        || room.RecoveryDeadlineUtc is not { } deadline
                        || _clock.UtcNow.ToUniversalTime() < deadline)
                        continue;

                    var connectionIds = room.Players
                        .Where(player => !string.IsNullOrEmpty(player.ConnectionId))
                        .Select(player => player.ConnectionId!)
                        .Distinct(StringComparer.Ordinal)
                        .ToArray();
                    foreach (var player in room.Players)
                    {
                        if (!string.IsNullOrEmpty(player.ConnectionId))
                            _roomsByConnection.Remove(player.ConnectionId);
                    }
                    _rooms.Remove(room.Code);
                    closed.Add(new RecoveryTimeoutResult(room.Code, connectionIds));
                }
            }
            finally
            {
                room.ActionGate.Release();
            }
        }

        return closed;
    }

    internal async Task<IReadOnlyList<GameStateUpdateBundle>> ProcessDueTimeoutsAsync()
    {
        Lobby[] rooms;
        lock (_sync)
            rooms = _rooms.Values.ToArray();

        var updates = new List<GameStateUpdateBundle>();
        foreach (var room in rooms)
        {
            await room.ActionGate.WaitAsync();
            try
            {
                if (!IsRoomPresent(room) || room.Engine is null || room.IsPaused)
                    continue;

                var deadline = GetDeadline(room);
                if (deadline is null || _clock.UtcNow.ToUniversalTime() < deadline.Value)
                    continue;

                var transition = room.Engine.ProcessTimeouts();
                if (transition.Accepted && transition.Events.Count > 0)
                    updates.Add(CreateUpdate(room, transition.Events));
            }
            finally
            {
                room.ActionGate.Release();
            }
        }

        return updates;
    }

    private (RoomPlayer Player, string Token) IssueReconnectToken(
        Lobby room,
        RoomPlayer? player,
        string playerId,
        string displayName,
        string connectionId)
    {
        var now = _clock.UtcNow.ToUniversalTime();
        player ??= new RoomPlayer
        {
            ConnectionId = connectionId,
            PlayerId = playerId,
            DisplayName = displayName,
            IsConnected = true
        };
        player.ConnectionGeneration = 1;
        var issued = CreateReconnectToken(player, now);
        return (player, issued.Token);
    }

    private IssuedReconnectToken CreateReconnectToken(RoomPlayer player, DateTimeOffset now)
    {
        var previousHash = player.ReconnectTokenHash;
        var previousExpires = player.ReconnectTokenExpiresUtc;
        if (previousHash.Length > 0)
        {
            player.PreviousReconnectTokenHash = previousHash;
            player.PreviousReconnectTokenExpiresUtc = previousExpires;
        }

        var bytes = RandomNumberGenerator.GetBytes(32);
        var token = Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        player.ReconnectTokenHash = HashToken(token);
        player.ReconnectTokenExpiresUtc = now.AddDays(7);
        return new IssuedReconnectToken(token);
    }

    private sealed record IssuedReconnectToken(string Token);

    private static byte[] HashToken(string token)
    {
        return SHA256.HashData(Encoding.UTF8.GetBytes(token));
    }

    private static bool FixedTimeEquals(byte[] left, byte[] right)
    {
        if (left.Length != right.Length)
            return false;
        var difference = 0;
        for (var index = 0; index < left.Length; index++)
            difference |= left[index] ^ right[index];
        return difference == 0;
    }

    private (Lobby? Room, RoomPlayer? Player) FindMembership(string connectionId)
    {
        lock (_sync)
        {
            if (!_roomsByConnection.TryGetValue(connectionId, out var room))
                return (null, null);
            return (room, room.Players.Single(player => player.ConnectionId == connectionId));
        }
    }

    private bool IsCurrentMembership(Lobby room, string connectionId)
    {
        lock (_sync)
            return _roomsByConnection.TryGetValue(connectionId, out var currentRoom)
                && ReferenceEquals(room, currentRoom);
    }

    private static DateTimeOffset? GetDeadline(Lobby room)
    {
        var engine = room.Engine;
        if (engine is null)
            return null;

        var publicView = engine.GetPublicView();
        return publicView.Phase == GamePhase.AwaitingReactionResolution
            ? publicView.ReactionDeadlineUtc
            : publicView.Phase == GamePhase.AwaitingAbilityResolution
                ? engine.GetPlayerView(publicView.ActivePlayerId).AbilityDeadlineUtc
                : null;
    }

    private static GameStateUpdateBundle CreateUpdate(Lobby room, IReadOnlyList<GameEvent> events, PresentationActionV1? presentation = null)
    {
        var engine = room.Engine ?? throw new InvalidOperationException("The room has no active match.");
        var sequence = ++room.UpdateSequence;
        var publicUpdate = new GamePublicUpdateV1(1, sequence, engine.GetPublicView(), Array.AsReadOnly(events.ToArray()), presentation);
        var privateUpdates = room.Players
            .Where(player => player.IsConnected && !string.IsNullOrEmpty(player.ConnectionId))
            .Select(player =>
                (player.ConnectionId!, new GamePrivateUpdateV1(1, sequence, engine.GetPlayerView(player.PlayerId))))
            .ToArray();
        return new GameStateUpdateBundle(room.Code, publicUpdate, privateUpdates);
    }

    private static GameCommandOutcome CreateRejectedOutcome(
        Lobby room,
        RoomPlayer player,
        Guid? commandId,
        string errorCode)
    {
        var engine = room.Engine ?? throw new InvalidOperationException("The room has no active match.");
        return new GameCommandOutcome(
            new GameCommandResponseV1(
                1,
                room.UpdateSequence,
                commandId,
                false,
                errorCode,
                Array.Empty<GameEvent>(),
                engine.GetPublicView(),
                engine.GetPlayerView(player.PlayerId)),
            null);
    }

    private bool IsRoomPresent(Lobby room)
    {
        lock (_sync)
            return _rooms.TryGetValue(room.Code, out var currentRoom) && ReferenceEquals(room, currentRoom);
    }
}
