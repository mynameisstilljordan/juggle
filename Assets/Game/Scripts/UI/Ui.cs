using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Juggle
{
    /// <summary>
    /// Code-built uGUI kit in the original two-colour style: everything is drawn in the
    /// theme's background (Bg) or ink (Fg) colour and recolours live with the theme.
    /// </summary>
    public static class UI
    {
        public static TMP_FontAsset Font;
        public static Canvas Canvas;
        public static RectTransform CanvasRt;
        public static RectTransform Root;      // safe-area child; screens go here
        public static Camera Cam;

        public static void Init(Camera cam)
        {
            Cam = cam;
            Font = Resources.Load<TMP_FontAsset>("Fonts/Poppins-Black SDF");

            var go = new GameObject("UI", typeof(RectTransform));
            Canvas = go.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceCamera;
            Canvas.worldCamera = cam;
            Canvas.planeDistance = 5f;
            Canvas.sortingOrder = 100;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            _scaler = scaler;
            FitScaler();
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

        static CanvasScaler _scaler;

        /// <summary>Phones fit the width; tablets and unfolded foldables fit the height.</summary>
        public static void FitScaler()
        {
            _scaler.matchWidthOrHeight = Screen.width / (float)Screen.height > 0.5625f ? 1f : 0f;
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

        /// <summary>Anchors at a point of the parent (0..1), offset by (x, y), with a fixed size.</summary>
        public static RectTransform Place(this RectTransform rt, float ax, float ay, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Rt(this Component c) => (RectTransform)c.transform;

        // ---------------------------------------------------------------- graphics

        public static Image Img(Transform parent, Sprite sprite, Ink ink, float alpha = 1f, string name = "img")
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            Tint.Add(img, ink, alpha);
            return img;
        }

        /// <summary>An image with a fixed colour (not tied to the theme), e.g. theme swatches.</summary>
        public static Image RawImg(Transform parent, Sprite sprite, Color color, string name = "raw")
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Image Pill(Transform parent, Ink ink, float height, float alpha = 1f, bool outline = false)
        {
            var img = Img(parent, outline ? Art.PillLine : Art.Pill, ink, alpha, "pill");
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 64f / Mathf.Max(height * 0.5f, 1f);
            return img;
        }

        public static Image Round(Transform parent, Ink ink, float radius, float alpha = 1f)
        {
            var img = Img(parent, Art.RoundRect, ink, alpha, "round");
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 48f / Mathf.Max(radius, 1f);
            return img;
        }

        public static Image Icon(Transform parent, Sprite sprite, Ink ink, float size, float alpha = 1f)
        {
            var img = Img(parent, sprite, ink, alpha, "icon");
            img.preserveAspect = true;
            img.rectTransform.sizeDelta = new Vector2(size, size);
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, float size, Ink ink = Ink.Fg, float alpha = 1f)
        {
            var rt = Node("text", parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.characterSpacing = 2f;
            Tint.Add(t, ink, alpha);
            return t;
        }

        // ---------------------------------------------------------------- buttons

        public enum Shape { Circle, Pill }

        /// <summary>
        /// Flat button. Filled: an ink shape with background-coloured content.
        /// Outline: an ink outline with ink content. Pass a label, an icon, or both.
        /// </summary>
        public static Pressable Button(Transform parent, float w, float h, Shape shape, string label, Sprite icon, Action onClick,
            bool outline = false, float fontSize = 0f)
        {
            var root = Node(label ?? "button", parent);
            root.sizeDelta = new Vector2(w, h);

            var face = Node("face", root);
            Fill(face);
            Image bg;
            if (shape == Shape.Circle) bg = Img(face, outline ? Art.Ring : Art.Circle, Ink.Fg, 1f, "shape");
            else bg = Pill(face, Ink.Fg, h, 1f, outline);
            Fill(bg.rectTransform);
            bg.raycastTarget = true;

            Ink content = outline ? Ink.Fg : Ink.Bg;
            float fs = fontSize > 0f ? fontSize : Mathf.Min(h * 0.36f, 64f);
            TextMeshProUGUI text = null;
            Image iconImg = null;

            if (icon != null && label != null)
            {
                iconImg = Icon(face, icon, content, fs * 1.05f);
                text = Text(face, label, fs, content);
                text.rectTransform.sizeDelta = new Vector2(w, h);
            }
            else if (icon != null)
            {
                iconImg = Icon(face, icon, content, Mathf.Min(w, h) * 0.46f);
            }
            else if (label != null)
            {
                text = Text(face, label, fs, content);
                text.rectTransform.sizeDelta = new Vector2(w - 20f, h);
                text.rectTransform.anchoredPosition = new Vector2(0f, 2f);
            }

            var p = root.gameObject.AddComponent<Pressable>();
            p.Init(face, bg, text, iconImg, onClick);
            return p;
        }

        // ---------------------------------------------------------------- helpers

        /// <summary>Canvas units per world unit (for matching UI to the play field).</summary>
        public static float UnitsPerWorld => CanvasRt.rect.height / World.ViewHeight;

        public static Vector2 WorldToLocal(Vector3 world, RectTransform space)
        {
            Vector2 screen = Cam.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(space, screen, Cam, out var local);
            return local;
        }
    }

    // ==================================================================== Tint

    /// <summary>Dim is for the layer behind popups: it always darkens, whatever the theme.</summary>
    public enum Ink { Fg, Bg, Dim }

    /// <summary>Keeps a graphic in the live theme colour (with its own alpha).</summary>
    public sealed class Tint : MonoBehaviour
    {
        public Ink Ink;
        public float Alpha = 1f;
        Graphic _g;
        int _version = -1;
        float _lastAlpha = -1f;

        public static Tint Add(Graphic g, Ink ink, float alpha = 1f)
        {
            var t = g.gameObject.GetComponent<Tint>();
            if (t == null) t = g.gameObject.AddComponent<Tint>();
            t._g = g;
            t.Ink = ink;
            t.Alpha = alpha;
            t.Apply();
            return t;
        }

        public void Set(Ink ink, float alpha = 1f) { Ink = ink; Alpha = alpha; Apply(); }

        void LateUpdate()
        {
            if (_version != World.ColorVersion || !Mathf.Approximately(_lastAlpha, Alpha)) Apply();
        }

        void Apply()
        {
            if (_g == null) _g = GetComponent<Graphic>();
            _version = World.ColorVersion;
            _lastAlpha = Alpha;
            if (Ink == Ink.Dim)
            {
                bool darkTheme = Themes.Luminance(World.Bg) < Themes.Luminance(World.Fg);
                var dim = darkTheme ? Color.Lerp(World.Bg, Color.black, 0.65f) : World.Fg;
                dim.a = darkTheme ? 0.8f : Alpha;
                _g.color = dim;
                return;
            }
            var c = Ink == Ink.Fg ? World.Fg : World.Bg;
            c.a = Prefs.HighContrast && Alpha >= 0.55f ? 1f : Alpha;   // no faded text
            _g.color = c;
        }
    }

    // ==================================================================== Pressable

    public sealed class Pressable : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerExitHandler
    {
        RectTransform _face;
        Action _onClick;
        bool _down;
        public Image Shape { get; private set; }
        public TextMeshProUGUI Label { get; private set; }
        public Image IconImage { get; private set; }
        public bool Interactable = true;
        public Snd Sound = Snd.Button;

        public void Init(RectTransform face, Image shape, TextMeshProUGUI label, Image icon, Action onClick)
        {
            _face = face; Shape = shape; Label = label; IconImage = icon; _onClick = onClick;
            LayoutContent();
        }

        string _laidOutText;
        bool _laidOutIcon;

        void LateUpdate() => LayoutContent();

        /// <summary>Keeps icon + label centred as a pair, whenever either one changes.</summary>
        void LayoutContent()
        {
            if (Label == null || IconImage == null) return;
            bool icon = IconImage.gameObject.activeSelf;
            if (Label.text == _laidOutText && icon == _laidOutIcon) return;
            _laidOutText = Label.text;
            _laidOutIcon = icon;
            float isz = icon ? IconImage.rectTransform.sizeDelta.x : 0f;
            float gap = icon ? Label.fontSize * 0.4f : 0f;
            float tw = Label.GetPreferredValues(Label.text).x;
            float total = isz + gap + tw;
            IconImage.rectTransform.anchoredPosition = new Vector2((isz - total) * 0.5f, 0f);
            Label.rectTransform.anchoredPosition = new Vector2((total - tw) * 0.5f, 2f);
        }

        public void SetOnClick(Action a) => _onClick = a;

        public void OnPointerDown(PointerEventData e)
        {
            if (!Interactable) return;
            _down = true;
            _face.ScaleTo(new Vector3(0.9f, 0.9f, 1f), 0.08f, Ease.OutQuad);
            Haptics.Play(Haptics.Strength.Tick);
        }

        public void OnPointerUp(PointerEventData e) => Release();
        public void OnPointerExit(PointerEventData e) { if (_down) Release(); }

        void Release()
        {
            if (!_down) return;
            _down = false;
            _face.ScaleTo(Vector3.one, 0.45f, Ease.OutElastic);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!Interactable) { Shake(); return; }
            Sfx.Play(Sound, UnityEngine.Random.Range(0.97f, 1.03f));
            _onClick?.Invoke();
        }

        public void Shake()
        {
            var rt = _face;
            Tween.Run((rt, 6), rt, 0.35f, k => rt.anchoredPosition = new Vector2(Mathf.Sin(k * 40f) * (1f - k) * 16f, 0f), Ease.Linear, 0f, () => rt.anchoredPosition = Vector2.zero);
        }
    }

    // ==================================================================== Wave

    /// <summary>The original menu effect: each letter hops in a gentle wave.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class Wave : MonoBehaviour
    {
        public float Amplitude = 0.08f;   // fraction of the font size
        public float Frequency = 1f;      // hops per second
        public float Spread = 0.08f;      // phase delay between letters, in cycles

        TMP_Text _text;
        Vector3[][] _rest;
        bool _dirty = true, _rebuilding;

        void Awake() => _text = GetComponent<TMP_Text>();

        void OnEnable()
        {
            TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
            _dirty = true;
        }

        void OnDisable()
        {
            TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
            if (_text != null) _text.ForceMeshUpdate();
        }

        void OnTextChanged(UnityEngine.Object changed)
        {
            if (!_rebuilding && changed == _text) _dirty = true;
        }

        void LateUpdate()
        {
            if (_dirty) Cache();
            var info = _text.textInfo;
            if (info.characterCount == 0) return;

            float height = Prefs.ReduceMotion ? 0f : Amplitude * _text.fontSize;
            float time = Time.unscaledTime * Frequency;
            for (int i = 0; i < info.characterCount; i++)
            {
                var c = info.characterInfo[i];
                if (!c.isVisible) continue;
                float phase = Mathf.Repeat(time - i * Spread, 1f);
                var offset = new Vector3(0f, height * Mathf.Sin(phase * Mathf.PI), 0f);
                var rest = _rest[c.materialReferenceIndex];
                var verts = info.meshInfo[c.materialReferenceIndex].vertices;
                for (int v = 0; v < 4; v++) verts[c.vertexIndex + v] = rest[c.vertexIndex + v] + offset;
            }
            for (int m = 0; m < info.meshInfo.Length; m++)
            {
                if (info.meshInfo[m].mesh == null) continue;
                info.meshInfo[m].mesh.vertices = info.meshInfo[m].vertices;
                _text.UpdateGeometry(info.meshInfo[m].mesh, m);
            }
        }

        void Cache()
        {
            _rebuilding = true;
            _text.ForceMeshUpdate();
            _rebuilding = false;
            _dirty = false;
            var meshes = _text.textInfo.meshInfo;
            if (_rest == null || _rest.Length != meshes.Length) _rest = new Vector3[meshes.Length][];
            for (int m = 0; m < meshes.Length; m++)
            {
                var src = meshes[m].vertices;
                if (src == null) { _rest[m] = Array.Empty<Vector3>(); continue; }
                if (_rest[m] == null || _rest[m].Length != src.Length) _rest[m] = new Vector3[src.Length];
                Array.Copy(src, _rest[m], src.Length);
            }
        }
    }

    // ==================================================================== Punch

    public static class PunchExt
    {
        /// <summary>The original score punch: swell to <paramref name="peak"/> and back.</summary>
        public static void ScorePunch(this Transform t, float peak = 1.35f, float duration = 0.2f)
        {
            if (Prefs.ReduceMotion) { Tween.Kill((t, 0)); t.localScale = Vector3.one; return; }
            Tween.Run((t, 0), t, duration, k => t.localScale = Vector3.one * Mathf.LerpUnclamped(1f, peak, Mathf.Sin(k * Mathf.PI)), Ease.Linear, 0f, () => t.localScale = Vector3.one);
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
            if (Screen.width <= 0 || Screen.height <= 0) return;
            UI.FitScaler();
            // Mid-rotation or while unfolding, the safe area can briefly belong to the old screen.
            if (sa.width <= 0f || sa.height <= 0f || sa.xMax > Screen.width + 1f || sa.yMax > Screen.height + 1f)
                sa = new Rect(0f, 0f, Screen.width, Screen.height);
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }

    // ==================================================================== Views

    /// <summary>A full-screen layer with animated show and hide.</summary>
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
            Group.FadeTo(1f, 0.2f);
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

        /// <summary>Pops an element in after a delay.</summary>
        protected static void PopIn(Transform t, float delay, float from = 0.5f)
        {
            if (Prefs.ReduceMotion) { Tween.Kill((t, 0)); t.localScale = Vector3.one; return; }
            t.localScale = Vector3.one * from;
            t.ScaleTo(Vector3.one, 0.5f, Ease.OutBack, delay);
        }

        /// <summary>Slides an element up into place while it pops in.</summary>
        protected static void RiseIn(RectTransform t, float delay, float distance = 80f)
        {
            Vector2 home = t.anchoredPosition;
            t.MoveFromTo(home - new Vector2(0f, distance), home, 0.5f, Ease.OutBack, delay);
        }
    }

    /// <summary>
    /// A card in the background colour over an ink-tinted dim, bouncing in from below.
    /// </summary>
    public abstract class Modal : View
    {
        protected RectTransform Card;
        protected virtual float CardHeight => 1000f;
        protected virtual float CardWidth => 860f;

        protected override void Build()
        {
            var dim = UI.Img(Rt, Art.Square, Ink.Dim, 0.55f, "dim");
            UI.Fill(dim.rectTransform, -400f);
            dim.raycastTarget = true;
            var b = dim.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Sfx.Play(Snd.Button, 0.9f); Close(); });

            Card = UI.Round(Rt, Ink.Bg, 64f).rectTransform;
            Card.Place(0.5f, 0.5f, 0f, 0f, CardWidth, CardHeight);
            Card.GetComponent<Image>().raycastTarget = true;
            BuildCard();
        }

        protected abstract void BuildCard();

        protected virtual void Close() => Hide();

        protected override void OnShow()
        {
            if (!Prefs.ReduceMotion)   // otherwise it just fades in
            {
                Card.localScale = Vector3.one * 0.8f;
                Card.ScaleTo(Vector3.one, 0.45f, Ease.OutBack);
                Card.MoveFromTo(new Vector2(0f, -160f), Vector2.zero, 0.45f, Ease.OutBack);
            }
            Sfx.Play(Snd.Whoosh, 1.1f, 0.5f);
        }

        protected TextMeshProUGUI Title(string text, float y, float size = 84f)
        {
            var t = UI.Text(Card, text, size);
            t.rectTransform.Place(0.5f, 1f, 0f, y, CardWidth - 80f, size * 1.3f);
            return t;
        }
    }

    // ==================================================================== Toast

    public static class Toast
    {
        static TextMeshProUGUI _text;
        static RectTransform _bg;

        public static void Show(string message, float y = -260f, float seconds = 1.8f)
        {
            if (_bg == null)
            {
                _bg = UI.Pill(UI.Root, Ink.Fg, 100f).rectTransform;
                _text = UI.Text(_bg, "", 38f, Ink.Bg);
                UI.Fill(_text.rectTransform);
            }
            _bg.SetAsLastSibling();
            _text.text = message;
            float w = _text.GetPreferredValues(message).x + 110f;
            _bg.Place(0.5f, 1f, 0f, y, Mathf.Min(w, 1000f), 100f);
            _bg.gameObject.SetActive(true);
            _bg.localScale = Vector3.one * 0.6f;
            _bg.ScaleTo(Vector3.one, 0.35f, Ease.OutBack);
            var bg = _bg;
            Tween.Run((bg, 2), bg, 0.25f, k => bg.localScale = Vector3.one * (1f - k), Ease.InBack, seconds, () => bg.gameObject.SetActive(false));
        }
    }
}
