using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Stutterless
{
    /// <summary>
    /// Sıcak Hava Balonu: nefes derinliği balonun yüksekliğini belirler. Karından alınan nefes
    /// brülörü turuncu ve güçlü yakar; göğüsten alınan nefeste alev küçük ve mavimsi kalır.
    /// Sekiz nefeste hedefe varılır. Yolda yıldız toplanabilir. Kaybetmek yok.
    /// </summary>
    public class BalloonGame : GameScreen
    {
        const int Target = 8;
        const float LowY = -300f, HighY = 300f, BalloonX = -380f;

        protected override string GameId { get { return "balon"; } }
        protected override AppScreen CreateNew() { return new BalloonGame(); }

        RectTransform balloon, flame, flameGlow, progressFill, progressIcon;
        Image flameImg;
        readonly List<RectTransform> clouds = new List<RectTransform>();
        readonly List<float> cloudSpeeds = new List<float>();
        readonly List<RectTransform> stars = new List<RectTransform>();
        float y = LowY, t, starTimer = 2f, flameSize, progressShown, ratioSum;
        int breaths;

        static readonly Color ColdFlame = Theme.Hex("#86B6E8");
        static readonly Color HotFlame = Theme.Hex("#FF9636");

        protected override void BuildWorld(RectTransform w)
        {
            Common.Background(w, Theme.Hex("#86C8E2"), Theme.Hex("#F7EDD6"));
            UI.Img(w, Gfx.Soft, Theme.A(Theme.Sun, 0.55f), "SunGlow").RT().At(620f, 280f, 420f, 420f);
            UI.Img(w, Gfx.Circle, Theme.Hex("#FFD978"), "Sun").RT().At(620f, 280f, 150f, 150f);

            for (int i = 0; i < 7; i++)
            {
                float s = UnityEngine.Random.Range(0.55f, 1.15f);
                clouds.Add(Common.Cloud(w, UnityEngine.Random.Range(-1000f, 1000f), UnityEngine.Random.Range(-60f, 430f), s));
                cloudSpeeds.Add(25f + 45f * s);
            }

            Hills(w, 430f, Theme.Hex("#B8D8B6"), 45f, 760f, 0.62f, 0.18f);
            Hills(w, 300f, Theme.Hex("#93C39C"), 30f, 430f, 0.55f, 0.45f);

            // İlerleme çubuğu (yönerge panelinin altında)
            var track = UI.Box(w, Theme.A(Color.white, 0.7f), 12f, "Track");
            track.RT().Corner(0.5f, 1f, 0f, -150f, 720f, 22f);
            var fill = UI.Box(track.transform, Theme.Teal, 12f, "Fill");
            progressFill = fill.RT();
            progressFill.anchorMin = Vector2.zero;
            progressFill.anchorMax = new Vector2(0f, 1f);
            progressFill.offsetMin = progressFill.offsetMax = Vector2.zero;
            var icon = UI.Img(track.transform, Gfx.Circle, Theme.Coral, "Icon");
            progressIcon = icon.RT();
            progressIcon.anchorMin = progressIcon.anchorMax = new Vector2(0f, 0.5f);
            progressIcon.sizeDelta = new Vector2(40f, 40f);
            var flag = UI.Img(track.transform, Gfx.Triangle, Theme.Leaf, "Goal");
            flag.RT().anchorMin = flag.RT().anchorMax = new Vector2(1f, 0.5f);
            flag.RT().anchoredPosition = new Vector2(30f, 8f);
            flag.RT().sizeDelta = new Vector2(36f, 40f);

            balloon = BuildBalloon(w);
            S.BreathCompleted += OnBreath;
        }

        static void Hills(RectTransform w, float height, Color color, float amp, float wavelength, float baseHeight, float speed)
        {
            var rt = UI.Rect("Hills", w);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, height);
            var g = rt.gameObject.AddComponent<WaveGraphic>();
            g.color = color;
            g.Amplitude = amp;
            g.Wavelength = wavelength;
            g.Amplitude2 = amp * 0.35f;
            g.BaseHeight = baseHeight;
            g.Speed = speed;
        }

        RectTransform BuildBalloon(RectTransform w)
        {
            var b = UI.Rect("Balloon", w).At(BalloonX, LowY, 300f, 420f);
            var rope = Theme.Hex("#6B4F3A");
            UI.Img(b, null, rope).RT().At(-34f, -138f, 4f, 48f).localRotation = Quaternion.Euler(0f, 0f, 10f);
            UI.Img(b, null, rope).RT().At(34f, -138f, 4f, 48f).localRotation = Quaternion.Euler(0f, 0f, -10f);

            flameGlow = UI.Img(b, Gfx.Soft, Theme.A(HotFlame, 0.55f), "Glow").RT().At(0f, -125f, 150f, 150f);
            flameImg = UI.Img(b, Gfx.Drop, HotFlame, "Flame");
            flame = flameImg.RT().Pivot(0.5f, 0f).At(0f, -160f, 34f, 60f);

            UI.Img(b, Gfx.Circle, Theme.Coral, "Envelope").RT().At(0f, 40f, 280f, 300f);
            UI.Img(b, Gfx.Circle, Theme.Hex("#F4A08E"), "Stripe").RT().At(0f, 40f, 140f, 300f);
            UI.Img(b, Gfx.Circle, Theme.Coral, "Center").RT().At(0f, 40f, 46f, 300f);
            UI.Img(b, Gfx.Circle, Theme.A(Color.white, 0.35f), "Gloss").RT().At(-82f, 100f, 44f, 86f);
            UI.Box(b, Theme.Hex("#C9584A"), 10f, "Skirt").RT().At(0f, -110f, 86f, 30f);

            UI.Box(b, Theme.Hex("#B07A4F"), 10f, "Basket").RT().At(0f, -190f, 88f, 60f);
            UI.Box(b, Theme.Hex("#8C5D3A"), 6f, "Band").RT().At(0f, -168f, 96f, 14f);
            return b;
        }

        void OnBreath(BreathInfo b)
        {
            if (Done) return;
            var pos = balloon.anchoredPosition + new Vector2(0f, 250f);
            if (b.Depth < 0.3f)
            {
                Popup("Biraz daha derin nefes alabilirsin", pos, Theme.InkSoft);
                return;
            }
            breaths++;
            ratioSum += b.Ratio;
            int pts = 50 + Mathf.RoundToInt(80f * b.Depth) + Mathf.RoundToInt(Mathf.Min(b.Exhale, 6f) * 10f);
            bool belly = b.Ratio >= 0.55f;
            if (belly)
            {
                pts += 100;
                A.Sfx.Chime();
            }
            else
            {
                A.Sfx.Soft();
            }
            AddScore(pts);
            Popup((belly ? "Harika karın nefesi!" : "Göğsün yerine karnını şişirmeyi dene") + "  +" + pts,
                pos, belly ? Theme.Teal : Theme.Coral);

            if (breaths >= Target)
            {
                float avg = ratioSum / breaths;
                Finish(avg >= 0.65f ? 3 : avg >= 0.5f ? 2 : 1);
            }
        }

        protected override void Step(float dt)
        {
            t += dt;

            // Balon yüksekliği nefes derinliğini izler.
            float targetY = Done ? HighY * 0.6f : Mathf.Lerp(LowY, HighY, S.Level);
            y = Mathf.Lerp(y, targetY, 1f - Mathf.Exp(-dt * 4f));
            balloon.anchoredPosition = new Vector2(BalloonX + Mathf.Sin(t * 0.7f) * 14f, y + Mathf.Sin(t * 1.9f) * 6f);
            balloon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f) * 3f);

            // Brülör: nefes alırken yanar, karın oranı alevin rengini ve boyunu belirler.
            bool burning = S.Phase == BreathPhase.Inhale && !Done;
            float target = burning ? 0.55f + 0.95f * S.Ratio : 0.22f;
            flameSize = Mathf.Lerp(flameSize, target, 1f - Mathf.Exp(-dt * 10f));
            float flick = 1f + (Mathf.PerlinNoise(t * 9f, 0.5f) - 0.5f) * 0.25f;
            flame.localScale = new Vector3(0.7f + 0.4f * flameSize, flameSize * flick * 1.5f, 1f);
            var col = Color.Lerp(ColdFlame, HotFlame, Mathf.InverseLerp(0.35f, 0.7f, burning ? S.Ratio : 0.7f));
            flameImg.color = col;
            var glowImg = flameGlow.GetComponent<Image>();
            glowImg.color = Theme.A(col, 0.25f + 0.35f * flameSize);
            float gs = 0.5f + flameSize;
            flameGlow.localScale = new Vector3(gs, gs, 1f);

            // Bulutlar
            for (int i = 0; i < clouds.Count; i++)
            {
                var p = clouds[i].anchoredPosition;
                p.x -= cloudSpeeds[i] * dt;
                if (p.x < -1150f)
                {
                    p.x = 1150f;
                    p.y = UnityEngine.Random.Range(-60f, 430f);
                }
                clouds[i].anchoredPosition = p;
            }

            // Yıldızlar
            if (!Done)
            {
                starTimer -= dt;
                if (starTimer <= 0f)
                {
                    starTimer = UnityEngine.Random.Range(2.6f, 3.8f);
                    var star = Common.Star(World, 1100f, UnityEngine.Random.Range(LowY + 60f, HighY + 40f), 70f, true);
                    star.transform.SetSiblingIndex(balloon.GetSiblingIndex());
                    stars.Add(star.RT());
                }
            }
            var center = balloon.anchoredPosition + new Vector2(0f, 40f);
            for (int i = stars.Count - 1; i >= 0; i--)
            {
                var s = stars[i];
                var p = s.anchoredPosition;
                p.x -= 240f * dt;
                s.anchoredPosition = p;
                s.localRotation = Quaternion.Euler(0f, 0f, t * 40f);
                if (!Done && Vector2.Distance(p, center) < 150f)
                {
                    stars.RemoveAt(i);
                    Collect(s);
                }
                else if (p.x < -1100f)
                {
                    stars.RemoveAt(i);
                    Object.Destroy(s.gameObject);
                }
            }

            // İlerleme
            progressShown = Mathf.Lerp(progressShown, breaths / (float)Target, 1f - Mathf.Exp(-dt * 4f));
            progressFill.anchorMax = new Vector2(progressShown, 1f);
            progressIcon.anchoredPosition = new Vector2(720f * progressShown, 0f);

            if (!Done)
            {
                if (S.Phase == BreathPhase.Inhale) SetCue("Karnını şişir... balon yükseliyor");
                else if (S.Phase == BreathPhase.Exhale) SetCue("Yavaşça nefes ver, balon süzülsün");
                else SetCue("Karnından derin bir nefes al  (" + breaths + " / " + Target + ")");
            }
        }

        void Collect(RectTransform s)
        {
            AddScore(25);
            A.Sfx.Pop();
            Popup("+25", s.anchoredPosition + new Vector2(0f, 40f), Theme.Gold);
            var start = s.localScale;
            A.Animate(s.gameObject, 0.35f, k =>
            {
                float sc = 1f + k * 0.8f;
                s.localScale = start * sc;
                s.GetComponent<Image>().color = Theme.A(Theme.Gold, 1f - k);
            }, () => Object.Destroy(s.gameObject));
        }

        protected override void OnExit()
        {
            S.BreathCompleted -= OnBreath;
        }
    }
}
