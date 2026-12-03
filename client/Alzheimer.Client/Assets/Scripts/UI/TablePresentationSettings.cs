using UnityEngine;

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
}
