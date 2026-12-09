using System;
using System.Collections.Generic;
using UnityEngine;

namespace Juggle
{
    public enum Snd { Pop, Perfect, Clutch, Coin, Bomb, Fail, Click, Whoosh, Star, Fever, NewBest, Spawn, Split, Buy, Denied, Win, Tick }

    /// <summary>
    /// All sound is synthesised at startup: no audio files. Juggle pops climb a
    /// pentatonic scale as the combo grows, so a good streak plays a little melody.
    /// Also renders a soft looping backing track.
    /// </summary>
    public sealed class Sfx : MonoBehaviour
    {
        const int Rate = 44100;
        static Sfx _i;

        readonly Dictionary<Snd, AudioClip> _clips = new Dictionary<Snd, AudioClip>();
        readonly List<AudioSource> _voices = new List<AudioSource>();
        AudioSource _music, _musicHype;
        int _next;
        float _musicTarget = 0.32f, _hypeTarget;

        static readonly int[] Pentatonic = { 0, 2, 4, 7, 9, 12, 14, 16, 19, 21, 24, 26, 28 };
        static readonly float[] ChordHits = { 0f, 1.5f, 3f }, BassHits = { 0f, 2.5f, 3f }, KickHits = { 0f, 2f }, ClapHits = { 1f, 3f };
        static readonly float[] FeverNotes = { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f };
        static readonly float[] BestNotes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        static readonly float[] WinNotes = { 783.99f, 987.77f, 1174.66f, 1567.98f, 1975.53f };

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
            for (int i = 0; i < 16; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                _voices.Add(src);
            }

            _clips[Snd.Pop] = Render("pop", 0.16f, (t, n) => Pluck(t, 523.25f, 0.07f) * 0.9f + Noise(n) * Env(t, 0.004f) * 0.25f);
            _clips[Snd.Perfect] = Render("perfect", 0.7f, (t, n) => Bell(t, 1046.5f, 0.35f) * 0.55f + Bell(t, 1568f, 0.25f) * 0.35f);
            _clips[Snd.Clutch] = Render("clutch", 0.5f, (t, n) => Bell(t, 784f + t * 900f, 0.2f) * 0.55f + Square(t, 392f) * Env(t, 0.08f) * 0.12f);
            _clips[Snd.Coin] = Render("coin", 0.32f, (t, n) => (t < 0.07f ? Square(t, 987.8f) : Square(t, 1318.5f)) * Env(t, 0.25f) * 0.22f);
            _clips[Snd.Bomb] = Render("bomb", 1.1f, (t, n) => Lowpass(Noise(n), 0.18f) * Env(t, 0.45f) * 0.9f + Sine(t, 55f - t * 20f) * Env(t, 0.35f) * 0.9f);
            _clips[Snd.Fail] = Render("fail", 0.8f, (t, n) => Triangle(t, 330f * Mathf.Pow(0.35f, t / 0.8f)) * Env(t, 0.7f) * 0.6f + Sine(t, 70f) * Env(t, 0.25f) * 0.5f);
            _clips[Snd.Click] = Render("click", 0.06f, (t, n) => Sine(t, 1500f - t * 8000f) * Env(t, 0.03f) * 0.5f);
            _clips[Snd.Whoosh] = Render("whoosh", 0.35f, (t, n) => Lowpass(Noise(n), 0.08f + t) * Mathf.Sin(Mathf.PI * t / 0.35f) * 0.7f);
            _clips[Snd.Star] = Render("star", 0.6f, (t, n) => Bell(t, 1318.5f, 0.3f) * 0.45f + Bell(t, 1975.5f, 0.2f) * 0.25f + Lowpass(Noise(n), 0.5f) * Env(t, 0.05f) * 0.2f);
            _clips[Snd.Fever] = Render("fever", 1.2f, (t, n) =>
            {
                float s = 0f;
                for (int k = 0; k < FeverNotes.Length; k++) { float st = t - k * 0.07f; if (st > 0) s += Pluck(st, FeverNotes[k], 0.35f) * 0.28f; }
                return s;
            });
            _clips[Snd.NewBest] = Render("newbest", 1.4f, (t, n) =>
            {
                float s = 0f;
                for (int k = 0; k < BestNotes.Length; k++) { float st = t - k * 0.12f; if (st > 0) s += (Square(st, BestNotes[k]) * 0.12f + Bell(st, BestNotes[k] * 2f, 0.4f) * 0.25f) * Env(st, 0.6f); }
                return s;
            });
            _clips[Snd.Spawn] = Render("spawn", 0.4f, (t, n) => Sine(t, 300f + t * 1400f) * Mathf.Sin(Mathf.PI * t / 0.4f) * 0.35f);
            _clips[Snd.Split] = Render("split", 0.3f, (t, n) => (Pluck(t, 880f, 0.08f) + Pluck(t - 0.05f, 1174.7f, 0.08f)) * 0.5f);
            _clips[Snd.Buy] = Render("buy", 0.6f, (t, n) => (Square(t, t < 0.1f ? 1318.5f : 1760f) * 0.15f + Bell(t, 2637f, 0.3f) * 0.25f) * Env(t, 0.5f));
            _clips[Snd.Denied] = Render("denied", 0.3f, (t, n) => Square(t, t < 0.12f ? 220f : 175f) * Env(t, 0.28f) * 0.25f);
            _clips[Snd.Win] = Render("win", 1.8f, (t, n) =>
            {
                float s = 0f;
                for (int k = 0; k < WinNotes.Length; k++) { float st = t - k * 0.09f; if (st > 0) s += Bell(st, WinNotes[k], 0.7f) * 0.22f; }
                return s;
            });
            _clips[Snd.Tick] = Render("tick", 0.05f, (t, n) => Sine(t, 2400f) * Env(t, 0.02f) * 0.35f);

            _music = gameObject.AddComponent<AudioSource>();
            _music.clip = RenderMusic(false);
            _music.loop = true;
            _music.volume = 0f;
            _musicHype = gameObject.AddComponent<AudioSource>();
            _musicHype.clip = RenderMusic(true);
            _musicHype.loop = true;
            _musicHype.volume = 0f;
            _music.Play();
            _musicHype.Play();
        }

        void Update()
        {
            float target = Save.Data.music ? _musicTarget : 0f;
            _music.volume = Mathf.MoveTowards(_music.volume, target, Time.unscaledDeltaTime * 0.6f);
            float hype = Save.Data.music ? _hypeTarget : 0f;
            _musicHype.volume = Mathf.MoveTowards(_musicHype.volume, hype, Time.unscaledDeltaTime * 1.2f);
            if (_musicHype.timeSamples != _music.timeSamples && Mathf.Abs(_musicHype.timeSamples - _music.timeSamples) > 2048)
                _musicHype.timeSamples = _music.timeSamples;
        }

        /// <summary>0 = menu (quiet), 1 = playing, 2 = fever (extra drum layer).</summary>
        public static void SetIntensity(int level)
        {
            if (_i == null) return;
            _i._musicTarget = level == 0 ? 0.22f : 0.32f;
            _i._hypeTarget = level >= 2 ? 0.38f : 0f;
        }

        public static void Play(Snd s, float pitch = 1f, float volume = 1f)
        {
            if (_i == null || !Save.Data.sound) return;
            if (!_i._clips.TryGetValue(s, out var clip)) return;
            var src = _i._voices[_i._next];
            _i._next = (_i._next + 1) % _i._voices.Count;
            src.pitch = pitch;
            src.volume = volume;
            src.PlayOneShot(clip);
        }

        /// <summary>Plays the juggle pop tuned to the combo, so streaks become melodies.</summary>
        public static void PopNote(int combo, float volume = 1f)
        {
            int step = Pentatonic[Mathf.Clamp(combo, 0, Pentatonic.Length - 1) % Pentatonic.Length];
            if (combo >= Pentatonic.Length) step = Pentatonic[Pentatonic.Length - 4 + combo % 4];
            Play(Snd.Pop, Mathf.Pow(2f, step / 12f) * UnityEngine.Random.Range(0.995f, 1.005f), volume);
        }

        // ---------------------------------------------------------------- synthesis

        static uint _seed = 22222;
        static float Noise(int n) { _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5; return (_seed / (float)uint.MaxValue) * 2f - 1f; }
        static float _lp;
        static float Lowpass(float x, float a) { _lp += (x - _lp) * Mathf.Clamp01(a); return _lp; }
        static float Sine(float t, float f) => Mathf.Sin(2f * Mathf.PI * f * t);
        static float Square(float t, float f) => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t));
        static float Triangle(float t, float f) => 2f * Mathf.Abs(2f * (t * f - Mathf.Floor(t * f + 0.5f))) - 1f;
        static float Env(float t, float decay) => t < 0f ? 0f : Mathf.Exp(-t / Mathf.Max(0.001f, decay)) * Mathf.Clamp01(t / 0.003f);
        static float Pluck(float t, float f, float decay) => t < 0f ? 0f : (Sine(t, f) * 0.8f + Sine(t, f * 2f) * 0.25f * Env(t, decay * 0.4f)) * Env(t, decay);
        static float Bell(float t, float f, float decay) => t < 0f ? 0f : (Sine(t, f) + 0.5f * Sine(t, f * 2.76f) * Env(t, decay * 0.5f) + 0.25f * Sine(t, f * 5.4f) * Env(t, decay * 0.25f)) * Env(t, decay) * 0.6f;

        static AudioClip Render(string name, float seconds, Func<float, int, float> fn)
        {
            int len = Mathf.CeilToInt(seconds * Rate);
            var data = new float[len];
            _lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)Rate;
                float fade = Mathf.Clamp01((len - i) / (Rate * 0.01f));
                data[i] = Mathf.Clamp(fn(t, i) * fade, -1f, 1f);
            }
            var clip = AudioClip.Create(name, len, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// 4 bars at 100 bpm: soft electric-piano chords, a round bass and light drums.
        /// The hype layer is extra hats and claps that fade in during Fever.
        /// </summary>
        static AudioClip RenderMusic(bool hype)
        {
            const float bpm = 100f;
            float beat = 60f / bpm;
            int bars = 4;
            float seconds = bars * 4 * beat;
            int len = Mathf.RoundToInt(seconds * Rate);
            var data = new float[len];
            _seed = hype ? 777u : 1234u;

            // Fmaj7 - Em7 - Dm7 - Cmaj7 (as MIDI notes)
            int[][] chords = { new[] { 53, 57, 60, 64 }, new[] { 52, 55, 59, 62 }, new[] { 50, 53, 57, 60 }, new[] { 48, 52, 55, 59 } };
            int[] bass = { 41, 40, 38, 36 };

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)Rate;
                int bar = Mathf.Min(bars - 1, (int)(t / (4 * beat)));
                float tb = t - bar * 4 * beat;            // time in bar
                float b = tb / beat;                       // beat position in bar
                float s = 0f;

                if (!hype)
                {
                    // Chord stabs on 1 and the "and" of 2
                    foreach (float hit in ChordHits)
                    {
                        float ht = (b - hit) * beat;
                        if (ht < 0f || ht > 1.6f) continue;
                        foreach (int m in chords[bar])
                            s += EPiano(ht, Midi(m)) * 0.06f;
                    }
                    // Bass on 1, 2.5, 3
                    foreach (float hit in BassHits)
                    {
                        float ht = (b - hit) * beat;
                        if (ht < 0f || ht > 0.6f) continue;
                        s += Sine(ht, Midi(bass[bar])) * Env(ht, 0.35f) * 0.28f;
                    }
                    // Kick 1, 3 · soft hat on off-beats
                    foreach (float hit in KickHits)
                    {
                        float ht = (b - hit) * beat;
                        if (ht >= 0f && ht < 0.3f) s += Sine(ht, 120f * Mathf.Exp(-ht * 30f) + 45f) * Env(ht, 0.12f) * 0.45f;
                    }
                    float hb = b % 1f;
                    if (hb >= 0.5f && hb < 0.6f) s += Noise(i) * Env((hb - 0.5f) * beat, 0.015f) * 0.05f;
                }
                else
                {
                    // 16th hats and a clap on 2 and 4
                    float sb = (b * 4f) % 1f;
                    s += Noise(i) * Env(sb * beat / 4f, 0.01f) * 0.07f;
                    foreach (float hit in ClapHits)
                    {
                        float ht = (b - hit) * beat;
                        if (ht >= 0f && ht < 0.25f) s += Lowpass(Noise(i), 0.35f) * Env(ht, 0.06f) * 0.35f;
                    }
                    // Arpeggio sparkle
                    int step = (int)(b * 4f) % 4;
                    float at = (b * 4f % 1f) * beat / 4f;
                    s += Pluck(at, Midi(chords[bar][step] + 24), 0.09f) * 0.07f;
                }
                data[i] = Mathf.Clamp(s, -1f, 1f);
            }
            var clip = AudioClip.Create(hype ? "music_hype" : "music", len, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Midi(int n) => 440f * Mathf.Pow(2f, (n - 69) / 12f);

        static float EPiano(float t, float f)
        {
            float env = Mathf.Exp(-t * 2.2f) * Mathf.Clamp01(t / 0.006f);
            float mod = Sine(t, f * 1f) * 0.6f * Mathf.Exp(-t * 6f);
            return Mathf.Sin(2f * Mathf.PI * f * t + mod) * env;
        }
    }
}
