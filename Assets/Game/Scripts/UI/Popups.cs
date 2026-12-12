using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Juggle
{
    // ==================================================================== Pause

    public sealed class PauseModal : Modal
    {
        protected override float CardHeight => 760f;

        protected override void BuildCard()
        {
            Title("PAUSED", -120f, 96f).gameObject.AddComponent<Wave>();

            var resume = UI.Button(Card, 560f, 160f, UI.Shape.Pill, "RESUME", Art.Play, () => App.I.Resume(), false, 56f);
            resume.Rt().Place(0.5f, 1f, 0f, -330f, 560f, 160f);
            var home = UI.Button(Card, 560f, 130f, UI.Shape.Pill, "HOME", Art.Home, () => App.I.QuitToHome(), true, 46f);
            home.Rt().Place(0.5f, 1f, 0f, -510f, 560f, 130f);

            var hint = UI.Text(Card, "THIS RUN WON'T COUNT IF YOU LEAVE", 26f, Ink.Fg, 0.75f);
            hint.rectTransform.Place(0.5f, 0f, 0f, 70f, 760f, 40f);
        }

        protected override void Close() => App.I.Resume();
    }

    // ==================================================================== Stats

    public sealed class StatsModal : Modal
    {
        protected override float CardHeight => 1150f;
        readonly TextMeshProUGUI[] _values = new TextMeshProUGUI[5];
        static readonly string[] Labels = { "BEST SCORE", "GAMES PLAYED", "JUGGLES", "AVERAGE SCORE", "THEMES" };

        protected override void BuildCard()
        {
            Title("STATS", -120f, 96f).gameObject.AddComponent<Wave>();
            for (int i = 0; i < Labels.Length; i++)
            {
                float y = -270f - i * 140f;
                var row = UI.Round(Card, Ink.Fg, 36f, 0.08f);
                row.rectTransform.Place(0.5f, 1f, 0f, y, 740f, 116f);
                var l = UI.Text(row.transform, Labels[i], 36f, Ink.Fg, 0.9f);
                l.alignment = TextAlignmentOptions.Left;
                l.rectTransform.Place(0f, 0.5f, 250f, 0f, 420f, 60f);
                _values[i] = UI.Text(row.transform, "0", 54f);
                _values[i].alignment = TextAlignmentOptions.Right;
                _values[i].rectTransform.Place(1f, 0.5f, -170f, 2f, 300f, 80f);
            }
            var ok = UI.Button(Card, 360f, 130f, UI.Shape.Pill, "OK", null, () => Hide(), false, 52f);
            ok.Rt().Place(0.5f, 0f, 0f, 110f, 360f, 130f);
        }

        protected override void OnShow()
        {
            base.OnShow();
            int games = Prefs.GamesPlayed;
            int[] v =
            {
                Prefs.Best, games, Prefs.Juggles,
                games > 0 ? Mathf.RoundToInt(Prefs.TotalScore / (float)games) : 0,
                Themes.UnlockedCount(Prefs.TotalScore),
            };
            for (int i = 0; i < v.Length; i++)
            {
                var t = _values[i];
                int target = v[i];
                string suffix = i == 4 ? " / " + Themes.Count : "";
                Tween.Run((t, 1), t, 0.6f, k => t.text = Mathf.RoundToInt(target * k) + suffix, Ease.OutCubic, 0.15f + i * 0.06f);
                PopIn(t.transform.parent, 0.05f + i * 0.05f, 0.85f);
            }
        }
    }

    // ==================================================================== Settings

    public sealed class SettingsModal : Modal
    {
        protected override float CardHeight => 1500f;

        const int Rows = 6;
        readonly RectTransform[] _knobs = new RectTransform[Rows];
        readonly Tint[] _tracks = new Tint[Rows];
        readonly Tint[] _knobTints = new Tint[Rows];
        Pressable _removeAds, _privacy;

        protected override void BuildCard()
        {
            Title("SETTINGS", -120f, 90f).gameObject.AddComponent<Wave>();

            string[] names = { "SOUND", "VIBRATION", "INVERT COLORS", "OVERLAP EFFECT", "HIGH CONTRAST", "REDUCE MOTION" };
            Sprite[] icons = { Art.Sound, Art.Vibrate, Art.Invert, Art.Overlap, Art.Eye, Art.Motion };
            var head = UI.Text(Card, "ACCESSIBILITY", 30f, Ink.Fg, 0.75f);
            head.rectTransform.Place(0.5f, 1f, 0f, -722f, 700f, 44f);
            for (int i = 0; i < Rows; i++)
            {
                int n = i;
                float y = -250f - i * 122f - (i > 3 ? 66f : 0f);   // gap for the accessibility heading
                UI.Icon(Card, icons[i], Ink.Fg, 64f).rectTransform.Place(0f, 1f, 110f, y, 64f, 64f);
                var label = UI.Text(Card, names[i], 44f);
                label.alignment = TextAlignmentOptions.Left;
                label.rectTransform.Place(0f, 1f, 410f, y, 460f, 70f);

                var track = UI.Pill(Card, Ink.Fg, 84f);
                track.rectTransform.Place(1f, 1f, -150f, y, 160f, 84f);
                track.raycastTarget = true;
                _tracks[i] = track.GetComponent<Tint>();
                var knob = UI.Img(track.transform, Art.Circle, Ink.Bg, 1f, "knob");
                _knobs[i] = knob.rectTransform.Place(0.5f, 0.5f, 38f, 0f, 64f, 64f);
                _knobTints[i] = knob.GetComponent<Tint>();
                var b = track.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => Toggle(n));
            }

            _removeAds = UI.Button(Card, 680f, 140f, UI.Shape.Pill, "REMOVE ADS", Art.Shield, () => Monetization.Instance?.BuyRemoveAds(), false, 48f);
            _removeAds.Rt().Place(0.5f, 0f, 0f, 345f, 680f, 136f);
            _privacy = UI.Button(Card, 680f, 120f, UI.Shape.Pill, "PRIVACY OPTIONS", null, () => Monetization.Instance?.OpenPrivacy(), true, 40f);
            _privacy.Rt().Place(0.5f, 0f, 0f, 193f, 680f, 116f);

            var ver = UI.Text(Card, "v" + Application.version, 28f, Ink.Fg, 0.75f);
            ver.rectTransform.Place(0.5f, 0f, 0f, 82f, 400f, 50f);
        }

        void Toggle(int i)
        {
            if (i == 0) Prefs.Sound = !Prefs.Sound;
            if (i == 1) { Prefs.Haptics = !Prefs.Haptics; if (Prefs.Haptics) Haptics.Play(Haptics.Strength.Click); }
            if (i == 2) { Prefs.Invert = !Prefs.Invert; World.I.SetTheme(Themes.Current, 0.4f); }
            if (i == 3) Prefs.Overlap = !Prefs.Overlap;
            if (i == 4) { Prefs.HighContrast = !Prefs.HighContrast; World.I.SetTheme(Themes.Current, 0.4f); }
            if (i == 5) Prefs.ReduceMotion = !Prefs.ReduceMotion;
            Prefs.Save();
            Sfx.Play(Snd.Button);
            Refresh(true);
        }

        void Refresh(bool animate)
        {
            bool[] on = { Prefs.Sound, Prefs.Haptics, Prefs.Invert, Prefs.Overlap, Prefs.HighContrast, Prefs.ReduceMotion };
            for (int i = 0; i < Rows; i++)
            {
                // On: filled track, background-coloured knob on the right. Off: faint track, knob left.
                _tracks[i].Alpha = on[i] ? 1f : 0.2f;
                _knobTints[i].Set(on[i] ? Ink.Bg : Ink.Fg);
                var k = _knobs[i];
                float x = on[i] ? 38f : -38f;
                if (animate && !Mathf.Approximately(k.anchoredPosition.x, x)) Tween.Run((k, 1), k, 0.3f, t => k.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-x, x, t), 0f), Ease.OutBack);
                else k.anchoredPosition = new Vector2(x, 0f);
            }

            var m = Monetization.Instance;
            bool removed = m != null && m.AdsRemoved;
            _removeAds.Label.text = removed ? "ADS REMOVED" : m != null && !string.IsNullOrEmpty(m.RemoveAdsPrice) ? "REMOVE ADS  " + m.RemoveAdsPrice : "REMOVE ADS";
            _removeAds.Interactable = !removed && m != null && m.CanBuyRemoveAds;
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
}

namespace Juggle
{
    // ==================================================================== Second chance

    /// <summary>Offered once per run: watch an ad and carry on with the same score.</summary>
    public sealed class ContinueModal : Modal
    {
        const float Seconds = 6f;
        const float TapGuard = 0.6f;   // players are still tapping frantically when this appears

        protected override float CardHeight => 880f;
        TextMeshProUGUI _line;
        RectTransform _bar;
        float _left, _guard;
        bool _answered;

        protected override void BuildCard()
        {
            Title("SECOND CHANCE?", -120f, 74f).gameObject.AddComponent<Wave>();
            _line = UI.Text(Card, "", 42f, Ink.Fg, 0.9f);
            _line.rectTransform.Place(0.5f, 1f, 0f, -245f, 780f, 70f);
            _line.enableAutoSizing = true;
            _line.fontSizeMin = 28f;
            _line.fontSizeMax = 42f;

            var go = UI.Button(Card, 680f, 190f, UI.Shape.Pill, "KEEP GOING", Art.Video, Accept, false, 66f);
            go.Rt().Place(0.5f, 1f, 0f, -410f, 680f, 190f);

            var track = UI.Pill(Card, Ink.Fg, 24f, 0.18f);
            track.rectTransform.Place(0.5f, 1f, 0f, -560f, 600f, 24f);
            _bar = UI.Pill(track.transform, Ink.Fg, 24f).rectTransform;
            _bar.anchorMin = Vector2.zero;
            _bar.anchorMax = Vector2.one;
            _bar.offsetMin = _bar.offsetMax = Vector2.zero;

            var no = UI.Button(Card, 420f, 120f, UI.Shape.Pill, "NO THANKS", null, Decline, true, 42f);
            no.Rt().Place(0.5f, 0f, 0f, 130f, 420f, 120f);
        }

        protected override void OnShow()
        {
            base.OnShow();
            _left = Seconds;
            _guard = TapGuard;
            _answered = false;
            Group.blocksRaycasts = false;
            int score = Game.I.Score, best = Game.I.PreviousBest;
            _line.text = Game.NearMiss(score, best)
                ?? (best > 0 && score > best ? "NEW BEST! HOW FAR CAN YOU GO?" : "PICK UP RIGHT WHERE YOU LEFT OFF AT " + score);
        }

        void Update()
        {
            if (_answered || !Visible) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_guard > 0f)
            {
                _guard -= dt;
                if (_guard <= 0f) Group.blocksRaycasts = true;
            }
            _left -= dt;
            _bar.anchorMax = new Vector2(Mathf.Clamp01(_left / Seconds), 1f);
            if (_left <= 0f) Decline();
        }

        void Accept()
        {
            if (_answered) return;
            _answered = true;
            var m = Monetization.Instance;
            if (m != null && m.RewardedReady) m.ShowRewarded(() => App.I.AcceptContinue(), () => App.I.DeclineContinue());
            else if (Application.isEditor) App.I.AcceptContinue();
            else App.I.DeclineContinue();
        }

        public void Decline()
        {
            if (_answered) return;
            _answered = true;
            App.I.DeclineContinue();
        }

        // A stray tap outside the card shouldn't throw the offer away.
        protected override void Close() { }
    }

    // ==================================================================== Streak

    public sealed class StreakModal : Modal
    {
        protected override float CardHeight => 1060f;
        TextMeshProUGUI _count, _days, _status, _longest;
        readonly Tint[] _dots = new Tint[Streak.MaxStep], _marks = new Tint[Streak.MaxStep];

        protected override void BuildCard()
        {
            Title("DAILY STREAK", -120f, 84f).gameObject.AddComponent<Wave>();
            UI.Icon(Card, Art.Flame, Ink.Fg, 150f).rectTransform.Place(0.5f, 1f, -110f, -310f, 150f, 150f);
            _count = UI.Text(Card, "0", 190f);
            _count.rectTransform.Place(0.5f, 1f, 90f, -315f, 320f, 230f);
            _days = UI.Text(Card, "", 40f, Ink.Fg, 0.9f);
            _days.rectTransform.Place(0.5f, 1f, 0f, -435f, 700f, 60f);

            for (int i = 0; i < Streak.MaxStep; i++)
            {
                float x = (i - (Streak.MaxStep - 1) * 0.5f) * 108f;
                var dot = UI.Img(Card, Art.Circle, Ink.Fg, 0.15f, "day");
                dot.rectTransform.Place(0.5f, 1f, x, -560f, 94f, 94f);
                _dots[i] = dot.GetComponent<Tint>();
                var mark = UI.Text(dot.transform, "+" + Streak.Bonus(i + 1), 32f);
                mark.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 94f, 60f);
                _marks[i] = mark.GetComponent<Tint>();
            }

            _status = UI.Text(Card, "", 36f, Ink.Fg, 0.9f);
            _status.rectTransform.Place(0.5f, 1f, 0f, -700f, 780f, 110f);
            _status.textWrappingMode = TextWrappingModes.Normal;
            _longest = UI.Text(Card, "", 30f, Ink.Fg, 0.75f);
            _longest.rectTransform.Place(0.5f, 1f, 0f, -795f, 780f, 50f);

            var ok = UI.Button(Card, 360f, 130f, UI.Shape.Pill, "OK", null, () => Hide(), false, 52f);
            ok.Rt().Place(0.5f, 0f, 0f, 120f, 360f, 130f);
        }

        protected override void OnShow()
        {
            base.OnShow();
            int count = Streak.Count;
            bool done = Streak.DoneToday;
            _count.text = count.ToString();
            _days.text = count == 1 ? "DAY IN A ROW" : "DAYS IN A ROW";
            for (int i = 0; i < Streak.MaxStep; i++)
            {
                bool filled = i < count;
                _dots[i].Alpha = filled ? 1f : 0.15f;
                _marks[i].Set(filled ? Ink.Bg : Ink.Fg);
                PopIn(_dots[i].transform, 0.1f + i * 0.04f, 0.3f);
            }
            string next = "+" + Streak.Bonus(count + 1) + " JUGGLES";
            _status.text = done ? "DONE FOR TODAY!\nCOME BACK TOMORROW FOR +" + Streak.Bonus(count + 1)
                : count > 0 ? "PLAY A GAME TODAY TO KEEP IT\nAND EARN " + next
                : "PLAY A GAME TODAY TO START\nAND EARN " + next;
            _longest.text = Streak.Longest > 0 ? "LONGEST STREAK  " + Streak.Longest : "";
            PopIn(_count.transform, 0.1f, 0.4f);
        }
    }
}
