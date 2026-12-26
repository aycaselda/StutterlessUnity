using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace Stutterless
{
    // ===================================================================== KALİBRASYON

    /// <summary>
    /// Üç adım: (1) nefesi verip bekle → dinlenme değeri, (2) karından derin nefes,
    /// (3) göğüsten derin nefes → her kemer için yön ve tam nefes değeri.
    /// </summary>
    public class CalibrationScreen : AppScreen
    {
        readonly Func<AppScreen> next;
        int step;          // 0 giriş, 1-3 ölçüm, 4 bitti, 5 hata
        float stepTime;
        Text title, body, count;
        Image ring;
        RectTransform orb;
        Button primary, secondary;
        Bar abdBar, chestBar;

        double sumA, sumC, sumA2, sumC2;
        int n;
        float restA, restC, noiseA, noiseC, devA, devC;

        static readonly float[] Durations = { 0f, 4f, 5f, 5f };

        public CalibrationScreen(Func<AppScreen> next) { this.next = next; }

        BreathSensor S { get { return A.Sensor; } }

        public override void Build(RectTransform root)
        {
            Common.Background(root, Theme.TealLight, Theme.Bg);
            Common.Back(root, "‹  Ana menü", () => A.Go(new MainMenuScreen()));
            Common.Heading(root, "Sensör kalibrasyonu");
            StatusChip.Create(root);

            UI.Img(root, Gfx.Ring, Theme.A(Theme.Teal, 0.12f), "RingBg").RT().At(-430f, 20f, 440f, 440f);
            ring = UI.Img(root, Gfx.Ring, Theme.Teal, "Ring");
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            ring.fillAmount = 0f;
            ring.RT().At(-430f, 20f, 440f, 440f);
            orb = UI.Img(root, Gfx.Circle, Theme.A(Theme.Teal, 0.85f), "Orb").RT().At(-430f, 20f, 300f, 300f);
            count = UI.Label(orb, "", 64, Color.white, TextAnchor.MiddleCenter, true);
            count.RT().Stretch();

            title = UI.Label(root, "", 50, Theme.Ink, TextAnchor.UpperLeft, true);
            title.RT().At(350f, 210f, 900f, 140f);
            body = UI.Label(root, "", 30, Theme.InkSoft, TextAnchor.UpperLeft);
            body.RT().At(350f, 60f, 900f, 200f);

            var card = UI.Card(root, Color.white, 350f, -170f, 900f, 170f, 28f);
            UI.Label(card.transform, "Karın", 26, Theme.Teal, TextAnchor.MiddleLeft, true).RT().At(-330f, 35f, 160f, 40f);
            UI.Label(card.transform, "Göğüs", 26, Theme.Coral, TextAnchor.MiddleLeft, true).RT().At(-330f, -35f, 160f, 40f);
            abdBar = new Bar(card.transform, 80f, 35f, 640f, 30f, Theme.Teal, false);
            chestBar = new Bar(card.transform, 80f, -35f, 640f, 30f, Theme.Coral, false);

            primary = UI.Button(root, "Başla", OnPrimary, Theme.Teal, Color.white, 30);
            primary.RT().At(530f, -360f, 340f, 90f);
            secondary = UI.Button(root, "Kalibrasyonu atla", OnSecondary, Color.white, Theme.Ink, 26);
            secondary.RT().At(160f, -360f, 340f, 90f);

            ShowIntro();
        }

        void ShowIntro()
        {
            step = 0;
            ring.fillAmount = 0f;
            count.text = "";
            if (S.Mode != InputMode.Sensor)
            {
                title.text = "Kalibrasyon yalnızca ESP32 için";
                body.text = "Şu an " + (S.Mode == InputMode.Keyboard ? "klavye" : "simülasyon") +
                            " modundasın. Sensörle oynamak için Ayarlar'dan ESP32 modunu seç.";
                primary.SetText("Devam");
                secondary.gameObject.SetActive(false);
                return;
            }
            title.text = "Kemerleri tak, rahatça otur";
            body.text = "Üç kısa adımda sensörlerini sana göre ayarlayacağız. Bir kemer karnında, diğeri göğsünde olsun." +
                        (S.HasRaw ? "" : "\n\nDikkat: sensörden henüz veri gelmiyor. Kabloyu ve portu kontrol et.");
            primary.SetText("Başla");
            secondary.gameObject.SetActive(Store.Data.calib.valid);
            secondary.SetText("Eski ayarla devam");
        }

        void OnPrimary()
        {
            if (S.Mode != InputMode.Sensor) { Continue(); return; }
            if (step == 0 || step == 5) { Begin(1); return; }
            if (step == 4) { Continue(); return; }
        }

        void OnSecondary()
        {
            if (step == 5) { Continue(); return; }
            Continue();
        }

        void Continue()
        {
            A.CalibratedThisRun = true;
            A.Go(next != null ? next() : new MainMenuScreen());
        }

        void Begin(int s)
        {
            step = s;
            stepTime = 0f;
            primary.gameObject.SetActive(false);
            secondary.gameObject.SetActive(false);
            if (s == 1)
            {
                sumA = sumC = sumA2 = sumC2 = 0;
                n = 0;
                devA = devC = 0f;
                title.text = "1 / 3  ·  Nefesini ver ve bekle";
                body.text = "Nefesini yavaşça ver, omuzlarını gevşet ve sayaç bitene kadar hiç kıpırdama.";
            }
            else if (s == 2)
            {
                title.text = "2 / 3  ·  Karnını şişir";
                body.text = "Elini karnına koy. Karnını balon gibi şişirerek derin bir nefes al ve tut.";
            }
            else
            {
                title.text = "3 / 3  ·  Göğsünü şişir";
                body.text = "Şimdi nefesini ver, sonra bu kez göğsünü kaldırarak derin bir nefes al ve tut.";
            }
        }

        public override void Tick(float dt)
        {
            float pulse = 1f;
            if (step >= 1 && step <= 3)
            {
                stepTime += dt;
                float dur = Durations[step];
                ring.fillAmount = stepTime / dur;
                count.text = Mathf.CeilToInt(Mathf.Max(0f, dur - stepTime)).ToString();
                pulse = step == 1 ? 0.8f : 0.8f + 0.35f * Mathf.Clamp01(stepTime / 1.8f);
                Collect();
                if (stepTime >= dur)
                {
                    if (step < 3) Begin(step + 1);
                    else Evaluate();
                }
            }
            else
            {
                pulse = 0.9f + 0.06f * Mathf.Sin(Time.time * 2f);
            }
            orb.localScale = Vector3.Lerp(orb.localScale, new Vector3(pulse, pulse, 1f), 1f - Mathf.Exp(-dt * 6f));

            if (S.Mode == InputMode.Sensor && step >= 2 && step <= 3)
            {
                float max = Mathf.Max(Mathf.Abs(devA), Mathf.Abs(devC), 1e-3f);
                abdBar.Set(Mathf.Abs(S.RawAbd - restA) / max);
                chestBar.Set(Mathf.Abs(S.RawChest - restC) / max);
            }
            else
            {
                abdBar.Set(S.Abd);
                chestBar.Set(S.Chest);
            }
        }

        void Collect()
        {
            if (!S.HasRaw) return;
            float a = S.RawAbd, c = S.RawChest;
            if (step == 1)
            {
                if (stepTime < 1.5f) return;
                sumA += a; sumC += c; sumA2 += (double)a * a; sumC2 += (double)c * c; n++;
                restA = (float)(sumA / n);
                restC = (float)(sumC / n);
                noiseA = Mathf.Sqrt(Mathf.Max(0f, (float)(sumA2 / n) - restA * restA));
                noiseC = Mathf.Sqrt(Mathf.Max(0f, (float)(sumC2 / n) - restC * restC));
            }
            else
            {
                float da = a - restA, dc = c - restC;
                if (Mathf.Abs(da) > Mathf.Abs(devA)) devA = da;
                if (Mathf.Abs(dc) > Mathf.Abs(devC)) devC = dc;
            }
        }

        void Evaluate()
        {
            ring.fillAmount = 1f;
            count.text = "";
            bool okA = n > 0 && Mathf.Abs(devA) > noiseA * 6f + 1e-4f;
            bool okC = n > 0 && Mathf.Abs(devC) > noiseC * 6f + 1e-4f;
            if (!okA || !okC)
            {
                step = 5;
                title.text = "Hareket algılanamadı";
                body.text = (n == 0 ? "Sensörden veri gelmedi. Bağlantıyı kontrol et." :
                             !okA ? "Karın kemeri yeterince hareket etmedi. Kemeri biraz sıkılaştırıp tekrar dene." :
                                    "Göğüs kemeri yeterince hareket etmedi. Kemeri biraz sıkılaştırıp tekrar dene.");
                primary.gameObject.SetActive(true);
                primary.SetText("Tekrar dene");
                secondary.gameObject.SetActive(true);
                secondary.SetText("Yine de devam et");
                A.Sfx.Soft();
                return;
            }
            var cal = Store.Data.calib;
            cal.abdRest = restA;
            cal.abdPeak = restA + devA * 0.9f;
            cal.chestRest = restC;
            cal.chestPeak = restC + devC * 0.9f;
            cal.valid = true;
            cal.date = DateTime.Now.ToString("o", CultureInfo.InvariantCulture);
            Store.Save();
            A.CalibratedThisRun = true;

            step = 4;
            title.text = "Harika, sensörler hazır!";
            body.text = "Aşağıdaki çubuklarla dene: karnından nefes alınca yeşil, göğsünden alınca turuncu çubuk daha çok dolmalı.";
            primary.gameObject.SetActive(true);
            primary.SetText("Devam");
            A.Sfx.Chime();
        }
    }

    // ===================================================================== AYARLAR

    public class SettingsScreen : AppScreen
    {
        Button[] modeButtons;
        RectTransform portList;
        string selectedPort;
        Text status, liveText, micText, volumeText, calibText;
        Bar abdBar, chestBar, levelBar;
        Button micButton;
        float noteTimer;

        BreathSensor S { get { return A.Sensor; } }

        public override void Build(RectTransform root)
        {
            Common.Background(root, Theme.Hex("#EAF4F1"), Theme.Bg);
            Common.Back(root, "‹  Ana menü", () => A.Go(new MainMenuScreen()));
            Common.Heading(root, "Ayarlar");
            StatusChip.Create(root);
            selectedPort = Store.Data.settings.port;

            // ---- sol kart: giriş
            var left = UI.Card(root, Color.white, -470f, -50f, 860f, 820f, 34f).transform;
            UI.Label(left, "Giriş modu", 32, Theme.Ink, TextAnchor.MiddleLeft, true).RT().At(0f, 360f, 780f, 50f);
            string[] names = { "Klavye", "Simülasyon", "ESP32 sensör" };
            modeButtons = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                int m = i;
                modeButtons[i] = UI.Button(left, names[i], () => SetMode((InputMode)m), Color.white, Theme.Ink, 26);
                modeButtons[i].RT().At(-262f + i * 262f, 290f, 250f, 72f);
            }

            UI.Label(left, "Seri port (ESP32, 115200 baud)", 28, Theme.Ink, TextAnchor.MiddleLeft, true).RT().At(0f, 205f, 780f, 46f);
            portList = UI.Rect("Ports", left).At(-90f, 140f, 600f, 64f);
            var h = portList.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 12f;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = false;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            UI.Button(left, "Yenile", RefreshPorts, Theme.TealLight, Theme.Teal, 24).RT().At(320f, 140f, 140f, 60f);
            UI.Button(left, "Bağlan", Connect, Theme.Teal, Color.white, 26).RT().At(250f, 60f, 280f, 70f);
            status = UI.Label(left, "", 22, Theme.InkSoft, TextAnchor.MiddleLeft);
            status.RT().At(-150f, 60f, 480f, 80f);

            UI.Label(left, "Mikrofon (Yelkenli oyunu)", 28, Theme.Ink, TextAnchor.MiddleLeft, true).RT().At(0f, -30f, 780f, 46f);
            micButton = UI.Button(left, "", ToggleMic, Theme.TealLight, Theme.Teal, 24);
            micButton.RT().At(-270f, -95f, 240f, 64f);
            micText = UI.Label(left, "", 22, Theme.InkSoft, TextAnchor.MiddleLeft);
            micText.RT().At(140f, -95f, 500f, 64f);

            UI.Label(left, "Ses düzeyi", 28, Theme.Ink, TextAnchor.MiddleLeft, true).RT().At(0f, -175f, 780f, 46f);
            UI.Button(left, "-", () => ChangeVolume(-0.1f), Theme.TealLight, Theme.Teal, 36).RT().At(-350f, -240f, 80f, 64f);
            volumeText = UI.Label(left, "", 28, Theme.Ink, TextAnchor.MiddleCenter, true);
            volumeText.RT().At(-250f, -240f, 120f, 64f);
            UI.Button(left, "+", () => ChangeVolume(0.1f), Theme.TealLight, Theme.Teal, 36).RT().At(-150f, -240f, 80f, 64f);

            UI.Label(left,
                "Klavye: Boşluk = karından nefes al · C = göğüsten nefes al · bırak = yavaşça ver · Shift = hızlı ver · V = yumuşak ses · Shift+V = sert ses",
                21, Theme.InkSoft, TextAnchor.UpperLeft).RT().At(0f, -335f, 780f, 90f);

            // ---- sağ kart: canlı görünüm
            var right = UI.Card(root, Color.white, 470f, -50f, 860f, 820f, 34f).transform;
            UI.Label(right, "Canlı sensör görünümü", 32, Theme.Ink, TextAnchor.MiddleLeft, true).RT().At(0f, 360f, 780f, 50f);
            UI.Label(right, "Karın", 26, Theme.Teal, TextAnchor.MiddleLeft, true).RT().At(-330f, 280f, 140f, 40f);
            abdBar = new Bar(right, 90f, 280f, 600f, 34f, Theme.Teal, false);
            UI.Label(right, "Göğüs", 26, Theme.Coral, TextAnchor.MiddleLeft, true).RT().At(-330f, 220f, 140f, 40f);
            chestBar = new Bar(right, 90f, 220f, 600f, 34f, Theme.Coral, false);
            UI.Label(right, "Derinlik", 26, Theme.Ink, TextAnchor.MiddleLeft, true).RT().At(-330f, 160f, 140f, 40f);
            levelBar = new Bar(right, 90f, 160f, 600f, 34f, Theme.Ink, false);
            liveText = UI.Label(right, "", 24, Theme.InkSoft, TextAnchor.UpperLeft);
            liveText.RT().At(0f, 30f, 780f, 170f);

            calibText = UI.Label(right, "", 22, Theme.InkSoft, TextAnchor.UpperLeft);
            calibText.RT().At(0f, -140f, 780f, 90f);
            UI.Button(right, "Kalibrasyon yap", () => A.Go(new CalibrationScreen(() => new SettingsScreen())), Theme.Teal, Color.white, 28)
                .RT().At(-200f, -260f, 360f, 84f);
            UI.Button(right, "Profili değiştir", () => A.Go(new ProfileScreen()), Theme.TealLight, Theme.Teal, 26)
                .RT().At(200f, -260f, 360f, 84f);
            UI.Label(right, "Kayıt dosyası: " + Store.FilePath, 18, Theme.A(Theme.InkSoft, 0.8f), TextAnchor.UpperLeft)
                .RT().At(0f, -350f, 780f, 60f);

            RefreshPorts();
            RefreshAll();
        }

        void SetMode(InputMode m)
        {
            Store.Data.settings.mode = (int)m;
            Store.Save();
            if (m == InputMode.Sensor) A.CalibratedThisRun = false;
            S.SetMode(m, selectedPort);
            RefreshAll();
        }

        void Connect()
        {
            if (string.IsNullOrEmpty(selectedPort))
            {
                status.text = "Önce listeden bir port seç.";
                noteTimer = 3f;
                return;
            }
            Store.Data.settings.port = selectedPort;
            SetMode(InputMode.Sensor);
        }

        void RefreshPorts()
        {
            UI.ClearChildren(portList);
            var ports = BreathSensor.Ports();
            if (ports.Length == 0)
            {
                var none = UI.Label(portList, BreathSensor.SerialSupported ? "Port bulunamadı" : "Seri port desteği kapalı (README'ye bak)",
                    22, Theme.InkSoft, TextAnchor.MiddleLeft);
                none.RT().sizeDelta = new Vector2(560f, 60f);
                return;
            }
            foreach (var p in ports)
            {
                string name = p;
                bool on = name == selectedPort;
                var b = UI.Button(portList, name, () => { selectedPort = name; RefreshPorts(); },
                    on ? Theme.Ink : Theme.TealLight, on ? Color.white : Theme.Teal, 22);
                b.RT().sizeDelta = new Vector2(130f, 56f);
            }
        }

        void ToggleMic()
        {
            Store.Data.settings.useMic = !Store.Data.settings.useMic;
            Store.Save();
            RefreshAll();
        }

        void ChangeVolume(float d)
        {
            var s = Store.Data.settings;
            s.volume = Mathf.Clamp01(Mathf.Round((s.volume + d) * 10f) / 10f);
            Store.Save();
            A.Sfx.Chime();
            RefreshAll();
        }

        void RefreshAll()
        {
            for (int i = 0; i < modeButtons.Length; i++)
            {
                bool on = (int)S.Mode == i;
                modeButtons[i].SetColors(on ? Theme.Teal : Theme.TealLight, on ? Color.white : Theme.Teal);
            }
            var s = Store.Data.settings;
            micButton.SetText(s.useMic ? "Açık" : "Kapalı");
            string[] devices = Microphone.devices;
            micText.text = !s.useMic ? "Kapalıyken V tuşu ses yerine geçer." :
                devices.Length > 0 ? "Kullanılacak: " + devices[0] : "Mikrofon bulunamadı; V tuşu kullanılacak.";
            volumeText.text = "%" + Mathf.RoundToInt(s.volume * 100f);
            var c = Store.Data.calib;
            calibText.text = c.valid
                ? "Son kalibrasyon: " + FormatDate(c.date) + (A.CalibratedThisRun ? " (bu oturumda yapıldı)" : "")
                : "Henüz kalibrasyon yapılmadı.";
        }

        static string FormatDate(string iso)
        {
            DateTime d;
            return DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out d)
                ? d.ToString("d MMMM yyyy HH:mm", new CultureInfo("tr-TR")) : "-";
        }

        public override void Tick(float dt)
        {
            abdBar.Set(S.Abd);
            chestBar.Set(S.Chest);
            levelBar.Set(S.Level);
            if (noteTimer > 0f) noteTimer -= dt;
            else status.text = S.Status;
            var ci = CultureInfo.InvariantCulture;
            string phase = S.Phase == BreathPhase.Inhale ? "nefes alıyor" : S.Phase == BreathPhase.Exhale ? "nefes veriyor" : "dinleniyor";
            liveText.text =
                "Ham değer:  karın " + S.RawAbd.ToString("0.###", ci) + "   ·   göğüs " + S.RawChest.ToString("0.###", ci) + "\n" +
                "Karın oranı:  %" + Mathf.RoundToInt(S.Ratio * 100f) + "     Akış: " + S.Flow.ToString("0.00", ci) + "/sn\n" +
                "Evre:  " + phase;
        }
    }
}
