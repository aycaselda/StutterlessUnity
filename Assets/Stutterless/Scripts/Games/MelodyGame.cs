using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace Stutterless
{
    /// <summary>
    /// Melodiden Konuşmaya (Python sürümünden taşındı). Ses kayıtları:
    /// Assets/StreamingAssets/audio/{cümle}-{aşama}.wav  (ör. 1-1.wav ... 3-3.wav)
    /// Aşama ilerledikçe alttaki dalga düzleşir: ezgiden günlük konuşmaya.
    /// </summary>
    public class MelodyGame : AppScreen
    {
        static readonly string[][] Stories =
        {
            new[] { "Küçük tilki kapıyı açtı.", "Sen kapıyı açınca kimi görmek isterdin?" },
            new[] { "Minik kuş mavi dala kondu.", "Sen bir kuş olsaydın nereye uçardın?" },
            new[] { "Ada bahçede bir yıldız buldu.", "Sen bahçede ne bulmak isterdin?" },
        };

        static readonly string[][] Stages =
        {
            new[] { "Melodiyle söyle", "Ezgiyi dinle. İstersen aynı ezgiyle eşlik et." },
            new[] { "Konuşmaya yaklaş", "Daha hafif ezgiyi dinle. İstersen cümleyi tekrarla." },
            new[] { "Günlük konuşmayla söyle", "Cümleyi konuşma tonunda dinle. Hazır olunca söyleyebilirsin." },
            new[] { "Kendi cümleni kur", "İstersen soruya kendi cümlenle cevap ver." },
        };

        static readonly float[] WaveAmp = { 46f, 24f, 8f, 0f };

        int story, stage;
        Text progress, title, prompt, directions, status;
        Button back, listen, next;
        RectTransform listenRt;
        WaveGraphic wave;
        readonly List<Image> dots = new List<Image>();
        SessionTracker tracker;
        float t;
        bool finished;

        public override void Build(RectTransform root)
        {
            tracker = new SessionTracker("melodi");
            Common.Background(root, Theme.Lilac, Theme.Bg);
            Common.Blob(root, -820f, 420f, 700f, Theme.A(Theme.LilacDark, 0.35f));
            Common.Back(root, "‹  Çık", () => A.Go(new MainMenuScreen()));
            Common.Heading(root, "Melodiden Konuşmaya");
            progress = UI.Label(root, "", 26, Theme.InkSoft, TextAnchor.MiddleRight, true);
            progress.RT().Corner(1f, 1f, -50f, -44f, 700f, 50f);

            var card = UI.Card(root, Theme.Hex("#ECEDFB"), 0f, 40f, 1360f, 600f, 44f);
            var c = card.transform;

            var waveRt = UI.Rect("Wave", c);
            waveRt.anchorMin = Vector2.zero;
            waveRt.anchorMax = new Vector2(1f, 0f);
            waveRt.pivot = new Vector2(0.5f, 0f);
            waveRt.offsetMin = new Vector2(24f, 0f);
            waveRt.offsetMax = new Vector2(-24f, 0f);
            waveRt.sizeDelta = new Vector2(-48f, 170f);
            wave = waveRt.gameObject.AddComponent<WaveGraphic>();
            wave.color = Theme.A(Theme.LilacDark, 0.55f);
            wave.Wavelength = 420f;
            wave.BaseHeight = 0.45f;
            wave.Speed = 1.2f;

            for (int i = 0; i < Stages.Length; i++)
            {
                var d = UI.Img(c, Gfx.Circle, Theme.LilacDark, "Dot");
                d.RT().At(-60f + i * 40f, 250f, 22f, 22f);
                dots.Add(d);
            }
            title = UI.Label(c, "", 34, Theme.Hex("#5A5FB0"), TextAnchor.MiddleCenter, true);
            title.RT().At(0f, 190f, 1200f, 56f);
            prompt = UI.Label(c, "", 66, Theme.Ink, TextAnchor.MiddleCenter, true);
            prompt.RT().At(0f, 60f, 1240f, 200f);
            directions = UI.Label(c, "", 30, Theme.InkSoft, TextAnchor.MiddleCenter);
            directions.RT().At(0f, -75f, 1200f, 80f);

            back = UI.Button(root, "‹  Geri", Back, Color.white, Theme.Ink, 28);
            back.RT().At(-520f, -385f, 260f, 90f);
            next = UI.Button(root, "Devam  ›", Advance, Theme.Teal, Color.white, 28);
            next.RT().At(520f, -385f, 260f, 90f);

            var listenImg = UI.Img(root, Gfx.Circle, Theme.Hex("#6C70C8"), "Listen");
            listenImg.raycastTarget = true;
            listenRt = listenImg.RT().At(0f, -385f, 150f, 150f);
            listen = listenImg.gameObject.AddComponent<Button>();
            listen.targetGraphic = listenImg;
            listen.onClick.AddListener(Listen);
            UI.Img(listenImg.transform, Gfx.Play, Color.white, "Icon").RT().At(8f, 0f, 58f, 64f);

            status = UI.Label(root, "", 22, Theme.Danger, TextAnchor.MiddleCenter);
            status.RT().At(0f, -490f, 1400f, 40f);

            Render();
        }

        void Listen()
        {
            string file = (story + 1) + "-" + (stage + 1) + ".wav";
            string path = Path.Combine(Path.Combine(Application.streamingAssetsPath, "audio"), file);
            A.StartCoroutine(Load(path, file));
        }

        IEnumerator Load(string path, string file)
        {
            if (!File.Exists(path))
            {
                status.text = "Ses dosyası bulunamadı: StreamingAssets/audio/" + file + "  (README'ye bak)";
                yield break;
            }
            using (var req = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, AudioType.WAV))
            {
                yield return req.SendWebRequest();
                if (Root == null) yield break;
                if (req.result != UnityWebRequest.Result.Success)
                {
                    status.text = "Ses açılamadı: " + req.error;
                    yield break;
                }
                var clip = DownloadHandlerAudioClip.GetContent(req);
                status.text = "";
                A.Sfx.PlayVoice(clip);
            }
        }

        void Back()
        {
            if (stage == 0)
            {
                if (story == 0) return;
                story--;
                stage = Stages.Length - 1;
            }
            else stage--;
            Render();
        }

        void Advance()
        {
            if (stage == Stages.Length - 1)
            {
                if (story == Stories.Length - 1) { Complete(); return; }
                story++;
                stage = 0;
            }
            else stage++;
            Render();
        }

        void Complete()
        {
            if (finished) return;
            finished = true;
            A.Sfx.StopVoice();
            A.Sfx.Win();
            var p = P;
            var before = Progress.Unlocked(p);
            tracker.ExtraWater = 5;
            var rec = tracker.Finish(300, 3);
            var fresh = new List<Badge>();
            if (p != null)
                foreach (var b in Progress.Badges)
                    if (!before.Contains(b.Id) && b.Test(p)) fresh.Add(b);
            A.Go(new ResultScreen(rec, fresh, () => new MelodyGame()));
        }

        void Render()
        {
            A.Sfx.StopVoice();
            status.text = "";
            progress.text = "Cümle " + (story + 1) + " / " + Stories.Length + "   ·   Aşama " + (stage + 1) + " / " + Stages.Length;
            title.text = Stages[stage][0];
            prompt.text = Stories[story][stage == Stages.Length - 1 ? 1 : 0];
            directions.text = Stages[stage][1];
            for (int i = 0; i < dots.Count; i++)
                dots[i].color = i <= stage ? Theme.Hex("#6C70C8") : Theme.LilacDark;
            listen.interactable = stage < Stages.Length - 1;
            listenRt.GetComponent<Image>().color = listen.interactable ? Theme.Hex("#6C70C8") : Theme.A(Theme.LilacDark, 0.6f);
            back.interactable = story > 0 || stage > 0;
            next.SetText(story == Stories.Length - 1 && stage == Stages.Length - 1 ? "Tamamla" : "Devam  ›");
            UI.Punch(prompt.RT(), 0.04f);
        }

        public override void Tick(float dt)
        {
            t += dt;
            wave.Amplitude = Mathf.Lerp(wave.Amplitude, WaveAmp[stage] * (A.Sfx.VoicePlaying ? 1.4f : 1f), 1f - Mathf.Exp(-dt * 4f));
            if (A.Sfx.VoicePlaying)
            {
                float s = 1f + 0.06f * Mathf.Sin(t * 8f);
                listenRt.localScale = new Vector3(s, s, 1f);
            }
            else
            {
                listenRt.localScale = Vector3.Lerp(listenRt.localScale, Vector3.one, 1f - Mathf.Exp(-dt * 10f));
            }
        }

        public override void Exit()
        {
            A.Sfx.StopVoice();
            tracker.Cancel();
        }
    }
}
