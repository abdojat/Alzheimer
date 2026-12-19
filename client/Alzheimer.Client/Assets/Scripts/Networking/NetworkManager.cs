using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Alzheimer.Client.Networking
{
    public enum ConnectionState { Disconnected, Connecting, Negotiating, Handshaking, Connected, Recovering, Disconnecting, Failed }
    public enum LobbyOperation { Idle, Creating, Joining, Starting, Leaving }

    public sealed partial class NetworkManager : MonoBehaviour, INetworkService
    {
        private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan InvocationTimeout = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan PingInterval = TimeSpan.FromSeconds(10);

        public static NetworkManager Instance { get; private set; }

        public bool IsConnecting => Volatile.Read(ref _connecting) != 0;
        public bool IsConnected => Volatile.Read(ref _connected) != 0;
        public event Action<string> StatusChanged;
        public event Action<ConnectionState> ConnectionStateChanged;
        public event Action<Guid, string> CommandFailed;
        public event Action<int[]> AuthorizedHandReveal;
        private long _revealSequence;
        private long _revealedSequence;
        private GameEventV1[] _revealEvents;
        public ConnectionState State { get; private set; }
        public LobbyOperation Operation { get; private set; }
        public bool HasCoherentState => IsConnected && State != ConnectionState.Recovering
            && Lobby != null && !string.IsNullOrEmpty(LocalPlayerId)
            && PublicGame != null && PrivateGame != null && PublicSequence == PrivateSequence
            && ReferenceEquals(PublicGame, PrivateGame.Public);
        private Guid? _activeCommand;
        private float _inconsistentSince;
        private bool _destroyed;
        private GamePublicUpdateV1 _earlyPublic;
        private GamePrivateUpdateV1 _earlyPrivate;
        private void SetConnectionState(ConnectionState state)
        {
            State = state;
            ClientDiagnostics.Record("connection", state + ";generation=" + _generation);
            Notify(ConnectionStateChanged, state);
        }
        public event Action<LobbySnapshotV1> LobbyChanged;
        public event Action<PublicGameViewV1> PublicStateChanged;
        public event Action<GamePublicUpdateV1> PublicTransitionReceived;
        private long _motionSequence;
        private int _roomEpoch;
        private string _retiredRoomCode;
        public event Action<PlayerGameViewV1> PrivateStateChanged;
        public event Action<Guid> CommandAccepted;
        public event Action<string> CommandRejected;
        public event Action RoomClosed;

        public LobbySnapshotV1 Lobby { get; private set; }
        public PublicGameViewV1 PublicGame { get; private set; }
        public PlayerGameViewV1 PrivateGame { get; private set; }
        public string LocalPlayerId { get; private set; }
        public long PublicSequence { get; private set; }
        public long PrivateSequence { get; private set; }
        public long? LastCommandSequence { get; private set; }
        private PlayerGameViewV1 _acknowledgedView;
        private GameEventV1[] _acknowledgedEvents;
        public bool LastCommandWasIncorrectThrow => Array.Exists(_acknowledgedEvents ?? Array.Empty<GameEventV1>(),
            e => e != null && e.PlayerId == LocalPlayerId && e.Type == GameEventTypeV1.IncorrectReactionThrow);
        public bool IsAcknowledgedCardCurrent(int index)
        {
            if (_acknowledgedView?.Public?.RoundNumber != PrivateGame?.Public?.RoundNumber
                || index < 0 || index >= (_acknowledgedView?.OwnHand?.Length ?? 0)
                || index >= (PrivateGame?.OwnHand?.Length ?? 0)) return false;
            var acknowledged = _acknowledgedView.OwnHand[index]?.KnownCard;
            var current = PrivateGame.OwnHand[index]?.KnownCard;
            return acknowledged != null && current != null
                && !string.IsNullOrEmpty(current.PhysicalCardId)
                && current.PhysicalCardId == acknowledged.PhysicalCardId;
        }
        private DateTimeOffset _serverClockAnchor = DateTimeOffset.UtcNow;
        private long _serverClockTick = System.Diagnostics.Stopwatch.GetTimestamp();
        public DateTimeOffset ServerUtcNow => _serverClockAnchor + TimeSpan.FromSeconds(
            (System.Diagnostics.Stopwatch.GetTimestamp() - _serverClockTick) / (double)System.Diagnostics.Stopwatch.Frequency);

        private readonly ConcurrentQueue<Action> _mainThreadActions = new ConcurrentQueue<Action>();
        private readonly object _pendingSync = new object();
        private readonly object _connectionSync = new object();
        private readonly Dictionary<string, TaskCompletionSource<JToken>> _pending =
            new Dictionary<string, TaskCompletionSource<JToken>>();
        private readonly SemaphoreSlim _sendGate = new SemaphoreSlim(1, 1);
        private ClientWebSocket _socket;
        private CancellationTokenSource _cancellation;
        private HttpClient _http;
        private int _connected;
        private int _connecting;
        private long _invocationNumber;
        private int _generation;
        private int _queuedActions;
        private int _queueOverflow;
        private string _reconnectRoomCode;
        private string _reconnectPlayerId;
        private string _reconnectToken;
        private string _serverUrl;
        private bool _applicationPaused;
        private float? _reconnectAt;
        private int _reconnectAttempts;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            ClientDiagnostics.Install();
            DontDestroyOnLoad(gameObject);
            _reconnectRoomCode = PlayerPrefs.GetString("Alzheimer.Reconnect.RoomCode", "");
            _reconnectPlayerId = PlayerPrefs.GetString("Alzheimer.Reconnect.PlayerId", "");
            _reconnectToken = PlayerPrefs.GetString("Alzheimer.Reconnect.Token", "");
        }

        private void Update()
        {
            if (Interlocked.Exchange(ref _queueOverflow, 0) != 0)
            {
                ClientDiagnostics.Record("queue-overflow", "session-retired");
                Disconnect();
            }
            for (var processed = 0; processed < 128 && _mainThreadActions.TryDequeue(out var action); processed++)
            {
                Interlocked.Decrement(ref _queuedActions);
                try
                {
                    action();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    if (exception is InvalidOperationException || exception is JsonException) Disconnect();
                }
            }
            if (!_applicationPaused && _reconnectAt is float retryAt && Time.realtimeSinceStartup >= retryAt)
            {
                _reconnectAt = null;
                Connect(_serverUrl);
            }
        }

        private void LateUpdate()
        {
            if (!IsConnected || State == ConnectionState.Recovering || PublicGame == null || HasCoherentState)
            { _inconsistentSince = 0; return; }
            if (_inconsistentSince == 0) _inconsistentSince = Time.realtimeSinceStartup;
            if (Time.realtimeSinceStartup - _inconsistentSince > 15)
                RecoverConnection("Game state became inconsistent.");
        }

        private void OnApplicationPause(bool paused)
        {
            _applicationPaused = paused;
            if (paused)
            {
                DisconnectSocketForRecovery();
                _reconnectAt = null;
                _reconnectAttempts = 0;
                SetConnectionState(ConnectionState.Disconnected);
            }
            else if (CanRecover && !IsConnected && !IsConnecting)
            {
                Connect(_serverUrl);
            }
        }
        private void OnApplicationFocus(bool focused)
        {
            if (focused && !_applicationPaused && !IsConnected && !IsConnecting
                && !_reconnectAt.HasValue && CanRecover)
                Connect(_serverUrl);
        }
        private void OnApplicationQuit() { DisconnectSocketForRecovery(); }

        private void OnDestroy()
        {
            _destroyed = true;
            if (Instance == this)
                Instance = null;

            Interlocked.Increment(ref _generation);
            DisconnectSocket();
        }

        public void Connect(string serverUrl)
        {
            if (_applicationPaused || _reconnectAt.HasValue)
                return;
            if (string.IsNullOrWhiteSpace(serverUrl))
            {
                RunOnMainThread(() => ReportStatus("Server URL is unavailable."));
                return;
            }

            if (IsConnected)
            {
                RunOnMainThread(() => ReportStatus("Already connected."));
                return;
            }

            if (Interlocked.CompareExchange(ref _connecting, 1, 0) != 0)
            {
                RunOnMainThread(() => ReportStatus("Connection is already in progress."));
                return;
            }

            _serverUrl = serverUrl.Trim();
            if (string.IsNullOrEmpty(_reconnectToken))
                ClearSessionState();
            SetConnectionState(ConnectionState.Connecting);
            _ = ConnectAsync(serverUrl.Trim());
        }

        private async Task ConnectAsync(string serverUrl)
        {
            var generation = Interlocked.Increment(ref _generation);
            var cancellation = new CancellationTokenSource();
            var connectionToken = cancellation.Token;
            var http = new HttpClient { Timeout = RequestTimeout };
            var socket = new ClientWebSocket();
            var handshake = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            lock (_connectionSync)
            {
                if (generation != Volatile.Read(ref _generation))
                {
                    cancellation.Dispose();
                    http.Dispose();
                    socket.Dispose();
                    if (generation == Volatile.Read(ref _generation)) Interlocked.Exchange(ref _connecting, 0);
                    return;
                }

                _cancellation = cancellation;
                _http = http;
                _socket = socket;
            }

            try
            {
                RunOnMainThread(() => SetConnectionState(ConnectionState.Negotiating), generation);
                var hubUrl = GetHubUrl(serverUrl);
                var negotiateUrl = hubUrl + "/negotiate?negotiateVersion=1";
                using (var negotiateRequest = new HttpRequestMessage(HttpMethod.Post, negotiateUrl))
                {
                    negotiateRequest.Content = new StringContent("{}", Encoding.UTF8, "application/json");
                    using (var response = await http.SendAsync(negotiateRequest, connectionToken).ConfigureAwait(false))
                    {
                        if (response.Headers.Date.HasValue)
                        {
                            var serverTime = response.Headers.Date.Value;
                            var tick = System.Diagnostics.Stopwatch.GetTimestamp();
                            RunOnMainThread(() => { _serverClockAnchor = serverTime; _serverClockTick = tick; }, generation);
                        }
                        var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        if (!response.IsSuccessStatusCode)
                            throw new InvalidOperationException("Server negotiate failed (" + (int)response.StatusCode + ").");

                        var negotiate = JsonConvert.DeserializeObject<NegotiateResponseV1>(body);
                        if (negotiate == null || string.IsNullOrWhiteSpace(negotiate.ConnectionToken))
                            throw new InvalidOperationException("Server returned an invalid negotiate response.");

                        using (var connectTimeout = CancellationTokenSource.CreateLinkedTokenSource(connectionToken))
                        {
                            connectTimeout.CancelAfter(TimeSpan.FromSeconds(30));
                            await socket.ConnectAsync(GetWebSocketUri(hubUrl, negotiate.ConnectionToken, negotiate.AccessToken),
                                connectTimeout.Token).ConfigureAwait(false);
                        }
                        RunOnMainThread(() => SetConnectionState(ConnectionState.Handshaking), generation);

                        _ = ReceiveAsync(socket, connectionToken, generation, handshake);
                        await SendFrameAsync(socket, "{\"protocol\":\"json\",\"version\":1}\u001e", connectionToken)
                            .ConfigureAwait(false);

                        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(connectionToken))
                        {
                            timeout.CancelAfter(RequestTimeout);
                            await WaitForTaskAsync(handshake.Task, timeout.Token).ConfigureAwait(false);
                        }
                    }
                }

                lock (_connectionSync)
                {
                    if (generation != Volatile.Read(ref _generation))
                        return;
                    if (_socket != socket || _cancellation != cancellation || socket.State != WebSocketState.Open)
                        throw new InvalidOperationException("Connection closed during the SignalR handshake.");
                    Volatile.Write(ref _connected, 1);
                }

                var resuming = CanRecover;
                RunOnMainThread(() =>
                {
                    SetConnectionState(resuming ? ConnectionState.Recovering : ConnectionState.Connected);
                    if (_accountToken != null) _ = RestoreAccountAsync();
                    ReportStatus(resuming ? "Reconnecting..." : "Connected to server.");
                }, generation);
                if (resuming)
                    _ = ResumeSessionAsync(generation);
                _ = SendPingLoopAsync(socket, connectionToken, generation);
            }
            catch (OperationCanceledException)
            {
                if (CleanupConnection(generation))
                    RunOnMainThread(() => RecoverConnection("Connection cancelled."), generation);
            }
            catch (Exception exception)
            {
                if (CleanupConnection(generation))
                    RunOnMainThread(() => RecoverConnection("Connection failed: " + exception.Message), generation);
            }
            finally
            {
                if (generation == Volatile.Read(ref _generation)) Interlocked.Exchange(ref _connecting, 0);
            }
        }

        private static string GetHubUrl(string serverUrl)
        {
            if (!Uri.TryCreate(serverUrl, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new InvalidOperationException("Server URL must use http or https.");

            var path = uri.AbsolutePath.TrimEnd('/');
            if (!path.EndsWith("/hubs/lobby", StringComparison.OrdinalIgnoreCase))
                path += "/hubs/lobby";

            var builder = new UriBuilder(uri)
            {
                Path = path,
                Query = "",
                Fragment = ""
            };
            return builder.Uri.ToString().TrimEnd('/');
        }

        private static Uri GetWebSocketUri(string hubUrl, string connectionToken, string accessToken)
        {
            var builder = new UriBuilder(hubUrl)
            {
                Scheme = hubUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? "wss" : "ws",
                Query = "id=" + Uri.EscapeDataString(connectionToken)
            };

            if (!string.IsNullOrEmpty(accessToken))
                builder.Query += "&access_token=" + Uri.EscapeDataString(accessToken);

            return builder.Uri;
        }

        public void Disconnect()
        {
            _reconnectAt = null;
            _reconnectAttempts = 0;
            Interlocked.Increment(ref _generation);
            SetConnectionState(ConnectionState.Disconnecting);
            DisconnectSocket();
            Interlocked.Exchange(ref _connecting, 0);
            HandleServerRoomClosed();
            SetConnectionState(ConnectionState.Disconnected);
            RunOnMainThread(() => ReportStatus("Disconnected."));
        }

        private void DisconnectSocket()
        {
            ClientWebSocket socket;
            CancellationTokenSource cancellation;
            HttpClient http;
            lock (_connectionSync)
            {
                socket = _socket;
                cancellation = _cancellation;
                http = _http;
                _socket = null;
                _cancellation = null;
                _http = null;
                Volatile.Write(ref _connected, 0);
                FailPending();
            }
            cancellation?.Cancel();
            socket?.Dispose();
            http?.Dispose();
            cancellation?.Dispose();
        }

        private bool CleanupConnection(int generation)
        {
            ClientWebSocket socket;
            CancellationTokenSource cancellation;
            HttpClient http;
            lock (_connectionSync)
            {
                if (generation != Volatile.Read(ref _generation))
                    return false;

                if (_socket == null && _cancellation == null && _http == null)
                    return false;

                socket = _socket;
                cancellation = _cancellation;
                http = _http;
                _socket = null;
                _cancellation = null;
                _http = null;
                Volatile.Write(ref _connected, 0);
                FailPending();
            }
            cancellation?.Cancel();
            socket?.Dispose();
            http?.Dispose();
            cancellation?.Dispose();
            return true;
        }

        private void ClearSessionState()
        {
            _roomEpoch++;
            ClientDiagnostics.Record("session", "generation=" + _generation + ";epoch=" + _roomEpoch);
            Operation = LobbyOperation.Idle;
            _activeCommand = null;
            LastCommandSequence = null;
            _acknowledgedView = null;
            _acknowledgedEvents = null;
            _revealSequence = 0; _revealedSequence = 0; _revealEvents = null;
            _inconsistentSince = 0;
            _earlyPublic = null;
            _earlyPrivate = null;
            if (Lobby != null) _retiredRoomCode = Lobby.Code;
            Lobby = null;
            PublicGame = null;
            PrivateGame = null;
            LocalPlayerId = null;
            PublicSequence = 0;
            _motionSequence = 0;
            PrivateSequence = 0;
        }

        public void CreateRoom(string playerName, int deckCount, int maxPlayers)
        {
            if (!BeginLobbyOperation(LobbyOperation.Creating)) return;
            _ = InvokeLobbyAsync("CreateRoom", new object[] { deckCount, maxPlayers, playerName });
        }

        public void JoinRoom(string code, string playerName)
        {
            if (!BeginLobbyOperation(LobbyOperation.Joining)) return;
            _ = InvokeLobbyAsync("JoinRoom", new object[] { (code ?? "").Trim().ToUpperInvariant(), playerName });
        }

        private void SaveReconnectCredential(LobbySnapshotV1 lobby)
        {
            if (lobby == null
                || string.IsNullOrEmpty(lobby.LocalPlayerId)
                || string.IsNullOrEmpty(lobby.ReconnectToken))
                return;
            _reconnectRoomCode = lobby.Code;
            _reconnectPlayerId = lobby.LocalPlayerId;
            _reconnectToken = lobby.ReconnectToken;
            PlayerPrefs.SetString("Alzheimer.Reconnect.RoomCode", _reconnectRoomCode);
            PlayerPrefs.SetString("Alzheimer.Reconnect.PlayerId", _reconnectPlayerId);
            PlayerPrefs.SetString("Alzheimer.Reconnect.Token", _reconnectToken);
            PlayerPrefs.Save();
        }

        private void ClearReconnectCredential()
        {
            _reconnectRoomCode = "";
            _reconnectPlayerId = "";
            _reconnectToken = "";
            PlayerPrefs.DeleteKey("Alzheimer.Reconnect.RoomCode");
            PlayerPrefs.DeleteKey("Alzheimer.Reconnect.PlayerId");
            PlayerPrefs.DeleteKey("Alzheimer.Reconnect.Token");
            PlayerPrefs.Save();
        }

        private bool CanRecover => !string.IsNullOrEmpty(_serverUrl)
            && !string.IsNullOrEmpty(_reconnectRoomCode)
            && !string.IsNullOrEmpty(_reconnectPlayerId)
            && !string.IsNullOrEmpty(_reconnectToken);

        private async Task ResumeSessionAsync(int generation)
        {
            try
            {
                var request = new ReconnectSessionRequestV1
                {
                    RoomCode = _reconnectRoomCode,
                    PlayerId = _reconnectPlayerId,
                    ReconnectToken = _reconnectToken
                };
                var response = await InvokeAsync<ReconnectSessionResponseV1>(
                    "ResumeSessionV1",
                    new object[] { request }).ConfigureAwait(false);
                RunOnMainThread(() => ApplyResumeResponse(response), generation);
            }
            catch (Exception exception)
            {
                RunOnMainThread(() => RecoverConnection("Reconnection failed: " + exception.Message), generation);
            }
        }

        private void ApplyResumeResponse(ReconnectSessionResponseV1 response)
        {
            if (!CanRecover || State != ConnectionState.Recovering)
                return;
            if (response?.ErrorCode is "SessionExpired" or "InvalidReconnectCredential" or "InvalidReconnectRequest")
            {
                HandleServerRoomClosed();
                SetConnectionState(ConnectionState.Connected);
                ReportStatus(response.ErrorCode);
                return;
            }
            if (response == null || !response.Accepted || response.Lobby == null || !response.StateSequence.HasValue)
            {
                RecoverConnection(response?.ErrorCode ?? "ReconnectionFailed");
                return;
            }

            var lobby = response.Lobby;
            lobby.LocalPlayerId = lobby.LocalPlayerId ?? _reconnectPlayerId;
            lobby.ReconnectToken = response.ReconnectToken;
            SaveReconnectCredential(lobby);
            _reconnectAttempts = 0;
            _retiredRoomCode = null;
            Lobby = lobby;
            LocalPlayerId = lobby.LocalPlayerId;
            SetConnectionState(ConnectionState.Connected);
            Notify(LobbyChanged, lobby);
            ApplyPublicState(response.StateSequence.Value, response.PublicView);
            ApplyPrivateState(response.StateSequence.Value, response.PrivateView);
            ApplyBufferedGameUpdates();
            ReportStatus("Connection restored.");
        }

        private void RecoverConnection(string reason)
        {
            DisconnectSocketForRecovery();
            if (CanRecover && _reconnectAttempts < 6)
            {
                _reconnectAt = Time.realtimeSinceStartup + (1 << _reconnectAttempts++);
                SetConnectionState(ConnectionState.Recovering);
                ReportStatus("Reconnecting...");
                return;
            }

            HandleServerRoomClosed();
            SetConnectionState(ConnectionState.Failed);
            ReportStatus(reason);
        }

        private void DisconnectSocketForRecovery()
        {
            Interlocked.Increment(ref _generation);
            DisconnectSocket();
            Interlocked.Exchange(ref _connecting, 0);
            Interlocked.Exchange(ref _connected, 0);
            ClearSessionState();
        }

        public void LeaveRoom()
        {
            if (Operation == LobbyOperation.Leaving) return;
            // Retire local state immediately so delayed callbacks cannot revive a departed match.
            if (State == ConnectionState.Recovering || !IsConnected)
            {
                Disconnect();
                return;
            }
            ClearReconnectCredential();
            ClearSessionState();
            Notify(LobbyChanged, (LobbySnapshotV1)null);
            Notify(RoomClosed);
            Operation = LobbyOperation.Leaving;
            _ = InvokeVoidAsync("LeaveRoom", Array.Empty<object>());
        }

        private bool BeginLobbyOperation(LobbyOperation operation)
        {
            if (!IsConnected || State == ConnectionState.Recovering || Operation != LobbyOperation.Idle ||
                (Lobby != null && operation != LobbyOperation.Starting) ||
                (operation == LobbyOperation.Starting && Lobby == null))
            { ReportRejection("Connection or room operation unavailable."); return false; }
            Operation = operation;
            return true;
        }

        private async Task InvokeLobbyAsync(string target, object[] arguments)
        {
            var generation = Volatile.Read(ref _generation);
            var epoch = _roomEpoch;
            try
            {
                var lobby = await InvokeAsync<LobbySnapshotV1>(target, arguments).ConfigureAwait(false);
                if (lobby == null)
                    throw new InvalidOperationException("Server returned an empty lobby response.");

                RunOnMainThread(() =>
                {
                    if (epoch != _roomEpoch) return;
                    Operation = LobbyOperation.Idle;
                    _retiredRoomCode = null;
                    Lobby = lobby;
                    LocalPlayerId = lobby.LocalPlayerId;
                    SaveReconnectCredential(lobby);
                    Notify(LobbyChanged, lobby);
                    ApplyBufferedGameUpdates();
                }, generation);
            }
            catch (Exception exception)
            {
                RunOnMainThread(() =>
                {
                    if (epoch != _roomEpoch) return;
                    if (target == "JoinInviteV1" && exception.Message.Contains("InviteExpired"))
                    {
                        Operation = LobbyOperation.Idle;
                        Notify(SocialChanged, "InviteExpired");
                        return;
                    }
                    Disconnect();
                    ReportRejection(GetErrorMessage(exception));
                }, generation);
            }
        }

        private bool AwaitingMembership => State == ConnectionState.Recovering
            || Operation == LobbyOperation.Creating || Operation == LobbyOperation.Joining;

        private void ApplyBufferedGameUpdates()
        {
            var earlyPublic = _earlyPublic;
            var earlyPrivate = _earlyPrivate;
            _earlyPublic = null;
            _earlyPrivate = null;
            if (earlyPublic != null && BelongsToLocalRoom(earlyPublic.View))
                ApplyPublicTransition(earlyPublic);
            if (earlyPrivate != null && BelongsToLocalRoom(earlyPrivate.View.Public))
                ApplyPrivateState(earlyPrivate.Sequence, earlyPrivate.View);
        }

        private async Task InvokeVoidAsync(string target, object[] arguments)
        {
            var generation = Volatile.Read(ref _generation);
            var leavingRoomCode = Lobby?.Code;
            try
            {
                await InvokeAsync<JToken>(target, arguments).ConfigureAwait(false);
                if (target == "LeaveRoom")
                    RunOnMainThread(() =>
                    {
                        if (Lobby != null && Lobby.Code != leavingRoomCode) return;
                        ClearSessionState();
                        Notify(LobbyChanged, (LobbySnapshotV1)null);
                        ReportStatus("Left room. Create or join another table.");
                    }, generation);
            }
            catch (Exception exception)
            {
                RunOnMainThread(() => { Disconnect(); ReportRejection(GetErrorMessage(exception)); }, generation);
            }
        }

        public void StartMatch()
        {
            if (!BeginLobbyOperation(LobbyOperation.Starting)) return;
            _ = InvokeStartMatchAsync();
        }

        private async Task InvokeStartMatchAsync()
        {
            var generation = Volatile.Read(ref _generation);
            var roomEpoch = _roomEpoch;
            try
            {
                var response = await InvokeAsync<StartMatchResponseV1>("StartMatchV1", Array.Empty<object>())
                    .ConfigureAwait(false);
                if (response == null)
                    throw new InvalidOperationException("Server returned an empty start response.");

                RunOnMainThread(() =>
                {
                    if (roomEpoch != _roomEpoch) return;
                    Operation = LobbyOperation.Idle;
                    if (!response.Accepted)
                    {
                        ReportRejection(response.ErrorCode ?? "StartMatchRejected");
                        return;
                    }
                    if (response.PublicView != null)
                        ApplyPublicState(response.StateSequence ?? 0, response.PublicView);
                    if (response.PrivateView != null)
                        ApplyPrivateState(response.StateSequence ?? 0, response.PrivateView);
                }, generation);
            }
            catch (Exception exception)
            {
                RunOnMainThread(() => { if (roomEpoch != _roomEpoch) return; Disconnect(); ReportRejection(GetErrorMessage(exception)); }, generation);
            }
        }

        public void SubmitCommand(GameplayCommandV1 command)
        {
            if (command == null)
            {
                RunOnMainThread(() => ReportRejection("InvalidCommand"));
                return;
            }

            if (!HasCoherentState || _activeCommand.HasValue)
            { Notify(CommandFailed, command.CommandId, "StateUnavailable"); return; }
            _activeCommand = command.CommandId;
            ClientDiagnostics.Record("command", command.CommandId + ";action=" + command.Action + ";public=" + PublicSequence + ";private=" + PrivateSequence);
            _ = InvokeCommandAsync(command);
        }

        private async Task InvokeCommandAsync(GameplayCommandV1 command)
        {
            var generation = Volatile.Read(ref _generation);
            var roomEpoch = _roomEpoch;
            try
            {
                var response = await InvokeAsync<GameCommandResponseV1>(
                    "SubmitGameplayCommandV1",
                    new object[] { command }).ConfigureAwait(false);
                if (response == null)
                    throw new InvalidOperationException("Server returned an empty command response.");

                RunOnMainThread(() => ApplyCommandResponse(command, response, roomEpoch), generation);
            }
            catch (Exception exception)
            {
                RunOnMainThread(() =>
                {
                    if (roomEpoch != _roomEpoch || _activeCommand != command.CommandId) return;
                    ClientDiagnostics.Record("command-unknown", command.CommandId + ";exception=" + exception.GetType().Name);
                    _activeCommand = null;
                    // Timeout/send failure leaves the server outcome unknown; no automatic retry.
                    RecoverConnection(GetErrorMessage(exception));
                    Notify(CommandFailed, command.CommandId, GetErrorMessage(exception));
                }, generation);
            }
        }

        private void ApplyCommandResponse(GameplayCommandV1 command, GameCommandResponseV1 response, int epoch)
        {
            if (epoch != _roomEpoch || _activeCommand != command.CommandId) return;
            if (response.ProtocolVersion != 1 || response.CommandId != command.CommandId)
            { Disconnect(); return; }
            _activeCommand = null;
            LastCommandSequence = response.StateSequence;
            _acknowledgedView = response.PrivateView != null && BelongsToLocalRoom(response.PrivateView.Public)
                ? response.PrivateView : null;
            _acknowledgedEvents = _acknowledgedView != null ? response.Events : null;
            try
            {
                ClientDiagnostics.Record("response", command.CommandId + ";accepted=" + response.Accepted + ";sequence=" + response.StateSequence);
                if (response.StateSequence.HasValue)
                {
                    if (response.PublicView != null && BelongsToLocalRoom(response.PublicView))
                        ApplyPublicState(response.StateSequence.Value, response.PublicView);
                    if (response.PrivateView != null && BelongsToLocalRoom(response.PrivateView.Public))
                        ApplyPrivateState(response.StateSequence.Value, response.PrivateView);
                    ObserveRevealEvents(response.StateSequence.Value, response.Events);
                    TryAcknowledgedReactionReveal();
                }
            }
            finally
            {
                if (response.Accepted) Notify(CommandAccepted, command.CommandId);
                else
                {
                    Notify(CommandFailed, command.CommandId, response.ErrorCode ?? "CommandRejected");
                    ReportRejection(response.ErrorCode ?? "CommandRejected");
                }
            }
        }

        private async Task<T> InvokeAsync<T>(string target, object[] arguments)
        {
            ClientWebSocket socket;
            CancellationToken token;
            lock (_connectionSync)
            {
                socket = _socket;
                token = _cancellation == null ? CancellationToken.None : _cancellation.Token;
            }

            if (!IsConnected || socket == null || socket.State != WebSocketState.Open || !token.CanBeCanceled)
                throw new InvalidOperationException("Not connected.");

            var invocationId = Interlocked.Increment(ref _invocationNumber).ToString(CultureInfo.InvariantCulture);
            var source = new TaskCompletionSource<JToken>(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (_pendingSync)
                _pending.Add(invocationId, source);

            var invocation = new Dictionary<string, object>
            {
                ["type"] = 1,
                ["invocationId"] = invocationId,
                ["target"] = target,
                ["arguments"] = arguments
            };

            try
            {
                await SendFrameAsync(socket, JsonConvert.SerializeObject(invocation) + "\u001e", token)
                    .ConfigureAwait(false);
                JToken result;
                using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
                {
                    timeout.CancelAfter(InvocationTimeout);
                    await WaitForTaskAsync(source.Task, timeout.Token).ConfigureAwait(false);
                    result = await source.Task.ConfigureAwait(false);
                }
                if (result == null || result.Type == JTokenType.Null)
                    return default(T);
                return result.ToObject<T>();
            }
            catch
            {
                lock (_pendingSync)
                {
                    if (_pending.Remove(invocationId))
                        source.TrySetCanceled();
                }
                throw;
            }
        }

        private async Task SendFrameAsync(ClientWebSocket socket, string frame, CancellationToken cancellation)
        {
            using var sendTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            sendTimeout.CancelAfter(RequestTimeout);
            cancellation = sendTimeout.Token;
            var bytes = Encoding.UTF8.GetBytes(frame);
            await _sendGate.WaitAsync(cancellation).ConfigureAwait(false);
            try
            {
                if (socket.State != WebSocketState.Open)
                    throw new InvalidOperationException("Not connected.");

                await socket.SendAsync(
                    new ArraySegment<byte>(bytes),
                    WebSocketMessageType.Text,
                    true,
                    cancellation).ConfigureAwait(false);
            }
            finally
            {
                _sendGate.Release();
            }
        }

        private async Task CloseOutputAsync(ClientWebSocket socket, string reason, CancellationToken token)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(3));
            await _sendGate.WaitAsync(timeout.Token).ConfigureAwait(false);
            try { await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Closing", timeout.Token).ConfigureAwait(false); }
            finally { _sendGate.Release(); }
        }

        private async Task ReceiveAsync(
            ClientWebSocket socket,
            CancellationToken cancellation,
            int generation,
            TaskCompletionSource<bool> handshake)
        {
            var buffer = new byte[4096];
            var parser = new SignalRFrameParser();
            var closeReason = "Connection closed by server.";
            try
            {
                while (!cancellation.IsCancellationRequested)
                {
                    var received = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellation)
                        .ConfigureAwait(false);
                    if (received.MessageType == WebSocketMessageType.Close)
                    {
                        if (!string.IsNullOrEmpty(received.CloseStatusDescription))
                            closeReason = received.CloseStatusDescription;
                        if (socket.State == WebSocketState.CloseReceived)
                            await CloseOutputAsync(socket, closeReason, cancellation).ConfigureAwait(false);
                        break;
                    }
                    if (received.MessageType != WebSocketMessageType.Text)
                        throw new InvalidOperationException("SignalR JSON transport received a non-text WebSocket message.");

                    var closeReceived = false;
                    foreach (var frame in parser.Append(buffer, received.Count))
                    {
                        if (string.IsNullOrWhiteSpace(frame))
                            continue;
                        if (!ProcessFrame(frame, handshake, generation, out var serverCloseReason))
                        {
                            closeReason = serverCloseReason;
                            closeReceived = true;
                            break;
                        }
                    }

                    if (closeReceived)
                    {
                        if (socket.State == WebSocketState.Open)
                            await CloseOutputAsync(socket, closeReason, cancellation).ConfigureAwait(false);
                        break;
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                closeReason = "Connection lost: " + exception.Message;
                handshake.TrySetException(exception);
            }
            finally
            {
                if (!handshake.Task.IsCompleted)
                {
                    if (cancellation.IsCancellationRequested)
                        handshake.TrySetCanceled();
                    else
                        handshake.TrySetException(new InvalidOperationException(closeReason));
                }
                if (!cancellation.IsCancellationRequested)
                    HandleConnectionEnded(generation, closeReason);
            }
        }

        private bool ProcessFrame(
            string frame,
            TaskCompletionSource<bool> handshake,
            int generation,
            out string closeReason)
        {
            closeReason = "Connection closed by server.";
            if (!handshake.Task.IsCompleted)
            {
                try
                {
                    var acknowledgement = JObject.Parse(frame);
                    var error = acknowledgement.Value<string>("error");
                    if (!string.IsNullOrEmpty(error))
                    {
                        var exception = new InvalidOperationException("SignalR handshake failed: " + error);
                        handshake.TrySetException(exception);
                        closeReason = exception.Message;
                        return false;
                    }

                    handshake.TrySetResult(true);
                    return true;
                }
                catch (Exception exception)
                {
                    handshake.TrySetException(new InvalidOperationException("Invalid SignalR handshake response.", exception));
                    closeReason = "Invalid SignalR handshake response.";
                    return false;
                }
            }

            try
            {
                var message = JObject.Parse(frame);
                var type = message.Value<int?>("type");
                if (!type.HasValue)
                    throw new InvalidOperationException("SignalR message has no type.");

                if (type.Value == 3)
                {
                    CompleteInvocation(message);
                    return true;
                }
                if (type.Value == 6)
                    return true;
                if (type.Value == 7)
                {
                    closeReason = message.Value<string>("error") ?? "SignalR server closed the connection.";
                    return false;
                }
                if (type.Value != 1)
                    return true;

                ProcessServerInvocation(message, generation);
            }
            catch (Exception exception)
            {
                RunOnMainThread(() => ReportStatus("Protocol error: " + exception.Message), generation);
                closeReason = "Invalid server protocol message.";
                return false;
            }

            return true;
        }

        private void CompleteInvocation(JObject message)
        {
            var invocationId = message.Value<string>("invocationId");
            if (string.IsNullOrEmpty(invocationId))
                return;

            TaskCompletionSource<JToken> source;
            lock (_pendingSync)
            {
                if (!_pending.TryGetValue(invocationId, out source))
                    return;
                _pending.Remove(invocationId);
            }

            var error = message.Value<string>("error");
            if (!string.IsNullOrEmpty(error))
                source.TrySetException(new InvalidOperationException(error));
            else
                source.TrySetResult(message["result"]);
        }

        private void ProcessServerInvocation(JObject message, int generation)
        {
            var target = message.Value<string>("target");
            var arguments = message["arguments"] as JArray;
            if (string.IsNullOrEmpty(target)) return;
            if (target == "SocialChangedV1" && arguments?.Count == 1)
            {
                var kind = arguments[0].Value<string>();
                RunOnMainThread(() => { if (AccountName != null) Notify(SocialChanged, kind); }, generation);
                return;
            }
            if (target == "RoomClosed")
            {
                RunOnMainThread(HandleServerRoomClosed, generation);
                return;
            }
            if (target != "RoomUpdated" && target != "MatchStartedV1" && target != "GameStateUpdatedV1"
                && target != "GamePrivateStateUpdatedV1") return;
            if (arguments == null || arguments.Count != 1 || arguments[0].Type == JTokenType.Null)
                throw new InvalidOperationException("Invalid event arguments: " + target);

            if (target == "RoomUpdated")
            {
                var lobby = arguments[0].ToObject<LobbySnapshotV1>();
                if (lobby == null)
                    throw new InvalidOperationException("Server sent an empty lobby update.");

                RunOnMainThread(() =>
                {
                    if (Lobby == null || lobby.Code != Lobby.Code || string.IsNullOrEmpty(LocalPlayerId)) return;
                    if (!string.IsNullOrEmpty(LocalPlayerId))
                        lobby.LocalPlayerId = LocalPlayerId;
                    Lobby = lobby;
                    Notify(LobbyChanged, lobby);
                }, generation);
            }
            else if (target == "MatchStartedV1" || target == "GameStateUpdatedV1")
            {
                var update = arguments[0].ToObject<GamePublicUpdateV1>();
                if (update == null || update.ProtocolVersion != 1 || update.View == null)
                    throw new InvalidOperationException("Server sent an invalid public game update.");
                RunOnMainThread(() =>
                {
                    if (AwaitingMembership)
                    { if (_earlyPublic == null || update.Sequence > _earlyPublic.Sequence) _earlyPublic = update; return; }
                    if (BelongsToLocalRoom(update.View)) ApplyPublicTransition(update);
                }, generation);
            }
            else if (target == "GamePrivateStateUpdatedV1")
            {
                var update = arguments[0].ToObject<GamePrivateUpdateV1>();
                if (update == null || update.ProtocolVersion != 1 || update.View == null)
                    throw new InvalidOperationException("Server sent an invalid private game update.");
                RunOnMainThread(() =>
                {
                    if (AwaitingMembership)
                    { if (_earlyPrivate == null || update.Sequence > _earlyPrivate.Sequence) _earlyPrivate = update; return; }
                    if (BelongsToLocalRoom(update.View.Public)) ApplyPrivateState(update.Sequence, update.View);
                }, generation);
            }
        }

        private async Task SendPingLoopAsync(ClientWebSocket socket, CancellationToken cancellation, int generation)
        {
            try
            {
                while (!cancellation.IsCancellationRequested)
                {
                    await Task.Delay(PingInterval, cancellation).ConfigureAwait(false);
                    await SendFrameAsync(socket, "{\"type\":6}\u001e", cancellation).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                HandleConnectionEnded(generation, "Connection lost: " + exception.Message);
            }
        }

        private static async Task WaitForTaskAsync(Task task, CancellationToken cancellation)
        {
            var cancellationTask = Task.Delay(Timeout.Infinite, cancellation);
            if (await Task.WhenAny(task, cancellationTask).ConfigureAwait(false) != task)
                throw new OperationCanceledException(cancellation);
            await task.ConfigureAwait(false);
        }

        private void HandleConnectionEnded(int generation, string reason)
        {
            RunOnMainThread(() =>
            {
                if (CleanupConnection(generation))
                    RecoverConnection(reason);
            }, generation);
        }

        private void FailPending()
        {
            TaskCompletionSource<JToken>[] pending;
            lock (_pendingSync)
            {
                pending = new TaskCompletionSource<JToken>[_pending.Count];
                _pending.Values.CopyTo(pending, 0);
                _pending.Clear();
            }

            foreach (var source in pending)
                source.TrySetCanceled();
        }

        private bool BelongsToLocalRoom(PublicGameViewV1 view)
        {
            return !string.IsNullOrEmpty(LocalPlayerId) && view?.Players != null
                && Array.Exists(view.Players, player => player != null && player.PlayerId == LocalPlayerId);
        }

        private void HandleServerRoomClosed()
        {
            _reconnectAt = null;
            _reconnectAttempts = 0;
            ClearReconnectCredential();
            ClearSessionState();
            FailPending();
            Notify(LobbyChanged, (LobbySnapshotV1)null);
            Notify(RoomClosed);
        }

        private void ApplyPublicTransition(GamePublicUpdateV1 update)
        {
            // Broadcast can arrive after the invocation has already applied this snapshot.
            // A separate sequence gate delivers each motion once in either ordering.
            var obsolete = update.Sequence < PublicSequence;
            ApplyPublicState(update.Sequence, update.View);
            ObserveRevealEvents(update.Sequence, update.Events);
            if (obsolete || update.Sequence <= _motionSequence) return;
            _motionSequence = update.Sequence;
            Notify(PublicTransitionReceived, update);
        }

        private void ApplyPublicState(long sequence, PublicGameViewV1 view)
        {
            if (view == null || sequence <= PublicSequence)
                return;
            ValidatePublicView(view);
            PublicSequence = sequence;
            PublicGame = view;
            ClientDiagnostics.Record("snapshot", "phase=" + view.Phase + ";public=" + PublicSequence + ";private=" + PrivateSequence + ";epoch=" + _roomEpoch);
            Notify(PublicStateChanged, view);
        }

        private void ApplyPrivateState(long sequence, PlayerGameViewV1 view)
        {
            if (view == null || sequence <= PrivateSequence || sequence < PublicSequence)
                return;
            ValidatePublicView(view.Public);
            var local = Array.Find(view.Public.Players, p => p.PlayerId == LocalPlayerId);
            if (local == null || view.OwnHand == null || view.OwnHand.Length != local.HandCount)
                throw new InvalidOperationException("Invalid private hand projection.");
            for (var i = 0; i < view.OwnHand.Length; i++)
            {
                if (view.OwnHand[i] == null || view.OwnHand[i].HandIndex != i)
                    throw new InvalidOperationException("Invalid private hand slot.");
                ValidateCard(view.OwnHand[i].KnownCard);
            }
            ValidateCard(view.PendingDrawnCard);
            PrivateSequence = sequence;
            PrivateGame = view;
            // A private projection contains a complete authoritative public projection.
            // Publish both properties before notifying UI, in either arrival order.
            if (sequence >= PublicSequence)
            {
                var changed = !ReferenceEquals(PublicGame, view.Public);
                PublicSequence = sequence;
                PublicGame = view.Public;
                if (changed) Notify(PublicStateChanged, PublicGame);
            }
            ClientDiagnostics.Record("private-snapshot", "phase=" + view.Public.Phase + ";public=" + PublicSequence + ";private=" + PrivateSequence + ";epoch=" + _roomEpoch);
            Notify(PrivateStateChanged, view);
            TryAuthorizedReveal();
            TryAcknowledgedReactionReveal();
        }

        private void TryAcknowledgedReactionReveal()
        {
            if (!HasCoherentState || !LastCommandSequence.HasValue || LastCommandSequence.Value <= _revealedSequence) return;
            var indices = new List<int>();
            foreach (var e in _acknowledgedEvents ?? Array.Empty<GameEventV1>())
                if (e != null && e.PlayerId == LocalPlayerId && e.Type == GameEventTypeV1.IncorrectReactionThrow
                    && e.HandIndex.HasValue && IsAcknowledgedCardCurrent(e.HandIndex.Value)) indices.Add(e.HandIndex.Value);
            if (indices.Count == 0) return;
            _revealedSequence = LastCommandSequence.Value;
            Notify(AuthorizedHandReveal, indices.ToArray());
        }

        private void ObserveRevealEvents(long sequence, GameEventV1[] events)
        {
            if (events == null || sequence < PrivateSequence || sequence < _revealSequence) return;
            _revealSequence = sequence; _revealEvents = events;
            TryAuthorizedReveal();
        }

        private void TryAuthorizedReveal()
        {
            if (!HasCoherentState || _revealSequence != PrivateSequence || _revealSequence <= _revealedSequence) return;
            var indices = new List<int>();
            foreach (var ev in _revealEvents ?? Array.Empty<GameEventV1>())
                if (ev != null && ev.PlayerId == LocalPlayerId && ev.Type == GameEventTypeV1.IncorrectReactionThrow
                    && ev.HandIndex.HasValue && ev.HandIndex.Value >= 0 && ev.HandIndex.Value < PrivateGame.OwnHand.Length
                    && PrivateGame.OwnHand[ev.HandIndex.Value].KnownCard != null)
                    indices.Add(ev.HandIndex.Value);
            if (indices.Count == 0) return;
            _revealedSequence = _revealSequence;
            Notify(AuthorizedHandReveal, indices.ToArray());
        }

        private static void Notify<T>(Action<T> handlers, T value)
        {
            if (handlers == null) return;
            foreach (Action<T> handler in handlers.GetInvocationList())
            {
                try { handler(value); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
        }

        private void ReportStatus(string value) => Notify(StatusChanged, value);
        private void ReportRejection(string value) => Notify(CommandRejected, value);
        private static void Notify(Action handlers)
        {
            if (handlers == null) return;
            foreach (Action handler in handlers.GetInvocationList())
            { try { handler(); } catch (Exception exception) { Debug.LogException(exception); } }
        }
        private static void Notify<T1, T2>(Action<T1, T2> handlers, T1 first, T2 second)
        {
            if (handlers == null) return;
            foreach (Action<T1, T2> handler in handlers.GetInvocationList())
            { try { handler(first, second); } catch (Exception exception) { Debug.LogException(exception); } }
        }

        private static void ValidatePublicView(PublicGameViewV1 view)
        {
            if (view == null || !Enum.IsDefined(typeof(GamePhaseV1), view.Phase)
                || view.Players == null || view.Players.Length < 2 || view.Players.Length > 10
                || view.DeckCount < 1 || view.DeckCount > 4
                || view.DrawPileCount < 0 || view.DrawPileCount > 216
                || (view.DiscardPile?.Length ?? 0) > 216)
                throw new InvalidOperationException("Invalid public projection.");
            var ids = new HashSet<string>();
            var total = view.DrawPileCount + (view.DiscardPile?.Length ?? 0);
            foreach (var player in view.Players)
            {
                if (player == null || string.IsNullOrEmpty(player.PlayerId) || !ids.Add(player.PlayerId)
                    || player.HandCount < 0 || player.HandCount > 216)
                    throw new InvalidOperationException("Invalid player projection.");
                total += player.HandCount;
            }
            if (total > view.DeckCount * 54) throw new InvalidOperationException("Invalid total card count projection.");
            foreach (var card in view.DiscardPile ?? Array.Empty<CardViewV1>())
            { if (card == null) throw new InvalidOperationException("Invalid discard."); ValidateCard(card); }
            var result = view.LastCompletedRound;
            if (result != null)
            {
                if ((result.Scores?.Length ?? 0) > 10 || (result.RevealedHands?.Length ?? 0) > 10)
                    throw new InvalidOperationException("Invalid round results.");
                foreach (var hand in result.RevealedHands ?? Array.Empty<RoundEndHandViewV1>())
                {
                    if (hand == null || (hand.Cards?.Length ?? 0) > 216) throw new InvalidOperationException("Invalid revealed hand.");
                    foreach (var card in hand.Cards ?? Array.Empty<CardViewV1>()) ValidateCard(card);
                }
            }
        }

        private static void ValidateCard(CardViewV1 card)
        {
            if (card != null && (string.IsNullOrWhiteSpace(card.PhysicalCardId)
                || !Enum.IsDefined(typeof(CardRankV1), card.Rank) || !Enum.IsDefined(typeof(CardSuitV1), card.Suit)))
                throw new InvalidOperationException("Invalid card projection.");
        }

        private void RunOnMainThread(Action action, int? generation = null)
        {
            if (_destroyed) return;
            if (Interlocked.Increment(ref _queuedActions) > 2048)
            {
                Interlocked.Decrement(ref _queuedActions);
                Interlocked.Exchange(ref _queueOverflow, 1);
                return;
            }
            var owningGeneration = generation ?? Volatile.Read(ref _generation);
            _mainThreadActions.Enqueue(() =>
            {
                if (owningGeneration != Volatile.Read(ref _generation))
                    return;
                action();
            });
        }

        private static string GetErrorMessage(Exception exception)
        {
            return exception.InnerException?.Message ?? exception.Message;
        }
    }
}
