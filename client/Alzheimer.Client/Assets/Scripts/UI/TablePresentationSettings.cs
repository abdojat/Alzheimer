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
                    : Secondary ? GameTheme.Card : GameTheme.Background;
        }
    }

    internal static class ButtonAppearance
    {
        public static void Apply(Button button, bool secondary = false, bool danger = false)
        {
            var image = button.GetComponent<Image>();
            image.color = Color.white;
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
            outline.effectColor = GameTheme.Alpha(GameTheme.Reward, 0.7f);
            outline.effectDistance = new Vector2(2f, -2f);
            var shadow = button.GetComponent<Shadow>() ?? button.gameObject.AddComponent<Shadow>();
            shadow.effectColor = GameTheme.Alpha(GameTheme.Background, 0.6f);
            shadow.effectDistance = new Vector2(0f, -5f);
        }
    }

}
