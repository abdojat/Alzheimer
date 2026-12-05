using System;
using System.Collections.Generic;
using Alzheimer.Client.Networking;
using UnityEngine;
using UnityEngine.UI;

namespace Alzheimer.Client.UI
{
    public sealed class RoundTableLayout : MonoBehaviour
    {
        public readonly Dictionary<string, PlayerSeatView> Seats = new Dictionary<string, PlayerSeatView>();
        public event Action BackgroundTapped;
        public int RenderRevision { get; private set; }
        public RectTransform ReactionDropTarget;
        public Func<CardView, bool> CanDragReaction;
        public Action<CardView> ReactionDropped;
        private GameObject _magnifier;
        private Text _magnifierLabel;
        private RectTransform _rect;
        private PublicGameViewV1 _view;
        private string _localId;
        private Vector2 _lastSize;
        private static Sprite _oval;
        public static Sprite OvalSprite
        {
            get
            {
                if (_oval != null) return _oval;
                const int size = 512;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color[size * size];
                for (var y = 0; y < size; y++)
                    for (var x = 0; x < size; x++)
                    {
                        var distance = new Vector2(x - (size - 1) / 2f, y - (size - 1) / 2f).magnitude;
                        pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(size / 2f - 1f - distance));
                    }
                texture.SetPixels(pixels);
                texture.Apply(false, true);
                _oval = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
                return _oval;
            }
        }

        public void Initialize()
        {
            _rect = (RectTransform)transform;
            var background = gameObject.AddComponent<Image>();
            background.color = Color.clear;
            gameObject.AddComponent<Button>().onClick.AddListener(() => BackgroundTapped?.Invoke());
            Surface("GoldenRim", new Vector2(0.035f, 0.04f), new Vector2(0.965f, 0.96f), GameTheme.Ink);
            Surface("EmeraldFelt", new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f), GameTheme.Background);
            Surface("FeltHighlight", new Vector2(0.10f, 0.12f), new Vector2(0.90f, 0.88f), GameTheme.Alpha(GameTheme.Reward, 0.035f));
        }

        public void Render(PublicGameViewV1 view, string localId, Action<CardView> selected, bool targetable)
        {
            RenderRevision++;
            _view = view;
            _localId = localId;
            if (view?.Players == null || view.Players.Length < 2) return;
            var present = new HashSet<string>();
            foreach (var player in view.Players)
            {
                present.Add(player.PlayerId);
                if (!Seats.TryGetValue(player.PlayerId, out var seat))
                {
                    var go = new GameObject("Seat_" + player.PlayerId, typeof(RectTransform));
                    go.transform.SetParent(transform, false);
                    seat = go.AddComponent<PlayerSeatView>();
                    seat.Initialize(player.PlayerId);
                    Seats.Add(player.PlayerId, seat);
                }
                seat.gameObject.SetActive(true);
                seat.Render(player, view, player.PlayerId == localId, targetable && player.PlayerId != localId, selected);
            }
            foreach (var pair in Seats)
                if (!present.Contains(pair.Key)) pair.Value.gameObject.SetActive(false);
            Layout();
        }

        private void LateUpdate()
        {
            if (_rect.rect.size != _lastSize) Layout();
        }

        public void RefreshGeometry() { Layout(); }

        private void Layout()
        {
            _lastSize = _rect.rect.size;
            if (_view?.Players == null || _view.Players.Length < 2) return;
            var count = _view.Players.Length;
            var localIndex = Array.FindIndex(_view.Players, p => p.PlayerId == _localId);
            if (localIndex < 0) localIndex = 0;
            for (var i = 0; i < count; i++)
            {
                var player = _view.Players[i];
                var seat = Seats[player.PlayerId];
                var rect = (RectTransform)seat.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = SeatLayoutCalculator.SeatSize(count, _lastSize) * (player.PlayerId == _localId ? 1.38f : 1f);
                rect.anchoredPosition = SeatLayoutCalculator.Position(SeatLayoutCalculator.RelativeIndex(i, localIndex, count), count, _lastSize);
                seat.LayoutCards(player.HandCount);
            }
        }

        private void Surface(string name, Vector2 min, Vector2 max, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var image = go.GetComponent<Image>();
            image.sprite = OvalSprite;
            image.color = color;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public void ShowMagnifier(CardView card)
        {
            if (_magnifier == null)
            {
                _magnifier = new GameObject("CardMagnifier", typeof(RectTransform), typeof(Image));
                _magnifier.transform.SetParent(transform, false);
                var image = _magnifier.GetComponent<Image>();
                image.color = GameTheme.Accent; image.raycastTarget = false;
                var rect = image.rectTransform;
                rect.sizeDelta = new Vector2(190, 245);
                new PlayingCardArtwork(_magnifier.transform).Hide();
                _magnifierLabel = Label(_magnifier.transform, "PositionCaption", 22);
                _magnifierLabel.rectTransform.anchoredPosition = new Vector2(0, -150);
                _magnifierLabel.rectTransform.sizeDelta = new Vector2(300, 65);
            }
            _magnifier.SetActive(true);
            _magnifier.transform.SetAsLastSibling();
            var point = (Vector2)transform.InverseTransformPoint(card.transform.position) + new Vector2(0, 170);
            point.x = Mathf.Clamp(point.x, -_rect.rect.width / 2 + 155, _rect.rect.width / 2 - 155);
            point.y = Mathf.Clamp(point.y, -_rect.rect.height / 2 + 190, _rect.rect.height / 2 - 145);
            ((RectTransform)_magnifier.transform).anchoredPosition = point;
            var player = Array.Find(_view.Players, p => p.PlayerId == card.PlayerId);
            _magnifierLabel.text = $"{player?.DisplayName} ? card {card.CardIndex + 1}";
        }

        public void DismissMagnifier()
        {
            if (_magnifier != null) _magnifier.SetActive(false);
        }

        public static Text Label(Transform parent, string name, int size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            GameTheme.StyleText(text, size >= 28 || name == "Label");
            text.fontSize = size; text.color = GameTheme.Card;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Min(14, size);
            text.resizeTextMaxSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.supportRichText = false;
            return text;
        }
    }
}
