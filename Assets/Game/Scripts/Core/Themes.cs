using UnityEngine;

namespace Juggle
{
    /// <summary>
    /// 45 fruit themes, unlocked by total score as in the original. Each is a background
    /// and an ink (balls, text, buttons); "invert colours" swaps them. The first twelve are
    /// monochromatic; the rest borrow from the fruit's skin, flesh and seeds.
    /// Every pair has a contrast of at least 4.5:1, so keep to that when changing one.
    /// </summary>
    public static class Themes
    {
        static readonly (string name, int bg, int ink)[] All =
        {
            ("CHERRY",         0xFF676B, 0x620A19),
            ("ORANGE",         0xFF9A3C, 0x6E2D00),
            ("LEMON",          0xFFE25A, 0x7A5300),
            ("LIME",           0x78E07E, 0x0E5A2B),
            ("BLUEBERRY",      0x8A9AFF, 0x1F2378),
            ("BLUE RASPBERRY", 0x5CB6FF, 0x0A3A78),
            ("GRAPE",          0xB88BFF, 0x3D1379),
            ("STRAWBERRY",     0xFF8DC2, 0x7B1150),
            ("CANTALOUPE",     0xFFDCAE, 0x8C4E1A),
            ("SNOWBERRY",      0xF7F7FA, 0x686B7C),
            ("COCOA BEAN",     0x4C2C1F, 0xD79E79),
            ("BLACKBERRY",     0x1D1B22, 0x9088A2),

            ("APPLE",          0xFFF0D2, 0xC41E30),
            ("PLUM",           0x5B1A4A, 0xFFCF5C),
            ("KIWI",           0xA6D860, 0x47290F),
            ("WATERMELON",     0xFF6F7C, 0x0B3A23),
            ("PUMPKIN",        0x2C4729, 0xFF9D42),
            ("BANANA",         0xFFE680, 0x5A3A1B),
            ("DRAGONFRUIT",    0xD01A6E, 0xFFF2F7),
            ("PRICKLY PEAR",   0x0B4A47, 0xFF9CC3),
            ("PINEAPPLE",      0x5E3B20, 0xFFD84D),
            ("PEAR",           0xF1EFA6, 0x4C6A18),
            ("MANGO",          0xFFB52E, 0x7E1838),
            ("PASSIONFRUIT",   0xFFC436, 0x45134F),
            ("AVOCADO",        0x2F3C1C, 0xCFE37C),
            ("PEACH",          0xFFC4A4, 0x98263A),
            ("LYCHEE",         0xFFD0DA, 0x4A2320),
            ("MANGOSTEEN",     0x4A1230, 0xFFF1EA),
            ("COCONUT",        0xFFFAF0, 0x5B3929),
            ("TOMATO",         0xBF281B, 0xFFE4BA),
            ("PHYSALIS",       0xFF8F2E, 0x38133F),
            ("EGGPLANT",       0x291A44, 0xC8A6FF),
            ("RAMBUTAN",       0x8C1229, 0xB9F06C),
            ("SOURSOP",        0x1E5A39, 0xF3F7D8),
            ("BLOOD ORANGE",   0x6A0E1E, 0xFF9C40),
            ("MAMEY SAPOTE",   0xEB7150, 0x300F0A),
            ("STARFRUIT",      0xFFE04A, 0x17613A),
            ("SEA GRAPE",      0x0D5560, 0xB5F2E4),
            ("JACKFRUIT",      0x50621A, 0xFFE688),
            ("PAPAYA",         0xFFA270, 0x14462F),
            ("GUAVA",          0xD3EEA6, 0xAB1B52),
            ("FIG",            0x3C1D45, 0xFF93A6),
            ("AKEBI",          0x67499A, 0xFFF0D9),
            ("HONEYBERRY",     0x2343C2, 0xDCF1FF),
            ("GOLDEN APPLE",   0x16120A, 0xFFCB3D),
        };

        public static readonly Color LockedPrimary = Rgb(0xB6B6BA);
        public static readonly Color LockedSecondary = Rgb(0x48484D);

        public static readonly string[] Names = System.Array.ConvertAll(All, t => t.name);

        static Color Rgb(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        public static int Count => Names.Length;

        /// <summary>Background colour, honouring "invert colours".</summary>
        public static Color Primary(int i) => Rgb(Prefs.Invert ? All[i].ink : All[i].bg);

        /// <summary>Ball and text colour, honouring "invert colours".</summary>
        public static Color Secondary(int i) => Rgb(Prefs.Invert ? All[i].bg : All[i].ink);

        const float ReadableRatio = 7f;   // WCAG AAA; the themes themselves meet AA (4.5)

        /// <summary>
        /// Pushes the two colours apart just enough to read very clearly, keeping their hues
        /// as far as possible: the ink moves first, then the background if that isn't enough.
        /// </summary>
        public static void MakeReadable(ref Color bg, ref Color ink)
        {
            bool darkInk = Luminance(ink) < Luminance(bg);
            for (int step = 0; step < 14 && Contrast(bg, ink) < ReadableRatio; step++)
                ink = Color.Lerp(ink, darkInk ? Color.black : Color.white, 0.12f);
            for (int step = 0; step < 40 && Contrast(bg, ink) < ReadableRatio; step++)
                bg = Color.Lerp(bg, darkInk ? Color.white : Color.black, 0.06f);
        }

        public static float Contrast(Color a, Color b)
        {
            float la = Luminance(a), lb = Luminance(b);
            return (Mathf.Max(la, lb) + 0.05f) / (Mathf.Min(la, lb) + 0.05f);
        }

        public static float Luminance(Color c)
        {
            Color l = c.linear;
            return 0.2126f * l.r + 0.7152f * l.g + 0.0722f * l.b;
        }

        /// <summary>Total score needed for a theme: 0, 50, 150, 300, ... (as in the original).</summary>
        public static int Requirement(int i) => 25 * i * (i + 1);

        public static bool Unlocked(int i, int totalScore) => totalScore >= Requirement(i);
        public static bool Unlocked(int i) => Unlocked(i, Prefs.TotalScore);

        public static int UnlockedCount(int totalScore)
        {
            int n = 0;
            while (n < Count && Unlocked(n, totalScore)) n++;
            return n;
        }

        /// <summary>The next locked theme, or -1 if all are unlocked.</summary>
        public static int NextLocked(int totalScore)
        {
            int n = UnlockedCount(totalScore);
            return n < Count ? n : -1;
        }

        public static int Current => Mathf.Clamp(Prefs.Theme, 0, Count - 1);
    }
}
