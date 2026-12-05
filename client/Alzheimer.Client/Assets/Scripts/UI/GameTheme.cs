using UnityEngine;
using UnityEngine.UI;

namespace Alzheimer.Client.UI
{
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
        private static Font _display, _body, _arabic;
        public static Font DisplayFont => _display != null ? _display : (_display = Resources.Load<Font>("Fonts/LilitaOne"));
        public static Font BodyFont => _body != null ? _body : (_body = Resources.Load<Font>("Fonts/Nunito"));
        public static Font ArabicFont => _arabic != null ? _arabic : (_arabic = Resources.Load<Font>("Fonts/BalooBhaijaan2"));
        // Suit symbols are absent from the display fonts; retain the proven symbol font.
        public static Font SymbolFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        public static Font FontFor(string value, bool display = false)
        {
                foreach (var c in value ?? "") if (c >= '\u0600' && c <= '\u06ff') return ArabicFont ?? BodyFont ?? SymbolFont;
            return display ? DisplayFont : BodyFont;
        }
        public static void StyleText(Text text, bool display = false)
        {
            var typography = text.GetComponent<PartyTextTypography>() ?? text.gameObject.AddComponent<PartyTextTypography>();
            typography.Display = display; typography.Refresh();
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
