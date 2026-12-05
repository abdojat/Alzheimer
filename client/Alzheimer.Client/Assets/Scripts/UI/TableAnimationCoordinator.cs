using System;
using System.Collections.Generic;
using Alzheimer.Client.Networking;
using UnityEngine;
using UnityEngine.UI;

namespace Alzheimer.Client.UI
{
    public sealed class TableAnimationCoordinator : MonoBehaviour
    {
        private const int MaximumMotions = 48;
        private readonly List<CardMotionView> _pool = new List<CardMotionView>();
        private RoundTableLayout _table;
        private RectTransform _layer;
        private RectTransform _draw, _discard;
        private Text _banner;
        private float _bannerUntil;
        private PublicGameViewV1 _previous;
        private PublicGameViewV1 _pendingDeal;
        private int _dealtRound;
        private int _round;
        private long _sequence;
        public int ActiveMotionCount { get; private set; }
        public void Initialize(RoundTableLayout table, RectTransform draw, RectTransform discard)
        {
            _table = table; _draw = draw; _discard = discard;
            var go = new GameObject("CardMotionLayer", typeof(RectTransform));
            go.transform.SetParent(table.transform, false);
            _layer = (RectTransform)go.transform;
            _layer.anchorMin = Vector2.zero; _layer.anchorMax = Vector2.one;
            _layer.offsetMin = _layer.offsetMax = Vector2.zero;
            _banner = RoundTableLayout.Label(_layer, "CallBanner", 32);
            _banner.rectTransform.sizeDelta = new Vector2(650, 90);
            _banner.color = GameTheme.Reward;
            _banner.gameObject.SetActive(false);
        }

        public void Observe(PublicGameViewV1 view)
        {
            if (view == null) return;
            if (_round != view.RoundNumber)
            {
                Cancel();
                _round = view.RoundNumber;
                _pendingDeal = view;
            }
            // Preserve a snapshot reference for resolving a removed slot's previous geometry.
            if (_previous == null) _previous = view;
        }

        public void ResetMatch()
        {
            Cancel();
            _round = 0;
            _dealtRound = 0;
            _previous = null;
        }

        private void Deal(PublicGameViewV1 view)
        {
            if (_dealtRound == view.RoundNumber) return;
            if (view.Phase == GamePhaseV1.WaitingForInitialPeeks && view.Players != null)
                {
                    _dealtRound = view.RoundNumber;
                    var hostIndex = Array.FindIndex(view.Players, p => p.PlayerId == view.HostPlayerId);
                    if (hostIndex < 0) hostIndex = 0;
                    for (var card = 0; card < 4; card++)
                        for (var offset = 0; offset < view.Players.Length; offset++)
                        {
                            var player = view.Players[(hostIndex + offset) % view.Players.Length];
                            if (card < player.HandCount)
                                Move(Point(_draw), Slot(player.PlayerId, card, player.HandCount), .24f, 20f,
                                    (card * view.Players.Length + offset) * .012f);
                        }
                }
        }

        public void Apply(GamePublicUpdateV1 update)
        {
            if (update == null || update.Sequence <= _sequence) return;
            _sequence = update.Sequence;
            var view = update.View;
            var action = update.Presentation;
            // State-only transitions (including reaction Done) must not interrupt a confirmed swap.
            if (action != null && action.Action != GameplayActionV1.MarkReactionDone) Cancel();
            if (view?.Phase == GamePhaseV1.WaitingForInitialPeeks && _dealtRound != view.RoundNumber)
                _pendingDeal = view;
            if (action != null)
            {
                var player = view?.Players == null ? null : Array.Find(view.Players, p => p.PlayerId == action.PlayerId);
                var count = player?.HandCount ?? 0;
                var drawn = SeatPoint(action.PlayerId) * .60f;
                var slot = Slot(action.PlayerId, action.HandIndex ?? 0, count);
                switch (action.Action)
                {
                    case GameplayActionV1.DrawCard:
                        Move(Point(_draw), drawn, TablePresentationSettings.MoveSeconds, 35); break;
                    case GameplayActionV1.DiscardDrawnCard:
                        Move(drawn, Point(_discard), TablePresentationSettings.MoveSeconds, 25, 0, TopFace(view)); break;
                    case GameplayActionV1.ReplaceHandCard:
                        Move(slot, Point(_discard), .28f, 25, 0, TopFace(view));
                        Move(drawn, slot, .30f, -25); break;
                    case GameplayActionV1.ResolveQueenAbility:
                        Move(Slot(action.PlayerId, action.HandIndex ?? 0, count + 1), Point(_discard), .30f, 30, 0, TopFace(view));
                        Move(drawn, Point(_discard), .24f, -25, 0, PreviousDiscardFace(view)); break;
                    case GameplayActionV1.ResolveKingAbility:
                        var source = Slot(action.PlayerId, action.HandIndex ?? 0, count, true);
                        var target = Slot(action.TargetPlayerId, action.TargetHandIndex ?? 0, HandCount(view, action.TargetPlayerId), true);
                        Move(source, target, TablePresentationSettings.SwapSeconds, 65);
                        Move(target, source, TablePresentationSettings.SwapSeconds, 65);
                        Move(drawn, Point(_discard), .24f, -20, 0, TopFace(view)); break;
                    case GameplayActionV1.ResolveJackAbility:
                        Move(drawn, Point(_discard), .26f, 20, 0, TopFace(view)); break;
                }
            }
            if (update.Events != null)
                foreach (var ev in update.Events)
                {
                    var count = HandCount(view, ev.PlayerId);
                    if (ev.Type == GameEventTypeV1.RoundStarted) _pendingDeal = view;
                    else if (ev.Type == GameEventTypeV1.ReactionCardThrown)
                        Move(Slot(ev.PlayerId, ev.HandIndex ?? 0, count + 1), Point(_discard), .23f, 35, 0, TopFace(view));
                    else if (ev.Type == GameEventTypeV1.IncorrectReactionThrow)
                    {
                        var oldCount = HandCount(_previous, ev.PlayerId);
                        var slot = Slot(ev.PlayerId, ev.HandIndex ?? 0, Math.Max(1, oldCount));
                        Move(slot, slot, .32f, 40);
                        if (count > oldCount) Move(Point(_draw), Slot(ev.PlayerId, count - 1, count), .30f, -30);
                        else Banner("+10 penalty · " + Name(view, ev.PlayerId));
                    }
                    else if (ev.Type == GameEventTypeV1.AlzheimerCalled) Banner("ALZHEIMER · " + Name(view, ev.PlayerId));
                    else if (ev.Type == GameEventTypeV1.RoundCompleted) Banner("ROUND COMPLETE");
                    else if (ev.Type == GameEventTypeV1.AbilityExpired)
                        Move(SeatPoint(ev.PlayerId) * .60f, Point(_discard), .26f, 15, 0, TopFace(view));
                }
            Observe(view);
            _previous = view;
        }

        private int HandCount(PublicGameViewV1 view, string id)
        {
            return view?.Players == null ? 0 : Array.Find(view.Players, p => p.PlayerId == id)?.HandCount ?? 0;
        }
        private static string Name(PublicGameViewV1 view, string id) =>
            view?.Players == null ? "" : Array.Find(view.Players, p => p.PlayerId == id)?.DisplayName ?? "";
        private Vector2 Point(Transform target) => _layer.InverseTransformPoint(target.position);
        private Vector2 SeatPoint(string id) => id != null && _table.Seats.TryGetValue(id, out var seat)
            ? Point(seat.Hand) : Vector2.zero;
        private Vector2 Slot(string id, int index, int count, bool rendered = false)
        {
            if (id == null || !_table.Seats.TryGetValue(id, out var seat)) return Vector2.zero;
            if (rendered && index >= 0 && index < seat.Cards.Count && seat.Cards[index].gameObject.activeSelf)
                return Point(seat.Cards[index].transform);
            var size = ((RectTransform)seat.transform).sizeDelta;
            count = Math.Max(1, count); index = Mathf.Clamp(index, 0, count - 1);
            var rect = SeatLayoutCalculator.CardRect(index, count, new Vector2(size.x - 12, size.y * .62f));
            return Point(seat.Hand) + rect.center;
        }
        private static string Face(CardViewV1 card)
        {
            if (card == null) return null;
            var rank = (int)card.Rank;
            var text = rank == 0 ? "Joker" : rank == 1 ? "A" : rank == 11 ? "J" : rank == 12 ? "Q" : rank == 13 ? "K" : rank.ToString();
            return text + (card.Suit == CardSuitV1.Hearts ? " H" : card.Suit == CardSuitV1.Diamonds ? " D" : card.Suit == CardSuitV1.Clubs ? " C" : card.Suit == CardSuitV1.Spades ? " S" : "");
        }
        private static string TopFace(PublicGameViewV1 view) => view?.DiscardPile == null || view.DiscardPile.Length == 0 ? null : Face(view.DiscardPile[view.DiscardPile.Length - 1]);
        private static string PreviousDiscardFace(PublicGameViewV1 view) => view?.DiscardPile == null || view.DiscardPile.Length < 2 ? null : Face(view.DiscardPile[view.DiscardPile.Length - 2]);
        private void Move(Vector2 from, Vector2 to, float seconds, float arc, float delay = 0, string face = null)
        {
            if (TablePresentationSettings.ReducedMotion) return;
            CardMotionView motion = null;
            foreach (var item in _pool) if (!item.IsRunning) { motion = item; break; }
            if (motion == null)
            {
                if (_pool.Count >= MaximumMotions) return;
                var go = new GameObject("MovingCard", typeof(RectTransform)); go.transform.SetParent(_layer, false);
                motion = go.AddComponent<CardMotionView>(); motion.Initialize(); _pool.Add(motion);
            }
            motion.Begin(from, to, seconds, arc, delay, face);
            ActiveMotionCount++;
        }
        private void Banner(string message)
        {
            _banner.text = message; _bannerUntil = Time.unscaledTime + 1.8f;
            _banner.gameObject.SetActive(true); _banner.transform.SetAsLastSibling();
        }
        private void LateUpdate()
        {
            if (_pendingDeal == null) return;
            Canvas.ForceUpdateCanvases();
            _table.RefreshGeometry();
            Deal(_pendingDeal);
            _pendingDeal = null;
        }

        private void Update()
        {
            ActiveMotionCount = 0;
            foreach (var motion in _pool)
            {
                if (TablePresentationSettings.ReducedMotion) motion.Stop();
                if (motion.Tick(Time.unscaledTime)) ActiveMotionCount++;
            }
            if (_banner != null && Time.unscaledTime >= _bannerUntil) _banner.gameObject.SetActive(false);
        }
        public void Cancel()
        {
            _pendingDeal = null;
            foreach (var motion in _pool) motion.Stop();
            ActiveMotionCount = 0;
            if (_banner != null) _banner.gameObject.SetActive(false);
        }
        private void OnDisable() { Cancel(); }
    }
}
