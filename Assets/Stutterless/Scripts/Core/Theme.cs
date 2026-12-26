using UnityEngine;

namespace Stutterless
{
    public static class Theme
    {
        public static readonly Color Bg = Hex("#F5F2E9");
        public static readonly Color Ink = Hex("#223C43");
        public static readonly Color InkSoft = Hex("#5B7780");
        public static readonly Color Teal = Hex("#34776D");
        public static readonly Color TealLight = Hex("#DCEDED");
        public static readonly Color Coral = Hex("#E87766");
        public static readonly Color CoralLight = Hex("#FDE3DA");
        public static readonly Color Sun = Hex("#F6C35B");
        public static readonly Color SunLight = Hex("#FFF1D0");
        public static readonly Color Leaf = Hex("#7DB58A");
        public static readonly Color Lilac = Hex("#E4E5F7");
        public static readonly Color LilacDark = Hex("#B9BCE8");
        public static readonly Color Gold = Hex("#F5B83D");
        public static readonly Color Danger = Hex("#C0504A");

        public static Color Hex(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(hex, out c) ? c : Color.magenta;
        }

        public static Color A(Color c, float alpha)
        {
            c.a = alpha;
            return c;
        }
    }

    /// <summary>Tüm sprite'lar kodla üretilir; projeye görsel dosyası eklemek gerekmez.</summary>
    public static class Gfx
    {
        static Sprite rounded, softRounded, circle, soft, ring, star, triangle, sail, drop, hull, play;

        public static Sprite Rounded { get { if (rounded == null) rounded = MakeRounded(); return rounded; } }
        public static Sprite SoftRounded { get { if (softRounded == null) softRounded = MakeSoftRounded(); return softRounded; } }
        public static Sprite Circle { get { if (circle == null) circle = MakeCircle(); return circle; } }
        public static Sprite Soft { get { if (soft == null) soft = MakeSoft(); return soft; } }
        public static Sprite Ring { get { if (ring == null) ring = MakeRing(); return ring; } }
        public static Sprite Star { get { if (star == null) star = Polygon(StarPoints()); return star; } }
        public static Sprite Triangle { get { if (triangle == null) triangle = Polygon(new[] { new Vector2(0.5f, 0.97f), new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.05f) }); return triangle; } }
        public static Sprite Play { get { if (play == null) play = Polygon(new[] { new Vector2(0.12f, 0.04f), new Vector2(0.96f, 0.5f), new Vector2(0.12f, 0.96f) }); return play; } }
        public static Sprite Sail { get { if (sail == null) sail = Polygon(new[] { new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.02f), new Vector2(0.02f, 0.98f) }); return sail; } }
        public static Sprite Hull { get { if (hull == null) hull = Polygon(new[] { new Vector2(0.0f, 0.95f), new Vector2(1f, 0.95f), new Vector2(0.84f, 0.05f), new Vector2(0.16f, 0.05f) }); return hull; } }
        public static Sprite Drop { get { if (drop == null) drop = Polygon(DropPoints()); return drop; } }

        static Texture2D NewTex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            return t;
        }

        static Sprite ToSprite(Texture2D t, Color32[] px, float border)
        {
            t.SetPixels32(px);
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        static Color32 White(float a)
        {
            return new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
        }

        static float SdRoundBox(float px, float py, float bx, float by, float r)
        {
            float qx = Mathf.Abs(px) - bx + r;
            float qy = Mathf.Abs(py) - by + r;
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static Sprite MakeRounded()
        {
            const int s = 64;
            var t = NewTex(s, s);
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = SdRoundBox(x + 0.5f - s / 2f, y + 0.5f - s / 2f, s / 2f, s / 2f, 22f);
                    px[y * s + x] = White(0.5f - d);
                }
            return ToSprite(t, px, 24f);
        }

        static Sprite MakeSoftRounded()
        {
            const int s = 96;
            var t = NewTex(s, s);
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = SdRoundBox(x + 0.5f - s / 2f, y + 0.5f - s / 2f, 28f, 28f, 18f);
                    float a = Mathf.Clamp01(1f - (d + 2f) / 18f);
                    px[y * s + x] = White(a * a * (3f - 2f * a));
                }
            return ToSprite(t, px, 44f);
        }

        static Sprite MakeCircle()
        {
            const int s = 256;
            var t = NewTex(s, s);
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = x + 0.5f - s / 2f, dy = y + 0.5f - s / 2f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) - (s / 2f - 1f);
                    px[y * s + x] = White(0.5f - d);
                }
            return ToSprite(t, px, 0f);
        }

        static Sprite MakeSoft()
        {
            const int s = 128;
            var t = NewTex(s, s);
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = x + 0.5f - s / 2f, dy = y + 0.5f - s / 2f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / (s / 2f - 0.5f));
                    px[y * s + x] = White(a * a);
                }
            return ToSprite(t, px, 0f);
        }

        static Sprite MakeRing()
        {
            const int s = 256;
            const float half = 12f;
            var t = NewTex(s, s);
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = x + 0.5f - s / 2f, dy = y + 0.5f - s / 2f;
                    float d = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - (s / 2f - 1f - half)) - half;
                    px[y * s + x] = White(0.5f - d);
                }
            return ToSprite(t, px, 0f);
        }

        static Vector2[] StarPoints()
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? 0.48f : 0.21f;
                pts[i] = new Vector2(0.5f + Mathf.Cos(a) * r, 0.47f + Mathf.Sin(a) * r);
            }
            return pts;
        }

        static Vector2[] DropPoints()
        {
            const int n = 72;
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n * Mathf.PI * 2f;
                float x = Mathf.Sin(t) * Mathf.Sin(t / 2f);
                float y = Mathf.Cos(t);
                pts[i] = new Vector2(0.5f + x / 0.77f * 0.47f, 0.5f + y * 0.48f);
            }
            return pts;
        }

        /// <summary>Normalize (0..1) köşe listesinden kenarları yumuşatılmış bir şekil üretir.</summary>
        public static Sprite Polygon(Vector2[] pts)
        {
            const int s = 128;
            const int ss = 4;
            var t = NewTex(s, s);
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    int inside = 0;
                    for (int sy = 0; sy < ss; sy++)
                        for (int sx = 0; sx < ss; sx++)
                        {
                            float u = (x + (sx + 0.5f) / ss) / s;
                            float v = (y + (sy + 0.5f) / ss) / s;
                            if (Inside(pts, u, v)) inside++;
                        }
                    px[y * s + x] = White(inside / (float)(ss * ss));
                }
            return ToSprite(t, px, 0f);
        }

        static bool Inside(Vector2[] p, float x, float y)
        {
            bool c = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            {
                if (((p[i].y > y) != (p[j].y > y)) &&
                    (x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x))
                    c = !c;
            }
            return c;
        }

        /// <summary>Dikey renk geçişi (gökyüzü, deniz, oda arka planı).</summary>
        public static Sprite Gradient(Color top, Color bottom)
        {
            const int h = 128;
            var t = NewTex(4, h);
            var px = new Color32[4 * h];
            for (int y = 0; y < h; y++)
            {
                Color32 c = Color.Lerp(bottom, top, y / (h - 1f));
                for (int x = 0; x < 4; x++) px[y * 4 + x] = c;
            }
            return ToSprite(t, px, 0f);
        }
    }
}
