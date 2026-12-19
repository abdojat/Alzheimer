using System.Net;
using System.Text.Json;
using System.Threading.Channels;
using Alzheimer.Core;
using Alzheimer.Server;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

var assertions = 0;
var envDirectory = Path.Combine(Path.GetTempPath(), "alzheimer-env-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(envDirectory);
try
{
    var configuration = new ConfigurationBuilder().Build();
    Check(BrowserOrigins.ReadConfiguration(configuration, envDirectory) is null, "missing local env retains production deny default");
    File.WriteAllText(Path.Combine(envDirectory, ".env"), "# Shared web/server settings\nNEXT_PUBLIC_ALZHEIMER_SERVER_URL=https://server.example\nexport ALZHEIMER_ALLOWED_ORIGINS = \"https://cards.example,http://localhost:3000\"\n");
    var fromFile = BrowserOrigins.ReadConfiguration(configuration, envDirectory);
    Check(BrowserOrigins.Parse(fromFile, false).SequenceEqual(new[] { "https://cards.example", "http://localhost:3000" }), "root env supports quoted comma-separated CORS origins");
    var projectDirectory = Path.Combine(envDirectory, "server", "Alzheimer.Server");
    Directory.CreateDirectory(projectDirectory);
    File.WriteAllText(Path.Combine(projectDirectory, "Alzheimer.Server.csproj"), "");
    Check(BrowserOrigins.ReadConfiguration(configuration, projectDirectory) == fromFile, "dotnet project content root resolves repository env");
    var overrides = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ALZHEIMER_ALLOWED_ORIGINS"] = "" }).Build();
    Check(BrowserOrigins.ReadConfiguration(overrides, projectDirectory) == "", "explicit empty hosting setting overrides file");
    overrides["ALZHEIMER_ALLOWED_ORIGINS"] = "https://host.example";
    Check(BrowserOrigins.ReadConfiguration(overrides, projectDirectory) == "https://host.example", "hosting setting overrides file origins");
    File.WriteAllText(Path.Combine(envDirectory, ".env"), "ALZHEIMER_ALLOWED_ORIGINS=*\n");
    var rejectedFile = false;
    try { BrowserOrigins.Parse(BrowserOrigins.ReadConfiguration(configuration, envDirectory), false); }
    catch (InvalidOperationException) { rejectedFile = true; }
    Check(rejectedFile, "env file cannot bypass origin validation");
}
finally { Directory.Delete(envDirectory, recursive: true); }
foreach (var badUrl in new[]
{
    "", "password=secret", "https://user:secret@localhost/db", "postgresql://localhost/db",
    "postgresql://user:secret@localhost/db?sslmode=disable",
    "postgresql://user:secret@localhost/db?channel_binding=disable"
})
{
    var rejected = false;
    try { using var unused = new SocialStore(":memory:", badUrl); }
    catch (InvalidOperationException ex) when (ex.Message.Contains("DATABASE_URL") && !ex.ToString().Contains("secret"))
    {
        rejected = true;
    }
    Check(rejected, "bad database settings fail without disclosing credentials or falling back to SQLite");
}
var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
var seed = FindSeedWithJackAndKingInDrawPile();
var clock = new ManualGameClock(DateTimeOffset.UtcNow);
var numericRooms = new LobbyStore(clock);
var numericCodes = Enumerable.Range(0, 256)
    .Select(i => numericRooms.Create("numeric-host-" + i, 1, 2, "Host").Code).ToArray();
Check(numericCodes.All(code => code.Length == 6 && code.All(c => c >= '0' && c <= '9')),
    "every generated room code is exactly six ASCII digits");
Check(numericCodes.Distinct().Count() == numericCodes.Length, "active numeric room codes stay unique");
foreach (var invalid in new[] { "", "12345", "1234567", "ABC123", "-12345", "\u0661\u0662\u0663\u0664\u0665\u0666", null })
{
    var rejected = false;
    try { await numericRooms.JoinAsync("numeric-guest", invalid!, "Guest"); }
    catch (KeyNotFoundException) { rejected = true; }
    Check(rejected, "malformed room code rejected before membership changes: " + (invalid ?? "null"));
}
var numericJoin = await numericRooms.JoinAsync("numeric-guest", " " + numericCodes[0] + " ", "Guest");
Check(numericJoin.Code == numericCodes[0] && numericJoin.Players.Count == 2,
    "numeric room code joins as a string and retains surrounding-whitespace support");

var builder = WebApplication.CreateBuilder();
builder.Logging.ClearProviders();
builder.WebHost.UseKestrel().UseUrls("http://127.0.0.1:0");
builder.Services.AddSignalR();
// Never use a deployment's DATABASE_URL when running the test suite.
var testDatabase = Environment.GetEnvironmentVariable("ALZHEIMER_TEST_DATABASE_URL");
if (testDatabase != null && (!Uri.TryCreate(testDatabase, UriKind.Absolute, out var testUri)
    || !testUri.IsLoopback || testUri.AbsolutePath != "/alzheimer_test"))
    throw new InvalidOperationException("Integration tests need an empty local database named alzheimer_test.");
builder.Services.AddSingleton(_ => new SocialStore(":memory:", testDatabase));
var browserOrigins = BrowserOrigins.Parse("https://cards.example,http://localhost:3000", false);
builder.Services.AddBrowserCors(browserOrigins);
builder.Services.AddSingleton<IGameClock>(clock);
builder.Services.AddSingleton(_ => new LobbyStore(clock, () => new Random(seed)));
builder.Services.AddHostedService<GameDeadlineService>();

await using var app = builder.Build();
app.UseBrowserOrigins(browserOrigins);
app.MapHub<LobbyHub>("/hubs/lobby");
await app.StartAsync();

var server = app.Services.GetRequiredService<IServer>();
var address = server.Features.Get<IServerAddressesFeature>()!.Addresses.Single();
var uri = new Uri(address.Replace("0.0.0.0", "127.0.0.1", StringComparison.Ordinal));
var host = CreateClient(uri);
var guest = CreateClient(uri);
var lateJoiner = CreateClient(uri);
var secondRoomHost = CreateClient(uri);
var secondRoomGuest = CreateClient(uri);

try
{
    using var browser = new HttpClient { BaseAddress = uri };
    foreach (var origin in new[] { "https://cards.example", "http://localhost:3000", "https://evil.example", "https://cards.example.evil.example" })
    {
        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/hubs/lobby/negotiate?negotiateVersion=1");
        preflight.Headers.Add("Origin", origin);
        preflight.Headers.Add("Access-Control-Request-Method", "POST");
        preflight.Headers.Add("Access-Control-Request-Headers", "content-type,x-signalr-user-agent");
        using var result = await browser.SendAsync(preflight);
        var allowed = browserOrigins.Contains(origin);
        Check(result.Headers.Contains("Access-Control-Allow-Origin") == allowed, "CORS preflight exact origin: " + origin);
        if (allowed) Check(result.Headers.GetValues("Access-Control-Allow-Credentials").Single() == "true", "SignalR credentialed CORS");
        using var negotiate = new HttpRequestMessage(HttpMethod.Post, "/hubs/lobby/negotiate?negotiateVersion=1");
        negotiate.Headers.Add("Origin", origin);
        using var negotiated = await browser.SendAsync(negotiate);
        Check(negotiated.Headers.Contains("Access-Control-Allow-Origin") == allowed, "negotiate CORS: " + origin);
    }
    foreach (var origin in new[] { "https://cards.example", "https://evil.example" })
    {
        using var socket = new System.Net.WebSockets.ClientWebSocket();
        socket.Options.SetRequestHeader("Origin", origin);
        var connected = false;
        try { await socket.ConnectAsync(new Uri(uri.ToString().Replace("http://", "ws://") + "hubs/lobby"), CancellationToken.None); connected = true; }
        catch (System.Net.WebSockets.WebSocketException) { }
        Check(connected == (origin == "https://cards.example"), "WebSocket exact origin: " + origin);
        socket.Abort();
    }
    foreach (var invalid in new[] { "*", "https://cards.example/path", "https://user:pass@cards.example", "http://cards.example", "https://cards.example?x=1" })
    {
        var rejected = false;
        try { BrowserOrigins.Parse(invalid, false); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected, "invalid configured browser origin rejected");
    }
    await Task.WhenAll(
        host.Connection.StartAsync(),
        guest.Connection.StartAsync(),
        lateJoiner.Connection.StartAsync(),
        secondRoomHost.Connection.StartAsync(),
        secondRoomGuest.Connection.StartAsync());

    var room = await host.Connection.InvokeAsync<LobbySnapshot>("CreateRoom", 1, 3, "Same Player");
    Check(room.Code.Length == 6 && room.Code.All(c => c >= '0' && c <= '9'), "SignalR create response contains a six-digit room code");
    Check(room.DeckCount == 1 && room.MaxPlayers == 3 && room.Players.Count == 1, "host room settings are retained");
    Check(!string.IsNullOrEmpty(room.LocalPlayerId), "create room response identifies the caller's stable player id");
    var insufficientPlayers = await host.Connection.InvokeAsync<StartMatchResponseV1>("StartMatchV1");
    Check(!insufficientPlayers.Accepted && insufficientPlayers.ErrorCode == "AtLeastTwoPlayersRequired", "host cannot start with one player");

    var joined = await guest.Connection.InvokeAsync<LobbySnapshot>("JoinRoom", room.Code, "Same Player");
    Check(joined.Players.Count == 2 && joined.Players[0].IsHost, "guest joins in clockwise seating order");
    Check(!string.IsNullOrEmpty(joined.LocalPlayerId)
        && joined.LocalPlayerId != room.LocalPlayerId,
        "join room response identifies the caller independently from the host");
    var nonHostStart = await guest.Connection.InvokeAsync<StartMatchResponseV1>("StartMatchV1");
    Check(!nonHostStart.Accepted && nonHostStart.ErrorCode == "HostOnly", "non-host start is rejected");

    var started = await host.Connection.InvokeAsync<StartMatchResponseV1>("StartMatchV1");
    Check(started.Accepted && started.PublicView?.DeckCount == 1, "host starts one authoritative match");
    Check(started.PublicView!.Players.Count == 2 && started.PublicView.ActivePlayerId == started.PublicView.HostPlayerId,
        "match starts with the host's clockwise turn");
    Check(started.StateSequence == 1, "public match updates expose their authoritative sequence number");
    var duplicateStart = await host.Connection.InvokeAsync<StartMatchResponseV1>("StartMatchV1");
    Check(!duplicateStart.Accepted && duplicateStart.ErrorCode == "MatchAlreadyStarted", "duplicate match start is rejected");
    _ = await ReadUntil(host.PublicUpdates.Reader, update => update.View.Phase == GamePhase.WaitingForInitialPeeks);
    _ = await ReadUntil(guest.PublicUpdates.Reader, update => update.View.Phase == GamePhase.WaitingForInitialPeeks);
    _ = await ReadUntil(guest.PrivateUpdates.Reader, update => update.View.OwnHand.Count == 4);
    var unsupportedProtocol = await Submit(host, GameplayActionTypeV1.DrawCard, protocolVersion: 2);
    Check(!unsupportedProtocol.Accepted && unsupportedProtocol.ErrorCode == "UnsupportedProtocolVersion",
        "unsupported gameplay protocol versions are explicitly rejected");
    var invalidCommandType = await Submit(host, (GameplayActionTypeV1)999);
    Check(!invalidCommandType.Accepted && invalidCommandType.ErrorCode == "InvalidCommandType",
        "command types outside the explicit allowlist are rejected");

    var activeJoinRejected = false;
    try
    {
        await lateJoiner.Connection.InvokeAsync<LobbySnapshot>("JoinRoom", room.Code, "Late");
    }
    catch (HubException)
    {
        activeJoinRejected = true;
    }
    Check(activeJoinRejected, "new sockets cannot join an active match");

    var hostPlayerId = started.PublicView.HostPlayerId;
    var guestPlayerId = started.PublicView.Players.Single(player => player.PlayerId != hostPlayerId).PlayerId;
    var hostPeek = await Submit(host, GameplayActionTypeV1.PeekInitialCards, first: 0, second: 1);
    var hostPrivateAfterPeek = await ReadUntil(
        host.PrivateUpdates.Reader,
        update => update.View.OwnHand.Count(slot => slot.KnownCard is not null) == 2);
    var hostKnownIds = hostPeek.PrivateView!.OwnHand
        .Where(slot => slot.KnownCard is not null)
        .Select(slot => slot.KnownCard!.PhysicalCardId)
        .ToArray();
    var hostPrivateJson = JsonSerializer.Serialize(hostPrivateAfterPeek, jsonOptions);
    Check(hostKnownIds.All(id => hostPrivateJson.Contains(id.ToString(), StringComparison.Ordinal)),
        "serialized private peek contains only the owner's known cards");
    Check(hostKnownIds.All(id => !JsonSerializer.Serialize(hostPeek.PublicView, jsonOptions)
            .Contains(id.ToString(), StringComparison.Ordinal)),
        "public projection omits the host's hidden card identities");

    var guestPeek = await Submit(guest, GameplayActionTypeV1.PeekInitialCards, first: 0, second: 1);
    var guestPrivateAfterPeek = await ReadUntil(
        guest.PrivateUpdates.Reader,
        update => update.View.OwnHand.Count(slot => slot.KnownCard is not null) == 2);
    var guestKnownIds = guestPeek.PrivateView!.OwnHand
        .Where(slot => slot.KnownCard is not null)
        .Select(slot => slot.KnownCard!.PhysicalCardId)
        .ToArray();
    Check(guestKnownIds.All(id => !JsonSerializer.Serialize(hostPrivateAfterPeek, jsonOptions)
            .Contains(id.ToString(), StringComparison.Ordinal)),
        "host's serialized private message omits the guest's known cards");
    Check(guestKnownIds.All(id => JsonSerializer.Serialize(guestPrivateAfterPeek, jsonOptions)
            .Contains(id.ToString(), StringComparison.Ordinal)),
        "guest's serialized private message contains the guest's own known cards");

    var firstDrawCommandId = Guid.NewGuid();
    var firstDraw = await Submit(host, GameplayActionTypeV1.DrawCard, commandId: firstDrawCommandId);
    var pendingDraw = firstDraw.PrivateView!.PendingDrawnCard!;
    Check(pendingDraw.Rank == CardRank.Jack, "deterministic server test draws the Jack ability card");
    var duplicateDraw = await Submit(host, GameplayActionTypeV1.DrawCard, commandId: firstDrawCommandId);
    Check(!duplicateDraw.Accepted && duplicateDraw.ErrorCode == "DuplicateCommand",
        "duplicate gameplay command IDs are rejected");
    Check(duplicateDraw.StateSequence == firstDraw.StateSequence,
        "responses retain the state sequence for stale-update filtering");
    var activation = await Submit(host, GameplayActionTypeV1.ActivateDrawnAbility);
    Check(activation.Accepted, "active player activates the drawn Jack");
    var jackPeek = await Submit(host, GameplayActionTypeV1.ResolveJackAbility, handIndex: 2);
    var jackPrivateView = jackPeek.PrivateView
        ?? throw new InvalidOperationException("Jack resolution omitted the owner's private view.");
    Check(jackPeek.Accepted && jackPrivateView.OwnHand[2].KnownCard is not null,
        "Jack resolves a private peek through the server command");
    var jackKnownId = jackPrivateView.OwnHand[2].KnownCard!.PhysicalCardId;
    var jackPublicUpdate = await ReadUntil(
        host.PublicUpdates.Reader,
        update => update.Sequence == jackPeek.StateSequence);
    var hostAfterJack = await ReadUntil(
        host.PrivateUpdates.Reader,
        update => update.Sequence == jackPeek.StateSequence);
    var guestAfterJack = await ReadUntil(
        guest.PrivateUpdates.Reader,
        update => update.Sequence == jackPeek.StateSequence);
    var jackPublicJson = JsonSerializer.Serialize(jackPublicUpdate, jsonOptions);
    var jackHostJson = JsonSerializer.Serialize(hostAfterJack, jsonOptions);
    var jackGuestJson = JsonSerializer.Serialize(guestAfterJack, jsonOptions);
    Check(jackHostJson.Contains(jackKnownId.ToString(), StringComparison.Ordinal),
        "Jack's revealed card is present in the owner's serialized private SignalR message");
    Check(!jackPublicJson.Contains(jackKnownId.ToString(), StringComparison.Ordinal)
        && !jackGuestJson.Contains(jackKnownId.ToString(), StringComparison.Ordinal),
        "Jack's revealed card is absent from public and opponent SignalR projections");

    var resolvedJackEnd = await Submit(host, GameplayActionTypeV1.EndTurn);
    var firstWindow = resolvedJackEnd.PublicView!.ReactionWindowId!.Value;
    var staleWindow = await Submit(host, GameplayActionTypeV1.ThrowReactionCard, handIndex: 0, windowId: firstWindow + 1);
    Check(!staleWindow.Accepted && staleWindow.ErrorCode == GameErrorCode.StaleReactionWindow.ToString(),
        "stale reaction-window IDs are rejected");
    clock.Advance(TimeSpan.FromSeconds(30));
    var reactionTimeout = await ReadUntil(
        host.PublicUpdates.Reader,
        update => update.Events.Any(gameEvent => gameEvent.Type == GameEventType.ReactionWindowCompleted)
            && update.View.Phase == GamePhase.AwaitingDraw);
    Check(reactionTimeout.View.ActivePlayerId == guestPlayerId,
        "reaction deadline advances the turn without any client action");

    var nonActiveDraw = await Submit(host, GameplayActionTypeV1.DrawCard);
    Check(!nonActiveDraw.Accepted && nonActiveDraw.ErrorCode == GameErrorCode.NotActivePlayer.ToString(),
        "non-active player cannot draw during another player's turn");

    var secondRoom = await secondRoomHost.Connection.InvokeAsync<LobbySnapshot>("CreateRoom", 1, 2, "Second host");
    var secondGuestLobby = await secondRoomGuest.Connection.InvokeAsync<LobbySnapshot>("JoinRoom", secondRoom.Code, "Second guest");
    var secondMatch = await secondRoomHost.Connection.InvokeAsync<StartMatchResponseV1>("StartMatchV1");
    Check(secondMatch.Accepted && secondMatch.PublicView!.Phase == GamePhase.WaitingForInitialPeeks,
        "a second room owns an independent engine");
    var secondPeek = await Submit(secondRoomHost, GameplayActionTypeV1.PeekInitialCards, first: 0, second: 1);
    Check(secondPeek.Accepted && secondPeek.PublicView!.Phase == GamePhase.WaitingForInitialPeeks,
        "one room's initial peek does not advance another room");
    _ = await Submit(secondRoomGuest, GameplayActionTypeV1.PeekInitialCards, first: 0, second: 1);
    _ = await Submit(secondRoomHost, GameplayActionTypeV1.DrawCard);
    _ = await Submit(secondRoomHost, GameplayActionTypeV1.DiscardDrawnCard);
    var secondRoomReaction = await Submit(secondRoomHost, GameplayActionTypeV1.EndTurn);
    Check(secondRoomReaction.PublicView?.ReactionDeadlineUtc is not null,
        "active room has a server-owned deadline before disconnect cleanup");

    var roomClosed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    secondRoomHost.Connection.On("RoomClosed", () => roomClosed.TrySetResult());
    await secondRoomGuest.Connection.StopAsync();
    var pausedLobby = await ReadLobbyUpdate(secondRoomHost, true);
    Check(pausedLobby.IsPaused && pausedLobby.Players.Count(player => !player.IsConnected) == 1,
        "unexpected disconnect pauses the active match and marks one stable seat disconnected");

    var disconnectedAction = await Submit(secondRoomHost, GameplayActionTypeV1.DrawCard);
    Check(!disconnectedAction.Accepted && disconnectedAction.ErrorCode == "MatchPaused",
        "paused matches reject gameplay actions until every required player reconnects");
    var disconnectDuration = TimeSpan.FromSeconds(15);
    clock.Advance(disconnectDuration);

    var occupiedConnection = await secondRoomHost.Connection.InvokeAsync<ReconnectSessionResponseV1>(
        "ResumeSessionV1",
        new ReconnectSessionRequestV1(1, secondRoom.Code, secondGuestLobby.LocalPlayerId!, secondGuestLobby.ReconnectToken!));
    Check(!occupiedConnection.Accepted && occupiedConnection.ErrorCode == "AlreadyInRoom",
        "an existing room connection cannot replace its own membership by resuming another seat");

    var invalidReconnect = CreateClient(uri);
    await invalidReconnect.Connection.StartAsync();
    var invalidRecovery = await invalidReconnect.Connection.InvokeAsync<ReconnectSessionResponseV1>(
        "ResumeSessionV1",
        new ReconnectSessionRequestV1(
            1,
            secondRoom.Code,
            secondGuestLobby.LocalPlayerId!,
            "invalid-token"));
    Check(!invalidRecovery.Accepted && invalidRecovery.ErrorCode == "InvalidReconnectCredential",
        "invalid reconnect credentials do not resume a stable seat");

    var reconnectGuest = CreateClient(uri);
    await reconnectGuest.Connection.StartAsync();
    var recovery = await reconnectGuest.Connection.InvokeAsync<ReconnectSessionResponseV1>(
        "ResumeSessionV1",
        new ReconnectSessionRequestV1(
            1,
            secondRoom.Code,
            secondGuestLobby.LocalPlayerId!,
            secondGuestLobby.ReconnectToken!));
    Check(recovery.Accepted && !string.IsNullOrEmpty(recovery.ReconnectToken),
        "valid reconnect credentials restore the original stable player seat");
    Check(recovery.PublicView?.RoundNumber == 1 && recovery.PrivateView != null,
        "successful recovery returns authoritative public and private snapshots");

    var concurrentReconnect = CreateClient(uri);
    await concurrentReconnect.Connection.StartAsync();
    var concurrentRecovery = await concurrentReconnect.Connection.InvokeAsync<ReconnectSessionResponseV1>(
        "ResumeSessionV1",
        new ReconnectSessionRequestV1(
            1,
            secondRoom.Code,
            secondGuestLobby.LocalPlayerId!,
            secondGuestLobby.ReconnectToken!));
    Check(!concurrentRecovery.Accepted && concurrentRecovery.ErrorCode == "AlreadyConnected",
        "concurrent resume attempts cannot take over an already restored connection");

    var resumedLobby = await ReadLobbyUpdate(secondRoomHost, false);
    Check(!resumedLobby.IsPaused && resumedLobby.Players.All(player => player.IsConnected),
        "recovery resumes the match after all required participants reconnect");
    Check(recovery.StateSequence > secondRoomReaction.StateSequence
        && resumedLobby.UpdateSequence == recovery.StateSequence,
        "recovery publishes a new sequence so clients accept the updated deadline");
    var resumedPublic = await ReadUntil(secondRoomHost.PublicUpdates.Reader,
        update => update.Sequence == recovery.StateSequence);
    var resumedPrivate = await ReadUntil(secondRoomHost.PrivateUpdates.Reader,
        update => update.Sequence == recovery.StateSequence);
    var expectedDeadline = secondRoomReaction.PublicView!.ReactionDeadlineUtc + disconnectDuration;
    Check(resumedPublic.View.ReactionDeadlineUtc == expectedDeadline
        && resumedPrivate.View.Public.ReactionDeadlineUtc == expectedDeadline
        && recovery.PublicView?.ReactionDeadlineUtc == expectedDeadline,
        "both players receive the same restored timer in their authoritative snapshots");

    var closedRoomJoinRejected = false;
    try
    {
        await lateJoiner.Connection.InvokeAsync<LobbySnapshot>("JoinRoom", secondRoom.Code, "Late");
    }
    catch (HubException)
    {
        closedRoomJoinRejected = true;
    }
    Check(closedRoomJoinRejected, "a room in an active match cannot accept a late join");
    var staleRoomClose = roomClosed.Task.IsCompleted;
    Check(!staleRoomClose, "successful reconnection does not close or abandon the active room");

    await reconnectGuest.Connection.StopAsync();
    var secondPause = await ReadLobbyUpdate(secondRoomHost, true);
    Check(secondPause.RecoveryDeadlineUtc == clock.UtcNow.AddSeconds(90),
        "a new disconnect starts a new recovery window");
    clock.Advance(TimeSpan.FromSeconds(90));
    await roomClosed.Task.WaitAsync(TimeSpan.FromSeconds(5));
    var expiredRecovery = await concurrentReconnect.Connection.InvokeAsync<ReconnectSessionResponseV1>(
        "ResumeSessionV1",
        new ReconnectSessionRequestV1(1, secondRoom.Code, secondGuestLobby.LocalPlayerId!, recovery.ReconnectToken!));
    Check(!expiredRecovery.Accepted && expiredRecovery.ErrorCode == "SessionExpired",
        "expired windows close the room and reject its previous seat credentials");
    var afterExpiry = await Submit(secondRoomHost, GameplayActionTypeV1.DrawCard);
    Check(!afterExpiry.Accepted && afterExpiry.ErrorCode == "NotInRoom",
        "recovery expiry removes the connected player's membership");
    await reconnectGuest.Connection.DisposeAsync();
    await concurrentReconnect.Connection.DisposeAsync();
    await invalidReconnect.Connection.DisposeAsync();

    var view = nonActiveDraw.PublicView!;
    var kingSwapVerified = false;
    var abilityTimeoutVerified = false;
    var concurrentReactionThrowsVerified = false;
    var completedRounds = 0;
    while (!view.MatchCompleted)
    {
        if (view.LastCompletedRound is { } lastCompletedRound
            && lastCompletedRound.RoundNumber > completedRounds)
        {
            completedRounds = lastCompletedRound.RoundNumber;
            if (view.MatchCompleted)
                break;

            var nextHostPeek = await Submit(host, GameplayActionTypeV1.PeekInitialCards, first: 0, second: 1);
            var nextGuestPeek = await Submit(guest, GameplayActionTypeV1.PeekInitialCards, first: 0, second: 1);
            Check(nextHostPeek.Accepted && nextGuestPeek.Accepted,
                "both players complete private peeks after the server starts a fresh round");
            view = nextGuestPeek.PublicView!;
            continue;
        }

        if (view.Phase != GamePhase.AwaitingDraw || view.DrawPileCount == 0)
            throw new InvalidOperationException($"Unexpected phase while driving the round: {view.Phase}.");

        var activeClient = view.ActivePlayerId == hostPlayerId ? host : guest;
        var draw = await Submit(activeClient, GameplayActionTypeV1.DrawCard);
        var drawPrivateView = draw.PrivateView
            ?? throw new InvalidOperationException("Draw response omitted the active player's private view.");
        Check(draw.Accepted && drawPrivateView.PendingDrawnCard is not null, "active player receives a private drawn card");
        var rank = drawPrivateView.PendingDrawnCard!.Rank;
        view = draw.PublicView!;

        if (rank == CardRank.King && !kingSwapVerified)
        {
            var otherPlayerId = view.ActivePlayerId == hostPlayerId ? guestPlayerId : hostPlayerId;
            var targetKnownId = otherPlayerId == hostPlayerId ? hostKnownIds[0] : guestKnownIds[0];
            var activeKnownId = drawPrivateView.OwnHand[2].KnownCard?.PhysicalCardId;
            var kingActivation = await Submit(activeClient, GameplayActionTypeV1.ActivateDrawnAbility);
            Check(kingActivation.Accepted, "King ability activation is accepted for the active player");
            var swap = await Submit(
                activeClient,
                GameplayActionTypeV1.ResolveKingAbility,
                handIndex: 2,
                targetPlayerId: otherPlayerId,
                targetHandIndex: 0);
            Check(swap.Accepted, "King resolves a blind swap through the server command");
            var publicSwapUpdate = await ReadUntil(
                host.PublicUpdates.Reader,
                update => update.Sequence == swap.StateSequence);
            Check(publicSwapUpdate.Presentation is
                { Action: GameplayActionTypeV1.ResolveKingAbility, HandIndex: 2, TargetHandIndex: 0 }
                && publicSwapUpdate.Presentation.PlayerId == view.ActivePlayerId
                && publicSwapUpdate.Presentation.TargetPlayerId == otherPlayerId,
                "accepted King motion metadata contains server-mapped actor and public positions only");
            var hostAfterSwap = await ReadUntil(host.PrivateUpdates.Reader, update => update.Sequence == swap.StateSequence);
            var guestAfterSwap = await ReadUntil(guest.PrivateUpdates.Reader, update => update.Sequence == swap.StateSequence);
            var publicSwapJson = JsonSerializer.Serialize(publicSwapUpdate, jsonOptions);
            var hostSwapJson = JsonSerializer.Serialize(hostAfterSwap, jsonOptions);
            var guestSwapJson = JsonSerializer.Serialize(guestAfterSwap, jsonOptions);
            var swappedKnownIds = new[] { targetKnownId, activeKnownId }.Where(id => id.HasValue).Select(id => id!.Value);
            Check(swappedKnownIds.All(id => !publicSwapJson.Contains(id.ToString(), StringComparison.Ordinal)
                    && !hostSwapJson.Contains(id.ToString(), StringComparison.Ordinal)
                    && !guestSwapJson.Contains(id.ToString(), StringComparison.Ordinal)),
                "King swap keeps both exchanged identities absent from public and private messages");
            var actorPrivate = view.ActivePlayerId == hostPlayerId ? hostAfterSwap.View : guestAfterSwap.View;
            var targetPrivate = otherPlayerId == hostPlayerId ? hostAfterSwap.View : guestAfterSwap.View;
            Check(actorPrivate.OwnHand[2].Knowledge == CardKnowledge.Unknown
                && targetPrivate.OwnHand[0].Knowledge == CardKnowledge.Unknown,
                "King swap invalidates knowledge at both received hand positions");
            kingSwapVerified = true;
            view = swap.PublicView!;
        }
        else if (rank is CardRank.Jack or CardRank.Queen or CardRank.King
            && !abilityTimeoutVerified)
        {
            var abilityActivation = await Submit(activeClient, GameplayActionTypeV1.ActivateDrawnAbility);
            Check(abilityActivation.Accepted, "special ability opens a server-controlled deadline");
            clock.Advance(TimeSpan.FromSeconds(30));
            var abilityTimeout = await ReadUntil(
                host.PublicUpdates.Reader,
                update => update.Events.Any(gameEvent => gameEvent.Type == GameEventType.AbilityExpired));
            Check(abilityTimeout.View.Phase == GamePhase.AwaitingPostResolutionDecision,
                "ability deadline expires without a client submission");
            abilityTimeoutVerified = true;
            view = abilityTimeout.View;
        }
        else
        {
            var discard = await Submit(activeClient, GameplayActionTypeV1.DiscardDrawnCard);
            Check(discard.Accepted, "drawn card resolves through the core discard action");
            view = discard.PublicView!;
        }

        var endTurn = await Submit(activeClient, GameplayActionTypeV1.EndTurn);
        Check(endTurn.Accepted && endTurn.PublicView?.Phase == GamePhase.AwaitingReactionResolution,
            "resolved turn opens the authoritative reaction phase");
        view = endTurn.PublicView!;
        var windowId = view.ReactionWindowId!.Value;

        if (kingSwapVerified && !concurrentReactionThrowsVerified)
        {
            var beforeThrows = view.DrawPileCount;
            var hostThrow = Submit(host, GameplayActionTypeV1.ThrowReactionCard, handIndex: 0, windowId: windowId);
            var guestThrow = Submit(guest, GameplayActionTypeV1.ThrowReactionCard, handIndex: 0, windowId: windowId);
            var throwResults = await Task.WhenAll(hostThrow, guestThrow);
            Check(throwResults.All(result => result.Accepted),
                "simultaneous reaction throws are serialized and accepted safely");
            var invalidThrows = throwResults.Count(result =>
                result.Events.Any(gameEvent => gameEvent.Type == GameEventType.IncorrectReactionThrow));
            var resultingDrawPileCount = throwResults.Min(result => result.PublicView!.DrawPileCount);
            Check(resultingDrawPileCount == beforeThrows - invalidThrows,
                "concurrent reaction penalties consume exactly one authoritative card each");
            concurrentReactionThrowsVerified = true;
        }

        var hostDone = Submit(host, GameplayActionTypeV1.MarkReactionDone, windowId: windowId);
        var guestDone = Submit(guest, GameplayActionTypeV1.MarkReactionDone, windowId: windowId);
        var doneResults = await Task.WhenAll(hostDone, guestDone);
        Check(doneResults.All(result => result.Accepted), "both players can irreversibly mark reaction Done");
        view = doneResults.Select(result => result.PublicView)
            .FirstOrDefault(publicView => publicView?.Phase != GamePhase.AwaitingReactionResolution)
            ?? throw new InvalidOperationException("Closing the reaction window did not return the next phase.");
    }

    Check(kingSwapVerified, "deterministic match exercised King swap privacy");
    Check(abilityTimeoutVerified, "deterministic match exercised ability timeout");
    Check(concurrentReactionThrowsVerified, "deterministic match exercised concurrent reaction throws");
    Check(view.LastCompletedRound!.Reason == RoundCompletionReason.DrawPileExhausted
        && view.LastCompletedRound.RevealedHands.Count == 2
        && view.LastCompletedRound.Scores.Count == 2,
        "two SignalR clients complete a full round and receive its scoring projection");
    Check(view.MatchCompleted && view.WinnerPlayerIds.Count > 0,
        "two SignalR clients complete a full match without real-time deadline waits");

    var guestRestart = await guest.Connection.InvokeAsync<StartMatchResponseV1>("StartMatchV1");
    Check(!guestRestart.Accepted && guestRestart.ErrorCode == "HostOnly",
        "only the room host can restart a completed match");
    var restarts = await Task.WhenAll(
        host.Connection.InvokeAsync<StartMatchResponseV1>("StartMatchV1"),
        host.Connection.InvokeAsync<StartMatchResponseV1>("StartMatchV1"));
    Check(restarts.Count(result => result.Accepted) == 1
        && restarts.Count(result => result.ErrorCode == "MatchAlreadyStarted") == 1,
        "concurrent restart requests create exactly one fresh match");
    var restarted = restarts.Single(result => result.Accepted);
    var fresh = restarted.PublicView!;
    Check(!fresh.MatchCompleted && fresh.RoundNumber == 1 && fresh.LastCompletedRound is null
        && fresh.WinnerPlayerIds.Count == 0 && fresh.Players.All(player => player.CumulativeScore == 0),
        "restart clears final results, winners and cumulative scores");
    Check(fresh.HostPlayerId == view.HostPlayerId && fresh.ActivePlayerId == view.HostPlayerId
        && fresh.DeckCount == view.DeckCount
        && fresh.Players.Select(player => player.PlayerId).SequenceEqual(view.Players.Select(player => player.PlayerId))
        && fresh.Players.All(player => player.HandCount == 4)
        && fresh.Phase == GamePhase.WaitingForInitialPeeks,
        "restart retains players, host and settings and deals a new initial round");
    var restartedGuestPublic = await ReadUntil(guest.PublicUpdates.Reader, update => update.Sequence == restarted.StateSequence);
    var restartedGuestPrivate = await ReadUntil(guest.PrivateUpdates.Reader, update => update.Sequence == restarted.StateSequence);
    Check(restartedGuestPublic.View.RoundNumber == 1 && !restartedGuestPublic.View.MatchCompleted
        && restartedGuestPrivate.View.OwnHand.All(slot => slot.KnownCard is null),
        "restart broadcasts fresh public and private state to the other player without old knowledge");
    Check((await Submit(host, GameplayActionTypeV1.PeekInitialCards, first: 0, second: 1)).Accepted
        && (await Submit(guest, GameplayActionTypeV1.PeekInitialCards, first: 0, second: 1)).Accepted
        && (await Submit(host, GameplayActionTypeV1.DrawCard)).Accepted,
        "both clients can peek and the host can play in the restarted match");

    await using (var switching = CreateClient(uri).Connection)
    {
        await switching.StartAsync();
        var ownLobby = await switching.InvokeAsync<LobbySnapshot>("CreateRoom", 1, 2, "Room switch check");
        await switching.InvokeAsync("LeaveRoom");
        var destination = await lateJoiner.Connection.InvokeAsync<LobbySnapshot>("CreateRoom", 1, 2, "Destination");
        var switched = await switching.InvokeAsync<LobbySnapshot>("JoinRoom", destination.Code, "Room switch check");
        Check(switched.Code == destination.Code && switched.Players.Count == 2,
            "leaving a lobby permits joining another room on the same connection");
        await switching.InvokeAsync("LeaveRoom");
        var expiredRejected = false;
        try { await switching.InvokeAsync<LobbySnapshot>("JoinRoom", ownLobby.Code, "Room switch check"); }
        catch (HubException) { expiredRejected = true; }
        Check(expiredRejected, "an empty departed lobby is removed rather than left stale");
        await lateJoiner.Connection.InvokeAsync("LeaveRoom");
    }

    await CheckSocialAsync();
    Console.WriteLine($"Passed {assertions} SignalR integration assertions.");
}
finally
{
    await Task.WhenAll(
        host.Connection.DisposeAsync().AsTask(),
        guest.Connection.DisposeAsync().AsTask(),
        lateJoiner.Connection.DisposeAsync().AsTask(),
        secondRoomHost.Connection.DisposeAsync().AsTask(),
        secondRoomGuest.Connection.DisposeAsync().AsTask());
    await app.StopAsync();
}

async Task CheckSocialAsync()
{
    var a = CreateClient(uri);
    var b = CreateClient(uri);
    var c = CreateClient(uri);
    await using var alice = a.Connection;
    await using var bob = b.Connection;
    await using var third = c.Connection;
    var notices = Channel.CreateUnbounded<string>();
    bob.On<string>("SocialChangedV1", kind => { notices.Writer.TryWrite(kind); });
    async Task WaitFor(string kind)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (await notices.Reader.ReadAsync(limit.Token) != kind) { }
        Check(true, "recipient gets private alert for " + kind);
    }
    async Task Rejected(Task task, string reason)
    {
        try { await task; }
        catch (HubException ex) when (ex.Message.Contains(reason)) { Check(true, reason); return; }
        throw new Exception("Expected rejection: " + reason);
    }
    await Task.WhenAll(alice.StartAsync(), bob.StartAsync(), third.StartAsync());
    const string password = "test credentials only";
    await Rejected(alice.InvokeAsync("SocialInboxV1"), "SignInRequired");
    await Rejected(alice.InvokeAsync("SignInV1", "Alice", "short", true), "InvalidPassword");
    var session = await alice.InvokeAsync<AccountSession>("SignInV1", "Alice", password, true);
    await Rejected(bob.InvokeAsync("SignInV1", "aLice", password, true), "NameTaken");
    await Rejected(bob.InvokeAsync("SignInV1", "Alice", "wrong password", false), "InvalidLogin");
    await bob.InvokeAsync("SignInV1", "Bob", password, true);
    await third.InvokeAsync("SignInV1", "سامي", password, true);
    Check((await alice.InvokeAsync<string[]>("FindPlayersV1", "bo")).Single() == "Bob", "case-insensitive search");
    Check((await alice.InvokeAsync<string[]>("FindPlayersV1", "سا")).Single() == "سامي", "Arabic search");
    await Rejected(alice.InvokeAsync("FriendV1", "Alice", "request"), "InvalidPlayer");
    await alice.InvokeAsync("FriendV1", "bOB", "request");
    await WaitFor("request");
    await Rejected(bob.InvokeAsync("FriendV1", "Alice", "request"), "RequestChanged");
    await Rejected(alice.InvokeAsync("FriendV1", "Bob", "accept"), "RequestChanged");
    await Rejected(alice.InvokeAsync("SendMessageV1", "Bob", "no"), "FriendsOnly");
    await Rejected(alice.InvokeAsync("InviteV1", "Bob"), "FriendsOnly");
    await bob.InvokeAsync("FriendV1", "Alice", "decline");
    await alice.InvokeAsync("FriendV1", "Bob", "request");
    await bob.InvokeAsync("FriendV1", "Alice", "accept");
    Check((await alice.InvokeAsync<SocialInbox>("SocialInboxV1")).Contacts.Single().JustAccepted, "acceptance notification");
    await alice.InvokeAsync("FriendV1", "Bob", "seen");
    await Rejected(alice.InvokeAsync("SendMessageV1", "Bob", new string('a', 501)), "InvalidMessage");
    await alice.InvokeAsync("SendMessageV1", "Bob", "مرحبا");
    await WaitFor("message");
    await bob.InvokeAsync("SignOutV1");
    await alice.InvokeAsync("SendMessageV1", "Bob", "offline");
    await bob.InvokeAsync("SignInV1", "bOB", password, false);
    Check((await bob.InvokeAsync<SocialInbox>("SocialInboxV1")).Contacts.Single().Unread == 2, "offline messages counted");
    Check((await bob.InvokeAsync<ChatLine[]>("MessagesV1", "Alice")).Last().Body == "offline", "history survives login");
    Check((await bob.InvokeAsync<SocialInbox>("SocialInboxV1")).Contacts.Single().Unread == 0, "read clears unread");
    await Rejected(third.InvokeAsync("MessagesV1", "Alice"), "FriendsOnly");
    await Rejected(alice.InvokeAsync("InviteV1", "Bob"), "LobbyRequired");
    var table = await alice.InvokeAsync<LobbySnapshot>("CreateRoom", 1, 3, "Host");
    await alice.InvokeAsync("InviteV1", "Bob");
    await WaitFor("invite");
    await Rejected(alice.InvokeAsync("InviteV1", "Bob"), "AlreadyInvited");
    var invite = (await bob.InvokeAsync<SocialInbox>("SocialInboxV1")).Invites.Single();
    await Rejected(third.InvokeAsync("JoinInviteV1", invite.Id), "InviteExpired");
    await bob.InvokeAsync("DeclineInviteV1", invite.Id);
    Check((await bob.InvokeAsync<SocialInbox>("SocialInboxV1")).Invites.Length == 0, "decline removes invitation");
    await alice.InvokeAsync("InviteV1", "Bob");
    invite = (await bob.InvokeAsync<SocialInbox>("SocialInboxV1")).Invites.Single();
    clock.Advance(TimeSpan.FromMinutes(11));
    await Rejected(bob.InvokeAsync("JoinInviteV1", invite.Id), "InviteExpired");
    await alice.InvokeAsync("InviteV1", "Bob");
    invite = (await bob.InvokeAsync<SocialInbox>("SocialInboxV1")).Invites.Single();
    var joined = await bob.InvokeAsync<LobbySnapshot>("JoinInviteV1", invite.Id);
    Check(joined.Code == table.Code && joined.ReconnectToken != null, "one-tap join includes private seat credentials");
    Check((await alice.InvokeAsync<SocialInbox>("SocialInboxV1")).Contacts.Single().AtTable, "friend is at the same table");
    await Rejected(alice.InvokeAsync("InviteV1", "Bob"), "AlreadyHere");
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    var broadcast = await a.LobbyUpdates.Reader.ReadAsync(timeout.Token);
    while (broadcast.Players.Count != 2) broadcast = await a.LobbyUpdates.Reader.ReadAsync(timeout.Token);
    Check(broadcast.ReconnectToken == null && broadcast.LocalPlayerId == null, "join does not broadcast secrets");
    await Rejected(bob.InvokeAsync("JoinInviteV1", invite.Id), "InviteExpired");
    await alice.InvokeAsync<StartMatchResponseV1>("StartMatchV1");
    await Rejected(alice.InvokeAsync("InviteV1", "Bob"), "LobbyRequired");
    await alice.InvokeAsync("SendMessageV1", "", "table only");
    await WaitFor("table");
    await Rejected(third.InvokeAsync("MessagesV1", ""), "LobbyRequired");
    await bob.InvokeAsync("SendMessageV1", "Alice", "in game");
    Check((await alice.InvokeAsync<ChatLine[]>("MessagesV1", "Bob")).Last().Body == "in game", "in-game DM");
    Check((await bob.InvokeAsync<ChatLine[]>("MessagesV1", "")).Single().Body == "table only", "table thread excludes DMs");
    await alice.InvokeAsync("LeaveRoom");
    await Rejected(bob.InvokeAsync("MessagesV1", ""), "LobbyRequired");
    for (var i = 0; i < 50; i++)
        await Task.WhenAll(alice.InvokeAsync("SendMessageV1", "Bob", $"A{i}"),
                           bob.InvokeAsync("SendMessageV1", "Alice", $"B{i}"));
    var retained = await alice.InvokeAsync<ChatLine[]>("MessagesV1", "Bob");
    Check(retained.Length == 100 && retained.Select(line => line.Body).ToHashSet().SetEquals(
        Enumerable.Range(0, 50).SelectMany(i => new[] { $"A{i}", $"B{i}" })),
        "concurrent sends retain exactly the latest 100 messages across both directions");
    Check((await bob.InvokeAsync<SocialInbox>("SocialInboxV1")).Contacts.Single().Unread == 50,
        "opening history only clears the reader's unread messages");
    await bob.InvokeAsync("FriendV1", "Alice", "remove");
    await Rejected(alice.InvokeAsync("MessagesV1", "Bob"), "FriendsOnly");
    await alice.StopAsync();
    await alice.StartAsync();
    Check(await alice.InvokeAsync<string>("RestoreAccountV1", session.Token) == "Alice", "reconnect preserves account");
    await alice.InvokeAsync("SignOutV1");
    await Rejected(alice.InvokeAsync("RestoreAccountV1", session.Token), "SignInRequired");
}

async Task<GameCommandResponseV1> Submit(
    ClientHarness client,
    GameplayActionTypeV1 action,
    int? first = null,
    int? second = null,
    int? handIndex = null,
    string? targetPlayerId = null,
    int? targetHandIndex = null,
    long? windowId = null,
    int protocolVersion = 1,
    Guid? commandId = null)
{
    var command = new GameplayCommandV1(
        protocolVersion,
        commandId ?? Guid.NewGuid(),
        action,
        first,
        second,
        handIndex,
        targetPlayerId,
        targetHandIndex,
        windowId);
    return await client.Connection.InvokeAsync<GameCommandResponseV1>("SubmitGameplayCommandV1", command);
}

static ClientHarness CreateClient(Uri serverUri)
{
    var connection = new HubConnectionBuilder().WithUrl(new Uri(serverUri, "/hubs/lobby")).Build();
    var publicUpdates = Channel.CreateUnbounded<GamePublicUpdateV1>();
    var privateUpdates = Channel.CreateUnbounded<GamePrivateUpdateV1>();
    var lobbyUpdates = Channel.CreateUnbounded<LobbySnapshot>();
    connection.On<GamePublicUpdateV1>("MatchStartedV1", update => publicUpdates.Writer.TryWrite(update));
    connection.On<GamePublicUpdateV1>("GameStateUpdatedV1", update => publicUpdates.Writer.TryWrite(update));
    connection.On<GamePrivateUpdateV1>("GamePrivateStateUpdatedV1", update => privateUpdates.Writer.TryWrite(update));
    connection.On<LobbySnapshot>("RoomUpdated", update => lobbyUpdates.Writer.TryWrite(update));
    return new ClientHarness(connection, publicUpdates, privateUpdates, lobbyUpdates);
}

static async Task<LobbySnapshot> ReadLobbyUpdate(ClientHarness client, bool paused)
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    while (true)
    {
        var update = await client.LobbyUpdates.Reader.ReadAsync(timeout.Token);
        if (paused ? update.IsPaused : !update.IsPaused && update.Players.All(player => player.IsConnected))
            return update;
    }
}

static async Task<T> ReadUntil<T>(ChannelReader<T> reader, Func<T, bool> predicate)
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    while (true)
    {
        var item = await reader.ReadAsync(timeout.Token);
        if (predicate(item))
            return item;
    }
}

static int FindSeedWithJackAndKingInDrawPile()
{
    for (var candidate = 1; candidate < 100_000; candidate++)
    {
        var nextId = 0;
        var cards = DeckFactory.CreateShuffled(
            1,
            new Random(candidate),
            () => new Guid(++nextId, 0, 0, new byte[8]));
        if (cards[^1].Rank == CardRank.Jack && cards.Skip(8).Any(card => card.Rank == CardRank.King))
            return candidate;
    }

    throw new InvalidOperationException("Could not find a deterministic deck seed.");
}

void Check(bool condition, string description)
{
    if (!condition)
        throw new InvalidOperationException("FAILED: " + description);
    assertions++;
    Console.WriteLine("PASS: " + description);
}

sealed record ClientHarness(
    HubConnection Connection,
    Channel<GamePublicUpdateV1> PublicUpdates,
    Channel<GamePrivateUpdateV1> PrivateUpdates,
    Channel<LobbySnapshot> LobbyUpdates);

sealed class ManualGameClock(DateTimeOffset initialUtc) : IGameClock
{
    private readonly object _sync = new();
    private DateTimeOffset _utcNow = initialUtc.ToUniversalTime();

    public DateTimeOffset UtcNow
    {
        get
        {
            lock (_sync)
                return _utcNow;
        }
    }

    public void Advance(TimeSpan duration)
    {
        lock (_sync)
            _utcNow = _utcNow.Add(duration);
    }
}
