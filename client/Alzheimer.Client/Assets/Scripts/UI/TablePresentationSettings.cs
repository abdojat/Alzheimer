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
        public static float Ease(float value) => value * value * (3f - 2f * value);
    }
}
