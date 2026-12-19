using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Alzheimer.Client.Networking;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Alzheimer.Client.UI
{
    public sealed class GameTableScreen : MonoBehaviour
    {
        private string _kingTargetPlayerId;
        private int _kingTargetIndex = -1;
        private TableFeedback _feedback;
        private GameObject _resultOverlay;
        private string _announcedCaller;
        private int _announcedRound;
        private Transform _resultParent;
        private bool _roomUnavailable;
        private TableAnimationCoordinator _animations;
        private RoundTableLayout _table;
        private Text _turn;
        private Text _status;
        private Text _timer;
        private Text _drawnCardText;
        private Text _playersText;
        private Text _drawPileLabel;
        private Text _discardPileLabel;
        private PlayingCardArtwork _discardArtwork;
        private PlayingCardArtwork _drawnArtwork;
        private Image _drawnCardImage;
        private readonly List<CardView> _cards = new List<CardView>();
        private readonly List<int> _selectedPeekIndices = new List<int>();
        private readonly HashSet<int> _revealedHandIndices = new HashSet<int>();
        private readonly Dictionary<int, string> _revealedCardIds = new Dictionary<int, string>();
        private int _revealedRound;
        private int _selectedHandIndex = -1;
        private Transform _cardParent;
        private Transform _actionParent;
        private NetworkManager _network;
        private bool _submissionPending;
        private Guid? _pendingCommandId;
        private bool _reactionControlsWereOpen;
        private bool _abilityControlsWereOpen;
        private int _dismissedResultRound;
        private DateTimeOffset _handRevealUntilUtc;
        private DateTimeOffset _drawnRevealUntilUtc;
        private string _viewedDrawnCardId;
        private bool _initialRevealRequested;
        private int _jackRevealIndex = -1;
        private bool _restartPending;
        private bool _wasMatchCompleted;
        private Text _swapNotice;
        private GameObject _swapPopup;
        private float _swapNoticeUntil;
        private long _swapSequence;
        private bool _initialized;
        private DateTimeOffset UtcNow => _network?.ServerUtcNow ?? DateTimeOffset.UtcNow;

        public void Initialize(GameObject root)
        {
            if (_initialized) return;
            _initialized = true;
            var panel = CreatePanel(root.transform, "Table", GameTheme.Background);
            PartyBackdrop.Panel(panel.transform, "ActionPaper", new Vector2(.785f, .015f), new Vector2(.995f, .99f));
            var tableObject = new GameObject("RoundTable", typeof(RectTransform));
            tableObject.transform.SetParent(panel.transform, false);
            var tableRect = (RectTransform)tableObject.transform;
            tableRect.anchorMin = new Vector2(0.01f, 0.03f);
            tableRect.anchorMax = new Vector2(0.77f, 0.93f);
            tableRect.offsetMin = tableRect.offsetMax = Vector2.zero;
            _table = tableObject.AddComponent<RoundTableLayout>();
            _table.Initialize();
            _table.BackgroundTapped += CancelSelection;
            _turn = CreateText(panel.transform, "Turn", "Waiting for server state", 38);
            _turn.fontStyle = FontStyle.Normal;
            SetAnchored(_turn.rectTransform, new Vector2(0.39f, 0.965f), new Vector2(0.39f, 0.965f), new Vector2(1150f, 70f));

            _playersText = CreateText(panel.transform, "Players", "", 22);
            SetAnchored(_playersText.rectTransform, new Vector2(0.39f, 0.90f), new Vector2(0.39f, 0.90f), new Vector2(1150f, 130f));
            _playersText.gameObject.SetActive(false);
            _playersText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _playersText.verticalOverflow = VerticalWrapMode.Truncate;

            _drawPileLabel = CreatePile(_table.transform, "Draw Pile", "DRAW", new Vector2(0.40f, 0.53f));
            new PlayingCardArtwork(_drawPileLabel.transform.parent).Hide();
            _drawPileLabel.transform.parent.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                var view = _network?.PublicGame;
                if (CanDraw())
                    Submit(GameplayActionV1.DrawCard);
            });
            _discardPileLabel = CreatePile(_table.transform, "Discard Pile", "DISCARD", new Vector2(0.55f, 0.53f));
            _discardArtwork = new PlayingCardArtwork(_discardPileLabel.transform.parent);
            var privateDrawLabel = CreatePile(_table.transform, "Private Draw", "YOUR DRAW", new Vector2(0.69f, 0.53f));
            _drawnCardImage = privateDrawLabel.transform.parent.GetComponent<Image>();
            _drawnArtwork = new PlayingCardArtwork(privateDrawLabel.transform.parent);
            HideDrawnArtwork();
            _table.ReactionDropTarget = (RectTransform)_discardPileLabel.transform.parent;
            _table.CanDragReaction = card => _network?.HasCoherentState == true && !_roomUnavailable && !_submissionPending
                && card.PlayerId == _network?.LocalPlayerId
                && IsReactionWindowOpen(_network?.PublicGame)
                && !IsLocalReactionDone(_network.PublicGame);
            _table.ReactionDropped = card =>
            {
                if (!_table.CanDragReaction(card)) return;
                _selectedHandIndex = card.CardIndex;
                SubmitReactionThrow();
            };
            _feedback = panel.gameObject.AddComponent<TableFeedback>();
            _animations = panel.gameObject.AddComponent<TableAnimationCoordinator>();
            _animations.Initialize(_table, (RectTransform)_drawPileLabel.transform.parent, (RectTransform)_discardPileLabel.transform.parent);

            _timer = CreateText(panel.transform, "ReactionTimer", "Reaction: --", 34);
            _timer.fontSize = 25;
            _timer.color = GameTheme.Reward;
            SetAnchored(_timer.rectTransform, new Vector2(0.39f, 0.34f), new Vector2(0.39f, 0.34f), new Vector2(1150f, 42f));
            _swapNotice = CreateText(panel.transform, "KingSwapNotice", "", 24);
            SetAnchored(_swapNotice.rectTransform, new Vector2(.39f, .27f), new Vector2(.39f, .27f), new Vector2(1100, 60));
            _swapNotice.gameObject.SetActive(false);

            _drawnCardText = CreateText(panel.transform, "DrawnCardReveal", "", 36);
            _drawnCardText.fontSize = 30;
            SetAnchored(_drawnCardText.rectTransform, new Vector2(0.39f, 0.67f), new Vector2(0.39f, 0.67f), new Vector2(1150f, 45f));

            _status = CreateText(panel.transform, "Status", "Waiting for authorized state", 30);
            _status.fontSize = 28;
            _status.alignment = TextAnchor.MiddleLeft;
            SetAnchored(_status.rectTransform, new Vector2(0.88f, 0.88f), new Vector2(0.88f, 0.88f), new Vector2(385f, 145f));

            var actionViewport = new GameObject("ActionViewport");
            actionViewport.transform.SetParent(panel.transform, false);
            var actionRect = actionViewport.AddComponent<RectTransform>();
            actionRect.anchorMin = new Vector2(0.79f, 0.18f);
            actionRect.anchorMax = new Vector2(0.99f, 0.77f);
            actionRect.offsetMin = actionRect.offsetMax = Vector2.zero;
            actionViewport.AddComponent<Image>().color = GameTheme.Alpha(GameTheme.Background, 0.01f);
            actionViewport.AddComponent<RectMask2D>();
            var scroll = actionViewport.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport = actionRect;

            var actionContent = new GameObject("ActionContent");
            actionContent.transform.SetParent(actionViewport.transform, false);
            var contentRect = actionContent.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = Vector2.zero;
            var layout = actionContent.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = 14f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = actionContent.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = contentRect;
            _actionParent = actionContent.transform;

            var leave = CreateButton(panel.transform, "Leave", "LEAVE TABLE", 26, new Vector2(0.89f, 0.045f), LeaveTable);
            leave.GetComponent<RectTransform>().sizeDelta = new Vector2(330f, 60f);
            ButtonAppearance.Apply(leave, secondary: true);

            var results = panel.gameObject.AddComponent<RoundResultsPanel>();
            results.Initialize(panel.transform);
            _resultOverlay = results.Panel;
            _resultParent = results.Content;
            var settings = panel.gameObject.AddComponent<TableSettingsPanel>();
            settings.Initialize(panel.transform);
            var settingsButton = CreateButton(panel.transform, "Settings", "SETTINGS", 24, new Vector2(.838f,.115f), settings.Show);
            settingsButton.GetComponent<RectTransform>().sizeDelta = new Vector2(166, 60);
            panel.gameObject.AddComponent<FriendsPanel>().Initialize(panel.transform, true);

            _network = NetworkManager.Instance;
            if (_network != null)
            {
                UnsubscribeNetworkEvents();
                SubscribeNetworkEvents();
                if (_network.PublicGame != null)
                    HandlePublicState(_network.PublicGame);
                if (_network.PrivateGame != null)
                    HandlePrivateState(_network.PrivateGame);
            }
        }

        private void SubscribeNetworkEvents()
        {
            if (_network == null) return;
            UnsubscribeNetworkEvents();
                _network.PublicStateChanged += HandlePublicState;
                _network.PublicTransitionReceived += HandleTransition;
                _network.PrivateStateChanged += HandlePrivateState;
                _network.StatusChanged += HandleConnectionStatus;
                _network.CommandAccepted += HandleCommandAccepted;
                _network.CommandRejected += HandleLobbyRejected;
                _network.CommandFailed += HandleCommandFailed;
                _network.ConnectionStateChanged += HandleConnectionState;
                _network.AuthorizedHandReveal += HandleAuthorizedReveal;
                _network.RoomClosed += HandleRoomClosed;
        }
        private void OnEnable()
        {
            if (_network == null) return;
            SubscribeNetworkEvents();
            if (_network.PublicGame != null) HandlePublicState(_network.PublicGame);
            if (_network.PrivateGame != null) HandlePrivateState(_network.PrivateGame);
        }

        private void OnDisable()
        {
            UnsubscribeNetworkEvents();
            _animations?.Cancel();
        }

        private void UnsubscribeNetworkEvents()
        {
            if (_network == null)
                return;
            _network.PublicStateChanged -= HandlePublicState;
            _network.PublicTransitionReceived -= HandleTransition;
            _network.PrivateStateChanged -= HandlePrivateState;
            _network.StatusChanged -= HandleConnectionStatus;
            _network.CommandAccepted -= HandleCommandAccepted;
            _network.CommandRejected -= HandleLobbyRejected;
            _network.CommandFailed -= HandleCommandFailed;
            _network.ConnectionStateChanged -= HandleConnectionState;
            _network.AuthorizedHandReveal -= HandleAuthorizedReveal;
            _network.RoomClosed -= HandleRoomClosed;
        }

        private void Update()
        {
            if (_swapNotice != null && Time.unscaledTime >= _swapNoticeUntil)
                ClearSwapNotice();
            var publicView = _network?.PublicGame;
            var isReactionPhase = publicView?.Phase == GamePhaseV1.AwaitingReactionResolution;
            var reactionOpen = isReactionPhase
                && publicView.ReactionDeadlineUtc.HasValue
                && publicView.ReactionDeadlineUtc.Value > UtcNow;
            if (isReactionPhase && publicView.ReactionDeadlineUtc.HasValue)
            {
                var seconds = (publicView.ReactionDeadlineUtc.Value - UtcNow).TotalSeconds;
                _timer.color = seconds <= 5 ? GameTheme.Danger : GameTheme.Reward;
                _timer.text = $"Reaction: {(seconds > 0 ? Mathf.CeilToInt((float)seconds) + "s" : "closing")} | "
                    + FormatReactionTargets(publicView);
            }
            else
            {
                var abilityDeadline = _network?.PrivateGame?.AbilityDeadlineUtc;
                if (_network?.PrivateGame?.Public?.Phase == GamePhaseV1.AwaitingAbilityResolution
                    && abilityDeadline.HasValue)
                {
                    var seconds = (abilityDeadline.Value - UtcNow).TotalSeconds;
                    _timer.color = seconds <= 5 ? GameTheme.Danger : GameTheme.Reward;
                    _timer.text = seconds > 0
                        ? $"Ability: {Mathf.CeilToInt((float)seconds)}s"
                        : "Ability: closing";
                }
                else
                {
                    _timer.color = GameTheme.Reward;
                    _timer.text = "Timer: --";
                }
            }

            var privateView = _network?.PrivateGame;
            if (_reactionControlsWereOpen != reactionOpen)
            {
                _reactionControlsWereOpen = reactionOpen;
                if (privateView != null)
                {
                    RenderHand(privateView);
                    RenderActions(privateView);
                }
            }

            var abilityOpen = privateView?.Public?.Phase == GamePhaseV1.AwaitingAbilityResolution
                && privateView.AbilityDeadlineUtc.HasValue
                && privateView.AbilityDeadlineUtc.Value > UtcNow;
            if (_abilityControlsWereOpen != abilityOpen)
            {
                _abilityControlsWereOpen = abilityOpen;
                if (privateView != null)
                {
                    ClearKingTarget();
                    RenderHand(privateView);
                    RenderActions(privateView);
                    if (!abilityOpen) _status.text = "Ability deadline expired. Waiting for server.";
                }
            }

            if (_handRevealUntilUtc != default && UtcNow >= _handRevealUntilUtc)
            {
                foreach (var card in _cards)
                    if (card != null)
                        card.SetFaceDown();
                _revealedHandIndices.Clear();
                _revealedCardIds.Clear();
                _handRevealUntilUtc = default;
            }

            if (_drawnRevealUntilUtc != default && UtcNow >= _drawnRevealUntilUtc)
            {
                _drawnCardText.text = "";
                HideDrawnArtwork();
                _drawnRevealUntilUtc = default;
            }
        }

        private void HandleRoomClosed()
        {
            DisableRoomControls();
            _status.text = "Room closed. Leave the table to create or join another room.";
            InformationPopup.Show(transform, "Room closed", _status.text);
        }

        private void DisableRoomControls()
        {
            ClearSwapNotice();
            _animations.Cancel();
            _table.DismissMagnifier();
            _roomUnavailable = true;
            ClearKingTarget();
            _submissionPending = false;
            _pendingCommandId = null;
            foreach (var card in _cards) { card.SetFaceDown(); card.SetInteractable(false); }
            foreach (var button in _actionParent.GetComponentsInChildren<Button>()) button.interactable = false;
            _initialRevealRequested = false; _jackRevealIndex = -1;
            _selectedPeekIndices.Clear(); _selectedHandIndex = -1;
            _resultOverlay.SetActive(false);
            _drawPileLabel.transform.parent.GetComponent<Button>().interactable = false;
            _timer.text = "Timer: --";
            _drawnRevealUntilUtc = default; _handRevealUntilUtc = default;
            _revealedHandIndices.Clear(); _drawnCardText.text = ""; HideDrawnArtwork();
            _revealedCardIds.Clear();
            if (_network?.PrivateGame != null)
            {
                RenderHand(_network.PrivateGame);
                RenderActions(_network.PrivateGame);
            }
        }

        private void HandleConnectionState(ConnectionState state)
        {
            if (state != ConnectionState.Connected)
                DisableRoomControls();
        }

        private void HandleAuthorizedReveal(int[] indices)
        {
            if (_network?.HasCoherentState != true || _roomUnavailable) return;
            RevealKnownCards(_network.PrivateGame, indices);
            RenderHand(_network.PrivateGame);
        }

        private void HandleConnectionStatus(string message)
        {
            if (!string.IsNullOrEmpty(message)) _status.text = message;
        }

        private void HandleLobbyRejected(string error)
        {
            if (_restartPending) HandleRejected(error);
        }

        private void HandleCommandFailed(Guid id, string error)
        {
            if (_pendingCommandId == id) RejectWithFeedback(error, _network?.LastCommandWasIncorrectThrow != true);
        }

        private bool CanDraw()
        {
            var view = _network?.PublicGame;
            return !_roomUnavailable && !_submissionPending && _network != null && _network.HasCoherentState
                && view != null && !view.MatchCompleted && view.DrawPileCount > 0
                && view.ActivePlayerId == _network.LocalPlayerId
                && (view.Phase == GamePhaseV1.AwaitingDraw || view.Phase == GamePhaseV1.FinalPhase);
        }

        private void HandleRejected(string error)
        {
            RejectWithFeedback(error, true);
        }

        private void RejectWithFeedback(string error, bool showPopup)
        {
            _restartPending = false;
            ClearKingTarget();
            _submissionPending = false;
            _pendingCommandId = null;
            _initialRevealRequested = false;
            _jackRevealIndex = -1;
            _status.text = "Server rejected action: " + error;
            // A rule penalty is expected gameplay. Keep the returned card visible rather
            // than covering its temporary authorized reveal with a modal error dialog.
            if (showPopup)
                InformationPopup.Show(transform, "Action rejected", error);
            if (_network?.PrivateGame != null)
            {
                RenderHand(_network.PrivateGame);
                RenderActions(_network.PrivateGame);
            }
        }

        private void HandleTransition(GamePublicUpdateV1 update)
        {
            _animations.Apply(update);
            _feedback.Apply(update);
            var action = update?.Presentation;
            if (update == null || update.Sequence <= _swapSequence
                || action?.Action != GameplayActionV1.ResolveKingAbility || update.View == null) return;
            _swapSequence = update.Sequence;
            ClearSwapNotice();
            var positions = FindPlayerName(update.View, action.PlayerId) + " / " + ClientLanguage.Translate("Card") + " " + (action.HandIndex.GetValueOrDefault() + 1)
                + " <-> " + FindPlayerName(update.View, action.TargetPlayerId) + " / " + ClientLanguage.Translate("Card") + " " + (action.TargetHandIndex.GetValueOrDefault() + 1);
            _swapNotice.text = positions;
            _swapNotice.gameObject.SetActive(true);
            _swapNoticeUntil = Time.unscaledTime + 5f;
            if (action.TargetPlayerId == _network?.LocalPlayerId)
                _swapPopup = InformationPopup.Show(transform, "Your card was switched", positions + "\n"
                    + ClientLanguage.Translate("A King swapped these two positions. Both cards stay face down; your incoming card is unknown."));
        }

        private void ClearSwapNotice()
        {
            if (_swapNotice != null) _swapNotice.gameObject.SetActive(false);
            if (_swapPopup != null) { _swapPopup.SetActive(false); Destroy(_swapPopup); _swapPopup = null; }
        }

        private void HandlePublicState(PublicGameViewV1 publicView)
        {
            if (publicView == null)
                return;
            if (_network?.HasCoherentState == true) _roomUnavailable = false;
            if (_wasMatchCompleted && !publicView.MatchCompleted)
            {
                _dismissedResultRound = 0;
                _announcedRound = 0;
                _announcedCaller = null;
                _selectedPeekIndices.Clear();
                _selectedHandIndex = -1;
                _viewedDrawnCardId = null;
                _initialRevealRequested = false;
                _jackRevealIndex = -1;
                _animations.ResetMatch();
            }
            _wasMatchCompleted = publicView.MatchCompleted;
            if (!publicView.MatchCompleted) _restartPending = false;
            if (_announcedRound != publicView.RoundNumber)
            {
                ClearSwapNotice();
                _announcedRound = publicView.RoundNumber;
                _announcedCaller = null;
            }
            if (!string.IsNullOrEmpty(publicView.CallerId) && _announcedCaller != publicView.CallerId)
            {
                _announcedCaller = publicView.CallerId;
                InformationPopup.Show(transform, "Alzheimer called", FindPlayerName(publicView, publicView.CallerId)
                    + " called Alzheimer. Final turns are now in progress.");
            }
            ClearKingTarget();
            _table.DismissMagnifier();
            foreach (var button in _actionParent.GetComponentsInChildren<Button>()) button.interactable = false;
            _drawPileLabel.transform.parent.GetComponent<Button>().interactable = CanDraw();
            RenderSeats(publicView);
            _animations.Observe(publicView);
            var activeName = FindPlayerName(publicView, publicView.ActivePlayerId);
            var turnQueue = publicView.PendingFinalTurnPlayerIds;
            if (publicView.MatchCompleted)
                _turn.text = "Match complete";
            else if (publicView.IsFinalTurnMode)
                _turn.text = $"Round {publicView.RoundNumber}   /   Final turn · {activeName}";
            else
                _turn.text = $"Round {publicView.RoundNumber}   /   {activeName}'s turn";

            var topDiscard = publicView.DiscardPile != null && publicView.DiscardPile.Length > 0
                ? publicView.DiscardPile[publicView.DiscardPile.Length - 1]
                : null;
            _drawPileLabel.text = $"DRAW\n{publicView.DrawPileCount}";
            _discardPileLabel.text = $"DISCARD\n{FormatCard(topDiscard)}";
            if (topDiscard != null)
                _discardArtwork.Reveal(FormatCard(topDiscard));
            else
                _discardArtwork.Hide();
            _playersText.text = FormatPlayers(publicView);
            if (turnQueue != null && turnQueue.Length > 0
                && (publicView.IsFinalTurnMode || !string.IsNullOrEmpty(publicView.CallerId)))
            {
                _playersText.text += "\nFinal-turn queue: " + FormatPlayerQueue(publicView, turnQueue);
                if (!publicView.MatchCompleted)
                    _turn.text += "\nFinal turns: " + FormatPlayerQueue(publicView, turnQueue);
            }
            _status.text = FormatPhase(publicView.Phase)
                + (string.IsNullOrEmpty(publicView.CallerId)
                    ? ""
                    : $" | Caller: {FindPlayerName(publicView, publicView.CallerId)}");
            if (publicView.ActivePlayerId != _network?.LocalPlayerId
                && publicView.Phase != GamePhaseV1.WaitingForInitialPeeks
                && publicView.Phase != GamePhaseV1.AwaitingReactionResolution
                && publicView.Phase != GamePhaseV1.RoundCompleted
                && !publicView.MatchCompleted)
                _status.text = $"Waiting for {activeName}.\nYour cards stay hidden.";
        }

        private void HandlePrivateState(PlayerGameViewV1 privateView)
        {
            if (privateView == null)
                return;
            _table.DismissMagnifier();
            if (_selectedHandIndex >= (privateView.OwnHand?.Length ?? 0)) _selectedHandIndex = -1;
            if (_revealedRound != privateView.Public?.RoundNumber || _handRevealUntilUtc <= UtcNow)
            {
                _revealedHandIndices.Clear(); _revealedCardIds.Clear(); _handRevealUntilUtc = default;
            }
            else
            {
                foreach (var index in _revealedHandIndices.ToArray())
                    if (index < 0 || index >= (privateView.OwnHand?.Length ?? 0)
                        || privateView.OwnHand[index]?.KnownCard == null
                        || !_revealedCardIds.TryGetValue(index, out var id)
                        || id != privateView.OwnHand[index].KnownCard.PhysicalCardId)
                    { _revealedHandIndices.Remove(index); _revealedCardIds.Remove(index); }
            }
            var drawn = privateView.PendingDrawnCard;
            if (drawn == null)
            {
                _viewedDrawnCardId = null;
                _drawnRevealUntilUtc = default;
                _drawnCardText.text = "";
                HideDrawnArtwork();
            }
            else if (drawn.PhysicalCardId != _viewedDrawnCardId)
                ShowDrawnCard(drawn);

            RenderHand(privateView);
            RenderActions(privateView);
        }

        private void HandleCommandAccepted(Guid commandId)
        {
            if (!_pendingCommandId.HasValue || _pendingCommandId.Value != commandId)
                return;
            if (_network?.PrivateGame != null)
            {
                var currentSequence = _network.LastCommandSequence == _network.PrivateSequence;
                if (_initialRevealRequested && _selectedPeekIndices.Count == 2)
                    RevealKnownCards(_network.PrivateGame, _selectedPeekIndices.Where(i => currentSequence || _network.IsAcknowledgedCardCurrent(i)));
                else if (_jackRevealIndex >= 0)
                    RevealKnownCards(_network.PrivateGame, currentSequence || _network.IsAcknowledgedCardCurrent(_jackRevealIndex)
                        ? new[] { _jackRevealIndex } : Array.Empty<int>());
            }
            _initialRevealRequested = false;
            _jackRevealIndex = -1;
            ClearKingTarget();
            _submissionPending = false;
            _pendingCommandId = null;
            if (_network?.PrivateGame != null)
            {
                RenderHand(_network.PrivateGame);
                RenderActions(_network.PrivateGame);
            }
        }

        private void RenderHand(PlayerGameViewV1 privateView)
        {
            // A late command completion may arrive between newer public/private broadcasts.
            // It must not rebuild seats from an older embedded public projection.
            if (_network?.PublicGame != null && !ReferenceEquals(privateView.Public, _network.PublicGame))
                return;
            RenderSeats(privateView.Public);
            _cards.Clear();
            var localId = _network?.LocalPlayerId ?? privateView.Public?.HostPlayerId;
            if (localId == null || !_table.Seats.TryGetValue(localId, out var seat)) return;
            _cardParent = seat.Hand;
            var count = privateView.OwnHand?.Length ?? 0;
            seat.Reconcile(count, CanSelectHand(privateView), OnCardSelected);
            for (var i = 0; i < count; i++)
            {
                var card = seat.Cards[i];
                card.SetSelected(i == _selectedHandIndex || _selectedPeekIndices.Contains(i));
                if (_revealedHandIndices.Contains(i) && privateView.OwnHand[i].KnownCard != null)
                    card.Reveal(FormatCard(privateView.OwnHand[i].KnownCard));
                _cards.Add(card);
            }
        }

        private void RenderSeats(PublicGameViewV1 view)
        {
            _table.Render(view, _network?.LocalPlayerId ?? view?.HostPlayerId, OnTableCardSelected, false);
        }

        private void OnTableCardSelected(CardView card)
        {
            if (card.PlayerId == (_network?.LocalPlayerId ?? _network?.PublicGame?.HostPlayerId))
                OnCardSelected(card);
            else if (CanTargetKing() && _selectedHandIndex >= 0)
            {
                _kingTargetPlayerId = card.PlayerId;
                _kingTargetIndex = card.CardIndex;
                RenderActions(_network.PrivateGame);
            }
            else card.SetSelected(false);
        }

        private void OnCardSelected(CardView card)
        {
            if (card == null || _submissionPending || _network?.PrivateGame == null
                || !CanSelectHand(_network.PrivateGame))
                return;

            ClearKingTarget();
            var publicView = _network?.PrivateGame?.Public;
            if (publicView != null && publicView.Phase == GamePhaseV1.WaitingForInitialPeeks)
            {
                if (card.IsSelected)
                {
                    if (!_selectedPeekIndices.Contains(card.CardIndex))
                        _selectedPeekIndices.Add(card.CardIndex);
                }
                else
                    _selectedPeekIndices.Remove(card.CardIndex);
                if (_selectedPeekIndices.Count > 2)
                {
                    var remove = _selectedPeekIndices[0];
                    _selectedPeekIndices.RemoveAt(0);
                    foreach (var candidate in _cards)
                        if (candidate.CardIndex == remove)
                            candidate.SetSelected(false);
                }
                _status.text = _selectedPeekIndices.Count == 2
                    ? "Two cards selected. Confirm private peek."
                    : "Select exactly two card positions.";
            }
            else
            {
                _selectedPeekIndices.Clear();
                _selectedHandIndex = card.IsSelected ? card.CardIndex : -1;
                foreach (var candidate in _cards)
                    if (candidate != card)
                        candidate.SetSelected(false);
                _status.text = card.IsSelected ? $"Card {card.CardIndex + 1} selected" : "Choose a card";
            }

            if (_network?.PrivateGame != null)
                RenderActions(_network.PrivateGame);
        }

        private void RenderActions(PlayerGameViewV1 privateView)
        {
            for (var i = _actionParent.childCount - 1; i >= 0; i--)
            {
                var child = _actionParent.GetChild(i);
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }

            for (var i = _resultParent.childCount - 1; i >= 0; i--)
            {
                var child = _resultParent.GetChild(i);
                child.gameObject.SetActive(false); Destroy(child.gameObject);
            }
            _resultOverlay.SetActive(false);
            var publicView = privateView.Public;
            _drawPileLabel.transform.parent.GetComponent<Button>().interactable = CanDraw();
            if (publicView == null || _roomUnavailable || _network?.HasCoherentState != true)
                return;

            RefreshTargets();
            AddRoundResult(privateView);
            RenderPrimaryActions(privateView);
            AddRevealActions(privateView);
        }

        private void RenderPrimaryActions(PlayerGameViewV1 privateView)
        {
            var publicView = privateView.Public;
            if (publicView.MatchCompleted)
            {
                _status.text = "The lowest total score wins. Start again in this room or leave the room.";
                if (_network?.LocalPlayerId == publicView.HostPlayerId)
                    CreateActionButton("Start again", RestartMatch).interactable = !_roomUnavailable && !_restartPending;
                else AddInfoBlock("The host can start a fresh match for everyone in this room.");
                return;
            }
            var isLocalTurn = publicView.ActivePlayerId == _network?.LocalPlayerId;
            if (publicView.Phase == GamePhaseV1.WaitingForInitialPeeks)
            {
                if (HasKnownHandCard(privateView))
                    _status.text = "Waiting for the other players to peek.";
                else
                    CreateActionButton("PEEK TWO CARDS", SubmitPeek);
                return;
            }

            if (publicView.Phase == GamePhaseV1.AwaitingReactionResolution)
            {
                var done = IsLocalReactionDone(publicView);
                if (!done && IsReactionWindowOpen(publicView))
                {
                    if (_selectedHandIndex >= 0)
                    {
                        var throwButton = CreateActionButton("THROW SELECTED CARD", SubmitReactionThrow);
                        throwButton.interactable = !_submissionPending;
                    }
                    CreateActionButton("REACTION DONE", SubmitReactionDone);
                }
                else if (done)
                    CreateActionButton("DONE - THROWING LOCKED", () => { }).interactable = false;
                else
                    CreateActionButton("REACTION WINDOW CLOSED", () => { }).interactable = false;
                return;
            }

            if (!isLocalTurn)
                return;

            if (publicView.Phase == GamePhaseV1.AwaitingDraw || publicView.Phase == GamePhaseV1.FinalPhase)
                _status.text = "Tap the draw pile to draw a card.";
            else if (publicView.Phase == GamePhaseV1.AwaitingDrawResolution)
            {
                if (!HasViewedDrawnCard(privateView))
                {
                    _status.text = "Reveal and view your drawn card before resolving it.";
                    return;
                }
                if (HasResolution(privateView, DrawResolutionOptionV1.Discard))
                    CreateActionButton("DISCARD DRAWN", () => Submit(GameplayActionV1.DiscardDrawnCard));
                if (privateView.AvailableDrawResolutions != null)
                {
                    foreach (var option in privateView.AvailableDrawResolutions)
                    {
                        if (option == DrawResolutionOptionV1.Replace)
                            CreateActionButton("KEEP IN SELECTED SLOT", SubmitReplace).interactable
                                = !_submissionPending && HasSelectedHandCard(privateView);
                        else if (option == DrawResolutionOptionV1.ActivateAbility)
                            CreateActionButton("ACTIVATE ABILITY", () => Submit(GameplayActionV1.ActivateDrawnAbility));
                    }
                }
            }
            else if (publicView.Phase == GamePhaseV1.AwaitingAbilityResolution)
            {
                if (!HasViewedDrawnCard(privateView))
                {
                    _status.text = "Reveal and view your ability card before resolving it.";
                    return;
                }
                RenderAbilityResolution(privateView);
            }
            else if (publicView.Phase == GamePhaseV1.AwaitingPostResolutionDecision)
            {
                if (privateView.CanEndTurn)
                    CreateActionButton("END TURN", () => Submit(GameplayActionV1.EndTurn));
                if (privateView.CanCallAlzheimer)
                    CreateActionButton("CALL ALZHEIMER", () => Submit(GameplayActionV1.CallAlzheimer));
            }
        }

        private void AddRevealActions(PlayerGameViewV1 privateView)
        {
            if (privateView.Public.MatchCompleted) return;
            if (HasSelectedKnownCard(privateView))
                CreateActionButton("REVEAL SELECTED (5 SEC)", RevealSelectedCards);
            if (privateView.PendingDrawnCard != null)
                CreateActionButton("REVEAL DRAWN CARD (5 SEC)", RevealDrawnCard);
        }

        private void AddRoundResult(PlayerGameViewV1 privateView)
        {
            var publicView = privateView.Public;
            var result = publicView?.LastCompletedRound;
            if (result == null) return;
            CreateActionButton("Round results", () =>
            {
                _dismissedResultRound = 0;
                RenderActions(_network?.PrivateGame ?? privateView);
            });
            if (result.RoundNumber <= _dismissedResultRound) return;

            var text = new StringBuilder();
            text.AppendLine($"ROUND {result.RoundNumber} COMPLETE - {FormatRoundReason(result.Reason)}");
            text.AppendLine("Caller: " + (string.IsNullOrEmpty(result.CallerId)
                ? "None"
                : FindPlayerName(publicView, result.CallerId)));

            if (!string.IsNullOrEmpty(result.CallerId))
            {
                var queue = result.PendingFinalTurnPlayerIds != null && result.PendingFinalTurnPlayerIds.Length > 0
                    ? result.PendingFinalTurnPlayerIds
                    : result.RequiredFinalTurnPlayerIds;
                text.AppendLine("Final-turn order: " + FormatPlayerQueue(publicView, queue));
            }

            if (publicView.MatchCompleted)
                text.AppendLine("Match winners: " + FormatPlayerQueue(publicView, publicView.WinnerPlayerIds));

            _resultOverlay.SetActive(true);
            _resultOverlay.transform.SetAsLastSibling();
            var previousParent = _actionParent;
            _actionParent = _resultParent;
            var dismiss = CreateActionButton("HIDE ROUND RESULTS", () =>
            {
                _dismissedResultRound = result.RoundNumber;
                RenderActions(_network?.PrivateGame ?? privateView);
            });
            dismiss.interactable = !_submissionPending;
            AddInfoBlock(text.ToString());
            if (publicView.MatchCompleted)
            {
                AddInfoBlock(Array.IndexOf(publicView.WinnerPlayerIds ?? Array.Empty<string>(), _network?.LocalPlayerId) >= 0
                    ? "You won!" : "Match complete");
                AddInfoBlock(ClientLanguage.Translate("Reached 100 points:") + " " + string.Join(" / ",
                    (result.Scores ?? Array.Empty<PlayerRoundScoreViewV1>()).Where(s => s != null && s.CumulativeScore >= 100)
                        .Select(s => FindPlayerName(publicView, s.PlayerId))));
                AddInfoBlock("The lowest total score wins. Start again in this room or leave the room.");
                if (_network?.LocalPlayerId == publicView.HostPlayerId)
                    CreateActionButton("Start again", RestartMatch).interactable = !_roomUnavailable && !_restartPending;
                else AddInfoBlock("The host can start a fresh match for everyone in this room.");
                CreateActionButton("Leave room", LeaveTable);
            }
            RoundResultsPanel.AddScoreRow(_resultParent, "Player", "Base", "Round", "Total", true);
            if (result.Scores != null)
                foreach (var score in result.Scores.Where(s => s != null).OrderBy(s => s.CumulativeScore))
                    if (score != null)
                        RoundResultsPanel.AddScoreRow(_resultParent, FindPlayerName(publicView, score.PlayerId),
                            score.BaseScore.ToString(), score.AdjustedRoundScore.ToString(), score.CumulativeScore.ToString(),
                            winner: publicView.MatchCompleted && Array.IndexOf(publicView.WinnerPlayerIds ?? Array.Empty<string>(), score.PlayerId) >= 0);
            if (result.RevealedHands != null)
                foreach (var hand in result.RevealedHands)
                    if (hand != null)
                        RoundResultsPanel.AddHand(_resultParent, FindPlayerName(publicView, hand.PlayerId),
                            hand.Cards, FormatCard);
            _actionParent = previousParent;
        }

        private void RestartMatch()
        {
            var view = _network?.PublicGame;
            if (_roomUnavailable || _restartPending || _submissionPending || view?.MatchCompleted != true
                || view.HostPlayerId != _network.LocalPlayerId) return;
            _restartPending = true;
            RenderActions(_network.PrivateGame);
            _network.StartMatch();
        }

        private void RenderAbilityResolution(PlayerGameViewV1 privateView)
        {
            if (!privateView.AbilityDeadlineUtc.HasValue
                || privateView.AbilityDeadlineUtc.Value <= UtcNow)
            {
                CreateActionButton("ABILITY WINDOW CLOSED", () => { }).interactable = false;
                return;
            }

            var rank = CardRankName(privateView.PendingDrawnCard?.Rank);
            if (rank == "J")
            {
                var button = CreateActionButton("RESOLVE JACK ON SELECTED", ResolveJack);
                button.interactable = !_submissionPending && HasSelectedHandCard(privateView);
                return;
            }
            if (rank == "Q")
            {
                var button = CreateActionButton("RESOLVE QUEEN ON SELECTED", ResolveQueen);
                button.interactable = !_submissionPending && HasSelectedHandCard(privateView);
                return;
            }
            if (rank != "K")
                return;

            if (!HasSelectedHandCard(privateView) || !HasOpponentCard(privateView.Public))
            {
                var prompt = CreateActionButton("SELECT YOUR CARD TO SWAP", () => { });
                prompt.interactable = false;
                return;
            }

            if (_kingTargetPlayerId == null)
                CreateActionButton("TAP AN OPPONENT CARD", () => { }).interactable = false;
            else
            {
                AddInfoBlock($"Your card {_selectedHandIndex + 1} ? {FindPlayerName(privateView.Public, _kingTargetPlayerId)} card {_kingTargetIndex + 1}");
                CreateActionButton("CONFIRM SWAP", ConfirmKing);
            }
            CreateActionButton("CANCEL SELECTION", CancelSelection);
        }

        private bool CanTargetKing()
        {
            var view = _network?.PrivateGame;
            return !_roomUnavailable && !_submissionPending && view?.Public?.ActivePlayerId == _network?.LocalPlayerId
                && view.Public.Phase == GamePhaseV1.AwaitingAbilityResolution
                && view.PendingDrawnCard?.Rank == CardRankV1.King
                && view.AbilityDeadlineUtc > UtcNow;
        }

        private void RefreshTargets()
        {
            foreach (var pair in _table.Seats)
            {
                if (pair.Key == _network?.LocalPlayerId) continue;
                foreach (var card in pair.Value.Cards)
                {
                    card.SetInteractable(CanTargetKing() && _selectedHandIndex >= 0);
                    card.SetSelected(pair.Key == _kingTargetPlayerId && card.CardIndex == _kingTargetIndex);
                }
            }
        }

        private void ConfirmKing()
        {
            if (!CanTargetKing() || !HasSelectedHandCard(_network.PrivateGame)) return;
            var target = Array.Find(_network.PrivateGame.Public.Players, p => p.PlayerId == _kingTargetPlayerId);
            if (target == null || _kingTargetIndex < 0 || _kingTargetIndex >= target.HandCount)
            { CancelSelection(); return; }
            ResolveKing(_kingTargetPlayerId, _kingTargetIndex);
        }

        private void ClearKingTarget()
        {
            _kingTargetPlayerId = null;
            _kingTargetIndex = -1;
        }

        private void CancelSelection()
        {
            if (_submissionPending) return;
            ClearKingTarget();
            _selectedHandIndex = -1;
            _selectedPeekIndices.Clear();
            if (_network?.PrivateGame != null)
            {
                RenderHand(_network.PrivateGame);
                RenderActions(_network.PrivateGame);
            }
        }

        private bool HasOpponentCard(PublicGameViewV1 view)
        {
            if (view.Players == null)
                return false;
            foreach (var player in view.Players)
                if (player.PlayerId != _network?.LocalPlayerId && player.HandCount > 0)
                    return true;
            return false;
        }

        private bool HasSelectedHandCard(PlayerGameViewV1 view)
        {
            return view?.OwnHand != null
                && _selectedHandIndex >= 0
                && _selectedHandIndex < view.OwnHand.Length;
        }

        private bool CanSelectHand(PlayerGameViewV1 view)
        {
            if (_roomUnavailable || _submissionPending || _network?.HasCoherentState != true || view?.Public == null || view.OwnHand == null)
                return false;

            var publicView = view.Public;
            if (publicView.Phase == GamePhaseV1.WaitingForInitialPeeks)
                return !HasKnownHandCard(view);
            if (publicView.Phase == GamePhaseV1.AwaitingReactionResolution)
                return IsReactionWindowOpen(publicView) && !IsLocalReactionDone(publicView);
            if (publicView.ActivePlayerId != _network?.LocalPlayerId)
                return false;
            if (publicView.Phase == GamePhaseV1.AwaitingDrawResolution)
                return HasResolution(view, DrawResolutionOptionV1.Replace);
            return publicView.Phase == GamePhaseV1.AwaitingAbilityResolution
                && view.AbilityDeadlineUtc.HasValue
                && view.AbilityDeadlineUtc.Value > UtcNow;
        }

        private bool IsLocalReactionDone(PublicGameViewV1 view)
        {
            return view.ReactionDonePlayerIds != null
                && Array.IndexOf(view.ReactionDonePlayerIds, _network?.LocalPlayerId) >= 0;
        }

        private bool IsReactionWindowOpen(PublicGameViewV1 view)
        {
            return view?.Phase == GamePhaseV1.AwaitingReactionResolution
                && view.ReactionWindowId.HasValue
                && view.ReactionDeadlineUtc.HasValue
                && view.ReactionDeadlineUtc.Value > UtcNow;
        }

        private static string FormatReactionTargets(PublicGameViewV1 view)
        {
            var queenTargets = view?.QueenReactionTargets;
            if (queenTargets != null)
                return $"Match rank {CardRankName(queenTargets.QueenRank)} or {CardRankName(queenTargets.SelectedCardRank)}";

            var top = view?.DiscardPile != null && view.DiscardPile.Length > 0
                ? view.DiscardPile[view.DiscardPile.Length - 1]
                : null;
            return "Match rank " + CardRankName(top?.Rank);
        }

        private static bool HasKnownHandCard(PlayerGameViewV1 view)
        {
            if (view.OwnHand == null)
                return false;
            foreach (var slot in view.OwnHand)
                if (slot.KnownCard != null)
                    return true;
            return false;
        }

        private bool HasSelectedKnownCard(PlayerGameViewV1 view)
        {
            if (view.OwnHand == null)
                return false;
            if (_selectedHandIndex >= 0 && _selectedHandIndex < view.OwnHand.Length)
                return view.OwnHand[_selectedHandIndex].KnownCard != null;
            foreach (var index in _selectedPeekIndices)
                if (index >= 0 && index < view.OwnHand.Length && view.OwnHand[index].KnownCard != null)
                    return true;
            return false;
        }

        private static bool HasResolution(PlayerGameViewV1 view, DrawResolutionOptionV1 expected)
        {
            if (view.AvailableDrawResolutions == null)
                return false;
            foreach (var option in view.AvailableDrawResolutions)
                if (option == expected)
                    return true;
            return false;
        }

        private void SubmitPeek()
        {
            if (_selectedPeekIndices.Count != 2)
            {
                _status.text = "Select exactly two distinct card positions.";
                return;
            }
            _initialRevealRequested = true;
            var command = GameplayCommandV1.Create(GameplayActionV1.PeekInitialCards);
            command.FirstHandIndex = _selectedPeekIndices[0];
            command.SecondHandIndex = _selectedPeekIndices[1];
            SubmitCommand(command, preserveSelection: true);
        }

        private void SubmitReplace()
        {
            if (_selectedHandIndex < 0)
            {
                _status.text = "Select a hand position to replace.";
                return;
            }
            var command = GameplayCommandV1.Create(GameplayActionV1.ReplaceHandCard);
            command.HandIndex = _selectedHandIndex;
            SubmitCommand(command);
        }

        private void Submit(GameplayActionV1 action)
        {
            SubmitCommand(GameplayCommandV1.Create(action));
        }

        private void ResolveJack()
        {
            if (_selectedHandIndex < 0)
                return;
            _jackRevealIndex = _selectedHandIndex;
            var command = GameplayCommandV1.Create(GameplayActionV1.ResolveJackAbility);
            command.HandIndex = _selectedHandIndex;
            SubmitCommand(command);
        }

        private void ResolveQueen()
        {
            if (_selectedHandIndex < 0)
                return;
            var command = GameplayCommandV1.Create(GameplayActionV1.ResolveQueenAbility);
            command.HandIndex = _selectedHandIndex;
            SubmitCommand(command);
        }

        private void ResolveKing(string targetPlayerId, int targetHandIndex)
        {
            if (_selectedHandIndex < 0)
                return;
            var command = GameplayCommandV1.Create(GameplayActionV1.ResolveKingAbility);
            command.HandIndex = _selectedHandIndex;
            command.TargetPlayerId = targetPlayerId;
            command.TargetHandIndex = targetHandIndex;
            SubmitCommand(command);
        }

        private void SubmitReactionThrow()
        {
            var publicView = _network?.PublicGame;
            if (_selectedHandIndex < 0 || !IsReactionWindowOpen(publicView)
                || IsLocalReactionDone(publicView))
                return;

            SubmitCommand(GameplayCommandV1.CreateReactionThrow(
                _selectedHandIndex,
                publicView.ReactionWindowId.Value));
        }

        private void RevealSelectedCards()
        {
            var privateView = _network?.PrivateGame;
            if (privateView == null)
                return;
            var indices = _selectedHandIndex >= 0
                ? new[] { _selectedHandIndex }
                : _selectedPeekIndices.ToArray();
            RevealKnownCards(privateView, indices);
            RenderHand(privateView);
        }

        private void RevealDrawnCard()
        {
            var drawn = _network?.PrivateGame?.PendingDrawnCard;
            if (drawn == null)
                return;
            ShowDrawnCard(drawn);
            RenderActions(_network.PrivateGame);
        }

        private void ShowDrawnCard(CardViewV1 drawn)
        {
            _viewedDrawnCardId = drawn.PhysicalCardId;
            _drawnCardText.text = "Drawn card: " + FormatCard(drawn);
            _drawnArtwork.Reveal(FormatCard(drawn));
            _drawnCardImage.color = GameTheme.Card;
            _drawnRevealUntilUtc = UtcNow.AddSeconds(5);
        }

        private bool HasViewedDrawnCard(PlayerGameViewV1 privateView)
        {
            return privateView.PendingDrawnCard != null
                && !string.IsNullOrEmpty(privateView.PendingDrawnCard.PhysicalCardId)
                && privateView.PendingDrawnCard.PhysicalCardId == _viewedDrawnCardId;
        }

        private void RevealKnownCards(PlayerGameViewV1 privateView, IEnumerable<int> indices)
        {
            if (privateView?.OwnHand == null)
                return;
            foreach (var index in indices)
            {
                if (index >= 0 && index < privateView.OwnHand.Length
                    && privateView.OwnHand[index]?.KnownCard != null)
                {
                    _revealedHandIndices.Add(index);
                    _revealedCardIds[index] = privateView.OwnHand[index].KnownCard.PhysicalCardId;
                }
            }
            if (_revealedHandIndices.Count > 0)
            {
                _revealedRound = privateView.Public?.RoundNumber ?? 0;
                _handRevealUntilUtc = UtcNow.AddSeconds(5);
            }
        }

        private void SubmitReactionDone()
        {
            var windowId = _network?.PublicGame?.ReactionWindowId;
            if (!windowId.HasValue
                || !IsReactionWindowOpen(_network.PublicGame)
                || IsLocalReactionDone(_network.PublicGame))
                return;
            var command = GameplayCommandV1.Create(GameplayActionV1.MarkReactionDone);
            command.ReactionWindowId = windowId;
            SubmitCommand(command);
        }

        private void SubmitCommand(GameplayCommandV1 command, bool preserveSelection = false)
        {
            if (_roomUnavailable || _network == null || !_network.HasCoherentState) return;
            if (command == null || _submissionPending || !IsCommandCurrent(command))
                return;

            ClearKingTarget();
            _table.DismissMagnifier();
            _submissionPending = true;
            _pendingCommandId = command.CommandId;
            if (!preserveSelection)
            {
                _selectedHandIndex = -1;
                _selectedPeekIndices.Clear();
                foreach (var card in _cards)
                    if (card != null)
                        card.SetSelected(false);
            }

            _network.SubmitCommand(command);
            _status.text = "Submitting action...";
            if (_network.PrivateGame != null)
            {
                RenderHand(_network.PrivateGame);
                RenderActions(_network.PrivateGame);
            }
        }

        private bool IsCommandCurrent(GameplayCommandV1 command)
        {
            var own = _network.PrivateGame; var view = _network.PublicGame;
            bool Slot(int? index) => index.HasValue && index.Value >= 0 && index.Value < own.OwnHand.Length;
            var turn = view.ActivePlayerId == _network.LocalPlayerId;
            switch (command.Action)
            {
                case GameplayActionV1.DrawCard: return CanDraw();
                case GameplayActionV1.PeekInitialCards:
                    return view.Phase == GamePhaseV1.WaitingForInitialPeeks && !HasKnownHandCard(own)
                        && Slot(command.FirstHandIndex) && Slot(command.SecondHandIndex) && command.FirstHandIndex != command.SecondHandIndex;
                case GameplayActionV1.DiscardDrawnCard:
                    return turn && view.Phase == GamePhaseV1.AwaitingDrawResolution && HasResolution(own, DrawResolutionOptionV1.Discard);
                case GameplayActionV1.ReplaceHandCard:
                    return turn && view.Phase == GamePhaseV1.AwaitingDrawResolution && Slot(command.HandIndex) && HasResolution(own, DrawResolutionOptionV1.Replace);
                case GameplayActionV1.ActivateDrawnAbility:
                    return turn && view.Phase == GamePhaseV1.AwaitingDrawResolution && HasResolution(own, DrawResolutionOptionV1.ActivateAbility);
                case GameplayActionV1.CallAlzheimer: return turn && own.CanCallAlzheimer;
                case GameplayActionV1.EndTurn: return turn && own.CanEndTurn;
                case GameplayActionV1.ThrowReactionCard:
                case GameplayActionV1.MarkReactionDone:
                    return IsReactionWindowOpen(view) && !IsLocalReactionDone(view) && command.ReactionWindowId == view.ReactionWindowId
                        && (command.Action != GameplayActionV1.ThrowReactionCard || Slot(command.HandIndex));
                case GameplayActionV1.ResolveJackAbility:
                case GameplayActionV1.ResolveQueenAbility:
                case GameplayActionV1.ResolveKingAbility:
                    if (!turn || view.Phase != GamePhaseV1.AwaitingAbilityResolution || !Slot(command.HandIndex)
                        || !own.AbilityDeadlineUtc.HasValue || own.AbilityDeadlineUtc.Value <= UtcNow) return false;
                    var expected = command.Action == GameplayActionV1.ResolveJackAbility ? CardRankV1.Jack
                        : command.Action == GameplayActionV1.ResolveQueenAbility ? CardRankV1.Queen : CardRankV1.King;
                    if (own.PendingDrawnCard?.Rank != expected) return false;
                    if (expected != CardRankV1.King) return true;
                    var target = Array.Find(view.Players, p => p.PlayerId == command.TargetPlayerId && p.PlayerId != _network.LocalPlayerId);
                    return target != null && command.TargetHandIndex.HasValue && command.TargetHandIndex.Value >= 0 && command.TargetHandIndex.Value < target.HandCount;
                default: return false;
            }
        }

        private void HideDrawnArtwork()
        {
            _drawnArtwork?.Hide();
            if (_drawnCardImage != null)
                _drawnCardImage.color = GameTheme.Accent;
        }

        private Button CreateActionButton(string label, UnityEngine.Events.UnityAction action)
        {
            var button = CreateButton(_actionParent, label, label, 26, new Vector2(0.5f, 0.5f), action);
            var primary = label == "DRAW CARD" || label == "PEEK TWO CARDS" || label == "END TURN"
                || label == "DISCARD DRAWN" || label == "REACTION DONE";
            ButtonAppearance.Apply(button, secondary: !primary && label != "CALL ALZHEIMER", danger: label == "CALL ALZHEIMER");
            var rect = button.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            button.interactable = !_roomUnavailable && !_submissionPending;
            var layout = button.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 82f;
            return button;
        }

        private void LeaveTable()
        {
            _network?.LeaveRoom();
            SceneManager.LoadScene("MainMenu");
        }

        private static string FindPlayerName(PublicGameViewV1 view, string playerId)
        {
            if (string.IsNullOrEmpty(playerId))
                return "None";
            if (view.Players != null)
                foreach (var player in view.Players)
                    if (player.PlayerId == playerId)
                        return player.DisplayName;
            return playerId;
        }

        private static string FormatPlayers(PublicGameViewV1 view)
        {
            if (view.Players == null || view.Players.Length == 0)
                return "Waiting for player projections";

            var text = new StringBuilder();
            for (var i = 0; i < view.Players.Length; i++)
            {
                var player = view.Players[i];
                if (player == null)
                    continue;
                if (text.Length > 0)
                    text.Append(view.Players.Length <= 4 ? "\n" : "   |   ");
                text.Append(player.DisplayName)
                    .Append(" (")
                    .Append(player.HandCount)
                    .Append(" cards, total ")
                    .Append(player.CumulativeScore)
                    .Append(", penalty ")
                    .Append(player.RoundPenaltyPoints)
                    .Append(')');
            }
            return text.ToString();
        }

        private static string FormatPlayerQueue(PublicGameViewV1 view, string[] playerIds)
        {
            if (playerIds == null || playerIds.Length == 0)
                return "none";
            var names = new List<string>(playerIds.Length);
            foreach (var playerId in playerIds)
                names.Add(FindPlayerName(view, playerId));
            return string.Join(" -> ", names);
        }

        private static string FormatRoundReason(RoundCompletionReasonV1 reason)
        {
            return reason == RoundCompletionReasonV1.DrawPileExhausted
                ? "draw pile exhausted"
                : "final turns completed";
        }

        private static string FormatRoundHand(
            Dictionary<string, RoundEndHandViewV1> hands,
            string playerId)
        {
            if (!hands.TryGetValue(playerId ?? "", out var hand) || hand.Cards == null)
                return "not provided";
            if (hand.Cards.Length == 0)
                return "empty";

            var cards = new string[hand.Cards.Length];
            for (var i = 0; i < hand.Cards.Length; i++)
                cards[i] = FormatCard(hand.Cards[i]);
            return string.Join(", ", cards);
        }

        private void AddInfoBlock(string value)
        {
            var go = new GameObject("RoundResultDetails");
            go.transform.SetParent(_actionParent, false);
            var text = go.AddComponent<Text>();
            text.text = value;
            GameTheme.StyleText(text, false, TypographyWeight.Medium);
            text.fontSize = 23;
            text.color = GameTheme.Card;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var layout = go.AddComponent<LayoutElement>();
            layout.minHeight = 120f;
            layout.flexibleWidth = 1f;
        }

        private static string FormatPhase(GamePhaseV1 phase)
        {
            return phase switch
            {
                GamePhaseV1.WaitingForInitialPeeks => "Choose two cards to peek at. Remember them.",
                GamePhaseV1.AwaitingDraw => "Draw a card to begin your turn.",
                GamePhaseV1.AwaitingDrawResolution => "View your draw, then keep it or discard it.",
                GamePhaseV1.AwaitingAbilityResolution => "Choose a target for your special card.",
                GamePhaseV1.AwaitingPostResolutionDecision => "End your turn, or call Alzheimer.",
                GamePhaseV1.AwaitingReactionResolution => "Drag a hand card onto the discard pile, or choose Done.",
                GamePhaseV1.FinalPhase => "One last turn. Reactions are closed.",
                GamePhaseV1.RoundCompleted => "Round complete. Compare your scores.",
                _ => "Waiting for the next turn."
            };
        }

        private static string FormatCard(CardViewV1 card)
        {
            if (card == null)
                return "?";
            var rank = CardRankName(card.Rank);
            var suit = CardSuitName(card.Suit);
            return suit == "" ? rank : rank + " " + suit;
        }

        private static string CardRankName(CardRankV1? rank)
        {
            if (!rank.HasValue)
                return "?";
            return rank.Value switch
            {
                CardRankV1.Joker => "Joker",
                CardRankV1.Ace => "A",
                CardRankV1.Two => "2",
                CardRankV1.Three => "3",
                CardRankV1.Four => "4",
                CardRankV1.Five => "5",
                CardRankV1.Six => "6",
                CardRankV1.Seven => "7",
                CardRankV1.Eight => "8",
                CardRankV1.Nine => "9",
                CardRankV1.Ten => "10",
                CardRankV1.Jack => "J",
                CardRankV1.Queen => "Q",
                CardRankV1.King => "K",
                _ => "?"
            };
        }

        private static string CardSuitName(CardSuitV1 suit)
        {
            return suit switch
            {
                CardSuitV1.Clubs => "C",
                CardSuitV1.Diamonds => "D",
                CardSuitV1.Hearts => "H",
                CardSuitV1.Spades => "S",
                _ => ""
            };
        }

        private CardView CreateCard(Transform parent, int index, int count)
        {
            var go = new GameObject("PlayerCard" + (index + 1));
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            var height = count > 6 ? 215f : 250f;
            var viewportHeight = ((RectTransform)parent.parent).rect.height;
            if (viewportHeight > 16f)
                height = Mathf.Min(height, viewportHeight - 16f);
            var width = height * 0.72f;
            rect.sizeDelta = new Vector2(width, height);
            var layout = go.AddComponent<LayoutElement>();
            layout.preferredWidth = width;
            layout.preferredHeight = height;
            var image = go.AddComponent<Image>();
            image.color = GameTheme.Card;
            var button = go.AddComponent<Button>();
            var text = CreateText(go.transform, "CardLabel", "?", 54);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            text.color = GameTheme.Background;
            return go.AddComponent<CardView>();
        }

        private static Text CreatePile(Transform parent, string name, string label, Vector2 anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = SeatLayoutCalculator.PileCardSize;
            var image = go.AddComponent<Image>();
            image.color = name == "Draw Pile" ? GameTheme.Accent : GameTheme.Card;
            var border = go.AddComponent<Outline>();
            border.effectColor = GameTheme.Reward;
            border.effectDistance = new Vector2(2f, -2f);
            var text = CreateText(go.transform, "PileLabel", label, 30);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            text.color = name == "Draw Pile" ? GameTheme.Card : GameTheme.Background;
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            text.rectTransform.pivot = new Vector2(0.5f, 1f);
            text.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            text.rectTransform.sizeDelta = new Vector2(200f, 50f);
            text.fontSize = 22;
            text.color = GameTheme.Surface;
            return text;
        }

        private static Image CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static Text CreateText(Transform parent, string name, string value, int fontSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(800f, 100f);
            var text = go.AddComponent<Text>();
            text.text = value;
            var display = fontSize >= 38 || name == "Label" || name == "PileLabel" || name == "CardLabel";
            var weight = name == "CardLabel" ? TypographyWeight.Bold
                : name == "Label" || name == "PileLabel" || fontSize >= 38 ? TypographyWeight.SemiBold
                : name == "Players" || name == "ReactionTimer" || name == "KingSwapNotice"
                    || name == "Status" || name == "DrawnCardReveal" || name == "RoundResultDetails"
                    ? TypographyWeight.Medium
                    : TypographyWeight.Regular;
            GameTheme.StyleText(text, display, weight);
            text.fontSize = fontSize;
            if (fontSize >= 38)
            {
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 18;
                text.resizeTextMaxSize = fontSize;
            }
            text.alignment = TextAnchor.MiddleCenter;
            text.color = GameTheme.Card;
            text.raycastTarget = false;
            text.supportRichText = false;
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, int fontSize, Vector2 anchor, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = new Vector2(520f, 112f);
            var image = go.AddComponent<Image>();
            image.color = GameTheme.Accent;
            var button = go.AddComponent<Button>();
            ButtonAppearance.Apply(button);
            button.onClick.AddListener(action);
            var text = CreateText(go.transform, "Label", label, fontSize);
            text.color = GameTheme.Background;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            return button;
        }

        private static void SetAnchored(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
        }
    }
}
