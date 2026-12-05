using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Net;
using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Alzheimer.Client.Networking;
using Alzheimer.Client.UI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Alzheimer.Client.Tests
{
    public class FinalTurnTransportTests
    {
        // Controlled wire fixture: tests Android UI/transport, not engine scoring correctness.
        [UnityTest]
        public IEnumerator FinalDrawClickResolvesThroughWireToResults()
        {
            var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 18764);
            listener.Start();
            var commands = new ConcurrentQueue<GameplayActionV1>();
            var closeRoom = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var view = new PublicGameViewV1 { Phase = GamePhaseV1.FinalPhase, RoundNumber = 1,
                DeckCount = 1,
                ActivePlayerId = "host", HostPlayerId = "host", CallerId = "guest", IsFinalTurnMode = true,
                DrawPileCount = 40, Players = new[] {
                    new PublicPlayerViewV1 { PlayerId = "host", DisplayName = "Host", HandCount = 1 },
                    new PublicPlayerViewV1 { PlayerId = "guest", DisplayName = "Guest", HandCount = 1 } } };
            var own = new PlayerGameViewV1 { Public = view, OwnHand = new[] { new CardSlotViewV1 { HandIndex = 0 } } };
            var worker = Task.Run(async () =>
            {
                using var request = await listener.AcceptTcpClientAsync();
                var requestHeaders = await ReadHeaders(request.GetStream());
                var lengthText = System.Text.RegularExpressions.Regex.Match(requestHeaders, "Content-Length: (\\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Groups[1].Value;
                if (int.TryParse(lengthText, out var length))
                {
                    var body = new byte[length]; var offset = 0;
                    while (offset < length) { var count = await request.GetStream().ReadAsync(body, offset, length - offset); if (count == 0) break; offset += count; }
                }
                var data = Encoding.UTF8.GetBytes("{\"negotiateVersion\":1,\"connectionToken\":\"fixture\"}");
                var header = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: " + data.Length + "\r\nConnection: close\r\n\r\n");
                await request.GetStream().WriteAsync(header, 0, header.Length);
                await request.GetStream().WriteAsync(data, 0, data.Length); request.Close();
                using var upgrade = await listener.AcceptTcpClientAsync();
                var headers = await ReadHeaders(upgrade.GetStream());
                var key = System.Text.RegularExpressions.Regex.Match(headers, "Sec-WebSocket-Key: (.+)\r", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Groups[1].Value.Trim();
                using var sha = System.Security.Cryptography.SHA1.Create();
                var accept = Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
                var response = Encoding.ASCII.GetBytes("HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " + accept + "\r\n\r\n");
                await upgrade.GetStream().WriteAsync(response, 0, response.Length);
                using var ws = WebSocket.CreateFromStream(upgrade.GetStream(), true, null, TimeSpan.FromSeconds(30));
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                var parser = new SignalRFrameParser(); var buffer = new byte[4096]; var sequence = 1L;
                async Task Send(object value)
                {
                    var bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(value) + "\u001e");
                    await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, timeout.Token);
                }
                while (!timeout.IsCancellationRequested)
                {
                    var read = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), timeout.Token);
                    if (read.MessageType == WebSocketMessageType.Close) break;
                    foreach (var frame in parser.Append(buffer, read.Count))
                    {
                        var message = JObject.Parse(frame);
                        if (message["protocol"] != null) { await Send(new { }); continue; }
                        if (message.Value<int>("type") != 1) continue;
                        var command = message["arguments"][0].ToObject<GameplayCommandV1>();
                        commands.Enqueue(command.Action);
                        var rejected = sequence == 1;
                        if (rejected) view.DrawPileCount = 39;
                        else if (command.Action == GameplayActionV1.DrawCard)
                        {
                            view.Phase = GamePhaseV1.AwaitingDrawResolution;
                            own.PendingDrawnCard = new CardViewV1 { PhysicalCardId = "draw", Rank = CardRankV1.Five, Suit = CardSuitV1.Hearts };
                            own.AvailableDrawResolutions = new[] { DrawResolutionOptionV1.Discard };
                        }
                        else if (command.Action == GameplayActionV1.DiscardDrawnCard)
                        { own.PendingDrawnCard = null; view.Phase = GamePhaseV1.AwaitingPostResolutionDecision; own.CanEndTurn = true; }
                        else if (command.Action == GameplayActionV1.EndTurn)
                        { view.Phase = GamePhaseV1.RoundCompleted; view.LastCompletedRound = new RoundCompletionViewV1 {
                            RoundNumber = 1, Reason = RoundCompletionReasonV1.FinalTurnsCompleted,
                            Scores = Array.Empty<PlayerRoundScoreViewV1>(), RevealedHands = Array.Empty<RoundEndHandViewV1>() }; }
                        await Send(new { type = 3, invocationId = message.Value<string>("invocationId"), result = new GameCommandResponseV1 {
                            ProtocolVersion = 1, CommandId = command.CommandId, Accepted = !rejected, ErrorCode = rejected ? "StaleAction" : null,
                            StateSequence = ++sequence, PublicView = view, PrivateView = own } });
                        if (command.Action == GameplayActionV1.EndTurn)
                        {
                            await closeRoom.Task;
                            await Send(new { type = 1, target = "RoomClosed", arguments = Array.Empty<object>() });
                            await ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "fixture complete", timeout.Token);
                        }
                    }
                }
            });
            var manager = NetworkManager.Instance ?? new GameObject("TransportTestNetwork").AddComponent<NetworkManager>();
            var status = "starting";
            void OnStatus(string value) { status = value; }
            manager.StatusChanged += OnStatus;
            var root = new GameObject("FinalDrawUI", typeof(RectTransform));
            try
            {
                manager.Disconnect(); manager.Connect("http://localhost:18764");
                yield return Wait(() => manager.IsConnected || worker.IsFaulted || manager.State == ConnectionState.Failed, "handshake");
                Assert.That(worker.IsFaulted, Is.False, worker.Exception?.ToString());
                Assert.That(manager.IsConnected, Is.True, status);
                Set(manager, "LocalPlayerId", "host"); Set(manager, "Lobby", new LobbySnapshotV1 { Code = "123456" });
                Call(manager, "ApplyPrivateState", 1L, own);
                var screen = root.AddComponent<GameTableScreen>(); screen.Initialize(root);
                var pile = (Text)typeof(GameTableScreen).GetField("_drawPileLabel", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(screen);
                Assert.That(pile.transform.parent.GetComponent<Button>().interactable, Is.True);
                pile.transform.parent.GetComponent<Button>().onClick.Invoke();
                pile.transform.parent.GetComponent<Button>().onClick.Invoke(); // Duplicate input cannot send another command.
                yield return Wait(() => manager.PublicSequence == 2, "rejection; " + status);
                Assert.That(manager.PublicGame.DrawPileCount, Is.EqualTo(39), "Rejection must apply its authoritative snapshot");
                Assert.That(pile.transform.parent.GetComponent<Button>().interactable, Is.True);
                pile.transform.parent.GetComponent<Button>().onClick.Invoke();
                yield return Wait(() => manager.PublicSequence == 3, "draw");
                Click(root, "DISCARD DRAWN"); yield return Wait(() => manager.PublicSequence == 4, "discard");
                Click(root, "END TURN"); yield return Wait(() => manager.PublicSequence == 5, "end turn");
                Assert.That(manager.PublicGame.LastCompletedRound, Is.Not.Null);
                Assert.That(commands.ToArray(), Is.EqualTo(new[] { GameplayActionV1.DrawCard, GameplayActionV1.DrawCard, GameplayActionV1.DiscardDrawnCard, GameplayActionV1.EndTurn }));
                closeRoom.TrySetResult(true);
                yield return Wait(() => manager.Lobby == null, "RoomClosed wire dispatch");
                Assert.That(manager.PrivateGame, Is.Null);
                Assert.That(manager.PublicGame, Is.Null);
                Assert.That(pile.transform.parent.GetComponent<Button>().interactable, Is.False);
                foreach (var card in root.GetComponentsInChildren<CardView>()) Assert.That(card.IsRevealed, Is.False);
                yield return Wait(() => !manager.IsConnected && manager.State == ConnectionState.Failed, "clean server Close");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root); manager.Disconnect(); listener.Stop();
                closeRoom.TrySetResult(true);
                manager.StatusChanged -= OnStatus;
                _ = worker.ContinueWith(t => { var observed = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
            }
        }
        static async Task<string> ReadHeaders(System.IO.Stream stream)
        {
            var header = new StringBuilder(); var one = new byte[1];
            while (header.Length < 8192)
            {
                if (await stream.ReadAsync(one, 0, 1) == 0) throw new System.IO.EndOfStreamException();
                header.Append((char)one[0]);
                if (header.ToString().EndsWith("\r\n\r\n")) return header.ToString();
            }
            throw new InvalidOperationException("Fixture header too large");
        }
        static void Set(object target, string name, object value) => target.GetType().GetProperty(name).GetSetMethod(true).Invoke(target, new[] { value });
        static void Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, args);
        static void Click(GameObject root, string name)
        {
            foreach (var button in root.GetComponentsInChildren<Button>())
                if (button.name == name) { Assert.That(button.interactable, Is.True); button.onClick.Invoke(); return; }
            Assert.Fail("Missing action " + name);
        }
        static IEnumerator Wait(Func<bool> predicate, string stage)
        {
            var deadline = Time.realtimeSinceStartup + 15;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(predicate(), Is.True, "Wire fixture timed out: " + stage);
        }
    }
}
