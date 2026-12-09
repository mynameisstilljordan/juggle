using UnityEngine;

namespace Juggle
{
    /// <summary>
    /// Boots the whole game from code (the scene can be empty) and moves between
    /// home, levels, shop, play and results.
    /// </summary>
    public sealed class App : MonoBehaviour
    {
        public static App I { get; private set; }

        HomeScreen _home;
        LevelsScreen _levels;
        ShopScreen _shop;
        HudScreen _hud;
        LevelIntroModal _intro;
        PauseModal _pause;
        ReviveModal _revive;
        ResultsModal _results;
        SettingsModal _settings;
        GiftModal _gift;

        LevelDef _current;      // what's being played (null = endless)
        bool _inGame;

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
            Fx.Init(UI.Black);
            Run.Create();
            Run.I.Finished += OnFinished;
            Run.I.ReviveOffered += () => _revive.Show();

            _home = View.Make<HomeScreen>();
            _levels = View.Make<LevelsScreen>();
            _shop = View.Make<ShopScreen>();
            _hud = View.Make<HudScreen>();
            _intro = View.Make<LevelIntroModal>();
            _pause = View.Make<PauseModal>();
            _revive = View.Make<ReviveModal>();
            _results = View.Make<ResultsModal>();
            _settings = View.Make<SettingsModal>();
            _gift = View.Make<GiftModal>();
        }

        void Start()
        {
            GoHome();
            if (Save.Data.migrationGift > 0) Tween.Delay(0.8f, () => _gift.Open(Save.Data.migrationGift), true, this);
        }

        // ---------------------------------------------------------------- navigation

        void HideAll()
        {
            _home.Hide(); _levels.Hide(); _shop.Hide(); _hud.Hide();
            _intro.Hide(); _pause.Hide(); _revive.Hide(); _results.Hide(); _settings.Hide();
        }

        public void GoHome()
        {
            HideAll();
            _inGame = false;
            _home.Show();
            Run.I.StartDemo();
        }

        public void OpenLevels()
        {
            HideAll();
            Run.I.Clear();
            _levels.Show();
        }

        public void OpenShop()
        {
            HideAll();
            Run.I.Clear();
            _shop.Show();
        }

        public void OpenSettings() => _settings.Show();

        public void OpenDaily() => _intro.Open(Levels.Daily());

        public void OpenLevelIntro(LevelDef level) => _intro.Open(level);

        public void PlayEndless() => StartLevel(null);

        public void StartLevel(LevelDef level)
        {
            // First launch: the endless button starts the tutorial level instead.
            if (level == null && !Save.Data.tutorialDone) level = Levels.Get(0);

            HideAll();
            _current = level;
            _inGame = true;
            _hud.Show();
            Run.I.StartLevel(level);
        }

        // ---------------------------------------------------------------- in game

        public void Pause()
        {
            if (!_inGame || Run.I.State != Run.Mode.Playing || _pause.Visible) return;
            Juice.Paused = true;
            _pause.Show();
        }

        public void Resume()
        {
            _pause.Hide();
            Juice.Paused = false;
        }

        public void Restart()
        {
            _pause.Hide();
            Juice.Paused = false;
            StartLevel(_current);
        }

        public void QuitToHome()
        {
            _pause.Hide();
            Juice.Paused = false;
            Run.I.Clear();
            GoHome();
        }

        public void Revived() => Run.I.AcceptRevive();

        void OnFinished(RunResult r)
        {
            _lastWin = r.Win;
            _hud.Hide();
            _results.Open(r);
        }

        /// <summary>From results: retry/next (true) or go home (false). Interstitials show here.</summary>
        public void LeaveResults(bool again)
        {
            _results.Hide();
            LevelDef next = _current;
            if (_lastWin && _current != null && !_current.IsDaily && _current.Index + 1 < Levels.Count)
                next = Levels.Get(_current.Index + 1);

            void Continue()
            {
                if (again) StartLevel(next);
                else GoHome();
            }
            if (Monetization.Instance != null) Monetization.Instance.ShowInterstitialIfDue(Continue);
            else Continue();
        }

        bool _lastWin;

        // ---------------------------------------------------------------- system

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Back();
        }

        void Back()
        {
            if (_settings.Visible) { _settings.Hide(); return; }
            if (_intro.Visible) { _intro.Hide(); return; }
            if (_pause.Visible) { Resume(); return; }
            if (_revive.Visible) return;
            if (_results.Visible) { LeaveResults(false); return; }
            if (_hud.Visible) { Pause(); return; }
            if (_levels.Visible || _shop.Visible) { GoHome(); return; }
            if (_home.Visible) Application.Quit();
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            Save.Write();
            // Full-screen ads also pause the app; that shouldn't open the pause menu.
            if (Monetization.Instance == null || !Monetization.Instance.ShowingAd) Pause();
        }

        void OnApplicationQuit() => Save.Write();
    }
}
