using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Alzheimer.Client.Game;
using Alzheimer.Client.Networking;
using Alzheimer.Client.UI;

namespace Alzheimer.Client.Tests
{
    public sealed class SceneBootstrapPlayModeTests
    {
        [UnityTest]
        public IEnumerator RepeatedMenuAndTableTransitionsKeepOneUiStack()
        {
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;

            AssertSceneUi("MainMenu");
            AssertNetworkSubscriptionsBounded();

            for (var i = 0; i < 6; i++)
            {
                SceneManager.LoadScene(i % 2 == 0 ? "GameTable" : "MainMenu");
                yield return null;
                yield return null;

                AssertSceneUi(SceneManager.GetActiveScene().name);
                AssertNetworkSubscriptionsBounded();
            }

            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;

            AssertSceneUi("MainMenu");
            AssertNetworkSubscriptionsBounded();
        }

        [UnityTest]
        public IEnumerator EventSystemUsesInputSystemUiModuleOnce()
        {
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;

            var eventSystems = UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
            Assert.That(eventSystems, Has.Length.EqualTo(1));

            var modules = eventSystems[0].GetComponents<InputSystemUIInputModule>();
            Assert.That(modules, Has.Length.EqualTo(1),
                "InputSystemUIInputModule should be the only UI input module.");
            Assert.That(eventSystems[0].GetComponent<BaseInputModule>(), Is.SameAs(modules[0]));
        }

        [Test]
        public void GameplayActionsSerializeAsTheServerEnumNumbers()
        {
            var expectedNames = new[]
            {
                "PeekInitialCards", "DrawCard", "DiscardDrawnCard", "ReplaceHandCard",
                "ActivateDrawnAbility", "ResolveJackAbility", "ResolveQueenAbility",
                "ResolveKingAbility", "CallAlzheimer", "EndTurn", "ThrowReactionCard",
                "MarkReactionDone"
            };

            for (var value = 0; value < expectedNames.Length; value++)
            {
                var action = (GameplayActionV1)value;
                Assert.That(action.ToString(), Is.EqualTo(expectedNames[value]));
                var json = JObject.Parse(JsonConvert.SerializeObject(GameplayCommandV1.Create(action)));
                Assert.That(json["action"].Type, Is.EqualTo(JTokenType.Integer));
                Assert.That((int)json["action"], Is.EqualTo(value));
                Assert.That(json.ToObject<GameplayCommandV1>().Action, Is.EqualTo(action));
            }
        }

        [Test]
        public void ProjectionEnumsUseTheServerNumericValues()
        {
            var publicJson = JObject.Parse(JsonConvert.SerializeObject(new PublicGameViewV1
            {
                Phase = GamePhaseV1.AwaitingPostResolutionDecision
            }));
            Assert.That((int)publicJson["phase"], Is.EqualTo(4));

            var privateJson = JObject.Parse(JsonConvert.SerializeObject(new PlayerGameViewV1
            {
                AvailableDrawResolutions = new[]
                {
                    DrawResolutionOptionV1.Discard,
                    DrawResolutionOptionV1.Replace,
                    DrawResolutionOptionV1.ActivateAbility
                }
            }));
            Assert.That(privateJson["availableDrawResolutions"].ToObject<int[]>(), Is.EqualTo(new[] { 0, 1, 2 }));

            var cardJson = JObject.Parse(JsonConvert.SerializeObject(new CardViewV1
            {
                Rank = CardRankV1.Queen,
                Suit = CardSuitV1.Hearts
            }));
            Assert.That((int)cardJson["rank"], Is.EqualTo(12));
            Assert.That((int)cardJson["suit"], Is.EqualTo(3));
        }

        [Test]
        public void RoundAndQueenProjectionsSerializeWithServerFieldNamesAndEnumValues()
        {
            var view = new PublicGameViewV1
            {
                QueenReactionTargets = new QueenReactionTargetsViewV1
                {
                    QueenRank = CardRankV1.Queen,
                    SelectedCardRank = CardRankV1.Seven,
                    FinalTopCard = new CardViewV1
                    {
                        PhysicalCardId = "queen-target",
                        Rank = CardRankV1.Seven,
                        Suit = CardSuitV1.Hearts
                    }
                },
                RequiredFinalTurnPlayerIds = new[] { "p1", "p2" },
                PendingFinalTurnPlayerIds = new[] { "p2" },
                LastCompletedRound = new RoundCompletionViewV1
                {
                    RoundNumber = 3,
                    Reason = RoundCompletionReasonV1.DrawPileExhausted,
                    CallerId = "p1",
                    Scores = new[]
                    {
                        new PlayerRoundScoreViewV1
                        {
                            PlayerId = "p1",
                            BaseScore = 12,
                            AdjustedRoundScore = 12,
                            CumulativeScore = 42
                        }
                    },
                    RevealedHands = new[]
                    {
                        new RoundEndHandViewV1
                        {
                            PlayerId = "p1",
                            Cards = new[]
                            {
                                new CardViewV1
                                {
                                    PhysicalCardId = "revealed-card",
                                    Rank = CardRankV1.Seven,
                                    Suit = CardSuitV1.Hearts
                                }
                            }
                        }
                    },
                    RequiredFinalTurnPlayerIds = new[] { "p1", "p2" },
                    PendingFinalTurnPlayerIds = new[] { "p2" }
                }
            };

            var json = JObject.Parse(JsonConvert.SerializeObject(view));
            Assert.That((int)json["queenReactionTargets"]["queenRank"], Is.EqualTo(12));
            Assert.That((int)json["queenReactionTargets"]["selectedCardRank"], Is.EqualTo(7));
            Assert.That(json["queenReactionTargets"]["finalTopCard"]["physicalCardId"].Value<string>(),
                Is.EqualTo("queen-target"));
            Assert.That(json["requiredFinalTurnPlayerIds"].ToObject<string[]>(), Is.EqualTo(new[] { "p1", "p2" }));

            var completedRound = json["lastCompletedRound"];
            Assert.That((int)completedRound["reason"], Is.EqualTo(1));
            Assert.That(completedRound["roundNumber"].Value<int>(), Is.EqualTo(3));
            Assert.That(completedRound["scores"][0]["baseScore"].Value<int>(), Is.EqualTo(12));
            Assert.That(completedRound["scores"][0]["adjustedRoundScore"].Value<int>(), Is.EqualTo(12));
            Assert.That(completedRound["scores"][0]["cumulativeScore"].Value<int>(), Is.EqualTo(42));
            Assert.That(completedRound["revealedHands"][0]["cards"][0]["rank"].Value<int>(), Is.EqualTo(7));
            Assert.That(completedRound["pendingFinalTurnPlayerIds"].ToObject<string[]>(), Is.EqualTo(new[] { "p2" }));

            var roundTrip = json.ToObject<PublicGameViewV1>();
            Assert.That(roundTrip.LastCompletedRound.Reason, Is.EqualTo(RoundCompletionReasonV1.DrawPileExhausted));
            Assert.That(roundTrip.LastCompletedRound.Scores[0].AdjustedRoundScore, Is.EqualTo(12));
            Assert.That(roundTrip.LastCompletedRound.RevealedHands[0].Cards[0].PhysicalCardId,
                Is.EqualTo("revealed-card"));
            Assert.That(roundTrip.QueenReactionTargets.FinalTopCard.Rank, Is.EqualTo(CardRankV1.Seven));
        }

        [Test]
        public void ReactionThrowCommandCarriesHandPositionWindowAndFreshCommandId()
        {
            var first = GameplayCommandV1.CreateReactionThrow(2, 43);
            var second = GameplayCommandV1.CreateReactionThrow(2, 43);
            var json = JObject.Parse(JsonConvert.SerializeObject(first));

            Assert.That(first.Action, Is.EqualTo(GameplayActionV1.ThrowReactionCard));
            Assert.That(first.HandIndex, Is.EqualTo(2));
            Assert.That(first.ReactionWindowId, Is.EqualTo(43));
            Assert.That(first.CommandId, Is.Not.EqualTo(Guid.Empty));
            Assert.That(second.CommandId, Is.Not.EqualTo(first.CommandId));
            Assert.That(json["action"].Value<int>(), Is.EqualTo((int)GameplayActionV1.ThrowReactionCard));
            Assert.That(json["handIndex"].Value<int>(), Is.EqualTo(2));
            Assert.That(json["reactionWindowId"].Value<long>(), Is.EqualTo(43));
            Assert.That(json["targetPlayerId"], Is.Null);
        }

        [Test]
        public void ReactionUiShowsQueenRanksAndLocksThrowingAfterDoneOrDeadline()
        {
            var manager = GetNetworkManager(out var created);
            var root = new GameObject("ReactionScreen", typeof(RectTransform));
            try
            {
                manager.Disconnect();
                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                var publicView = CreatePublicView(GamePhaseV1.AwaitingReactionResolution);
                publicView.ReactionWindowId = 12;
                publicView.ReactionDeadlineUtc = DateTimeOffset.UtcNow.AddSeconds(25);
                publicView.DiscardPile = new[]
                {
                    new CardViewV1 { Rank = CardRankV1.Seven, Suit = CardSuitV1.Hearts }
                };
                publicView.QueenReactionTargets = new QueenReactionTargetsViewV1
                {
                    QueenRank = CardRankV1.Queen,
                    SelectedCardRank = CardRankV1.Seven,
                    FinalTopCard = publicView.DiscardPile[0]
                };
                var privateView = new PlayerGameViewV1
                {
                    Public = publicView,
                    OwnHand = new[] { new CardSlotViewV1 { HandIndex = 0 } }
                };
                SetPrivateProperty(manager, nameof(NetworkManager.PublicGame), publicView);
                SetPrivateProperty(manager, nameof(NetworkManager.PrivateGame), privateView);

                var screen = root.AddComponent<GameTableScreen>();
                screen.Initialize(root);
                InvokePrivate(root.GetComponentInChildren<CardView>(), "OnTapped");
                InvokePrivate(screen, "RenderActions", privateView);
                InvokePrivate(screen, "Update");

                Assert.That(FindActionLabel(root.transform, "THROW SELECTED CARD"), Is.Not.Null);
                Assert.That(FindActionLabel(root.transform, "REACTION DONE"), Is.Not.Null);
                Assert.That(GetPrivateField<Text>(screen, "_timer").text, Does.Contain("Q or 7"));

                publicView.ReactionDonePlayerIds = new[] { "host" };
                InvokePrivate(screen, "RenderActions", privateView);
                Assert.That(FindActionLabel(root.transform, "THROW SELECTED CARD"), Is.Null);
                Assert.That(FindActionLabel(root.transform, "DONE - THROWING LOCKED"), Is.Not.Null);

                publicView.ReactionDonePlayerIds = System.Array.Empty<string>();
                publicView.ReactionDeadlineUtc = DateTimeOffset.UtcNow.AddSeconds(-1);
                InvokePrivate(screen, "Update");
                var closedButton = FindActionLabel(root.transform, "REACTION WINDOW CLOSED");
                Assert.That(closedButton, Is.Not.Null);
                Assert.That(closedButton.GetComponentInParent<Button>().interactable, Is.False);
                Assert.That(root.GetComponentInChildren<CardView>().GetComponent<Button>().interactable, Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                ResetNetworkManager(manager);
                if (created)
                    UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [Test]
        public void AbilityUiOffersJackQueenAndKingTargetsAndClosesAtDeadline()
        {
            var manager = GetNetworkManager(out var created);
            var root = new GameObject("AbilityScreen", typeof(RectTransform));
            try
            {
                manager.Disconnect();
                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                var publicView = CreatePublicView(GamePhaseV1.AwaitingAbilityResolution);
                var privateView = new PlayerGameViewV1
                {
                    Public = publicView,
                    OwnHand = new[]
                    {
                        new CardSlotViewV1 { HandIndex = 0 },
                        new CardSlotViewV1 { HandIndex = 1 }
                    },
                    PendingDrawnCard = new CardViewV1 { PhysicalCardId = "drawn" },
                    AbilityDeadlineUtc = DateTimeOffset.UtcNow.AddSeconds(25)
                };
                SetPrivateProperty(manager, nameof(NetworkManager.PublicGame), publicView);
                SetPrivateProperty(manager, nameof(NetworkManager.PrivateGame), privateView);

                var screen = root.AddComponent<GameTableScreen>();
                screen.Initialize(root);
                SetPrivateField(screen, "_viewedDrawnCardId", "drawn");
                InvokePrivate(root.GetComponentInChildren<CardView>(), "OnTapped");

                privateView.PendingDrawnCard.Rank = CardRankV1.Jack;
                InvokePrivate(screen, "RenderActions", privateView);
                Assert.That(FindActionLabel(root.transform, "RESOLVE JACK ON SELECTED"), Is.Not.Null);

                privateView.PendingDrawnCard.Rank = CardRankV1.Queen;
                InvokePrivate(screen, "RenderActions", privateView);
                Assert.That(FindActionLabel(root.transform, "RESOLVE QUEEN ON SELECTED"), Is.Not.Null);

                privateView.PendingDrawnCard.Rank = CardRankV1.King;
                InvokePrivate(screen, "RenderActions", privateView);
                Assert.That(FindActionLabel(root.transform, "SWAP YOUR CARD 1 WITH Guest CARD 2"), Is.Not.Null);
                Assert.That(FindActionLabel(root.transform, "SWAP YOUR CARD 1 WITH Guest CARD 1"), Is.Not.Null);

                privateView.AbilityDeadlineUtc = DateTimeOffset.UtcNow.AddSeconds(-1);
                InvokePrivate(screen, "RenderActions", privateView);
                var closedButton = FindActionLabel(root.transform, "ABILITY WINDOW CLOSED");
                Assert.That(closedButton, Is.Not.Null);
                Assert.That(closedButton.GetComponentInParent<Button>().interactable, Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                ResetNetworkManager(manager);
                if (created)
                    UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [Test]
        public void CompletedRoundPresentationSurvivesNewRoundAndShowsTiedWinners()
        {
            var manager = GetNetworkManager(out var created);
            var root = new GameObject("ResultsScreen", typeof(RectTransform));
            try
            {
                manager.Disconnect();
                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                var publicView = CreatePublicView(GamePhaseV1.WaitingForInitialPeeks);
                publicView.RoundNumber = 2;
                publicView.LastCompletedRound = new RoundCompletionViewV1
                {
                    RoundNumber = 1,
                    Reason = RoundCompletionReasonV1.FinalTurnsCompleted,
                    CallerId = "guest",
                    Scores = new[]
                    {
                        new PlayerRoundScoreViewV1
                        {
                            PlayerId = "host",
                            BaseScore = 4,
                            AdjustedRoundScore = 8,
                            CumulativeScore = 8
                        },
                        new PlayerRoundScoreViewV1
                        {
                            PlayerId = "guest",
                            BaseScore = 3,
                            AdjustedRoundScore = 3,
                            CumulativeScore = 3
                        }
                    },
                    RevealedHands = new[]
                    {
                        new RoundEndHandViewV1
                        {
                            PlayerId = "host",
                            Cards = new[]
                            {
                                new CardViewV1 { Rank = CardRankV1.Four, Suit = CardSuitV1.Hearts }
                            }
                        }
                    },
                    RequiredFinalTurnPlayerIds = new[] { "host", "guest" },
                    PendingFinalTurnPlayerIds = new[] { "guest" }
                };
                publicView.MatchCompleted = true;
                publicView.WinnerPlayerIds = new[] { "host", "guest" };
                var privateView = new PlayerGameViewV1 { Public = publicView, OwnHand = System.Array.Empty<CardSlotViewV1>() };
                SetPrivateProperty(manager, nameof(NetworkManager.PublicGame), publicView);
                SetPrivateProperty(manager, nameof(NetworkManager.PrivateGame), privateView);

                var screen = root.AddComponent<GameTableScreen>();
                screen.Initialize(root);
                InvokePrivate(screen, "HandlePrivateState", privateView);

                var details = FindActionLabel(root.transform, "ROUND 1 COMPLETE");
                Assert.That(details, Is.Not.Null);
                var resultsText = details.GetComponent<Text>().text;
                Assert.That(resultsText, Does.Contain("Caller: Guest"));
                Assert.That(resultsText, Does.Contain("base: 4 | round: 8 | total: 8"));
                Assert.That(resultsText, Does.Contain("4 H"));
                Assert.That(resultsText, Does.Contain("Final-turn order: Guest"));
                Assert.That(resultsText, Does.Contain("Match winners: Host -> Guest"));

                publicView.Phase = GamePhaseV1.FinalPhase;
                publicView.IsFinalTurnMode = true;
                publicView.CallerId = "guest";
                publicView.PendingFinalTurnPlayerIds = new[] { "guest" };
                InvokePrivate(screen, "HandlePublicState", publicView);
                Assert.That(GetPrivateField<Text>(screen, "_playersText").text, Does.Contain("Final-turn queue: Guest"));

                publicView.Phase = GamePhaseV1.WaitingForInitialPeeks;
                publicView.IsFinalTurnMode = false;
                InvokePrivate(screen, "HandlePublicState", publicView);
                Assert.That(GetPrivateField<Text>(screen, "_turn").text, Does.Contain("Round 2"));
                Assert.That(FindActionLabel(root.transform, "ROUND 1 COMPLETE"), Is.Not.Null);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                ResetNetworkManager(manager);
                if (created)
                    UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [Test]
        public void TenCardHandUsesScrollableFaceDownCardViews()
        {
            var root = new GameObject("TenCardHand", typeof(RectTransform));
            var screen = root.AddComponent<GameTableScreen>();
            try
            {
                screen.Initialize(root);
                var view = new PlayerGameViewV1
                {
                    Public = CreatePublicView(GamePhaseV1.AwaitingDraw),
                    OwnHand = new CardSlotViewV1[10]
                };
                for (var index = 0; index < view.OwnHand.Length; index++)
                    view.OwnHand[index] = new CardSlotViewV1 { HandIndex = index };
                InvokePrivate(screen, "RenderHand", view);

                var scroll = root.GetComponentInChildren<ScrollRect>();
                Assert.That(scroll, Is.Not.Null);
                Assert.That(scroll.horizontal, Is.True);
                Assert.That(scroll.content.childCount, Is.EqualTo(10));
                foreach (var card in scroll.content.GetComponentsInChildren<CardView>())
                    Assert.That(card.IsRevealed, Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void SignalRParserHandlesPartialUtf8AndMultipleFrames()
        {
            var parser = new SignalRFrameParser();
            var bytes = Encoding.UTF8.GetBytes("{\"name\":\"J♥\"}\u001e{\"type\":6}\u001e");
            var split = System.Array.IndexOf(bytes, (byte)0xe2) + 1;
            var firstPart = parser.Append(bytes, split);
            Assert.That(firstPart, Is.Empty);

            var remainder = new byte[bytes.Length - split];
            System.Array.Copy(bytes, split, remainder, 0, remainder.Length);
            var frames = parser.Append(remainder, remainder.Length);
            Assert.That(frames, Has.Count.EqualTo(2));
            Assert.That(frames[0], Is.EqualTo("{\"name\":\"J♥\"}"));
            Assert.That(frames[1], Is.EqualTo("{\"type\":6}"));
        }

        [Test]
        public void DuplicateCompletionFramesDoNotCompleteAnInvocationTwice()
        {
            var manager = GetNetworkManager(out var created);
            try
            {
                var pendingField = typeof(NetworkManager).GetField("_pending", BindingFlags.Instance | BindingFlags.NonPublic);
                var pending = (Dictionary<string, TaskCompletionSource<JToken>>)pendingField.GetValue(manager);
                var source = new TaskCompletionSource<JToken>();
                pending.Add("test-id", source);
                var completion = new JObject
                {
                    ["type"] = 3,
                    ["invocationId"] = "test-id",
                    ["result"] = true
                };
                var complete = typeof(NetworkManager).GetMethod("CompleteInvocation", BindingFlags.Instance | BindingFlags.NonPublic);

                complete.Invoke(manager, new object[] { completion });
                complete.Invoke(manager, new object[] { completion });

                Assert.That(source.Task.Result.Value<bool>(), Is.True);
                Assert.That(pending, Is.Empty);
            }
            finally
            {
                if (created)
                    UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [Test]
        public void DisconnectCompletesPendingInvocations()
        {
            var manager = GetNetworkManager(out var created);
            try
            {
                var pendingField = typeof(NetworkManager).GetField("_pending", BindingFlags.Instance | BindingFlags.NonPublic);
                var pending = (Dictionary<string, TaskCompletionSource<JToken>>)pendingField.GetValue(manager);
                var source = new TaskCompletionSource<JToken>();
                pending.Add("pending-id", source);

                manager.Disconnect();

                Assert.That(source.Task.IsCanceled, Is.True);
                Assert.That(pending, Is.Empty);
            }
            finally
            {
                if (created)
                    UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [Test]
        public void StalePublicAndPrivateSequencesAreIgnored()
        {
            var manager = GetNetworkManager(out var created);
            try
            {
                manager.Disconnect();
                var publicUpdates = 0;
                var privateUpdates = 0;
                var newestPublic = new PublicGameViewV1 { Phase = GamePhaseV1.AwaitingPostResolutionDecision };
                var stalePublic = new PublicGameViewV1 { Phase = GamePhaseV1.AwaitingDraw };
                var newestPrivate = new PlayerGameViewV1 { Public = newestPublic };
                var stalePrivate = new PlayerGameViewV1 { Public = stalePublic };
                manager.PublicStateChanged += _ => publicUpdates++;
                manager.PrivateStateChanged += _ => privateUpdates++;
                var applyPublic = typeof(NetworkManager).GetMethod("ApplyPublicState", BindingFlags.Instance | BindingFlags.NonPublic);
                var applyPrivate = typeof(NetworkManager).GetMethod("ApplyPrivateState", BindingFlags.Instance | BindingFlags.NonPublic);

                applyPublic.Invoke(manager, new object[] { 5L, newestPublic });
                applyPublic.Invoke(manager, new object[] { 4L, stalePublic });
                applyPublic.Invoke(manager, new object[] { 5L, stalePublic });
                applyPrivate.Invoke(manager, new object[] { 5L, newestPrivate });
                applyPrivate.Invoke(manager, new object[] { 4L, stalePrivate });

                Assert.That(publicUpdates, Is.EqualTo(1));
                Assert.That(privateUpdates, Is.EqualTo(1));
                Assert.That(manager.PublicGame, Is.SameAs(newestPublic));
                Assert.That(manager.PrivateGame, Is.SameAs(newestPrivate));
            }
            finally
            {
                if (created)
                    UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [Test]
        public void MainThreadDispatchRunsQueuedCallbacksOnlyDuringUpdate()
        {
            var manager = GetNetworkManager(out var created);
            try
            {
                var mainThreadId = Thread.CurrentThread.ManagedThreadId;
                var callbackThreadId = -1;
                var dispatch = typeof(NetworkManager).GetMethod("RunOnMainThread", BindingFlags.Instance | BindingFlags.NonPublic);
                var update = typeof(NetworkManager).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
                Task.Run(() => dispatch.Invoke(manager, new object[] { (System.Action)(() => callbackThreadId = Thread.CurrentThread.ManagedThreadId), null }))
                    .GetAwaiter().GetResult();

                Assert.That(callbackThreadId, Is.EqualTo(-1));
                update.Invoke(manager, null);
                Assert.That(callbackThreadId, Is.EqualTo(mainThreadId));
            }
            finally
            {
                if (created)
                    UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [Test]
        public void CardIdentityIsHiddenAgainAfterTemporaryReveal()
        {
            var cardObject = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(Button));
            var labelObject = new GameObject("CardLabel", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(cardObject.transform, false);
            var label = labelObject.GetComponent<Text>();
            var card = cardObject.AddComponent<CardView>();
            try
            {
                card.Initialize(0);
                Assert.That(label.text, Is.EqualTo("?"));
                card.Reveal("7 H");
                Assert.That(card.IsRevealed, Is.True);
                Assert.That(label.text, Is.EqualTo("7 H"));
                card.SetFaceDown();
                Assert.That(card.IsRevealed, Is.False);
                Assert.That(label.text, Is.EqualTo("?"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(cardObject);
            }
        }

        [Test]
        public void GameTableHidesKnownHandCardAfterRevealDeadline()
        {
            var root = new GameObject("RevealTest", typeof(RectTransform));
            var screen = root.AddComponent<GameTableScreen>();
            try
            {
                screen.Initialize(root);
                var view = new PlayerGameViewV1
                {
                    OwnHand = new[]
                    {
                        new CardSlotViewV1
                        {
                            HandIndex = 0,
                            Knowledge = CardKnowledgeV1.KnownToOwner,
                            KnownCard = new CardViewV1 { Rank = CardRankV1.Seven, Suit = CardSuitV1.Hearts }
                        }
                    }
                };
                var renderHand = typeof(GameTableScreen).GetMethod("RenderHand", BindingFlags.Instance | BindingFlags.NonPublic);
                var revealKnownCards = typeof(GameTableScreen).GetMethod("RevealKnownCards", BindingFlags.Instance | BindingFlags.NonPublic);
                var cardsField = typeof(GameTableScreen).GetField("_cards", BindingFlags.Instance | BindingFlags.NonPublic);
                var revealDeadlineField = typeof(GameTableScreen).GetField("_handRevealUntilUtc", BindingFlags.Instance | BindingFlags.NonPublic);
                var update = typeof(GameTableScreen).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);

                renderHand.Invoke(screen, new object[] { view });
                revealKnownCards.Invoke(screen, new object[] { view, new[] { 0 } });
                renderHand.Invoke(screen, new object[] { view });
                var card = ((List<CardView>)cardsField.GetValue(screen))[0];
                Assert.That(card.IsRevealed, Is.True);

                revealDeadlineField.SetValue(screen, System.DateTimeOffset.UtcNow.AddSeconds(-1));
                update.Invoke(screen, null);

                Assert.That(card.IsRevealed, Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void TableRosterDisplaysTenPlayersAndServerPenaltyPoints()
        {
            var manager = GetNetworkManager(out var created);
            var root = new GameObject("TenPlayerTable", typeof(RectTransform));
            try
            {
                manager.Disconnect();
                var publicView = CreatePublicView(GamePhaseV1.AwaitingDraw);
                publicView.Players = new PublicPlayerViewV1[10];
                for (var index = 0; index < publicView.Players.Length; index++)
                {
                    publicView.Players[index] = new PublicPlayerViewV1
                    {
                        PlayerId = "p" + (index + 1),
                        DisplayName = "Player " + (index + 1),
                        HandCount = index == 9 ? 7 : 4,
                        CumulativeScore = index,
                        RoundPenaltyPoints = index == 9 ? 10 : 0
                    };
                }
                SetPrivateProperty(manager, nameof(NetworkManager.PublicGame), publicView);

                var screen = root.AddComponent<GameTableScreen>();
                screen.Initialize(root);

                var roster = GetPrivateField<Text>(screen, "_playersText").text;
                Assert.That(roster, Does.Contain("Player 10"));
                Assert.That(roster, Does.Contain("7 cards"));
                Assert.That(roster, Does.Contain("penalty 10"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                ResetNetworkManager(manager);
                if (created)
                    UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [Test]
        public void PendingActionStaysLockedUntilItsOwnCommandIsAcknowledged()
        {
            var manager = GetNetworkManager(out var created);
            var root = new GameObject("PendingActionScreen", typeof(RectTransform));
            try
            {
                manager.Disconnect();
                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                var privateView = new PlayerGameViewV1
                {
                    Public = CreatePublicView(GamePhaseV1.AwaitingDraw),
                    OwnHand = System.Array.Empty<CardSlotViewV1>()
                };
                SetPrivateProperty(manager, nameof(NetworkManager.PublicGame), privateView.Public);
                SetPrivateProperty(manager, nameof(NetworkManager.PrivateGame), privateView);

                var screen = root.AddComponent<GameTableScreen>();
                screen.Initialize(root);
                var commandId = Guid.NewGuid();
                SetPrivateField(screen, "_submissionPending", true);
                SetPrivateField(screen, "_pendingCommandId", (Guid?)commandId);
                InvokePrivate(screen, "HandlePrivateState", privateView);

                var drawButton = FindActionLabel(root.transform, "DRAW CARD").GetComponentInParent<Button>();
                Assert.That(drawButton.interactable, Is.False);

                InvokePrivate(screen, "HandleCommandAccepted", Guid.NewGuid());
                Assert.That(FindActionLabel(root.transform, "DRAW CARD").GetComponentInParent<Button>().interactable, Is.False);

                InvokePrivate(screen, "HandleCommandAccepted", commandId);
                Assert.That(FindActionLabel(root.transform, "DRAW CARD").GetComponentInParent<Button>().interactable, Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                ResetNetworkManager(manager);
                if (created)
                    UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator ActionButtonsUseASeparateVerticalLayout()
        {
            var canvasObject = new GameObject("ActionLayoutCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var root = new GameObject("ActionLayoutRoot", typeof(RectTransform));
            root.transform.SetParent(canvasObject.transform, false);
            var screen = root.AddComponent<GameTableScreen>();
            screen.Initialize(root);
            var createButton = typeof(GameTableScreen).GetMethod("CreateActionButton", BindingFlags.Instance | BindingFlags.NonPublic);
            for (var i = 0; i < 4; i++)
                createButton.Invoke(screen, new object[] { "ACTION " + i, (UnityEngine.Events.UnityAction)(() => { }) });

            Canvas.ForceUpdateCanvases();
            yield return null;
            Canvas.ForceUpdateCanvases();

            var parentField = typeof(GameTableScreen).GetField("_actionParent", BindingFlags.Instance | BindingFlags.NonPublic);
            var actionParent = (Transform)parentField.GetValue(screen);
            Assert.That(actionParent.childCount, Is.EqualTo(4));
            for (var i = 0; i < actionParent.childCount - 1; i++)
            {
                var current = (RectTransform)actionParent.GetChild(i);
                var next = (RectTransform)actionParent.GetChild(i + 1);
                Assert.That(Mathf.Abs(current.anchoredPosition.y - next.anchoredPosition.y),
                    Is.GreaterThanOrEqualTo((current.rect.height + next.rect.height) / 2f));
            }

            UnityEngine.Object.DestroyImmediate(canvasObject);
        }

        [UnityTest]
        public IEnumerator UnitySignalRClientConnectsAndCreatesRoomAgainstConfiguredServer()
        {
            var serverUrl = Environment.GetEnvironmentVariable("ALZHEIMER_TEST_SERVER_URL");
            if (string.IsNullOrWhiteSpace(serverUrl))
                Assert.Ignore("Set ALZHEIMER_TEST_SERVER_URL to run the live Unity-to-server check.");

            var manager = GetNetworkManager(out var created);
            LobbySnapshotV1 lobby = null;
            manager.Disconnect();
            manager.StatusChanged += OnStatus;
            manager.LobbyChanged += OnLobby;
            try
            {
                manager.Connect(serverUrl);
                var connectionDeadline = Time.realtimeSinceStartup + 20f;
                while (!manager.IsConnected && Time.realtimeSinceStartup < connectionDeadline)
                    yield return null;
                Assert.That(manager.IsConnected, Is.True, "Unity SignalR connection did not complete.");

                manager.CreateRoom("Unity protocol test", 1, 2);
                var lobbyDeadline = Time.realtimeSinceStartup + 20f;
                while (lobby == null && Time.realtimeSinceStartup < lobbyDeadline)
                    yield return null;
                Assert.That(lobby, Is.Not.Null, "Unity client did not receive the created room.");
                Assert.That(lobby.LocalPlayerId, Is.Not.Null.And.Not.Empty);
                Assert.That(lobby.Players, Has.Length.EqualTo(1));
            }
            finally
            {
                manager.StatusChanged -= OnStatus;
                manager.LobbyChanged -= OnLobby;
                manager.Disconnect();
                if (created)
                    UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }

            void OnStatus(string message)
            {
                if (message.StartsWith("Connection lost:", StringComparison.Ordinal))
                    Debug.LogError(message);
            }

            void OnLobby(LobbySnapshotV1 snapshot)
            {
                lobby = snapshot;
            }
        }

        private static NetworkManager GetNetworkManager(out bool created)
        {
            var manager = UnityEngine.Object.FindAnyObjectByType<NetworkManager>();
            created = manager == null;
            if (created)
                manager = new GameObject("NetworkManagerTest").AddComponent<NetworkManager>();
            return manager;
        }

        private static PublicGameViewV1 CreatePublicView(GamePhaseV1 phase)
        {
            return new PublicGameViewV1
            {
                Phase = phase,
                HostPlayerId = "host",
                ActivePlayerId = "host",
                RoundNumber = 1,
                DrawPileCount = 40,
                Players = new[]
                {
                    new PublicPlayerViewV1
                    {
                        PlayerId = "host",
                        DisplayName = "Host",
                        HandCount = 2
                    },
                    new PublicPlayerViewV1
                    {
                        PlayerId = "guest",
                        DisplayName = "Guest",
                        HandCount = 2
                    }
                },
                DiscardPile = System.Array.Empty<CardViewV1>(),
                ReactionDonePlayerIds = System.Array.Empty<string>()
            };
        }

        private static Text FindActionLabel(Transform root, string label)
        {
            foreach (var text in root.GetComponentsInChildren<Text>(true))
                if (text.text != null && text.text.Contains(label))
                    return text;
            return null;
        }

        private static void SetPrivateProperty(object target, string propertyName, object value)
        {
            var property = target.GetType().GetProperty(
                propertyName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.That(property, Is.Not.Null, propertyName);
            property.GetSetMethod(true).Invoke(target, new[] { value });
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            return (T)field.GetValue(target);
        }

        private static void InvokePrivate(object target, string methodName, params object[] arguments)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, arguments);
        }

        private static void ResetNetworkManager(NetworkManager manager)
        {
            manager.Disconnect();
            SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), null);
            SetPrivateProperty(manager, nameof(NetworkManager.PublicGame), null);
            SetPrivateProperty(manager, nameof(NetworkManager.PrivateGame), null);
        }

        private static void AssertNetworkSubscriptionsBounded()
        {
            var manager = UnityEngine.Object.FindAnyObjectByType<NetworkManager>();
            Assert.That(manager, Is.Not.Null);
            foreach (var eventName in new[]
            {
                "StatusChanged", "LobbyChanged", "PublicStateChanged", "PrivateStateChanged",
                "CommandAccepted", "CommandRejected", "RoomClosed"
            })
            {
                var eventField = typeof(NetworkManager).GetField(
                    eventName,
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var handlers = eventField.GetValue(manager) as System.Delegate;
                Assert.That(handlers == null ? 0 : handlers.GetInvocationList().Length,
                    Is.LessThanOrEqualTo(1),
                    eventName + " should not accumulate screen subscriptions.");
            }
        }

        private static void AssertSceneUi(string sceneName)
        {
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(sceneName));
            Assert.That(UnityEngine.Object.FindObjectsByType<RuntimeSceneUi>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.That(UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.That(UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.That(UnityEngine.Object.FindObjectsByType<GameManager>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.That(UnityEngine.Object.FindObjectsByType<NetworkManager>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
        }
    }
}
