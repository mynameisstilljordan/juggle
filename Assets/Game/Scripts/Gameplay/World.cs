using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Juggle
{
    /// <summary>
    /// Camera, walls, and the two live theme colours everything else is drawn in:
    /// <see cref="Bg"/> (the background) and <see cref="Fg"/> (balls, text, buttons).
    /// Changing theme tweens both, so the whole game recolours smoothly.
    /// </summary>
    public sealed class World : MonoBehaviour
    {
        public static World I { get; private set; }

        /// <summary>Same framing as the original game (orthographic size 5).</summary>
        public const float ViewHeight = 10f;

        public Camera Cam { get; private set; }
        public float Left { get; private set; }
        public float Right { get; private set; }
        public float Top { get; private set; }
        public float Bottom { get; private set; }
        public float Width => Right - Left;

        /// <summary>Current background colour (animated).</summary>
        public static Color Bg { get; private set; } = Color.white;
        /// <summary>Current ball/ink colour (animated).</summary>
        public static Color Fg { get; private set; } = Color.black;
        /// <summary>Bumped whenever Bg/Fg change, so tinted things know to refresh.</summary>
        public static int ColorVersion { get; private set; }

        /// <summary>Raised when a ball hits a wall: (contact point, impact speed).</summary>
        public static event Action<Vector2, float> WallHit;

        public PhysicsMaterial2D BallMaterial { get; private set; }

        /// <summary>Flips ball and background colours under whatever it draws.</summary>
        public Material Negate { get; private set; }
        public const int BallLayer = 8;
        static readonly int SumPos = Shader.PropertyToID("_JuggleSumPos"), SumNeg = Shader.PropertyToID("_JuggleSumNeg");

        EdgeCollider2D _walls;
        SpriteRenderer _flash;
        readonly List<(Transform t, SpriteRenderer r, float speed, float phase, float alpha)> _motes = new List<(Transform, SpriteRenderer, float, float, float)>();
        Color _flashColor;
        float _flashAlpha;
        int _lastW, _lastH;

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
            Cam.nearClipPlane = 0.1f;
            Cam.farClipPlane = 50f;
            camGo.AddComponent<AudioListener>();

            // The original ball material.
            BallMaterial = new PhysicsMaterial2D("ball") { bounciness = 0.5f, friction = 0f };

            // Balls pass through each other, like the original: it feels like juggling.
            Physics2D.IgnoreLayerCollision(BallLayer, BallLayer, true);
            Negate = new Material(Resources.Load<Shader>("Shaders/JuggleNegate"));

            // Soft motes drifting upward, like the original menu's particles.
            for (int i = 0; i < 16; i++)
            {
                var r = MakeSprite("Mote", Art.Circle, -50);
                r.transform.localScale = Vector3.one * Random.Range(0.08f, 0.5f);
                r.transform.position = new Vector3(Random.Range(-3f, 3f), Random.Range(-6f, 6f), 5f);
                _motes.Add((r.transform, r, Random.Range(0.15f, 0.5f), Random.value * 10f, Random.Range(0.06f, 0.18f)));
            }

            _flash = MakeSprite("Flash", Art.Square, 200);
            _flash.color = Color.clear;

            var wallsGo = new GameObject("Walls");
            wallsGo.transform.SetParent(transform);
            _walls = wallsGo.AddComponent<EdgeCollider2D>();
            _walls.sharedMaterial = BallMaterial;
            wallsGo.AddComponent<WallSounds>();

            Layout();
            SetTheme(Themes.Current, 0f);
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

            Vector2 size = _flash.sprite.bounds.size;
            _flash.transform.localScale = new Vector3((halfW * 2f + 2f) / size.x, (ViewHeight + 2f) / size.y, 1f);
            _flash.transform.position = new Vector3(0, 0, 1f);

            // Sides and ceiling at the screen edges; the bottom is open.
            _walls.points = new[] { new Vector2(Left, Bottom - 20f), new Vector2(Left, Top), new Vector2(Right, Top), new Vector2(Right, Bottom - 20f) };
        }

        // ---------------------------------------------------------------- colours

        /// <summary>Recolours everything over <paramref name="seconds"/> (0 = instantly).</summary>
        public void SetColors(Color bg, Color fg, float seconds = 0.45f)
        {
            Tween.Kill((this, 1));
            if (Prefs.HighContrast) Themes.MakeReadable(ref bg, ref fg);
            if (seconds <= 0f) { Apply(bg, fg); return; }
            Color fromBg = Bg, fromFg = Fg;
            Tween.Run((this, 1), this, seconds, k => Apply(Color.Lerp(fromBg, bg, k), Color.Lerp(fromFg, fg, k)), Ease.OutCubic);
        }

        /// <summary>Recolours to a theme (honours "invert colours").</summary>
        public void SetTheme(int theme, float seconds = 0.45f) => SetColors(Themes.Primary(theme), Themes.Secondary(theme), seconds);

        void Apply(Color bg, Color fg)
        {
            Bg = bg;
            Fg = fg;
            ColorVersion++;
            Cam.backgroundColor = bg;

            // For the negate shader: bg + fg - 1, split by sign.
            Vector4 sum = (Vector4)bg + (Vector4)fg - Vector4.one;
            Shader.SetGlobalVector(SumPos, Vector4.Max(sum, Vector4.zero));
            Shader.SetGlobalVector(SumNeg, Vector4.Max(-sum, Vector4.zero));
        }

        // ---------------------------------------------------------------- effects

        public void Flash(Color color, float alpha = 0.5f)
        {
            if (Prefs.ReduceMotion) return;
            _flashColor = color;
            _flashAlpha = alpha;
        }

        void Update()
        {
            if (Screen.width != _lastW || Screen.height != _lastH) Layout();
            float dt = Time.unscaledDeltaTime;

            float drift = Prefs.ReduceMotion ? 0f : dt;
            foreach (var m in _motes)
            {
                var p = m.t.position;
                p.y += m.speed * drift;
                p.x += Mathf.Sin(Time.unscaledTime * 0.4f + m.phase) * drift * 0.15f;
                if (p.y > Top + 0.6f) { p.y = Bottom - 0.6f; p.x = Random.Range(Left, Right); }
                m.t.position = p;
                m.r.color = new Color(Fg.r, Fg.g, Fg.b, m.alpha);
            }

            if (_flashAlpha > 0f)
            {
                _flashAlpha = Mathf.MoveTowards(_flashAlpha, 0f, dt * 3f);
                _flash.color = new Color(_flashColor.r, _flashColor.g, _flashColor.b, _flashAlpha);
            }
        }

        public Vector2 ScreenToWorld(Vector2 screen) => Cam.ScreenToWorldPoint(screen);

        sealed class WallSounds : MonoBehaviour
        {
            void OnCollisionEnter2D(Collision2D c)
            {
                float impact = c.relativeVelocity.magnitude;
                if (impact < 0.6f) return;
                WallHit?.Invoke(c.GetContact(0).point, impact);
            }
        }
    }
}
