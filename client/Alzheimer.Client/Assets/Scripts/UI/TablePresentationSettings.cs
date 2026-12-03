using UnityEngine;
using UnityEngine.UI;

namespace Alzheimer.Client.UI
{
    public static class TablePresentationSettings
    {
        public const float MoveSeconds = .28f;
        public const float FlipSeconds = .25f;
        public const float SwapSeconds = .46f;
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

    internal static class ButtonAppearance
    {
        public static void Apply(Button button)
        {
            var image = button.GetComponent<Image>();
            image.color = Color.white;
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = new Color(1f, .78f, .12f);
            colors.highlightedColor = new Color(1f, .9f, .38f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.78f, .55f, .05f);
            colors.disabledColor = new Color(.12f, .17f, .19f, .55f);
            colors.fadeDuration = .08f;
            button.colors = colors;
            var outline = button.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, .91f, .52f, .7f);
            outline.effectDistance = new Vector2(2f, -2f);
            var shadow = button.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, .6f);
            shadow.effectDistance = new Vector2(0f, -5f);
        }
    }

}
