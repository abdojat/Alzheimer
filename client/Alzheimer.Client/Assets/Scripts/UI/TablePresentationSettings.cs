using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Alzheimer.Client.UI
{
    public static class TablePresentationSettings
    {
        public const float MoveSeconds = .28f;
        public const float FlipSeconds = .25f;
        public const float SwapSeconds = 1.8f;
        public const float BannerSeconds = .60f;
        public static bool ReducedMotion
        {
            get => PlayerPrefs.GetInt("Alzheimer.ReducedMotion", 0) != 0;
            set => PlayerPrefs.SetInt("Alzheimer.ReducedMotion", value ? 1 : 0);
        }
        public static bool Sound
        {
            get => PlayerPrefs.GetInt("Alzheimer.Sound", 1) != 0;
            set => PlayerPrefs.SetInt("Alzheimer.Sound", value ? 1 : 0);
        }
        public static bool Vibration
        {
            get => PlayerPrefs.GetInt("Alzheimer.Vibration", 0) != 0;
            set => PlayerPrefs.SetInt("Alzheimer.Vibration", value ? 1 : 0);
        }
        public static float Volume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat("Alzheimer.Volume", .35f));
            set => PlayerPrefs.SetFloat("Alzheimer.Volume", Mathf.Clamp01(value));
        }
        public static float Ease(float value) => value * value * (3f - 2f * value);
    }

    // Labels are separate graphics in uGUI; colour them as interactability changes.
    internal sealed class ButtonLabelTheme : MonoBehaviour
    {
        public bool Secondary;
        private void LateUpdate()
        {
            var button = GetComponent<Button>();
            var label = GetComponentInChildren<Text>();
            if (label != null)
                label.color = !button.IsInteractable() ? GameTheme.DisabledText
                    : Secondary ? GameTheme.Card : GameTheme.Ink;
            if (label != null) label.font = GameTheme.FontFor(label.text, true, TypographyWeight.SemiBold);
        }
    }

    internal static class ButtonAppearance
    {
        public static void Apply(Button button, bool secondary = false, bool danger = false)
        {
            var image = button.GetComponent<Image>();
            image.color = Color.white;
            GameTheme.Rounded(image, pill: true);
            if (button.GetComponent<ButtonPressFeedback>() == null) button.gameObject.AddComponent<ButtonPressFeedback>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = secondary ? GameTheme.Background : danger ? GameTheme.Danger : GameTheme.Accent;
            colors.highlightedColor = secondary ? GameTheme.Background : danger ? Color.Lerp(GameTheme.Danger, GameTheme.Card, .15f) : GameTheme.Hover;
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = secondary ? GameTheme.Background : danger ? Color.Lerp(GameTheme.Danger, GameTheme.Background, .15f) : GameTheme.Pressed;
            colors.disabledColor = GameTheme.Disabled;
            colors.fadeDuration = .08f;
            button.colors = colors;
            var labelState = button.GetComponent<ButtonLabelTheme>() ?? button.gameObject.AddComponent<ButtonLabelTheme>();
            labelState.Secondary = secondary;
            var outline = button.GetComponent<Outline>() ?? button.gameObject.AddComponent<Outline>();
            outline.effectColor = GameTheme.Ink;
            outline.effectDistance = new Vector2(2f, -2f);
            Shadow shadow = null;
            foreach (var effect in button.GetComponents<Shadow>()) if (effect.GetType() == typeof(Shadow)) shadow = effect;
            if (shadow == null) shadow = button.gameObject.AddComponent<Shadow>();
            shadow.effectColor = GameTheme.Ink;
            shadow.effectDistance = new Vector2(3f, -6f);
        }
    }

    // Move the label instead of the layout rect, so press feedback cannot disturb layout or hit targets.
    internal sealed class ButtonPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private RectTransform _label;
        private Vector2 _rest;
        private bool _pressed;
        public void OnPointerDown(PointerEventData data)
        {
            if (!GetComponent<Button>().IsInteractable() || TablePresentationSettings.ReducedMotion) return;
            var text = GetComponentInChildren<Text>();
            if (text == null) return;
            _label = text.rectTransform; _rest = _label.anchoredPosition; _pressed = true;
            _label.anchoredPosition = _rest + new Vector2(0, -4);
        }
        public void OnPointerUp(PointerEventData data) => ResetPress();
        public void OnPointerExit(PointerEventData data) => ResetPress();
        private void OnDisable() => ResetPress();
        private void ResetPress() { if (_pressed && _label != null) _label.anchoredPosition = _rest; _pressed = false; }
    }

}
