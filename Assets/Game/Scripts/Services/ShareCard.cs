using System.IO;
using TMPro;
using UnityEngine;

namespace Juggle
{
    /// <summary>
    /// Draws a score picture in the current theme (off to the side of the game world)
    /// and hands it to Android's share sheet.
    /// </summary>
    public static class ShareCard
    {
        const int W = 1080, H = 1350;
        const string FileName = "juggle-score.png";
        static readonly Vector3 Stage = new Vector3(500f, 0f, 0f);   // far outside the game camera

        public static void Share(int score, bool newBest)
        {
            byte[] png = Render(score, newBest);
            string text = "I scored " + score + " in Juggle! Can you beat it?\nhttps://play.google.com/store/apps/details?id=" + Application.identifier;
#if UNITY_ANDROID && !UNITY_EDITOR
            try { ShareAndroid(png, text); }
            catch (System.Exception e)
            {
                Debug.LogWarning("Share failed: " + e);
                Toast.Show("COULDN'T OPEN SHARING");
            }
#else
            string path = Path.Combine(Application.temporaryCachePath, FileName);
            File.WriteAllBytes(path, png);
            Debug.Log("Share card saved to " + path + "\n" + text);
            Toast.Show("CARD SAVED (EDITOR)");
#endif
        }

        /// <summary>The card as a PNG. 100 canvas units = 1 world unit.</summary>
        public static byte[] Render(int score, bool newBest)
        {
            var root = new GameObject("ShareCard");
            root.transform.position = Stage;
            var rt = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var previous = RenderTexture.active;
            try
            {
                var camGo = new GameObject("cam");
                camGo.transform.SetParent(root.transform, false);
                camGo.transform.localPosition = new Vector3(0f, 0f, -10f);
                var cam = camGo.AddComponent<Camera>();
                cam.enabled = false;
                cam.orthographic = true;
                cam.orthographicSize = H / 200f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = World.Bg;
                cam.targetTexture = rt;

                // One big ball holding the score, smaller ones negating where they cross it.
                Circle(root, 0f, -0.35f, 6.4f);
                Circle(root, -3.2f, 1.75f, 2.3f);
                Circle(root, 3.35f, -2.2f, 2.9f);
                Circle(root, 4.1f, 2.6f, 1.2f);
                Circle(root, -4.2f, -3.1f, 1.3f);

                var canvasGo = new GameObject("canvas", typeof(RectTransform));
                var canvas = canvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = cam;
                canvas.sortingOrder = 50;
                canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2 | AdditionalCanvasShaderChannels.TexCoord3;
                var crt = (RectTransform)canvasGo.transform;
                crt.SetParent(root.transform, false);
                crt.sizeDelta = new Vector2(W, H);
                crt.localScale = Vector3.one * 0.01f;

                Label(crt, "JUGGLE", 150f, Ink.Fg, 520f);
                Label(crt, newBest ? "NEW BEST!" : "I SCORED", 54f, Ink.Bg, 130f);
                var s = Label(crt, score.ToString(), 290f, Ink.Bg, -55f);
                s.rectTransform.sizeDelta = new Vector2(520f, 320f);
                s.enableAutoSizing = true;
                s.fontSizeMin = 80f;
                s.fontSizeMax = 290f;
                Label(crt, "CAN YOU BEAT IT?", 72f, Ink.Fg, -540f);

                Canvas.ForceUpdateCanvases();
                foreach (var t in root.GetComponentsInChildren<TMP_Text>()) t.ForceMeshUpdate();
                cam.Render();

                RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                byte[] png = tex.EncodeToPNG();
                Object.Destroy(tex);
                cam.targetTexture = null;
                return png;
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(root);
                rt.Release();
                Object.Destroy(rt);
            }
        }

        static void Circle(GameObject root, float x, float y, float diameter)
        {
            var go = new GameObject("ball");
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            go.transform.localScale = Vector3.one * diameter;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = Art.BigCircle;
            r.sharedMaterial = World.I.Negate;
            r.sortingOrder = 10 + root.transform.childCount;   // one slot each, see Ball
        }

        static TextMeshProUGUI Label(Transform parent, string text, float size, Ink ink, float y)
        {
            var t = UI.Text(parent, text, size, ink);
            t.rectTransform.Place(0.5f, 0.5f, 0f, y, W - 80f, size * 1.4f);
            return t;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static void ShareAndroid(byte[] png, string text)
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var cacheDir = activity.Call<AndroidJavaObject>("getCacheDir"))
            {
                // Matches res/xml/juggle_share_paths.xml, written by Editor/AndroidManifestSetup.cs.
                string dir = Path.Combine(cacheDir.Call<string>("getAbsolutePath"), "share");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, FileName);
                File.WriteAllBytes(path, png);

                using (var file = new AndroidJavaObject("java.io.File", path))
                using (var provider = new AndroidJavaClass("androidx.core.content.FileProvider"))
                using (var uri = provider.CallStatic<AndroidJavaObject>("getUriForFile", activity, Application.identifier + ".share", file))
                using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                using (var clipClass = new AndroidJavaClass("android.content.ClipData"))
                using (var clip = clipClass.CallStatic<AndroidJavaObject>("newRawUri", "", uri))
                using (var intentClass = new AndroidJavaClass("android.content.Intent"))
                {
                    intent.Call<AndroidJavaObject>("setType", "image/png").Dispose();
                    intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri).Dispose();
                    intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text).Dispose();
                    intent.Call("setClipData", clip);       // gives the share sheet a preview
                    intent.Call<AndroidJavaObject>("addFlags", 1).Dispose();   // FLAG_GRANT_READ_URI_PERMISSION
                    using (var title = new AndroidJavaObject("java.lang.String", "Share your score"))
                    using (var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, title))
                        activity.Call("startActivity", chooser);
                }
            }
        }
#endif
    }
}
