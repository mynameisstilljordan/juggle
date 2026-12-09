using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Juggle
{
    /// <summary>
    /// Code-built uGUI kit: canvas, fonts and factory helpers. Every screen is made from
    /// these, so the whole game shares one look.
    /// </summary>
    public static class UI
    {
        public static TMP_FontAsset Black, Regular;
        public static Material BlackShadow;
        public static Canvas Canvas;
        public static RectTransform CanvasRt;
        public static RectTransform Root;      // safe-area child; screens go here
        public static Camera Cam;

        public const float RefWidth = 1080f;

        public static void Init(Camera cam)
        {
            Cam = cam;
            Black = Resources.Load<TMP_FontAsset>("Fonts/Poppins-Black SDF");
            Regular = Resources.Load<TMP_FontAsset>("Fonts/Poppins-Regular SDF");

            BlackShadow = new Material(Black.material) { name = "Black Shadow" };
            BlackShadow.EnableKeyword("UNDERLAY_ON");
            BlackShadow.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.28f));
            BlackShadow.SetFloat("_UnderlayOffsetX", 0f);
            BlackShadow.SetFloat("_UnderlayOffsetY", -0.75f);
            BlackShadow.SetFloat("_UnderlaySoftness", 0.15f);
            BlackShadow.SetFloat("_UnderlayDilate", 0.1f);

            var go = new GameObject("UI", typeof(RectTransform));
            Canvas = go.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceCamera;
            Canvas.worldCamera = cam;
            Canvas.planeDistance = 5f;
            Canvas.sortingOrder = 100;
            Canvas.pixelPerfect = false;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefWidth, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = Screen.width / (float)Screen.height > 0.62f ? 1f : 0f; // tablets: fit height
            go.AddComponent<GraphicRaycaster>();
            CanvasRt = (RectTransform)go.transform;

            var safe = Node("Safe", go.transform);
            Fill(safe);
            safe.gameObject.AddComponent<SafeArea>();
            Root = safe;

            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        // ---------------------------------------------------------------- nodes

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Fill(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        /// <summary>Anchors at a point of the parent (0..1), offset by pos, with a fixed size.</summary>
        public static RectTransform Place(this RectTransform rt, float ax, float ay, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>Stretches horizontally across the parent with margins, at a fixed height.</summary>
        public static RectTransform HStretch(this RectTransform rt, float ay, float y, float h, float margin = 0f)
        {
            rt.anchorMin = new Vector2(0f, ay);
            rt.anchorMax = new Vector2(1f, ay);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(-margin * 2f, h);
            return rt;
        }

        // ---------------------------------------------------------------- graphics

        public static Image Img(Transform parent, Sprite sprite, Color color, string name = "img")
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Rounded rectangle with the given corner radius (canvas units).</summary>
        public static Image Round(Transform parent, Color color, float radius, string name = "round")
        {
            var img = Img(parent, Art.RoundRect, color, name);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 48f / Mathf.Max(radius, 1f);
            return img;
        }

        public static Image Pill(Transform parent, Color color, float height, string name = "pill")
        {
            var img = Img(parent, Art.Pill, color, name);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 64f / Mathf.Max(height * 0.5f, 1f);
            return img;
        }

        public static Image Icon(Transform parent, Sprite sprite, Color color, float size)
        {
            var img = Img(parent, sprite, color, "icon");
            img.preserveAspect = true;
            img.rectTransform.sizeDelta = new Vector2(size, size);
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, float size, Color color, bool black = true, bool shadow = false)
        {
            var rt = Node("text", parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = black ? Black : Regular;
            if (shadow && black) t.fontSharedMaterial = BlackShadow;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.characterSpacing = black ? 2f : 0f;
            return t;
        }

        // ---------------------------------------------------------------- buttons

        /// <summary>
        /// Chunky button: coloured face over a darker lip, presses down with a squash.
        /// Pass a label, an icon, or both.
        /// </summary>
        public static Pressable Button(Transform parent, float w, float h, Color color, string label, Sprite icon, Action onClick,
            float fontSize = 0f, Color? ink = null, bool pill = true)
        {
            var root = Node(label ?? "button", parent);
            root.sizeDelta = new Vector2(w, h);
            float lip = Mathf.Clamp(h * 0.09f, 8f, 16f);

            Image lipImg = pill ? Pill(root, Pal.Darker(color, 0.7f), h, "lip") : Round(root, Pal.Darker(color, 0.7f), Mathf.Min(h, w) * 0.28f, "lip");
            Fill(lipImg.rectTransform);
            lipImg.rectTransform.offsetMax = new Vector2(0, -lip);
            lipImg.raycastTarget = true;

            var faceRt = Node("face", root);
            Fill(faceRt);
            faceRt.offsetMin = new Vector2(0, lip);
            Image face = pill ? Pill(faceRt, color, h - lip, "faceImg") : Round(faceRt, color, Mathf.Min(h, w) * 0.28f, "faceImg");
            Fill(face.rectTransform);

            // Glossy top highlight
            var gloss = pill ? Pill(faceRt, new Color(1, 1, 1, 0.18f), (h - lip) * 0.5f, "gloss") : Round(faceRt, new Color(1, 1, 1, 0.16f), Mathf.Min(h, w) * 0.2f, "gloss");
            var g = gloss.rectTransform;
            g.anchorMin = new Vector2(0f, 0.52f);
            g.anchorMax = new Vector2(1f, 1f);
            g.offsetMin = new Vector2(h * 0.12f, 0f);
            g.offsetMax = new Vector2(-h * 0.12f, -h * 0.07f);

            Color textColor = ink ?? (Luma(color) > 0.62f ? Pal.Ink : Color.white);
            TextMeshProUGUI text = null;
            Image iconImg = null;
            float fs = fontSize > 0f ? fontSize : Mathf.Min(h * 0.38f, 72f);

            if (icon != null && label != null)
            {
                float isz = fs * 1.1f;
                iconImg = Icon(faceRt, icon, textColor, isz);
                text = Text(faceRt, label, fs, textColor);
                text.rectTransform.sizeDelta = new Vector2(w, h);
                float tw = text.GetPreferredValues(label).x;
                float total = isz + fs * 0.35f + tw;
                iconImg.rectTransform.anchoredPosition = new Vector2(-total * 0.5f + isz * 0.5f, 0f);
                text.rectTransform.anchoredPosition = new Vector2(total * 0.5f - tw * 0.5f, 0f);
            }
            else if (icon != null)
            {
                iconImg = Icon(faceRt, icon, textColor, Mathf.Min(w, h - lip) * 0.5f);
            }
            else if (label != null)
            {
                text = Text(faceRt, label, fs, textColor);
                text.rectTransform.sizeDelta = new Vector2(w - 20f, h);
            }

            var p = root.gameObject.AddComponent<Pressable>();
            p.Init(faceRt, lip, face, lipImg, text, iconImg, onClick);
            return p;
        }

        /// <summary>Flat round icon button with no lip, for top bars.</summary>
        public static Pressable IconButton(Transform parent, float size, Sprite icon, Action onClick, Color? bg = null)
        {
            return Button(parent, size, size, bg ?? new Color(0f, 0f, 0f, 0.22f), null, icon, onClick, 0f, Color.white, false);
        }

        public static float Luma(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;

        // ---------------------------------------------------------------- coordinates

        public static Vector2 WorldToCanvas(Vector3 world, RectTransform space)
        {
            Vector2 screen = Cam.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(space, screen, Cam, out var local);
            return local;
        }

        public static string Num(int n) => n >= 10000 ? (n / 1000f).ToString(n >= 100000 ? "0" : "0.#") + "K" : n.ToString();
    }

    // ==================================================================== Pressable

    public sealed class Pressable : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerExitHandler
    {
        RectTransform _face;
        float _lip;
        Action _onClick;
        bool _down;
        public Image Face { get; private set; }
        public Image Lip { get; private set; }
        public TextMeshProUGUI Label { get; private set; }
        public Image IconImage { get; private set; }
        public bool Interactable = true;
        public bool Silent;

        public void Init(RectTransform face, float lip, Image faceImg, Image lipImg, TextMeshProUGUI label, Image icon, Action onClick)
        {
            _face = face; _lip = lip; Face = faceImg; Lip = lipImg; Label = label; IconImage = icon; _onClick = onClick;
        }

        public void SetColor(Color c)
        {
            Face.color = c;
            Lip.color = Pal.Darker(c, 0.7f);
        }

        public void SetOnClick(Action a) => _onClick = a;

        public void OnPointerDown(PointerEventData e)
        {
            if (!Interactable) return;
            _down = true;
            Tween.Kill((_face, 5));
            _face.offsetMin = new Vector2(0, _lip * 0.25f);
            _face.offsetMax = new Vector2(0, -_lip * 0.75f);
            transform.ScaleTo(new Vector3(1.04f, 0.94f, 1f), 0.08f, Ease.OutQuad);
            Haptics.Play(Haptics.Strength.Tick);
        }

        public void OnPointerUp(PointerEventData e) => Release();
        public void OnPointerExit(PointerEventData e) { if (_down) Release(); }

        void Release()
        {
            if (!_down) return;
            _down = false;
            float lip = _lip;
            var face = _face;
            Tween.Run((_face, 5), _face, 0.25f, k =>
            {
                face.offsetMin = new Vector2(0, Mathf.LerpUnclamped(lip * 0.25f, lip, k));
                face.offsetMax = new Vector2(0, Mathf.LerpUnclamped(-lip * 0.75f, 0f, k));
            }, Ease.OutBack);
            transform.ScaleTo(Vector3.one, 0.3f, Ease.OutElastic);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!Interactable)
            {
                Sfx.Play(Snd.Denied, 1f, 0.6f);
                Shake();
                return;
            }
            if (!Silent) Sfx.Play(Snd.Click, UnityEngine.Random.Range(0.95f, 1.05f));
            _onClick?.Invoke();
        }

        public void Shake()
        {
            var rt = (RectTransform)transform;
            Vector2 home = rt.anchoredPosition;
            Tween.Run((rt, 6), rt, 0.35f, k => rt.anchoredPosition = home + new Vector2(Mathf.Sin(k * 40f) * (1f - k) * 18f, 0f), Ease.Linear, 0f, () => rt.anchoredPosition = home);
        }
    }

    // ==================================================================== SafeArea

    /// <summary>Keeps content out of notches and the gesture bar.</summary>
    public sealed class SafeArea : MonoBehaviour
    {
        Rect _last;
        Vector2Int _lastSize;

        void Update()
        {
            var sa = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if (sa == _last && size == _lastSize) return;
            _last = sa; _lastSize = size;
            var rt = (RectTransform)transform;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }

    // ==================================================================== Views

    /// <summary>A full-screen layer that can be shown and hidden with a fade.</summary>
    public abstract class View : MonoBehaviour
    {
        public RectTransform Rt { get; private set; }
        public CanvasGroup Group { get; private set; }
        public bool Visible { get; private set; }

        public static T Make<T>(Transform parent = null) where T : View
        {
            var rt = UI.Node(typeof(T).Name, parent != null ? parent : UI.Root);
            UI.Fill(rt);
            var v = rt.gameObject.AddComponent<T>();
            v.Rt = rt;
            v.Group = rt.gameObject.AddComponent<CanvasGroup>();
            v.Build();
            rt.gameObject.SetActive(false);
            return v;
        }

        protected abstract void Build();
        protected virtual void OnShow() { }
        protected virtual void OnHide() { }

        public void Show()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Visible = true;
            Group.interactable = Group.blocksRaycasts = true;
            Group.alpha = 0f;
            Group.FadeTo(1f, 0.18f);
            OnShow();
        }

        public void Hide(bool instant = false)
        {
            if (!Visible) { gameObject.SetActive(false); return; }
            Visible = false;
            Group.interactable = Group.blocksRaycasts = false;
            OnHide();
            if (instant) { gameObject.SetActive(false); return; }
            Group.FadeTo(0f, 0.15f, 0f, () => { if (!Visible) gameObject.SetActive(false); });
        }

        /// <summary>Pops children in one after another.</summary>
        protected static void PopIn(Transform t, float delay, float from = 0.6f)
        {
            t.localScale = Vector3.one * from;
            t.ScaleTo(Vector3.one, 0.45f, Ease.OutBack, delay);
        }
    }

    /// <summary>Dimmed background with a white card that bounces in.</summary>
    public abstract class Modal : View
    {
        protected RectTransform Card;
        protected Image Dim;
        protected virtual float CardHeight => 1100f;
        protected virtual float CardWidth => 900f;
        protected virtual bool TapOutsideCloses => false;

        protected override void Build()
        {
            Dim = UI.Img(Rt, Art.Square, new Color(0.05f, 0.03f, 0.12f, 0.62f), "dim");
            UI.Fill(Dim.rectTransform, -400f);
            Dim.raycastTarget = true;
            if (TapOutsideCloses)
            {
                var b = Dim.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { Sfx.Play(Snd.Click, 0.9f); Hide(); });
            }

            _shadow = UI.Round(Rt, new Color(0f, 0f, 0f, 0.25f), 70f, "shadow").rectTransform;
            _shadow.Place(0.5f, 0.5f, 0f, -20f, CardWidth, CardHeight);
            Card = UI.Round(Rt, Color.white, 70f, "card").rectTransform;
            Card.Place(0.5f, 0.5f, 0f, 0f, CardWidth, CardHeight);
            Card.GetComponent<Image>().raycastTarget = true;
            BuildCard();
        }

        RectTransform _shadow;

        protected abstract void BuildCard();

        protected override void OnShow()
        {
            Card.localScale = Vector3.one * 0.75f;
            Card.ScaleTo(Vector3.one, 0.42f, Ease.OutBack);
            _shadow.localScale = Vector3.one * 0.75f;
            _shadow.ScaleTo(Vector3.one, 0.42f, Ease.OutBack);
            Sfx.Play(Snd.Whoosh, 1.2f, 0.5f);
        }

        protected TextMeshProUGUI Title(string text, float y, float size = 92f, Color? color = null)
        {
            var t = UI.Text(Card, text, size, color ?? Pal.Ink);
            t.rectTransform.Place(0.5f, 1f, 0f, y, CardWidth - 80f, size * 1.3f);
            return t;
        }
    }

    // ==================================================================== Coin counter

    /// <summary>Pill showing the coin balance; counts up when it changes.</summary>
    public sealed class CoinPill : MonoBehaviour
    {
        TextMeshProUGUI _text;
        Image _icon;
        int _shown;
        public RectTransform IconRt => _icon.rectTransform;

        public static CoinPill Make(Transform parent)
        {
            var bg = UI.Pill(parent, new Color(0f, 0f, 0f, 0.25f), 96f, "coins");
            bg.rectTransform.sizeDelta = new Vector2(280f, 96f);
            var c = bg.gameObject.AddComponent<CoinPill>();
            c._icon = UI.Icon(bg.transform, Art.Coin, Pal.Gold, 74f);
            c._icon.rectTransform.Place(0f, 0.5f, 52f, 0f, 74f, 74f);
            c._text = UI.Text(bg.transform, "0", 50f, Color.white, true, true);
            c._text.alignment = TextAlignmentOptions.Right;
            c._text.rectTransform.Place(1f, 0.5f, -130f, 2f, 200f, 90f);
            c._shown = Save.Data.coins;
            c._text.text = UI.Num(c._shown);
            return c;
        }

        void OnEnable()
        {
            Save.Changed += Refresh;
            if (_text != null) { _shown = Save.Data.coins; _text.text = UI.Num(_shown); }
        }

        void OnDisable() => Save.Changed -= Refresh;

        void Refresh()
        {
            int target = Save.Data.coins;
            if (target == _shown) return;
            int from = _shown;
            _shown = target;
            Tween.Run((this, 1), this, 0.6f, k => _text.text = UI.Num(Mathf.RoundToInt(Mathf.Lerp(from, target, k))), Ease.OutCubic);
            _icon.transform.Punch(0.3f, 0.35f);
        }
    }
}
