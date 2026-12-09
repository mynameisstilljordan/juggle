using UnityEngine;

namespace Juggle
{
    /// <summary>Bright UI and callout colours that read on every theme.</summary>
    public static class Pal
    {
        public static readonly Color Gold = Hex("FFD23F");
        public static readonly Color Orange = Hex("FF9F1C");
        public static readonly Color Red = Hex("FF4D6D");
        public static readonly Color Green = Hex("2EC4B6");
        public static readonly Color Lime = Hex("8AE234");
        public static readonly Color Blue = Hex("4CC9F0");
        public static readonly Color Purple = Hex("9B5DE5");
        public static readonly Color Pink = Hex("F15BB5");
        public static readonly Color Ink = Hex("1E1B2E");
        public static readonly Color White = Color.white;
        public static readonly Color Shadow = new Color(0f, 0f, 0f, 0.25f);

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        public static Color Darker(Color c, float k = 0.72f) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        public static Color A(Color c, float a) { c.a = a; return c; }
    }
}
