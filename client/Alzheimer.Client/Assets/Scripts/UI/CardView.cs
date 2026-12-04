using System;
using UnityEngine;
using UnityEngine.UI;

namespace Alzheimer.Client.UI
{
    public sealed class CardView : MonoBehaviour
    {
        public string PlayerId { get; private set; }
        public void BindPlayer(string playerId) { PlayerId = playerId; }

        public int CardIndex { get; private set; }
        public bool IsSelected { get; private set; }
        public bool IsRevealed { get; private set; }

        internal bool SuppressNextTap;
        private Vector2 _layoutTarget, _layoutFrom;
        private float _layoutUntil;
        private bool _layoutInitialized;
        private float _flipUntil;
        private Button _button;
        private Text _label;
        private Image _image;
        private PlayingCardArtwork _artwork;

        public event Action<CardView> Selected;

        public void Initialize(int cardIndex)
        {
            CardIndex = cardIndex;
            _button = GetComponent<Button>();
            _label = GetComponentInChildren<Text>(true);
            _image = GetComponent<Image>();
            if (_button == null)
                throw new InvalidOperationException("CardView requires a Button component.");
            // Card faces keep their suit ink and vanilla/green surface in every input state.
            _button.transition = Selectable.Transition.None;
            _artwork = new PlayingCardArtwork(transform);
            if (_label != null)
                _label.gameObject.SetActive(false);
            _button.onClick.AddListener(OnTapped);
            SetFaceDown();
            SetSelected(false);
        }

        private void OnTapped()
        {
            if (SuppressNextTap) { SuppressNextTap = false; return; }
            SetSelected(!IsSelected);
            Selected?.Invoke(this);
        }

        public void SetLayout(Vector2 point, Vector2 size)
        {
            var rect = (RectTransform)transform;
            rect.sizeDelta = size;
            if (_layoutInitialized && _layoutTarget == point) return;
            _layoutFrom = rect.anchoredPosition;
            _layoutTarget = point;
            if (!_layoutInitialized || TablePresentationSettings.ReducedMotion)
            { rect.anchoredPosition = point; _layoutUntil = 0f; }
            else _layoutUntil = Time.unscaledTime + .18f;
            _layoutInitialized = true;
        }

        private void Update()
        {
            if (_layoutUntil > 0f)
            {
                var layoutProgress = TablePresentationSettings.ReducedMotion ? 1f : Mathf.Clamp01(1f - (_layoutUntil - Time.unscaledTime) / .18f);
                ((RectTransform)transform).anchoredPosition = Vector2.Lerp(_layoutFrom, _layoutTarget, TablePresentationSettings.Ease(layoutProgress));
                if (layoutProgress >= 1f) _layoutUntil = 0f;
            }
            if (_flipUntil <= 0f) return;
            var remaining = _flipUntil - Time.unscaledTime;
            if (remaining <= 0f || TablePresentationSettings.ReducedMotion)
            { _flipUntil = 0f; transform.localScale = Vector3.one; return; }
            var t = 1f - remaining / TablePresentationSettings.FlipSeconds;
            transform.localScale = new Vector3(Mathf.Max(.08f, TablePresentationSettings.Ease(t)), 1f, 1f);
        }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            if (_image != null)
                _image.color = IsRevealed ? GameTheme.Card : GameTheme.Accent;
            _artwork?.SetSelected(selected);
        }

        public void SetInteractable(bool interactable)
        {
            if (_button != null)
                _button.interactable = interactable;
        }

        public void Reveal(string value)
        {
            if (!IsRevealed && !TablePresentationSettings.ReducedMotion)
                _flipUntil = Time.unscaledTime + TablePresentationSettings.FlipSeconds;
            IsRevealed = true;
            if (_label != null)
                _label.text = value;
            _artwork?.Reveal(value);
            SetSelected(IsSelected);
        }

        public void SetFaceDown()
        {
            _flipUntil = 0f;
            transform.localScale = Vector3.one;
            IsRevealed = false;
            if (_label != null)
                _label.text = "?";
            _artwork?.Hide();
            SetSelected(IsSelected);
        }
    }

    // Presentation only: receives an already authorized display value, never a deck or hidden slot.
    internal sealed class PlayingCardArtwork
    {
        private static Sprite _cardShape;
        private readonly Text _top;
        private readonly Text _bottom;
        private readonly Text _center;
        private readonly Text _back;
        private readonly Outline _border;

        public PlayingCardArtwork(Transform parent)
        {
            var surface = parent.GetComponent<Image>();
            if (surface != null)
            {
                surface.sprite = CardShape();
                surface.type = Image.Type.Sliced;
            }
            var frame = new GameObject("CardFrame", typeof(RectTransform), typeof(Image), typeof(Outline));
            frame.transform.SetParent(parent, false);
            var rect = frame.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(8f, 8f);
            rect.offsetMax = new Vector2(-8f, -8f);
            var image = frame.GetComponent<Image>();
            // Only the border emits geometry: an opaque Outline over a filled rectangle
            // would paint over the card face when useGraphicAlpha is disabled.
            image.sprite = GameTheme.Paper;
            image.type = Image.Type.Sliced;
            image.fillCenter = false;
            image.pixelsPerUnitMultiplier = 6f;
            image.color = GameTheme.Alpha(GameTheme.Card, 0.05f);
            image.raycastTarget = false;
            _border = frame.GetComponent<Outline>();
            _border.useGraphicAlpha = false;
            _border.effectDistance = new Vector2(2f, -2f);
            _top = AddLabel(parent, "TopCorner", new Vector2(0.04f, 0.68f), new Vector2(0.34f, 0.98f), 29);
            _bottom = AddLabel(parent, "BottomCorner", new Vector2(0.66f, 0.02f), new Vector2(0.96f, 0.32f), 29);
            _bottom.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            _center = AddLabel(parent, "SuitPips", new Vector2(0.26f, 0.18f), new Vector2(0.74f, 0.82f), 31);
            _back = AddLabel(parent, "CardBackPattern", new Vector2(0.10f, 0.06f), new Vector2(0.90f, 0.94f), 25);
            _back.color = GameTheme.Ink;
            _back.text = "\u25c6";
            _back.fontSize = 64;
            _back.resizeTextMaxSize = 64;
            SetSelected(false);
            Hide();
        }

        public void SetSelected(bool selected)
        {
            _border.effectColor = selected
                ? GameTheme.Reward : GameTheme.Ink;
            _border.effectDistance = selected ? new Vector2(3f, -3f) : new Vector2(1f, -1f);
        }

        public void Hide()
        {
            _top.text = _bottom.text = _center.text = "";
            _back.gameObject.SetActive(true);
        }

        public void Reveal(string value)
        {
            _back.gameObject.SetActive(false);
            var parts = (value ?? "?").Split(' ');
            var rank = parts[0];
            var suitCode = parts.Length > 1 ? parts[1] : "";
            var suit = suitCode switch { "H" => "♥", "D" => "♦", "C" => "♣", "S" => "♠", _ => "★" };
            var ink = suitCode == "H" || suitCode == "D"
                ? GameTheme.DangerInk : GameTheme.Background;
            _top.color = _bottom.color = _center.color = ink;
            _top.text = _bottom.text = (rank == "Joker" ? "★" : rank) + "\n" + suit;
            _center.fontSize = 34;
            if (int.TryParse(rank, out var number) && number >= 2 && number <= 10)
            {
                var pips = new System.Text.StringBuilder();
                for (var row = 0; row < number / 2; row++)
                {
                    if (row > 0) pips.Append('\n');
                    pips.Append(suit).Append(' ').Append(suit);
                }
                if (number % 2 == 1) pips.Append('\n').Append(suit);
                _center.text = pips.ToString();
            }
            else
            {
                _center.fontSize = 52;
                _center.text = rank == "A" ? suit : (rank == "Joker" ? "★\nJOKER" : rank + "\n" + suit);
            }
        }

        private static Text AddLabel(Transform parent, string name, Vector2 min, Vector2 max, int size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = go.GetComponent<Text>();
            text.font = GameTheme.SymbolFont;
            text.fontSize = size;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 12;
            text.resizeTextMaxSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }

        private static Sprite CardShape()
        {
            if (_cardShape != null) return _cardShape;
            const int size = 64;
            const float radius = 10f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "RuntimeRoundedCard";
            texture.hideFlags = HideFlags.HideAndDontSave;
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius), 0f);
                    var dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius), 0f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f,
                        Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy)));
                }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            _cardShape = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(12f, 12f, 12f, 12f));
            _cardShape.hideFlags = HideFlags.HideAndDontSave;
            return _cardShape;
        }
    }
}
