using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Random = UnityEngine.Random;

namespace Juggle
{
    public sealed class RunResult
    {
        public LevelDef Level;          // null = endless
        public bool Win;
        public string Reason;
        public int Score, Juggles, Perfects, BestCombo, GoldTaps, Coins, Stars;
        public float Seconds;
        public bool NewBest;
        public bool Revived;
    }

    /// <summary>
    /// One play session: input, kicks, scoring, combo and fever, spawning, losing,
    /// reviving and winning. Also runs a self-playing demo behind the home screen.
    /// </summary>
    public sealed class Run : MonoBehaviour
    {
        public static Run I { get; private set; }

        /// <summary>Lets the demo pilot play real runs. For testing and tuning.</summary>
        public static bool AutoPlay;

        // ---- tuning
        const float ApexHeight = 7.8f;          // how high a normal kick sends a ball above the tap point
        const float SideKick = 5.5f;
        const float PerfectZone = 0.42f;        // fraction of the radius
        const float ComboWindow = 3.2f;
        const int FeverStreak = 5;
        const float FeverDuration = 7f;

        public enum Mode { Idle, Demo, Playing, Reviving, Over }

        public Mode State { get; private set; } = Mode.Idle;
        public LevelDef Level { get; private set; }          // null = endless
        public bool Endless => Level == null;
        public bool Playing => State == Mode.Playing;

        public int Score { get; private set; }
        public int Juggles { get; private set; }
        public int Perfects { get; private set; }
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public int GoldTaps { get; private set; }
        public int CoinsEarned { get; private set; }
        public float Seconds { get; private set; }
        public float ComboLeft01 => Combo > 0 ? Mathf.Clamp01(_comboTimer / ComboWindow) : 0f;
        public int PerfectStreak { get; private set; }
        public bool Fever => _feverLeft > 0f;
        public float FeverLeft01 => Mathf.Clamp01(_feverLeft / FeverDuration);
        public float Multiplier => (1f + Mathf.Min(Combo / 10, 6) * 0.5f) * (Fever ? 2f : 1f);
        public bool Revived { get; private set; }
        public IReadOnlyList<Ball> Balls => _balls;

        /// <summary>The ball the tutorial hand should point at, or null.</summary>
        public Ball Hint { get; private set; }

        public event Action<RunResult> Finished;
        public event Action<string> Banner;            // big centre callouts for the HUD
        public event Action ReviveOffered;
        public event Action ScoreBumped;

        readonly List<Ball> _balls = new List<Ball>();
        readonly List<Ball> _snapshot = new List<Ball>();
        readonly Dictionary<Ball, float> _lastKick = new Dictionary<Ball, float>();
        float _comboTimer, _feverLeft;
        int _nextAdd, _nextGold, _nextBomb;
        float _gravity = 1.2f;
        Ball _lostBall;
        float _demoTimer;
        int _bestAtStart;
        int _gen;

        /// <summary>Delayed call that is cancelled if the run is cleared first.</summary>
        void Later(float seconds, Action action, bool unscaled = true)
        {
            int g = _gen;
            Tween.Delay(seconds, () => { if (g == _gen) action(); }, unscaled, this);
        }

        public static Run Create()
        {
            var go = new GameObject("Run");
            I = go.AddComponent<Run>();
            return I;
        }

        // ================================================================ lifecycle

        public void StartDemo()
        {
            Clear();
            State = Mode.Demo;
            Level = null;
            _gravity = 1.1f;
            SpawnBall(BallKind.Normal, -2f);
            Later(0.5f, () => { if (State == Mode.Demo) SpawnBall(BallKind.Normal, 2f); });
            Sfx.SetIntensity(0);
        }

        public void StartLevel(LevelDef level)
        {
            Clear();
            Level = level;
            _gravity = level != null ? level.Gravity : 1.5f;
            State = Mode.Playing;
            _bestAtStart = Save.Data.best;
            Sfx.SetIntensity(1);
            Sfx.Play(Snd.Whoosh);

            int start = level != null ? level.StartBalls : 1;
            for (int i = 0; i < start; i++)
            {
                int n = i;
                Later(0.25f + i * 0.7f, () =>
                {
                    if (State == Mode.Playing) SpawnBall(BallKind.Normal, start == 1 ? 0f : (n == 0 ? -2.2f : 2.2f));
                }, true);
            }

            _nextAdd = level != null ? level.AddEvery : 15;
            _nextGold = level != null && level.GoldEvery > 0 ? level.GoldEvery : 22;
            _nextBomb = level != null && level.BombEvery > 0 ? level.BombEvery : 40;
            if (level != null && level.Tip != null) Banner?.Invoke(level.Tip);
        }

        /// <summary>Removes every ball and resets counters.</summary>
        public void Clear()
        {
            _gen++;
            foreach (var b in _balls) if (b != null) b.Despawn();
            _balls.Clear();
            _lastKick.Clear();
            Score = Juggles = Perfects = Combo = BestCombo = GoldTaps = CoinsEarned = PerfectStreak = 0;
            Seconds = 0f;
            _comboTimer = _feverLeft = 0f;
            Revived = false;
            _lostBall = null;
            Hint = null;
            State = Mode.Idle;
            if (World.I != null)
            {
                World.I.SetFever(false);
                World.I.SetDanger(0f);
                World.I.SetTrampoline(false);
            }
            Juice.ResetAll();
            Fx.Clear();
        }

        // ================================================================ frame

        void Update()
        {
            if (State == Mode.Idle || State == Mode.Over) return;

            if (State == Mode.Playing && !Juice.Paused) ReadInput();
            if (State == Mode.Demo || (State == Mode.Playing && AutoPlay && !Juice.Paused)) DemoPilot();

            _balls.RemoveAll(b => b == null);
            UpdateGravity();

            if (State == Mode.Playing && !Juice.Paused)
            {
                float dt = Time.deltaTime;
                Seconds += dt;

                if (Combo > 0)
                {
                    _comboTimer -= dt;
                    if (_comboTimer <= 0f)
                    {
                        if (Combo >= 10) Fx.Text(new Vector2(0, World.I.Top - 5f), "COMBO LOST", new Color(1, 1, 1, 0.8f), 0.6f, 0.9f, 1f);
                        Combo = 0;
                    }
                }

                if (_feverLeft > 0f)
                {
                    _feverLeft -= Time.unscaledDeltaTime;
                    if (_feverLeft <= 0f) EndFever();
                }

                Hint = null;
                if (Level != null && Level.Index == 0 && !Save.Data.tutorialDone && Juggles < 3)
                    foreach (var b in _balls) if (b.Body.linearVelocity.y < 0f && b.transform.position.y < 0f) { Hint = b; break; }

                CheckLosses();
                UpdateDanger();
                CheckGoal();
            }
            else if (State == Mode.Demo)
            {
                CheckLosses();
            }
        }

        void UpdateGravity()
        {
            float g = _gravity;
            if (Endless && State == Mode.Playing) g = 1.5f + Mathf.Min(Juggles / 300f, 1f) * 0.7f;
            foreach (var b in _balls) b.Body.gravityScale = g * Ball.GravityOf(b.Kind);
        }

        // ================================================================ input

        void ReadInput()
        {
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.phase != TouchPhase.Began) continue;
                    if (OverUI(t.fingerId)) continue;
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

        static float AcceptRadius(Ball b) => b.Kind == BallKind.Bomb ? b.Radius * 0.95f : b.Radius * 1.45f + 0.25f;

        /// <summary>A tap at a world position. Picks the best ball and kicks it.</summary>
        public bool Tap(Vector2 p)
        {
            Ball best = null, bomb = null;
            float bestScore = float.MaxValue;
            foreach (var b in _balls)
            {
                if (b.Dead) continue;
                float d = Vector2.Distance(p, b.transform.position);
                if (d > AcceptRadius(b)) continue;
                if (b.Kind == BallKind.Bomb) { bomb = b; continue; }
                float s = d / b.Radius;
                if (s < bestScore) { bestScore = s; best = b; }
            }

            if (best != null) { Kick(best, p); return true; }
            if (bomb != null) { Detonate(bomb); return true; }

            if (State == Mode.Playing)
            {
                Fx.Ring(p, new Color(1, 1, 1, 0.35f), 0.2f, 1.1f, 0.25f);
                Sfx.Play(Snd.Tick, 0.6f, 0.25f);
            }
            return false;
        }

        // ================================================================ kicking

        void Kick(Ball b, Vector2 tap)
        {
            float now = Time.unscaledTime;
            if (_lastKick.TryGetValue(b, out float last) && now - last < 0.08f) return;
            _lastKick[b] = now;

            Vector2 pos = b.transform.position;
            Vector2 off = (tap - pos) / b.Radius;
            bool demo = State == Mode.Demo;
            bool perfect = off.magnitude <= (Fever ? PerfectZone * 1.35f : PerfectZone);
            bool falling = b.Body.linearVelocity.y < -1f;
            bool clutch = !demo && falling && pos.y < World.I.Bottom + 3.2f;

            // Kick: always up, sideways away from where it was tapped.
            float gEff = Mathf.Abs(Physics2D.gravity.y) * b.Body.gravityScale;
            float apex = demo ? 6.2f : ApexHeight * (perfect ? 1.08f : 1f);
            // Keep the apex on screen: don't kick higher than the ceiling allows.
            apex = Mathf.Min(apex, World.I.Top - pos.y + 0.6f);
            apex = Mathf.Max(apex, 3.5f);
            float vy = Mathf.Sqrt(2f * gEff * apex);
            float vx = Mathf.Clamp(-off.x, -1f, 1f) * SideKick;
            if (perfect) vx *= 0.35f;
            vx += b.Body.linearVelocity.x * 0.15f;
            b.Kick(new Vector2(vx, vy), perfect);

            Color c = b.MainColor;
            Vector2 hit = pos + Vector2.ClampMagnitude(tap - pos, b.Radius);

            if (demo)
            {
                Fx.KickDust(hit, c);
                Sfx.PopNote(Random.Range(0, 6), 0.25f);
                return;
            }

            // ---- scoring
            Juggles++;
            Combo++;
            _comboTimer = ComboWindow;
            BestCombo = Mathf.Max(BestCombo, Combo);
            if (perfect) { Perfects++; PerfectStreak++; } else PerfectStreak = 0;

            int basePts = BasePoints(b.Kind);
            float mult = Multiplier * (perfect ? 2f : 1f) * (clutch ? 1.5f : 1f);
            int pts = Mathf.Max(1, Mathf.RoundToInt(basePts * mult));
            Score += pts;
            ScoreBumped?.Invoke();

            // ---- juice
            Fx.KickDust(hit, c);
            Fx.Burst(hit, c, perfect ? 14 : 8, perfect ? 9f : 6f, perfect ? 0.26f : 0.2f);
            Fx.Ring(pos, perfect ? Pal.Gold : new Color(1, 1, 1, 0.6f), b.Radius * 1.6f, b.Radius * (perfect ? 4.2f : 3f), perfect ? 0.4f : 0.28f);
            Sfx.PopNote(Combo, 0.9f);

            if (perfect)
            {
                Sfx.Play(Snd.Perfect, 1f + Mathf.Min(PerfectStreak, 8) * 0.04f, 0.8f);
                Haptics.Play(Haptics.Strength.Click);
                Juice.HitStop(0.045f);
                Juice.ZoomPunch(0.035f);
                Juice.Shake(0.18f);
                Fx.Sparkles(pos, Color.white, 8, b.Radius * 1.4f);
                Fx.Text(pos + Vector2.up * (b.Radius + 0.9f), PerfectStreak >= 3 ? "PERFECT x" + PerfectStreak : "PERFECT!", Pal.Gold, 0.85f, 0.75f, 2.6f);
            }
            else
            {
                Haptics.Play(Haptics.Strength.Tick);
                Juice.Shake(0.07f);
            }

            Fx.Text(pos + new Vector2(Random.Range(-0.6f, 0.6f), b.Radius + (perfect ? 0.1f : 0.5f)), "+" + pts, Color.white, perfect ? 0.75f : 0.6f, 0.6f, 2f);

            if (clutch)
            {
                Sfx.Play(Snd.Clutch, 1f, 0.8f);
                Juice.SlowMo(0.45f, 0.25f);
                Fx.Text(pos + Vector2.up * (b.Radius + 1.8f), "CLUTCH!", new Color(1f, 0.45f, 0.35f), 0.8f, 0.8f, 2.4f);
                Haptics.Play(Haptics.Strength.Click);
            }

            if (Combo > 0 && Combo % 10 == 0)
            {
                Fx.Text(new Vector2(0, World.I.Top - 4.2f), Combo + " COMBO!", Pal.Gold, 1.1f, 1f, 1.2f);
                Sfx.Play(Snd.Star, 1f + Combo * 0.005f, 0.6f);
                Juice.ZoomPunch(0.05f);
            }

            if (!Fever && PerfectStreak >= FeverStreak) StartFever();

            // ---- special kinds
            switch (b.Kind)
            {
                case BallKind.Golden:
                    GoldTaps++;
                    CoinsEarned += 1;
                    Sfx.Play(Snd.Coin, 1f + b.Taps * 0.1f, 0.9f);
                    Fx.Sparkles(pos, new Color(1f, 0.85f, 0.3f), 10, 1.2f);
                    if (b.Taps >= 4) PopGolden(b);
                    break;
                case BallKind.Splitter:
                    if (b.Taps >= 2) Split(b);
                    break;
            }

            if (Level != null && Level.Index == 0 && !Save.Data.tutorialDone && Juggles >= 3)
            {
                Save.Data.tutorialDone = true;
                Save.Write();
            }

            Spawner();
        }

        static int BasePoints(BallKind k)
        {
            switch (k)
            {
                case BallKind.Heavy: return 2;
                case BallKind.Tiny: return 2;
                case BallKind.Golden: return 3;
                case BallKind.Splitter: return 1;
                default: return 1;
            }
        }

        // ================================================================ fever

        void StartFever()
        {
            _feverLeft = FeverDuration;
            World.I.SetFever(true);
            Sfx.SetIntensity(2);
            Sfx.Play(Snd.Fever);
            Juice.SlowMo(0.85f, FeverDuration);
            Juice.ZoomPunch(0.08f);
            Juice.Shake(0.35f);
            World.I.Flash(Color.white, 0.5f);
            Haptics.Play(Haptics.Strength.Heavy);
            Fx.Confetti(new Vector2(0, World.I.Top - 2f), 40, 10f);
            Banner?.Invoke("FEVER!  x2");
        }

        void EndFever()
        {
            _feverLeft = 0f;
            PerfectStreak = 0;
            World.I.SetFever(false);
            if (State == Mode.Playing) Sfx.SetIntensity(1);
        }

        // ================================================================ spawning

        void Spawner()
        {
            int maxBalls, addEvery;
            if (Endless)
            {
                int[] steps = { 15, 45, 90, 150 };
                maxBalls = 1;
                foreach (int s in steps) if (Juggles >= s) maxBalls++;
                addEvery = 1;
            }
            else
            {
                maxBalls = Level.MaxBalls;
                addEvery = Level.AddEvery;
            }

            int vital = 0, bombs = 0, golds = 0;
            foreach (var b in _balls)
            {
                if (b.Dead) continue;
                if (b.Vital) vital++;
                else if (b.Kind == BallKind.Bomb) bombs++;
                else golds++;
            }

            if (Juggles >= _nextAdd && vital < maxBalls)
            {
                SpawnBall(RollKind(), RandomFreeX());
                _nextAdd = Juggles + addEvery;
            }

            int goldEvery = Endless ? Random.Range(20, 36) : (Level.GoldEvery > 0 ? Level.GoldEvery : 0);
            if (goldEvery > 0 && Juggles >= _nextGold)
            {
                if (golds == 0) SpawnBall(BallKind.Golden, RandomFreeX());
                _nextGold = Juggles + goldEvery;
            }

            int bombEvery = Endless ? (Juggles >= 40 ? Random.Range(12, 20) : 0) : Level.BombEvery;
            if (bombEvery > 0 && Juggles >= _nextBomb)
            {
                if (bombs < 2) SpawnBall(BallKind.Bomb, RandomFreeX());
                _nextBomb = Juggles + bombEvery;
            }
        }

        BallKind RollKind()
        {
            float heavy, tiny, split;
            if (Endless)
            {
                float t = Mathf.Clamp01((Juggles - 50) / 150f);
                heavy = tiny = split = 0.12f * t;
            }
            else { heavy = Level.HeavyChance; tiny = Level.TinyChance; split = Level.SplitChance; }

            float r = Random.value;
            if (r < heavy) return BallKind.Heavy;
            r -= heavy;
            if (r < tiny) return BallKind.Tiny;
            r -= tiny;
            if (r < split) return BallKind.Splitter;
            return BallKind.Normal;
        }

        float RandomFreeX()
        {
            float bestX = 0f, bestGap = -1f;
            float w = World.I.Width * 0.5f - 1.5f;
            for (int i = 0; i < 8; i++)
            {
                float x = Random.Range(-w, w);
                float gap = float.MaxValue;
                foreach (var b in _balls) if (b != null) gap = Mathf.Min(gap, Mathf.Abs(b.transform.position.x - x));
                if (gap > bestGap) { bestGap = gap; bestX = x; }
            }
            return bestX;
        }

        /// <summary>Tosses a new ball in from below the screen.</summary>
        Ball SpawnBall(BallKind kind, float x)
        {
            float g = _gravity * Ball.GravityOf(kind);
            float apex = kind == BallKind.Bomb ? 9.5f : 11f;
            float vy = Mathf.Sqrt(2f * Mathf.Abs(Physics2D.gravity.y) * g * apex);
            var pos = new Vector2(x, World.I.Bottom - 1f);
            var b = Ball.Spawn(kind, pos, new Vector2(-x * 0.15f, vy), _gravity, transform);
            b.Grace = 1.2f;
            _balls.Add(b);

            if (State == Mode.Playing)
            {
                Sfx.Play(kind == BallKind.Bomb ? Snd.Denied : Snd.Spawn, 1f, 0.7f);
                var label = SpawnLabel(kind);
                if (label != null)
                    Tween.Delay(0.45f, () => { if (b != null && !b.Dead) Fx.Text((Vector2)b.transform.position + Vector2.up * (b.Radius + 0.8f), label, b.MainColor, 0.6f, 0.9f, 1.5f); }, false, b);
            }
            return b;
        }

        static string SpawnLabel(BallKind k)
        {
            switch (k)
            {
                case BallKind.Bomb: return "DON'T TAP!";
                case BallKind.Golden: return "GOLD!";
                case BallKind.Heavy: return "HEAVY";
                case BallKind.Tiny: return "TINY x2";
                case BallKind.Splitter: return "SPLITTER";
                default: return null;
            }
        }

        void PopGolden(Ball b)
        {
            Vector2 pos = b.transform.position;
            CoinsEarned += 5;
            Fx.Burst(pos, new Color(1f, 0.85f, 0.3f), 24, 12f, 0.3f);
            Fx.Ring(pos, new Color(1f, 0.9f, 0.4f), 0.5f, 6f, 0.5f);
            Fx.Text(pos, "+5 COINS", new Color(1f, 0.85f, 0.3f), 0.9f, 1f, 2.5f);
            Sfx.Play(Snd.Buy, 1.1f, 0.9f);
            Juice.Shake(0.25f);
            _balls.Remove(b);
            b.Despawn();
        }

        void Split(Ball b)
        {
            Vector2 pos = b.transform.position;
            var v = b.Body.linearVelocity;
            _balls.Remove(b);
            b.Despawn();
            Fx.Burst(pos, b.MainColor, 18, 10f, 0.28f);
            Fx.Ring(pos, Color.white, 0.6f, 4f, 0.35f);
            Sfx.Play(Snd.Split, 1f, 0.9f);
            Juice.Shake(0.2f);
            for (int s = -1; s <= 1; s += 2)
            {
                var t = Ball.Spawn(BallKind.Tiny, pos + new Vector2(s * 0.4f, 0f), new Vector2(s * 3.5f, Mathf.Max(v.y, 7f)), _gravity, transform);
                t.Grace = 0.6f;
                _balls.Add(t);
            }
        }

        // ================================================================ losing

        void CheckLosses()
        {
            float floor = World.I.Bottom;
            for (int i = _balls.Count - 1; i >= 0; i--)
            {
                var b = _balls[i];
                if (b == null || b.Dead) continue;
                if (b.transform.position.y > floor - b.Radius - 0.4f || b.Grace > 0f) continue;

                if (State == Mode.Demo)
                {
                    _balls.RemoveAt(i);
                    b.Despawn();
                    SpawnBall(BallKind.Normal, RandomFreeX());
                    continue;
                }

                switch (b.Kind)
                {
                    case BallKind.Bomb:
                        _balls.RemoveAt(i);
                        b.Despawn();
                        Score += 2;
                        Fx.Text(new Vector2(b.transform.position.x, floor + 1.5f), "DODGED +2", new Color(1, 1, 1, 0.85f), 0.6f, 0.8f, 1.5f);
                        Sfx.Play(Snd.Whoosh, 1.3f, 0.6f);
                        break;
                    case BallKind.Golden:
                        _balls.RemoveAt(i);
                        b.Despawn();
                        Fx.Text(new Vector2(b.transform.position.x, floor + 1.5f), "MISSED GOLD", new Color(1f, 0.85f, 0.3f, 0.8f), 0.55f, 0.8f, 1.5f);
                        break;
                    default:
                        Lose(b, "DROPPED!");
                        return;
                }
            }
        }

        void Detonate(Ball bomb)
        {
            Vector2 pos = bomb.transform.position;
            _balls.Remove(bomb);
            bomb.Despawn();
            Fx.Explosion(pos);
            Sfx.Play(Snd.Bomb);
            World.I.Flash(new Color(1f, 0.55f, 0.2f), 0.8f);
            Juice.Shake(1f);
            Juice.ZoomPunch(0.12f);
            Haptics.Play(Haptics.Strength.Heavy);
            foreach (var b in _balls)
            {
                if (b == null) continue;
                Vector2 d = (Vector2)b.transform.position - pos;
                b.Body.linearVelocity += d.normalized * Mathf.Clamp(14f - d.magnitude, 3f, 14f);
            }
            // The nearest vital ball takes the blame (gets the X eyes).
            Ball victim = null;
            float best = float.MaxValue;
            foreach (var b in _balls)
                if (b != null && b.Vital && !b.Dead)
                {
                    float d = Vector2.Distance(b.transform.position, pos);
                    if (d < best) { best = d; victim = b; }
                }
            Lose(victim, "BOOM!");
        }

        void Lose(Ball b, string reason)
        {
            if (State != Mode.Playing) return;
            State = Mode.Reviving;
            _lostBall = b;
            _loseReason = reason;
            if (b != null) b.Die();
            EndFever();
            World.I.SetDanger(0f);

            Sfx.Play(Snd.Fail);
            Haptics.Play(Haptics.Strength.Heavy);
            Juice.Shake(0.6f);
            World.I.Flash(new Color(1f, 0.25f, 0.3f), 0.55f);
            Juice.SlowMo(0.15f, 0.9f);
            Banner?.Invoke(reason);

            bool canRevive = !Revived && Juggles >= 5 && Monetization.Instance != null && (Monetization.Instance.RewardedReady || Application.isEditor);
            Later(0.95f, () =>
            {
                if (State != Mode.Reviving) return;
                if (canRevive) { Juice.Paused = true; ReviveOffered?.Invoke(); }
                else Finish(false, reason);
            }, true);
        }

        string _loseReason;

        /// <summary>The player watched the ad: bring the lost ball back and keep going.</summary>
        public void AcceptRevive()
        {
            if (State != Mode.Reviving) return;
            Revived = true;
            Juice.Paused = false;
            Juice.ResetAll();
            State = Mode.Playing;
            Sfx.SetIntensity(1);
            Sfx.Play(Snd.NewBest, 1.2f, 0.8f);
            World.I.Flash(Color.white, 0.6f);
            World.I.SetTrampoline(true);
            Later(5f, () => { if (World.I != null) World.I.SetTrampoline(false); }, false);

            float g = Mathf.Abs(Physics2D.gravity.y);
            foreach (var b in _balls)
            {
                if (b == null) continue;
                b.Grace = 2.5f;
                Vector2 p = b.transform.position;
                if (b == _lostBall || p.y < World.I.Bottom + 2f)
                {
                    float x = Mathf.Clamp(p.x, World.I.Left + 1.5f, World.I.Right - 1.5f);
                    b.Revive(new Vector2(x, World.I.Bottom + 1f), new Vector2(0f, Mathf.Sqrt(2f * g * b.Body.gravityScale * 11f)));
                }
            }
            Fx.Confetti(new Vector2(0, World.I.Bottom + 2f), 40, 16f);
            _lostBall = null;
        }

        public void DeclineRevive()
        {
            if (State != Mode.Reviving) return;
            Juice.Paused = false;
            Finish(false, _loseReason);
        }

        // ================================================================ goals

        public int GoalValue
        {
            get
            {
                if (Level == null) return Score;
                switch (Level.Goal)
                {
                    case GoalType.Juggles: return Juggles;
                    case GoalType.Score: return Score;
                    case GoalType.Survive: return Mathf.FloorToInt(Seconds);
                    case GoalType.Perfects: return Perfects;
                    case GoalType.Gold: return GoldTaps;
                    default: return 0;
                }
            }
        }

        public float GoalProgress01 => Level == null ? 0f : Mathf.Clamp01(GoalValue / (float)Level.Target);

        void CheckGoal()
        {
            if (Level == null || GoalValue < Level.Target) return;
            Win();
        }

        void Win()
        {
            State = Mode.Over;
            EndFever();
            World.I.SetDanger(0f);
            Sfx.Play(Snd.Win);
            Haptics.Play(Haptics.Strength.Heavy);
            Juice.SlowMo(0.3f, 1.2f);
            Juice.ZoomPunch(0.1f);
            World.I.Flash(Color.white, 0.7f);
            Fx.Confetti(new Vector2(World.I.Left + 1f, World.I.Bottom + 2f), 50, 18f);
            Fx.Confetti(new Vector2(World.I.Right - 1f, World.I.Bottom + 2f), 50, 18f);
            Banner?.Invoke("CLEAR!");
            foreach (var b in _balls) if (b != null) { b.Grace = 99f; b.Kick(new Vector2(Random.Range(-3f, 3f), 16f), true); }
            Later(1.6f, () => Finish(true, "CLEAR!"), true);
        }

        void Finish(bool win, string reason)
        {
            State = Mode.Over;
            EndFever();
            Juice.Paused = false;
            Juice.ResetAll();
            Sfx.SetIntensity(0);

            var r = new RunResult
            {
                Level = Level, Win = win, Reason = reason,
                Score = Score, Juggles = Juggles, Perfects = Perfects, BestCombo = BestCombo,
                GoldTaps = GoldTaps, Seconds = Seconds, Revived = Revived,
            };

            if (win && Level != null)
            {
                // Stars reward the core skill: how many taps were perfect.
                float ratio = Juggles > 0 ? Perfects / (float)Juggles : 0f;
                r.Stars = ratio >= 0.6f ? 3 : ratio >= 0.3f ? 2 : 1;
            }
            r.Coins = CoinsEarned + (Score > 0 ? Mathf.Max(1, Score / 5) : 0) + (win ? 10 + r.Stars * 5 : 0);
            if (Level != null && Level.IsDaily && win && Save.DailyAvailable) r.Coins += 50 + Save.Data.dailyStreak * 10;

            var d = Save.Data;
            d.gamesPlayed++;
            d.totalJuggles += Juggles;
            d.totalPerfects += Perfects;
            d.bestCombo = Mathf.Max(d.bestCombo, BestCombo);
            if (Endless && Score > _bestAtStart) { d.best = Score; r.NewBest = _bestAtStart > 0 || Score > 0; }
            if (win && Level != null)
            {
                if (!Level.IsDaily) Save.SetStars(Level.Index, r.Stars);
                else if (Save.DailyAvailable)
                {
                    bool consecutive = d.lastDaily == DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
                    d.dailyStreak = consecutive ? d.dailyStreak + 1 : 1;
                    d.lastDaily = Save.Today;
                }
            }
            Save.AddCoins(r.Coins);
            Save.Write();

            Monetization.Instance?.RecordGamePlayed();
            Finished?.Invoke(r);
        }

        // ================================================================ danger

        void UpdateDanger()
        {
            float worst = 0f;
            foreach (var b in _balls)
            {
                if (b == null || b.Dead || !b.Vital) continue;
                if (b.Body.linearVelocity.y > 0f) continue;
                float h = b.transform.position.y - World.I.Bottom;
                worst = Mathf.Max(worst, 1f - Mathf.Clamp01(h / 4.5f));
            }
            World.I.SetDanger(worst);
        }

        // ================================================================ demo

        void DemoPilot()
        {
            _demoTimer -= Time.deltaTime;
            _snapshot.Clear();
            _snapshot.AddRange(_balls);   // kicks can split or spawn balls
            foreach (var b in _snapshot)
            {
                if (b == null || b.Dead || b.Kind == BallKind.Bomb) continue;
                var v = b.Body.linearVelocity;
                float y = b.transform.position.y;
                float trigger = State == Mode.Demo ? 4.5f + Mathf.PerlinNoise(b.Age, 0f) * 2f : 2.5f + Mathf.PerlinNoise(b.Age, 0f) * 4f;
                if (v.y < 0f && y < World.I.Bottom + trigger)
                {
                    Vector2 p = b.transform.position;
                    // Aim slightly off-centre, back toward the middle of the screen.
                    float side = Mathf.Clamp(p.x / 4f, -1f, 1f) * b.Radius * 0.5f;
                    float err = State == Mode.Demo ? 0.15f : b.Radius * 0.7f;
                    Tap(p + new Vector2(side + Random.Range(-err, err), Random.Range(-err, err) * 0.6f));
                }
            }
        }
    }
}
