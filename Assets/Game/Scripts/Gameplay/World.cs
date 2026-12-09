using System.Collections.Generic;
using UnityEngine;

namespace Juggle
{
    /// <summary>
    /// Camera, play-area walls, and the living background: a theme gradient, slowly
    /// drifting bokeh circles, a red "danger" glow at the bottom, and a rainbow wash in Fever.
    /// </summary>
    public sealed class World : MonoBehaviour
    {
        public static World I { get; private set; }

        public const float ViewHeight = 20f;           // world units, top to bottom
        public Camera Cam { get; private set; }
        public float Left { get; private set; }
        public float Right { get; private set; }
        public float Top { get; private set; }
        public float Bottom { get; private set; }
        public float Width => Right - Left;

        SpriteRenderer _bg, _wash, _danger, _flash;
        readonly List<(Transform t, SpriteRenderer r, Vector2 v, float phase)> _bokeh = new List<(Transform, SpriteRenderer, Vector2, float)>();
        EdgeCollider2D _walls, _trampoline;
        SpriteRenderer _trampolineGlow;
        Theme _theme;
        float _danger01, _washAlpha, _flashAlpha;
        Color _flashColor;
        int _lastW, _lastH;

        public PhysicsMaterial2D BallMaterial { get; private set; }

        public static World Create()
        {
            var go = new GameObject("World");
            I = go.AddComponent<World>();
            I.Build();
            return I;
        }

        void Build()
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            Cam = camGo.AddComponent<Camera>();
            Cam.orthographic = true;
            Cam.orthographicSize = ViewHeight / 2f;
            Cam.transform.position = new Vector3(0, 0, -10);
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = Color.black;
            Cam.nearClipPlane = 0.1f;
            Cam.farClipPlane = 50f;
            camGo.AddComponent<AudioListener>();

            BallMaterial = new PhysicsMaterial2D("ball") { bounciness = 0.55f, friction = 0f };

            _bg = MakeSprite("Background", Art.Square, -100);
            _wash = MakeSprite("FeverWash", Art.Square, -99);
            _wash.color = Color.clear;

            for (int i = 0; i < 14; i++)
            {
                var r = MakeSprite("Bokeh", Art.Circle, -98);
                float s = Random.Range(0.6f, 3.2f);
                r.transform.localScale = Vector3.one * s;
                r.transform.position = new Vector3(Random.Range(-5f, 5f), Random.Range(-10f, 10f), 5f);
                _bokeh.Add((r.transform, r, new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(0.12f, 0.45f)), Random.value * 10f));
            }

            _danger = MakeSprite("Danger", Art.FadeUp, 40);
            _danger.transform.localEulerAngles = new Vector3(0, 0, 180);  // glow rises from the bottom
            _danger.color = new Color(1f, 0.1f, 0.15f, 0f);

            _flash = MakeSprite("Flash", Art.Square, 200);
            _flash.color = Color.clear;

            var wallsGo = new GameObject("Walls");
            wallsGo.transform.SetParent(transform);
            _walls = wallsGo.AddComponent<EdgeCollider2D>();
            _walls.sharedMaterial = new PhysicsMaterial2D("wall") { bounciness = 0.6f, friction = 0f };

            var trampGo = new GameObject("Trampoline");
            trampGo.transform.SetParent(transform);
            _trampoline = trampGo.AddComponent<EdgeCollider2D>();
            _trampoline.sharedMaterial = new PhysicsMaterial2D("tramp") { bounciness = 1.05f, friction = 0f };
            _trampoline.enabled = false;
            _trampolineGlow = MakeSprite("TrampolineGlow", Art.Pill, 30);
            _trampolineGlow.drawMode = SpriteDrawMode.Sliced;
            _trampolineGlow.color = new Color(0.4f, 1f, 1f, 0f);

            Layout();
            SetTheme(Catalog.GetTheme(Save.Data.theme));
        }

        SpriteRenderer MakeSprite(string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            return r;
        }

        void Layout()
        {
            _lastW = Screen.width; _lastH = Screen.height;
            float halfH = ViewHeight / 2f;
            float halfW = halfH * Cam.aspect;
            Left = -halfW; Right = halfW; Top = halfH; Bottom = -halfH;

            Stretch(_bg.transform, _bg.sprite, halfW * 2f + 2f, ViewHeight + 2f, 0f);
            Stretch(_wash.transform, _wash.sprite, halfW * 2f + 2f, ViewHeight + 2f, 0f);
            Stretch(_flash.transform, _flash.sprite, halfW * 2f + 2f, ViewHeight + 2f, 0f);
            Stretch(_danger.transform, _danger.sprite, halfW * 2f + 2f, 7f, Bottom + 3.5f);

            float ceiling = Top + 1.6f;
            _walls.points = new[] { new Vector2(Left, Bottom - 30f), new Vector2(Left, ceiling), new Vector2(Right, ceiling), new Vector2(Right, Bottom - 30f) };
            _trampoline.points = new[] { new Vector2(Left, Bottom + 0.2f), new Vector2(Right, Bottom + 0.2f) };
            _trampolineGlow.size = new Vector2((Right - Left) * 100f, 40f);
            _trampolineGlow.transform.localScale = Vector3.one * 0.01f;
            _trampolineGlow.transform.position = new Vector3(0, Bottom + 0.2f, 0);
        }

        static void Stretch(Transform t, Sprite s, float w, float h, float y)
        {
            Vector2 size = s.bounds.size;
            t.localScale = new Vector3(w / size.x, h / size.y, 1f);
            t.position = new Vector3(0, y, 1f);
        }

        public void SetTheme(Theme theme)
        {
            _theme = theme;
            _bg.sprite = Art.Gradient(theme.Bottom, theme.Top);
            Stretch(_bg.transform, _bg.sprite, Width + 2f, ViewHeight + 2f, 0f);
            foreach (var b in _bokeh) b.r.color = new Color(1f, 1f, 1f, 0.06f);
        }

        public Theme Theme => _theme;

        // ---------------------------------------------------------------- effects API

        /// <summary>0..1 red glow from the bottom of the screen.</summary>
        public void SetDanger(float amount) => _danger01 = Mathf.Clamp01(amount);

        public void SetFever(bool on) { _washAlpha = on ? 0.5f : 0f; _fever = on; }

        bool _fever;
        float _feverK;

        public void Flash(Color color, float alpha = 0.6f)
        {
            _flashColor = color;
            _flashAlpha = alpha;
        }

        public void SetTrampoline(bool on)
        {
            _trampoline.enabled = on;
            Tween.Run((_trampolineGlow, 9), _trampolineGlow, 0.3f, k =>
            {
                var c = _trampolineGlow.color;
                c.a = on ? k : 1f - k;
                _trampolineGlow.color = c;
            });
        }

        void Update()
        {
            if (Screen.width != _lastW || Screen.height != _lastH) Layout();
            float dt = Time.unscaledDeltaTime;

            _feverK = Mathf.MoveTowards(_feverK, _fever ? 1f : 0f, dt * 2f);
            float speed = 1f + _feverK * 6f;
            for (int i = 0; i < _bokeh.Count; i++)
            {
                var b = _bokeh[i];
                var p = b.t.position + (Vector3)(b.v * dt * speed);
                b.r.color = new Color(1f, 1f, 1f, 0.06f + _feverK * 0.12f);
                p.x += Mathf.Sin(Time.unscaledTime * 0.3f + b.phase) * dt * 0.2f;
                if (p.y > Top + 3f) { p.y = Bottom - 3f; p.x = Random.Range(Left, Right); }
                b.t.position = p;
            }

            var dc = _danger.color;
            dc.a = Mathf.MoveTowards(dc.a, _danger01 * 0.55f, dt * 3f);
            _danger.color = dc;

            Color wash = Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 0.35f, 1f), 0.95f, 1f);
            wash.a = Mathf.MoveTowards(_wash.color.a, _washAlpha, dt * 1.5f);
            _wash.color = wash;

            if (_flashAlpha > 0f)
            {
                _flashAlpha = Mathf.MoveTowards(_flashAlpha, 0f, dt * 3.5f);
                _flash.color = new Color(_flashColor.r, _flashColor.g, _flashColor.b, _flashAlpha);
            }

            if (_trampoline.enabled)
            {
                var c = _trampolineGlow.color;
                c.a = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 10f);
                _trampolineGlow.color = c;
            }
        }

        public Vector2 ScreenToWorld(Vector2 screen) => Cam.ScreenToWorldPoint(screen);
    }
}
