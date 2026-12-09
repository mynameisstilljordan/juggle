using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Juggle
{
    // ==================================================================== Home

    public sealed class HomeScreen : View
    {
        readonly List<RectTransform> _letters = new List<RectTransform>();
        TextMeshProUGUI _best, _stars, _streak;
        RectTransform _play, _tiles, _dailyBadge;

        protected override void Build()
        {
            var gear = UI.IconButton(Rt, 120f, Art.Gear, () => App.I.OpenSettings());
            ((RectTransform)gear.transform).Place(0f, 1f, 100f, -100f, 120f, 120f);
            var coins = CoinPill.Make(Rt);
            ((RectTransform)coins.transform).Place(1f, 1f, -180f, -100f, 280f, 96f);

            // Title: one object per letter so each can bounce.
            var title = UI.Node("title", Rt).Place(0.5f, 1f, 0f, -430f, 1000f, 300f);
            const string word = "JUGGLE";
            float size = 210f, x = 0f;
            var widths = new float[word.Length];
            var probe = UI.Text(title, "", size, Color.white);
            for (int i = 0; i < word.Length; i++) { widths[i] = probe.GetPreferredValues(word[i].ToString()).x * 0.92f; x += widths[i]; }
            Destroy(probe.gameObject);
            float cx = -x / 2f;
            for (int i = 0; i < word.Length; i++)
            {
                var t = UI.Text(title, word[i].ToString(), size, Color.white, true, true);
                t.rectTransform.Place(0.5f, 0.5f, cx + widths[i] / 2f, 0f, widths[i] + 40f, 300f);
                cx += widths[i];
                _letters.Add(t.rectTransform);
            }

            _best = UI.Text(Rt, "", 50f, new Color(1, 1, 1, 0.9f), true, true);
            _best.rectTransform.Place(0.5f, 1f, 0f, -620f, 900f, 80f);

            // Bottom: big play + tiles
            var play = UI.Button(Rt, 660f, 220f, Pal.Gold, "PLAY", Art.Play, () => App.I.PlayEndless(), 96f, Pal.Ink);
            _play = (RectTransform)play.transform;
            _play.Place(0.5f, 0f, 0f, 600f, 660f, 220f);

            _tiles = UI.Node("tiles", Rt).Place(0.5f, 0f, 0f, 300f, 900f, 260f);
            _stars = Tile(_tiles, -290f, Art.Grid, "LEVELS", Pal.Blue, () => App.I.OpenLevels());
            _streak = Tile(_tiles, 0f, Art.Flame, "DAILY", Pal.Red, () => App.I.OpenDaily());
            Tile(_tiles, 290f, Art.Bag, "SHOP", Pal.Purple, () => App.I.OpenShop());

            // Badge on daily
            var badge = UI.Img(_tiles, Art.Circle, Pal.Gold, "badge");
            badge.rectTransform.Place(0.5f, 0.5f, 85f, 110f, 64f, 64f);
            var bang = UI.Text(badge.transform, "!", 46f, Pal.Ink);
            bang.rectTransform.sizeDelta = new Vector2(64f, 64f);
            _dailyBadge = badge.rectTransform;
        }

        TextMeshProUGUI Tile(Transform parent, float x, Sprite icon, string label, Color color, System.Action onClick)
        {
            var b = UI.Button(parent, 230f, 210f, color, null, icon, onClick, 0f, Color.white, false);
            ((RectTransform)b.transform).Place(0.5f, 0.5f, x, 30f, 230f, 210f);
            var t = UI.Text(parent, label, 40f, Color.white, true, true);
            t.rectTransform.Place(0.5f, 0.5f, x, -110f, 280f, 60f);
            // small corner caption inside the tile (stars / streak)
            var cap = UI.Text(b.transform.Find("face"), "", 34f, Color.white, true, true);
            cap.rectTransform.Place(0.5f, 0f, 0f, 34f, 220f, 50f);
            return cap;
        }

        protected override void OnShow()
        {
            var d = Save.Data;
            _best.text = d.best > 0 ? "BEST  " + d.best : "TAP THE BALLS. DON'T LET THEM DROP.";
            _stars.text = Save.TotalStars + "/" + Levels.Count * 3;
            _streak.text = d.dailyStreak > 0 ? d.dailyStreak + " DAY" + (d.dailyStreak == 1 ? "" : "S") : "";
            _dailyBadge.gameObject.SetActive(Save.DailyAvailable);

            PopIn(_play, 0.05f);
            for (int i = 0; i < _tiles.childCount; i++) PopIn(_tiles.GetChild(i), 0.12f + i * 0.04f);
            for (int i = 0; i < _letters.Count; i++) PopIn(_letters[i], i * 0.05f, 0.2f);
        }

        void Update()
        {
            float t = Time.unscaledTime;
            for (int i = 0; i < _letters.Count; i++)
            {
                var l = _letters[i];
                var p = l.anchoredPosition;
                l.anchoredPosition = new Vector2(p.x, Mathf.Sin(t * 3f - i * 0.7f) * 16f);
                l.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 2.2f - i * 0.9f) * 4f);
            }
            float pulse = 1f + Mathf.Sin(t * 4f) * 0.025f;
            if (_play.localScale.x > 0.98f) _play.localScale = new Vector3(pulse, pulse, 1f);
            if (_dailyBadge.gameObject.activeSelf) _dailyBadge.localScale = Vector3.one * (1f + Mathf.Abs(Mathf.Sin(t * 3f)) * 0.15f);
        }
    }

    // ==================================================================== Level map

    public sealed class LevelsScreen : View
    {
        static readonly Color[] WorldColors =
        {
            Pal.Hex("FF4D6D"), Pal.Hex("FF9F1C"), Pal.Hex("8D99AE"), Pal.Hex("2EC4B6"), Pal.Hex("E63946"), Pal.Hex("9B5DE5"), Pal.Hex("3A86FF"),
        };

        sealed class TileRef { public Pressable Button; public TextMeshProUGUI Number; public Image Lock; public Image[] Stars; public int Index; }

        readonly List<TileRef> _tileRefs = new List<TileRef>();
        readonly List<TextMeshProUGUI> _worldStars = new List<TextMeshProUGUI>();
        ScrollRect _scroll;
        RectTransform _content;
        TextMeshProUGUI _total;
        const float TileW = 172f, TileH = 190f, Gap = 22f, HeaderH = 190f, WorldGap = 70f;

        protected override void Build()
        {
            var back = UI.IconButton(Rt, 120f, Art.Back, () => App.I.GoHome());
            ((RectTransform)back.transform).Place(0f, 1f, 100f, -100f, 120f, 120f);
            var title = UI.Text(Rt, "LEVELS", 80f, Color.white, true, true);
            title.rectTransform.Place(0.5f, 1f, 0f, -100f, 600f, 110f);

            var starPill = UI.Pill(Rt, new Color(0f, 0f, 0f, 0.25f), 96f, "stars");
            starPill.rectTransform.Place(1f, 1f, -180f, -100f, 280f, 96f);
            UI.Icon(starPill.transform, Art.Star, Pal.Gold, 70f).rectTransform.Place(0f, 0.5f, 52f, 2f, 70f, 70f);
            _total = UI.Text(starPill.transform, "0", 46f, Color.white, true, true);
            _total.alignment = TextAlignmentOptions.Right;
            _total.rectTransform.Place(1f, 0.5f, -125f, 2f, 200f, 90f);

            var viewport = UI.Node("viewport", Rt);
            UI.Fill(viewport);
            viewport.offsetMax = new Vector2(0f, -200f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);

            _content = UI.Node("content", viewport);
            _content.anchorMin = new Vector2(0f, 1f);
            _content.anchorMax = new Vector2(1f, 1f);
            _content.pivot = new Vector2(0.5f, 1f);
            _content.anchoredPosition = Vector2.zero;

            _scroll = viewport.gameObject.AddComponent<ScrollRect>();
            _scroll.content = _content;
            _scroll.viewport = viewport;
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Elastic;
            _scroll.decelerationRate = 0.12f;
            _scroll.scrollSensitivity = 40f;

            float y = -30f;
            float gridW = TileW * 5 + Gap * 4;
            for (int w = 0; w < Levels.WorldNames.Length; w++)
            {
                Color wc = WorldColors[w % WorldColors.Length];
                var header = UI.Round(_content, new Color(0f, 0f, 0f, 0.18f), 40f, "world" + w);
                header.rectTransform.anchorMin = header.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                header.rectTransform.pivot = new Vector2(0.5f, 1f);
                header.rectTransform.anchoredPosition = new Vector2(0f, y);
                header.rectTransform.sizeDelta = new Vector2(gridW + 60f, HeaderH + TileH * 2 + Gap + 50f);

                var num = UI.Text(header.transform, "WORLD " + (w + 1), 34f, Pal.A(Color.white, 0.75f), true);
                num.alignment = TextAlignmentOptions.Left;
                num.rectTransform.Place(0f, 1f, 260f, -50f, 460f, 50f);
                var name = UI.Text(header.transform, Levels.WorldNames[w], 62f, Color.white, true, true);
                name.alignment = TextAlignmentOptions.Left;
                name.rectTransform.Place(0f, 1f, 360f, -110f, 660f, 80f);
                var ws = UI.Text(header.transform, "", 40f, Pal.Gold, true, true);
                ws.alignment = TextAlignmentOptions.Right;
                ws.rectTransform.Place(1f, 1f, -150f, -80f, 240f, 60f);
                _worldStars.Add(ws);

                for (int i = 0; i < Levels.PerWorld; i++)
                {
                    int index = w * Levels.PerWorld + i;
                    int col = i % 5, row = i / 5;
                    float tx = -gridW / 2f + TileW / 2f + col * (TileW + Gap);
                    float ty = -HeaderH - TileH / 2f - row * (TileH + Gap);
                    _tileRefs.Add(MakeTile(header.transform, index, wc, tx, ty));
                }
                y -= HeaderH + TileH * 2 + Gap + 50f + WorldGap;
            }
            _content.sizeDelta = new Vector2(0f, -y + 200f);
        }

        TileRef MakeTile(Transform parent, int index, Color color, float x, float y)
        {
            var r = new TileRef { Index = index };
            r.Button = UI.Button(parent, TileW, TileH, color, null, null, () => App.I.OpenLevelIntro(Levels.Get(index)), 0f, null, false);
            var rt = (RectTransform)r.Button.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            var face = r.Button.transform.Find("face");
            r.Number = UI.Text(face, (index + 1).ToString(), 70f, Color.white, true, true);
            r.Number.rectTransform.Place(0.5f, 0.5f, 0f, 18f, TileW, 90f);
            r.Lock = UI.Icon(face, Art.Lock, new Color(1, 1, 1, 0.8f), 70f);
            r.Lock.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            r.Stars = new Image[3];
            for (int s = 0; s < 3; s++)
            {
                r.Stars[s] = UI.Icon(face, Art.Star, Color.white, 40f);
                r.Stars[s].rectTransform.Place(0.5f, 0f, (s - 1) * 42f, 36f + (s == 1 ? 6f : 0f), 40f, 40f);
            }
            return r;
        }

        protected override void OnShow()
        {
            int unlocked = Save.UnlockedLevel;
            _total.text = Save.TotalStars.ToString();
            foreach (var r in _tileRefs)
            {
                int stars = Save.Stars(r.Index);
                bool locked = r.Index > unlocked;
                Color wc = WorldColors[(r.Index / Levels.PerWorld) % WorldColors.Length];
                r.Button.Interactable = !locked;
                r.Button.SetColor(locked ? new Color(0.55f, 0.55f, 0.62f, 0.85f) : wc);
                r.Number.gameObject.SetActive(!locked);
                r.Lock.gameObject.SetActive(locked);
                for (int s = 0; s < 3; s++)
                {
                    r.Stars[s].gameObject.SetActive(!locked);
                    r.Stars[s].color = s < stars ? Pal.Gold : new Color(0f, 0f, 0f, 0.25f);
                }
                r.Button.transform.localScale = Vector3.one;
            }
            for (int w = 0; w < _worldStars.Count; w++)
            {
                int s = 0;
                for (int i = 0; i < Levels.PerWorld; i++) s += Save.Stars(w * Levels.PerWorld + i);
                _worldStars[w].text = s + " / " + Levels.PerWorld * 3;
            }

            // Scroll so the newest level is in view.
            int target = Mathf.Min(unlocked, Levels.Count - 1);
            var tile = (RectTransform)_tileRefs[target].Button.transform;
            float tileY = -((RectTransform)tile.parent).anchoredPosition.y - tile.anchoredPosition.y;
            float view = _scroll.viewport.rect.height;
            _content.anchoredPosition = new Vector2(0f, Mathf.Clamp(tileY - view * 0.4f, 0f, Mathf.Max(0f, _content.sizeDelta.y - view)));
            _scroll.velocity = Vector2.zero;
        }

        void Update()
        {
            // The next level to beat breathes.
            int target = Save.UnlockedLevel;
            if (target >= _tileRefs.Count) return;
            var t = _tileRefs[target].Button.transform;
            float s = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.05f;
            t.localScale = new Vector3(s, s, 1f);
        }
    }

    // ==================================================================== HUD

    public sealed class HudScreen : View
    {
        TextMeshProUGUI _score, _sub, _mult, _comboText, _banner;
        RectTransform _scoreRt, _goalFill, _goalBar, _multRt, _comboFill, _feverBar, _feverFill, _bannerRt;
        Image _feverFillImg, _hand;
        readonly Image[] _pips = new Image[5];
        int _shownScore = -1, _shownPips = -1;
        float _shownMult = 1f;

        protected override void Build()
        {
            var pause = UI.IconButton(Rt, 116f, Art.Pause, () => App.I.Pause());
            ((RectTransform)pause.transform).Place(0f, 1f, 96f, -96f, 116f, 116f);

            _score = UI.Text(Rt, "0", 170f, Color.white, true, true);
            _scoreRt = _score.rectTransform.Place(0.5f, 1f, 0f, -150f, 700f, 200f);

            _sub = UI.Text(Rt, "", 44f, new Color(1, 1, 1, 0.9f), true, true);
            _sub.rectTransform.Place(0.5f, 1f, 0f, -275f, 800f, 60f);

            var bar = UI.Pill(Rt, new Color(0f, 0f, 0f, 0.25f), 26f, "goalBar");
            _goalBar = bar.rectTransform.Place(0.5f, 1f, 0f, -325f, 520f, 26f);
            var fill = UI.Pill(bar.transform, Color.white, 26f, "fill");
            _goalFill = fill.rectTransform;
            _goalFill.anchorMin = Vector2.zero;
            _goalFill.anchorMax = new Vector2(0f, 1f);
            _goalFill.offsetMin = _goalFill.offsetMax = Vector2.zero;

            // perfect pips (fill toward fever)
            for (int i = 0; i < 5; i++)
            {
                _pips[i] = UI.Img(Rt, Art.Circle, new Color(1, 1, 1, 0.25f), "pip");
                _pips[i].rectTransform.Place(0.5f, 1f, (i - 2) * 46f, -380f, 30f, 30f);
            }
            var fb = UI.Pill(Rt, new Color(0f, 0f, 0f, 0.3f), 34f, "fever");
            _feverBar = fb.rectTransform.Place(0.5f, 1f, 0f, -380f, 420f, 34f);
            _feverFillImg = UI.Pill(fb.transform, Pal.Gold, 34f, "fill");
            _feverFill = _feverFillImg.rectTransform;
            _feverFill.anchorMin = Vector2.zero;
            _feverFill.anchorMax = Vector2.one;
            _feverFill.offsetMin = _feverFill.offsetMax = Vector2.zero;
            var fl = UI.Text(fb.transform, "FEVER", 28f, Pal.Ink);
            fl.rectTransform.sizeDelta = new Vector2(420f, 34f);
            _feverBar.gameObject.SetActive(false);

            // multiplier
            var mult = UI.Pill(Rt, Pal.Gold, 100f, "mult");
            _multRt = mult.rectTransform.Place(1f, 1f, -150f, -100f, 200f, 100f);
            _mult = UI.Text(mult.transform, "x1", 60f, Pal.Ink);
            _mult.rectTransform.sizeDelta = new Vector2(200f, 100f);
            var cb = UI.Pill(mult.transform, new Color(0f, 0f, 0f, 0.25f), 14f, "comboBar");
            cb.rectTransform.Place(0.5f, 0f, 0f, -24f, 170f, 14f);
            _comboFill = UI.Pill(cb.transform, Color.white, 14f, "fill").rectTransform;
            _comboFill.anchorMin = Vector2.zero;
            _comboFill.anchorMax = Vector2.one;
            _comboFill.offsetMin = _comboFill.offsetMax = Vector2.zero;
            _comboText = UI.Text(mult.transform, "", 32f, Color.white, true, true);
            _comboText.rectTransform.Place(0.5f, 0f, 0f, -66f, 260f, 50f);

            _banner = UI.Text(Rt, "", 110f, Color.white, true, true);
            _banner.textWrappingMode = TextWrappingModes.Normal;
            _bannerRt = _banner.rectTransform.Place(0.5f, 0.5f, 0f, 260f, 980f, 360f);
            _banner.gameObject.SetActive(false);

            _hand = UI.Icon(Rt, Art.Hand, Color.white, 170f);
            _hand.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            if (Run.I == null) return;
            Run.I.Banner += ShowBanner;
            Run.I.ScoreBumped += Bump;
        }

        void OnDisable()
        {
            if (Run.I == null) return;
            Run.I.Banner -= ShowBanner;
            Run.I.ScoreBumped -= Bump;
        }

        protected override void OnShow()
        {
            _shownScore = -1;
            _shownPips = -1;
            _shownMult = 1f;
            _banner.gameObject.SetActive(false);
            _multRt.localScale = Vector3.zero;
            Refresh();
        }

        void Bump()
        {
            _scoreRt.Punch(0.18f, 0.3f);
        }

        void ShowBanner(string text)
        {
            if (!Visible) return;
            _banner.gameObject.SetActive(true);
            _banner.text = text;
            _banner.fontSize = text.Length > 14 ? 62f : 110f;
            _banner.alpha = 1f;
            _bannerRt.localScale = Vector3.one * 0.3f;
            _bannerRt.localEulerAngles = new Vector3(0, 0, Random.Range(-4f, 4f));
            _bannerRt.ScaleTo(Vector3.one, 0.45f, Ease.OutBack);
            float hold = text.Length > 14 ? 2.4f : 1.1f;
            Tween.Run((_banner, 7), _banner, 0.3f, k => _banner.alpha = 1f - k, Ease.InQuad, hold, () => _banner.gameObject.SetActive(false));
        }

        void Update() => Refresh();

        void Refresh()
        {
            var run = Run.I;
            if (run == null) return;

            if (run.Score != _shownScore)
            {
                _shownScore = run.Score;
                _score.text = run.Score.ToString();
            }

            if (_goalBar.gameObject.activeSelf != (run.Level != null)) _goalBar.gameObject.SetActive(run.Level != null);
            if (run.Level != null)
            {
                _sub.text = run.GoalValue + " / " + run.Level.Target + "  " + run.Level.GoalShort;
                _goalFill.anchorMax = new Vector2(Mathf.Lerp(_goalFill.anchorMax.x, run.GoalProgress01, Time.unscaledDeltaTime * 10f), 1f);
            }
            else
            {
                int best = Mathf.Max(Save.Data.best, 0);
                _sub.text = run.Score > best && best > 0 ? "NEW BEST!" : "BEST " + best;
            }

            // multiplier badge
            float m = run.Multiplier;
            if (!Mathf.Approximately(m, _shownMult))
            {
                bool up = m > _shownMult;
                _shownMult = m;
                _mult.text = "x" + m.ToString("0.#");
                if (m > 1f) { _multRt.localScale = Vector3.one; _multRt.Punch(up ? 0.35f : 0.15f, 0.4f); }
                else _multRt.ScaleTo(Vector3.zero, 0.2f, Ease.InBack);
            }
            _comboFill.anchorMax = new Vector2(run.ComboLeft01, 1f);
            _comboText.text = run.Combo >= 2 ? run.Combo + " COMBO" : "";

            // pips / fever
            bool fever = run.Fever;
            _feverBar.gameObject.SetActive(fever);
            if (fever)
            {
                _feverFill.anchorMax = new Vector2(run.FeverLeft01, 1f);
                _feverFillImg.color = Color.HSVToRGB(Time.unscaledTime * 0.8f % 1f, 0.55f, 1f);
            }
            int pips = fever ? -1 : Mathf.Min(run.PerfectStreak, 5);
            if (pips != _shownPips)
            {
                for (int i = 0; i < 5; i++)
                {
                    _pips[i].gameObject.SetActive(!fever);
                    bool on = i < pips;
                    _pips[i].color = on ? Pal.Gold : new Color(1, 1, 1, 0.25f);
                    if (on && i == pips - 1) _pips[i].transform.Punch(0.6f, 0.3f);
                }
                _shownPips = pips;
            }

            // tutorial hand
            var hint = run.Hint;
            _hand.gameObject.SetActive(hint != null);
            if (hint != null)
            {
                Vector2 p = UI.WorldToCanvas(hint.transform.position, Rt);
                float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) * 30f;
                _hand.rectTransform.anchorMin = _hand.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                _hand.rectTransform.anchoredPosition = p + new Vector2(10f, -90f - bob);
            }
        }
    }
}
