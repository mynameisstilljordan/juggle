using System;
using System.Collections.Generic;
using UnityEngine;

namespace Juggle
{
    /// <summary>
    /// Every sprite in the game is drawn here at startup from simple shape tests,
    /// so there are no image files to manage. Shapes are white unless noted, and get tinted.
    /// </summary>
    public static class Art
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        // Coordinates for predicates are normalised: (0,0) centre, ±1 at the edges.
        delegate bool Inside(float x, float y);

        static Sprite Build(string key, int size, Inside inside, float ppu, Vector4 border = default, int ss = 4)
        {
            if (Cache.TryGetValue(key, out var cached)) return cached;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = key };
            var px = new Color32[size * size];
            float inv = 1f / (ss * ss);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < ss; sy++)
                for (int sx = 0; sx < ss; sx++)
                {
                    float u = ((x + (sx + 0.5f) / ss) / size) * 2f - 1f;
                    float v = ((y + (sy + 0.5f) / ss) / size) * 2f - 1f;
                    if (inside(u, v)) hits++;
                }
                px[y * size + x] = new Color32(255, 255, 255, (byte)(255 * hits * inv));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, border);
            s.name = key;
            Cache[key] = s;
            return s;
        }

        static Sprite BuildAlpha(string key, int w, int h, Func<float, float, float> alpha, float ppu)
        {
            if (Cache.TryGetValue(key, out var cached)) return cached;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = key };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w * 2f - 1f, v = (y + 0.5f) / h * 2f - 1f;
                px[y * w + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(alpha(u, v))));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
            s.name = key;
            Cache[key] = s;
            return s;
        }

        // ------------------------------------------------------------ primitives

        /// <summary>Filled circle, 1 world unit across.</summary>
        public static Sprite Circle => Build("circle", 128, (x, y) => x * x + y * y <= 1f, 128);

        /// <summary>Ring, 1 world unit across.</summary>
        public static Sprite Ring => Build("ring", 128, (x, y) => { float r = x * x + y * y; return r <= 1f && r >= 0.72f; }, 128);

        public static Sprite ThinRing => Build("ring_thin", 256, (x, y) => { float r = Mathf.Sqrt(x * x + y * y); return r <= 1f && r >= 0.94f; }, 256);

        /// <summary>Soft radial glow, 1 world unit across.</summary>
        public static Sprite Glow => BuildAlpha("glow", 128, 128, (x, y) => { float d = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)); return d * d; }, 128);

        /// <summary>Rounded rectangle for 9-sliced UI. Corner radius 48px.</summary>
        public static Sprite RoundRect => Build("rrect", 128, (x, y) => RoundBox(x, y, 1f, 1f, 0.75f), 100, new Vector4(56, 56, 56, 56));

        /// <summary>Pill / fully rounded rect for 9-slicing.</summary>
        public static Sprite Pill => Build("pill", 128, (x, y) => RoundBox(x, y, 1f, 1f, 1f), 100, new Vector4(63, 63, 63, 63));

        /// <summary>Pill outline for 9-slicing (same border as <see cref="Pill"/>).</summary>
        public static Sprite PillLine => Build("pill_line", 128, (x, y) => RoundBox(x, y, 1f, 1f, 1f) && !RoundBox(x, y, 0.86f, 0.86f, 0.86f), 100, new Vector4(63, 63, 63, 63));

        public static Sprite Square => Build("square", 8, (x, y) => true, 100, default, 1);

        /// <summary>Vertical 0..1 alpha gradient (bottom transparent), handy for vignettes.</summary>
        public static Sprite FadeUp => BuildAlpha("fadeup", 4, 128, (x, y) => (y + 1f) * 0.5f, 100);

        public static Sprite Vignette => BuildAlpha("vignette", 128, 128, (x, y) =>
        {
            float d = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
            return Mathf.Pow(Mathf.Clamp01((d - 0.55f) / 0.45f), 2f);
        }, 128);

        static bool RoundBox(float x, float y, float hx, float hy, float r)
        {
            float qx = Mathf.Abs(x) - hx + r, qy = Mathf.Abs(y) - hy + r;
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r <= 0f;
        }

        static bool Capsule(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay));
            float dx = pax - bax * h, dy = pay - bay * h;
            return dx * dx + dy * dy <= r * r;
        }

        static bool InPolygon(float x, float y, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > y) != (poly[j].y > y) &&
                    x < (poly[j].x - poly[i].x) * (y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }

        static Vector2[] StarPoly(float outer, float inner, float rot = 90f)
        {
            var p = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = (rot + i * 36f) * Mathf.Deg2Rad;
                float r = i % 2 == 0 ? outer : inner;
                p[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            return p;
        }

        // ------------------------------------------------------------ icons (white, ~1 unit)

        public static Sprite Star => Build("i_star", 128, (x, y) => InPolygon(x, y, StarCache ??= StarPoly(0.98f, 0.45f)), 128);
        static Vector2[] StarCache;

        public static Sprite Play => Build("i_play", 128, (x, y) => InPolygon(x, y, new[] { new Vector2(-0.55f, -0.75f), new Vector2(0.8f, 0f), new Vector2(-0.55f, 0.75f) }), 128);

        public static Sprite Pause => Build("i_pause", 128, (x, y) => RoundBox(x + 0.38f, y, 0.2f, 0.75f, 0.12f) || RoundBox(x - 0.38f, y, 0.2f, 0.75f, 0.12f), 128);

        public static Sprite Close => Build("i_close", 128, (x, y) => Capsule(x, y, -0.6f, -0.6f, 0.6f, 0.6f, 0.17f) || Capsule(x, y, -0.6f, 0.6f, 0.6f, -0.6f, 0.17f), 128);

        public static Sprite Back => Build("i_back", 128, (x, y) => Capsule(x, y, 0.25f, 0.65f, -0.4f, 0f, 0.17f) || Capsule(x, y, -0.4f, 0f, 0.25f, -0.65f, 0.17f), 128);

        public static Sprite Check => Build("i_check", 128, (x, y) => Capsule(x, y, -0.65f, 0.02f, -0.2f, -0.5f, 0.17f) || Capsule(x, y, -0.2f, -0.5f, 0.7f, 0.55f, 0.17f), 128);

        public static Sprite Home => Build("i_home", 128, (x, y) =>
            InPolygon(x, y, new[] { new Vector2(-0.95f, 0.05f), new Vector2(0f, 0.9f), new Vector2(0.95f, 0.05f) }) ||
            (RoundBox(x, y + 0.42f, 0.62f, 0.5f, 0.1f) && !RoundBox(x, y + 0.62f, 0.2f, 0.3f, 0.08f)), 128);

        public static Sprite Retry => Build("i_retry", 128, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float a = Mathf.Atan2(y, x) * Mathf.Rad2Deg;
            bool arc = r < 0.78f && r > 0.46f && !(a > 50f && a < 115f);
            bool head = InPolygon(x, y, new[] { new Vector2(0.1f, 0.98f), new Vector2(0.62f, 0.62f), new Vector2(0.1f, 0.26f) });
            return arc || head;
        }, 128);

        public static Sprite Gear => Build("i_gear", 128, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float a = Mathf.Atan2(y, x);
            float teeth = 0.72f + (Mathf.Cos(a * 8f) > 0.25f ? 0.24f : 0f);
            return r <= teeth && r >= 0.3f;
        }, 128);

        public static Sprite Coin => Build("i_coin", 128, (x, y) =>
        {
            float r = x * x + y * y;
            bool body = r <= 1f && !(r <= 0.62f && r >= 0.48f);
            return body;
        }, 128);

        public static Sprite Lock => Build("i_lock", 128, (x, y) =>
        {
            bool body = RoundBox(x, y + 0.28f, 0.7f, 0.55f, 0.15f) && !Capsule(x, y, 0f, -0.15f, 0f, -0.45f, 0.1f);
            float r = Mathf.Sqrt(x * x + (y - 0.3f) * (y - 0.3f));
            bool shackle = y > 0.25f && r < 0.55f && r > 0.33f;
            return body || shackle;
        }, 128);

        public static Sprite Bag => Build("i_bag", 128, (x, y) =>
        {
            bool body = RoundBox(x, y + 0.2f, 0.78f, 0.66f, 0.18f);
            float r = Mathf.Sqrt(x * x + (y - 0.45f) * (y - 0.45f));
            bool handle = y > 0.42f && r < 0.42f && r > 0.26f;
            return body || handle;
        }, 128);

        public static Sprite Gift => Build("i_gift", 128, (x, y) =>
        {
            bool box = RoundBox(x, y + 0.3f, 0.72f, 0.6f, 0.1f) && Mathf.Abs(x) > 0.1f;
            bool lid = RoundBox(x, y - 0.38f, 0.85f, 0.18f, 0.06f) && Mathf.Abs(x) > 0.1f;
            float lx = x + 0.28f, rx = x - 0.28f, by = y - 0.72f;
            bool bow = (lx * lx / 0.08f + by * by / 0.04f <= 1f) || (rx * rx / 0.08f + by * by / 0.04f <= 1f);
            return box || lid || bow;
        }, 128);

        public static Sprite Grid => Build("i_grid", 128, (x, y) =>
            RoundBox(x + 0.45f, y + 0.45f, 0.36f, 0.36f, 0.1f) || RoundBox(x - 0.45f, y + 0.45f, 0.36f, 0.36f, 0.1f) ||
            RoundBox(x + 0.45f, y - 0.45f, 0.36f, 0.36f, 0.1f) || RoundBox(x - 0.45f, y - 0.45f, 0.36f, 0.36f, 0.1f), 128);

        public static Sprite Video => Build("i_video", 128, (x, y) =>
            (RoundBox(x + 0.18f, y, 0.62f, 0.5f, 0.14f) && !InPolygon(x, y, new[] { new Vector2(-0.35f, -0.25f), new Vector2(0.05f, 0f), new Vector2(-0.35f, 0.25f) }))
            || InPolygon(x, y, new[] { new Vector2(0.48f, 0f), new Vector2(0.95f, -0.42f), new Vector2(0.95f, 0.42f) }), 128);

        public static Sprite Crown => Build("i_crown", 128, (x, y) =>
            InPolygon(x, y, new[] { new Vector2(-0.85f, -0.6f), new Vector2(-0.95f, 0.45f), new Vector2(-0.45f, 0.05f), new Vector2(0f, 0.7f),
                new Vector2(0.45f, 0.05f), new Vector2(0.95f, 0.45f), new Vector2(0.85f, -0.6f) }), 128);

        public static Sprite Bolt => Build("i_bolt", 128, (x, y) =>
            InPolygon(x, y, new[] { new Vector2(0.15f, 0.98f), new Vector2(-0.55f, -0.1f), new Vector2(-0.02f, -0.1f), new Vector2(-0.2f, -0.98f), new Vector2(0.58f, 0.15f), new Vector2(0.05f, 0.15f) }), 128);

        public static Sprite Heart => Build("i_heart", 128, (x, y) =>
        {
            float yy = -y * 1.15f + 0.15f, xx = x * 1.15f;
            float a = xx * xx + yy * yy - 0.6f;
            return a * a * a - xx * xx * yy * yy * yy <= 0f;
        }, 128);

        public static Sprite Flame => Build("i_flame", 128, (x, y) =>
            (Tongue(x, y, 0.05f, -0.97f, 0.97f, 0.7f, 0.2f) || Tongue(x, y, -0.36f, -0.8f, 0.42f, 0.36f, -0.12f))
            && !Tongue(x, y, 0.04f, -0.8f, 0.08f, 0.3f, 0.07f), 128);

        /// <summary>A teardrop from y0 (round) to y1 (pointed), its tip leaning sideways.</summary>
        static bool Tongue(float x, float y, float cx, float y0, float y1, float halfWidth, float lean)
        {
            float t = (y - y0) / (y1 - y0);
            if (t <= 0f || t >= 1f) return false;
            float w = halfWidth * 2.6f * Mathf.Sqrt(t) * (1f - t);
            return Mathf.Abs(x - cx - lean * Mathf.Sin(t * Mathf.PI * 1.5f) * -t) < w;
        }

        public static Sprite Sound => Build("i_sound", 128, (x, y) =>
        {
            bool speaker = RoundBox(x + 0.55f, y, 0.2f, 0.28f, 0.05f) || InPolygon(x, y, new[] { new Vector2(-0.45f, 0.28f), new Vector2(0.05f, 0.7f), new Vector2(0.05f, -0.7f), new Vector2(-0.45f, -0.28f) });
            float r = Mathf.Sqrt((x - 0.05f) * (x - 0.05f) + y * y);
            float a = Mathf.Abs(Mathf.Atan2(y, x - 0.05f)) * Mathf.Rad2Deg;
            bool wave = a < 50f && ((r > 0.35f && r < 0.5f) || (r > 0.65f && r < 0.8f));
            return speaker || wave;
        }, 128);

        public static Sprite Music => Build("i_music", 128, (x, y) =>
        {
            float lx = x + 0.45f, ly = y + 0.55f, rx = x - 0.5f, ry = y + 0.42f;
            bool heads = (lx * lx / 0.09f + ly * ly / 0.05f <= 1f) || (rx * rx / 0.09f + ry * ry / 0.05f <= 1f);
            bool stems = RoundBox(x + 0.2f, y - 0.1f, 0.07f, 0.65f, 0.03f) || RoundBox(x - 0.75f, y - 0.22f, 0.07f, 0.65f, 0.03f);
            bool beam = InPolygon(x, y, new[] { new Vector2(-0.27f, 0.75f), new Vector2(0.82f, 0.88f), new Vector2(0.82f, 0.6f), new Vector2(-0.27f, 0.47f) });
            return heads || stems || beam;
        }, 128);

        public static Sprite Vibrate => Build("i_vibrate", 128, (x, y) =>
        {
            bool phone = RoundBox(x, y, 0.36f, 0.66f, 0.12f) && !RoundBox(x, y, 0.22f, 0.48f, 0.04f);
            bool waves = RoundBox(x + 0.62f, y, 0.06f, 0.35f, 0.04f) || RoundBox(x - 0.62f, y, 0.06f, 0.35f, 0.04f) ||
                         RoundBox(x + 0.85f, y, 0.06f, 0.2f, 0.04f) || RoundBox(x - 0.85f, y, 0.06f, 0.2f, 0.04f);
            return phone || waves;
        }, 128);

        public static Sprite Shield => Build("i_shield", 128, (x, y) =>
            InPolygon(x, y, new[] { new Vector2(0f, 0.95f), new Vector2(0.8f, 0.65f), new Vector2(0.7f, -0.15f), new Vector2(0f, -0.95f), new Vector2(-0.7f, -0.15f), new Vector2(-0.8f, 0.65f) }), 128);

        public static Sprite Hand => Build("i_hand", 128, (x, y) =>
            Capsule(x, y, 0f, -0.1f, 0f, 0.75f, 0.17f) || RoundBox(x - 0.05f, y + 0.45f, 0.48f, 0.45f, 0.25f) ||
            Capsule(x, y, 0.32f, -0.15f, 0.32f, 0.25f, 0.14f) || Capsule(x, y, -0.36f, -0.05f, -0.62f, 0.25f, 0.13f), 128);

        public static Sprite Spark => Build("i_spark", 64, (x, y) => InPolygon(x, y, SparkCache ??= new[] {
            new Vector2(0, 1), new Vector2(0.18f, 0.18f), new Vector2(1, 0), new Vector2(0.18f, -0.18f),
            new Vector2(0, -1), new Vector2(-0.18f, -0.18f), new Vector2(-1, 0), new Vector2(-0.18f, 0.18f) }), 64);
        static Vector2[] SparkCache;

        public static Sprite Trophy => Build("i_trophy", 128, (x, y) =>
        {
            bool cup = y > -0.1f && y < 0.85f && Mathf.Abs(x) < 0.55f * (0.55f + 0.45f * Mathf.Sqrt(Mathf.Clamp01((y + 0.1f) / 0.95f)));
            float hx = Mathf.Abs(x) - 0.62f, hy = y - 0.45f;
            float hr = Mathf.Sqrt(hx * hx + hy * hy);
            bool handles = hr < 0.28f && hr > 0.14f && Mathf.Abs(x) > 0.55f;
            bool stem = RoundBox(x, y + 0.38f, 0.1f, 0.3f, 0.04f);
            bool foot = RoundBox(x, y + 0.82f, 0.45f, 0.13f, 0.06f);
            return cup || handles || stem || foot;
        }, 128);

        // ------------------------------------------------------------ ball face pieces

        public static Sprite EyeWhite => Build("eye_white", 64, (x, y) => x * x + y * y <= 1f, 64);

        /// <summary>A closed "happy" eye arc.</summary>
        public static Sprite EyeHappy => Build("eye_happy", 64, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + (y + 0.35f) * (y + 0.35f));
            return y > -0.35f && r < 0.85f && r > 0.5f;
        }, 64);

        /// <summary>Dizzy X eye.</summary>
        public static Sprite EyeX => Build("eye_x", 64, (x, y) => Capsule(x, y, -0.6f, -0.6f, 0.6f, 0.6f, 0.22f) || Capsule(x, y, -0.6f, 0.6f, 0.6f, -0.6f, 0.22f), 64);

        /// <summary>A circle that stays crisp at share-card size.</summary>
        public static Sprite BigCircle => Build("circle_big", 512, (x, y) => x * x + y * y <= 1f, 512);

        /// <summary>Two discs, blank where they cross.</summary>
        public static Sprite Overlap => Build("i_overlap", 128, (x, y) =>
            Disc(x + 0.36f, y, 0.6f) != Disc(x - 0.36f, y, 0.6f), 128);
        static bool Disc(float x, float y, float r) => x * x + y * y <= r * r;

        /// <summary>An eye.</summary>
        public static Sprite Eye => Build("i_eye", 128, (x, y) =>
            Disc(x, Mathf.Abs(y) + 0.62f, 1.15f) && (!Disc(x, y, 0.4f) || Disc(x, y, 0.2f)), 128);

        /// <summary>A ball with speed lines.</summary>
        public static Sprite Motion => Build("i_motion", 128, (x, y) =>
            Disc(x - 0.4f, y, 0.55f) || Capsule(x, y, -0.9f, 0.4f, -0.35f, 0.4f, 0.09f) ||
            Capsule(x, y, -0.75f, 0f, -0.4f, 0f, 0.09f) || Capsule(x, y, -0.9f, -0.4f, -0.35f, -0.4f, 0.09f), 128);

        public static Sprite Share => Build("i_share", 128, (x, y) =>
            Capsule(x, y, -0.55f, 0f, 0.55f, 0.6f, 0.1f) || Capsule(x, y, -0.55f, 0f, 0.55f, -0.6f, 0.1f) ||
            Node(x, y, -0.55f, 0f) || Node(x, y, 0.55f, 0.6f) || Node(x, y, 0.55f, -0.6f), 128);
        static bool Node(float x, float y, float cx, float cy) => (x - cx) * (x - cx) + (y - cy) * (y - cy) < 0.085f;

        public static Sprite Next => Build("i_next", 128, (x, y) => Capsule(x, y, -0.25f, 0.65f, 0.4f, 0f, 0.17f) || Capsule(x, y, 0.4f, 0f, -0.25f, -0.65f, 0.17f), 128);

        /// <summary>Painter's palette: a blob with a thumb hole and paint dots cut out.</summary>
        public static Sprite Palette => Build("i_palette", 128, (x, y) =>
        {
            bool body = (x * x) / 0.9f + (y * y) / 0.72f <= 1f;
            bool thumb = (x - 0.32f) * (x - 0.32f) + (y + 0.42f) * (y + 0.42f) < 0.05f;
            bool notch = (x - 0.95f) * (x - 0.95f) + (y + 0.15f) * (y + 0.15f) < 0.12f;
            bool dots = Dot(x, y, -0.5f, 0.05f) || Dot(x, y, -0.2f, 0.45f) || Dot(x, y, 0.28f, 0.42f) || Dot(x, y, -0.42f, -0.42f);
            return body && !thumb && !notch && !dots;
        }, 128);

        static bool Dot(float x, float y, float cx, float cy) => (x - cx) * (x - cx) + (y - cy) * (y - cy) < 0.028f;

        public static Sprite Stats => Build("i_stats", 128, (x, y) =>
            RoundBox(x + 0.58f, y + 0.35f, 0.17f, 0.45f, 0.08f) ||
            RoundBox(x, y + 0.05f, 0.17f, 0.75f, 0.08f) ||
            RoundBox(x - 0.58f, y + 0.2f, 0.17f, 0.6f, 0.08f), 128);

        /// <summary>Circle outline with the left half filled: "invert colours".</summary>
        public static Sprite Invert => Build("i_invert", 128, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return r <= 0.9f && (r >= 0.72f || x < 0f);
        }, 128);

        // ------------------------------------------------------------ backgrounds and swatches

        static readonly Dictionary<string, Sprite> Gradients = new Dictionary<string, Sprite>();

        /// <summary>A 2x64 vertical gradient sprite, bottom colour to top colour.</summary>
        public static Sprite Gradient(Color bottom, Color top)
        {
            string key = ColorUtility.ToHtmlStringRGB(bottom) + ColorUtility.ToHtmlStringRGB(top);
            if (Gradients.TryGetValue(key, out var s)) return s;
            var tex = new Texture2D(2, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 64; y++)
            {
                Color c = Color.Lerp(bottom, top, Mathf.SmoothStep(0f, 1f, y / 63f));
                tex.SetPixel(0, y, c);
                tex.SetPixel(1, y, c);
            }
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, 2, 64), new Vector2(0.5f, 0.5f), 64, 0, SpriteMeshType.FullRect);
            Gradients[key] = s;
            return s;
        }
    }
}
