using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Net.Http;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Alzheimer.Client.Networking;
using Alzheimer.Client.UI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Alzheimer.Client.Tests
{
    public class LiveFinalTurnTests
    {
        [UnityTest]
        public IEnumerator ActualTableCompletesFinalTurnAgainstProductionEngine()
        {
            var args = Environment.GetCommandLineArgs(); var index = Array.IndexOf(args, "-testServerUrl");
            var url = index >= 0 && index + 1 < args.Length ? args[index + 1] : Environment.GetEnvironmentVariable("ALZHEIMER_TEST_SERVER_URL");
            if (string.IsNullOrEmpty(url)) Assert.Ignore("Supply -testServerUrl for the real hub/engine UI regression.");
            var manager = NetworkManager.Instance ?? new GameObject("LiveTestNetwork").AddComponent<NetworkManager>();
            using var guest = new Peer();
            try
            {
                manager.Disconnect(); manager.Connect(url);
                yield return Until(() => manager.IsConnected, "host transport");
                manager.CreateRoom("Android UI host", 1, 2);
                yield return Until(() => manager.Lobby != null && manager.LocalPlayerId != null, "host membership");
                var connect = guest.Connect(url); yield return TaskDone(connect);
                var join = guest.Invoke<LobbySnapshotV1>("JoinRoom", manager.Lobby.Code, "Wire guest"); yield return TaskDone(join);
                SceneManager.LoadScene("GameTable"); yield return null; yield return null;
                manager.StartMatch();
                yield return Until(() => manager.HasCoherentState && manager.PublicGame.Phase == GamePhaseV1.WaitingForInitialPeeks, "start");
                var screen = UnityEngine.Object.FindAnyObjectByType<GameTableScreen>();
                var table = screen.GetComponentInChildren<RoundTableLayout>();
                var cards = table.Seats[manager.LocalPlayerId].Cards;
                cards[0].GetComponent<Button>().onClick.Invoke(); cards[1].GetComponent<Button>().onClick.Invoke();
                Click(screen, "PEEK TWO CARDS");
                yield return Until(() => manager.PrivateGame.OwnHand[0].KnownCard != null, "UI initial peek");
                var peek = GameplayCommandV1.Create(GameplayActionV1.PeekInitialCards); peek.FirstHandIndex = 0; peek.SecondHandIndex = 1;
                yield return GuestCommand(guest, peek);
                yield return Until(() => manager.HasCoherentState && manager.PublicGame.Phase == GamePhaseV1.AwaitingDraw, "host turn");
                Draw(screen);
                yield return Until(() => manager.HasCoherentState && manager.PrivateGame.PendingDrawnCard != null, "ordinary draw");
                Click(screen, "DISCARD DRAWN");
                yield return Until(() => manager.HasCoherentState && manager.PrivateGame.CanEndTurn, "ordinary resolution");
                Click(screen, "END TURN");
                yield return Until(() => manager.HasCoherentState && manager.PublicGame.ReactionWindowId.HasValue, "reaction");
                var window = manager.PublicGame.ReactionWindowId.Value;
                Click(screen, "REACTION DONE");
                var done = GameplayCommandV1.Create(GameplayActionV1.MarkReactionDone); done.ReactionWindowId = window;
                yield return GuestCommand(guest, done);
                yield return Until(() => manager.HasCoherentState && manager.PublicGame.Phase == GamePhaseV1.AwaitingDraw
                    && manager.PublicGame.ActivePlayerId != manager.LocalPlayerId, "guest turn");
                yield return GuestCommand(guest, GameplayCommandV1.Create(GameplayActionV1.DrawCard));
                yield return GuestCommand(guest, GameplayCommandV1.Create(GameplayActionV1.DiscardDrawnCard));
                yield return GuestCommand(guest, GameplayCommandV1.Create(GameplayActionV1.CallAlzheimer));
                yield return Until(() => manager.HasCoherentState && manager.PublicGame.Phase == GamePhaseV1.FinalPhase, "Android final turn");
                // Dismiss the actual call dialog before interacting with the table.
                foreach (var button in screen.GetComponentsInChildren<Button>())
                    if (button.name == "InformationPopup") button.onClick.Invoke();
                Draw(screen);
                yield return Until(() => manager.HasCoherentState && manager.PrivateGame.PendingDrawnCard != null, "UI final draw");
                Click(screen, "DISCARD DRAWN");
                yield return Until(() => manager.HasCoherentState && manager.PrivateGame.CanEndTurn, "UI final discard");
                Click(screen, "END TURN");
                yield return Until(() => manager.HasCoherentState && manager.PublicGame.LastCompletedRound != null, "engine scoring");
                var result = manager.PublicGame.LastCompletedRound;
                Assert.That(result.Reason, Is.EqualTo(RoundCompletionReasonV1.FinalTurnsCompleted));
                Assert.That(result.Scores.Length, Is.EqualTo(2)); Assert.That(result.RevealedHands.Length, Is.EqualTo(2));
                Assert.That(screen.GetComponentInChildren<RoundResultsPanel>().Panel.activeSelf, Is.True);
                guest.Dispose();
                yield return Until(() => manager.Lobby == null && manager.PrivateGame == null, "real RoomClosed");
                Assert.That(table.ReactionDropTarget, Is.Not.Null);
            }
            finally { manager.Disconnect(); }
        }

        static void Draw(GameTableScreen screen)
        {
            foreach (var button in screen.GetComponentsInChildren<Button>())
                if (button.name == "Draw Pile") { Assert.That(button.interactable, Is.True); button.onClick.Invoke(); return; }
            Assert.Fail("Draw pile missing");
        }
        static void Click(GameTableScreen screen, string name)
        {
            foreach (var button in screen.GetComponentsInChildren<Button>())
                if (button.name == name) { Assert.That(button.interactable, Is.True, name); button.onClick.Invoke(); return; }
            Assert.Fail("Action missing: " + name);
        }
        static IEnumerator Until(Func<bool> condition, string stage)
        {
            var deadline = Time.realtimeSinceStartup + 20;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(condition(), Is.True, stage);
        }
        static IEnumerator TaskDone(Task task)
        {
            yield return Until(() => task.IsCompleted, "peer request");
            if (task.IsFaulted) Assert.Fail(task.Exception.ToString());
            Assert.That(task.IsCanceled, Is.False);
        }
        static IEnumerator GuestCommand(Peer guest, GameplayCommandV1 command)
        {
            var task = guest.Invoke<GameCommandResponseV1>("SubmitGameplayCommandV1", command);
            yield return TaskDone(task); Assert.That(task.Result.Accepted, Is.True, task.Result.ErrorCode);
        }

        sealed class Peer : IDisposable
        {
            readonly ClientWebSocket _socket = new ClientWebSocket();
            readonly CancellationTokenSource _stop = new CancellationTokenSource(TimeSpan.FromMinutes(3));
            readonly ConcurrentDictionary<string, TaskCompletionSource<JToken>> _pending = new ConcurrentDictionary<string, TaskCompletionSource<JToken>>();
            readonly TaskCompletionSource<bool> _handshake = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            int _number; bool _disposed;
            public async Task Connect(string url)
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
                using var response = await http.PostAsync(url + "/hubs/lobby/negotiate?negotiateVersion=1", new StringContent("{}"));
                response.EnsureSuccessStatusCode();
                var token = JObject.Parse(await response.Content.ReadAsStringAsync()).Value<string>("connectionToken");
                await _socket.ConnectAsync(new Uri(url.Replace("http://", "ws://").Replace("https://", "wss://") + "/hubs/lobby?id=" + Uri.EscapeDataString(token)), _stop.Token);
                _ = Receive(); await Send(new { protocol = "json", version = 1 });
                await _handshake.Task;
            }
            async Task Send(object message)
            {
                var bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(message) + "\u001e");
                await _socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, _stop.Token);
            }
            public async Task<T> Invoke<T>(string target, params object[] arguments)
            {
                var id = Interlocked.Increment(ref _number).ToString();
                var source = new TaskCompletionSource<JToken>(TaskCreationOptions.RunContinuationsAsynchronously);
                _pending[id] = source;
                await Send(new { type = 1, invocationId = id, target, arguments });
                using var registration = _stop.Token.Register(() => source.TrySetCanceled());
                var result = await source.Task; return result.ToObject<T>();
            }
            async Task Receive()
            {
                var bytes = new byte[8192]; var parser = new SignalRFrameParser();
                try
                {
                    while (!_stop.IsCancellationRequested)
                    {
                        var read = await _socket.ReceiveAsync(new ArraySegment<byte>(bytes), _stop.Token);
                        if (read.MessageType == WebSocketMessageType.Close) break;
                        foreach (var frame in parser.Append(bytes, read.Count))
                        {
                            var message = JObject.Parse(frame);
                            if (!_handshake.Task.IsCompleted) { _handshake.TrySetResult(true); continue; }
                            if (message.Value<int>("type") != 3) continue;
                            if (!_pending.TryRemove(message.Value<string>("invocationId"), out var source)) continue;
                            if (message["error"] != null) source.TrySetException(new InvalidOperationException(message.Value<string>("error")));
                            else source.TrySetResult(message["result"]);
                        }
                    }
                }
                catch (Exception e) { _handshake.TrySetException(e); foreach (var item in _pending.Values) item.TrySetException(e); }
            }
            public void Dispose() { if (_disposed) return; _disposed = true; _stop.Cancel(); _socket.Dispose(); }
        }
    }
}
