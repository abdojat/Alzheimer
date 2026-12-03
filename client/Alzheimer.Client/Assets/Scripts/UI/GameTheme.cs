using UnityEngine;

namespace Alzheimer.Client.UI
{
    // Shared blue-retro palette; keep aligned with web/src/index.css.
    public static class GameTheme
    {
        public static readonly Color Background = new Color32(0x1E, 0x2A, 0x44, 255);
        public static readonly Color Accent = new Color32(0x6F, 0xAF, 0xE7, 255);
        public static readonly Color Surface = new Color32(0xDC, 0xEE, 0xFF, 255);
        public static readonly Color Card = new Color32(0xFF, 0xF8, 0xEE, 255);
        public static readonly Color Danger = new Color32(0xE9, 0x6A, 0x6A, 255);
        public static readonly Color Success = new Color32(0x81, 0xC7, 0xB5, 255);
        public static readonly Color Reward = new Color32(0xD9, 0xB6, 0x5D, 255);
        public static readonly Color Hover = new Color32(0x5F, 0xA3, 0xE0, 255);
        public static readonly Color Pressed = new Color32(0x4F, 0x8F, 0xC9, 255);
        public static readonly Color Disabled = new Color32(0xBF, 0xCF, 0xDD, 255);
        public static readonly Color DisabledText = new Color32(0x6B, 0x7A, 0x8C, 255);
        public static readonly Color DangerInk = Color.Lerp(Background, Danger, .60f);
        public static Color Alpha(Color color, float alpha) { color.a = alpha; return color; }
    }
}
