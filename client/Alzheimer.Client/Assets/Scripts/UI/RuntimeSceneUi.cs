using UnityEngine;

namespace Alzheimer.Client.UI
{
    // One modal per screen; the backdrop consumes the dismissing tap.
    public static class InformationPopup
    {
        public static GameObject Show(Transform parent, string title, string message)
        {
            var existing = parent.Find("InformationPopup");
            if (existing != null)
            {
                existing.gameObject.SetActive(false);
                Object.Destroy(existing.gameObject);
            }
            var overlay = new GameObject("InformationPopup", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            overlay.transform.SetParent(parent, false);
            var rect = (RectTransform)overlay.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            overlay.GetComponent<UnityEngine.UI.Image>().color = GameTheme.Alpha(GameTheme.Background, 0.7f);
            var dismiss = overlay.GetComponent<UnityEngine.UI.Button>();
            dismiss.transition = UnityEngine.UI.Selectable.Transition.None;
            dismiss.onClick.AddListener(() => overlay.SetActive(false));
            var panel = new GameObject("Dialog", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            panel.transform.SetParent(overlay.transform, false);
            var bounds = (RectTransform)panel.transform;
            bounds.anchorMin = new Vector2(.22f, .26f); bounds.anchorMax = new Vector2(.78f, .74f);
            bounds.offsetMin = bounds.offsetMax = Vector2.zero;
            GameTheme.PaperPanel(panel.GetComponent<UnityEngine.UI.Image>(), GameTheme.Surface);
            panel.GetComponent<UnityEngine.UI.Button>().transition = UnityEngine.UI.Selectable.Transition.None;
            var label = new GameObject("Message", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            label.transform.SetParent(panel.transform, false);
            var text = label.GetComponent<UnityEngine.UI.Text>();
            GameTheme.StyleText(text, false, TypographyWeight.Medium);
            text.fontSize = 30; text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 18; text.resizeTextMaxSize = 30;
            text.alignment = TextAnchor.MiddleCenter; text.color = GameTheme.Ink;
            text.supportRichText = false; text.raycastTarget = false;
            text.text = title + "\n\n" + message + "\n\nTap outside to close";
            var textRect = (RectTransform)label.transform;
            textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(28, 20); textRect.offsetMax = new Vector2(-28, -20);
            overlay.transform.SetAsLastSibling();
            return overlay;
        }
    }

    // Decorative pieces never intercept input and never contain live game identities.
    internal static class PartyBackdrop
    {
        public static void Panel(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<UnityEngine.UI.Image>();
            GameTheme.PaperPanel(image, GameTheme.DeepSurface); image.raycastTarget = false;
        }
        public static void Menu(Transform parent)
        {
            var sticker = new GameObject("TitleSticker", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            sticker.transform.SetParent(parent, false);
            var titleRect = (RectTransform)sticker.transform;
            titleRect.anchorMin = titleRect.anchorMax = new Vector2(.25f, .84f);
            titleRect.sizeDelta = new Vector2(560, 115);
            titleRect.localRotation = Quaternion.Euler(0, 0, -3);
            var titleImage = sticker.GetComponent<UnityEngine.UI.Image>();
            GameTheme.Rounded(titleImage); titleImage.color = GameTheme.Ink; titleImage.raycastTarget = false;
            Panel(parent, "RoomPaper", new Vector2(.51f, .025f), new Vector2(.985f, .965f));
            Card(parent, "DecorativeBack", new Vector2(.225f, .59f), -16, false);
            Card(parent, "DecorativeAce", new Vector2(.28f, .59f), 12, true);
        }
        private static void Card(Transform parent, string name, Vector2 anchor, float rotation, bool face)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = anchor; rect.sizeDelta = new Vector2(130, 182);
            rect.localRotation = Quaternion.Euler(0, 0, rotation);
            var image = go.GetComponent<UnityEngine.UI.Image>();
            image.color = face ? GameTheme.Card : GameTheme.Accent; image.raycastTarget = false;
            var shadow = go.AddComponent<UnityEngine.UI.Shadow>(); shadow.effectColor = GameTheme.Ink; shadow.effectDistance = new Vector2(5, -6);
            var artwork = new PlayingCardArtwork(go.transform);
            if (face) artwork.Reveal("A H"); else artwork.Hide();
        }
    }

    // Dynamic player names and input values may switch script after creation.
    internal sealed class PartyTextTypography : MonoBehaviour
    {
        public bool Display;
        public bool UserContent;
        public TypographyWeight Weight = TypographyWeight.Regular;
        public TextDirection Direction = TextDirection.Auto;
        private string _last;
        private string _source;
        private string _displaySource;
        private bool _arabic;
        private bool _hasAlignment;
        private TextAnchor _requestedAlignment;
        private TextAnchor _renderedAlignment;
        private UnityEngine.UI.Text _text;
        public void Refresh()
        {
            if (_text == null) _text = GetComponent<UnityEngine.UI.Text>();
            CaptureRequestedAlignment();
            if (_text.text != _last) _source = _text.text;
            _arabic = ClientLanguage.Arabic;
            var translated = UserContent ? _source : ClientLanguage.Translate(_source);
            _displaySource = translated;
            _text.font = GameTheme.FontFor(translated, Display, Weight);
            _last = ClientLanguage.Shape(translated);
            _text.text = _last;
            ApplyAlignment(translated);
        }
        private void LateUpdate()
        {
            if (_text == null || _last != _text.text || _arabic != ClientLanguage.Arabic)
            {
                Refresh();
                return;
            }
            if (_text.alignment != _renderedAlignment)
            {
                CaptureRequestedAlignment();
                ApplyAlignment(_displaySource);
            }
        }

        private void CaptureRequestedAlignment()
        {
            if (!_hasAlignment || _text.alignment != _renderedAlignment)
            {
                _requestedAlignment = _text.alignment;
                _hasAlignment = true;
            }
        }

        private void ApplyAlignment(string value)
        {
            var vertical = (int)_requestedAlignment / 3;
            var horizontal = (int)_requestedAlignment % 3;
            if (horizontal != 1)
            {
                var rightAligned = Direction == TextDirection.Auto && ClientLanguage.ContainsArabic(value);
                horizontal = rightAligned ? 2 : 0;
            }
            _renderedAlignment = (TextAnchor)(vertical * 3 + horizontal);
            _text.alignment = _renderedAlignment;
        }
    }

    public sealed class RuntimeSceneUi : MonoBehaviour
    {
    }
}
