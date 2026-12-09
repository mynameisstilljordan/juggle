using System;
using UnityEngine;

namespace Juggle
{
    public enum GoalType { Juggles, Score, Survive, Perfects, Gold }

    public sealed class LevelDef
    {
        public int Index;               // -1 for daily
        public int World;
        public GoalType Goal;
        public int Target;
        public int StartBalls = 1, MaxBalls = 1, AddEvery = 15;
        public float Gravity = 1.2f;
        public float HeavyChance, TinyChance, SplitChance;
        public int BombEvery, GoldEvery;   // juggles between spawns, 0 = never
        public string Tip;
        public bool IsDaily;

        public string Number => IsDaily ? "DAILY" : (Index + 1).ToString();

        public string GoalText
        {
            get
            {
                switch (Goal)
                {
                    case GoalType.Juggles: return $"JUGGLE {Target} TIMES";
                    case GoalType.Score: return $"SCORE {Target} POINTS";
                    case GoalType.Survive: return $"LAST {Target} SECONDS";
                    case GoalType.Perfects: return $"HIT {Target} PERFECTS";
                    case GoalType.Gold: return $"TAP GOLD BALLS {Target} TIMES";
                    default: return "";
                }
            }
        }

        public string GoalShort
        {
            get
            {
                switch (Goal)
                {
                    case GoalType.Juggles: return "JUGGLES";
                    case GoalType.Score: return "POINTS";
                    case GoalType.Survive: return "SECONDS";
                    case GoalType.Perfects: return "PERFECTS";
                    case GoalType.Gold: return "GOLD";
                    default: return "";
                }
            }
        }
    }

    /// <summary>
    /// 70 levels in 7 worlds. Each world introduces one twist and ramps within itself;
    /// the first levels double as the tutorial.
    /// </summary>
    public static class Levels
    {
        public const int PerWorld = 10;

        public static readonly string[] WorldNames = { "FIRST BOUNCE", "GOLD RUSH", "HEAVY DUTY", "TINY TROUBLE", "DANGER ZONE", "SPLIT SECOND", "TOTAL CHAOS" };
        public static readonly string[] WorldThemes = { "theme_cherry", "theme_mango", "theme_blackberry", "theme_lime", "theme_plum", "theme_grape", "theme_blueberry" };

        public static int Count => WorldNames.Length * PerWorld;

        static readonly GoalType[] Pattern =
        {
            GoalType.Juggles, GoalType.Juggles, GoalType.Perfects, GoalType.Score, GoalType.Survive,
            GoalType.Juggles, GoalType.Gold, GoalType.Perfects, GoalType.Survive, GoalType.Score,
        };

        public static LevelDef Get(int index)
        {
            int w = index / PerWorld, i = index % PerWorld;
            var d = new LevelDef { Index = index, World = w };

            d.Gravity = 1.45f + w * 0.07f + i * 0.02f;
            d.StartBalls = 1 + (i >= 4 ? 1 : 0) + (w >= 3 && i >= 8 ? 1 : 0);
            d.MaxBalls = Mathf.Min(5, 1 + (w >= 1 || i >= 3 ? 1 : 0) + (i >= 6 ? 1 : 0) + (w >= 4 ? 1 : 0));
            d.MaxBalls = Mathf.Max(d.MaxBalls, d.StartBalls);
            d.AddEvery = Mathf.Max(8, 16 - w);
            d.GoldEvery = w == 1 ? 9 : 26;

            switch (w)
            {
                case 2: d.HeavyChance = 0.45f; break;
                case 3: d.TinyChance = 0.45f; break;
                case 4: d.BombEvery = Mathf.Max(7, 15 - i); break;
                case 5: d.SplitChance = 0.4f; break;
                case 6: d.HeavyChance = 0.2f; d.TinyChance = 0.2f; d.SplitChance = 0.15f; d.BombEvery = 11; break;
            }

            d.Goal = Pattern[i];
            if (d.Goal == GoalType.Gold && d.GoldEvery > 12) d.Goal = GoalType.Juggles;
            float scale = 1f + w * 0.35f + i * 0.08f;
            switch (d.Goal)
            {
                case GoalType.Juggles: d.Target = Mathf.RoundToInt(12 * scale / 5f) * 5; break;
                case GoalType.Score: d.Target = Mathf.RoundToInt(30 * scale / 10f) * 10; break;
                case GoalType.Survive: d.Target = Mathf.RoundToInt(15 + w * 3 + i); break;
                case GoalType.Perfects: d.Target = Mathf.RoundToInt(3 + w * 0.8f + i * 0.3f); break;
                case GoalType.Gold: d.Target = 6 + i / 2; break;
            }

            // Hand-tuned openers: these teach the game.
            if (index == 0) { d.Goal = GoalType.Juggles; d.Target = 8; d.Gravity = 1.2f; d.Tip = "TAP THE BALL TO KEEP IT UP"; }
            if (index == 1) { d.Goal = GoalType.Juggles; d.Target = 12; d.Gravity = 1.3f; d.Tip = "TAP ITS SIDE TO SEND IT THE OTHER WAY"; }
            if (index == 2) { d.Goal = GoalType.Perfects; d.Target = 3; d.Gravity = 1.3f; d.Tip = "TAP DEAD CENTER FOR A PERFECT"; }
            if (index == 3) d.Tip = "KEEP TAPPING TO BUILD A COMBO";
            if (index == 4) d.Tip = "TWO BALLS! DON'T DROP EITHER";
            if (index == PerWorld * 1) d.Tip = "GOLD BALLS GIVE COINS. THEY CAN FALL.";
            if (index == PerWorld * 2) d.Tip = "HEAVY BALLS FALL FASTER";
            if (index == PerWorld * 3) d.Tip = "TINY BALLS ARE WORTH DOUBLE";
            if (index == PerWorld * 4) d.Tip = "NEVER TAP A BOMB. LET IT FALL!";
            if (index == PerWorld * 5) d.Tip = "SPLITTERS POP INTO TWO TINY BALLS";
            if (index == PerWorld * 6) d.Tip = "EVERYTHING AT ONCE. GOOD LUCK!";
            return d;
        }

        /// <summary>Today's challenge: a seeded mix of late-game twists.</summary>
        public static LevelDef Daily()
        {
            var now = DateTime.Now;
            var rng = new System.Random(now.Year * 1000 + now.DayOfYear);
            var d = new LevelDef { Index = -1, IsDaily = true, World = 6 };
            d.Gravity = 1.65f + (float)rng.NextDouble() * 0.25f;
            d.StartBalls = 1 + rng.Next(2);
            d.MaxBalls = 3 + rng.Next(2);
            d.AddEvery = 10 + rng.Next(5);
            d.HeavyChance = (float)rng.NextDouble() * 0.3f;
            d.TinyChance = (float)rng.NextDouble() * 0.3f;
            d.SplitChance = (float)rng.NextDouble() * 0.2f;
            d.BombEvery = rng.Next(2) == 0 ? 0 : 10 + rng.Next(6);
            d.GoldEvery = 14;
            GoalType[] goals = { GoalType.Juggles, GoalType.Score, GoalType.Survive, GoalType.Perfects };
            d.Goal = goals[rng.Next(goals.Length)];
            switch (d.Goal)
            {
                case GoalType.Juggles: d.Target = 50 + rng.Next(4) * 10; break;
                case GoalType.Score: d.Target = 150 + rng.Next(5) * 25; break;
                case GoalType.Survive: d.Target = 35 + rng.Next(4) * 5; break;
                case GoalType.Perfects: d.Target = 10 + rng.Next(5); break;
            }
            return d;
        }
    }
}
