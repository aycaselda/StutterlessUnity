using UnityEngine;
using UnityEngine.UI;

namespace Stutterless
{
    /// <summary>
    /// Yelkenli (yumuşak başlangıç / easy onset): karından nefes al, nefes verirken yumuşacık bir "aaa" de.
    /// Ses ne kadar sürerse rüzgâr o kadar eser. Değerlendirilen iki şey:
    ///   1) Ses nefes VERİLİRKEN mi başladı?
    ///   2) Ses yavaşça mı yükseldi (yumuşak başlangıç) yoksa birden mi (sert başlangıç)?
    /// </summary>
    public class SailGame : GameScreen
    {
        enum St { Wait, Ready, Voicing, Gliding }

        const int Rounds = 5;
        const float StartX = -560f, Gap = 260f, BoatY = -60f;
        const float SoftRise = 0.14f;   // 0.1→0.7 yükselme süresi bundan uzunsa "yumuşak"

        protected override string GameId { get { return "yelken"; } }
        protected override AppScreen CreateNew() { return new SailGame(); }

        protected override string KeyboardHint
        {
            get { return "Boşluk: nefes al   ·   Bırak: nefes ver   ·   V: yumuşak ses   ·   Shift+V: sert ses başlangıcı"; }
        }

        St st;
        int round, good;
        float t, boatX = StartX, onset, rise, voiced, silence, glideFrom, glideT, sailScale = 0.6f;
        bool early, measured;
        RectTransform boat, sail;
        RectTransform[] buoys;
        Image[] flags;
        RectTransform[] wind;
        Bar voiceBar;
        Text micText;

        VoiceInput V { get { return A.Voice; } }
        float BuoyX(int i) { return StartX + Gap * (i + 1); }

        protected override void BuildWorld(RectTransform w)
        {
            Common.Background(w, Theme.Hex("#A6DAEA"), Theme.Hex("#FCEFD9"));
            UI.Img(w, Gfx.Soft, Theme.A(Theme.Sun, 0.5f)).RT().At(640f, 300f, 380f, 380f);
            UI.Img(w, Gfx.Circle, Theme.Hex("#FFD978")).RT().At(640f, 300f, 140f, 140f);
            Common.Cloud(w, -520f, 300f, 0.9f);
            Common.Cloud(w, 120f, 380f, 0.6f);
            Common.Cloud(w, 880f, 180f, 0.75f);

            Sea(w, 520f, Theme.Hex("#8ACBDF"), 0.95f, 0.5f);

            buoys = new RectTransform[Rounds];
            flags = new Image[Rounds];
            for (int i = 0; i < Rounds; i++)
            {
                var b = UI.Rect("Buoy", w).At(BuoyX(i), BoatY - 40f, 80f, 160f);
                UI.Img(b, null, Theme.Hex("#5A3E2B")).RT().At(0f, 40f, 5f, 90f);
                flags[i] = UI.Img(b, Gfx.Sail, Theme.Coral, "Flag");
                flags[i].RT().Pivot(0f, 0.5f).At(2f, 68f, 44f, 34f);
                UI.Img(b, Gfx.Circle, Theme.Hex("#E8655A")).RT().At(0f, -10f, 62f, 56f);
                UI.Box(b, Color.white, 6f).RT().At(0f, -6f, 60f, 12f);
                buoys[i] = b;
            }

            Sea(w, 420f, Theme.Hex("#5FAACB"), 0.91f, 0.9f);

            boat = UI.Rect("Boat", w).At(StartX, BoatY, 280f, 320f);
            UI.Img(boat, null, Theme.Hex("#5A3E2B")).RT().At(-10f, 30f, 10f, 230f);
            sail = UI.Img(boat, Gfx.Sail, Color.white, "Sail").RT().Pivot(0f, 0.5f).At(-5f, 40f, 160f, 200f);
            UI.Img(boat, Gfx.Sail, Theme.Coral, "Pennant").RT().Pivot(0f, 0.5f).At(-5f, 158f, 40f, 26f);
            UI.Img(boat, Gfx.Hull, Theme.Hex("#8B5A3C"), "Hull").RT().At(0f, -100f, 260f, 74f);
            UI.Box(boat, Theme.Hex("#A66E48"), 6f, "Trim").RT().At(0f, -72f, 250f, 12f);

            wind = new RectTransform[7];
            for (int i = 0; i < wind.Length; i++)
            {
                var line = UI.Box(w, new Color(1f, 1f, 1f, 0f), 6f, "Wind");
                wind[i] = line.RT().At(UnityEngine.Random.Range(-900f, 900f), UnityEngine.Random.Range(40f, 330f), UnityEngine.Random.Range(90f, 200f), 8f);
            }

            Sea(w, 420f, Theme.Hex("#3F8FB5"), 0.87f, 1.3f);

            var voiceCard = UI.Card(w, Theme.A(Color.white, 0.92f), -545f, -360f, 140f, 330f, 26f).transform;
            UI.Label(voiceCard, "Ses", 24, Theme.Ink, TextAnchor.MiddleCenter, true).RT().At(0f, 135f, 120f, 40f);
            voiceBar = new Bar(voiceCard, 0f, 15f, 46f, 170f, Theme.Hex("#6C8CD5"), true);
            micText = UI.Label(w, "", 22, Color.white, TextAnchor.MiddleRight, true);
            micText.RT().Corner(1f, 0f, -40f, 30f, 700f, 36f);

            V.Begin();
            micText.text = V.UsingMic ? "Mikrofon: " + V.Device
                : S.Mode == InputMode.Simulation ? "Ses: simülasyon"
                : "Mikrofon yok · V tuşu ses yerine geçer";
        }

        static void Sea(RectTransform w, float height, Color color, float baseHeight, float speed)
        {
            var rt = UI.Rect("Sea", w);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, height);
            var g = rt.gameObject.AddComponent<WaveGraphic>();
            g.color = color;
            g.Amplitude = 12f;
            g.Wavelength = 260f;
            g.Amplitude2 = 6f;
            g.Wavelength2 = 110f;
            g.BaseHeight = baseHeight;
            g.Speed = speed;
        }

        protected override void Step(float dt)
        {
            t += dt;
            float v = V.Voice01;
            voiceBar.Set(v);

            boat.anchoredPosition = new Vector2(boatX, BoatY + Mathf.Sin(t * 1.6f) * 8f);
            boat.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.1f) * 3f);
            for (int i = 0; i < buoys.Length; i++)
            {
                var p = buoys[i].anchoredPosition;
                p.y = BoatY - 40f + Mathf.Sin(t * 2f + i) * 6f;
                buoys[i].anchoredPosition = p;
            }

            sailScale = Mathf.Lerp(sailScale, 0.6f + 0.6f * v, 1f - Mathf.Exp(-dt * 8f));
            sail.localScale = new Vector3(sailScale, 1f, 1f);

            for (int i = 0; i < wind.Length; i++)
            {
                var p = wind[i].anchoredPosition;
                p.x += (300f + 500f * v) * dt;
                if (p.x > 1000f)
                {
                    p.x = -1000f;
                    p.y = UnityEngine.Random.Range(40f, 330f);
                }
                wind[i].anchoredPosition = p;
                wind[i].GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.7f * v);
            }

            if (Done) return;

            switch (st)
            {
                case St.Wait:
                    SetCue("Karnından derin bir nefes al");
                    if (S.Phase == BreathPhase.Inhale) st = St.Ready;
                    break;

                case St.Ready:
                    SetCue("Nefes verirken yumuşacık bir \"aaa\" de");
                    if (v > 0.1f)
                    {
                        st = St.Voicing;
                        onset = t;
                        measured = false;
                        rise = 0f;
                        voiced = 0f;
                        silence = 0f;
                        early = S.Phase == BreathPhase.Inhale && S.Flow < 0.05f;
                    }
                    else if (S.Phase == BreathPhase.Rest)
                    {
                        st = St.Wait;
                    }
                    break;

                case St.Voicing:
                    SetCue("Rüzgâr esiyor... sesini yumuşakça sürdür");
                    if (!measured && (v >= 0.7f || t - onset > 1.2f))
                    {
                        measured = true;
                        rise = t - onset;
                    }
                    if (v > 0.15f)
                    {
                        voiced += dt;
                        boatX = Mathf.Min(BuoyX(round), boatX + 120f * v * dt);
                    }
                    silence = v < 0.08f ? silence + dt : 0f;
                    if (silence > 0.35f || voiced > 7f)
                    {
                        if (!measured) rise = t - onset;
                        EndRound();
                    }
                    break;

                case St.Gliding:
                    glideT += dt / 1.2f;
                    boatX = Mathf.Lerp(glideFrom, BuoyX(round), Ease.InOut(Mathf.Clamp01(glideT)));
                    if (glideT >= 1f)
                    {
                        flags[round].color = Theme.Leaf;
                        UI.Punch(buoys[round], 0.2f);
                        round++;
                        if (round >= Rounds) Finish(good >= 4 ? 3 : good >= 2 ? 2 : 1);
                        else st = St.Wait;
                    }
                    break;
            }
        }

        void EndRound()
        {
            bool soft = rise >= SoftRise;
            bool timing = !early;
            bool longEnough = voiced >= 1.2f;
            int pts = 80 + (soft ? 120 : 0) + (timing ? 60 : 0) + Mathf.RoundToInt(Mathf.Min(voiced, 5f) * 20f);
            AddScore(pts);

            string msg;
            Color color = Theme.Teal;
            if (!timing) { msg = "Önce nefes al, sesini nefes verirken başlat"; color = Theme.Coral; }
            else if (!soft) { msg = "Sesi daha yumuşak başlat, fısıldar gibi"; color = Theme.Coral; }
            else if (!longEnough) msg = "Yumuşak başlangıç! Sesini biraz daha uzat";
            else msg = "Mükemmel yumuşak başlangıç!";

            if (soft && timing)
            {
                good++;
                A.Sfx.Chime();
            }
            else
            {
                A.Sfx.Soft();
            }
            Popup(msg + "  +" + pts, new Vector2(Mathf.Clamp(boatX + 120f, -450f, 450f), BoatY + 260f), color);
            st = St.Gliding;
            glideFrom = boatX;
            glideT = 0f;
        }

        protected override void OnExit()
        {
            V.End();
        }
    }
}
