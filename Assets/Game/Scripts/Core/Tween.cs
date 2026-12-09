using System;
using System.Collections.Generic;
using UnityEngine;

namespace Juggle
{
    public enum Ease { Linear, InQuad, OutQuad, InOutQuad, OutCubic, InCubic, OutBack, InBack, OutElastic, OutBounce, OutExpo }

    public static class Easing
    {
        public static float Eval(Ease e, float t)
        {
            switch (e)
            {
                case Ease.InQuad: return t * t;
                case Ease.OutQuad: return 1f - (1f - t) * (1f - t);
                case Ease.InOutQuad: return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
                case Ease.OutCubic: return 1f - Mathf.Pow(1f - t, 3f);
                case Ease.InCubic: return t * t * t;
                case Ease.OutBack: { const float c1 = 1.70158f, c3 = c1 + 1f; return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f); }
                case Ease.InBack: { const float c1 = 1.70158f, c3 = c1 + 1f; return c3 * t * t * t - c1 * t * t; }
                case Ease.OutElastic:
                    if (t <= 0f || t >= 1f) return t;
                    return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * (2f * Mathf.PI / 3f)) + 1f;
                case Ease.OutBounce:
                {
                    const float n1 = 7.5625f, d1 = 2.75f;
                    if (t < 1f / d1) return n1 * t * t;
                    if (t < 2f / d1) { t -= 1.5f / d1; return n1 * t * t + 0.75f; }
                    if (t < 2.5f / d1) { t -= 2.25f / d1; return n1 * t * t + 0.9375f; }
                    t -= 2.625f / d1; return n1 * t * t + 0.984375f;
                }
                case Ease.OutExpo: return t >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t);
                default: return t;
            }
        }
    }

    /// <summary>
    /// Tiny tween runner. Each tween has a key; starting a tween with a key that's already
    /// running replaces it. Tweens bound to a Unity object stop silently once it's destroyed.
    /// </summary>
    public sealed class Tween : MonoBehaviour
    {
        sealed class Job
        {
            public object Key;
            public UnityEngine.Object Life;
            public float T, Duration, Delay;
            public Ease Ease;
            public Action<float> Step;
            public Action Done;
            public bool Unscaled, Dead, Started;
        }

        static Tween _instance;
        static readonly List<Job> Jobs = new List<Job>(256);

        static void Ensure()
        {
            if (_instance != null) return;
            var go = new GameObject("[Tween]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<Tween>();
        }

        public static void Run(object key, UnityEngine.Object life, float duration, Action<float> step,
            Ease ease = Ease.OutQuad, float delay = 0f, Action done = null, bool unscaled = true)
        {
            Ensure();
            if (key != null) Kill(key);
            Jobs.Add(new Job { Key = key, Life = life, Duration = duration, Delay = delay, Ease = ease, Step = step, Done = done, Unscaled = unscaled });
        }

        public static void Delay(float seconds, Action action, bool unscaled = true, UnityEngine.Object life = null)
        {
            Run(null, life, 0f, _ => { }, Ease.Linear, seconds, action, unscaled);
        }

        public static void Kill(object key)
        {
            for (int i = 0; i < Jobs.Count; i++)
                if (Jobs[i].Key != null && Jobs[i].Key.Equals(key)) Jobs[i].Dead = true;
        }

        public static void KillAll() { for (int i = 0; i < Jobs.Count; i++) Jobs[i].Dead = true; }

        void Update()
        {
            int count = Jobs.Count;
            for (int i = 0; i < count; i++)
            {
                Job j = Jobs[i];
                if (j.Dead) continue;
                if (!ReferenceEquals(j.Life, null) && j.Life == null) { j.Dead = true; continue; }

                float dt = j.Unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                if (j.Delay > 0f) { j.Delay -= dt; if (j.Delay > 0f) continue; dt = -j.Delay; j.Delay = 0f; }
                j.T += dt;
                float k = j.Duration <= 0f ? 1f : Mathf.Clamp01(j.T / j.Duration);
                try { j.Step(Easing.Eval(j.Ease, k)); }
                catch (Exception e) { Debug.LogException(e); j.Dead = true; continue; }
                if (k >= 1f)
                {
                    j.Dead = true;
                    try { j.Done?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
                }
            }
            Jobs.RemoveAll(x => x.Dead);
        }
    }

    public static class TweenExtensions
    {
        public static void ScaleTo(this Transform t, Vector3 to, float dur, Ease ease = Ease.OutBack, float delay = 0f, Action done = null, bool unscaled = true)
        {
            Vector3 from = t.localScale;
            Tween.Run((t, 0), t, dur, k => t.localScale = Vector3.LerpUnclamped(from, to, k), ease, delay, done, unscaled);
        }

        public static void ScaleFromTo(this Transform t, Vector3 from, Vector3 to, float dur, Ease ease = Ease.OutBack, float delay = 0f, Action done = null)
        {
            t.localScale = from;
            Tween.Run((t, 0), t, dur, k => t.localScale = Vector3.LerpUnclamped(from, to, k), ease, delay, done);
        }

        /// <summary>A quick squash punch that returns to the rest scale.</summary>
        public static void Punch(this Transform t, float amount, float dur = 0.25f, Vector3? rest = null)
        {
            Vector3 baseScale = rest ?? Vector3.one;
            Tween.Run((t, 0), t, dur, k =>
            {
                float s = Mathf.Sin(k * Mathf.PI * 2.5f) * (1f - k) * amount;
                t.localScale = new Vector3(baseScale.x * (1f + s), baseScale.y * (1f + s), baseScale.z);
            }, Ease.Linear, 0f, () => t.localScale = baseScale);
        }

        public static void MoveTo(this RectTransform t, Vector2 to, float dur, Ease ease = Ease.OutCubic, float delay = 0f, Action done = null)
        {
            Vector2 from = t.anchoredPosition;
            Tween.Run((t, 1), t, dur, k => t.anchoredPosition = Vector2.LerpUnclamped(from, to, k), ease, delay, done);
        }

        public static void MoveFromTo(this RectTransform t, Vector2 from, Vector2 to, float dur, Ease ease = Ease.OutCubic, float delay = 0f, Action done = null)
        {
            t.anchoredPosition = from;
            Tween.Run((t, 1), t, dur, k => t.anchoredPosition = Vector2.LerpUnclamped(from, to, k), ease, delay, done);
        }

        public static void FadeTo(this CanvasGroup g, float to, float dur, float delay = 0f, Action done = null)
        {
            float from = g.alpha;
            Tween.Run((g, 2), g, dur, k => g.alpha = Mathf.LerpUnclamped(from, to, k), Ease.OutQuad, delay, done);
        }

        public static void RotateTo(this Transform t, float z, float dur, Ease ease = Ease.OutBack, float delay = 0f)
        {
            float from = t.localEulerAngles.z;
            if (from > 180f) from -= 360f;
            Tween.Run((t, 3), t, dur, k => t.localEulerAngles = new Vector3(0, 0, Mathf.LerpUnclamped(from, z, k)), ease, delay);
        }
    }
}
