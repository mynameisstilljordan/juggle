using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Juggle
{
    /// <summary>
    /// Pooled visual effects: particle bursts, shockwave rings, confetti and
    /// floating text. Particles are plain sprites with simple physics.
    /// </summary>
    public sealed class Fx : MonoBehaviour
    {
        static Fx _i;

        struct Particle
        {
            public Transform T; public SpriteRenderer R;
            public Vector2 Vel; public float Life, MaxLife, Size, Gravity, Drag, Spin, Shrink;
            public Color Color; public bool Fade;
        }

        sealed class FloatText
        {
            public TextMeshPro Text; public float Life, MaxLife; public Vector3 Vel; public float Scale;
        }

        readonly List<Particle> _live = new List<Particle>(512);
        readonly Stack<SpriteRenderer> _pool = new Stack<SpriteRenderer>();
        readonly List<FloatText> _texts = new List<FloatText>();
        readonly Stack<TextMeshPro> _textPool = new Stack<TextMeshPro>();
        TMP_FontAsset _font;

        public static void Init(TMP_FontAsset font)
        {
            if (_i != null) return;
            var go = new GameObject("Fx");
            _i = go.AddComponent<Fx>();
            _i._font = font;
        }

        SpriteRenderer Get(Sprite sprite, int order)
        {
            SpriteRenderer r;
            if (_pool.Count > 0) { r = _pool.Pop(); r.gameObject.SetActive(true); }
            else
            {
                var go = new GameObject("p");
                go.transform.SetParent(transform);
                r = go.AddComponent<SpriteRenderer>();
            }
            r.sprite = sprite;
            r.sortingOrder = order;
            return r;
        }

        void Spawn(Sprite sprite, Vector2 pos, Vector2 vel, float size, Color color, float life, float gravity = 0f,
            float drag = 0f, float spin = 0f, bool shrink = true, int order = 25, bool fade = true)
        {
            if (_live.Count > 700) return;
            var r = Get(sprite, order);
            r.color = color;
            r.transform.position = new Vector3(pos.x, pos.y, 0);
            r.transform.localScale = Vector3.one * size;
            r.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            _live.Add(new Particle { T = r.transform, R = r, Vel = vel, Life = life, MaxLife = life, Size = size, Gravity = gravity, Drag = drag, Spin = spin, Shrink = shrink ? 1f : 0f, Color = color, Fade = fade });
        }

        // ---------------------------------------------------------------- effects

        /// <summary>Burst of dots flying out from a juggle.</summary>
        public static void Burst(Vector2 pos, Color color, int count = 10, float speed = 6f, float size = 0.22f)
        {
            if (_i == null) return;
            for (int n = 0; n < count; n++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                float s = speed * Random.Range(0.4f, 1f);
                _i.Spawn(Art.Circle, pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s, size * Random.Range(0.6f, 1.3f), color, Random.Range(0.3f, 0.55f), -12f, 3f);
            }
        }

        /// <summary>Downward spray from under a juggled ball: sells the kick.</summary>
        public static void KickDust(Vector2 pos, Color color)
        {
            if (_i == null) return;
            for (int n = 0; n < 7; n++)
            {
                float a = Random.Range(-160f, -20f) * Mathf.Deg2Rad;
                _i.Spawn(Art.Circle, pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(3f, 7f), Random.Range(0.12f, 0.25f), color, Random.Range(0.25f, 0.4f), -6f, 5f);
            }
        }

        public static void Ring(Vector2 pos, Color color, float fromSize, float toSize, float life = 0.35f, int order = 24)
        {
            if (_i == null) return;
            var r = _i.Get(Art.ThinRing, order);
            r.color = color;
            r.transform.position = pos;
            r.transform.localScale = Vector3.one * fromSize;
            Tween.Run(null, r, life, k =>
            {
                r.transform.localScale = Vector3.one * Mathf.Lerp(fromSize, toSize, k);
                var c = color; c.a *= 1f - k; r.color = c;
            }, Ease.OutCubic, 0f, () => _i.Recycle(r), false);
        }

        public static void Sparkles(Vector2 pos, Color color, int count = 6, float radius = 0.8f)
        {
            if (_i == null) return;
            for (int n = 0; n < count; n++)
            {
                Vector2 p = pos + Random.insideUnitCircle * radius;
                _i.Spawn(Art.Spark, p, Random.insideUnitCircle * 1.5f + Vector2.up, Random.Range(0.25f, 0.5f), color, Random.Range(0.4f, 0.8f), 0f, 1f, Random.Range(-200f, 200f));
            }
        }

        public static void Confetti(Vector2 pos, int count = 60, float speed = 14f)
        {
            if (_i == null) return;
            for (int n = 0; n < count; n++)
            {
                float a = Random.Range(40f, 140f) * Mathf.Deg2Rad;
                Color c = Color.HSVToRGB(Random.value, 0.75f, 1f);
                _i.Spawn(Art.Square, pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed * Random.Range(0.5f, 1.1f), Random.Range(0.18f, 0.32f), c,
                    Random.Range(1.4f, 2.4f), -14f, 1.2f, Random.Range(-720f, 720f), false, 60);
            }
        }

        /// <summary>Big explosion: debris, smoke and a fireball.</summary>
        public static void Explosion(Vector2 pos)
        {
            if (_i == null) return;
            Ring(pos, new Color(1f, 0.9f, 0.6f, 1f), 0.5f, 9f, 0.45f);
            Ring(pos, new Color(1f, 0.4f, 0.2f, 0.8f), 0.5f, 6f, 0.6f);
            for (int n = 0; n < 30; n++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                Color c = Color.Lerp(new Color(1f, 0.85f, 0.3f), new Color(1f, 0.25f, 0.1f), Random.value);
                _i.Spawn(Art.Circle, pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(4f, 16f), Random.Range(0.25f, 0.7f), c, Random.Range(0.4f, 0.9f), -8f, 2.5f);
            }
            for (int n = 0; n < 12; n++)
                _i.Spawn(Art.Glow, pos + Random.insideUnitCircle, Random.insideUnitCircle * 2f + Vector2.up * 1.5f, Random.Range(2f, 4f), new Color(0.2f, 0.2f, 0.25f, 0.5f), Random.Range(0.8f, 1.4f), 0f, 1f);
        }

        /// <summary>Text that pops in, drifts up and fades. Size is in world units.</summary>
        Material _textMat;

        /// <summary>One shared material: dark outline plus a drop shadow, readable on any theme.</summary>
        Material TextMaterial()
        {
            if (_textMat != null) return _textMat;
            _textMat = new Material(_font.material) { name = "FloatText" };
            _textMat.EnableKeyword("OUTLINE_ON");
            _textMat.SetFloat("_OutlineWidth", 0.24f);
            _textMat.SetColor("_OutlineColor", new Color(0.12f, 0.06f, 0.18f, 0.85f));
            _textMat.SetFloat("_FaceDilate", 0.2f);
            _textMat.EnableKeyword("UNDERLAY_ON");
            _textMat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.35f));
            _textMat.SetFloat("_UnderlayOffsetY", -0.8f);
            _textMat.SetFloat("_UnderlayDilate", 0.3f);
            _textMat.SetFloat("_UnderlaySoftness", 0.2f);
            return _textMat;
        }

        public static void Text(Vector2 pos, string text, Color color, float size = 1f, float life = 0.8f, float rise = 2.2f)
        {
            if (_i == null) return;
            TextMeshPro t;
            if (_i._textPool.Count > 0) { t = _i._textPool.Pop(); t.gameObject.SetActive(true); }
            else
            {
                var go = new GameObject("ftext");
                go.transform.SetParent(_i.transform);
                t = go.AddComponent<TextMeshPro>();
                t.font = _i._font;
                t.alignment = TextAlignmentOptions.Center;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.sortingOrder = 80;
                t.fontSharedMaterial = _i.TextMaterial();
            }
            t.text = text;
            t.fontSize = 8f * size;
            t.color = color;
            // Keep the whole word on screen.
            if (World.I != null)
            {
                float half = t.GetPreferredValues(text).x * 0.5f + 0.3f;
                float lo = World.I.Left + half, hi = World.I.Right - half;
                pos.x = lo < hi ? Mathf.Clamp(pos.x, lo, hi) : (World.I.Left + World.I.Right) * 0.5f;
            }
            t.transform.position = new Vector3(pos.x, pos.y, -1f);
            t.transform.localScale = Vector3.zero;
            t.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(-8f, 8f));
            _i._texts.Add(new FloatText { Text = t, Life = life, MaxLife = life, Vel = new Vector3(Random.Range(-0.4f, 0.4f), rise, 0), Scale = 1f });
        }

        void Recycle(SpriteRenderer r)
        {
            if (r == null) return;
            r.gameObject.SetActive(false);
            _pool.Push(r);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int n = _live.Count - 1; n >= 0; n--)
            {
                var p = _live[n];
                p.Life -= dt;
                if (p.Life <= 0f)
                {
                    Recycle(p.R);
                    _live.RemoveAt(n);
                    continue;
                }
                p.Vel.y += p.Gravity * dt;
                p.Vel *= 1f / (1f + p.Drag * dt);
                p.T.position += (Vector3)(p.Vel * dt);
                if (p.Spin != 0f) p.T.Rotate(0, 0, p.Spin * dt);
                float k = p.Life / p.MaxLife;
                if (p.Shrink > 0f) p.T.localScale = Vector3.one * p.Size * Mathf.Lerp(0.2f, 1f, k);
                if (p.Fade) { var c = p.Color; c.a *= Mathf.Clamp01(k * 2f); p.R.color = c; }
                _live[n] = p;
            }

            float udt = Time.unscaledDeltaTime;
            for (int n = _texts.Count - 1; n >= 0; n--)
            {
                var f = _texts[n];
                f.Life -= udt;
                if (f.Life <= 0f)
                {
                    f.Text.gameObject.SetActive(false);
                    _textPool.Push(f.Text);
                    _texts.RemoveAt(n);
                    continue;
                }
                float age = f.MaxLife - f.Life;
                float pop = age < 0.12f ? Easing.Eval(Ease.OutBack, age / 0.12f) * 1.25f : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((age - 0.12f) / 0.1f));
                f.Text.transform.localScale = Vector3.one * pop;
                f.Text.transform.position += f.Vel * udt;
                f.Vel *= 1f - udt * 2.5f;
                var c = f.Text.color;
                c.a = Mathf.Clamp01(f.Life / (f.MaxLife * 0.4f));
                f.Text.color = c;
            }
        }

        public static void Clear()
        {
            if (_i == null) return;
            foreach (var p in _i._live) _i.Recycle(p.R);
            _i._live.Clear();
            foreach (var f in _i._texts) { f.Text.gameObject.SetActive(false); _i._textPool.Push(f.Text); }
            _i._texts.Clear();
        }
    }
}
