using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Juggle
{
    // ==================================================================== Home

    /// <summary>
    /// Title, best score, and the ball itself as the play button. Tapping it shrinks it
    /// into the real game ball at the centre of the screen.
    /// </summary>
    public sealed class HomeScreen : View
    {
        RectTransform _chrome, _ball, _ripple;
        CanvasGroup _chromeGroup;
        TextMeshProUGUI _best, _progress;
        RectTransform _barFill;
        Image _rippleImg;
        Pressable _play, _streak;
        bool _starting;
        float _rippleT;

        const float BallScale = 2.1f;   // play ball size relative to the game ball

        protected override void Build()
        {
            _chrome = UI.Node("chrome", Rt);
            UI.Fill(_chrome);
            _chromeGroup = _chrome.gameObject.AddComponent<CanvasGroup>();

            var title = UI.Text(_chrome, "JUGGLE", 190f);
            title.rectTransform.Place(0.5f, 1f, 0f, -340f, 1000f, 260f);
            title.gameObject.AddComponent<Wave>();

            _best = UI.Text(_chrome, "", 46f, Ink.Fg, 0.9f);
            _best.rectTransform.Place(0.5f, 1f, 0f, -500f, 900f, 70f);

            var hint = UI.Text(_chrome, "TAP TO PLAY", 42f, Ink.Fg, 0.9f);
            hint.rectTransform.Place(0.5f, 0.5f, 0f, -330f, 800f, 70f);
            hint.gameObject.AddComponent<Wave>();

            // Theme progress
            _progress = UI.Text(_chrome, "", 32f, Ink.Fg, 0.9f);
            _progress.rectTransform.Place(0.5f, 0f, 0f, 470f, 900f, 50f);
            var bar = UI.Pill(_chrome, Ink.Fg, 16f, 0.18f);
            bar.rectTransform.Place(0.5f, 0f, 0f, 425f, 420f, 16f);
            var fill = UI.Pill(bar.transform, Ink.Fg, 16f, 0.8f);
            _barFill = fill.rectTransform;
            _barFill.anchorMin = Vector2.zero;
            _barFill.anchorMax = new Vector2(0f, 1f);
            _barFill.offsetMin = _barFill.offsetMax = Vector2.zero;

            Tile(-280f, Art.Palette, "THEMES", () => App.I.OpenThemes());
            Tile(0f, Art.Stats, "STATS", () => App.I.OpenStats());
            Tile(280f, Art.Gear, "SETTINGS", () => App.I.OpenSettings());

            _streak = UI.Button(_chrome, 190f, 96f, UI.Shape.Pill, "0", Art.Flame, () => App.I.OpenStreak(), true, 46f);
            _streak.Rt().Place(1f, 1f, -130f, -90f, 190f, 96f);

            // The ball (and its idle ripple)
            _rippleImg = UI.Img(Rt, Art.ThinRing, Ink.Fg, 0f, "ripple");
            _ripple = _rippleImg.rectTransform;
            _ripple.Place(0.5f, 0.5f, 0f, 0f, 100f, 100f);
            _play = UI.Button(Rt, 100f, 100f, UI.Shape.Circle, null, Art.Play, Play);
            _play.Sound = Snd.Split;
            _ball = _play.Rt();
            _ball.Place(0.5f, 0.5f, 0f, 0f, 100f, 100f);
        }

        void Tile(float x, Sprite icon, string label, System.Action onClick)
        {
            var b = UI.Button(_chrome, 170f, 170f, UI.Shape.Circle, null, icon, onClick, true);
            b.Rt().Place(0.5f, 0f, x, 250f, 170f, 170f);
            var t = UI.Text(_chrome, label, 30f, Ink.Fg, 0.9f);
            t.rectTransform.Place(0.5f, 0f, x, 130f, 280f, 50f);
        }

        void SizeBall(float d)
        {
            _ball.sizeDelta = new Vector2(d, d);
            var icon = _play.IconImage.rectTransform;
            icon.sizeDelta = new Vector2(d * 0.46f, d * 0.46f);
            icon.anchoredPosition = new Vector2(d * 0.025f, 0f);   // optically centre the triangle
        }

        float GameBallSize => 0.95f * UI.UnitsPerWorld;

        protected override void OnShow()
        {
            _starting = false;
            _play.Interactable = true;
            _chromeGroup.alpha = 1f;
            _best.text = Prefs.Best > 0 ? "BEST  " + Prefs.Best : "";

            _streak.Label.text = Streak.Count.ToString();
            float lit = Streak.DoneToday ? 1f : 0.6f;   // dim until today's game is played
            _streak.Label.GetComponent<Tint>().Alpha = lit;
            _streak.IconImage.GetComponent<Tint>().Alpha = lit;
            _streak.Shape.GetComponent<Tint>().Alpha = lit;

            int total = Prefs.TotalScore;
            int next = Themes.NextLocked(total);
            if (next < 0)
            {
                _progress.text = "ALL " + Themes.Count + " THEMES UNLOCKED";
                _barFill.anchorMax = Vector2.one;
            }
            else
            {
                int from = Themes.Requirement(next - 1), to = Themes.Requirement(next);
                _progress.text = "NEXT THEME IN " + (to - total) + " JUGGLES";
                float k = Mathf.Clamp01((total - from) / (float)(to - from));
                _barFill.anchorMax = new Vector2(0f, 1f);
                Tween.Run((_barFill, 1), _barFill, 0.8f, t => _barFill.anchorMax = new Vector2(k * t, 1f), Ease.OutCubic, 0.3f);
            }

            for (int i = 0; i < _chrome.childCount; i++) PopIn(_chrome.GetChild(i), 0.03f * i, 0.7f);
            Canvas.ForceUpdateCanvases();
            float d = GameBallSize * BallScale;
            SizeBall(d);
            _ball.localScale = Vector3.zero;
            _ball.ScaleTo(Vector3.one, 0.6f, Ease.OutElastic, 0.1f);
        }

        void Update()
        {
            if (_starting) return;
            float t = Time.unscaledTime;

            // Sit exactly where the game ball will start (world centre).
            _ball.anchoredPosition = UI.WorldToLocal(Vector3.zero, Rt);
            // Breathe, and send out a ripple now and then.
            float d = GameBallSize * BallScale;
            float breathe = Prefs.ReduceMotion ? 1f : 1f + Mathf.Sin(t * 2.6f) * 0.035f;
            SizeBall(d * breathe);

            _rippleT += Time.unscaledDeltaTime;
            float k = Mathf.Repeat(_rippleT, 2.2f) / 1.4f;
            _ripple.anchoredPosition = _ball.anchoredPosition;
            if (k <= 1f && !Prefs.ReduceMotion)
            {
                float s = d * Mathf.Lerp(1f, 1.7f, Easing.Eval(Ease.OutCubic, k));
                _ripple.sizeDelta = new Vector2(s, s);
                _rippleImg.GetComponent<Tint>().Alpha = 0.5f * (1f - k);
            }
            else _rippleImg.GetComponent<Tint>().Alpha = 0f;
        }

        void Play()
        {
            if (_starting) return;
            _starting = true;
            _play.Interactable = false;
            _rippleImg.GetComponent<Tint>().Alpha = 0f;
            Haptics.Play(Haptics.Strength.Click);

            // Fade the menu, shrink the ball down to the real ball, then hand over.
            Tween.Run((_chromeGroup, 2), _chromeGroup, 0.2f, k => _chromeGroup.alpha = 1f - k);
            float from = GameBallSize * BallScale, to = GameBallSize;
            var icon = _play.IconImage.GetComponent<Tint>();
            Tween.Run((_ball, 9), _ball, 0.3f, k =>
            {
                float s = Mathf.LerpUnclamped(from, to, k);
                SizeBall(s);
                icon.Alpha = 1f - Mathf.Clamp01(k * 3f);
            }, Ease.InBack, 0f, () =>
            {
                icon.Alpha = 1f;
                App.I.BeginRun();
            });
        }
    }

    // ==================================================================== HUD

    public sealed class HudScreen : View
    {
        TextMeshProUGUI _score, _newBest, _tip, _count;
        RectTransform _scoreRt;

        protected override void Build()
        {
            var pause = UI.Button(Rt, 110f, 110f, UI.Shape.Circle, null, Art.Pause, () => App.I.Pause(), true);
            pause.Rt().Place(0f, 1f, 90f, -90f, 110f, 110f);

            // Drawn behind the balls: they flip its colours as they pass over.
            var behind = UI.Node("behind", Rt);
            UI.Fill(behind);
            var canvas = behind.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = Ball.BehindOrder;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2 | AdditionalCanvasShaderChannels.TexCoord3;

            _score = UI.Text(behind, "0", 230f, Ink.Fg, 0.6f);
            _scoreRt = _score.rectTransform.Place(0.5f, 0.5f, 0f, 560f, 900f, 280f);

            _newBest = UI.Text(behind, "NEW BEST!", 46f, Ink.Fg, 0.9f);
            _newBest.rectTransform.Place(0.5f, 0.5f, 0f, 400f, 800f, 70f);
            _newBest.gameObject.AddComponent<Wave>();

            _tip = UI.Text(behind, "TAP THE BALL", 50f, Ink.Fg, 0.9f);
            _tip.rectTransform.Place(0.5f, 0.5f, 0f, -420f, 900f, 80f);
            _tip.gameObject.AddComponent<Wave>();

            _count = UI.Text(Rt, "", 300f);
            _count.rectTransform.Place(0.5f, 0.5f, 0f, -330f, 900f, 380f);
        }

        void OnEnable()
        {
            if (Game.I == null) return;
            Game.I.Scored += OnScored;
            Game.I.BestBeaten += OnBestBeaten;
            Game.I.Countdown += OnCountdown;
        }

        void OnDisable()
        {
            if (Game.I == null) return;
            Game.I.Scored -= OnScored;
            Game.I.BestBeaten -= OnBestBeaten;
            Game.I.Countdown -= OnCountdown;
        }

        /// <summary>3, 2, 1 before a continued run.</summary>
        void OnCountdown(int n)
        {
            _count.gameObject.SetActive(n > 0);
            if (n <= 0) return;
            _count.text = n.ToString();
            PopIn(_count.transform, 0f, 0.3f);
        }

        protected override void OnShow()
        {
            _score.text = "0";
            _newBest.gameObject.SetActive(false);
            _count.gameObject.SetActive(false);
            _tip.gameObject.SetActive(true);
            PopIn(_tip.transform, 0.3f);
            PopIn(_scoreRt, 0.1f);
        }

        void OnScored(bool split)
        {
            _score.text = Game.I.Score.ToString();
            _scoreRt.ScorePunch(split ? 1.6f : 1.35f, split ? 0.3f : 0.2f);
            if (_tip.gameObject.activeSelf)
                _tip.transform.ScaleTo(Vector3.zero, 0.2f, Ease.InBack, 0f, () => _tip.gameObject.SetActive(false));
        }

        void OnBestBeaten()
        {
            _newBest.gameObject.SetActive(true);
            PopIn(_newBest.transform, 0f, 0.2f);
        }
    }

    // ==================================================================== Game over

    public sealed class ResultsScreen : View
    {
        TextMeshProUGUI _title, _score, _best, _caption, _name, _barText;
        RectTransform _panel, _barFill, _swatch, _use, _double, _home, _share, _again;
        Image _swatchOuter, _swatchInner;
        TextMeshProUGUI _swatchMark;
        Pressable _doubleBtn;
        GameResult _r;
        int _shownTheme = -1;
        bool _doubled;

        protected override void Build()
        {
            var cover = UI.Img(Rt, Art.Square, Ink.Bg, 0.9f, "cover");
            UI.Fill(cover.rectTransform, -400f);
            cover.raycastTarget = true;

            _title = UI.Text(Rt, "GAME OVER", 120f);
            _title.rectTransform.Place(0.5f, 1f, 0f, -290f, 1000f, 170f);
            _title.gameObject.AddComponent<Wave>();

            var label = UI.Text(Rt, "SCORE", 42f, Ink.Fg, 0.9f);
            label.rectTransform.Place(0.5f, 1f, 0f, -450f, 600f, 60f);
            _score = UI.Text(Rt, "0", 250f);
            _score.rectTransform.Place(0.5f, 1f, 0f, -620f, 900f, 280f);
            _best = UI.Text(Rt, "", 50f, Ink.Fg, 0.9f);
            _best.rectTransform.Place(0.5f, 1f, 0f, -790f, 940f, 70f);
            _best.enableAutoSizing = true;
            _best.fontSizeMin = 30f;
            _best.fontSizeMax = 50f;

            // Theme progress panel
            _panel = UI.Node("themePanel", Rt).Place(0.5f, 0.5f, 0f, -80f, 900f, 420f);
            var frame = UI.Round(_panel, Ink.Fg, 56f, 0.1f);
            UI.Fill(frame.rectTransform);

            _swatch = UI.Node("swatch", _panel).Place(0f, 0.5f, 150f, 62f, 170f, 170f);
            _swatchOuter = UI.Img(_swatch, Art.Circle, Ink.Fg, 1f, "outer");
            UI.Fill(_swatchOuter.rectTransform);
            _swatchInner = UI.RawImg(_swatch, Art.Circle, Color.black, "inner");
            _swatchInner.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 76f, 76f);
            _swatchMark = UI.Text(_swatch, "?", 100f, Ink.Bg);
            _swatchMark.rectTransform.sizeDelta = new Vector2(170f, 170f);

            _caption = UI.Text(_panel, "", 34f, Ink.Fg, 0.9f);
            _caption.alignment = TextAlignmentOptions.Left;
            _caption.rectTransform.Place(0f, 0.5f, 555f, 100f, 540f, 50f);
            _name = UI.Text(_panel, "", 60f);
            _name.alignment = TextAlignmentOptions.Left;
            _name.rectTransform.Place(0f, 0.5f, 555f, 40f, 540f, 80f);
            _name.enableAutoSizing = true;
            _name.fontSizeMin = 34f;
            _name.fontSizeMax = 60f;

            var bar = UI.Pill(_panel, Ink.Fg, 34f, 0.18f);
            bar.rectTransform.Place(0.5f, 0f, 0f, 115f, 780f, 34f);
            _barFill = UI.Pill(bar.transform, Ink.Fg, 34f).rectTransform;
            _barFill.anchorMin = Vector2.zero;
            _barFill.anchorMax = new Vector2(0f, 1f);
            _barFill.offsetMin = _barFill.offsetMax = Vector2.zero;
            _barText = UI.Text(_panel, "", 30f, Ink.Fg, 0.9f);
            _barText.rectTransform.Place(0.5f, 0f, 0f, 55f, 780f, 50f);

            var use = UI.Button(_panel, 230f, 96f, UI.Shape.Pill, "USE IT", null, UseUnlocked, false, 36f);
            _use = use.Rt().Place(0.5f, 0f, 0f, -80f, 230f, 96f);

            _doubleBtn = UI.Button(Rt, 820f, 130f, UI.Shape.Pill, "DOUBLE YOUR JUGGLES", Art.Video, Double, true, 40f);
            _double = _doubleBtn.Rt().Place(0.5f, 0f, 0f, 460f, 820f, 130f);

            var home = UI.Button(Rt, 170f, 170f, UI.Shape.Circle, null, Art.Home, () => App.I.LeaveResults(false), true);
            _home = home.Rt().Place(0.5f, 0f, -350f, 230f, 170f, 170f);
            var share = UI.Button(Rt, 170f, 170f, UI.Shape.Circle, null, Art.Share, () => ShareCard.Share(_r.Score, _r.NewBest), true);
            _share = share.Rt().Place(0.5f, 0f, -160f, 230f, 170f, 170f);
            var again = UI.Button(Rt, 490f, 170f, UI.Shape.Pill, "PLAY AGAIN", Art.Retry, () => App.I.LeaveResults(true), false, 54f);
            _again = again.Rt().Place(0.5f, 0f, 190f, 230f, 490f, 170f);
        }

        public void Open(GameResult r)
        {
            _r = r;
            _doubled = false;
            Show();

            _title.text = r.NewBest && r.Score > 0 ? "NEW BEST!" : "GAME OVER";
            string near = r.NewBest ? null : Game.NearMiss(r.Score, r.PreviousBest);
            _best.text = near ?? "BEST  " + Mathf.Max(Prefs.Best, r.Score);
            if (near != null) PopIn(_best.transform, 1.1f, 0f);
            else _best.transform.localScale = Vector3.one;
            if (r.StreakBonus > 0)
                Tween.Delay(0.5f, () => { if (Visible) Toast.Show("DAY " + Streak.Count + " STREAK!  +" + r.StreakBonus + " JUGGLES", -130f, 3f); }, true, this);

            // Taps meant for the ball shouldn't press buttons that just appeared.
            Group.blocksRaycasts = false;
            Tween.Delay(0.4f, () => { if (Visible) Group.blocksRaycasts = true; }, true, this);
            _doubleBtn.Interactable = true;
            _doubleBtn.Label.text = "DOUBLE YOUR " + r.Score + " JUGGLES";
            bool canDouble = r.Score > 0 && Themes.NextLocked(r.TotalAfter) >= 0 && Monetization.Instance != null
                             && (Monetization.Instance.RewardedReady || Application.isEditor);
            _double.gameObject.SetActive(canDouble);

            PopIn(_title.transform, 0f, 0.3f);
            PopIn(_panel, 0.25f, 0.8f);
            if (canDouble) PopIn(_double, 0.45f, 0.6f);
            PopIn(_home, 0.35f, 0.4f);
            PopIn(_share, 0.38f, 0.4f);
            PopIn(_again, 0.4f, 0.4f);

            // Score counts up.
            _score.text = "0";
            int target = r.Score;
            Tween.Run((_score, 1), _score, Mathf.Clamp(target / 40f, 0.3f, 1.1f), k =>
            {
                string s = Mathf.RoundToInt(target * k).ToString();
                if (_score.text != s) { _score.text = s; Sfx.Play(Snd.Tick, 1f + k * 0.6f, 0.4f); }
            }, Ease.OutCubic, 0.2f, () =>
            {
                _score.transform.ScorePunch(1.25f, 0.25f);
                if (r.NewBest && r.Score > 0) { Sfx.Play(Snd.NewBest); World.I.Flash(World.Fg, 0.15f); }
            });

            AnimateProgress(r.TotalBefore, r.TotalAfter, 0.6f);

            // Once the celebration has played out, and only if they're still here.
            if (Rating.IsDue(r)) Tween.Delay(2.8f, () => { if (Visible && _r == r) Rating.Ask(); }, true, this);
        }

        /// <summary>Fills the bar from one total to another, celebrating any unlock on the way.</summary>
        void AnimateProgress(int from, int to, float delay)
        {
            _use.gameObject.SetActive(false);
            int nextAtStart = Themes.NextLocked(from);
            int unlockedAfter = Themes.UnlockedCount(to);
            ShowTarget(nextAtStart, false);

            if (nextAtStart < 0) { SetBar(1f); _barText.text = "EVERY THEME UNLOCKED"; return; }

            int lo = Themes.Requirement(nextAtStart - 1), hi = Themes.Requirement(nextAtStart);
            float a = Mathf.Clamp01((from - lo) / (float)(hi - lo));
            bool unlocks = unlockedAfter > nextAtStart;
            float b = unlocks ? 1f : Mathf.Clamp01((to - lo) / (float)(hi - lo));
            SetBar(a);
            _barText.text = (hi - from) + " JUGGLES TO GO";

            Tween.Run((_barFill, 1), _barFill, 0.9f, k =>
            {
                SetBar(Mathf.Lerp(a, b, k));
                int left = Mathf.Max(0, hi - Mathf.RoundToInt(Mathf.Lerp(from, Mathf.Min(to, hi), k)));
                _barText.text = left > 0 ? left + " JUGGLES TO GO" : "UNLOCKED!";
            }, Ease.OutCubic, delay, () =>
            {
                if (!unlocks) return;
                // Show the newest theme unlocked by this run.
                int newest = unlockedAfter - 1;
                ShowTarget(newest, true);
                Sfx.Play(Snd.Unlock);
                Haptics.Play(Haptics.Strength.Heavy);
                _swatch.localScale = Vector3.one * 1.5f;
                _swatch.ScaleTo(Vector3.one, 0.5f, Ease.OutElastic);
                _use.gameObject.SetActive(true);
                PopIn(_use, 0.15f, 0.3f);
                int next = Themes.NextLocked(to);
                if (next >= 0) _barText.text = (Themes.Requirement(next) - to) + " JUGGLES TO THE NEXT ONE";
                else _barText.text = "EVERY THEME UNLOCKED";
                SetBar(next >= 0 ? Mathf.Clamp01((to - Themes.Requirement(next - 1)) / (float)(Themes.Requirement(next) - Themes.Requirement(next - 1))) : 1f);
            });
        }

        void SetBar(float k) => _barFill.anchorMax = new Vector2(Mathf.Clamp01(k), 1f);

        void ShowTarget(int theme, bool unlocked)
        {
            _shownTheme = unlocked ? theme : -1;
            if (theme < 0) { _caption.text = "THEMES"; _name.text = "ALL DONE!"; theme = Themes.Current; unlocked = true; }
            else
            {
                _caption.text = unlocked ? "NEW THEME UNLOCKED!" : "NEXT THEME";
                _name.text = unlocked ? Themes.Names[theme] : "???";
            }
            // A mystery ball in the current theme's ink; an unlocked theme shows its own colours.
            var tint = _swatchOuter.GetComponent<Tint>();
            tint.enabled = !unlocked;
            if (unlocked)
            {
                _swatchOuter.color = Themes.Primary(theme);
                _swatchInner.color = Themes.Secondary(theme);
            }
            else tint.Set(Ink.Fg);
            _swatchInner.gameObject.SetActive(unlocked);
            _swatchMark.gameObject.SetActive(!unlocked);
        }

        void UseUnlocked()
        {
            if (_shownTheme < 0) return;
            Prefs.Theme = _shownTheme;
            Prefs.Save();
            World.I.SetTheme(_shownTheme, 0.6f);
            _use.gameObject.SetActive(false);
            Haptics.Play(Haptics.Strength.Click);
        }

        void Double()
        {
            if (_doubled) return;
            void Give()
            {
                if (_doubled) return;
                _doubled = true;
                int before = Prefs.TotalScore;
                Game.DoubleJuggles(_r);
                _doubleBtn.Label.text = "JUGGLES DOUBLED!";
                _doubleBtn.Interactable = false;
                Sfx.Play(Snd.Split);
                AnimateProgress(before, Prefs.TotalScore, 0.1f);
            }
            var m = Monetization.Instance;
            if (m != null && m.RewardedReady) m.ShowRewarded(Give);
            else if (Application.isEditor) Give();
            else Toast.Show("NO VIDEO AVAILABLE RIGHT NOW");
        }
    }

    // ==================================================================== Themes

    /// <summary>
    /// The original theme browser, rebuilt: swipe or tap the arrows and the whole
    /// screen recolours to preview each theme. Locked themes show in grey.
    /// </summary>
    public sealed class ThemesScreen : View, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        TextMeshProUGUI _counter, _name, _number, _lockText;
        RectTransform _preview, _ball, _shadow, _left, _right, _use, _invert, _content;
        Pressable _useBtn, _invertBtn;
        int _index;
        float _dragX;

        protected override void Build()
        {
            var hit = UI.Img(Rt, Art.Square, Ink.Bg, 0f, "swipe");
            UI.Fill(hit.rectTransform, -400f);
            hit.raycastTarget = true;

            var back = UI.Button(Rt, 110f, 110f, UI.Shape.Circle, null, Art.Back, Close, true);
            back.Rt().Place(0f, 1f, 90f, -90f, 110f, 110f);
            _counter = UI.Text(Rt, "", 38f, Ink.Fg, 0.9f);
            _counter.rectTransform.Place(0.5f, 1f, 0f, -90f, 400f, 60f);

            _content = UI.Node("content", Rt);
            UI.Fill(_content);

            _name = UI.Text(_content, "", 100f);
            _name.rectTransform.Place(0.5f, 0.5f, 0f, 620f, 1000f, 150f);
            _name.enableAutoSizing = true;
            _name.fontSizeMin = 50f;
            _name.fontSizeMax = 100f;

            _preview = UI.Node("preview", _content).Place(0.5f, 0.5f, 0f, 160f, 600f, 600f);
            var shadow = UI.Img(_preview, Art.Circle, Ink.Fg, 0.15f, "shadow");
            _shadow = shadow.rectTransform.Place(0.5f, 0.5f, 0f, -200f, 260f, 40f);
            var ball = UI.Img(_preview, Art.Circle, Ink.Fg, 1f, "ball");
            _ball = ball.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 300f, 300f);
            _number = UI.Text(_ball, "1", 120f, Ink.Bg);
            _number.rectTransform.sizeDelta = new Vector2(300f, 300f);

            _lockText = UI.Text(_content, "", 40f, Ink.Fg, 0.9f);
            _lockText.textWrappingMode = TextWrappingModes.Normal;
            _lockText.rectTransform.Place(0.5f, 0.5f, 0f, -260f, 900f, 140f);

            var left = UI.Button(Rt, 140f, 140f, UI.Shape.Circle, null, Art.Back, () => Step(-1), true);
            _left = left.Rt().Place(0.5f, 0.5f, -400f, 160f, 140f, 140f);
            var right = UI.Button(Rt, 140f, 140f, UI.Shape.Circle, null, Art.Next, () => Step(1), true);
            _right = right.Rt().Place(0.5f, 0.5f, 400f, 160f, 140f, 140f);

            _useBtn = UI.Button(Rt, 560f, 160f, UI.Shape.Pill, "USE", Art.Check, Use, false, 56f);
            _use = _useBtn.Rt().Place(0.5f, 0f, 0f, 400f, 560f, 160f);
            _invertBtn = UI.Button(Rt, 560f, 120f, UI.Shape.Pill, "INVERT COLORS", Art.Invert, ToggleInvert, true, 40f);
            _invert = _invertBtn.Rt().Place(0.5f, 0f, 0f, 220f, 560f, 120f);
        }

        protected override void OnShow()
        {
            _index = Themes.Current;
            Refresh(0);
        }

        void Update()
        {
            // The preview ball bounces like it's being juggled.
            float t = Time.unscaledTime * 2.2f;
            float h = Prefs.ReduceMotion ? 0.3f : Mathf.Abs(Mathf.Sin(t));
            float squash = h < 0.12f ? 1f - (0.12f - h) * 1.2f : 1f;
            _ball.anchoredPosition = new Vector2(0f, h * 120f);
            _ball.localScale = new Vector3(2f - squash, squash, 1f);
            float s = Mathf.Lerp(1f, 0.6f, h);
            _shadow.localScale = new Vector3(s, s, 1f);
        }

        void Step(int dir)
        {
            int next = Mathf.Clamp(_index + dir, 0, Themes.Count - 1);
            if (next == _index) return;
            _index = next;
            Sfx.Play(Snd.Whoosh, 1f + dir * 0.08f, 0.5f);
            Refresh(dir);
        }

        void Refresh(int dir)
        {
            bool unlocked = Themes.Unlocked(_index);
            if (unlocked) World.I.SetTheme(_index, 0.35f);
            else World.I.SetColors(Themes.LockedPrimary, Themes.LockedSecondary, 0.35f);

            _counter.text = (_index + 1) + " / " + Themes.Count;
            _name.text = unlocked ? Themes.Names[_index] : "???";
            _number.text = (_index + 1).ToString();

            if (unlocked) _lockText.text = "";
            else
            {
                bool isNext = _index == Themes.NextLocked(Prefs.TotalScore);
                _lockText.text = isNext
                    ? "THIS THEME UNLOCKS IN\n" + (Themes.Requirement(_index) - Prefs.TotalScore) + " MORE JUGGLES"
                    : "THIS THEME UNLOCKS IN\n??? MORE JUGGLES";
            }

            _left.gameObject.SetActive(_index > 0);
            _right.gameObject.SetActive(_index < Themes.Count - 1);
            _use.gameObject.SetActive(unlocked);
            _invert.gameObject.SetActive(unlocked);
            bool inUse = _index == Themes.Current;
            _useBtn.Label.text = inUse ? "IN USE" : "USE";
            _useBtn.IconImage.gameObject.SetActive(inUse);

            if (dir != 0 && !Prefs.ReduceMotion)
            {
                // Slide the new theme in from the side it came from.
                _content.MoveFromTo(new Vector2(dir * 260f, 0f), Vector2.zero, 0.35f, Ease.OutBack);
            }
        }

        void Use()
        {
            if (!Themes.Unlocked(_index)) return;
            bool changed = Prefs.Theme != _index;
            Prefs.Theme = _index;
            Prefs.Save();
            Refresh(0);
            if (changed)
            {
                Sfx.Play(Snd.Split);
                Haptics.Play(Haptics.Strength.Click);
                _preview.ScorePunch(1.25f, 0.3f);
            }
        }

        void ToggleInvert()
        {
            Prefs.Invert = !Prefs.Invert;
            Prefs.Save();
            Refresh(0);
            _preview.ScorePunch(1.15f, 0.25f);
        }

        void Close()
        {
            // Back to the theme in use (the preview may have been on another).
            World.I.SetTheme(Themes.Current, 0.35f);
            App.I.GoHome();
        }

        public void Back() => Close();

        public void OnBeginDrag(PointerEventData e) => _dragX = 0f;
        public void OnDrag(PointerEventData e) => _dragX += e.delta.x;
        public void OnEndDrag(PointerEventData e)
        {
            float threshold = Screen.width * 0.12f;
            if (_dragX < -threshold) Step(1);
            else if (_dragX > threshold) Step(-1);
        }
    }
}
