using UnityEngine;
using UnityEngine.UI;

namespace Stutterless
{
    /// <summary>
    /// Mum: amaç mumu söndürmeden, alevi dans ettirerek uzun ve yavaş nefes vermek.
    /// Sert üflenirse alev söner ama yeniden yanar (ceza yok). Hedef süre başarıya göre uyarlanır.
    /// </summary>
    public class CandleGame : GameScreen
    {
        enum St { Wait, Inhaling, Blowing, RoundEnd }

        const int Rounds = 5;
        const float Hard = 0.9f;      // seviye/sn; üstü "sert üfleme"
        const float FlameY = 30f;

        protected override string GameId { get { return "mum"; } }
        protected override AppScreen CreateNew() { return new CandleGame(); }

        St st;
        int round, successes;
        float target = 3f, gentle, endTimer, t, smokeTimer, outTime;
        bool lit = true;
        RectTransform flameRoot;
        Image glow;
        Image ring;
        Text roundText, timerText;

        protected override void BuildWorld(RectTransform w)
        {
            Common.Background(w, Theme.Hex("#2B3350"), Theme.Hex("#5E4D6E"));
            for (int i = 0; i < 40; i++)
            {
                float s = UnityEngine.Random.Range(3f, 7f);
                UI.Img(w, Gfx.Circle, Theme.A(Color.white, UnityEngine.Random.Range(0.25f, 0.7f)), "Star")
                    .RT().At(UnityEngine.Random.Range(-940f, 940f), UnityEngine.Random.Range(60f, 520f), s, s);
            }
            UI.Img(w, Gfx.Soft, Theme.A(Theme.Hex("#FFF3C4"), 0.35f), "MoonGlow").RT().At(-640f, 330f, 300f, 300f);
            UI.Img(w, Gfx.Circle, Theme.Hex("#FFF3C4"), "Moon").RT().At(-640f, 330f, 110f, 110f);

            UI.Img(w, Gfx.Soft, Theme.A(Theme.Hex("#FFB347"), 0.18f), "RoomGlow").RT().At(0f, -60f, 1300f, 1000f);

            UI.Box(w, Theme.Hex("#6E4A31"), 30f, "Table").RT().At(0f, -470f, 1600f, 240f);
            UI.Box(w, Theme.Hex("#86593B"), 14f, "TableTop").RT().At(0f, -352f, 1600f, 28f);

            UI.Img(w, Gfx.Circle, Theme.Hex("#CDBBA8"), "Plate").RT().At(0f, -335f, 330f, 60f);
            UI.Box(w, Theme.Hex("#F3E6D3"), 18f, "Candle").RT().At(0f, -175f, 136f, 320f);
            UI.Box(w, Theme.Hex("#FBF4E9"), 10f, "Drip").RT().At(-38f, -50f, 24f, 70f);
            UI.Box(w, Theme.Hex("#FBF4E9"), 10f, "Drip2").RT().At(30f, -35f, 20f, 40f);
            UI.Box(w, Theme.Hex("#3A2E2A"), 3f, "Wick").RT().At(0f, 2f, 6f, 26f);

            UI.Img(w, Gfx.Ring, Theme.A(Color.white, 0.1f), "RingBg").RT().At(0f, FlameY + 70f, 420f, 420f);
            ring = UI.Img(w, Gfx.Ring, Theme.Hex("#9FE3C9"), "Ring");
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            ring.fillAmount = 0f;
            ring.RT().At(0f, FlameY + 70f, 420f, 420f);

            flameRoot = UI.Rect("Flame", w).At(0f, 12f, 10f, 10f);
            glow = UI.Img(flameRoot, Gfx.Soft, Theme.A(Theme.Hex("#FFB347"), 0.5f), "Glow");
            glow.RT().At(0f, 70f, 340f, 340f);
            UI.Img(flameRoot, Gfx.Drop, Theme.Hex("#FF9E3D"), "Outer").RT().Pivot(0.5f, 0f).At(0f, 0f, 74f, 150f);
            UI.Img(flameRoot, Gfx.Drop, Theme.Hex("#FFE38A"), "Inner").RT().Pivot(0.5f, 0f).At(0f, 4f, 36f, 76f);

            roundText = UI.Label(w, "", 28, Color.white, TextAnchor.MiddleCenter, true);
            roundText.RT().Corner(0.5f, 0f, 0f, 90f, 900f, 44f);
            timerText = UI.Label(w, "", 72, Color.white, TextAnchor.MiddleLeft, true);
            timerText.RT().At(300f, FlameY + 70f, 360f, 100f);
            UpdateRoundText();
        }

        void UpdateRoundText()
        {
            roundText.text = "Tur " + Mathf.Min(round + 1, Rounds) + " / " + Rounds + "   ·   Hedef: " + Common.Seconds(target);
        }

        protected override void Step(float dt)
        {
            t += dt;
            float flow = Mathf.Max(0f, S.Flow);

            if (lit)
            {
                float tilt = -Mathf.Clamp(flow * 45f, 0f, 32f) + Mathf.Sin(t * 7f) * 2f;
                flameRoot.localRotation = Quaternion.Euler(0f, 0f, tilt);
                float wob = 1f + (Mathf.PerlinNoise(t * 6f, 1.3f) - 0.5f) * 0.18f;
                float stretch = 1f + Mathf.Clamp01(flow * 1.5f) * 0.35f;
                var targetScale = new Vector3(wob / Mathf.Sqrt(stretch), wob * stretch, 1f);
                flameRoot.localScale = Vector3.Lerp(flameRoot.localScale, targetScale, 1f - Mathf.Exp(-dt * 14f));
                glow.color = Theme.A(Theme.Hex("#FFB347"), 0.4f + 0.15f * Mathf.PerlinNoise(t * 3f, 2.1f));
            }
            else
            {
                flameRoot.localScale = Vector3.Lerp(flameRoot.localScale, Vector3.zero, 1f - Mathf.Exp(-dt * 16f));
                smokeTimer -= dt;
                if (smokeTimer <= 0f && t - outTime < 1.4f)
                {
                    smokeTimer = 0.12f;
                    Smoke();
                }
            }

            if (Done) return;

            switch (st)
            {
                case St.Wait:
                    SetCue("Karnından derin bir nefes al");
                    if (S.Phase == BreathPhase.Inhale) st = St.Inhaling;
                    break;

                case St.Inhaling:
                    SetCue("Şimdi mumu söndürmeden çok yavaş üfle");
                    if (S.Phase == BreathPhase.Exhale)
                    {
                        st = St.Blowing;
                        gentle = 0f;
                    }
                    break;

                case St.Blowing:
                    SetCue("Yavaş... alev dans etsin ama sönmesin");
                    if (flow > Hard)
                    {
                        BlowOut();
                        EndRound(false, "Biraz daha yavaş üfle, alev sönmesin");
                        break;
                    }
                    if (flow > 0.02f) gentle += dt;
                    ring.fillAmount = gentle / target;
                    timerText.text = Common.Seconds(gentle);
                    if (gentle >= target)
                        EndRound(true, "Harika! " + Common.Seconds(target) + " boyunca yavaşça verdin");
                    else if (S.Phase != BreathPhase.Exhale)
                        EndRound(false, gentle >= 1f
                            ? Common.Seconds(gentle) + " · bir dahakine biraz daha uzun"
                            : "Nefesini uzun ve yavaş ver");
                    break;

                case St.RoundEnd:
                    endTimer -= dt;
                    if (endTimer <= 0f)
                    {
                        if (!lit) Relight();
                        round++;
                        if (round >= Rounds)
                        {
                            Finish(successes >= 4 ? 3 : successes >= 2 ? 2 : 1);
                        }
                        else
                        {
                            st = St.Wait;
                            ring.fillAmount = 0f;
                            timerText.text = "";
                            UpdateRoundText();
                        }
                    }
                    break;
            }
        }

        void EndRound(bool success, string message)
        {
            st = St.RoundEnd;
            endTimer = 2.2f;
            int pts = Mathf.RoundToInt(gentle * 60f) + (success ? 150 : 0);
            AddScore(pts);
            if (success)
            {
                successes++;
                target = Mathf.Min(9f, target + 1f);
                A.Sfx.Chime();
                Sparkle();
            }
            else
            {
                target = Mathf.Max(2.5f, target - 0.5f);
                A.Sfx.Soft();
            }
            Popup(message + (pts > 0 ? "  +" + pts : ""), new Vector2(0f, FlameY + 270f), success ? Theme.Hex("#9FE3C9") : Theme.Hex("#FFD6A0"));
        }

        void BlowOut()
        {
            lit = false;
            outTime = t;
            smokeTimer = 0f;
        }

        void Relight()
        {
            lit = true;
            flameRoot.localScale = new Vector3(0.2f, 0.2f, 1f);
        }

        void Smoke()
        {
            var puff = UI.Img(World, Gfx.Soft, new Color(0.85f, 0.85f, 0.9f, 0.5f), "Smoke");
            var rt = puff.RT().At(UnityEngine.Random.Range(-8f, 8f), 40f, 40f, 40f);
            var start = rt.anchoredPosition;
            float drift = UnityEngine.Random.Range(-60f, 60f);
            A.Animate(puff.gameObject, 1.6f, k =>
            {
                rt.anchoredPosition = start + new Vector2(drift * k, 260f * k);
                float s = 1f + 2.5f * k;
                rt.localScale = new Vector3(s, s, 1f);
                puff.color = new Color(0.85f, 0.85f, 0.9f, 0.5f * (1f - k));
            }, () => Object.Destroy(puff.gameObject));
        }

        void Sparkle()
        {
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                var star = Common.Star(World, 0f, FlameY + 90f, 46f, true);
                var rt = star.RT();
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                A.Animate(star.gameObject, 0.9f, k =>
                {
                    rt.anchoredPosition = new Vector2(0f, FlameY + 90f) + dir * (240f * Ease.OutCubic(k));
                    rt.localRotation = Quaternion.Euler(0f, 0f, k * 180f);
                    star.color = Theme.A(Theme.Gold, 1f - k);
                }, () => Object.Destroy(star.gameObject));
            }
        }

        protected override void OnExit() { }
    }
}
