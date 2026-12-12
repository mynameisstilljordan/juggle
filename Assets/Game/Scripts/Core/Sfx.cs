using System;
using System.Collections.Generic;
using UnityEngine;

namespace Juggle
{
    public enum Snd { Pop, Wall, Button, Split, Fail, NewBest, Unlock, Whoosh, Tick }

    /// <summary>
    /// The original game's pop, wall tap and button sounds, plus a few soft synthesised
    /// extras for the new moments (split, game over, new best, theme unlock).
    /// </summary>
    public sealed class Sfx : MonoBehaviour
    {
        const int Rate = 44100;
        static Sfx _i;

        readonly Dictionary<Snd, AudioClip> _clips = new Dictionary<Snd, AudioClip>();
        readonly List<AudioSource> _voices = new List<AudioSource>();
        int _next;

        static readonly float[] BestNotes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        static readonly float[] UnlockNotes = { 783.99f, 987.77f, 1174.66f, 1567.98f };

        public static void Init()
        {
            if (_i != null) return;
            var go = new GameObject("[Sfx]");
            DontDestroyOnLoad(go);
            _i = go.AddComponent<Sfx>();
            _i.Build();
        }

        void Build()
        {
            for (int i = 0; i < 12; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                _voices.Add(src);
            }

            // The originals.
            _clips[Snd.Pop] = Resources.Load<AudioClip>("pop");
            _clips[Snd.Wall] = Resources.Load<AudioClip>("tap");
            _clips[Snd.Button] = Resources.Load<AudioClip>("button");

            // Soft extras, kept simple so they sit next to the originals.
            _clips[Snd.Split] = Render("split", 0.3f, t => (Pluck(t, 880f, 0.08f) + Pluck(t - 0.06f, 1318.5f, 0.1f)) * 0.45f);
            _clips[Snd.Fail] = Render("fail", 0.7f, t => Triangle(t, 300f * Mathf.Pow(0.4f, t / 0.7f)) * Env(t, 0.5f) * 0.45f + Sine(t, 65f) * Env(t, 0.2f) * 0.4f);
            _clips[Snd.NewBest] = Render("newbest", 1.3f, t =>
            {
                float s = 0f;
                for (int k = 0; k < BestNotes.Length; k++) s += Bell(t - k * 0.11f, BestNotes[k], 0.5f) * 0.3f;
                return s;
            });
            _clips[Snd.Unlock] = Render("unlock", 1.4f, t =>
            {
                float s = 0f;
                for (int k = 0; k < UnlockNotes.Length; k++) s += Bell(t - k * 0.08f, UnlockNotes[k], 0.6f) * 0.26f;
                return s;
            });
            _clips[Snd.Whoosh] = Render("whoosh", 0.3f, t => Lowpass(Noise(), 0.05f + t * 0.8f) * Mathf.Sin(Mathf.PI * t / 0.3f) * 0.5f);
            _clips[Snd.Tick] = Render("tick", 0.05f, t => Sine(t, 2200f) * Env(t, 0.015f) * 0.3f);
        }

        public static void Play(Snd s, float pitch = 1f, float volume = 1f)
        {
            if (_i == null || !Prefs.Sound) return;
            if (!_i._clips.TryGetValue(s, out var clip) || clip == null) return;
            var src = _i._voices[_i._next];
            _i._next = (_i._next + 1) % _i._voices.Count;
            src.pitch = pitch;
            src.volume = volume;
            src.PlayOneShot(clip);
        }

        // ---------------------------------------------------------------- synthesis

        static uint _seed = 22222;
        static float Noise() { _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5; return (_seed / (float)uint.MaxValue) * 2f - 1f; }
        static float _lp;
        static float Lowpass(float x, float a) { _lp += (x - _lp) * Mathf.Clamp01(a); return _lp; }
        static float Sine(float t, float f) => Mathf.Sin(2f * Mathf.PI * f * t);
        static float Triangle(float t, float f) => 2f * Mathf.Abs(2f * (t * f - Mathf.Floor(t * f + 0.5f))) - 1f;
        static float Env(float t, float decay) => t < 0f ? 0f : Mathf.Exp(-t / Mathf.Max(0.001f, decay)) * Mathf.Clamp01(t / 0.003f);
        static float Pluck(float t, float f, float decay) => t < 0f ? 0f : (Sine(t, f) * 0.8f + Sine(t, f * 2f) * 0.25f * Env(t, decay * 0.4f)) * Env(t, decay);
        static float Bell(float t, float f, float decay) => t < 0f ? 0f : (Sine(t, f) + 0.5f * Sine(t, f * 2.76f) * Env(t, decay * 0.5f) + 0.25f * Sine(t, f * 5.4f) * Env(t, decay * 0.25f)) * Env(t, decay) * 0.6f;

        static AudioClip Render(string name, float seconds, Func<float, float> fn)
        {
            int len = Mathf.CeilToInt(seconds * Rate);
            var data = new float[len];
            _lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)Rate;
                float fade = Mathf.Clamp01((len - i) / (Rate * 0.01f));
                data[i] = Mathf.Clamp(fn(t) * fade, -1f, 1f);
            }
            var clip = AudioClip.Create(name, len, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
