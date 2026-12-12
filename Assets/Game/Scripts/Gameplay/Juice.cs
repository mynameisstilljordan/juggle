using UnityEngine;

namespace Juggle
{
    /// <summary>
    /// Screen shake (trauma-based), hit-stop, slow motion and camera zoom punches.
    /// All timing runs on unscaled time so it keeps working while the game is frozen.
    /// </summary>
    public sealed class Juice : MonoBehaviour
    {
        static Juice _i;

        float _trauma, _freeze, _slowTarget = 1f, _slowTimer, _baseScale = 1f, _zoom;
        Vector3 _camHome;
        float _seed;

        public static float BaseTimeScale
        {
            get => _i != null ? _i._baseScale : 1f;
            set { if (_i != null) _i._baseScale = value; }
        }

        public static bool Paused { get; set; }

        public static void Init(Camera cam)
        {
            if (_i != null) return;
            _i = cam.gameObject.AddComponent<Juice>();
            _i._camHome = cam.transform.position;
            _i._seed = Random.value * 100f;
        }

        /// <summary>Adds shake. 0.2 is a nudge, 0.6 is a hit, 1 is an explosion.</summary>
        public static void Shake(float amount)
        {
            if (_i != null && !Prefs.ReduceMotion) _i._trauma = Mathf.Clamp01(_i._trauma + amount);
        }

        /// <summary>Freezes time for a few frames to sell an impact.</summary>
        public static void HitStop(float seconds)
        {
            if (_i != null) _i._freeze = Mathf.Max(_i._freeze, seconds);
        }

        /// <summary>Slows time to <paramref name="scale"/> for <paramref name="seconds"/> of real time.</summary>
        public static void SlowMo(float scale, float seconds)
        {
            if (_i == null) return;
            _i._slowTarget = scale;
            _i._slowTimer = seconds;
        }

        public static void ZoomPunch(float amount) { if (_i != null && !Prefs.ReduceMotion) _i._zoom = Mathf.Max(_i._zoom, amount); }

        public static void ResetAll()
        {
            if (_i == null) return;
            _i._trauma = 0; _i._freeze = 0; _i._slowTimer = 0; _i._slowTarget = 1f; _i._baseScale = 1f; _i._zoom = 0;
            Paused = false;
            Time.timeScale = 1f;
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;

            // Time scale: pause > hit-stop > slow-mo > base.
            float scale = _baseScale;
            if (_slowTimer > 0f) { _slowTimer -= dt; scale = Mathf.Min(scale, _slowTarget); }
            if (_freeze > 0f) { _freeze -= dt; scale = 0.02f; }
            if (Paused) scale = 0f;
            Time.timeScale = scale;
            // Keep physics stepping at 60 Hz of real time, so slow motion stays smooth.
            Time.fixedDeltaTime = (1f / 60f) * Mathf.Max(scale, 0.05f);

            // Shake
            _trauma = Mathf.MoveTowards(_trauma, 0f, dt * 1.6f);
            float shake = _trauma * _trauma;
            float t = Time.unscaledTime * 28f;
            var offset = new Vector3(
                (Mathf.PerlinNoise(_seed, t) - 0.5f) * 2f,
                (Mathf.PerlinNoise(_seed + 7f, t) - 0.5f) * 2f, 0f) * shake * 0.3f;
            float rot = (Mathf.PerlinNoise(_seed + 13f, t) - 0.5f) * 2f * shake * 3f;
            transform.position = _camHome + offset;
            transform.localEulerAngles = new Vector3(0, 0, rot);

            // Zoom punch
            _zoom = Mathf.MoveTowards(_zoom, 0f, dt * 0.25f);
            var cam = GetComponent<Camera>();
            cam.orthographicSize = World.ViewHeight / 2f * (1f - _zoom);
        }
    }
}
