using UnityEngine;

namespace Juggle
{
    /// <summary>
    /// A flat ball in the theme's ink colour, with the original "pop" (scale punch and a
    /// white flash) plus a little squash and a faint trail. Balls don't collide with each
    /// other; where they overlap the colours negate.
    ///
    /// Draw order: trails, erasers (clear the area behind every ball), the score, then the
    /// negating bodies, then flashes.
    /// </summary>
    public sealed class Ball : MonoBehaviour
    {
        public const float Radius = 0.45f;        // physics (original collider)
        public const float TapRadius = 1f;        // generous touch area (original tap collider)
        const float VisualDiameter = 0.95f;
        const int EraserOrder = 5, BodyOrder = 10, BodySlots = 60;   // stays under the UI at 100
        static int _slot;
        /// <summary>UI drawn at this order sits behind the balls and shows through them, negated.</summary>
        public const int BehindOrder = 7;
        const float GravityScale = 0.15f;         // original
        const float Mass = 0.7f;                  // original
        const float PopScale = 1.2f, PopTime = 0.3f;

        public Rigidbody2D Body { get; private set; }

        Transform _vis;
        SpriteRenderer _eraser, _rim, _body, _flash;
        bool _negate;
        TrailRenderer _trail;
        float _popT = 1f, _squash, _squashVel, _spawnT = 1f;
        bool _flashBody;

        public static Ball Spawn(Vector2 pos, Vector2 vel, Transform parent)
        {
            var go = new GameObject("Ball");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var b = go.AddComponent<Ball>();
            b.Build();
            b.Body.linearVelocity = vel;
            return b;
        }

        void Build()
        {
            Body = gameObject.AddComponent<Rigidbody2D>();
            Body.gravityScale = GravityScale;
            Body.mass = Mass;
            Body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = Radius;
            col.sharedMaterial = World.I.BallMaterial;

            gameObject.layer = World.BallLayer;
            _vis = new GameObject("vis").transform;
            _vis.SetParent(transform, false);
            _eraser = Layer("eraser", EraserOrder);
            // Each body needs its own order, or Unity interleaves the negate passes of several balls.
            int slot = BodyOrder + _slot++ * 2 % BodySlots;
            _body = Layer("body", slot + 1);
            _negate = Prefs.Overlap;
            if (_negate)
            {
                _body.sharedMaterial = World.I.Negate;
                _body.color = Color.white;
            }
            else
            {
                // Plain solid balls: a thin background-coloured rim keeps overlaps readable.
                _rim = Layer("rim", slot);
                _rim.transform.localScale = Vector3.one * 1.1f;
            }
            _flash = Layer("flash", BodyOrder + BodySlots);
            _flash.color = Color.clear;

            _trail = gameObject.AddComponent<TrailRenderer>();
            _trail.time = 0.16f;
            _trail.minVertexDistance = 0.05f;
            _trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            _trail.widthMultiplier = VisualDiameter * 0.8f;
            _trail.material = new Material(Shader.Find("Sprites/Default"));
            _trail.sortingOrder = 2;
            _trail.numCapVertices = 4;

            Recolor();
        }

        SpriteRenderer Layer(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_vis, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = Art.Circle;
            r.sortingOrder = order;
            return r;
        }

        /// <summary>The original pop: grow to 1.2x and settle while a white flash fades.</summary>
        public void Pop(bool flashWholeBall = false)
        {
            _popT = 0f;
            _flashBody = flashWholeBall;
        }

        /// <summary>Spawned balls grow in from nothing.</summary>
        public void GrowIn() => _spawnT = 0f;

        public void Kick(Vector2 velocity)
        {
            Body.linearVelocity = velocity;
            _squashVel = -6f;
            Pop();
        }

        void OnCollisionEnter2D(Collision2D c)
        {
            float impact = c.relativeVelocity.magnitude;
            if (impact < 0.6f) return;
            _squashVel = Mathf.Min(_squashVel, -Mathf.Min(impact * 1.2f, 5f));
        }

        void Recolor()
        {
            var fg = World.Fg;
            _eraser.color = World.Bg;
            if (!_negate) { _body.color = fg; _rim.color = World.Bg; }
            var tc = new Gradient();
            tc.SetKeys(new[] { new GradientColorKey(fg, 0f), new GradientColorKey(fg, 1f) },
                       new[] { new GradientAlphaKey(0.22f, 0f), new GradientAlphaKey(0f, 1f) });
            _trail.colorGradient = tc;
        }

        int _colorVersion = -1;

        void Update()
        {
            if (_colorVersion != World.ColorVersion) { _colorVersion = World.ColorVersion; Recolor(); }

            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            // Squash spring (unscaled so it plays out during slow motion)
            float acc = -380f * _squash - 15f * _squashVel;
            _squashVel += acc * udt;
            _squash = Mathf.Clamp(_squash + _squashVel * udt, -0.18f, 0.15f);
            float stretch = Mathf.Clamp(Mathf.Abs(Body.linearVelocity.y) * 0.012f, 0f, 0.08f);
            float sy = 1f + _squash + stretch;
            float sx = 1f / Mathf.Max(0.75f, sy);

            // Pop
            float pop = 1f;
            Color flash = Color.clear;
            if (_popT < PopTime)
            {
                _popT += Time.deltaTime;
                float k = Mathf.Clamp01(_popT / PopTime);
                k = 1f - (1f - k) * (1f - k);
                pop = Mathf.LerpUnclamped(PopScale, 1f, k);
                flash = new Color(1f, 1f, 1f, (1f - k) * (Prefs.ReduceMotion ? 0.3f : _flashBody ? 1f : 0.85f));
            }
            _flash.color = flash;

            if (_spawnT < 1f) _spawnT = Mathf.Min(1f, _spawnT + Time.unscaledDeltaTime / 0.35f);
            float grow = Easing.Eval(Ease.OutBack, _spawnT);

            float d = VisualDiameter * pop * grow;
            _vis.localScale = new Vector3(d * sx, d * sy, 1f);
        }

        public void ClearTrail() => _trail.Clear();
    }
}
