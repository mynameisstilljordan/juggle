using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Juggle
{
    // ==================================================================== Level intro

    public sealed class LevelIntroModal : Modal
    {
        TextMeshProUGUI _kicker, _title, _goal, _tip, _reward;
        Image[] _stars = new Image[3];
        Image _goalIcon;
        LevelDef _level;
        protected override float CardHeight => 1080f;
        protected override bool TapOutsideCloses => true;

        protected override void BuildCard()
        {
            var close = UI.IconButton(Card, 100f, Art.Close, () => Hide(), new Color(0f, 0f, 0f, 0.08f));
            close.IconImage.color = Pal.Ink;
            ((RectTransform)close.transform).Place(1f, 1f, -80f, -80f, 100f, 100f);

            _kicker = UI.Text(Card, "", 38f, Pal.A(Pal.Ink, 0.5f));
            _kicker.rectTransform.Place(0.5f, 1f, 0f, -100f, 700f, 60f);
            _title = Title("LEVEL 1", -190f, 110f);

            for (int i = 0; i < 3; i++)
            {
                _stars[i] = UI.Icon(Card, Art.Star, Color.white, 90f);
                _stars[i].rectTransform.Place(0.5f, 1f, (i - 1) * 100f, -320f + (i == 1 ? 14f : 0f), 90f, 90f);
            }

            var goalBox = UI.Round(Card, Pal.A(Pal.Ink, 0.06f), 40f, "goal");
            goalBox.rectTransform.Place(0.5f, 1f, 0f, -520f, 780f, 220f);
            _goalIcon = UI.Icon(goalBox.transform, Art.Trophy, Pal.Orange, 120f);
            _goalIcon.rectTransform.Place(0f, 0.5f, 110f, 0f, 120f, 120f);
            _goal = UI.Text(goalBox.transform, "", 54f, Pal.Ink);
            _goal.textWrappingMode = TextWrappingModes.Normal;
            _goal.alignment = TextAlignmentOptions.Left;
            _goal.rectTransform.Place(0f, 0.5f, 450f, 0f, 520f, 200f);

            _tip = UI.Text(Card, "", 38f, Pal.A(Pal.Ink, 0.6f), false);
            _tip.textWrappingMode = TextWrappingModes.Normal;
            _tip.fontStyle = FontStyles.Bold;
            _tip.rectTransform.Place(0.5f, 1f, 0f, -705f, 760f, 110f);

            _reward = UI.Text(Card, "", 40f, Pal.Orange);
            _reward.rectTransform.Place(0.5f, 1f, 0f, -790f, 760f, 60f);

            var go = UI.Button(Card, 560f, 180f, Pal.Gold, "GO!", Art.Play, () =>
            {
                Hide();
                App.I.StartLevel(_level);
            }, 84f, Pal.Ink);
            ((RectTransform)go.transform).Place(0.5f, 0f, 0f, 150f, 560f, 180f);
        }

        public void Open(LevelDef level)
        {
            _level = level;
            if (level.IsDaily)
            {
                _kicker.text = Save.Data.dailyStreak > 0 ? "STREAK: " + Save.Data.dailyStreak + " DAYS" : "NEW EVERY DAY";
                _title.text = "DAILY";
                _reward.text = Save.DailyAvailable ? "REWARD: +" + (50 + Save.Data.dailyStreak * 10) + " COINS" : "DONE TODAY! PLAY FOR FUN";
                foreach (var s in _stars) s.gameObject.SetActive(false);
            }
            else
            {
                _kicker.text = "WORLD " + (level.World + 1) + "  ·  " + Levels.WorldNames[level.World];
                _title.text = "LEVEL " + (level.Index + 1);
                _reward.text = "";
                int got = Save.Stars(level.Index);
                for (int i = 0; i < 3; i++)
                {
                    _stars[i].gameObject.SetActive(true);
                    _stars[i].color = i < got ? Pal.Gold : Pal.A(Pal.Ink, 0.12f);
                }
            }
            _goal.text = level.GoalText;
            _goalIcon.sprite = GoalIcon(level.Goal);
            _tip.text = level.Tip ?? (level.IsDaily ? "ONE TRY PAYS OUT PER DAY. MAKE IT COUNT." : "PERFECT TAPS EARN MORE STARS");
            Show();
        }

        public static Sprite GoalIcon(GoalType g)
        {
            switch (g)
            {
                case GoalType.Score: return Art.Trophy;
                case GoalType.Survive: return Art.Heart;
                case GoalType.Perfects: return Art.Spark;
                case GoalType.Gold: return Art.Coin;
                default: return Art.Hand;
            }
        }
    }

    // ==================================================================== Pause

    public sealed class PauseModal : Modal
    {
        protected override float CardHeight => 980f;
        Pressable[] _toggles = new Pressable[3];

        protected override void BuildCard()
        {
            Title("PAUSED", -130f, 100f);

            var resume = UI.Button(Card, 600f, 190f, Pal.Gold, "RESUME", Art.Play, () => App.I.Resume(), 80f, Pal.Ink);
            ((RectTransform)resume.transform).Place(0.5f, 1f, 0f, -340f, 600f, 190f);

            var retry = UI.Button(Card, 290f, 160f, Pal.Blue, null, Art.Retry, () => App.I.Restart());
            ((RectTransform)retry.transform).Place(0.5f, 1f, -155f, -540f, 290f, 160f);
            var home = UI.Button(Card, 290f, 160f, Pal.Purple, null, Art.Home, () => App.I.QuitToHome());
            ((RectTransform)home.transform).Place(0.5f, 1f, 155f, -540f, 290f, 160f);

            Sprite[] icons = { Art.Sound, Art.Music, Art.Vibrate };
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                _toggles[i] = UI.Button(Card, 170f, 150f, Pal.Green, null, icons[i], () => { Toggle(n); }, 0f, Color.white, false);
                ((RectTransform)_toggles[i].transform).Place(0.5f, 0f, (i - 1) * 200f, 150f, 170f, 150f);
            }
        }

        void Toggle(int i)
        {
            var d = Save.Data;
            if (i == 0) d.sound = !d.sound;
            if (i == 1) d.music = !d.music;
            if (i == 2) { d.haptics = !d.haptics; if (d.haptics) Haptics.Play(Haptics.Strength.Click); }
            Save.Write();
            RefreshToggles();
        }

        void RefreshToggles()
        {
            var d = Save.Data;
            bool[] on = { d.sound, d.music, d.haptics };
            for (int i = 0; i < 3; i++) _toggles[i].SetColor(on[i] ? Pal.Green : new Color(0.7f, 0.7f, 0.75f));
        }

        protected override void OnShow()
        {
            base.OnShow();
            RefreshToggles();
        }
    }

    // ==================================================================== Revive

    public sealed class ReviveModal : Modal
    {
        protected override float CardHeight => 1000f;
        Image _ring;
        TextMeshProUGUI _count;
        RectTransform _noThanks;
        float _timeLeft;
        bool _waitingForAd, _done;
        const float Countdown = 6f;

        protected override void BuildCard()
        {
            Title("SAVE IT?", -130f, 100f);
            var sub = UI.Text(Card, "WATCH A SHORT VIDEO TO KEEP GOING", 36f, Pal.A(Pal.Ink, 0.55f));
            sub.rectTransform.Place(0.5f, 1f, 0f, -220f, 800f, 60f);

            var track = UI.Img(Card, Art.Ring, Pal.A(Pal.Ink, 0.08f), "track");
            track.rectTransform.Place(0.5f, 1f, 0f, -430f, 300f, 300f);
            _ring = UI.Img(Card, Art.Ring, Pal.Red, "ring");
            _ring.rectTransform.Place(0.5f, 1f, 0f, -430f, 300f, 300f);
            _ring.type = Image.Type.Filled;
            _ring.fillMethod = Image.FillMethod.Radial360;
            _ring.fillOrigin = (int)Image.Origin360.Top;
            _ring.fillClockwise = false;
            _count = UI.Text(Card, "5", 140f, Pal.Ink);
            _count.rectTransform.Place(0.5f, 1f, 0f, -430f, 300f, 200f);

            var revive = UI.Button(Card, 640f, 190f, Pal.Green, "REVIVE", Art.Video, OnRevive, 80f, Color.white);
            ((RectTransform)revive.transform).Place(0.5f, 0f, 0f, 290f, 640f, 190f);

            var no = UI.Text(Card, "NO THANKS", 42f, Pal.A(Pal.Ink, 0.45f));
            no.raycastTarget = true;
            _noThanks = no.rectTransform.Place(0.5f, 0f, 0f, 120f, 500f, 100f);
            var b = no.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(Decline);
        }

        protected override void OnShow()
        {
            base.OnShow();
            _timeLeft = Countdown;
            _waitingForAd = false;
            _done = false;
            _noThanks.gameObject.SetActive(false);
            Tween.Delay(1.4f, () => { if (Visible) { _noThanks.gameObject.SetActive(true); PopIn(_noThanks, 0f); } }, true, this);
        }

        void Update()
        {
            if (!Visible || _waitingForAd || _done) return;
            _timeLeft -= Time.unscaledDeltaTime;
            _ring.fillAmount = Mathf.Clamp01(_timeLeft / Countdown);
            int shown = Mathf.CeilToInt(Mathf.Max(_timeLeft, 0f));
            if (_count.text != shown.ToString())
            {
                _count.text = shown.ToString();
                _count.transform.Punch(0.3f, 0.25f);
                if (shown > 0) Sfx.Play(Snd.Tick, 1.4f, 0.6f);
            }
            if (_timeLeft <= 0f) Decline();
        }

        void OnRevive()
        {
            if (_done) return;
            var m = Monetization.Instance;
            if (m != null && m.RewardedReady)
            {
                _waitingForAd = true;
                m.ShowRewarded(Accept, () => { _waitingForAd = false; Decline(); });
            }
            else if (Application.isEditor) Accept();
            else { Toast.Show("NO VIDEO AVAILABLE RIGHT NOW"); Decline(); }
        }

        void Accept()
        {
            if (_done) return;
            _done = true;
            Hide();
            App.I.Revived();
        }

        void Decline()
        {
            if (_done) return;
            _done = true;
            Hide();
            Run.I.DeclineRevive();
        }
    }

    // ==================================================================== Results

    public sealed class ResultsModal : Modal
    {
        protected override float CardHeight => 1420f;
        protected override float CardWidth => 920f;

        TextMeshProUGUI _title, _scoreLabel, _score, _coins, _progressText, _bestLine;
        readonly TextMeshProUGUI[] _statValues = new TextMeshProUGUI[3];
        readonly Image[] _stars = new Image[3];
        RectTransform _starsRow, _crown, _progress, _progressFill, _doubleRt;
        Pressable _primary, _double;
        RunResult _r;
        bool _doubled;

        protected override void BuildCard()
        {
            _title = Title("GAME OVER", -120f, 96f);

            _starsRow = UI.Node("stars", Card).Place(0.5f, 1f, 0f, -290f, 600f, 200f);
            for (int i = 0; i < 3; i++)
            {
                _stars[i] = UI.Icon(_starsRow, Art.Star, Pal.A(Pal.Ink, 0.1f), i == 1 ? 190f : 150f);
                _stars[i].rectTransform.anchoredPosition = new Vector2((i - 1) * 180f, i == 1 ? 20f : -10f);
            }
            _crown = UI.Icon(Card, Art.Crown, Pal.Gold, 160f).rectTransform;
            _crown.Place(0.5f, 1f, 0f, -280f, 160f, 160f);
            _bestLine = UI.Text(Card, "", 46f, Pal.A(Pal.Ink, 0.4f));
            _bestLine.rectTransform.Place(0.5f, 1f, 0f, -270f, 700f, 70f);

            _scoreLabel = UI.Text(Card, "SCORE", 40f, Pal.A(Pal.Ink, 0.45f));
            _scoreLabel.rectTransform.Place(0.5f, 1f, 0f, -430f, 600f, 60f);
            _score = UI.Text(Card, "0", 170f, Pal.Ink);
            _score.rectTransform.Place(0.5f, 1f, 0f, -540f, 800f, 190f);

            var bar = UI.Pill(Card, Pal.A(Pal.Ink, 0.08f), 40f, "progress");
            _progress = bar.rectTransform.Place(0.5f, 1f, 0f, -660f, 640f, 40f);
            _progressFill = UI.Pill(bar.transform, Pal.Orange, 40f, "fill").rectTransform;
            _progressFill.anchorMin = Vector2.zero;
            _progressFill.anchorMax = new Vector2(0.5f, 1f);
            _progressFill.offsetMin = _progressFill.offsetMax = Vector2.zero;
            _progressText = UI.Text(bar.transform, "", 30f, Pal.Ink);
            _progressText.rectTransform.Place(0.5f, 0.5f, 0f, -50f, 640f, 50f);

            string[] labels = { "JUGGLES", "PERFECTS", "BEST COMBO" };
            for (int i = 0; i < 3; i++)
            {
                var box = UI.Round(Card, Pal.A(Pal.Ink, 0.05f), 30f, "stat");
                box.rectTransform.Place(0.5f, 1f, (i - 1) * 270f, -810f, 250f, 160f);
                _statValues[i] = UI.Text(box.transform, "0", 64f, Pal.Ink);
                _statValues[i].rectTransform.Place(0.5f, 0.5f, 0f, 18f, 240f, 80f);
                var l = UI.Text(box.transform, labels[i], 26f, Pal.A(Pal.Ink, 0.5f));
                l.rectTransform.Place(0.5f, 0.5f, 0f, -45f, 240f, 40f);
            }

            var coinBox = UI.Round(Card, Pal.A(Pal.Gold, 0.22f), 50f, "coinsBox");
            coinBox.rectTransform.Place(0.5f, 1f, 0f, -1000f, 800f, 150f);
            UI.Icon(coinBox.transform, Art.Coin, Pal.Gold, 96f).rectTransform.Place(0f, 0.5f, 90f, 0f, 96f, 96f);
            _coins = UI.Text(coinBox.transform, "+0", 76f, Pal.Ink);
            _coins.alignment = TextAlignmentOptions.Left;
            _coins.rectTransform.Place(0f, 0.5f, 310f, 0f, 300f, 120f);
            _double = UI.Button(coinBox.transform, 270f, 116f, Pal.Green, "x2", Art.Video, DoubleCoins, 56f, Color.white);
            _doubleRt = ((RectTransform)_double.transform).Place(1f, 0.5f, -160f, 4f, 270f, 116f);

            var home = UI.Button(Card, 240f, 180f, Pal.Purple, null, Art.Home, () => App.I.LeaveResults(false));
            ((RectTransform)home.transform).Place(0.5f, 0f, -300f, 150f, 240f, 180f);
            _primary = UI.Button(Card, 500f, 180f, Pal.Gold, "RETRY", Art.Retry, () => App.I.LeaveResults(true), 72f, Pal.Ink);
            ((RectTransform)_primary.transform).Place(0.5f, 0f, 120f, 150f, 500f, 180f);
        }

        public void Open(RunResult r)
        {
            _r = r;
            _doubled = false;
            bool level = r.Level != null;

            if (!level) _title.text = r.NewBest ? "NEW BEST!" : "GAME OVER";
            else if (r.Win) _title.text = r.Level.IsDaily ? "DAILY DONE!" : "LEVEL " + (r.Level.Index + 1) + " CLEAR!";
            else _title.text = "SO CLOSE!";
            _title.color = r.Win || r.NewBest ? Pal.Orange : Pal.Ink;

            _starsRow.gameObject.SetActive(level && r.Win && !r.Level.IsDaily);
            _crown.gameObject.SetActive(!level && r.NewBest);
            _bestLine.gameObject.SetActive(!level && !r.NewBest);
            _bestLine.text = "BEST  " + Save.Data.best;
            _progress.gameObject.SetActive(level && !r.Win);
            if (level && !r.Win)
            {
                int v = GoalValueOf(r);
                _progressText.text = v + " / " + r.Level.Target + "  " + r.Level.GoalShort;
                float p = Mathf.Clamp01(v / (float)r.Level.Target);
                _progressFill.anchorMax = new Vector2(0f, 1f);
                Tween.Run((_progressFill, 1), _progressFill, 0.8f, k => _progressFill.anchorMax = new Vector2(Mathf.Max(0.06f, p * k), 1f), Ease.OutCubic, 0.4f);
            }

            _statValues[0].text = r.Juggles.ToString();
            _statValues[1].text = r.Perfects.ToString();
            _statValues[2].text = r.BestCombo.ToString();
            _coins.text = "+" + r.Coins;

            bool canDouble = r.Coins > 0 && Monetization.Instance != null && (Monetization.Instance.RewardedReady || Application.isEditor);
            _doubleRt.gameObject.SetActive(canDouble);

            bool next = level && r.Win && !r.Level.IsDaily && r.Level.Index + 1 < Levels.Count;
            _primary.Label.text = next ? "NEXT" : !level ? "AGAIN" : "RETRY";
            _primary.IconImage.sprite = next ? Art.Play : Art.Retry;

            Show();

            // Score count-up, then stars one by one.
            _score.text = "0";
            int target = r.Score;
            Tween.Run((_score, 1), _score, Mathf.Clamp(target / 60f, 0.4f, 1.2f), k =>
            {
                int v = Mathf.RoundToInt(target * k);
                if (_score.text != v.ToString()) { _score.text = v.ToString(); if (v % 3 == 0) Sfx.Play(Snd.Tick, 1f + k * 0.8f, 0.35f); }
            }, Ease.OutCubic, 0.25f, () =>
            {
                _score.transform.Punch(0.25f, 0.35f);
                if (r.NewBest) { Sfx.Play(Snd.NewBest); Fx.Confetti(new Vector2(0f, World.I.Top - 1f), 70, 12f); }
            });

            if (_starsRow.gameObject.activeSelf)
            {
                for (int i = 0; i < 3; i++)
                {
                    var s = _stars[i];
                    s.color = Pal.A(Pal.Ink, 0.1f);
                    if (i >= r.Stars) continue;
                    int n = i;
                    Tween.Delay(0.5f + i * 0.32f, () =>
                    {
                        if (!Visible) return;
                        s.color = Pal.Gold;
                        s.transform.localScale = Vector3.one * 1.8f;
                        s.transform.ScaleTo(Vector3.one, 0.4f, Ease.OutBack);
                        Sfx.Play(Snd.Star, 1f + n * 0.12f);
                        Haptics.Play(Haptics.Strength.Click);
                    }, true, this);
                }
                Fx.Confetti(new Vector2(0f, World.I.Top - 1f), 60, 12f);
            }
        }

        static int GoalValueOf(RunResult r)
        {
            switch (r.Level.Goal)
            {
                case GoalType.Juggles: return r.Juggles;
                case GoalType.Score: return r.Score;
                case GoalType.Survive: return Mathf.FloorToInt(r.Seconds);
                case GoalType.Perfects: return r.Perfects;
                case GoalType.Gold: return r.GoldTaps;
                default: return 0;
            }
        }

        void DoubleCoins()
        {
            if (_doubled) return;
            void Give()
            {
                if (_doubled) return;
                _doubled = true;
                Save.AddCoins(_r.Coins);
                _coins.text = "+" + _r.Coins * 2;
                _coins.transform.Punch(0.4f, 0.4f);
                Sfx.Play(Snd.Buy);
                _doubleRt.gameObject.SetActive(false);
            }
            var m = Monetization.Instance;
            if (m != null && m.RewardedReady) m.ShowRewarded(Give);
            else if (Application.isEditor) Give();
            else Toast.Show("NO VIDEO AVAILABLE RIGHT NOW");
        }
    }

    // ==================================================================== Settings

    public sealed class SettingsModal : Modal
    {
        protected override float CardHeight => 1260f;
        protected override bool TapOutsideCloses => true;

        readonly RectTransform[] _knobs = new RectTransform[3];
        readonly Image[] _tracks = new Image[3];
        Pressable _removeAds, _privacy;

        protected override void BuildCard()
        {
            var close = UI.IconButton(Card, 100f, Art.Close, () => Hide(), new Color(0f, 0f, 0f, 0.08f));
            close.IconImage.color = Pal.Ink;
            ((RectTransform)close.transform).Place(1f, 1f, -80f, -80f, 100f, 100f);
            Title("SETTINGS", -130f, 90f);

            string[] names = { "SOUND", "MUSIC", "VIBRATION" };
            Sprite[] icons = { Art.Sound, Art.Music, Art.Vibrate };
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                float y = -300f - i * 150f;
                UI.Icon(Card, icons[i], Pal.Ink, 72f).rectTransform.Place(0f, 1f, 130f, y, 72f, 72f);
                var label = UI.Text(Card, names[i], 50f, Pal.Ink);
                label.alignment = TextAlignmentOptions.Left;
                label.rectTransform.Place(0f, 1f, 400f, y, 400f, 80f);

                _tracks[i] = UI.Pill(Card, Pal.Green, 90f, "switch");
                _tracks[i].rectTransform.Place(1f, 1f, -170f, y, 170f, 90f);
                _tracks[i].raycastTarget = true;
                var knob = UI.Img(_tracks[i].transform, Art.Circle, Color.white, "knob");
                _knobs[i] = knob.rectTransform.Place(0.5f, 0.5f, 40f, 0f, 72f, 72f);
                var b = _tracks[i].gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => Toggle(n));
            }

            _removeAds = UI.Button(Card, 700f, 160f, Pal.Pink, "REMOVE ADS", Art.Shield, () => Monetization.Instance?.BuyRemoveAds(), 56f, Color.white);
            ((RectTransform)_removeAds.transform).Place(0.5f, 0f, 0f, 390f, 700f, 160f);
            _privacy = UI.Button(Card, 700f, 130f, Pal.A(Pal.Ink, 0.12f), "PRIVACY OPTIONS", null, () => Monetization.Instance?.OpenPrivacy(), 42f, Pal.Ink);
            ((RectTransform)_privacy.transform).Place(0.5f, 0f, 0f, 220f, 700f, 130f);

            var ver = UI.Text(Card, "v" + Application.version, 30f, Pal.A(Pal.Ink, 0.35f), false);
            ver.rectTransform.Place(0.5f, 0f, 0f, 80f, 400f, 50f);
        }

        void Toggle(int i)
        {
            var d = Save.Data;
            if (i == 0) d.sound = !d.sound;
            if (i == 1) d.music = !d.music;
            if (i == 2) { d.haptics = !d.haptics; if (d.haptics) Haptics.Play(Haptics.Strength.Click); }
            Save.Write();
            Sfx.Play(Snd.Click);
            Refresh(true);
        }

        void Refresh(bool animate)
        {
            var d = Save.Data;
            bool[] on = { d.sound, d.music, d.haptics };
            for (int i = 0; i < 3; i++)
            {
                _tracks[i].color = on[i] ? Pal.Green : Pal.A(Pal.Ink, 0.18f);
                var k = _knobs[i];
                float x = on[i] ? 40f : -40f;
                if (animate) Tween.Run((k, 1), k, 0.25f, t => k.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-x, x, t), 0f), Ease.OutBack);
                else k.anchoredPosition = new Vector2(x, 0f);
            }

            var m = Monetization.Instance;
            bool removed = m != null && m.AdsRemoved;
            _removeAds.Label.text = removed ? "ADS REMOVED" : m != null && !string.IsNullOrEmpty(m.RemoveAdsPrice) ? "REMOVE ADS  " + m.RemoveAdsPrice : "REMOVE ADS";
            _removeAds.Interactable = !removed && m != null && m.CanBuyRemoveAds;
            _removeAds.SetColor(removed ? Pal.Green : Pal.Pink);
            _privacy.gameObject.SetActive(m != null && m.PrivacyOptionsRequired);
        }

        void OnEnable() => Monetization.Changed += OnMonetization;
        void OnDisable() => Monetization.Changed -= OnMonetization;
        void OnMonetization() { if (Visible) Refresh(false); }

        protected override void OnShow()
        {
            base.OnShow();
            Refresh(false);
        }
    }

    // ==================================================================== Welcome back

    public sealed class GiftModal : Modal
    {
        protected override float CardHeight => 1000f;
        TextMeshProUGUI _amount;
        RectTransform _coin;

        protected override void BuildCard()
        {
            Title("WELCOME BACK!", -130f, 84f, Pal.Orange);
            var sub = UI.Text(Card, "JUGGLE GOT A MAKEOVER.\nHERE'S A GIFT FOR YOUR OLD PROGRESS:", 36f, Pal.A(Pal.Ink, 0.6f));
            sub.textWrappingMode = TextWrappingModes.Normal;
            sub.rectTransform.Place(0.5f, 1f, 0f, -260f, 780f, 140f);
            _coin = UI.Icon(Card, Art.Coin, Pal.Gold, 220f).rectTransform;
            _coin.Place(0.5f, 1f, 0f, -480f, 220f, 220f);
            _amount = UI.Text(Card, "+0", 110f, Pal.Ink);
            _amount.rectTransform.Place(0.5f, 1f, 0f, -680f, 700f, 140f);
            var ok = UI.Button(Card, 560f, 170f, Pal.Gold, "COLLECT", null, () =>
            {
                Sfx.Play(Snd.Buy);
                Fx.Confetti(new Vector2(0f, World.I.Top - 1f), 60, 12f);
                Save.Data.migrationGift = 0;
                Save.Write();
                Hide();
            }, 72f, Pal.Ink);
            ((RectTransform)ok.transform).Place(0.5f, 0f, 0f, 150f, 560f, 170f);
        }

        public void Open(int amount)
        {
            _amount.text = "+" + amount;
            Show();
        }

        void Update()
        {
            if (Visible) _coin.localEulerAngles = new Vector3(0f, Mathf.Sin(Time.unscaledTime * 3f) * 25f, Mathf.Sin(Time.unscaledTime * 2f) * 6f);
        }
    }

    // ==================================================================== Toast

    public static class Toast
    {
        static TextMeshProUGUI _text;
        static RectTransform _bg;

        public static void Show(string message)
        {
            if (_bg == null)
            {
                var img = UI.Pill(UI.Root, new Color(0.08f, 0.06f, 0.14f, 0.88f), 110f, "toast");
                _bg = img.rectTransform;
                _text = UI.Text(_bg, "", 40f, Color.white);
                UI.Fill(_text.rectTransform);
            }
            _bg.SetAsLastSibling();
            _text.text = message;
            float w = _text.GetPreferredValues(message).x + 120f;
            _bg.Place(0.5f, 1f, 0f, -300f, Mathf.Min(w, 1000f), 110f);
            _bg.gameObject.SetActive(true);
            _bg.localScale = Vector3.one * 0.6f;
            _bg.ScaleTo(Vector3.one, 0.35f, Ease.OutBack);
            var bg = _bg;
            Tween.Run((bg, 2), bg, 0.25f, k => bg.localScale = Vector3.one * (1f - k), Ease.InBack, 1.8f, () => bg.gameObject.SetActive(false));
        }
    }
}
