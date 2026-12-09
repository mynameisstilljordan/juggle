using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Juggle
{
    /// <summary>Balls, trails and themes, bought with coins. Themes apply live.</summary>
    public sealed class ShopScreen : View
    {
        sealed class Item
        {
            public string Id, Name; public int Price; public ShopCategory Cat;
            public Pressable Card; public TextMeshProUGUI Status; public Image Coin, Check;
        }

        readonly List<Item> _items = new List<Item>();
        readonly Pressable[] _tabs = new Pressable[3];
        readonly RectTransform[] _pages = new RectTransform[3];
        ScrollRect _scroll;
        ShopCategory _cat;
        Pressable _free;
        const float CardW = 300f, CardH = 360f, Gap = 30f;
        const int FreeCoins = 60;

        protected override void Build()
        {
            var back = UI.IconButton(Rt, 120f, Art.Back, () => App.I.GoHome());
            ((RectTransform)back.transform).Place(0f, 1f, 100f, -100f, 120f, 120f);
            var title = UI.Text(Rt, "SHOP", 80f, Color.white, true, true);
            title.rectTransform.Place(0.5f, 1f, 0f, -100f, 500f, 110f);
            var coins = CoinPill.Make(Rt);
            ((RectTransform)coins.transform).Place(1f, 1f, -180f, -100f, 280f, 96f);

            string[] tabNames = { "BALLS", "TRAILS", "THEMES" };
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                _tabs[i] = UI.Button(Rt, 300f, 110f, Color.white, tabNames[i], null, () => Select((ShopCategory)n), 44f);
                ((RectTransform)_tabs[i].transform).Place(0.5f, 1f, (i - 1) * 320f, -250f, 300f, 110f);
            }

            var viewport = UI.Node("viewport", Rt);
            UI.Fill(viewport);
            viewport.offsetMax = new Vector2(0f, -330f);
            viewport.offsetMin = new Vector2(0f, 230f);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            _scroll = viewport.gameObject.AddComponent<ScrollRect>();
            _scroll.horizontal = false;
            _scroll.viewport = viewport;
            _scroll.decelerationRate = 0.12f;
            _scroll.scrollSensitivity = 40f;

            for (int c = 0; c < 3; c++)
            {
                var page = UI.Node("page" + c, viewport);
                page.anchorMin = new Vector2(0f, 1f);
                page.anchorMax = new Vector2(1f, 1f);
                page.pivot = new Vector2(0.5f, 1f);
                _pages[c] = page;
            }

            foreach (var b in Catalog.Balls) Add(ShopCategory.Ball, b.Id, b.Name, b.Price);
            foreach (var t in Catalog.Trails) Add(ShopCategory.Trail, t.Id, t.Name, t.Price);
            foreach (var t in Catalog.Themes) Add(ShopCategory.Theme, t.Id, t.Name, t.Price);

            for (int c = 0; c < 3; c++)
            {
                int n = 0;
                foreach (var it in _items) if ((int)it.Cat == c) n++;
                int rows = (n + 2) / 3;
                _pages[c].sizeDelta = new Vector2(0f, rows * (CardH + Gap) + 60f);
            }

            _free = UI.Button(Rt, 700f, 160f, Pal.Green, "FREE +" + FreeCoins, Art.Video, FreeCoinsClicked, 60f, Color.white);
            ((RectTransform)_free.transform).Place(0.5f, 0f, 0f, 120f, 700f, 160f);
        }

        void Add(ShopCategory cat, string id, string name, int price)
        {
            int index = 0;
            foreach (var x in _items) if (x.Cat == cat) index++;
            var it = new Item { Id = id, Name = name, Price = price, Cat = cat };
            var page = _pages[(int)cat];
            it.Card = UI.Button(page, CardW, CardH, Color.white, null, null, () => Clicked(it), 0f, null, false);
            var rt = (RectTransform)it.Card.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            int col = index % 3, row = index / 3;
            rt.anchoredPosition = new Vector2((col - 1) * (CardW + Gap), -30f - CardH / 2f - row * (CardH + Gap));
            var face = it.Card.transform.Find("face");

            // Preview
            var preview = UI.Node("preview", face).Place(0.5f, 1f, 0f, -112f, 180f, 180f);
            switch (cat)
            {
                case ShopCategory.Ball:
                {
                    var skin = Catalog.GetBall(id);
                    UI.Img(preview, Art.Circle, Pal.A(Pal.Ink, 0.08f), "shadow").rectTransform.Place(0.5f, 0.5f, 0f, -78f, 130f, 26f);
                    var ball = UI.Img(preview, skin.Sprite, Color.white, "ball");
                    ball.preserveAspect = true;
                    ball.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 156f, 156f);
                    break;
                }
                case ShopCategory.Trail:
                {
                    var tr = Catalog.GetTrail(id);
                    for (int i = 0; i < 7; i++)
                    {
                        float k = i / 6f;
                        Color c = tr.Rainbow ? Color.HSVToRGB(k * 0.85f, 0.7f, 1f) : Color.Lerp(tr.A, tr.B, k);
                        if (tr.Id == "trail_none") c = Pal.A(Pal.Ink, 0.08f * (1f - k));
                        c.a = Mathf.Max(c.a, 0.12f) * (1f - k * 0.6f);
                        float s = Mathf.Lerp(110f, 30f, k) * tr.Width;
                        UI.Img(preview, Art.Circle, c, "dot").rectTransform.Place(0.5f, 0.5f, 60f - k * 160f, -40f + Mathf.Sin(k * 3f) * 60f, s, s);
                    }
                    var ball = UI.Img(preview, Catalog.GetBall(Save.Data.ball).Sprite, Color.white, "ball");
                    ball.rectTransform.Place(0.5f, 0.5f, 60f, -40f, 110f, 110f);
                    break;
                }
                case ShopCategory.Theme:
                {
                    var th = Catalog.GetTheme(id);
                    var sw = UI.Img(preview, Art.Gradient(th.Bottom, th.Top), Color.white, "swatch");
                    sw.rectTransform.Place(0.5f, 0.5f, 0f, 0f, 170f, 170f);
                    sw.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                    sw.sprite = Art.Circle;
                    var grad = UI.Img(sw.transform, Art.Gradient(th.Bottom, th.Top), Color.white, "grad");
                    UI.Fill(grad.rectTransform);
                    UI.Img(sw.transform, Art.Circle, new Color(1, 1, 1, 0.9f), "b").rectTransform.Place(0.5f, 0.5f, -20f, 20f, 70f, 70f);
                    break;
                }
            }

            var label = UI.Text(face, name, 36f, Pal.Ink);
            label.rectTransform.Place(0.5f, 0f, 0f, 115f, CardW - 20f, 50f);
            it.Status = UI.Text(face, "", 40f, Pal.Ink);
            it.Status.rectTransform.Place(0.5f, 0f, 14f, 55f, CardW - 20f, 60f);
            it.Coin = UI.Icon(face, Art.Coin, Pal.Gold, 46f);
            it.Check = UI.Icon(face, Art.Check, Color.white, 60f);
            it.Check.rectTransform.Place(1f, 1f, -40f, -40f, 50f, 50f);
            _items.Add(it);
        }

        string Selected(ShopCategory c) => c == ShopCategory.Ball ? Save.Data.ball : c == ShopCategory.Trail ? Save.Data.trail : Save.Data.theme;

        void Clicked(Item it)
        {
            var d = Save.Data;
            if (Save.Owns(it.Id))
            {
                Equip(it);
                return;
            }
            if (Save.TrySpend(it.Price))
            {
                d.owned.Add(it.Id);
                Save.Write();
                Sfx.Play(Snd.Buy);
                Haptics.Play(Haptics.Strength.Heavy);
                var pos = UI.Cam.ScreenToWorldPoint(RectTransformUtility.WorldToScreenPoint(UI.Cam, it.Card.transform.position));
                Fx.Confetti(pos, 40, 10f);
                it.Card.transform.Punch(0.25f, 0.4f);
                Equip(it);
            }
            else
            {
                it.Card.Shake();
                Sfx.Play(Snd.Denied);
                Toast.Show("NEED " + (it.Price - d.coins) + " MORE COINS");
            }
        }

        void Equip(Item it)
        {
            var d = Save.Data;
            switch (it.Cat)
            {
                case ShopCategory.Ball: d.ball = it.Id; break;
                case ShopCategory.Trail: d.trail = it.Id; break;
                case ShopCategory.Theme: d.theme = it.Id; World.I.SetTheme(Catalog.GetTheme(it.Id)); World.I.Flash(Color.white, 0.4f); break;
            }
            Save.Write();
            Sfx.Play(Snd.Star, 1.1f, 0.7f);
            it.Card.transform.Punch(0.15f, 0.3f);
            Refresh();
        }

        void Select(ShopCategory cat)
        {
            _cat = cat;
            for (int i = 0; i < 3; i++)
            {
                bool on = i == (int)cat;
                _pages[i].gameObject.SetActive(on);
                _tabs[i].SetColor(on ? Pal.Gold : new Color(1f, 1f, 1f, 0.85f));
            }
            _scroll.content = _pages[(int)cat];
            _pages[(int)cat].anchoredPosition = Vector2.zero;
            _scroll.velocity = Vector2.zero;
            int k = 0;
            foreach (var it in _items) if (it.Cat == cat) PopIn(it.Card.transform, 0.02f * k++, 0.8f);
            Refresh();
        }

        void Refresh()
        {
            var d = Save.Data;
            foreach (var it in _items)
            {
                bool owned = Save.Owns(it.Id);
                bool equipped = Selected(it.Cat) == it.Id;
                bool afford = d.coins >= it.Price;
                it.Card.SetColor(equipped ? Pal.Gold : Color.white);
                it.Check.gameObject.SetActive(equipped);
                it.Coin.gameObject.SetActive(!owned);
                if (owned)
                {
                    it.Status.text = equipped ? "EQUIPPED" : "USE";
                    it.Status.color = equipped ? Pal.Ink : Pal.Green;
                    it.Status.rectTransform.anchoredPosition = new Vector2(0f, 55f);
                }
                else
                {
                    it.Status.text = it.Price.ToString();
                    it.Status.color = afford ? Pal.Ink : Pal.Red;
                    float tw = it.Status.GetPreferredValues(it.Status.text).x;
                    it.Status.rectTransform.anchoredPosition = new Vector2(28f, 55f);
                    it.Coin.rectTransform.Place(0.5f, 0f, 28f - tw / 2f - 34f, 57f, 46f, 46f);
                }
            }
            var m = Monetization.Instance;
            _free.gameObject.SetActive(m != null && (m.RewardedReady || Application.isEditor));
        }

        void FreeCoinsClicked()
        {
            void Give()
            {
                Save.AddCoins(FreeCoins);
                Sfx.Play(Snd.Buy);
                Fx.Confetti(new Vector2(0f, World.I.Bottom + 2f), 50, 14f);
                Toast.Show("+" + FreeCoins + " COINS!");
                Refresh();
            }
            var m = Monetization.Instance;
            if (m != null && m.RewardedReady) m.ShowRewarded(Give);
            else if (Application.isEditor) Give();
            else Toast.Show("NO VIDEO AVAILABLE RIGHT NOW");
        }

        void OnEnable() => Monetization.Changed += OnMonetization;
        void OnDisable() => Monetization.Changed -= OnMonetization;
        void OnMonetization() { if (Visible) Refresh(); }

        protected override void OnShow() => Select(_cat);
    }
}
