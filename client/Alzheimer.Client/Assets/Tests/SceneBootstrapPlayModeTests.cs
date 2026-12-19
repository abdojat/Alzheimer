using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
        public IEnumerator DynamicLabelsRetainArabicGlyphsAndLatinTypography()
        {
            var root = new GameObject("TypographyTest", typeof(RectTransform));
            try
            {
                var label = RoundTableLayout.Label(root.transform, "Name", 22);
                label.text = "\u0645\u0631\u062d\u0628\u0627";
                yield return null;
                yield return null;
                Assert.That(label.font, Is.EqualTo(GameTheme.ArabicFont));
                Assert.That(label.font.HasCharacter('\u0645'), Is.True);
                label.text = "Player";
                yield return null;
                yield return null;
                Assert.That(label.font, Is.EqualTo(GameTheme.BodyFont));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void InformationPopupConsumesInsideTapAndDismissesOutside()
        {
            var root = new GameObject("PopupTest", typeof(RectTransform));
            try
            {
                InformationPopup.Show(root.transform, "Important", "Public information");
                var popup = root.transform.Find("InformationPopup");
                popup.Find("Dialog").GetComponent<Button>().onClick.Invoke();
                Assert.That(popup.gameObject.activeSelf, Is.True);
                Assert.That(popup.Find("Dialog/Message").GetComponent<Text>().supportRichText, Is.False);
                popup.GetComponent<Button>().onClick.Invoke();
                Assert.That(popup.gameObject.activeSelf, Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void MenuHidesServerAddressDespiteSavedPreference()
        {
            const string key = "Alzheimer.ServerUrl";
            var hadPreference = PlayerPrefs.HasKey(key);
            var previousAddress = PlayerPrefs.GetString(key);
            var manager = GetNetworkManager(out var created);
            var root = new GameObject("FixedServerMenu", typeof(RectTransform));
            try
            {
                PlayerPrefs.SetString(key, "http://192.168.1.10:5050");
                var menu = root.AddComponent<MainMenuScreen>();
                menu.Initialize(root);
                Assert.That(root.transform.Find("Background/ServerURL"), Is.Null);
                Assert.That(root.transform.Find("Background/SERVER ADDRESS"), Is.Null);
                var roomCode = GetPrivateField<InputField>(menu, "_roomCode");
                Assert.That(roomCode.keyboardType, Is.EqualTo(TouchScreenKeyboardType.NumberPad));
                Assert.That(roomCode.characterLimit, Is.EqualTo(6));
                Assert.That(roomCode.onValidateInput("", 0, 'A'), Is.EqualTo('\0'));
                Assert.That(roomCode.onValidateInput("", 0, '-'), Is.EqualTo('\0'));
                Assert.That(roomCode.onValidateInput("", 0, '\u0663'), Is.EqualTo('3'));
                Assert.That(roomCode.onValidateInput("", 0, '\u06f4'), Is.EqualTo('4'));
                roomCode.text = "001234";
                Assert.That(roomCode.text, Is.EqualTo("001234"), "Room codes must retain leading zeroes.");
                var create = GetPrivateField<Button>(menu, "_createButton");
                Assert.That(create.targetGraphic, Is.Not.Null);
                Assert.That(create.GetComponent<Image>().type, Is.EqualTo(Image.Type.Sliced));
                Assert.That(create.GetComponent<Image>().sprite.border.x, Is.GreaterThan(0));
                Assert.That(create.GetComponentInChildren<Text>().font, Is.EqualTo(GameTheme.ButtonFont));
                Assert.That(GameTheme.BodyFont, Is.Not.Null);
                Assert.That(GameTheme.ArabicFont, Is.Not.Null);
                Assert.That(root.transform.Find("Background/RoomPaper").GetComponent<Image>().raycastTarget, Is.False);
                Assert.That(create.colors.normalColor, Is.EqualTo(GameTheme.Accent));
                Assert.That(create.colors.disabledColor, Is.EqualTo(GameTheme.Disabled));
                Assert.That(create.GetComponent<Outline>(), Is.Not.Null);
                Assert.That(create.GetComponent<Shadow>(), Is.Not.Null);
                Assert.That(create.colors.pressedColor, Is.Not.EqualTo(create.colors.normalColor));
                Assert.That(create.colors.disabledColor, Is.Not.EqualTo(create.colors.normalColor));
            }
            finally
            {
                if (hadPreference) PlayerPrefs.SetString(key, previousAddress);
                else PlayerPrefs.DeleteKey(key);
                UnityEngine.Object.DestroyImmediate(root);
                ResetNetworkManager(manager);
                if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [Test]
        public void ClosedRoomClearsGameplayAndLobbyAndMenuAllowsAnotherRoom()
        {
            var manager = GetNetworkManager(out var created);
            var root = new GameObject("RoomCleanupMenu", typeof(RectTransform));
            try
            {
                manager.Disconnect();
                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                SetPrivateProperty(manager, nameof(NetworkManager.Lobby), new LobbySnapshotV1
                {
                    Code = "OLD123", LocalPlayerId = "host", MaxPlayers = 2,
                    Players = new[] { new LobbyPlayerV1 { PlayerId = "host", DisplayName = "Host", IsHost = true } }
                });
                SetPrivateProperty(manager, nameof(NetworkManager.PublicGame), CreatePublicView(GamePhaseV1.AwaitingDraw));
                SetPrivateProperty(manager, nameof(NetworkManager.PrivateGame), new PlayerGameViewV1());
                SetPrivateProperty(manager, nameof(NetworkManager.PublicSequence), 75L);
                SetPrivateProperty(manager, nameof(NetworkManager.PrivateSequence), 75L);
                var menu = root.AddComponent<MainMenuScreen>(); menu.Initialize(root);
                Assert.That(GetPrivateField<Button>(menu, "_leaveButton").gameObject.activeSelf, Is.True);
                Assert.That(GetPrivateField<Button>(menu, "_joinButton").interactable, Is.False);
                InvokePrivate(manager, "HandleServerRoomClosed");
                Assert.That(manager.Lobby, Is.Null);
                Assert.That(manager.PublicGame, Is.Null);
                Assert.That(manager.PrivateGame, Is.Null);
                Assert.That(manager.LocalPlayerId, Is.Null);
                Assert.That(manager.PublicSequence, Is.Zero);
                Assert.That(manager.PrivateSequence, Is.Zero);
                Assert.That(GetPrivateField<Button>(menu, "_leaveButton").gameObject.activeSelf, Is.False);
                Assert.That(GetPrivateField<Button>(menu, "_joinButton").interactable, Is.True);
                Assert.That(GetPrivateField<InputField>(menu, "_roomCode").text, Is.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root); ResetNetworkManager(manager);
                if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [Test]
        public void PublicMotionSequenceWorksWhenResponsePrecedesBroadcastAndSkipsObsoleteUpdates()
        {
            var manager = GetNetworkManager(out var created);
            var calls = 0;
            Action<GamePublicUpdateV1> listener = _ => calls++;
            try
            {
                manager.Disconnect();
                manager.PublicTransitionReceived += listener;
                var view = CreatePublicView(GamePhaseV1.AwaitingDraw);
                InvokePrivate(manager, "ApplyPublicState", 10L, view);
                var update = new GamePublicUpdateV1 { Sequence = 10, View = view };
                InvokePrivate(manager, "ApplyPublicTransition", update);
                InvokePrivate(manager, "ApplyPublicTransition", update);
                InvokePrivate(manager, "ApplyPublicTransition", new GamePublicUpdateV1 { Sequence = 9, View = view });
                Assert.That(calls, Is.EqualTo(1));
                InvokePrivate(manager, "ApplyPublicTransition", new GamePublicUpdateV1 { Sequence = 11, View = view });
                Assert.That(calls, Is.EqualTo(2));
                Assert.That(manager.PublicSequence, Is.EqualTo(11));
            }
            finally
            {
                manager.PublicTransitionReceived -= listener;
                ResetNetworkManager(manager);
                if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator RepeatedMenuAndTableTransitionsKeepOneUiStack()
        {
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;

            AssertSceneUi("MainMenu");
            AssertNetworkSubscriptionsBounded();

            for (var i = 0; i < 200; i++)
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
            Assert.That(json["targetPlayerId"].Type, Is.EqualTo(JTokenType.Null));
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
                publicView.ReactionDeadlineUtc = manager.ServerUtcNow.AddSeconds(25);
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
                publicView.ReactionDeadlineUtc = manager.ServerUtcNow.AddSeconds(-1);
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
                    AbilityDeadlineUtc = manager.ServerUtcNow.AddSeconds(25)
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
                Assert.That(FindActionLabel(root.transform, "TAP AN OPPONENT CARD"), Is.Not.Null);
                var table = root.GetComponentInChildren<RoundTableLayout>();
                var target = table.Seats["guest"].Cards[1];
                InvokePrivate(target, "OnTapped");
                Assert.That(FindActionLabel(root.transform, "CONFIRM SWAP"), Is.Not.Null);
                Assert.That(target.IsSelected, Is.True);
                Assert.That(target.IsRevealed, Is.False);
                Assert.That(FindActionLabel(root.transform, "Your card 1 ? Guest card 2"), Is.Not.Null);
                table.ShowMagnifier(target);
                Assert.That(table.transform.Find("CardMagnifier/TopCorner").GetComponent<Text>().text, Is.Empty);
                Assert.That(table.transform.Find("CardMagnifier/PositionCaption").GetComponent<Text>().text, Does.Contain("Guest"));
                InvokePrivate(screen, "HandlePublicState", publicView);
                Assert.That(GetPrivateField<string>(screen, "_kingTargetPlayerId"), Is.Null);
                Assert.That(table.transform.Find("CardMagnifier").gameObject.activeSelf, Is.False);
                InvokePrivate(screen, "CancelSelection");
                Assert.That(GetPrivateField<int>(screen, "_selectedHandIndex"), Is.EqualTo(-1));

                privateView.AbilityDeadlineUtc = manager.ServerUtcNow.AddSeconds(-1);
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
        public void LongRevealedHandUsesOneHorizontallyScrollableRow()
        {
            var root = new GameObject("ResultsHandTest", typeof(RectTransform));
            try
            {
                var cards = new CardViewV1[12];
                for (var i = 0; i < cards.Length; i++)
                    cards[i] = new CardViewV1 { Rank = CardRankV1.Four, Suit = CardSuitV1.Hearts };
                RoundResultsPanel.AddHand(root.transform, "Host", cards, _ => "4H");
                var rows = root.GetComponentsInChildren<HorizontalLayoutGroup>();
                Assert.That(rows.Length, Is.EqualTo(1));
                Assert.That(rows[0].transform.childCount, Is.EqualTo(12));
                var scroll = root.GetComponentInChildren<ScrollRect>();
                Assert.That(scroll.horizontal, Is.True);
                Assert.That(scroll.vertical, Is.False);
                Assert.That(scroll.content, Is.EqualTo(rows[0].transform));
                LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
                for (var i = 1; i < cards.Length; i++)
                {
                    var previous = (RectTransform)scroll.content.GetChild(i - 1);
                    var current = (RectTransform)scroll.content.GetChild(i);
                    Assert.That(current.anchoredPosition.y, Is.EqualTo(previous.anchoredPosition.y));
                    Assert.That(current.anchoredPosition.x - previous.anchoredPosition.x, Is.GreaterThanOrEqualTo(previous.rect.width));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FriendsCanOpenFromMenuOrTableAndClearsPasswordOnClose(bool playing)
        {
            var root = new GameObject("FriendsUiTest", typeof(RectTransform));
            try
            {
                if (playing) root.AddComponent<GameTableScreen>().Initialize(root);
                else root.AddComponent<MainMenuScreen>().Initialize(root);
                var screen = root.transform.Find(playing ? "Table" : "Background");
                var overlay = screen.Find("FriendsOverlay").gameObject;
                Assert.That(overlay.activeSelf, Is.False);
                screen.Find("Friends").GetComponent<Button>().onClick.Invoke();
                Assert.That(overlay.activeSelf, Is.True);
                var panel = overlay.transform.Find("FriendsPanel");
                var rows = panel.Find("Conversation/Rows").GetComponent<VerticalLayoutGroup>();
                Assert.That(rows.childControlWidth && rows.childControlHeight && rows.childForceExpandWidth, Is.True);
                var password = panel.Find("Password").GetComponent<InputField>();
                Assert.That(password.contentType, Is.EqualTo(InputField.ContentType.Password));
                password.text = "test credentials";
                var draft = panel.Find("Message").GetComponent<InputField>();
                Assert.That(draft.characterLimit, Is.EqualTo(500));
                Assert.That(draft.textComponent.supportRichText, Is.False);
                panel.Find("Close").GetComponent<Button>().onClick.Invoke();
                Assert.That(overlay.activeSelf, Is.False);
                Assert.That(password.text, Is.Empty);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void MenuOpensSettingsAndWebHowToPlayGuide()
        {
            var root = new GameObject("MenuHelpTest", typeof(RectTransform));
            try
            {
                var menu = root.AddComponent<MainMenuScreen>(); menu.Initialize(root);
                var settings = root.transform.Find("Background/LocalSettings").gameObject;
                Assert.That(settings.activeSelf, Is.False);
                root.transform.Find("Background/Settings").GetComponent<Button>().onClick.Invoke();
                Assert.That(settings.activeSelf, Is.True);
                Assert.That(settings.GetComponentInChildren<Slider>(), Is.Not.Null);
                root.transform.Find("Background/HowToPlay").GetComponent<Button>().onClick.Invoke();
                var guide = root.transform.Find("InformationPopup/Dialog/Message").GetComponent<Text>().text;
                Assert.That(guide, Does.Contain("Draw every turn"));
                Assert.That(guide, Does.Contain("throw matching ranks"));
                Assert.That(guide, Does.Contain("After resolving your draw"));
                Assert.That(guide, Does.Contain("J/Q/K 20"));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void KingSwapNoticeUsesPublicPositionsExpiresAndDoesNotRepeat()
        {
            var manager = GetNetworkManager(out var created);
            var root = new GameObject("SwapFeedbackTest", typeof(RectTransform));
            try
            {
                manager.Disconnect();
                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "guest");
                var view = CreatePublicView(GamePhaseV1.AwaitingPostResolutionDecision);
                SetPrivateProperty(manager, nameof(NetworkManager.PublicGame), view);
                var screen = root.AddComponent<GameTableScreen>(); screen.Initialize(root);
                var transition = new GamePublicUpdateV1 { Sequence = 42, View = view,
                    Presentation = new PresentationActionV1 { Action = GameplayActionV1.ResolveKingAbility,
                        PlayerId = "host", HandIndex = 0, TargetPlayerId = "guest", TargetHandIndex = 1 } };
                InvokePrivate(screen, "HandleTransition", transition);
                var notice = GetPrivateField<Text>(screen, "_swapNotice");
                Assert.That(notice.text, Is.EqualTo("Host / Card 1 <-> Guest / Card 2"));
                Assert.That(notice.gameObject.activeSelf, Is.True);
                var popup = GetPrivateField<GameObject>(screen, "_swapPopup");
                Assert.That(popup.activeSelf, Is.True);
                Assert.That(popup.GetComponentInChildren<Text>().text, Does.Contain("incoming card is unknown"));
                InvokePrivate(screen, "HandlePublicState", view);
                Assert.That(notice.gameObject.activeSelf, Is.True);
                typeof(GameTableScreen).GetField("_swapNoticeUntil", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(screen, Time.unscaledTime - 1f);
                InvokePrivate(screen, "Update");
                Assert.That(notice.gameObject.activeSelf, Is.False);
                Assert.That(popup.activeSelf, Is.False);
                InvokePrivate(screen, "HandleTransition", transition);
                Assert.That(notice.gameObject.activeSelf, Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                ResetNetworkManager(manager);
                if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject);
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
                var header = root.GetComponentsInChildren<HorizontalLayoutGroup>(true);
                Assert.That(System.Array.Exists(header, row => row.name == "ScoreHeader"), Is.True);
                var rows = System.Array.FindAll(header, row => row.name == "ScoreRow" && row.gameObject.activeSelf);
                Assert.That(rows.Length, Is.EqualTo(2));
                Assert.That(rows[0].transform.Find("Column0").GetComponent<Text>().text, Is.EqualTo("Guest"));
                Assert.That(rows[1].transform.Find("Column1").GetComponent<Text>().text, Is.EqualTo("4"));
                Assert.That(rows[1].transform.Find("Column2").GetComponent<Text>().text, Is.EqualTo("8"));
                Assert.That(rows[1].transform.Find("Column3").GetComponent<Text>().text, Is.EqualTo("8"));
                foreach (var row in rows) Assert.That(row.GetComponent<Image>().color, Is.EqualTo(GameTheme.Reward));
                Assert.That(FindActionLabel(root.transform, "Start again"), Is.Not.Null);
                Assert.That(FindActionLabel(root.transform, "You won!"), Is.Not.Null);
                Assert.That(GetPrivateField<Text>(screen, "_turn").text, Is.EqualTo("Match complete"));
                var revealed = System.Array.Find(root.GetComponentsInChildren<CardView>(true), c => c.name == "RevealedCard");
                Assert.That(revealed, Is.Not.Null);
                Assert.That(revealed.IsRevealed, Is.True);
                Assert.That(revealed.transform.Find("TopCorner").GetComponent<Text>().text, Does.Contain("4"));
                Assert.That(resultsText, Does.Contain("Final-turn order: Guest"));
                Assert.That(resultsText, Does.Contain("Match winners: Host -> Guest"));
                var dismiss = FindActionLabel(root.transform, "HIDE ROUND RESULTS").GetComponentInParent<Button>();
                dismiss.onClick.Invoke();
                Assert.That(GetPrivateField<GameObject>(screen, "_resultOverlay").activeSelf, Is.False);
                FindActionLabel(root.transform, "Round results").GetComponentInParent<Button>().onClick.Invoke();
                Assert.That(GetPrivateField<GameObject>(screen, "_resultOverlay").activeSelf, Is.True);

                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "guest");
                InvokePrivate(screen, "HandlePrivateState", privateView);
                Assert.That(Array.Exists(root.GetComponentsInChildren<Button>(), b => b.name == "Start again"), Is.False);
                Assert.That(FindActionLabel(root.transform, "The host can start"), Is.Not.Null);
                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");

                publicView.Phase = GamePhaseV1.FinalPhase;
                publicView.IsFinalTurnMode = true;
                publicView.CallerId = "guest";
                publicView.PendingFinalTurnPlayerIds = new[] { "guest" };
                InvokePrivate(screen, "HandlePublicState", publicView);
                Assert.That(GetPrivateField<Text>(screen, "_playersText").text, Does.Contain("Final-turn queue: Guest"));

                publicView.Phase = GamePhaseV1.WaitingForInitialPeeks;
                publicView.IsFinalTurnMode = false;
                publicView.MatchCompleted = false;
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
        public void TenCardHandReusesFaceDownSpatialCardViews()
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

                var cards = GetPrivateField<List<CardView>>(screen, "_cards");
                Assert.That(cards.Count, Is.EqualTo(10));
                var original = cards.ToArray();
                foreach (var card in cards) Assert.That(card.IsRevealed, Is.False);
                InvokePrivate(screen, "RenderHand", view);
                for (var i = 0; i < original.Length; i++)
                {
                    Assert.That(cards[i], Is.SameAs(original[i]), "Snapshots reuse card views.");
                    Assert.That(cards[i].gameObject.activeSelf, Is.True);
                    Assert.That(cards[i].CardIndex, Is.EqualTo(i));
                }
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
                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                var newestPublic = CreatePublicView(GamePhaseV1.AwaitingPostResolutionDecision);
                var stalePublic = new PublicGameViewV1 { Phase = GamePhaseV1.AwaitingDraw };
                var newestPrivate = new PlayerGameViewV1 { Public = newestPublic, OwnHand = new[] {
                    new CardSlotViewV1 { HandIndex = 0 }, new CardSlotViewV1 { HandIndex = 1 } } };
                var stalePrivate = new PlayerGameViewV1 { Public = stalePublic };
                void OnPublic(PublicGameViewV1 _) { publicUpdates++; }
                void OnPrivate(PlayerGameViewV1 _) { privateUpdates++; }
                manager.PublicStateChanged += OnPublic;
                manager.PrivateStateChanged += OnPrivate;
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
                manager.PublicStateChanged -= OnPublic;
                manager.PrivateStateChanged -= OnPrivate;
            }
            finally
            {
                manager.Disconnect();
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
                    Public = CreatePublicView(GamePhaseV1.AwaitingDraw),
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

                revealDeadlineField.SetValue(screen, (NetworkManager.Instance?.ServerUtcNow ?? DateTimeOffset.UtcNow).AddSeconds(-1));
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

                var drawButton = System.Array.Find(root.GetComponentsInChildren<Button>(true), b => b.name == "Draw Pile");
                Assert.That(drawButton.interactable, Is.False);

                InvokePrivate(screen, "HandleCommandAccepted", Guid.NewGuid());
                Assert.That(System.Array.Find(root.GetComponentsInChildren<Button>(true), b => b.name == "Draw Pile").interactable, Is.False);

                InvokePrivate(screen, "HandleCommandAccepted", commandId);
                Assert.That(System.Array.Find(root.GetComponentsInChildren<Button>(true), b => b.name == "Draw Pile").interactable, Is.True);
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
            var commandLine = Environment.GetCommandLineArgs();
            var urlIndex = Array.IndexOf(commandLine, "-testServerUrl");
            if (urlIndex >= 0 && urlIndex + 1 < commandLine.Length) serverUrl = commandLine[urlIndex + 1];
            if (string.IsNullOrWhiteSpace(serverUrl))
                Assert.Ignore("Set ALZHEIMER_TEST_SERVER_URL to run the live Unity-to-server check.");

            var manager = GetNetworkManager(out var created);
            LobbySnapshotV1 lobby = null;
            var lastStatus = "No connection status received.";
            manager.Disconnect();
            manager.StatusChanged += OnStatus;
            manager.LobbyChanged += OnLobby;
            try
            {
                manager.Connect(serverUrl);
                var connectionDeadline = Time.realtimeSinceStartup + 20f;
                while (!manager.IsConnected && Time.realtimeSinceStartup < connectionDeadline)
                    yield return null;
                Assert.That(manager.IsConnected, Is.True, "Unity SignalR connection did not complete. " + lastStatus);

                manager.CreateRoom("Unity protocol test", 1, 2);
                var lobbyDeadline = Time.realtimeSinceStartup + 20f;
                // RoomUpdated is broadcast before CreateRoom's caller-specific completion.
                // That broadcast deliberately has no LocalPlayerId; await the entitled response.
                while ((string.IsNullOrEmpty(manager.LocalPlayerId)
                        || lobby?.LocalPlayerId != manager.LocalPlayerId)
                    && Time.realtimeSinceStartup < lobbyDeadline)
                    yield return null;
                Assert.That(lobby, Is.Not.Null, "Unity client did not receive the created room.");
                Assert.That(lobby.LocalPlayerId, Is.Not.Null.And.Not.Empty);
                Assert.That(lobby.LocalPlayerId, Is.EqualTo(manager.LocalPlayerId));
                Assert.That(lobby.Players, Has.Length.EqualTo(1));
                Assert.That(lobby.Players[0].PlayerId, Is.EqualTo(manager.LocalPlayerId));
                Assert.That(lobby.Players[0].IsHost, Is.True);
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
                lastStatus = message;
                if (message.StartsWith("Connection lost:", StringComparison.Ordinal))
                    Debug.LogError(message);
            }

            void OnLobby(LobbySnapshotV1 snapshot)
            {
                lobby = snapshot;
            }
        }

        [Test]
        public void NewPrivateDrawAutomaticallyRevealsAndOffersResolutionWithoutExtraTap()
        {
            var manager = GetNetworkManager(out var created);
            var root = new GameObject("AutomaticDrawReveal", typeof(RectTransform));
            try
            {
                manager.Disconnect();
                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                var view = new PlayerGameViewV1
                {
                    Public = CreatePublicView(GamePhaseV1.AwaitingDrawResolution),
                    OwnHand = new[] { new CardSlotViewV1 { HandIndex = 0 } },
                    PendingDrawnCard = new CardViewV1 { PhysicalCardId = "private-draw", Rank = CardRankV1.Jack, Suit = CardSuitV1.Clubs },
                    AvailableDrawResolutions = new[] { DrawResolutionOptionV1.Discard, DrawResolutionOptionV1.Replace, DrawResolutionOptionV1.ActivateAbility }
                };
                SetPrivateProperty(manager, nameof(NetworkManager.PublicGame), view.Public);
                SetPrivateProperty(manager, nameof(NetworkManager.PrivateGame), view);
                var screen = root.AddComponent<GameTableScreen>();
                screen.Initialize(root);
                var drawnImage = GetPrivateField<Image>(screen, "_drawnCardImage");
                var corner = drawnImage.transform.Find("TopCorner").GetComponent<Text>();
                Assert.That(corner.text, Is.EqualTo("J\n♣"));
                var discard = FindActionLabel(root.transform, "DISCARD DRAWN").GetComponentInParent<Button>();
                Assert.That(discard.interactable, Is.True);
                Assert.That(FindActionLabel(root.transform, "ACTIVATE ABILITY"), Is.Not.Null);
                Assert.That(FindActionLabel(root.transform, "KEEP IN SELECTED SLOT").GetComponentInParent<Button>().interactable, Is.False);
                var reveal = FindActionLabel(root.transform, "REVEAL DRAWN CARD").GetComponentInParent<Button>();
                Assert.That(discard.transform.GetSiblingIndex(), Is.LessThan(reveal.transform.GetSiblingIndex()));
                var deadline = GetPrivateField<DateTimeOffset>(screen, "_drawnRevealUntilUtc");
                InvokePrivate(screen, "HandlePrivateState", view);
                Assert.That(GetPrivateField<DateTimeOffset>(screen, "_drawnRevealUntilUtc"), Is.EqualTo(deadline),
                    "Repeated snapshots must not extend the private reveal.");
                SetPrivateField(screen, "_drawnRevealUntilUtc", manager.ServerUtcNow.AddSeconds(-1));
                InvokePrivate(screen, "Update");
                Assert.That(corner.text, Is.Empty);
                InvokePrivate(screen, "HandlePrivateState", view);
                Assert.That(corner.text, Is.Empty, "An expired draw must not be revealed again by a snapshot.");
                InvokePrivate(screen, "RevealDrawnCard");
                Assert.That(corner.text, Is.EqualTo("J\n♣"));
                Assert.That(FindActionLabel(root.transform, "DISCARD DRAWN"), Is.Not.Null);
                Assert.That(root.GetComponentInChildren<CardView>().IsRevealed, Is.False,
                    "Automatic draw viewing must not reveal any hand card.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                ResetNetworkManager(manager);
                if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator LandscapeTableSeparatesHandAndActionsAndHidesCardArtwork()
        {
            SceneManager.LoadScene("GameTable");
            yield return null;
            yield return null;
            var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            Assert.That(canvas.GetComponent<CanvasScaler>().referenceResolution, Is.EqualTo(new Vector2(1920f, 1080f)));
            var screen = UnityEngine.Object.FindAnyObjectByType<GameTableScreen>();
            var manager = GetNetworkManager(out var created);
            var view = new PlayerGameViewV1
            {
                Public = CreatePublicView(GamePhaseV1.AwaitingDraw),
                OwnHand = new[]
                {
                    new CardSlotViewV1 { HandIndex = 0, KnownCard = new CardViewV1 { Rank = CardRankV1.Seven, Suit = CardSuitV1.Hearts } },
                    new CardSlotViewV1 { HandIndex = 1, KnownCard = new CardViewV1 { Rank = CardRankV1.King, Suit = CardSuitV1.Spades } },
                    new CardSlotViewV1 { HandIndex = 2, KnownCard = new CardViewV1 { Rank = CardRankV1.Ace, Suit = CardSuitV1.Clubs } },
                    new CardSlotViewV1 { HandIndex = 3, KnownCard = new CardViewV1 { Rank = CardRankV1.Ten, Suit = CardSuitV1.Diamonds } }
                }
            };
            try
            {
                manager.Disconnect();
                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                SetPrivateProperty(manager, nameof(NetworkManager.PublicGame), view.Public);
                SetPrivateProperty(manager, nameof(NetworkManager.PrivateGame), view);
                InvokePrivate(screen, "HandlePublicState", view.Public);
                InvokePrivate(screen, "HandlePrivateState", view);
                Canvas.ForceUpdateCanvases();
                var hand = (RectTransform)GetPrivateField<Transform>(screen, "_cardParent").parent;
                var actions = (RectTransform)GetPrivateField<Transform>(screen, "_actionParent").parent;
                var handCorners = new Vector3[4];
                var actionCorners = new Vector3[4];
                hand.GetWorldCorners(handCorners);
                actions.GetWorldCorners(actionCorners);
                Assert.That(handCorners[2].x, Is.LessThan(actionCorners[0].x), "Hand and action areas must not overlap.");
                var cards = GetPrivateField<List<CardView>>(screen, "_cards");
                Assert.That(cards, Has.Count.EqualTo(4));
                Assert.That(((RectTransform)cards[0].transform).rect.height, Is.LessThanOrEqualTo(hand.rect.height),
                    "Card tops and bottoms must fit inside the landscape hand viewport.");
                var topCorner = cards[0].transform.Find("TopCorner").GetComponent<Text>();
                Assert.That(topCorner.text, Is.Empty, "Knowing a card must not display its face by default.");
                cards[0].Reveal("7 H");
                Assert.That(topCorner.text, Is.EqualTo("7\n♥"));
                Assert.That(topCorner.color.r, Is.GreaterThan(topCorner.color.g));
                Assert.That(cards[0].transform.Find("BottomCorner").GetComponent<Text>().text, Is.EqualTo(topCorner.text));
                cards[0].SetFaceDown();
                cards[0].SetSelected(true);
                Assert.That(cards[0].transform.Find("CardFrame").GetComponent<Outline>().useGraphicAlpha, Is.False,
                    "Selection must remain visible over the translucent card frame.");
                Assert.That(cards[0].transform.Find("CardFrame").GetComponent<Image>().fillCenter, Is.False,
                    "The outline must not paint an opaque rectangle over a revealed card.");
                Assert.That(topCorner.text, Is.Empty, "Selection must not reveal a face.");
                Assert.That(cards[0].transform.Find("SuitPips").GetComponent<Text>().text, Is.Empty);
                Assert.That(cards[0].transform.Find("CardBackPattern").gameObject.activeSelf, Is.True);
                view.Public.ActivePlayerId = "guest";
                InvokePrivate(screen, "HandlePublicState", view.Public);
                Assert.That(GetPrivateField<Text>(screen, "_status").text, Does.Contain("Waiting for Guest"));

            }
            finally
            {
                ResetNetworkManager(manager);
                if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator EditorHostAndAndroidGuestCompleteConfiguredLanRound()
        {
            var serverUrl = Environment.GetEnvironmentVariable("ALZHEIMER_ANDROID_ROUND_SERVER_URL");
            var progressPath = Environment.GetEnvironmentVariable("ALZHEIMER_ANDROID_ROUND_PROGRESS_PATH");
            if (string.IsNullOrWhiteSpace(serverUrl) || string.IsNullOrWhiteSpace(progressPath))
                Assert.Ignore("Set ALZHEIMER_ANDROID_ROUND_SERVER_URL and ALZHEIMER_ANDROID_ROUND_PROGRESS_PATH for device acceptance.");

            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;
            var manager = GetNetworkManager(out var created);
            manager.Disconnect();
            try
            {
                manager.Connect(serverUrl);
                yield return WaitForAcceptance(() => manager.IsConnected, "Editor connection");
                manager.CreateRoom("Editor acceptance host", 1, 2);
                yield return WaitForAcceptance(() => manager.Lobby?.LocalPlayerId != null, "host room identity");
                File.WriteAllText(progressPath, JsonConvert.SerializeObject(new
                {
                    roomCode = manager.Lobby.Code,
                    instruction = "Android: connect, join this room, wait for match start, peek two cards, then play your turn and call Alzheimer."
                }));
                yield return WaitForAcceptance(() => manager.Lobby.Players.Length == 2, "Android joins", 300f);
                Assert.That(manager.Lobby.Players[0].PlayerId, Is.EqualTo(manager.LocalPlayerId));
                manager.StartMatch();
                yield return WaitForAcceptance(() => manager.PrivateGame?.OwnHand?.Length == 4, "match private deal");
                Assert.That(manager.PrivateGame.OwnHand, Has.All.Matches<CardSlotViewV1>(slot => slot.KnownCard == null));
                var peek = GameplayCommandV1.Create(GameplayActionV1.PeekInitialCards);
                peek.FirstHandIndex = 0;
                peek.SecondHandIndex = 1;
                yield return SubmitAcceptance(manager, peek);
                yield return WaitForAcceptance(() => manager.PublicGame.Phase == GamePhaseV1.AwaitingDraw,
                    "Android initial peeks", 300f);
                Assert.That(manager.PublicGame.ActivePlayerId, Is.EqualTo(manager.LocalPlayerId));
                yield return SubmitAcceptance(manager, GameplayCommandV1.Create(GameplayActionV1.DrawCard));
                Assert.That(manager.PrivateGame.PendingDrawnCard, Is.Not.Null);
                yield return SubmitAcceptance(manager, GameplayCommandV1.Create(GameplayActionV1.DiscardDrawnCard));
                yield return SubmitAcceptance(manager, GameplayCommandV1.Create(GameplayActionV1.EndTurn));
                Assert.That(manager.PublicGame.Phase, Is.EqualTo(GamePhaseV1.AwaitingReactionResolution));
                var done = GameplayCommandV1.Create(GameplayActionV1.MarkReactionDone);
                done.ReactionWindowId = manager.PublicGame.ReactionWindowId;
                yield return SubmitAcceptance(manager, done);
                yield return WaitForAcceptance(() => manager.PublicGame.ActivePlayerId != manager.LocalPlayerId
                    && manager.PublicGame.Phase == GamePhaseV1.AwaitingDraw, "Android next turn", 60f);
                Assert.That(manager.PrivateGame.PendingDrawnCard, Is.Null);
                File.WriteAllText(progressPath, JsonConvert.SerializeObject(new
                {
                    roomCode = manager.Lobby.Code,
                    instruction = "Android turn: draw, reveal, discard, then CALL ALZHEIMER. Editor will complete its final turn."
                }));
                yield return WaitForAcceptance(() => manager.PublicGame.IsFinalTurnMode
                    && manager.PublicGame.ActivePlayerId == manager.LocalPlayerId, "Android call", 300f);
                Assert.That(manager.PublicGame.CallerId, Is.Not.EqualTo(manager.LocalPlayerId));
                yield return SubmitAcceptance(manager, GameplayCommandV1.Create(GameplayActionV1.DrawCard));
                yield return SubmitAcceptance(manager, GameplayCommandV1.Create(GameplayActionV1.DiscardDrawnCard));
                yield return SubmitAcceptance(manager, GameplayCommandV1.Create(GameplayActionV1.EndTurn));
                yield return WaitForAcceptance(() => manager.PublicGame.LastCompletedRound != null, "round scoring");
                var result = manager.PublicGame.LastCompletedRound;
                Assert.That(result.Reason, Is.EqualTo(RoundCompletionReasonV1.FinalTurnsCompleted));
                Assert.That(result.Scores, Has.Length.EqualTo(2));
                Assert.That(result.RevealedHands, Has.Length.EqualTo(2));
                foreach (var score in result.Scores)
                    Assert.That(score.CumulativeScore, Is.EqualTo(score.AdjustedRoundScore));
                File.WriteAllText(progressPath, JsonConvert.SerializeObject(new
                {
                    roomCode = manager.Lobby.Code,
                    instruction = "Round scored. Inspect both clients; write a file at progressPath + .ack to finish and disconnect.",
                    roundNumber = result.RoundNumber,
                    scores = result.Scores
                }));
                yield return WaitForAcceptance(() => File.Exists(progressPath + ".ack"), "device result inspection", 300f);
            }
            finally
            {
                manager.Disconnect();
                if (created)
                    UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        private static IEnumerator WaitForAcceptance(Func<bool> condition, string stage, float seconds = 30f)
        {
            var deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(condition(), Is.True, "Acceptance timed out at: " + stage);
        }

        private static IEnumerator SubmitAcceptance(NetworkManager manager, GameplayCommandV1 command)
        {
            var accepted = false;
            string rejection = null;
            void OnAccepted(Guid id) { if (id == command.CommandId) accepted = true; }
            void OnRejected(string error) { rejection = error; }
            manager.CommandAccepted += OnAccepted;
            manager.CommandRejected += OnRejected;
            try
            {
                manager.SubmitCommand(command);
                yield return WaitForAcceptance(() => accepted || rejection != null, command.Action.ToString());
                Assert.That(rejection, Is.Null, "Server rejected " + command.Action);
                Assert.That(accepted, Is.True);
            }
            finally
            {
                manager.CommandAccepted -= OnAccepted;
                manager.CommandRejected -= OnRejected;
            }
        }

        [Test]
        public void SerializedRoomClosedTraversesFrameAndQueuedDispatch()
        {
            var manager = GetNetworkManager(out var created);
            try
            {
                manager.Disconnect();
                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                SetPrivateProperty(manager, nameof(NetworkManager.Lobby), new LobbySnapshotV1 { Code = "123456" });
                var view = CreatePublicView(GamePhaseV1.FinalPhase);
                SetPrivateProperty(manager, nameof(NetworkManager.PublicGame), view);
                SetPrivateProperty(manager, nameof(NetworkManager.PrivateGame), new PlayerGameViewV1 { Public = view });
                DispatchFrame(manager, "{\"type\":1,\"target\":\"RoomClosed\",\"arguments\":[]}");
                Assert.That(manager.Lobby, Is.Null);
                Assert.That(manager.PrivateGame, Is.Null);
                Assert.That(manager.PublicGame, Is.Null);
                Assert.That(manager.HasCoherentState, Is.False);
            }
            finally { manager.Disconnect(); if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject); }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ProjectionArrivalOrdersConvergeAndStaleUpdatesCannotRestoreActions(bool privateFirst)
        {
            var manager = GetNetworkManager(out var created);
            try
            {
                manager.Disconnect();
                SetPrivateField(manager, "_connected", 1);
                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                SetPrivateProperty(manager, nameof(NetworkManager.Lobby), new LobbySnapshotV1 { Code = "123456" });
                var view = CreatePublicView(GamePhaseV1.FinalPhase);
                var own = new PlayerGameViewV1 { Public = view, OwnHand = new[] {
                    new CardSlotViewV1 { HandIndex = 0 }, new CardSlotViewV1 { HandIndex = 1 } } };
                var pub = new { type = 1, target = "GameStateUpdatedV1", arguments = new object[] {
                    new GamePublicUpdateV1 { ProtocolVersion = 1, Sequence = 12, View = view } } };
                var priv = new { type = 1, target = "GamePrivateStateUpdatedV1", arguments = new object[] {
                    new GamePrivateUpdateV1 { ProtocolVersion = 1, Sequence = 12, View = own } } };
                DispatchFrame(manager, JsonConvert.SerializeObject(privateFirst ? (object)priv : pub));
                Assert.That(manager.HasCoherentState, Is.EqualTo(privateFirst));
                DispatchFrame(manager, JsonConvert.SerializeObject(privateFirst ? (object)pub : priv));
                Assert.That(manager.HasCoherentState, Is.True);
                DispatchFrame(manager, JsonConvert.SerializeObject(new { type = 1, target = "GameStateUpdatedV1",
                    arguments = new object[] { new GamePublicUpdateV1 { ProtocolVersion = 1, Sequence = 13, View = view } } }));
                Assert.That(manager.HasCoherentState, Is.False);
                DispatchFrame(manager, JsonConvert.SerializeObject(priv));
                Assert.That(manager.PublicSequence, Is.EqualTo(13));
                Assert.That(manager.HasCoherentState, Is.False);
            }
            finally { manager.Disconnect(); if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject); }
        }

        [Test]
        public void RejectionAppliesNewerSnapshotsButCannotUnlockAnotherCommand()
        {
            var manager = GetNetworkManager(out var created);
            try
            {
                manager.Disconnect();
                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                SetPrivateProperty(manager, nameof(NetworkManager.Lobby), new LobbySnapshotV1 { Code = "123456" });
                var command = GameplayCommandV1.Create(GameplayActionV1.DrawCard);
                SetPrivateField(manager, "_activeCommand", (Guid?)command.CommandId);
                var view = CreatePublicView(GamePhaseV1.FinalPhase);
                var own = new PlayerGameViewV1 { Public = view, OwnHand = new[] {
                    new CardSlotViewV1 { HandIndex = 0 }, new CardSlotViewV1 { HandIndex = 1 } } };
                var response = new GameCommandResponseV1 { ProtocolVersion = 1, CommandId = command.CommandId,
                    Accepted = false, ErrorCode = "StaleAction", StateSequence = 20, PublicView = view, PrivateView = own };
                InvokePrivate(manager, "ApplyCommandResponse", command, response, GetPrivateField<int>(manager, "_roomEpoch"));
                Assert.That(manager.PublicSequence, Is.EqualTo(20));
                Assert.That(manager.PrivateSequence, Is.EqualTo(20));
                var newer = Guid.NewGuid();
                SetPrivateField(manager, "_activeCommand", (Guid?)newer);
                response.StateSequence = 99;
                InvokePrivate(manager, "ApplyCommandResponse", command, response, GetPrivateField<int>(manager, "_roomEpoch"));
                Assert.That(manager.PublicSequence, Is.EqualTo(20));
                Assert.That(GetPrivateField<Guid?>(manager, "_activeCommand"), Is.EqualTo(newer));
            }
            finally { manager.Disconnect(); if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject); }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void IncorrectThrowRevealsOnlyItsOwnIndexAtMatchingSequence(bool privateFirst)
        {
            var manager = GetNetworkManager(out var created);
            Action<int[]> handler = null;
            try
            {
                manager.Disconnect(); SetPrivateField(manager, "_connected", 1);
                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                SetPrivateProperty(manager, nameof(NetworkManager.Lobby), new LobbySnapshotV1 { Code = "123456" });
                var view = CreatePublicView(GamePhaseV1.AwaitingReactionResolution);
                var own = new PlayerGameViewV1 { Public = view, OwnHand = new[] {
                    new CardSlotViewV1 { HandIndex = 0, KnownCard = new CardViewV1 { PhysicalCardId = "returned-card", Rank = CardRankV1.Ace } },
                    new CardSlotViewV1 { HandIndex = 1 } } };
                var count = 0; int[] revealed = null;
                handler = indices => { count++; revealed = indices; };
                manager.AuthorizedHandReveal += handler;
                var pub = new GamePublicUpdateV1 { ProtocolVersion = 1, Sequence = 8, View = view,
                    Events = new[] { new GameEventV1 { Type = GameEventTypeV1.IncorrectReactionThrow, PlayerId = "host", HandIndex = 0 },
                        new GameEventV1 { Type = GameEventTypeV1.IncorrectReactionThrow, PlayerId = "guest", HandIndex = 1 } } };
                if (privateFirst) InvokePrivate(manager, "ApplyPrivateState", 8L, own);
                InvokePrivate(manager, "ApplyPublicTransition", pub);
                if (!privateFirst) { Assert.That(count, Is.Zero); InvokePrivate(manager, "ApplyPrivateState", 8L, own); }
                Assert.That(count, Is.EqualTo(1)); Assert.That(revealed, Is.EqualTo(new[] { 0 }));
                InvokePrivate(manager, "ApplyPublicTransition", pub);
                Assert.That(count, Is.EqualTo(1), "Duplicate events cannot extend reveal duration");
            }
            finally
            {
                if (handler != null) manager.AuthorizedHandReveal -= handler;
                manager.Disconnect(); if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [Test]
        public void SuspensionRetiresStaleSnapshotsAndCallbacksButKeepsRecoveryCredential()
        {
            var manager = GetNetworkManager(out var created);
            try
            {
                manager.Disconnect();
                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                SetPrivateProperty(manager, nameof(NetworkManager.Lobby), new LobbySnapshotV1 { Code = "123456" });
                SetPrivateField(manager, "_reconnectToken", "test-token");
                var called = false;
                InvokePrivate(manager, "RunOnMainThread", (Action)(() => called = true), GetPrivateField<int>(manager, "_generation"));
                InvokePrivate(manager, "OnApplicationPause", true);
                InvokePrivate(manager, "Update");
                Assert.That(called, Is.False);
                Assert.That(manager.Lobby, Is.Null); Assert.That(manager.LocalPlayerId, Is.Null);
                Assert.That(manager.IsConnected, Is.False);
                Assert.That(GetPrivateField<string>(manager, "_reconnectToken"), Is.EqualTo("test-token"));
            }
            finally
            {
                manager.Disconnect();
                InvokePrivate(manager, "OnApplicationPause", false);
                if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [Test]
        public void TransportRecoveryKeepsCredentialsUntilServerExpiresTheSession()
        {
            var manager = GetNetworkManager(out var created);
            try
            {
                manager.Disconnect();
                SetPrivateField(manager, "_serverUrl", "https://example.test");
                SetPrivateField(manager, "_reconnectRoomCode", "123456");
                SetPrivateField(manager, "_reconnectPlayerId", "host");
                SetPrivateField(manager, "_reconnectToken", "test-token");
                SetPrivateProperty(manager, nameof(NetworkManager.Lobby), new LobbySnapshotV1 { Code = "123456" });
                SetPrivateProperty(manager, nameof(NetworkManager.PrivateSequence), 5L);

                InvokePrivate(manager, "RecoverConnection", "test socket loss");

                Assert.That(manager.State, Is.EqualTo(ConnectionState.Recovering));
                Assert.That(GetPrivateField<float?>(manager, "_reconnectAt"), Is.Not.Null);
                Assert.That(GetPrivateField<string>(manager, "_reconnectToken"), Is.EqualTo("test-token"));
                Assert.That(manager.PrivateSequence, Is.Zero);

                SetPrivateField(manager, "_connected", 1);
                InvokePrivate(manager, "ApplyResumeResponse", new ReconnectSessionResponseV1 { ErrorCode = "SessionExpired" });

                Assert.That(manager.State, Is.EqualTo(ConnectionState.Connected));
                Assert.That(GetPrivateField<float?>(manager, "_reconnectAt"), Is.Null);
                Assert.That(GetPrivateField<string>(manager, "_reconnectToken"), Is.Empty);
                Assert.That(manager.Lobby, Is.Null);
            }
            finally { manager.Disconnect(); if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject); }
        }

        [TestCase(-1)] [TestCase(217)]
        public void UnboundedHandCountsAreRejectedBeforeRendering(int count)
        {
            var view = CreatePublicView(GamePhaseV1.AwaitingDraw); view.Players[0].HandCount = count;
            var validate = typeof(NetworkManager).GetMethod("ValidatePublicView", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.Throws<TargetInvocationException>(() => validate.Invoke(null, new object[] { view }));
        }

        private static void DispatchFrame(NetworkManager manager, string json)
        {
            var handshake = new TaskCompletionSource<bool>(); handshake.SetResult(true);
            var args = new object[] { json, handshake, GetPrivateField<int>(manager, "_generation"), null };
            typeof(NetworkManager).GetMethod("ProcessFrame", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(manager, args);
            InvokePrivate(manager, "Update");
        }

        [TestCase("null-player")] [TestCase("duplicate-player")] [TestCase("unknown-phase")]
        [TestCase("unknown-rank")] [TestCase("unknown-suit")]
        [TestCase("aggregate-count")] [TestCase("missing-card-id")] [TestCase("invalid-decks")]
        public void MalformedProjectionsFailValidationBeforeUiAllocation(string failure)
        {
            var view = CreatePublicView(GamePhaseV1.FinalPhase);
            if (failure == "aggregate-count") view.Players[0].HandCount = 50;
            if (failure == "missing-card-id") view.DiscardPile = new[] { new CardViewV1 { Rank = CardRankV1.Ace } };
            if (failure == "invalid-decks") view.DeckCount = 5;
            if (failure == "null-player") view.Players[0] = null;
            if (failure == "duplicate-player") view.Players[1].PlayerId = view.Players[0].PlayerId;
            if (failure == "unknown-phase") view.Phase = (GamePhaseV1)999;
            if (failure == "unknown-rank") view.DiscardPile = new[] { new CardViewV1 { Rank = (CardRankV1)999 } };
            if (failure == "unknown-suit") view.DiscardPile = new[] { new CardViewV1 { Suit = (CardSuitV1)999 } };
            var validate = typeof(NetworkManager).GetMethod("ValidatePublicView", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.Throws<TargetInvocationException>(() => validate.Invoke(null, new object[] { view }));
        }

        [Test]
        public void ParserRejectsOversizedAndInvalidUtf8Frames()
        {
            var parser = new SignalRFrameParser();
            Assert.Throws<InvalidOperationException>(() => parser.Append(new byte[1024 * 1024 + 1], 1024 * 1024 + 1));
            parser.Reset();
            Assert.Throws<DecoderFallbackException>(() => parser.Append(new byte[] { 0xff, 0x1e }, 2));
            parser.Reset();
            Assert.That(parser.Append(Encoding.UTF8.GetBytes("{}\u001e"), 3)[0], Is.EqualTo("{}"));
        }

        [TestCase("other-turn")] [TestCase("empty-pile")] [TestCase("pending")]
        [TestCase("disconnected")] [TestCase("mismatch")] [TestCase("completed")]
        [TestCase("no-room")]
        public void FinalDrawPredicateRejectsUnavailableInput(string condition)
        {
            var manager = GetNetworkManager(out var created);
            var root = new GameObject("DrawPredicate", typeof(RectTransform));
            try
            {
                manager.Disconnect(); SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                var view = CreatePublicView(GamePhaseV1.FinalPhase);
                SetPrivateProperty(manager, nameof(NetworkManager.PublicGame), view);
                SetPrivateProperty(manager, nameof(NetworkManager.PrivateGame), new PlayerGameViewV1 { Public = view,
                    OwnHand = new[] { new CardSlotViewV1 { HandIndex = 0 }, new CardSlotViewV1 { HandIndex = 1 } } });
                var screen = root.AddComponent<GameTableScreen>(); screen.Initialize(root);
                var predicate = typeof(GameTableScreen).GetMethod("CanDraw", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(predicate.Invoke(screen, null), Is.EqualTo(true));
                if (condition == "other-turn") view.ActivePlayerId = "guest";
                if (condition == "empty-pile") view.DrawPileCount = 0;
                if (condition == "pending") SetPrivateField(screen, "_submissionPending", true);
                if (condition == "disconnected") SetPrivateField(manager, "_connected", 0);
                if (condition == "mismatch") SetPrivateProperty(manager, nameof(NetworkManager.PublicSequence), 2L);
                if (condition == "completed") view.MatchCompleted = true;
                if (condition == "no-room") SetPrivateProperty(manager, nameof(NetworkManager.Lobby), null);
                Assert.That(predicate.Invoke(screen, null), Is.EqualTo(false));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); manager.Disconnect(); if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject); }
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void AllBroadcastPrivateResponseOrdersConvergeOnce(int permutation)
        {
            var manager = GetNetworkManager(out var created);
            Action<GamePublicUpdateV1> motion = null; Action<Guid> accepted = null;
            try
            {
                manager.Disconnect(); SetPrivateField(manager, "_connected", 1);
                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                SetPrivateProperty(manager, nameof(NetworkManager.Lobby), new LobbySnapshotV1 { Code = "123456" });
                var view = CreatePublicView(GamePhaseV1.FinalPhase);
                var own = new PlayerGameViewV1 { Public = view, OwnHand = new[] {
                    new CardSlotViewV1 { HandIndex = 0 }, new CardSlotViewV1 { HandIndex = 1 } } };
                var command = GameplayCommandV1.Create(GameplayActionV1.DrawCard);
                SetPrivateField(manager, "_activeCommand", (Guid?)command.CommandId);
                var epoch = GetPrivateField<int>(manager, "_roomEpoch");
                var response = new GameCommandResponseV1 { ProtocolVersion = 1, Accepted = true, CommandId = command.CommandId,
                    StateSequence = 10, PublicView = view, PrivateView = own };
                var update = new GamePublicUpdateV1 { ProtocolVersion = 1, Sequence = 10, View = view };
                var motions = 0; var completions = 0;
                motion = _ => motions++; accepted = _ => completions++;
                manager.PublicTransitionReceived += motion; manager.CommandAccepted += accepted;
                Action[] operations = {
                    () => InvokePrivate(manager, "ApplyPublicTransition", update),
                    () => InvokePrivate(manager, "ApplyPrivateState", 10L, own),
                    () => InvokePrivate(manager, "ApplyCommandResponse", command, response, epoch) };
                var orders = new[] { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 },
                    new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } };
                foreach (var operation in orders[permutation]) operations[operation]();
                foreach (var operation in operations) operation();
                Assert.That(manager.HasCoherentState, Is.True);
                Assert.That(manager.PublicSequence, Is.EqualTo(10)); Assert.That(manager.PrivateSequence, Is.EqualTo(10));
                Assert.That(motions, Is.EqualTo(1)); Assert.That(completions, Is.EqualTo(1));
            }
            finally
            {
                manager.PublicTransitionReceived -= motion; manager.CommandAccepted -= accepted;
                manager.Disconnect(); if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [TestCase(-6)] [TestCase(6)]
        public void ReactionCountdownUsesServerAnchorWhenPhoneClockDiffers(int hours)
        {
            var manager = GetNetworkManager(out var created);
            var root = new GameObject("ClockSkew", typeof(RectTransform));
            var previousAnchor = GetPrivateField<DateTimeOffset>(manager, "_serverClockAnchor");
            var previousTick = GetPrivateField<long>(manager, "_serverClockTick");
            try
            {
                manager.Disconnect(); SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                SetPrivateField(manager, "_serverClockAnchor", DateTimeOffset.UtcNow.AddHours(hours));
                SetPrivateField(manager, "_serverClockTick", System.Diagnostics.Stopwatch.GetTimestamp());
                var view = CreatePublicView(GamePhaseV1.AwaitingReactionResolution);
                view.ReactionWindowId = 1; view.ReactionDeadlineUtc = manager.ServerUtcNow.AddSeconds(30);
                SetPrivateProperty(manager, nameof(NetworkManager.PublicGame), view);
                SetPrivateProperty(manager, nameof(NetworkManager.PrivateGame), new PlayerGameViewV1 { Public = view,
                    OwnHand = new[] { new CardSlotViewV1 { HandIndex = 0 }, new CardSlotViewV1 { HandIndex = 1 } } });
                var screen = root.AddComponent<GameTableScreen>(); screen.Initialize(root); InvokePrivate(screen, "Update");
                Assert.That(FindActionLabel(root.transform, "REACTION DONE"), Is.Not.Null);
                Assert.That(GetPrivateField<Text>(screen, "_timer").text, Does.Contain("30s"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root); manager.Disconnect();
                SetPrivateField(manager, "_serverClockAnchor", previousAnchor); SetPrivateField(manager, "_serverClockTick", previousTick);
                if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject);
            }
        }

        [Test]
        public void MenuReenableKeepsSubscriptionsBoundedAndRejectedStartCanRetry()
        {
            var manager = GetNetworkManager(out var created);
            var root = new GameObject("MenuLifecycle", typeof(RectTransform));
            try
            {
                manager.Disconnect(); SetPrivateField(manager, "_connected", 1);
                SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                SetPrivateProperty(manager, nameof(NetworkManager.Lobby), new LobbySnapshotV1 { Code = "123456", LocalPlayerId = "host",
                    Players = new[] { new LobbyPlayerV1 { PlayerId = "host", IsHost = true }, new LobbyPlayerV1 { PlayerId = "guest" } } });
                var menu = root.AddComponent<MainMenuScreen>(); menu.Initialize(root);
                var children = root.transform.childCount; menu.Initialize(root);
                Assert.That(root.transform.childCount, Is.EqualTo(children));
                var field = typeof(NetworkManager).GetField("StatusChanged", BindingFlags.Instance | BindingFlags.NonPublic);
                var listeners = ((Delegate)field.GetValue(manager)).GetInvocationList().Length;
                for (var i = 0; i < 10; i++) { root.SetActive(false); root.SetActive(true); }
                Assert.That(((Delegate)field.GetValue(manager)).GetInvocationList().Length, Is.EqualTo(listeners));
                var start = GetPrivateField<Button>(menu, "_startButton"); start.interactable = false;
                InvokePrivate(menu, "HandleRejected", "StartMatchRejected");
                Assert.That(start.interactable, Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); manager.Disconnect(); if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject); }
        }

        [TestCase(false)] [TestCase(true)]
        public void LatePeekAcknowledgmentRevealsOnlyUnchangedPhysicalCards(bool moved)
        {
            var manager = GetNetworkManager(out var created);
            var root = new GameObject("LatePeek", typeof(RectTransform));
            try
            {
                manager.Disconnect(); SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                var view = CreatePublicView(GamePhaseV1.AwaitingDraw);
                var own = new PlayerGameViewV1 { Public = view, OwnHand = new[] {
                    new CardSlotViewV1 { HandIndex = 0, KnownCard = new CardViewV1 { PhysicalCardId = moved ? "incoming" : "original", Rank = CardRankV1.Ace } },
                    new CardSlotViewV1 { HandIndex = 1, KnownCard = new CardViewV1 { PhysicalCardId = "second", Rank = CardRankV1.Two } } } };
                SetPrivateProperty(manager, nameof(NetworkManager.PublicGame), view);
                SetPrivateProperty(manager, nameof(NetworkManager.PrivateGame), own);
                SetPrivateProperty(manager, nameof(NetworkManager.PublicSequence), 12L);
                SetPrivateProperty(manager, nameof(NetworkManager.PrivateSequence), 12L);
                var screen = root.AddComponent<GameTableScreen>(); screen.Initialize(root);
                GetPrivateField<List<int>>(screen, "_selectedPeekIndices").AddRange(new[] { 0, 1 });
                SetPrivateField(screen, "_initialRevealRequested", true);
                var command = GameplayCommandV1.Create(GameplayActionV1.PeekInitialCards);
                SetPrivateField(screen, "_pendingCommandId", (Guid?)command.CommandId);
                SetPrivateField(screen, "_submissionPending", true);
                SetPrivateField(manager, "_activeCommand", (Guid?)command.CommandId);
                var old = new PlayerGameViewV1 { Public = view, OwnHand = new[] {
                    new CardSlotViewV1 { HandIndex = 0, KnownCard = new CardViewV1 { PhysicalCardId = "original", Rank = CardRankV1.Ace } }, own.OwnHand[1] } };
                InvokePrivate(manager, "ApplyCommandResponse", command, new GameCommandResponseV1 { ProtocolVersion = 1,
                    CommandId = command.CommandId, Accepted = true, StateSequence = 11, PublicView = view, PrivateView = old }, GetPrivateField<int>(manager, "_roomEpoch"));
                Assert.That(manager.PublicSequence, Is.EqualTo(12));
                var cards = GetPrivateField<List<CardView>>(screen, "_cards");
                Assert.That(cards[0].IsRevealed, Is.EqualTo(!moved));
                Assert.That(cards[1].IsRevealed, Is.True);
                Assert.That(GetPrivateField<bool>(screen, "_submissionPending"), Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); manager.Disconnect(); if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject); }
        }

        [UnityTest]
        public IEnumerator InactiveUnawakenedManagersCannotReplacePersistentSingletons()
        {
            foreach (var existing in UnityEngine.Object.FindObjectsByType<NetworkManager>(FindObjectsInactive.Include)) UnityEngine.Object.DestroyImmediate(existing.gameObject);
            foreach (var existing in UnityEngine.Object.FindObjectsByType<GameManager>(FindObjectsInactive.Include)) UnityEngine.Object.DestroyImmediate(existing.gameObject);
            var game = new GameObject("InactiveGame"); game.SetActive(false); game.AddComponent<GameManager>();
            var network = new GameObject("InactiveNetwork"); network.SetActive(false); network.AddComponent<NetworkManager>();
            typeof(SceneBootstrap).GetMethod("EnsureManagers", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
            var primaryGame = GameManager.Instance; var primaryNetwork = NetworkManager.Instance;
            Assert.That(primaryGame, Is.Not.Null); Assert.That(primaryNetwork, Is.Not.Null);
            yield return null;
            Assert.That(primaryGame.isActiveAndEnabled, Is.True); Assert.That(primaryNetwork.isActiveAndEnabled, Is.True);
            Assert.That(UnityEngine.Object.FindObjectsByType<GameManager>(FindObjectsInactive.Include).Length, Is.EqualTo(1));
            Assert.That(UnityEngine.Object.FindObjectsByType<NetworkManager>(FindObjectsInactive.Include).Length, Is.EqualTo(1));
        }

        [Test]
        public void AcknowledgmentDuringProjectionGapCannotRenderOlderHandPositions()
        {
            var manager = GetNetworkManager(out var created);
            var root = new GameObject("ProjectionGapAck", typeof(RectTransform));
            try
            {
                manager.Disconnect(); SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                var old = CreatePublicView(GamePhaseV1.AwaitingDraw);
                var own = new PlayerGameViewV1 { Public = old, OwnHand = new[] { new CardSlotViewV1 { HandIndex = 0 }, new CardSlotViewV1 { HandIndex = 1 } } };
                SetPrivateProperty(manager, nameof(NetworkManager.PublicGame), old); SetPrivateProperty(manager, nameof(NetworkManager.PrivateGame), own);
                SetPrivateProperty(manager, nameof(NetworkManager.PublicSequence), 12L); SetPrivateProperty(manager, nameof(NetworkManager.PrivateSequence), 12L);
                var screen = root.AddComponent<GameTableScreen>(); screen.Initialize(root);
                var newer = CreatePublicView(GamePhaseV1.AwaitingDraw); newer.Players[0].HandCount = 3;
                InvokePrivate(manager, "ApplyPublicState", 13L, newer);
                var command = GameplayCommandV1.Create(GameplayActionV1.DrawCard);
                SetPrivateField(manager, "_activeCommand", (Guid?)command.CommandId);
                SetPrivateField(screen, "_pendingCommandId", (Guid?)command.CommandId); SetPrivateField(screen, "_submissionPending", true);
                InvokePrivate(manager, "ApplyCommandResponse", command, new GameCommandResponseV1 { ProtocolVersion = 1, Accepted = true,
                    CommandId = command.CommandId, StateSequence = 12, PublicView = old, PrivateView = own }, GetPrivateField<int>(manager, "_roomEpoch"));
                var table = GetPrivateField<RoundTableLayout>(screen, "_table");
                Assert.That(table.Seats["host"].Cards.FindAll(c => c.gameObject.activeSelf).Count, Is.EqualTo(3));
                Assert.That(manager.PublicSequence, Is.EqualTo(13)); Assert.That(manager.HasCoherentState, Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); manager.Disconnect(); if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject); }
        }

        [Test]
        public void DiagnosticExportHasBoundedStructuredHistory()
        {
            var path = Path.Combine(Application.persistentDataPath, "android-diagnostics.jsonl");
            var previous = File.Exists(path) ? File.ReadAllBytes(path) : null;
            try
            {
                for (var i = 0; i < 300; i++) ClientDiagnostics.Record("probe", i == 299 ? new string('x', 8000) : i.ToString());
                Assert.That(ClientDiagnostics.Export(), Is.EqualTo(path));
                var lines = File.ReadAllLines(path);
                Assert.That(lines.Length, Is.EqualTo(256));
                Assert.That(JObject.Parse(lines[0]).Value<string>("kind"), Is.EqualTo("probe"));
                Assert.That(JObject.Parse(lines[255]).Value<string>("metadata").Length, Is.EqualTo(4096));
            }
            finally { if (previous != null) File.WriteAllBytes(path, previous); else File.Delete(path); }
        }

        [UnityTest]
        public IEnumerator ArabicMenuHeadingsGenerateVisibleGlyphs()
        {
            const string key = "Alzheimer.Language";
            var had = PlayerPrefs.HasKey(key); var previous = PlayerPrefs.GetString(key);
            var root = new GameObject("ArabicHeadingMetrics", typeof(RectTransform), typeof(Canvas));
            try
            {
                PlayerPrefs.SetString(key, "ar");
                root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = root.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = .5f;
                var menu = root.AddComponent<MainMenuScreen>(); menu.Initialize(root);
                yield return null; yield return null; Canvas.ForceUpdateCanvases();
                foreach (var name in new[] { "Title", "RoomHeading" })
                {
                    var label = root.transform.Find("Background/" + name).GetComponent<Text>();
                    label.cachedTextGenerator.Populate(label.text, label.GetGenerationSettings(label.rectTransform.rect.size));
                    Debug.Log("HeadingMetrics " + name + ";font=" + label.font.name + ";size=" + label.fontSize
                        + ";height=" + label.rectTransform.rect.height + ";preferred=" + label.preferredHeight + ";vertices=" + label.cachedTextGenerator.vertexCount);
                    Assert.That(label.cachedTextGenerator.vertexCount, Is.GreaterThan(4), name + " must render Arabic glyphs");
                }
                root.GetComponentInChildren<TableSettingsPanel>().Show();
                yield return null; Canvas.ForceUpdateCanvases();
                var volume = root.transform.Find("Background/LocalSettings/Volume").GetComponent<Text>();
                volume.cachedTextGenerator.Populate(volume.text, volume.GetGenerationSettings(volume.rectTransform.rect.size));
                Debug.Log("VolumeMetrics font=" + volume.font.name + ";rect=" + volume.rectTransform.rect.size + ";vertices=" + volume.cachedTextGenerator.vertexCount);
                Assert.That(volume.cachedTextGenerator.vertexCount, Is.GreaterThan(4), "Volume label must fit its layout row");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                if (had) PlayerPrefs.SetString(key, previous); else PlayerPrefs.DeleteKey(key);
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void LateIncorrectThrowAcknowledgmentRevealsOnlyCurrentPhysicalCard(bool moved)
        {
            var manager = GetNetworkManager(out var created);
            var root = new GameObject("LateWrongThrow", typeof(RectTransform));
            try
            {
                manager.Disconnect(); SetPrivateProperty(manager, nameof(NetworkManager.LocalPlayerId), "host");
                var view = CreatePublicView(GamePhaseV1.AwaitingReactionResolution);
                var own = new PlayerGameViewV1 { Public = view, OwnHand = new[] {
                    new CardSlotViewV1 { HandIndex = 0, KnownCard = new CardViewV1 { PhysicalCardId = moved ? "incoming" : "returned", Rank = CardRankV1.Ace } },
                    new CardSlotViewV1 { HandIndex = 1 } } };
                SetPrivateProperty(manager, nameof(NetworkManager.PublicGame), view); SetPrivateProperty(manager, nameof(NetworkManager.PrivateGame), own);
                SetPrivateProperty(manager, nameof(NetworkManager.PublicSequence), 13L); SetPrivateProperty(manager, nameof(NetworkManager.PrivateSequence), 13L);
                var screen = root.AddComponent<GameTableScreen>(); screen.Initialize(root);
                var command = GameplayCommandV1.CreateReactionThrow(0, 1);
                SetPrivateField(screen, "_pendingCommandId", (Guid?)command.CommandId); SetPrivateField(screen, "_submissionPending", true);
                SetPrivateField(manager, "_activeCommand", (Guid?)command.CommandId);
                var old = new PlayerGameViewV1 { Public = view, OwnHand = new[] {
                    new CardSlotViewV1 { HandIndex = 0, KnownCard = new CardViewV1 { PhysicalCardId = "returned", Rank = CardRankV1.Ace } }, own.OwnHand[1] } };
                InvokePrivate(manager, "ApplyCommandResponse", command, new GameCommandResponseV1 { ProtocolVersion = 1,
                    CommandId = command.CommandId, Accepted = false, ErrorCode = "RankMismatch", StateSequence = 12, PublicView = view, PrivateView = old,
                    Events = new[] { new GameEventV1 { Type = GameEventTypeV1.IncorrectReactionThrow, PlayerId = "host", HandIndex = 0 } } }, GetPrivateField<int>(manager, "_roomEpoch"));
                Assert.That(manager.PrivateSequence, Is.EqualTo(13));
                Assert.That(GetPrivateField<List<CardView>>(screen, "_cards")[0].IsRevealed, Is.EqualTo(!moved));
                Assert.That(root.transform.Find("InformationPopup"), Is.Null, "The penalty must not cover the returned card with an error modal");
                var until = GetPrivateField<DateTimeOffset>(screen, "_handRevealUntilUtc");
                InvokePrivate(manager, "ApplyPrivateState", 14L, own);
                Assert.That(GetPrivateField<List<CardView>>(screen, "_cards")[0].IsRevealed, Is.EqualTo(!moved));
                Assert.That(GetPrivateField<DateTimeOffset>(screen, "_handRevealUntilUtc"), Is.EqualTo(until), "Unrelated updates neither consume nor extend the reveal");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); manager.Disconnect(); if (created) UnityEngine.Object.DestroyImmediate(manager.gameObject); }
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
                DeckCount = 1,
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
                if (text.gameObject.activeInHierarchy && text.text != null && text.text.Contains(label))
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
            if (target is NetworkManager manager && propertyName == nameof(NetworkManager.PrivateGame)
                && value is PlayerGameViewV1 fixture && fixture.Public != null)
            {
                SetPrivateField(manager, "_connected", 1);
                if (manager.Lobby == null) SetPrivateProperty(manager, nameof(NetworkManager.Lobby), new LobbySnapshotV1 { Code = "123456" });
                if (manager.PublicGame == null) SetPrivateProperty(manager, nameof(NetworkManager.PublicGame), fixture.Public);
            }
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
