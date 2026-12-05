using UnityEngine;

/// <summary>
/// Tap feedback shared by every screen: a light haptic tick plus an optional sound.
/// Settings are cached so gameplay taps don't hit PlayerPrefs.
/// </summary>
public static class Feedback
{
    const string VibrationKey = "touchVibration";
    const string SoundKey = "sfxEnabled";

    static int _haptics = -1, _sound = -1;

    public static bool HapticsEnabled
    {
        get { if (_haptics < 0) _haptics = PlayerPrefs.GetInt(VibrationKey, 1); return _haptics == 1; }
        set { _haptics = value ? 1 : 0; PlayerPrefs.SetInt(VibrationKey, _haptics); }
    }

    public static bool SoundEnabled
    {
        get { if (_sound < 0) _sound = PlayerPrefs.GetInt(SoundKey, 1); return _sound == 1; }
        set { _sound = value ? 1 : 0; PlayerPrefs.SetInt(SoundKey, _sound); }
    }

    /// <summary>Haptic tick and the button sound, for UI presses.</summary>
    public static void Button()
    {
        Haptic();
        Sound("button");
    }

    public static void Sound(string clip)
    {
        if (SoundEnabled) SoundManagerScript.PlaySound(clip);
    }

    public static void Haptic()
    {
        if (!HapticsEnabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidHaptics.Tick();
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    /// <summary>Calls Android's Vibrator directly with the system "tick" effect.</summary>
    static class AndroidHaptics
    {
        const int EffectTick = 2;          // VibrationEffect.EFFECT_TICK (API 29+)
        const long FallbackMillis = 12;

        static bool _initialized;
        static AndroidJavaObject _vibrator;
        static AndroidJavaObject _effect;

        static void Init()
        {
            _initialized = true;
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vibrator == null || !vibrator.Call<bool>("hasVibrator")) return;

                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                using var effects = new AndroidJavaClass("android.os.VibrationEffect");
                _effect = version.GetStatic<int>("SDK_INT") >= 29
                    ? effects.CallStatic<AndroidJavaObject>("createPredefined", EffectTick)
                    : effects.CallStatic<AndroidJavaObject>("createOneShot", FallbackMillis, -1);
                _vibrator = vibrator;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Haptics unavailable: " + e.Message);
            }
        }

        public static void Tick()
        {
            if (!_initialized) Init();
            _vibrator?.Call("vibrate", _effect);
        }
    }
#endif
}
