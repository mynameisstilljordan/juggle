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
        static int _sound = -1, _haptics = -1, _overlap = -1, _contrast = -1, _motion = -1;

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

        /// <summary>Flip colours where balls overlap. Off: solid balls with a rim.</summary>
        public static bool Overlap
        {
            get { if (_overlap < 0) _overlap = PlayerPrefs.GetInt("overlapEffect", 1); return _overlap == 1; }
            set { _overlap = value ? 1 : 0; PlayerPrefs.SetInt("overlapEffect", _overlap); }
        }

        /// <summary>Push every theme to a readable contrast.</summary>
        public static bool HighContrast
        {
            get { if (_contrast < 0) _contrast = PlayerPrefs.GetInt("highContrast", 0); return _contrast == 1; }
            set { _contrast = value ? 1 : 0; PlayerPrefs.SetInt("highContrast", _contrast); }
        }

        /// <summary>No shake, zoom, flashes or idle movement. Follows the phone's own setting until changed here.</summary>
        public static bool ReduceMotion
        {
            get { if (_motion < 0) _motion = PlayerPrefs.GetInt("reduceMotion", SystemReducesMotion() ? 1 : 0); return _motion == 1; }
            set { _motion = value ? 1 : 0; PlayerPrefs.SetInt("reduceMotion", _motion); }
        }

        /// <summary>Android's "Remove animations" accessibility switch.</summary>
        static bool SystemReducesMotion()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var resolver = activity.Call<AndroidJavaObject>("getContentResolver");
                using var global = new AndroidJavaClass("android.provider.Settings$Global");
                return global.CallStatic<float>("getFloat", resolver, "animator_duration_scale", 1f) == 0f;
            }
            catch (System.Exception e) { Debug.LogWarning("Couldn't read the animation setting: " + e.Message); }
#endif
            return false;
        }

        public static void Save() => PlayerPrefs.Save();
    }
}
