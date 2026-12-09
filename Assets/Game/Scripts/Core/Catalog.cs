using UnityEngine;

namespace Juggle
{
    public enum BallPattern { Solid, Stripe, Half, Dots, Swirl, Ring, Beach, Star, Planet, Checker }

    public enum ShopCategory { Ball, Trail, Theme }

    public sealed class BallSkin
    {
        public string Id, Name; public int Price; public BallPattern Pattern; public Color Body, Accent;
        public Sprite Sprite => Art.Ball(Pattern, Body, Accent);
    }

    public sealed class TrailStyle
    {
        public string Id, Name; public int Price; public Color A, B; public bool Rainbow; public float Width = 1f;
    }

    public sealed class Theme
    {
        public string Id, Name; public int Price;
        public Color Bottom, Top, Ink, Accent;
        /// <summary>Text and UI colour that reads on this background.</summary>
        public Color Text => Ink;
    }

    /// <summary>Everything that can be unlocked, in shop order.</summary>
    public static class Catalog
    {
        static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        public static readonly BallSkin[] Balls =
        {
            new BallSkin { Id = "ball_classic", Name = "CLASSIC", Price = 0, Pattern = BallPattern.Solid, Body = C("FFFFFF"), Accent = C("FFFFFF") },
            new BallSkin { Id = "ball_cherry", Name = "CHERRY", Price = 150, Pattern = BallPattern.Solid, Body = C("FF4D6D"), Accent = C("FF4D6D") },
            new BallSkin { Id = "ball_lime", Name = "LIME", Price = 150, Pattern = BallPattern.Stripe, Body = C("B8F35A"), Accent = C("5BC236") },
            new BallSkin { Id = "ball_sky", Name = "SKY", Price = 200, Pattern = BallPattern.Half, Body = C("6BD5FF"), Accent = C("2F7CF6") },
            new BallSkin { Id = "ball_beach", Name = "BEACH", Price = 300, Pattern = BallPattern.Beach, Body = C("FFFFFF"), Accent = C("FF5A5F") },
            new BallSkin { Id = "ball_polka", Name = "POLKA", Price = 300, Pattern = BallPattern.Dots, Body = C("FFD23F"), Accent = C("F25F5C") },
            new BallSkin { Id = "ball_grape", Name = "GRAPE", Price = 400, Pattern = BallPattern.Ring, Body = C("9B5DE5"), Accent = C("F15BB5") },
            new BallSkin { Id = "ball_check", Name = "CHECKERS", Price = 500, Pattern = BallPattern.Checker, Body = C("FFFFFF"), Accent = C("2B2D42") },
            new BallSkin { Id = "ball_swirl", Name = "SWIRL", Price = 600, Pattern = BallPattern.Swirl, Body = C("00F5D4"), Accent = C("00BBF9") },
            new BallSkin { Id = "ball_planet", Name = "PLANET", Price = 800, Pattern = BallPattern.Planet, Body = C("FFB347"), Accent = C("FFE5B4") },
            new BallSkin { Id = "ball_star", Name = "SUPERSTAR", Price = 1000, Pattern = BallPattern.Star, Body = C("3A0CA3"), Accent = C("FFD60A") },
            new BallSkin { Id = "ball_gold", Name = "GOLDIE", Price = 2500, Pattern = BallPattern.Ring, Body = C("FFC93C"), Accent = C("FFF1A8") },
        };

        public static readonly TrailStyle[] Trails =
        {
            new TrailStyle { Id = "trail_none", Name = "NONE", Price = 0, A = new Color(1, 1, 1, 0), B = new Color(1, 1, 1, 0), Width = 0f },
            new TrailStyle { Id = "trail_ghost", Name = "GHOST", Price = 100, A = new Color(1, 1, 1, 0.55f), B = new Color(1, 1, 1, 0f) },
            new TrailStyle { Id = "trail_fire", Name = "FIRE", Price = 300, A = C("FFD23F"), B = new Color(1f, 0.2f, 0.1f, 0f) },
            new TrailStyle { Id = "trail_ocean", Name = "OCEAN", Price = 300, A = C("6BD5FF"), B = new Color(0.2f, 0.3f, 1f, 0f) },
            new TrailStyle { Id = "trail_toxic", Name = "TOXIC", Price = 400, A = C("B8F35A"), B = new Color(0.1f, 0.8f, 0.4f, 0f) },
            new TrailStyle { Id = "trail_candy", Name = "CANDY", Price = 500, A = C("F15BB5"), B = new Color(0.6f, 0.4f, 1f, 0f) },
            new TrailStyle { Id = "trail_rainbow", Name = "RAINBOW", Price = 1500, A = Color.white, B = new Color(1, 1, 1, 0), Rainbow = true, Width = 1.15f },
        };

        public static readonly Theme[] Themes =
        {
            new Theme { Id = "theme_cherry", Name = "CHERRY", Price = 0, Bottom = C("FF5E62"), Top = C("FF9966"), Ink = C("FFFFFF"), Accent = C("7A1C2E") },
            new Theme { Id = "theme_blueberry", Name = "BLUEBERRY", Price = 0, Bottom = C("2B32B2"), Top = C("1488CC"), Ink = C("FFFFFF"), Accent = C("0B1446") },
            new Theme { Id = "theme_lime", Name = "LIME", Price = 200, Bottom = C("11998E"), Top = C("38EF7D"), Ink = C("FFFFFF"), Accent = C("0B4D3E") },
            new Theme { Id = "theme_grape", Name = "GRAPE", Price = 200, Bottom = C("41295A"), Top = C("8E54E9"), Ink = C("FFFFFF"), Accent = C("1D0F2E") },
            new Theme { Id = "theme_mango", Name = "MANGO", Price = 300, Bottom = C("F7971E"), Top = C("FFD200"), Ink = C("FFFFFF"), Accent = C("7A3D00") },
            new Theme { Id = "theme_dragonfruit", Name = "DRAGONFRUIT", Price = 400, Bottom = C("DA22FF"), Top = C("FF6FD8"), Ink = C("FFFFFF"), Accent = C("4A0A5A") },
            new Theme { Id = "theme_coconut", Name = "COCONUT", Price = 400, Bottom = C("D7C4A3"), Top = C("FFF8EC"), Ink = C("5B4636"), Accent = C("5B4636") },
            new Theme { Id = "theme_blackberry", Name = "BLACKBERRY", Price = 500, Bottom = C("0F0C29"), Top = C("302B63"), Ink = C("FFFFFF"), Accent = C("06051A") },
            new Theme { Id = "theme_watermelon", Name = "WATERMELON", Price = 600, Bottom = C("56AB2F"), Top = C("FF6B6B"), Ink = C("FFFFFF"), Accent = C("1F4D0F") },
            new Theme { Id = "theme_kiwi", Name = "KIWI", Price = 600, Bottom = C("4E6E1D"), Top = C("A8E063"), Ink = C("FFFFFF"), Accent = C("1F2D0A") },
            new Theme { Id = "theme_peach", Name = "PEACH", Price = 700, Bottom = C("ED6EA0"), Top = C("FFC3A0"), Ink = C("FFFFFF"), Accent = C("6B1E3A") },
            new Theme { Id = "theme_lemon", Name = "LEMON", Price = 700, Bottom = C("F9D423"), Top = C("FFF6B7"), Ink = C("6B5300"), Accent = C("6B5300") },
            new Theme { Id = "theme_plum", Name = "PLUM", Price = 900, Bottom = C("3A1C71"), Top = C("D76D77"), Ink = C("FFFFFF"), Accent = C("1D0B3A") },
            new Theme { Id = "theme_mint", Name = "MINT", Price = 900, Bottom = C("43C6AC"), Top = C("F8FFAE"), Ink = C("1C4F45"), Accent = C("1C4F45") },
            new Theme { Id = "theme_midnight", Name = "MIDNIGHT", Price = 1200, Bottom = C("000000"), Top = C("434343"), Ink = C("FFFFFF"), Accent = C("000000") },
            new Theme { Id = "theme_aurora", Name = "AURORA", Price = 2000, Bottom = C("00C9FF"), Top = C("92FE9D"), Ink = C("FFFFFF"), Accent = C("00445C") },
        };

        public static BallSkin GetBall(string id) { foreach (var b in Balls) if (b.Id == id) return b; return Balls[0]; }
        public static TrailStyle GetTrail(string id) { foreach (var t in Trails) if (t.Id == id) return t; return Trails[0]; }
        public static Theme GetTheme(string id) { foreach (var t in Themes) if (t.Id == id) return t; return Themes[0]; }
    }
}
