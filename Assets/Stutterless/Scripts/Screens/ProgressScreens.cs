using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Stutterless
{
    // ===================================================================== SONUÇ

    public class ResultScreen : AppScreen
    {
        readonly SessionRecord rec;
        readonly List<Badge> fresh;
        readonly Func<AppScreen> replay;

        public ResultScreen(SessionRecord rec, List<Badge> fresh, Func<AppScreen> replay)
        {
            this.rec = rec;
            this.fresh = fresh ?? new List<Badge>();
            this.replay = replay;
        }

        public override void Build(RectTransform root)
        {
            Common.Background(root, Theme.Hex("#FFF4E0"), Theme.Bg);
            Common.Blob(root, -820f, 420f, 700f, Theme.A(Theme.Sun, 0.22f));
            Common.Blob(root, 840f, -420f, 760f, Theme.A(Theme.Teal, 0.12f));

            string head = rec.stars >= 3 ? "Muhteşem!" : rec.stars == 2 ? "Çok güzel!" : "Güzel başlangıç!";
            UI.Label(root, head, 84, Theme.Ink, TextAnchor.MiddleCenter, true).RT().At(0f, 390f, 1400f, 110f);
            UI.Label(root, Progress.GameName(rec.game) + " tamamlandı", 32, Theme.InkSoft, TextAnchor.MiddleCenter).RT().At(0f, 315f, 1400f, 50f);

            for (int i = 0; i < 3; i++)
            {
                bool on = i < rec.stars;
                var star = Common.Star(root, (i - 1) * 190f, 175f + (i == 1 ? 25f : 0f), i == 1 ? 190f : 160f, on);
                var rt = star.RT();
                rt.localScale = Vector3.zero;
                int index = i;
                A.Animate(star.gameObject, 0.5f, k =>
                {
                    float s = Ease.OutBack(k);
                    rt.localScale = new Vector3(s, s, 1f);
                }, () => { if (index < rec.stars) A.Sfx.Pop(); }, 0.25f + i * 0.25f);
            }

            var ci = CultureInfo.GetCultureInfo("tr-TR");
            string[] labels, values;
            if (rec.game == "melodi")
            {
                labels = new[] { "Cümle", "Aşama", "Süre", "Puan" };
                values = new[] { "3", "12", Duration(rec.duration), rec.score.ToString() };
            }
            else
            {
                labels = new[] { "Nefes", "Karın nefesi", "En uzun verme", "Puan" };
                values = new[]
                {
                    rec.breaths.ToString(),
                    rec.breaths > 0 ? "%" + Mathf.RoundToInt(rec.avgRatio * 100f) : "-",
                    rec.longestExhale.ToString("0.0", ci) + " sn",
                    rec.score.ToString()
                };
            }
            for (int i = 0; i < 4; i++)
            {
                var tile = UI.Card(root, Color.white, -555f + i * 370f, -30f, 330f, 170f, 30f).transform;
                UI.Label(tile, values[i], 54, Theme.Ink, TextAnchor.MiddleCenter, true).RT().At(0f, 22f, 300f, 72f);
                UI.Label(tile, labels[i], 24, Theme.InkSoft, TextAnchor.MiddleCenter).RT().At(0f, -45f, 300f, 40f);
            }

            UI.Img(root, Gfx.Drop, Theme.Hex("#5AA8C8")).RT().At(-260f, -175f, 34f, 46f);
            UI.Label(root, rec.goodBreaths > 0
                    ? "Bahçene " + rec.goodBreaths + " damla su eklendi!"
                    : "Karından nefes aldıkça bahçen sulanır.",
                30, Theme.Teal, TextAnchor.MiddleLeft, true).RT().At(60f, -175f, 600f, 50f);

            for (int i = 0; i < fresh.Count && i < 3; i++)
            {
                Text t;
                var chip = UI.Chip(root, "Yeni rozet: " + fresh[i].Title, Theme.Gold, Color.white, out t, 24);
                chip.RT().At((i - (Mathf.Min(fresh.Count, 3) - 1) / 2f) * 400f, -255f, 300f, 54f);
            }

            UI.Button(root, "Tekrar oyna", () => A.StartGame(replay), Theme.Teal, Color.white, 30).RT().At(-380f, -390f, 340f, 92f);
            UI.Button(root, "Bahçem", () => A.Go(new ProgressScreen()), Color.white, Theme.Ink, 28).RT().At(0f, -390f, 340f, 92f);
            UI.Button(root, "Ana menü", () => A.Go(new MainMenuScreen()), Color.white, Theme.Ink, 28).RT().At(380f, -390f, 340f, 92f);
        }

        static string Duration(float s)
        {
            int total = Mathf.RoundToInt(s);
            return (total / 60) + ":" + (total % 60).ToString("00");
        }
    }

    // ===================================================================== İLERLEME (ÇOCUK)

    public class ProgressScreen : AppScreen
    {
        public override void Build(RectTransform root)
        {
            var p = P;
            if (p == null) { A.Go(new ProfileScreen()); return; }
            Common.Background(root, Theme.Hex("#EAF4F1"), Theme.Bg);
            Common.Back(root, "‹  Ana menü", () => A.Go(new MainMenuScreen()));
            Common.Heading(root, p.name + " · Bahçem ve rozetlerim");

            int water = Progress.Water(p);
            var garden = UI.Card(root, Color.white, -485f, 90f, 900f, 520f, 36f);
            var area = UI.Rect("GardenArea", garden.transform).At(0f, 25f, 860f, 430f);
            area.gameObject.AddComponent<RectMask2D>();
            GardenView.Build(area, 860f, 430f, water, true);
            int next = Progress.WaterPerFlower - water % Progress.WaterPerFlower;
            UI.Label(garden.transform, "Her karın nefesi bir damla su. " + Progress.WaterPerFlower + " damla bir çiçek açtırır. Sonraki çiçeğe " + next + " damla kaldı.",
                24, Theme.InkSoft, TextAnchor.MiddleCenter).RT().At(0f, -225f, 860f, 50f);

            string[] labels = { "gün üst üste", "alıştırma", "damla su" };
            string[] values = { Progress.CurrentStreak(p).ToString(), p.sessions.Count.ToString(), water.ToString() };
            Color[] colors = { Theme.SunLight, Theme.TealLight, Theme.Lilac };
            for (int i = 0; i < 3; i++)
            {
                var tile = UI.Card(root, colors[i], -785f + i * 300f, -320f, 280f, 160f, 30f).transform;
                UI.Label(tile, values[i], 60, Theme.Ink, TextAnchor.MiddleCenter, true).RT().At(0f, 20f, 260f, 80f);
                UI.Label(tile, labels[i], 24, Theme.InkSoft, TextAnchor.MiddleCenter).RT().At(0f, -45f, 260f, 40f);
            }

            UI.Label(root, "Rozetler", 40, Theme.Ink, TextAnchor.MiddleLeft, true).RT().At(470f, 330f, 860f, 60f);
            var unlocked = Progress.Unlocked(p);
            for (int i = 0; i < Progress.Badges.Length; i++)
            {
                var b = Progress.Badges[i];
                bool on = unlocked.Contains(b.Id);
                float x = 255f + (i % 2) * 435f;
                float y = 240f - (i / 2) * 124f;
                var card = UI.Card(root, on ? Color.white : Theme.A(Color.white, 0.5f), x, y, 420f, 110f, 26f).transform;
                UI.Img(card, Gfx.Circle, on ? Theme.SunLight : Theme.A(Theme.Ink, 0.06f)).RT().At(-152f, 0f, 84f, 84f);
                Common.Star(card, -152f, 2f, 58f, on);
                UI.Label(card, b.Title, 26, on ? Theme.Ink : Theme.A(Theme.Ink, 0.5f), TextAnchor.MiddleLeft, true).RT().At(50f, 20f, 300f, 38f);
                var desc = UI.Label(card, b.Desc, 19, Theme.A(Theme.InkSoft, on ? 1f : 0.6f), TextAnchor.UpperLeft);
                desc.RT().At(50f, -22f, 300f, 50f);
            }
        }
    }

    // ===================================================================== VELİ GİRİŞİ

    public class ParentGateScreen : AppScreen
    {
        InputField pin;
        Text error;

        public override void Build(RectTransform root)
        {
            Common.Background(root, Theme.Lilac, Theme.Bg);
            Common.Back(root, "‹  Ana menü", () => A.Go(new MainMenuScreen()));
            var card = UI.Card(root, Color.white, 0f, 0f, 760f, 520f, 40f).transform;
            UI.Label(card, "Veli / terapist paneli", 46, Theme.Ink, TextAnchor.MiddleCenter, true).RT().At(0f, 185f, 700f, 70f);
            UI.Label(card, "Bu bölümde ayrıntılı grafikler var. Devam etmek için PIN gir.", 26, Theme.InkSoft, TextAnchor.MiddleCenter).RT().At(0f, 110f, 640f, 80f);
            pin = UI.TextInput(card, "PIN", 40);
            pin.contentType = InputField.ContentType.Pin;
            pin.characterLimit = 8;
            pin.RT().At(0f, 10f, 360f, 90f);
            error = UI.Label(card, "Varsayılan PIN: 1234 (panelden değiştirebilirsin)", 22, Theme.InkSoft, TextAnchor.MiddleCenter);
            error.RT().At(0f, -75f, 640f, 40f);
            UI.Button(card, "Giriş", Submit, Theme.Teal, Color.white, 30).RT().At(0f, -170f, 300f, 88f);
            pin.ActivateInputField();
        }

        void Submit()
        {
            if (pin.text == Store.Data.settings.pin) A.Go(new ParentPanelScreen());
            else
            {
                error.text = "PIN yanlış, tekrar dene.";
                error.color = Theme.Danger;
                pin.text = "";
                pin.ActivateInputField();
            }
        }

        public override void Tick(float dt)
        {
#if ENABLE_INPUT_SYSTEM
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) Submit();
#else
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Submit();
#endif
        }
    }

    // ===================================================================== VELİ PANELİ

    public class ParentPanelScreen : AppScreen
    {
        Text message;
        InputField newPin;

        public override void Build(RectTransform root)
        {
            var p = P;
            if (p == null) { A.Go(new ProfileScreen()); return; }
            Common.Background(root, Theme.Hex("#F0F1FA"), Theme.Bg);
            Common.Back(root, "‹  Ana menü", () => A.Go(new MainMenuScreen()));
            Common.Heading(root, "Veli / terapist paneli · " + p.name);

            var tr = CultureInfo.GetCultureInfo("tr-TR");
            var breathSessions = p.sessions.FindAll(s => s.breaths > 0);
            float totalMin = 0f;
            foreach (var s in p.sessions) totalMin += s.duration / 60f;
            var weekAgo = DateTime.Now.AddDays(-7);
            float weekRatio = 0f;
            int weekN = 0;
            float longest = 0f;
            foreach (var s in breathSessions)
            {
                if (s.Date >= weekAgo) { weekRatio += s.avgRatio; weekN++; }
                longest = Mathf.Max(longest, s.longestExhale);
            }

            string[] labels = { "Toplam oturum", "Toplam süre", "Son 7 gün karın oranı", "En uzun nefes verme" };
            string[] values =
            {
                p.sessions.Count.ToString(),
                totalMin.ToString("0", tr) + " dk",
                weekN > 0 ? "%" + Mathf.RoundToInt(weekRatio / weekN * 100f) : "-",
                longest.ToString("0.0", tr) + " sn"
            };
            for (int i = 0; i < 4; i++)
            {
                var tile = UI.Card(root, Color.white, -675f + i * 450f, 330f, 420f, 130f, 28f).transform;
                UI.Label(tile, values[i], 46, Theme.Ink, TextAnchor.MiddleLeft, true).RT().At(0f, 18f, 370f, 60f);
                UI.Label(tile, labels[i], 22, Theme.InkSoft, TextAnchor.MiddleLeft).RT().At(0f, -35f, 370f, 34f);
            }

            var recent = breathSessions.Count > 20 ? breathSessions.GetRange(breathSessions.Count - 20, 20) : breathSessions;
            var ratios = new List<float>();
            var exhales = new List<float>();
            float maxExhale = 8f;
            foreach (var s in recent)
            {
                ratios.Add(s.avgRatio * 100f);
                exhales.Add(s.longestExhale);
                maxExhale = Mathf.Max(maxExhale, Mathf.Ceil(s.longestExhale * 1.2f));
            }
            Chart(root, -450f, 20f, "Karın nefesi oranı (%) · son " + recent.Count + " oturum", ratios, 0f, 100f, 65f, Theme.Teal, "%");
            Chart(root, 450f, 20f, "En uzun nefes verme (sn) · son " + recent.Count + " oturum", exhales, 0f, maxExhale, 6f, Theme.Coral, "");

            // Son oturumlar tablosu
            var table = UI.Card(root, Color.white, -300f, -360f, 1260f, 280f, 28f).transform;
            string[] heads = { "Tarih", "Oyun", "Süre", "Nefes", "Karın %", "En uzun", "Yıldız" };
            float[] xs = { -590f, -390f, -130f, 20f, 160f, 310f, 470f };
            float[] ws = { 200f, 260f, 140f, 130f, 140f, 150f, 120f };
            for (int c = 0; c < heads.Length; c++)
                UI.Label(table, heads[c], 22, Theme.InkSoft, TextAnchor.MiddleLeft, true).RT().At(xs[c] + ws[c] / 2f, 105f, ws[c], 36f);
            int shown = 0;
            for (int i = p.sessions.Count - 1; i >= 0 && shown < 5; i--, shown++)
            {
                var s = p.sessions[i];
                float y = 60f - shown * 42f;
                string[] cells =
                {
                    s.Date == DateTime.MinValue ? "-" : s.Date.ToString("dd.MM HH:mm", tr),
                    Progress.GameName(s.game),
                    s.duration.ToString("0", tr) + " sn",
                    s.breaths.ToString(),
                    s.breaths > 0 ? "%" + Mathf.RoundToInt(s.avgRatio * 100f) : "-",
                    s.breaths > 0 ? s.longestExhale.ToString("0.0", tr) + " sn" : "-",
                    s.stars + " / 3"
                };
                for (int c = 0; c < cells.Length; c++)
                    UI.Label(table, cells[c], 22, Theme.Ink, TextAnchor.MiddleLeft).RT().At(xs[c] + ws[c] / 2f, y, ws[c], 36f);
            }
            if (p.sessions.Count == 0)
                UI.Label(table, "Henüz oturum yok.", 24, Theme.InkSoft, TextAnchor.MiddleCenter).RT().At(0f, 0f, 800f, 40f);

            // Sağ alt: işlemler
            var actions = UI.Card(root, Color.white, 650f, -360f, 500f, 280f, 28f).transform;
            UI.Button(actions, "CSV olarak dışa aktar", ExportCsv, Theme.Teal, Color.white, 26).RT().At(0f, 85f, 440f, 74f);
            newPin = UI.TextInput(actions, "Yeni PIN", 28);
            newPin.contentType = InputField.ContentType.Pin;
            newPin.characterLimit = 8;
            newPin.RT().At(-95f, 0f, 250f, 70f);
            UI.Button(actions, "PIN değiştir", ChangePin, Theme.TealLight, Theme.Teal, 24).RT().At(130f, 0f, 180f, 70f);
            message = UI.Label(actions, "", 19, Theme.InkSoft, TextAnchor.UpperLeft);
            message.RT().At(0f, -90f, 450f, 90f);
        }

        void Chart(RectTransform root, float x, float y, string title, List<float> values, float min, float max, float target, Color color, string unit)
        {
            var card = UI.Card(root, Color.white, x, y, 860f, 330f, 28f).transform;
            UI.Label(card, title, 26, Theme.Ink, TextAnchor.MiddleLeft, true).RT().At(0f, 130f, 800f, 40f);
            if (values.Count < 2)
            {
                UI.Label(card, "Grafik için en az 2 oturum gerekli.", 24, Theme.InkSoft, TextAnchor.MiddleCenter).RT().At(0f, -10f, 800f, 40f);
                return;
            }
            var chartRt = UI.Rect("Chart", card).At(40f, -20f, 720f, 220f);
            var chart = chartRt.gameObject.AddComponent<LineChart>();
            chart.Line = color;
            chart.TargetValue = target;
            chart.TargetColor = Theme.A(color, 0.35f);
            chart.SetData(values, min, max);
            var ci = CultureInfo.GetCultureInfo("tr-TR");
            for (int g = 0; g <= 2; g++)
            {
                float v = Mathf.Lerp(min, max, g / 2f);
                UI.Label(card, unit + v.ToString("0", ci), 18, Theme.InkSoft, TextAnchor.MiddleRight).RT().At(-365f, -130f + g * 110f, 70f, 30f);
            }
            UI.Label(card, "Kesikli çizgi: hedef (" + unit + target.ToString("0", ci) + ")", 18, Theme.InkSoft, TextAnchor.MiddleRight).RT().At(150f, -150f, 500f, 28f);
        }

        void ExportCsv()
        {
            var p = P;
            var tr = new CultureInfo("tr-TR");
            var sb = new StringBuilder();
            sb.AppendLine("Tarih;Oyun;Süre (sn);Nefes;Karın nefesi;Ort. karın oranı (%);En uzun verme (sn);Ort. verme (sn);Puan;Yıldız");
            foreach (var s in p.sessions)
            {
                sb.Append(s.Date == DateTime.MinValue ? "" : s.Date.ToString("dd.MM.yyyy HH:mm", tr)).Append(';')
                  .Append(Progress.GameName(s.game)).Append(';')
                  .Append(s.duration.ToString("0.0", tr)).Append(';')
                  .Append(s.breaths).Append(';')
                  .Append(s.goodBreaths).Append(';')
                  .Append((s.avgRatio * 100f).ToString("0.0", tr)).Append(';')
                  .Append(s.longestExhale.ToString("0.0", tr)).Append(';')
                  .Append(s.avgExhale.ToString("0.0", tr)).Append(';')
                  .Append(s.score).Append(';')
                  .Append(s.stars).AppendLine();
            }
            try
            {
                string safe = new string(Array.FindAll(p.name.ToCharArray(), char.IsLetterOrDigit));
                if (safe.Length == 0) safe = "oyuncu";
                string path = Path.Combine(Application.persistentDataPath,
                    "stutterless_" + safe + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv");
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
                message.text = "Kaydedildi: " + path;
                Application.OpenURL("file:///" + Application.persistentDataPath.Replace('\\', '/'));
            }
            catch (Exception e)
            {
                message.text = "Kaydedilemedi: " + e.Message;
            }
        }

        void ChangePin()
        {
            string v = newPin.text.Trim();
            if (v.Length < 4)
            {
                message.text = "PIN en az 4 haneli olmalı.";
                return;
            }
            Store.Data.settings.pin = v;
            Store.Save();
            newPin.text = "";
            message.text = "PIN değiştirildi.";
        }
    }
}
