using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Juggle
{
    /// <summary>
    /// Pooled effects, all flat and drawn in the theme colours: dot bursts,
    /// expanding rings and floating text.
    /// </summary>
    public sealed class Fx : MonoBehaviour
    {
        static Fx _i;

        struct Particle
        {
            public Transform T; public SpriteRenderer R;
            public Vector2 Vel; public float Life, MaxLife, Size, Gravity, Drag;
            public Color Color;
        }

        sealed class FloatText
        {
            public TextMeshPro Text; public float Life, MaxLife; public Vector3 Vel; public float Alpha;
        }

        readonly List<Particle> _live = new List<Particle>(256);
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

        void Spawn(Vector2 pos, Vector2 vel, float size, Color color, float life, float gravity, float drag, int order = 5)
        {
            if (_live.Count > 300) return;
            var r = Get(Art.Circle, order);
            r.color = color;
            r.transform.position = new Vector3(pos.x, pos.y, 0);
            r.transform.localScale = Vector3.one * size;
            _live.Add(new Particle { T = r.transform, R = r, Vel = vel, Life = life, MaxLife = life, Size = size, Gravity = gravity, Drag = drag, Color = color });
        }

        /// <summary>Dots flying out in every direction.</summary>
        public static void Burst(Vector2 pos, Color color, int count = 8, float speed = 3.5f, float size = 0.12f)
        {
            if (_i == null) return;
            for (int n = 0; n < count; n++)
            {
                float a = (n + Random.value * 0.6f) / count * Mathf.PI * 2f;
                float s = speed * Random.Range(0.55f, 1f);
                _i.Spawn(pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s, size * Random.Range(0.6f, 1.2f), color, Random.Range(0.3f, 0.5f), -4f, 4f);
            }
        }

        /// <summary>A small fan of dots spraying away from a surface along <paramref name="normal"/>.</summary>
        public static void Puff(Vector2 pos, Vector2 normal, Color color, int count = 5)
        {
            if (_i == null) return;
            float baseA = Mathf.Atan2(normal.y, normal.x);
            for (int n = 0; n < count; n++)
            {
                float a = baseA + Random.Range(-1.1f, 1.1f);
                _i.Spawn(pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(1f, 2.6f), Random.Range(0.05f, 0.11f), color, Random.Range(0.2f, 0.35f), 0f, 5f);
            }
        }

        public static void Ring(Vector2 pos, Color color, float fromSize, float toSize, float life = 0.35f)
        {
            if (_i == null) return;
            var r = _i.Get(Art.ThinRing, 4);
            r.color = color;
            r.transform.position = pos;
            r.transform.localScale = Vector3.one * fromSize;
            Tween.Run(null, r, life, k =>
            {
                r.transform.localScale = Vector3.one * Mathf.Lerp(fromSize, toSize, k);
                var c = color; c.a *= 1f - k; r.color = c;
            }, Ease.OutCubic, 0f, () => _i.Recycle(r), false);
        }

        /// <summary>Flat text that pops in, drifts up and fades. Size 1 is about half a ball tall.</summary>
        public static void Text(Vector2 pos, string text, Color color, float size = 1f, float life = 0.8f, float rise = 1.2f)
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
                t.sortingOrder = 30;
            }
            t.text = text;
            t.fontSize = 4f * size;
            t.color = color;
            if (World.I != null)
            {
                float half = t.GetPreferredValues(text).x * 0.5f + 0.15f;
                float lo = World.I.Left + half, hi = World.I.Right - half;
                pos.x = lo < hi ? Mathf.Clamp(pos.x, lo, hi) : 0f;
            }
            t.transform.position = new Vector3(pos.x, pos.y, -1f);
            t.transform.localScale = Vector3.zero;
            _i._texts.Add(new FloatText { Text = t, Life = life, MaxLife = life, Vel = new Vector3(0f, rise, 0f), Alpha = color.a });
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
                if (p.Life <= 0f) { Recycle(p.R); _live.RemoveAt(n); continue; }
                p.Vel.y += p.Gravity * dt;
                p.Vel *= 1f / (1f + p.Drag * dt);
                p.T.position += (Vector3)(p.Vel * dt);
                float k = p.Life / p.MaxLife;
                p.T.localScale = Vector3.one * p.Size * Mathf.Lerp(0.15f, 1f, k);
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
                float pop = age < 0.14f ? Easing.Eval(Ease.OutBack, age / 0.14f) : 1f;
                f.Text.transform.localScale = Vector3.one * pop;
                f.Text.transform.position += f.Vel * udt;
                f.Vel *= 1f - udt * 3f;
                var c = f.Text.color;
                c.a = f.Alpha * Mathf.Clamp01(f.Life / (f.MaxLife * 0.4f));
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
