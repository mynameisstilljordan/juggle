using UnityEngine;

namespace Juggle
{
    public enum BallKind { Normal, Heavy, Tiny, Golden, Bomb, Splitter }

    /// <summary>
    /// A juggling ball with a face. Physics on the root; visuals on children so the
    /// body can squash and spin while the face stays upright and expressive.
    /// </summary>
    public sealed class Ball : MonoBehaviour
    {
        public BallKind Kind { get; private set; }
        public float Radius { get; private set; }
        public Rigidbody2D Body { get; private set; }
        public Color MainColor { get; private set; }
        public int Taps { get; set; }
        public bool Dead { get; private set; }
        public float Age { get; private set; }
        public float Grace { get; set; }            // seconds it can't be lost (spawn / revive)

        /// <summary>True for balls whose loss ends the run.</summary>
        public bool Vital => Kind != BallKind.Bomb && Kind != BallKind.Golden;

        Transform _squashT, _spinT, _faceT, _eyeLT, _eyeRT, _pupLT, _pupRT, _mouthT;
        SpriteRenderer _bodyR, _glowR, _eyeL, _eyeR, _pupL, _pupR, _mouth, _fuse, _indicator;
        TrailRenderer _trail;
        TrailStyle _trailStyle;
        float _squash, _squashVel, _blinkTimer, _blinkT, _happyT, _spin;
        int _order;
        static int _orderCounter;
        static Material _trailMat;

        // ---------------------------------------------------------------- creation

        public static float RadiusOf(BallKind k)
        {
            switch (k)
            {
                case BallKind.Heavy: return 1.0f;
                case BallKind.Tiny: return 0.55f;
                case BallKind.Golden: return 0.72f;
                case BallKind.Bomb: return 0.78f;
                case BallKind.Splitter: return 0.92f;
                default: return 0.82f;
            }
        }

        public static float GravityOf(BallKind k)
        {
            switch (k)
            {
                case BallKind.Heavy: return 1.45f;
                case BallKind.Tiny: return 0.85f;
                case BallKind.Golden: return 0.8f;
                case BallKind.Bomb: return 0.55f;
                default: return 1f;
            }
        }

        public static Ball Spawn(BallKind kind, Vector2 pos, Vector2 vel, float gravity, Transform parent)
        {
            var go = new GameObject(kind + " Ball");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var b = go.AddComponent<Ball>();
            b.Build(kind, gravity);
            b.Body.linearVelocity = vel;
            return b;
        }

        void Build(BallKind kind, float gravity)
        {
            Kind = kind;
            Radius = RadiusOf(kind);
            _order = 10 + (_orderCounter++ % 40) * 6;
            float d = Radius * 2f;

            Body = gameObject.AddComponent<Rigidbody2D>();
            Body.gravityScale = gravity * GravityOf(kind);
            Body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            Body.freezeRotation = true;
            Body.linearDamping = 0.05f;
            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = Radius;
            col.sharedMaterial = World.I.BallMaterial;

            // Hierarchy: root > squash > (spin > body) + face
            _squashT = Child("squash", transform);
            _squashT.localScale = Vector3.one * d;
            _spinT = Child("spin", _squashT);

            Sprite skin;
            var playerSkin = Catalog.GetBall(Save.Data.ball);
            switch (kind)
            {
                case BallKind.Heavy: skin = Art.Ball(BallPattern.Ring, new Color(0.29f, 0.31f, 0.41f), new Color(0.6f, 0.62f, 0.7f)); MainColor = new Color(0.45f, 0.47f, 0.58f); break;
                case BallKind.Golden: skin = Art.Ball(BallPattern.Ring, new Color(1f, 0.79f, 0.24f), new Color(1f, 0.95f, 0.66f)); MainColor = new Color(1f, 0.82f, 0.25f); break;
                case BallKind.Bomb: skin = Art.Ball(BallPattern.Solid, new Color(0.17f, 0.18f, 0.26f), Color.black); MainColor = new Color(1f, 0.3f, 0.25f); break;
                case BallKind.Splitter: skin = Art.Ball(BallPattern.Checker, new Color(0.61f, 0.36f, 0.9f), new Color(0.78f, 0.49f, 1f)); MainColor = new Color(0.7f, 0.45f, 1f); break;
                default: skin = playerSkin.Sprite; MainColor = playerSkin.Body; break;
            }

            if (kind == BallKind.Golden || kind == BallKind.Bomb)
            {
                _glowR = Sprite("glow", _squashT, Art.Glow, _order - 2);
                _glowR.transform.localScale = Vector3.one * 2.4f;
                _glowR.color = kind == BallKind.Golden ? new Color(1f, 0.85f, 0.3f, 0.5f) : new Color(1f, 0.2f, 0.15f, 0.4f);
            }

            _bodyR = Sprite("body", _spinT, skin, _order);

            // Face
            _faceT = Child("face", _squashT);
            _eyeLT = Child("eyeL", _faceT); _eyeLT.localPosition = new Vector3(-0.18f, 0.08f, 0);
            _eyeRT = Child("eyeR", _faceT); _eyeRT.localPosition = new Vector3(0.18f, 0.08f, 0);
            _eyeL = Sprite("w", _eyeLT, Art.EyeWhite, _order + 1);
            _eyeR = Sprite("w", _eyeRT, Art.EyeWhite, _order + 1);
            _eyeLT.localScale = _eyeRT.localScale = Vector3.one * 0.26f;
            _pupL = Sprite("p", _eyeLT, Art.Circle, _order + 2);
            _pupR = Sprite("p", _eyeRT, Art.Circle, _order + 2);
            _pupLT = _pupL.transform; _pupRT = _pupR.transform;
            _pupLT.localScale = _pupRT.localScale = Vector3.one * 0.52f;
            _pupL.color = _pupR.color = new Color(0.1f, 0.1f, 0.14f);
            _mouth = Sprite("mouth", _faceT, Art.EyeHappy, _order + 1);
            _mouthT = _mouth.transform;
            _mouthT.localPosition = new Vector3(0, -0.15f, 0);
            _mouthT.localScale = Vector3.one * 0.16f;
            _mouthT.localEulerAngles = new Vector3(0, 0, 180);
            _mouth.color = new Color(0.1f, 0.1f, 0.14f);

            if (kind == BallKind.Bomb)
            {
                _eyeLT.localEulerAngles = new Vector3(0, 0, -18);
                _eyeRT.localEulerAngles = new Vector3(0, 0, 18);
                _eyeLT.localScale = _eyeRT.localScale = new Vector3(0.26f, 0.18f, 1f);
                _fuse = Sprite("fuse", _squashT, Art.Spark, _order + 3);
                _fuse.transform.localPosition = new Vector3(0.12f, 0.55f, 0);
                _fuse.color = new Color(1f, 0.85f, 0.3f);
                _mouthT.localEulerAngles = Vector3.zero;   // frown
            }

            // Trail
            _trailStyle = kind == BallKind.Normal || kind == BallKind.Tiny ? Catalog.GetTrail(Save.Data.trail) : null;
            if (_trailStyle != null && _trailStyle.Width > 0f)
            {
                if (_trailMat == null) _trailMat = new Material(Shader.Find("Sprites/Default"));
                _trail = gameObject.AddComponent<TrailRenderer>();
                _trail.material = _trailMat;
                _trail.time = 0.22f;
                _trail.minVertexDistance = 0.08f;
                _trail.widthMultiplier = d * 0.75f * _trailStyle.Width;
                _trail.widthCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);
                _trail.sortingOrder = _order - 3;
                _trail.numCapVertices = 4;
                ApplyTrailColors(0f);
            }

            _indicator = Sprite("indicator", null, Art.Circle, 90);
            _indicator.transform.SetParent(transform.parent);
            _indicator.color = new Color(MainColor.r, MainColor.g, MainColor.b, 0.9f);
            _indicator.gameObject.SetActive(false);

            _blinkTimer = Random.Range(1.5f, 4f);
            _squashT.localScale = Vector3.zero;
            Tween.Run((_squashT, 0), this, 0.35f, k => { _popIn = k; }, Ease.OutBack);
            Grace = 0.8f;
        }

        float _popIn;

        static Transform Child(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static SpriteRenderer Sprite(string name, Transform parent, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            return r;
        }

        void ApplyTrailColors(float hueShift)
        {
            if (_trail == null) return;
            var g = new Gradient();
            if (_trailStyle.Rainbow)
            {
                g.SetKeys(
                    new[] { new GradientColorKey(Color.HSVToRGB(Mathf.Repeat(hueShift, 1f), 0.8f, 1f), 0f), new GradientColorKey(Color.HSVToRGB(Mathf.Repeat(hueShift + 0.33f, 1f), 0.8f, 1f), 0.5f), new GradientColorKey(Color.HSVToRGB(Mathf.Repeat(hueShift + 0.66f, 1f), 0.8f, 1f), 1f) },
                    new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            }
            else
            {
                g.SetKeys(new[] { new GradientColorKey(_trailStyle.A, 0f), new GradientColorKey(_trailStyle.B, 1f) },
                          new[] { new GradientAlphaKey(_trailStyle.A.a, 0f), new GradientAlphaKey(_trailStyle.B.a, 1f) });
            }
            _trail.colorGradient = g;
        }

        // ---------------------------------------------------------------- actions

        /// <summary>Juggle impulse plus the squash and the facial reaction.</summary>
        public void Kick(Vector2 velocity, bool perfect)
        {
            Body.linearVelocity = velocity;
            Taps++;
            _squashVel = -7f;
            _spin += velocity.x * -40f;
            if (perfect) _happyT = 0.55f;
        }

        public void Die()
        {
            if (Dead) return;
            Dead = true;
            _eyeL.sprite = _eyeR.sprite = Art.EyeX;
            _pupL.enabled = _pupR.enabled = false;
            _eyeL.color = _eyeR.color = new Color(0.1f, 0.1f, 0.14f);
            _mouth.sprite = Art.Circle;
            _mouthT.localScale = Vector3.one * 0.12f;
            if (_indicator != null) Destroy(_indicator.gameObject);
        }

        /// <summary>Brings a lost ball back for a revive.</summary>
        public void Revive(Vector2 pos, Vector2 vel)
        {
            Dead = false;
            transform.position = pos;
            Body.linearVelocity = vel;
            Grace = 2.5f;
            _eyeL.sprite = _eyeR.sprite = Art.EyeWhite;
            _eyeL.color = _eyeR.color = Color.white;
            _pupL.enabled = _pupR.enabled = true;
            _mouth.sprite = Art.EyeHappy;
            _mouthT.localScale = Vector3.one * 0.16f;
            _happyT = 1f;
            if (_trail != null) _trail.Clear();
        }

        public void Despawn(float delay = 0f)
        {
            if (_indicator != null) Destroy(_indicator.gameObject);
            Destroy(gameObject, delay);
        }

        void OnDestroy()
        {
            if (_indicator != null) Destroy(_indicator.gameObject);
        }

        void OnCollisionEnter2D(Collision2D c)
        {
            float impact = c.relativeVelocity.magnitude;
            if (impact < 2f) return;
            _squashVel = Mathf.Min(_squashVel, -Mathf.Min(impact * 0.35f, 6f));
            Vector2 p = c.GetContact(0).point;
            Fx.Burst(p, new Color(1, 1, 1, 0.7f), 4, impact * 0.3f, 0.12f);
            Sfx.Play(Snd.Tick, Random.Range(0.8f, 1.2f), Mathf.Clamp01(impact / 15f) * 0.6f);
        }

        // ---------------------------------------------------------------- animation

        void Update()
        {
            float dt = Time.deltaTime;
            Age += dt;
            if (Grace > 0f) Grace -= dt;

            // Squash spring
            // (unscaled, so the squash still plays out during hit-stop)
            float sdt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float acc = -420f * _squash - 16f * _squashVel;
            _squashVel += acc * sdt;
            _squash += _squashVel * sdt;
            _squash = Mathf.Clamp(_squash, -0.24f, 0.2f);

            Vector2 v = Body.linearVelocity;
            float stretch = Mathf.Clamp(Mathf.Abs(v.y) * 0.007f, 0f, 0.12f);
            float sy = 1f + stretch + _squash;
            float sx = 1f / Mathf.Max(0.7f, sy);
            float d = Radius * 2f * _popIn;
            _squashT.localScale = new Vector3(d * sx, d * sy, 1f);

            // Spin follows horizontal motion like a rolling ball
            _spin = Mathf.Lerp(_spin, -v.x * 25f, dt * 2f);
            _spinT.Rotate(0, 0, _spin * dt);

            if (Dead) return;

            // Eyes follow the direction of travel; scared when falling fast near the bottom.
            float low = Mathf.InverseLerp(World.I.Bottom + 6f, World.I.Bottom + 1f, transform.position.y);
            bool scared = Vital && v.y < -4f && low > 0.2f;
            Vector2 look = v.sqrMagnitude > 0.5f ? v.normalized : Vector2.zero;
            if (scared) look = Vector2.down;
            Vector3 pupil = new Vector3(look.x, look.y, 0) * 0.22f;
            _pupLT.localPosition = Vector3.Lerp(_pupLT.localPosition, pupil, dt * 14f);
            _pupRT.localPosition = _pupLT.localPosition;

            float eyeScale = scared ? 0.32f : 0.26f;
            _blinkTimer -= dt;
            if (_blinkTimer <= 0f) { _blinkT = 0.12f; _blinkTimer = Random.Range(2f, 5f); }
            float blink = 1f;
            if (_blinkT > 0f) { _blinkT -= dt; blink = 0.12f; }

            if (_happyT > 0f)
            {
                _happyT -= dt;
                _eyeL.sprite = _eyeR.sprite = Art.EyeHappy;
                _eyeL.color = _eyeR.color = new Color(0.1f, 0.1f, 0.14f);
                _pupL.enabled = _pupR.enabled = false;
                blink = 1f;
            }
            else
            {
                _eyeL.sprite = _eyeR.sprite = Art.EyeWhite;
                _eyeL.color = _eyeR.color = Color.white;
                _pupL.enabled = _pupR.enabled = true;
            }

            if (Kind != BallKind.Bomb)
            {
                _eyeLT.localScale = _eyeRT.localScale = new Vector3(eyeScale, eyeScale * blink, 1f);
                _mouth.sprite = scared ? Art.Circle : Art.EyeHappy;
                _mouthT.localScale = Vector3.one * (scared ? 0.11f + Mathf.Sin(Time.time * 30f) * 0.01f : 0.16f);
            }
            else
            {
                _eyeLT.localScale = _eyeRT.localScale = new Vector3(0.26f, 0.18f * blink, 1f);
            }

            // Kind-specific flair
            if (_glowR != null)
            {
                float pulse = Kind == BallKind.Bomb ? 0.35f + 0.25f * Mathf.Sin(Time.time * 12f) : 0.45f + 0.1f * Mathf.Sin(Time.time * 4f);
                var c = _glowR.color; c.a = pulse; _glowR.color = c;
            }
            if (_fuse != null)
            {
                _fuse.transform.localScale = Vector3.one * Random.Range(0.22f, 0.36f);
                _fuse.transform.Rotate(0, 0, 600f * dt);
            }
            if (Kind == BallKind.Golden && Random.value < dt * 4f)
                Fx.Sparkles(transform.position, new Color(1f, 0.95f, 0.6f), 1, Radius);

            if (_trailStyle != null && _trailStyle.Rainbow) ApplyTrailColors(Time.time * 0.6f);
        }

        void LateUpdate()
        {
            if (_indicator == null) return;
            // Off the top of the screen: show a marker at the edge so it isn't forgotten.
            float top = World.I.Top;
            bool above = transform.position.y - Radius > top;
            _indicator.gameObject.SetActive(above && !Dead);
            if (above)
            {
                float dist = transform.position.y - top;
                _indicator.transform.position = new Vector3(Mathf.Clamp(transform.position.x, World.I.Left + 0.5f, World.I.Right - 0.5f), top - 0.45f, 0);
                _indicator.transform.localScale = Vector3.one * Mathf.Lerp(0.7f, 0.35f, dist / 8f);
            }
        }
    }
}
