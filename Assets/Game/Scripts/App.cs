using UnityEngine;

namespace Juggle
{
    /// <summary>
    /// Boots the whole game from code (the scene can be empty) and moves between
    /// home, play, results, themes and the small popups.
    /// </summary>
    public sealed class App : MonoBehaviour
    {
        public static App I { get; private set; }

        HomeScreen _home;
        HudScreen _hud;
        ResultsScreen _results;
        ThemesScreen _themes;
        PauseModal _pause;
        StatsModal _stats;
        SettingsModal _settings;
        ContinueModal _continue;
        StreakModal _streak;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("App");
            DontDestroyOnLoad(go);
            go.AddComponent<App>();
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = Mathf.Max(60, Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value));
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Input.multiTouchEnabled = true;

            foreach (var cam in FindObjectsByType<Camera>()) cam.gameObject.SetActive(false);

            Sfx.Init();
            var world = World.Create();
            Juice.Init(world.Cam);
            UI.Init(world.Cam);
            Fx.Init(UI.Font);
            Game.Create();
            Game.I.Ended += OnEnded;
            Game.I.ContinueOffered += () => _continue.Show();

            _home = View.Make<HomeScreen>();
            _hud = View.Make<HudScreen>();
            _results = View.Make<ResultsScreen>();
            _themes = View.Make<ThemesScreen>();
            _pause = View.Make<PauseModal>();
            _stats = View.Make<StatsModal>();
            _settings = View.Make<SettingsModal>();
            _continue = View.Make<ContinueModal>();
            _streak = View.Make<StreakModal>();

            world.SetTheme(Themes.Current, 0f);
        }

        void Start() => GoHome();

        // ---------------------------------------------------------------- navigation

        void HideAll(bool instant = false)
        {
            _home.Hide(instant); _hud.Hide(instant); _results.Hide(instant); _themes.Hide(instant);
            _pause.Hide(instant); _stats.Hide(instant); _settings.Hide(instant);
            _continue.Hide(instant); _streak.Hide(instant);
        }

        public void GoHome()
        {
            HideAll();
            Juice.ResetAll();
            Game.I.Clear();
            World.I.SetTheme(Themes.Current);
            _home.Show();
        }

        public void BeginRun()
        {
            HideAll(true);
            Juice.ResetAll();
            _hud.Show();
            Game.I.StartRun();
        }

        public void OpenThemes()
        {
            _home.Hide();
            _themes.Show();
        }

        public void OpenStats() => _stats.Show();
        public void OpenSettings() => _settings.Show();
        public void OpenStreak() => _streak.Show();

        // ---------------------------------------------------------------- in game

        public void Pause()
        {
            if (!_hud.Visible || !Game.I.Playing || _pause.Visible) return;
            Juice.Paused = true;
            _pause.Show();
        }

        public void Resume()
        {
            _pause.Hide();
            Juice.Paused = false;
        }

        public void QuitToHome()
        {
            _pause.Hide();
            Juice.Paused = false;
            GoHome();
        }

        public void AcceptContinue()
        {
            _continue.Hide();
            Game.I.Continue();
        }

        public void DeclineContinue()
        {
            _continue.Hide();
            Game.I.Finish();
        }

        void OnEnded(GameResult r)
        {
            _hud.Hide();
            Game.I.PopAll();
            _results.Open(r);
        }

        /// <summary>From results: play again (true) or go home (false). Interstitials show here.</summary>
        public void LeaveResults(bool again)
        {
            if (!_results.Visible) return;
            _results.Hide();

            void Continue()
            {
                if (again) BeginRun();
                else GoHome();
            }
            if (Monetization.Instance != null) Monetization.Instance.ShowInterstitialIfDue(Continue);
            else Continue();
        }

        // ---------------------------------------------------------------- system

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Back();
        }

        void Back()
        {
            if (Monetization.Instance != null && Monetization.Instance.ShowingAd) return;
            if (_settings.Visible) { _settings.Hide(); return; }
            if (_stats.Visible) { _stats.Hide(); return; }
            if (_streak.Visible) { _streak.Hide(); return; }
            if (_continue.Visible) { _continue.Decline(); return; }
            if (_pause.Visible) { Resume(); return; }
            if (_themes.Visible) { _themes.Back(); return; }
            if (_results.Visible) { LeaveResults(false); return; }
            if (_hud.Visible) { Pause(); return; }
            if (_home.Visible) Application.Quit();
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            Prefs.Save();
            // Full-screen ads also pause the app; that shouldn't open the pause menu.
            if (Monetization.Instance == null || !Monetization.Instance.ShowingAd) Pause();
        }

        void OnApplicationQuit() => Prefs.Save();
    }
}
