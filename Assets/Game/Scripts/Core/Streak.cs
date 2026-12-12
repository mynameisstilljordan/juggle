using System;
using UnityEngine;

namespace Juggle
{
    /// <summary>
    /// Daily streak: the first finished run of each day adds bonus juggles toward the
    /// next theme, growing for a week of days in a row.
    /// </summary>
    public static class Streak
    {
        public const int MaxStep = 7;
        const int PerStep = 10;

        static int Last { get => PlayerPrefs.GetInt("streakLastDay", 0); set => PlayerPrefs.SetInt("streakLastDay", value); }
        static int Stored { get => PlayerPrefs.GetInt("streakCount", 0); set => PlayerPrefs.SetInt("streakCount", value); }
        public static int Longest { get => PlayerPrefs.GetInt("streakBest", 0); private set => PlayerPrefs.SetInt("streakBest", value); }

        static int Today => (int)(DateTime.Now.Date - new DateTime(2020, 1, 1)).TotalDays;

        /// <summary>Claimed today. (A day ahead happens when flying west, so that counts too.)</summary>
        public static bool DoneToday => Last == Today || Last == Today + 1;

        /// <summary>Days in a row, still alive if yesterday was the last one.</summary>
        public static int Count => DoneToday || Last == Today - 1 ? Stored : 0;

        public static int Bonus(int day) => PerStep * Mathf.Clamp(day, 1, MaxStep);

        /// <summary>Counts today if it isn't counted yet. Returns the bonus juggles, or 0.</summary>
        public static int Claim()
        {
            if (DoneToday) return 0;
            int day = Count + 1;
            Stored = day;
            Last = Today;
            Longest = Mathf.Max(Longest, day);
            return Bonus(day);
        }
    }
}
