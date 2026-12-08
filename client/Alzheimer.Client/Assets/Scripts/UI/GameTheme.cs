using UnityEngine;
using UnityEngine.UI;

namespace Alzheimer.Client.UI
{
    public enum TypographyWeight
    {
        Regular = 400,
        Medium = 500,
        SemiBold = 600,
        Bold = 700
    }

    public enum TextDirection
    {
        Auto,
        LeftToRight
    }

    // Party-paper tokens, mirrored in web/src/index.css. No game state belongs here.
    public static class GameTheme
    {
        public static readonly Color Background = new Color32(0x01, 0x5D, 0x47, 255);
        public static readonly Color Accent = new Color32(0xFD, 0x55, 0x0A, 255);
        public static readonly Color Surface = new Color32(0xFF, 0xF3, 0xDC, 255);
        public static readonly Color Card = Surface;
        public static readonly Color Ink = new Color32(0x17, 0x2C, 0x24, 255);
        public static readonly Color DeepSurface = new Color32(0x06, 0x43, 0x33, 255);
        public static readonly Color Danger = new Color32(0xFF, 0x94, 0x6B, 255);
        public static readonly Color Success = new Color32(0xE0, 0xF3, 0x54, 255);
        public static readonly Color Reward = Success;
        public static readonly Color Hover = new Color32(0xFF, 0x75, 0x2F, 255);
        public static readonly Color Pressed = new Color32(0xFF, 0x64, 0x1F, 255);
        public static readonly Color Disabled = new Color32(0xBF, 0xC4, 0xAE, 255);
        public static readonly Color DisabledText = new Color32(0x38, 0x46, 0x3E, 255);
        public static readonly Color DangerInk = new Color32(0xA1, 0x2B, 0x08, 255);
        private static readonly System.Collections.Generic.Dictionary<string, Font> FontCache =
            new System.Collections.Generic.Dictionary<string, Font>();
        private static Font _symbolFont, _systemArabicFont;
        private static bool _systemArabicFontLoaded;
        public static Font DisplayFont => FontFor("", true, TypographyWeight.Bold);
        public static Font ButtonFont => FontFor("", true, TypographyWeight.SemiBold);
        public static Font PlayerNameFont => FontFor("", true, TypographyWeight.Medium);
        public static Font ScoreFont => FontFor("", true, TypographyWeight.Bold);
        public static Font BodyFont => FontFor("", false, TypographyWeight.Regular);
        public static Font InputFont => FontFor("", false, TypographyWeight.Medium);
        public static Font ArabicFont => FontFor("\u0645", false, TypographyWeight.Regular);
        // Suit symbols are absent from the display fonts; retain the proven symbol font.
        public static Font SymbolFont => _symbolFont != null ? _symbolFont : (_symbolFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        public static Font FontFor(string value, bool display = false, TypographyWeight? weight = null)
        {
            var requestedWeight = weight ?? (display ? TypographyWeight.SemiBold : TypographyWeight.Regular);
            if (ContainsArabic(value))
            {
                var arabic = LoadFont("PlaypenSansArabic", requestedWeight)
                    ?? LoadFont("PlaypenSansArabic", TypographyWeight.Regular)
                    ?? SystemArabicFont
                    ?? SymbolFont;
                return arabic;
            }

            var family = display ? "Fredoka" : "DMSans";
            var font = LoadFont(family, requestedWeight);
            if (font != null) return font;
            font = display
                ? LoadFont("Fredoka", TypographyWeight.SemiBold) ?? LoadFont("DMSans", TypographyWeight.Regular)
                : LoadFont("DMSans", TypographyWeight.Regular) ?? LoadFont("Fredoka", TypographyWeight.SemiBold);
            return font ?? SymbolFont;
        }

        public static void StyleText(Text text, bool display = false, TypographyWeight? weight = null,
            TextDirection direction = TextDirection.Auto)
        {
            var typography = text.GetComponent<PartyTextTypography>() ?? text.gameObject.AddComponent<PartyTextTypography>();
            typography.Display = display;
            typography.Weight = weight ?? (display ? TypographyWeight.SemiBold : TypographyWeight.Regular);
            typography.Direction = direction;
            typography.Refresh();
        }

        private static Font LoadFont(string family, TypographyWeight weight)
        {
            var suffix = weight == TypographyWeight.Bold ? "Bold"
                : weight == TypographyWeight.SemiBold ? "SemiBold"
                : weight == TypographyWeight.Medium ? "Medium"
                : "Regular";
            var key = family + "-" + suffix;
            if (FontCache.TryGetValue(key, out var cached)) return cached;
            var loaded = Resources.Load<Font>("Fonts/" + key);
            FontCache.Add(key, loaded);
            return loaded;
        }

        private static Font SystemArabicFont
        {
            get
            {
                if (!_systemArabicFontLoaded)
                {
                    _systemArabicFontLoaded = true;
                    _systemArabicFont = Font.CreateDynamicFontFromOSFont(
                        new[] { "Noto Naskh Arabic UI", "Noto Naskh Arabic", "Arial" }, 30);
                }
                return _systemArabicFont;
            }
        }

        private static bool ContainsArabic(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            for (var i = 0; i < value.Length; i++)
            {
                int codePoint = value[i];
                if (char.IsHighSurrogate(value[i]) && i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
                    codePoint = char.ConvertToUtf32(value[i], value[++i]);
                if ((codePoint >= 0x0600 && codePoint <= 0x06FF)
                    || (codePoint >= 0x0750 && codePoint <= 0x077F)
                    || (codePoint >= 0x0870 && codePoint <= 0x089F)
                    || (codePoint >= 0x08A0 && codePoint <= 0x08FF)
                    || (codePoint >= 0xFB50 && codePoint <= 0xFDFF)
                    || (codePoint >= 0xFE70 && codePoint <= 0xFEFF)
                    || (codePoint >= 0x1EE00 && codePoint <= 0x1EEFF))
                    return true;
            }
            return false;
        }

        public static Color Alpha(Color color, float alpha) { color.a = alpha; return color; }

        private static Sprite _pill, _paper;
        public static Sprite Pill => _pill != null ? _pill : (_pill = Shape(32));
        public static Sprite Paper => _paper != null ? _paper : (_paper = Shape(12));
        private static Sprite Shape(float radius)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "PartyRoundedShape", hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++) for (var x = 0; x < size; x++)
            {
                var dx = Mathf.Max(radius - x - .5f, x + .5f - (size - radius), 0);
                var dy = Mathf.Max(radius - y - .5f, y + .5f - (size - radius), 0);
                pixels[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy)));
            }
            texture.SetPixels(pixels); texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
        public static void Rounded(Image image, bool pill = false)
        {
            image.sprite = pill ? Pill : Paper;
            image.type = Image.Type.Sliced;
        }
        public static void PaperPanel(Image image, Color color)
        {
            Rounded(image); image.color = color;
            var outline = image.GetComponent<Outline>() ?? image.gameObject.AddComponent<Outline>();
            outline.effectColor = Ink; outline.effectDistance = new Vector2(2, -2);
            var shadow = image.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Ink; shadow.effectDistance = new Vector2(5, -7);
        }
    }
}
