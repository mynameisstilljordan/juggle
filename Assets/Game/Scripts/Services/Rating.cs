using System;
using UnityEngine;

namespace Juggle
{
    /// <summary>
    /// Asks for a Play Store rating with Google's own in-app dialog, right after a new
    /// best. Google decides whether it really appears and never says either way, so
    /// nothing in the game may depend on it. The button in Settings opens the listing.
    /// </summary>
    public static class Rating
    {
        const string LastAskKey = "ratingLastAsk";
        const int MinGames = 8, MinScore = 20, DaysBetween = 60;

        static int Today => (int)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalDays;

        /// <summary>Only a happy moment, only for someone who has played a while, and rarely.</summary>
        public static bool IsDue(GameResult r) =>
            r.NewBest && r.Score >= MinScore && Prefs.GamesPlayed >= MinGames
            && Today - PlayerPrefs.GetInt(LastAskKey, -DaysBetween) >= DaysBetween;

        public static void Ask()
        {
            PlayerPrefs.SetInt(LastAskKey, Today);
            PlayerPrefs.Save();
#if UNITY_ANDROID && !UNITY_EDITOR
            try { AskAndroid(); }
            catch (Exception e) { Debug.LogWarning("Rating dialog failed: " + e.Message); }
#else
            Debug.Log("Rating dialog would show now.");
#endif
        }

        public static void OpenListing() =>
            Application.OpenURL("https://play.google.com/store/apps/details?id=" + Application.identifier);

#if UNITY_ANDROID && !UNITY_EDITOR
        static void AskAndroid()
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var factory = new AndroidJavaClass("com.google.android.play.core.review.ReviewManagerFactory"))
            {
                var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                var manager = factory.CallStatic<AndroidJavaObject>("create", activity);
                using (var request = manager.Call<AndroidJavaObject>("requestReviewFlow"))
                    request.Call<AndroidJavaObject>("addOnCompleteListener", new OnComplete(task =>
                    {
                        if (task.Call<bool>("isSuccessful"))
                            using (var info = task.Call<AndroidJavaObject>("getResult"))
                                manager.Call<AndroidJavaObject>("launchReviewFlow", activity, info).Dispose();
                        manager.Dispose();
                        activity.Dispose();
                    })).Dispose();
            }
        }

        sealed class OnComplete : AndroidJavaProxy
        {
            readonly Action<AndroidJavaObject> _then;
            public OnComplete(Action<AndroidJavaObject> then) : base("com.google.android.gms.tasks.OnCompleteListener") => _then = then;

            // Called by Java, so nothing in C# refers to it.
            [UnityEngine.Scripting.Preserve]
            void onComplete(AndroidJavaObject task)
            {
                try { _then(task); }
                catch (Exception e) { Debug.LogWarning("Rating dialog failed: " + e.Message); }
            }
        }
#endif
    }
}
