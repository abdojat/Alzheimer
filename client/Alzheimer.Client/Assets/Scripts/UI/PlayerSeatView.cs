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
        private RectTransform _rect;

        public void Initialize(string playerId)
        {
            PlayerId = playerId;
            _rect = (RectTransform)transform;
            _badge = gameObject.AddComponent<Image>();
            _badge.sprite = RoundTableLayout.OvalSprite;
            _badge.raycastTarget = false;
            _name = RoundTableLayout.Label(transform, "SeatStatus", 22);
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
            _name.text = player.DisplayName + (local ? " · YOU" : "")
                + (view.HostPlayerId == PlayerId ? " · HOST" : "")
                + (active ? " · TURN" : "") + (done ? " · DONE" : "")
                + (view.CallerId == PlayerId ? " · ALZHEIMER" : "")
                + $"\n{player.HandCount} cards · {player.CumulativeScore} pts"
                + (player.RoundPenaltyPoints > 0 ? $" · +{player.RoundPenaltyPoints}" : "");
            _badge.color = active ? new Color(0.35f, 0.38f, 0.12f, 0.85f)
                : local ? new Color(0.05f, 0.35f, 0.32f, 0.8f) : new Color(0.02f, 0.14f, 0.15f, 0.65f);
            Reconcile(player.HandCount, selectable, selected);
        }

        public void Reconcile(int count, bool selectable, Action<CardView> selected)
        {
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
            var space = new Vector2(_rect.sizeDelta.x - 12f, _rect.sizeDelta.y * 0.62f);
            for (var i = 0; i < count && i < Cards.Count; i++)
            {
                var bounds = SeatLayoutCalculator.CardRect(i, count, space);
                var rect = (RectTransform)Cards[i].transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = bounds.size;
                rect.anchoredPosition = bounds.center;
            }
        }
    }
}
