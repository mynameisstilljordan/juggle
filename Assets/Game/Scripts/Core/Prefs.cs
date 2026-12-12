using UnityEngine;

namespace Juggle
{
    /// <summary>
    /// Saved settings and stats. Uses the original game's PlayerPrefs keys, so players
    /// updating from the old version keep their best score, juggles and themes.
    /// </summary>
    public static class Prefs
    {
        public static int Best { get => PlayerPrefs.GetInt("highScore", 0); set => PlayerPrefs.SetInt("highScore", value); }

        /// <summary>Lifetime taps (the stats screen's "juggles").</summary>
        public static int Juggles { get => PlayerPrefs.GetInt("juggles", 0); set => PlayerPrefs.SetInt("juggles", value); }

        public static int GamesPlayed { get => PlayerPrefs.GetInt("gamesPlayed", 0); set => PlayerPrefs.SetInt("gamesPlayed", value); }

        /// <summary>Sum of all scores. Themes unlock from this.</summary>
        public static int TotalScore { get => PlayerPrefs.GetInt("totalScore", 0); set => PlayerPrefs.SetInt("totalScore", value); }

        public static int Theme { get => PlayerPrefs.GetInt("theme", 0); set => PlayerPrefs.SetInt("theme", value); }

        public static bool Invert { get => PlayerPrefs.GetInt("invertColors", 0) == 1; set => PlayerPrefs.SetInt("invertColors", value ? 1 : 0); }

        // Cached: read on every tap.
        static int _sound = -1, _haptics = -1;

        public static bool Sound
        {
            get { if (_sound < 0) _sound = PlayerPrefs.GetInt("sfxEnabled", 1); return _sound == 1; }
            set { _sound = value ? 1 : 0; PlayerPrefs.SetInt("sfxEnabled", _sound); }
        }

        public static bool Haptics
        {
            get { if (_haptics < 0) _haptics = PlayerPrefs.GetInt("touchVibration", 1); return _haptics == 1; }
            set { _haptics = value ? 1 : 0; PlayerPrefs.SetInt("touchVibration", _haptics); }
        }

        public static void Save() => PlayerPrefs.Save();
    }
}
