using UnityEngine;

namespace Juggle
{
    /// <summary>
    /// The original 45 fruit themes. Each is a background colour (primary) and a ball and
    /// ink colour (secondary); "invert colours" swaps them. The first twelve are
    /// monochromatic light/dark pairs. Themes unlock with total score, as before.
    /// </summary>
    public static class Themes
    {
        // Base palette: the original twelve hues, slightly refined so the pairs sit together.
        static readonly Color32[] C =
        {
            new Color32(255, 82, 82, 255),   new Color32(196, 56, 60, 255),    // 0,1   red
            new Color32(255, 154, 60, 255),  new Color32(201, 112, 34, 255),   // 2,3   orange
            new Color32(255, 226, 90, 255),  new Color32(204, 172, 46, 255),   // 4,5   yellow
            new Color32(92, 224, 120, 255),  new Color32(52, 168, 82, 255),    // 6,7   green
            new Color32(92, 104, 255, 255),  new Color32(58, 66, 196, 255),    // 8,9   blue
            new Color32(156, 92, 255, 255),  new Color32(112, 56, 196, 255),   // 10,11 purple
            new Color32(255, 138, 226, 255), new Color32(196, 94, 172, 255),   // 12,13 pink
            new Color32(255, 230, 190, 255), new Color32(219, 192, 150, 255),  // 14,15 tan
            new Color32(250, 250, 250, 255), new Color32(214, 214, 218, 255),  // 16,17 white
            new Color32(110, 68, 48, 255),   new Color32(78, 47, 33, 255),     // 18,19 brown
            new Color32(44, 44, 46, 255),    new Color32(24, 24, 26, 255),     // 20,21 black
            new Color32(82, 140, 255, 255),  new Color32(56, 102, 196, 255),   // 22,23 cyan
        };

        public static readonly Color LockedPrimary = new Color32(154, 154, 154, 255);
        public static readonly Color LockedSecondary = new Color32(107, 107, 107, 255);

        public static readonly string[] Names =
        {
            "CHERRY", "ORANGE", "LEMON", "LIME", "BLUEBERRY", "BLUE RASPBERRY", "GRAPE", "STRAWBERRY",
            "CANTALOUPE", "SNOWBERRY", "COCOA BEAN", "BLACKBERRY", "APPLE", "PLUM", "KIWI", "WATERMELON",
            "PUMPKIN", "BANANA", "DRAGONFRUIT", "ACKEE", "PINEAPPLE", "PEAR", "MANGO", "PASSIONFRUIT",
            "AVOCADO", "PEACH", "LANGSAT", "MANGOSTEEN", "COCONUT", "TOMATO", "PHYSALIS", "EGGPLANT",
            "RAMBUTAN", "SOURSOP", "LONGAN", "MAMEY SAPOTE", "SANTOL", "JENIPAPO", "JACKFRUIT", "PAPAYA",
            "GUAVA", "FIG", "AKEBI", "DECAISNEA", "BLACK MUSHROOM",
        };

        // Primary/secondary palette indices, in the original order.
        static readonly int[,] Pairs =
        {
            { 0, 1 }, { 2, 3 }, { 4, 5 }, { 6, 7 }, { 8, 9 }, { 22, 23 }, { 10, 11 }, { 12, 13 },
            { 14, 15 }, { 16, 17 }, { 18, 19 }, { 20, 21 }, { 14, 0 }, { 10, 14 }, { 6, 18 }, { 0, 6 },
            { 2, 14 }, { 15, 4 }, { 16, 12 }, { 4, 21 }, { 18, 4 }, { 14, 18 }, { 2, 4 }, { 10, 4 },
            { 14, 6 }, { 2, 0 }, { 16, 14 }, { 16, 10 }, { 18, 16 }, { 2, 6 }, { 4, 6 }, { 10, 6 },
            { 0, 16 }, { 6, 16 }, { 16, 20 }, { 18, 2 }, { 2, 16 }, { 18, 20 }, { 6, 4 }, { 2, 20 },
            { 6, 12 }, { 10, 0 }, { 10, 22 }, { 8, 20 }, { 20, 14 },
        };

        public static int Count => Names.Length;

        /// <summary>Background colour, honouring "invert colours".</summary>
        public static Color Primary(int i) => C[Prefs.Invert ? Pairs[i, 1] : Pairs[i, 0]];

        /// <summary>Ball and text colour, honouring "invert colours".</summary>
        public static Color Secondary(int i) => C[Prefs.Invert ? Pairs[i, 0] : Pairs[i, 1]];

        const float ReadableRatio = 4.5f;   // WCAG AA for text

        /// <summary>
        /// Darkens or lightens <paramref name="ink"/> just enough to read clearly on
        /// <paramref name="bg"/>, keeping its hue as far as possible.
        /// </summary>
        public static Color Readable(Color bg, Color ink)
        {
            if (Contrast(bg, ink) >= ReadableRatio) return ink;
            bool darker = Luminance(ink) < Luminance(bg);
            Color end = darker ? Color.black : Color.white;
            if (Contrast(bg, end) < ReadableRatio) end = darker ? Color.white : Color.black;
            for (float k = 0.05f; k < 1f; k += 0.05f)
            {
                Color c = Color.Lerp(ink, end, k);
                if (Contrast(bg, c) >= ReadableRatio) return c;
            }
            return end;
        }

        public static float Contrast(Color a, Color b)
        {
            float la = Luminance(a), lb = Luminance(b);
            return (Mathf.Max(la, lb) + 0.05f) / (Mathf.Min(la, lb) + 0.05f);
        }

        static float Luminance(Color c)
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
