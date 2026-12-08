using System;
using System.Collections.Generic;
using Alzheimer.Client.Networking;
using UnityEngine;
using UnityEngine.UI;

namespace Alzheimer.Client.UI
{
    public sealed class PlayerSeatView : MonoBehaviour
    {
        public string PlayerId { get; private set; }
        public RectTransform Hand { get; private set; }
        public readonly List<CardView> Cards = new List<CardView>();
        private Text _name;
        private Image _badge;
        private Outline _outline;
        private bool _active;
        private bool _local;
        private RectTransform _rect;

        public void Initialize(string playerId)
        {
            PlayerId = playerId;
            _rect = (RectTransform)transform;
            _badge = gameObject.AddComponent<Image>();
            GameTheme.Rounded(_badge);
            _badge.raycastTarget = false;
            _outline = gameObject.AddComponent<Outline>();
            _outline.effectDistance = new Vector2(2, -2);
            _outline.useGraphicAlpha = false;
            _name = RoundTableLayout.Label(transform, "SeatStatus", 22);
            GameTheme.StyleText(_name, true, TypographyWeight.Medium);
            _name.rectTransform.anchorMin = new Vector2(0f, 0.7f);
            _name.rectTransform.anchorMax = Vector2.one;
            _name.rectTransform.offsetMin = _name.rectTransform.offsetMax = Vector2.zero;
            _name.resizeTextForBestFit = true;
            _name.resizeTextMinSize = 14;
            _name.resizeTextMaxSize = 23;
            var hand = new GameObject("Cards", typeof(RectTransform));
            hand.transform.SetParent(transform, false);
            Hand = (RectTransform)hand.transform;
            Hand.anchorMin = new Vector2(0f, 0f);
            Hand.anchorMax = new Vector2(1f, 0.68f);
            Hand.offsetMin = Hand.offsetMax = Vector2.zero;
        }

        public void Render(PublicPlayerViewV1 player, PublicGameViewV1 view, bool local, bool selectable,
            Action<CardView> selected)
        {
            var done = Array.IndexOf(view.ReactionDonePlayerIds ?? Array.Empty<string>(), PlayerId) >= 0;
            var active = view.ActivePlayerId == PlayerId;
            _active = active;
            _local = local;
            _outline.effectColor = active ? GameTheme.Reward : local ? GameTheme.Success : Color.clear;
            _name.rectTransform.anchorMin = new Vector2(0f, local ? 0f : .7f);
            _name.rectTransform.anchorMax = new Vector2(1f, local ? .3f : 1f);
            Hand.anchorMin = new Vector2(0f, local ? .32f : 0f);
            Hand.anchorMax = new Vector2(1f, local ? 1f : .68f);
            _name.text = player.DisplayName + (local ? " · YOU" : "")
                + (view.HostPlayerId == PlayerId ? " · HOST" : "")
                + (active ? " · TURN" : "") + (done ? " · DONE" : "")
                + (view.CallerId == PlayerId ? " · ALZHEIMER" : "")
                + $"\n{player.HandCount} cards · {player.CumulativeScore} pts"
                + (player.RoundPenaltyPoints > 0 ? $" · +{player.RoundPenaltyPoints}" : "");
            _badge.color = active ? GameTheme.DeepSurface
                : local ? GameTheme.DeepSurface : GameTheme.DeepSurface;
            Reconcile(player.HandCount, selectable, selected);
        }

        private void Update()
        {
            if (!_active || _outline == null) return;
            var alpha = TablePresentationSettings.ReducedMotion ? 1f : .65f + .35f * Mathf.Sin(Time.unscaledTime * 3f);
            _outline.effectColor = GameTheme.Alpha(GameTheme.Reward, alpha);
        }

        public void Reconcile(int count, bool selectable, Action<CardView> selected)
        {
            if (count < 0 || count > 216) throw new ArgumentOutOfRangeException(nameof(count));
            while (Cards.Count < count)
            {
                var index = Cards.Count;
                var go = new GameObject("PlayerCard" + (index + 1), typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(Hand, false);
                var card = go.AddComponent<CardView>();
                card.Initialize(index);
                card.BindPlayer(PlayerId);
                go.AddComponent<CardMagnifierGesture>().Initialize(card, GetComponentInParent<RoundTableLayout>());
                card.Selected += c => selected?.Invoke(c);
                Cards.Add(card);
            }
            for (var i = 0; i < Cards.Count; i++)
            {
                var card = Cards[i];
                card.gameObject.SetActive(i < count);
                card.SetFaceDown();
                card.SetSelected(false);
                card.SetInteractable(selectable && i < count);
            }
            LayoutCards(count);
        }

        public void LayoutCards(int count)
        {
            var space = new Vector2(_rect.sizeDelta.x - 12f, _rect.sizeDelta.y * 0.68f);
            if (_local)
            {
                var table = GetComponentInParent<RoundTableLayout>();
                var available = table != null ? ((RectTransform)table.transform).rect.width - 40f : 550f;
                space.x = Mathf.Max(space.x, available);
                Hand.sizeDelta = new Vector2(space.x - _rect.sizeDelta.x,
                    Mathf.Max(0f, 176f - _rect.sizeDelta.y * .68f));
            }
            for (var i = 0; i < count && i < Cards.Count; i++)
            {
                var bounds = _local
                    ? SeatLayoutCalculator.LocalCardRect(i, count, space.x)
                    : SeatLayoutCalculator.CardRect(i, count, space);
                var rect = (RectTransform)Cards[i].transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                Cards[i].SetLayout(bounds.center, bounds.size);
            }
        }
    }
}
