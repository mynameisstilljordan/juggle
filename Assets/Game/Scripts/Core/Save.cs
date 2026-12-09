using System;
using System.Collections.Generic;
using UnityEngine;

namespace Juggle
{
    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public int coins;
        public int best;
        public int totalJuggles;
        public int totalPerfects;
        public int gamesPlayed;
        public int bestCombo;
        public List<int> stars = new List<int>();     // per level index, 0..3
        public List<string> owned = new List<string> { "ball_classic", "trail_none", "theme_cherry", "theme_blueberry" };
        public string ball = "ball_classic", trail = "trail_none", theme = "theme_cherry";
        public bool sound = true, music = true, haptics = true;
        public string lastDaily = "";                   // yyyy-MM-dd of last daily completed
        public int dailyStreak;
        public bool tutorialDone;
        public bool migrated;
        public int migrationGift;
    }

    /// <summary>Single save file in PlayerPrefs, as JSON.</summary>
    public static class Save
    {
        const string Key = "juggle_save_v5";
        static SaveData _data;

        public static event Action Changed;

        public static SaveData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        static void Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { _data = JsonUtility.FromJson<SaveData>(json); }
                catch (Exception e) { Debug.LogWarning("Save corrupt, starting fresh: " + e.Message); }
            }
            if (_data == null) _data = new SaveData();
            if (!_data.migrated) MigrateFromV4();
        }

        /// <summary>Carries over progress from the original version of the game.</summary>
        static void MigrateFromV4()
        {
            _data.migrated = true;
            if (!PlayerPrefs.HasKey("highScore") && !PlayerPrefs.HasKey("totalScore")) { Write(); return; }

            _data.best = PlayerPrefs.GetInt("highScore", 0);
            _data.totalJuggles = PlayerPrefs.GetInt("juggles", 0);
            _data.gamesPlayed = PlayerPrefs.GetInt("gamesPlayed", 0);
            _data.sound = PlayerPrefs.GetInt("sfxEnabled", 1) == 1;
            _data.haptics = PlayerPrefs.GetInt("touchVibration", 1) == 1;
            _data.tutorialDone = true;

            // Old juggles become coins, plus a welcome-back gift.
            int gift = 250 + Mathf.Min(PlayerPrefs.GetInt("totalScore", 0) / 4, 5000);
            _data.coins += gift;
            _data.migrationGift = gift;
            Write();
        }

        public static void Write()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(_data));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- helpers

        public static bool Owns(string id) => Data.owned.Contains(id);

        public static bool TrySpend(int amount)
        {
            if (Data.coins < amount) return false;
            Data.coins -= amount;
            Write();
            return true;
        }

        public static void AddCoins(int amount)
        {
            Data.coins += amount;
            Write();
        }

        public static int Stars(int level) => level < Data.stars.Count ? Data.stars[level] : 0;

        public static int TotalStars
        {
            get { int s = 0; foreach (int v in Data.stars) s += v; return s; }
        }

        /// <summary>Highest level index the player may start (all cleared ones plus the next).</summary>
        public static int UnlockedLevel
        {
            get
            {
                int i = 0;
                while (i < Data.stars.Count && Data.stars[i] > 0) i++;
                return i;
            }
        }

        public static void SetStars(int level, int stars)
        {
            while (Data.stars.Count <= level) Data.stars.Add(0);
            if (stars > Data.stars[level]) Data.stars[level] = stars;
            Write();
        }

        public static string Today => DateTime.Now.ToString("yyyy-MM-dd");
        public static bool DailyAvailable => Data.lastDaily != Today;
    }
}
