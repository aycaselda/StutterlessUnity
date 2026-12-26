using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Stutterless
{
    /// <summary>Sağ üstte duran, giriş modunu ve sensör bağlantısını gösteren etiket.</summary>
    public class StatusChip : MonoBehaviour
    {
        Text label;
        Image dot;
        float timer;

        public static void Create(RectTransform parent)
        {
            Text label;
            var chip = UI.Chip(parent, "", Theme.A(Color.white, 0.92f), Theme.Ink, out label, 22);
            chip.RT().Corner(1f, 1f, -40f, -40f, 200f, 56f);
            var dot = UI.Dot(chip.transform, Theme.Leaf, 14f);
            dot.transform.SetAsFirstSibling();
            var c = chip.gameObject.AddComponent<StatusChip>();
            c.label = label;
            c.dot = dot;
            c.Refresh();
        }

        void Update()
        {
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.25f;
            Refresh();
        }

        void Refresh()
        {
            var s = App.I.Sensor;
            switch (s.Mode)
            {
                case InputMode.Keyboard:
                    label.text = "Klavye modu";
                    dot.color = Theme.Sun;
                    break;
                case InputMode.Simulation:
                    label.text = "Simülasyon";
                    dot.color = Theme.LilacDark;
                    break;
                default:
                    bool ok = s.HasRaw && s.Receiving;
                    label.text = ok ? "ESP32 · " + s.PortName + " · bağlı" : "ESP32 · veri yok";
                    dot.color = ok ? Theme.Leaf : Theme.Danger;
                    break;
            }
        }
    }

    /// <summary>Oyunlarda sol altta duran karın / göğüs göstergesi.</summary>
    public class BreathMeterView
    {
        readonly Bar abd, chest;
        readonly Text info;

        public BreathMeterView(RectTransform parent, float x, float y)
        {
            var card = UI.Card(parent, Theme.A(Color.white, 0.92f), x, y, 250f, 330f, 26f);
            UI.Label(card.transform, "Nefesin", 24, Theme.Ink, TextAnchor.MiddleCenter, true).RT().At(0f, 135f, 220f, 40f);
            abd = new Bar(card.transform, -50f, 15f, 46f, 170f, Theme.Teal, true);
            chest = new Bar(card.transform, 50f, 15f, 46f, 170f, Theme.Coral, true);
            UI.Label(card.transform, "Karın", 21, Theme.Teal, TextAnchor.MiddleCenter, true).RT().At(-50f, -90f, 110f, 32f);
            UI.Label(card.transform, "Göğüs", 21, Theme.Coral, TextAnchor.MiddleCenter, true).RT().At(50f, -90f, 110f, 32f);
            info = UI.Label(card.transform, "", 20, Theme.InkSoft, TextAnchor.MiddleCenter);
            info.RT().At(0f, -130f, 230f, 32f);
        }

        public void Update(BreathSensor s)
        {
            abd.Set(s.Abd);
            chest.Set(s.Chest);
            info.text = s.Level > 0.12f ? "Karın oranı %" + Mathf.RoundToInt(s.Ratio * 100f) : "Hazır";
        }
    }

    public static class Common
    {
        public static Button Back(RectTransform root, string text, Action onClick)
        {
            var b = UI.Button(root, text, onClick, Theme.A(Color.white, 0.95f), Theme.Ink, 26, 28f);
            b.RT().Corner(0f, 1f, 40f, -36f, 230f, 68f);
            return b;
        }

        public static Text Heading(RectTransform root, string text, float x = 300f)
        {
            var l = UI.Label(root, text, 46, Theme.Ink, TextAnchor.MiddleLeft, true, "Heading");
            l.RT().Corner(0f, 1f, x, -34f, 1200f, 72f);
            return l;
        }

        public static Image Background(RectTransform root, Color top, Color bottom)
        {
            var img = UI.Img(root, Gfx.Gradient(top, bottom), Color.white, "Background");
            img.RT().Stretch();
            return img;
        }

        public static void Blob(RectTransform root, float x, float y, float size, Color color)
        {
            UI.Img(root, Gfx.Soft, color, "Blob").RT().At(x, y, size, size);
        }

        public static RectTransform Cloud(RectTransform parent, float x, float y, float scale)
        {
            var c = UI.Rect("Cloud", parent).At(x, y, 260f, 120f);
            var white = new Color(1f, 1f, 1f, 0.93f);
            UI.Img(c, Gfx.Circle, white).RT().At(-62f, -6f, 120f, 92f);
            UI.Img(c, Gfx.Circle, white).RT().At(4f, 16f, 140f, 120f);
            UI.Img(c, Gfx.Circle, white).RT().At(72f, -8f, 118f, 88f);
            UI.Box(c, white, 30f).RT().At(4f, -30f, 250f, 56f);
            c.localScale = new Vector3(scale, scale, 1f);
            return c;
        }

        public static Image Star(Transform parent, float x, float y, float size, bool on)
        {
            var img = UI.Img(parent, Gfx.Star, on ? Theme.Gold : new Color(0.13f, 0.24f, 0.26f, 0.12f), "Star");
            img.RT().At(x, y, size, size);
            return img;
        }

        public static string Seconds(float s)
        {
            return s.ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")) + " sn";
        }
    }

    /// <summary>Menü kartlarındaki küçük çizimler.</summary>
    public static class Icons
    {
        public static void Balloon(RectTransform p)
        {
            UI.Img(p, Gfx.Circle, Theme.A(Color.white, 0.6f)).RT().At(0f, 0f, 190f, 190f);
            UI.Img(p, null, Theme.Hex("#6B4F3A")).RT().At(-16f, -48f, 3f, 34f);
            UI.Img(p, null, Theme.Hex("#6B4F3A")).RT().At(16f, -48f, 3f, 34f);
            UI.Box(p, Theme.Hex("#B07A4F"), 6f).RT().At(0f, -68f, 40f, 26f);
            UI.Img(p, Gfx.Circle, Theme.Coral).RT().At(0f, 20f, 112f, 120f);
            UI.Img(p, Gfx.Circle, Theme.Hex("#F4A08E")).RT().At(0f, 20f, 52f, 120f);
            UI.Img(p, Gfx.Circle, Theme.A(Color.white, 0.4f)).RT().At(-28f, 46f, 18f, 32f);
        }

        public static void Candle(RectTransform p)
        {
            UI.Img(p, Gfx.Circle, Theme.A(Color.white, 0.6f)).RT().At(0f, 0f, 190f, 190f);
            UI.Img(p, Gfx.Soft, Theme.A(Theme.Hex("#FFB347"), 0.55f)).RT().At(0f, 46f, 120f, 120f);
            UI.Img(p, Gfx.Drop, Theme.Hex("#FF9E3D")).RT().At(0f, 50f, 34f, 58f);
            UI.Img(p, Gfx.Drop, Theme.Hex("#FFE38A")).RT().At(0f, 44f, 16f, 28f);
            UI.Box(p, Theme.Hex("#F3E6D3"), 10f).RT().At(0f, -30f, 54f, 110f);
            UI.Box(p, Theme.Hex("#C9B8A6"), 10f).RT().At(0f, -86f, 100f, 16f);
        }

        public static void Boat(RectTransform p)
        {
            UI.Img(p, Gfx.Circle, Theme.A(Color.white, 0.6f)).RT().At(0f, 0f, 190f, 190f);
            UI.Img(p, null, Theme.Hex("#5A3E2B")).RT().At(-14f, 12f, 6f, 110f);
            UI.Img(p, Gfx.Sail, Color.white).RT().Pivot(0f, 0.5f).At(-11f, 16f, 70f, 92f);
            UI.Img(p, Gfx.Hull, Theme.Hex("#8B5A3C")).RT().At(0f, -46f, 120f, 34f);
            UI.Box(p, Theme.Hex("#5AA8C8"), 10f).RT().At(0f, -68f, 150f, 18f);
        }

        public static void Melody(RectTransform p)
        {
            UI.Img(p, Gfx.Circle, Theme.A(Color.white, 0.6f)).RT().At(0f, 0f, 190f, 190f);
            var ink = Theme.Hex("#5A5FB0");
            UI.Img(p, Gfx.Circle, ink).RT().At(-30f, -40f, 44f, 34f);
            UI.Img(p, Gfx.Circle, ink).RT().At(36f, -24f, 44f, 34f);
            UI.Img(p, null, ink).RT().At(-10f, 6f, 6f, 92f);
            UI.Img(p, null, ink).RT().At(56f, 22f, 6f, 92f);
            var beam = UI.Img(p, null, ink).RT().At(23f, 58f, 74f, 14f);
            beam.localRotation = Quaternion.Euler(0f, 0f, 12f);
        }
    }

    /// <summary>Her karın nefesi bir damla su; 8 damla bir çiçek açtırır.</summary>
    public static class GardenView
    {
        static readonly string[] FlowerColors = { "#E87766", "#F5B83D", "#B57CCB", "#6C8CD5", "#F28FB1" };

        public static void Build(RectTransform area, float w, float h, int water, bool big)
        {
            var sky = UI.Img(area, Gfx.Gradient(Theme.Hex("#CFE9F1"), Theme.Hex("#F4F7EC")), Color.white, "Sky");
            sky.RT().Stretch();
            UI.Img(area, Gfx.Soft, Theme.A(Theme.Sun, 0.55f)).RT().At(w * 0.36f, h * 0.3f, h * 0.45f, h * 0.45f);
            UI.Img(area, Gfx.Circle, Theme.Hex("#FFD978")).RT().At(w * 0.36f, h * 0.3f, h * 0.16f, h * 0.16f);

            var groundRt = UI.Rect("Ground", area);
            groundRt.anchorMin = Vector2.zero;
            groundRt.anchorMax = new Vector2(1f, 0f);
            groundRt.pivot = new Vector2(0.5f, 0f);
            groundRt.anchoredPosition = Vector2.zero;
            groundRt.sizeDelta = new Vector2(0f, h * 0.42f);
            var ground = groundRt.gameObject.AddComponent<WaveGraphic>();
            ground.color = Theme.Hex("#9CCB8F");
            ground.Amplitude = h * 0.025f;
            ground.Wavelength = w * 0.6f;
            ground.BaseHeight = 0.72f;

            int plants = Progress.PlantCount(water);
            float groundY = -h / 2f + h * 0.3f;
            float scale = big ? h / 520f : h / 320f;
            for (int i = 0; i < plants; i++)
            {
                float x = plants == 1 ? 0f : Mathf.Lerp(-w * 0.4f, w * 0.4f, i / (float)(plants - 1));
                if (plants <= 3) x = (i - (plants - 1) / 2f) * w * 0.22f;
                int drops = Mathf.Clamp(water - i * Progress.WaterPerFlower, 0, Progress.WaterPerFlower);
                Plant(area, x, groundY + ((i % 2) * 8f - 4f) * scale, scale, drops / 2, FlowerColors[i % FlowerColors.Length]);
            }
        }

        static void Plant(RectTransform parent, float x, float y, float s, int stage, string flower)
        {
            var root = UI.Rect("Plant", parent).At(x, y, 10f, 10f);
            root.localScale = new Vector3(s, s, 1f);
            var green = Theme.Hex("#4F9A5E");
            UI.Img(root, Gfx.Circle, Theme.Hex("#8A6A4E")).RT().At(0f, -6f, 70f, 30f);
            if (stage == 0)
            {
                UI.Img(root, Gfx.Drop, green).RT().At(0f, 12f, 12f, 20f);
                return;
            }
            float stem = 30f + 26f * stage;
            UI.Img(root, null, green).RT().Pivot(0.5f, 0f).At(0f, 0f, 7f, stem);
            if (stage >= 2)
            {
                var l1 = UI.Img(root, Gfx.Circle, Theme.Hex("#6DB27A")).RT().At(-16f, stem * 0.45f, 34f, 14f);
                l1.localRotation = Quaternion.Euler(0f, 0f, 28f);
                var l2 = UI.Img(root, Gfx.Circle, Theme.Hex("#6DB27A")).RT().At(16f, stem * 0.62f, 34f, 14f);
                l2.localRotation = Quaternion.Euler(0f, 0f, -28f);
            }
            var color = Theme.Hex(flower);
            if (stage == 3)
            {
                UI.Img(root, Gfx.Drop, color).RT().At(0f, stem + 10f, 22f, 30f);
            }
            else if (stage >= 4)
            {
                for (int k = 0; k < 6; k++)
                {
                    float a = k * Mathf.PI / 3f;
                    UI.Img(root, Gfx.Circle, color).RT().At(Mathf.Cos(a) * 17f, stem + 8f + Mathf.Sin(a) * 17f, 26f, 26f);
                }
                UI.Img(root, Gfx.Circle, Theme.Hex("#FFD978")).RT().At(0f, stem + 8f, 22f, 22f);
            }
        }
    }

    /// <summary>Dalga biçimli dolu şekil (tepeler, deniz, toprak). Speed > 0 ise kayar.</summary>
    public class WaveGraphic : MaskableGraphic
    {
        public float Amplitude = 20f, Wavelength = 400f, BaseHeight = 0.5f, Phase, Speed;
        public float Amplitude2, Wavelength2 = 170f;
        public int Segments = 72;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            var v = UIVertex.simpleVert;
            v.color = color;
            for (int i = 0; i <= Segments; i++)
            {
                float x = r.xMin + r.width * i / Segments;
                float y = r.yMin + r.height * BaseHeight
                          + Amplitude * Mathf.Sin(x / Wavelength * Mathf.PI * 2f + Phase)
                          + Amplitude2 * Mathf.Sin(x / Wavelength2 * Mathf.PI * 2f + Phase * 1.7f);
                v.position = new Vector3(x, r.yMin);
                vh.AddVert(v);
                v.position = new Vector3(x, y);
                vh.AddVert(v);
                if (i > 0)
                {
                    int k = i * 2;
                    vh.AddTriangle(k - 2, k - 1, k + 1);
                    vh.AddTriangle(k - 2, k + 1, k);
                }
            }
        }

        void Update()
        {
            if (Speed == 0f) return;
            Phase += Speed * Time.deltaTime;
            SetVerticesDirty();
        }
    }

    /// <summary>Veli panelindeki çizgi grafik.</summary>
    public class LineChart : MaskableGraphic
    {
        public List<float> Values = new List<float>();
        public float Min, Max = 1f, TargetValue = -1f, Thickness = 5f;
        public Color Line = Color.black, Grid = new Color(0f, 0f, 0f, 0.08f), TargetColor = new Color(0f, 0f, 0f, 0f);

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public void SetData(List<float> values, float min, float max)
        {
            Values = values;
            Min = min;
            Max = max;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            for (int g = 0; g <= 4; g++)
            {
                float y = r.yMin + r.height * g / 4f;
                Quad(vh, new Vector2(r.xMin, y - 1f), new Vector2(r.xMax, y - 1f), new Vector2(r.xMax, y + 1f), new Vector2(r.xMin, y + 1f), Grid);
            }
            if (TargetValue >= Min && TargetValue <= Max && TargetColor.a > 0f)
            {
                float y = Mathf.Lerp(r.yMin, r.yMax, Mathf.InverseLerp(Min, Max, TargetValue));
                for (float x = r.xMin; x < r.xMax; x += 26f)
                {
                    float x2 = Mathf.Min(x + 14f, r.xMax);
                    Quad(vh, new Vector2(x, y - 1.5f), new Vector2(x2, y - 1.5f), new Vector2(x2, y + 1.5f), new Vector2(x, y + 1.5f), TargetColor);
                }
            }
            int n = Values.Count;
            if (n == 0) return;
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float x = n == 1 ? r.center.x : Mathf.Lerp(r.xMin + 12f, r.xMax - 12f, i / (float)(n - 1));
                float y = Mathf.Lerp(r.yMin, r.yMax, Mathf.InverseLerp(Min, Max, Values[i]));
                pts[i] = new Vector2(x, y);
            }
            for (int i = 0; i < n - 1; i++) Segment(vh, pts[i], pts[i + 1], Thickness, Line);
            float d = Thickness * 1.6f;
            foreach (var p in pts)
            {
                Quad(vh, new Vector2(p.x - d, p.y), new Vector2(p.x, p.y - d), new Vector2(p.x + d, p.y), new Vector2(p.x, p.y + d), Line);
            }
        }

        static void Segment(VertexHelper vh, Vector2 a, Vector2 b, float th, Color col)
        {
            var dir = (b - a).normalized;
            var n = new Vector2(-dir.y, dir.x) * th * 0.5f;
            Quad(vh, a - n, b - n, b + n, a + n, col);
        }

        static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
        {
            int i = vh.currentVertCount;
            var v = UIVertex.simpleVert;
            v.color = col;
            v.position = a; vh.AddVert(v);
            v.position = b; vh.AddVert(v);
            v.position = c; vh.AddVert(v);
            v.position = d; vh.AddVert(v);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i + 2, i + 3, i);
        }
    }
}
