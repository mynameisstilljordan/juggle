using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Juggle
{
    public sealed class GameResult
    {
        public int Score, PreviousBest, TotalBefore, TotalAfter;
        public bool NewBest;
        public int UnlockedBefore, UnlockedAfter;
        public int StreakBonus;   // juggles added by today's streak, if this run claimed it
    }

    /// <summary>
    /// The original endless game: tap the ball to kick it up and toward the middle,
    /// every 10 points a new ball splits off, and a ball leaving the screen ends the run.
    /// </summary>
    public sealed class Game : MonoBehaviour
    {
        public static Game I { get; private set; }

        // Original kick: AddForce(±100, 200) on a 0.7 kg body for one 0.02 s physics step.
        const float SideKick = 100f * 0.02f / 0.7f;
        const float UpKick = 200f * 0.02f / 0.7f;
        const int PointsPerBall = 10;

        public enum Mode { Idle, Playing, Over, Ready }
        public Mode State { get; private set; } = Mode.Idle;
        public int Score { get; private set; }
        public bool Playing => State == Mode.Playing;

        /// <summary>For the HUD: fired on every point, with true when a new ball split off.</summary>
        public event Action<bool> Scored;
        /// <summary>Fired once when the score passes the previous best.</summary>
        public event Action BestBeaten;
        public event Action<GameResult> Ended;
        /// <summary>A rewarded second chance is available. Answer with Continue or Finish.</summary>
        public event Action ContinueOffered;
        /// <summary>3, 2, 1, then 0 (go) before a continued run resumes.</summary>
        public event Action<int> Countdown;

        readonly List<Ball> _balls = new List<Ball>();
        int _bestAtStart, _totalAtStart, _committed;
        bool _continued, _counted;
        const int MinScoreToContinue = 5;
        bool _beatBest;
        int _gen;

        public static Game Create()
        {
            var go = new GameObject("Game");
            I = go.AddComponent<Game>();
            World.WallHit += I.OnWallHit;
            return I;
        }

        // ================================================================ lifecycle

        /// <summary>Starts a run with the first ball at the centre, like the original.</summary>
        public void StartRun()
        {
            Clear();
            State = Mode.Playing;
            _bestAtStart = Prefs.Best;
            _totalAtStart = Prefs.TotalScore;
            _committed = 0;
            _continued = _counted = false;
            var b = Ball.Spawn(Vector2.zero, Vector2.zero, transform);
            b.Pop(true);
            _balls.Add(b);
        }

        public void Clear()
        {
            _gen++;
            foreach (var b in _balls) if (b != null) Destroy(b.gameObject);
            _balls.Clear();
            Score = 0;
            _beatBest = false;
            State = Mode.Idle;
            Juice.ResetAll();
            Fx.Clear();
        }

        /// <summary>Pops every remaining ball with a burst (used behind the results screen).</summary>
        public void PopAll()
        {
            float delay = 0f;
            foreach (var b in _balls)
            {
                if (b == null) continue;
                var ball = b;
                Tween.Delay(delay, () =>
                {
                    if (ball == null) return;
                    Fx.Burst(ball.transform.position, World.Fg, 10, 3f, 0.14f);
                    Fx.Ring(ball.transform.position, World.Fg, 0.6f, 2f, 0.35f);
                    Sfx.Play(Snd.Pop, 1.2f + UnityEngine.Random.value * 0.2f, 0.5f);
                    Destroy(ball.gameObject);
                }, true, this);
                delay += 0.07f;
            }
            _balls.Clear();
        }

        // ================================================================ frame

        void Update()
        {
            if (State != Mode.Playing || Juice.Paused) return;
            ReadInput();

            for (int i = 0; i < _balls.Count; i++)
            {
                var b = _balls[i];
                if (b.transform.position.y < World.I.Bottom - Ball.Radius - 0.1f) { Lose(b); return; }
            }
        }

        void ReadInput()
        {
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.phase != TouchPhase.Began || OverUI(t.fingerId)) continue;
                    Tap(World.I.ScreenToWorld(t.position));
                }
            }
            else if (Input.GetMouseButtonDown(0) && !OverUI(-1))
            {
                Tap(World.I.ScreenToWorld(Input.mousePosition));
            }
        }

        static bool OverUI(int pointer)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            return pointer < 0 ? es.IsPointerOverGameObject() : es.IsPointerOverGameObject(pointer);
        }

        /// <summary>A tap at a world position: kicks the nearest ball within reach.</summary>
        public bool Tap(Vector2 p)
        {
            Ball best = null;
            float bestD = Ball.TapRadius;
            foreach (var b in _balls)
            {
                float d = Vector2.Distance(p, b.transform.position);
                if (d <= bestD) { bestD = d; best = b; }
            }
            if (best == null) return false;
            Kick(best);
            return true;
        }

        void Kick(Ball b)
        {
            Vector2 pos = b.transform.position;
            // Up, and toward the middle of the screen.
            var v = new Vector2(pos.x > 0f ? -SideKick : SideKick, UpKick);
            b.Kick(v);

            Score++;
            bool split = Score % PointsPerBall == 0;

            Color fg = World.Fg;
            // The pitch climbs through each set of ten and resolves on the split.
            Sfx.Play(Snd.Pop, 0.95f + (Score - 1) % PointsPerBall * 0.02f + UnityEngine.Random.Range(-0.01f, 0.01f));
            Haptics.Play(Haptics.Strength.Tick);
            Fx.Burst(pos + Vector2.down * Ball.Radius * 0.6f, fg, 7, 3f, 0.1f);
            Fx.Ring(pos, Pal(fg, 0.5f), 0.9f, 1.9f, 0.3f);
            Juice.Shake(0.08f);

            if (split)
            {
                // A new ball splits off the other way, like the original.
                var extra = Ball.Spawn(pos, new Vector2(-v.x, v.y), transform);
                extra.Pop(true);
                _balls.Add(extra);
                Sfx.Play(Snd.Split, 1f, 0.8f);
                Haptics.Play(Haptics.Strength.Click);
                Fx.Ring(pos, fg, 0.9f, 3.6f, 0.5f);
                Fx.Burst(pos, fg, 14, 4.5f, 0.13f);
                Juice.ZoomPunch(0.03f);
                Juice.Shake(0.18f);
            }

            if (!_beatBest && _bestAtStart > 0 && Score > _bestAtStart)
            {
                _beatBest = true;
                BestBeaten?.Invoke();
                Sfx.Play(Snd.NewBest, 1f, 0.7f);
                Haptics.Play(Haptics.Strength.Click);
            }

            Scored?.Invoke(split);
        }

        static Color Pal(Color c, float a) { c.a = a; return c; }

        void OnWallHit(Vector2 point, float impact)
        {
            if (State == Mode.Idle) return;
            Sfx.Play(Snd.Wall, UnityEngine.Random.Range(0.95f, 1.05f), Mathf.Clamp01(impact / 5f));
            Vector2 normal = point.y >= World.I.Top - 0.05f ? Vector2.down : point.x < 0f ? Vector2.right : Vector2.left;
            Fx.Puff(point, normal, World.Fg, 4);
        }

        // ================================================================ losing

        void Lose(Ball b)
        {
            State = Mode.Over;
            Vector2 at = new Vector2(b.transform.position.x, World.I.Bottom);
            _balls.Remove(b);
            Destroy(b.gameObject);

            Sfx.Play(Snd.Fail);
            Haptics.Play(Haptics.Strength.Heavy);
            Juice.Shake(0.45f);
            Juice.SlowMo(0.25f, 0.6f);
            World.I.Flash(World.Fg, 0.25f);
            Fx.Puff(at, Vector2.up, World.Fg, 10);
            Fx.Ring(at, World.Fg, 0.5f, 3f, 0.5f);

            Commit();

            int gen = _gen;
            Tween.Delay(0.75f, () =>
            {
                if (gen != _gen) return;
                if (CanContinue)
                {
                    foreach (var left in _balls) left.Body.simulated = false;   // hold the rest where they are
                    ContinueOffered?.Invoke();
                }
                else Finish();
            }, true, this);
        }

        /// <summary>Saves whatever part of the score isn't saved yet, so closing the app never loses a run.</summary>
        void Commit()
        {
            int add = Score - _committed;
            _committed = Score;
            if (Score > Prefs.Best) Prefs.Best = Score;
            Prefs.Juggles += add;
            Prefs.TotalScore += add;
            if (!_counted) { _counted = true; Prefs.GamesPlayed++; }
            Prefs.Save();
        }

        // ================================================================ second chance

        bool CanContinue => !_continued && Score >= MinScoreToContinue
            && (Application.isEditor || (Monetization.Instance != null && Monetization.Instance.RewardedReady));

        /// <summary>Brings every ball back up, counts down, and carries on with the same score.</summary>
        public void Continue()
        {
            if (State != Mode.Over || _continued) return;
            _continued = true;
            State = Mode.Ready;

            var back = Ball.Spawn(new Vector2(0f, World.I.Bottom - 1f), Vector2.zero, transform);
            back.Body.simulated = false;
            _balls.Add(back);

            // Spread them out, at different heights, so they don't all come down together.
            int n = _balls.Count;
            float half = World.I.Right * 0.7f;
            for (int i = 0; i < n; i++)
            {
                var ball = _balls[i];
                Vector3 from = ball.transform.position;
                var to = new Vector3(n == 1 ? 0f : Mathf.Lerp(-half, half, i / (n - 1f)), n == 1 ? 0.5f : Height(i, n) * 2.8f, 0f);
                Tween.Run((ball, 3), ball, 0.6f, k => ball.transform.position = Vector3.LerpUnclamped(from, to, k), Ease.OutBack, i * 0.04f, null, true);
            }

            int gen = _gen;
            for (int c = 3; c >= 0; c--)
            {
                int count = c;
                Tween.Delay(0.7f + (3 - c) * 0.6f, () =>
                {
                    if (gen != _gen) return;
                    Countdown?.Invoke(count);
                    if (count == 0) Release();
                    else Sfx.Play(Snd.Tick, 1f + (3 - count) * 0.15f);
                }, true, this);
            }
        }

        static float Height(int i, int n) => i * 2 % n / (float)n + (n % 2 == 0 && i * 2 >= n ? 1f / n : 0f);

        void Release()
        {
            State = Mode.Playing;
            for (int i = 0; i < _balls.Count; i++)
            {
                var b = _balls[i];
                b.Body.simulated = true;
                b.ClearTrail();
                b.Kick(new Vector2(0f, UpKick * (0.35f + 0.5f * Height(i, _balls.Count))));
            }
            Sfx.Play(Snd.Split);
            Haptics.Play(Haptics.Strength.Click);
        }

        /// <summary>Ends the run for good and reports the result.</summary>
        public void Finish()
        {
            if (State != Mode.Over) return;
            State = Mode.Idle;

            int bonus = Score > 0 ? Streak.Claim() : 0;
            if (bonus > 0) { Prefs.TotalScore += bonus; Prefs.Save(); }
            Monetization.Instance?.RecordGamePlayed();

            Ended?.Invoke(new GameResult
            {
                Score = Score,
                PreviousBest = _bestAtStart,
                NewBest = Score > _bestAtStart,
                TotalBefore = _totalAtStart,
                TotalAfter = Prefs.TotalScore,
                UnlockedBefore = Themes.UnlockedCount(_totalAtStart),
                UnlockedAfter = Themes.UnlockedCount(Prefs.TotalScore),
                StreakBonus = bonus,
            });
        }

        /// <summary>"Only 2 away from your best", or null when it wasn't close.</summary>
        public static string NearMiss(int score, int best)
        {
            int gap = best - score;
            if (best <= 0 || gap < 0 || gap > Mathf.Max(3, best / 7)) return null;
            return gap == 0 ? "SO CLOSE! YOU TIED YOUR BEST" : "ONLY " + gap + " AWAY FROM YOUR BEST!";
        }

        public int PreviousBest => _bestAtStart;

        /// <summary>The rewarded "double your juggles": counts this run's score again.</summary>
        public static void DoubleJuggles(GameResult r)
        {
            Prefs.Juggles += r.Score;
            Prefs.TotalScore += r.Score;
            Prefs.Save();
            r.TotalAfter = Prefs.TotalScore;
            r.UnlockedAfter = Themes.UnlockedCount(r.TotalAfter);
        }
    }
}
