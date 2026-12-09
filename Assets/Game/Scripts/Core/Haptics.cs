using UnityEngine;

namespace Juggle
{
    /// <summary>Short Android vibrations in three strengths, using the system's predefined effects.</summary>
    public static class Haptics
    {
        public enum Strength { Tick, Click, Heavy }

        public static void Play(Strength strength = Strength.Tick)
        {
            if (!Save.Data.haptics) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            Android.Play(strength);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static class Android
        {
            // VibrationEffect.EFFECT_TICK / EFFECT_CLICK / EFFECT_HEAVY_CLICK (API 29+)
            static readonly int[] Effects = { 2, 0, 5 };
            static readonly long[] FallbackMs = { 10, 18, 35 };

            static bool _init;
            static AndroidJavaObject _vibrator;
            static AndroidJavaObject[] _effects;

            static void Init()
            {
                _init = true;
                try
                {
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    if (vibrator == null || !vibrator.Call<bool>("hasVibrator")) return;

                    using var version = new AndroidJavaClass("android.os.Build$VERSION");
                    using var fx = new AndroidJavaClass("android.os.VibrationEffect");
                    bool predefined = version.GetStatic<int>("SDK_INT") >= 29;
                    _effects = new AndroidJavaObject[3];
                    for (int i = 0; i < 3; i++)
                        _effects[i] = predefined
                            ? fx.CallStatic<AndroidJavaObject>("createPredefined", Effects[i])
                            : fx.CallStatic<AndroidJavaObject>("createOneShot", FallbackMs[i], -1);
                    _vibrator = vibrator;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("Haptics unavailable: " + e.Message);
                }
            }

            public static void Play(Strength s)
            {
                if (!_init) Init();
                _vibrator?.Call("vibrate", _effects[(int)s]);
            }
        }
#endif
    }
}
