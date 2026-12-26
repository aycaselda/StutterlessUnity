using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Stutterless
{
    public abstract class AppScreen
    {
        public RectTransform Root;

        public abstract void Build(RectTransform root);
        public virtual void Tick(float dt) { }
        public virtual void Exit() { }
        public virtual void OnBack() { App.I.Go(new MainMenuScreen()); }

        protected static App A { get { return App.I; } }
        protected static Profile P { get { return Store.Current; } }
    }

    // ===================================================================== AÇILIŞ

    public class SplashScreen : AppScreen
    {
        float t;
        bool leaving;
        RectTransform orb, halo;
        Text breathText;

        public override void Build(RectTransform root)
        {
            Common.Background(root, Theme.TealLight, Theme.Bg);
            Common.Blob(root, -760f, 380f, 700f, Theme.A(Theme.Coral, 0.12f));
            Common.Blob(root, 780f, -380f, 800f, Theme.A(Theme.Teal, 0.12f));

            halo = UI.Img(root, Gfx.Soft, Theme.A(Theme.Teal, 0.3f), "Halo").RT().At(0f, 90f, 620f, 620f);
            orb = UI.Img(root, Gfx.Circle, Theme.A(Theme.Teal, 0.92f), "Orb").RT().At(0f, 90f, 260f, 260f);
            breathText = UI.Label(orb, "nefes al", 32, Color.white, TextAnchor.MiddleCenter, true);
            breathText.RT().Stretch();

            UI.Label(root, "Stutterless", 104, Theme.Ink, TextAnchor.MiddleCenter, true).RT().At(0f, -170f, 1200f, 140f);
            UI.Label(root, "Nefes ve konuşma alıştırmaları", 36, Theme.InkSoft, TextAnchor.MiddleCenter).RT().At(0f, -255f, 1200f, 60f);
            UI.Label(root, "Başlamak için tıkla", 26, Theme.A(Theme.InkSoft, 0.8f), TextAnchor.MiddleCenter).RT().At(0f, -440f, 800f, 50f);

            var tap = UI.Img(root, null, new Color(0f, 0f, 0f, 0f), "Tap");
            tap.raycastTarget = true;
            tap.RT().Stretch();
            tap.gameObject.AddComponent<Button>().onClick.AddListener(Next);
        }

        public override void Tick(float dt)
        {
            t += dt;
            float k = 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI * 2f / 4f);
            float s = 0.85f + 0.3f * k;
            orb.localScale = new Vector3(s, s, 1f);
            halo.localScale = new Vector3(s * 1.05f, s * 1.05f, 1f);
            breathText.text = Mathf.Sin(t * Mathf.PI * 2f / 4f) >= 0f ? "nefes al" : "nefes ver";
            if (t > 4.5f) Next();
        }

        void Next()
        {
            if (leaving) return;
            leaving = true;
            if (Store.Current == null) A.Go(new ProfileScreen());
            else A.Go(new MainMenuScreen());
        }

        public override void OnBack() { }
    }

    // ===================================================================== PROFİL

    public class ProfileScreen : AppScreen
    {
        public static readonly string[] Palette = { "#E87766", "#34776D", "#F2B544", "#6C8CD5", "#B57CCB", "#5DB3A6" };

        RectTransform form;
        InputField nameInput;
        Text formError;
        int picked;
        readonly List<Image> swatchRings = new List<Image>();

        public static Color ColorOf(Profile p)
        {
            return Theme.Hex(Palette[Mathf.Abs(p.color) % Palette.Length]);
        }

        public static RectTransform Avatar(Transform parent, Profile p, float x, float y, float size)
        {
            var c = UI.Img(parent, Gfx.Circle, ColorOf(p), "Avatar");
            var rt = c.RT().At(x, y, size, size);
            UI.Label(c.transform, p.Initial, Mathf.RoundToInt(size * 0.45f), Color.white, TextAnchor.MiddleCenter, true).RT().Stretch();
            return rt;
        }

        public override void Build(RectTransform root)
        {
            Common.Background(root, Theme.TealLight, Theme.Bg);
            Common.Blob(root, -800f, -360f, 700f, Theme.A(Theme.Sun, 0.18f));
            if (Store.Current != null) Common.Back(root, "‹  Ana menü", () => A.Go(new MainMenuScreen()));

            UI.Label(root, "Kim oynuyor?", 76, Theme.Ink, TextAnchor.MiddleCenter, true).RT().At(0f, 330f, 1400f, 110f);
            UI.Label(root, "Kendi oyuncunu seç ya da yeni bir oyuncu ekle.", 32, Theme.InkSoft, TextAnchor.MiddleCenter).RT().At(0f, 250f, 1400f, 56f);

            var profiles = Store.Data.profiles;
            bool canAdd = profiles.Count < 6;
            int n = profiles.Count + (canAdd ? 1 : 0);
            const float w = 250f, gap = 36f;
            float total = n * w + (n - 1) * gap;
            float x0 = -total / 2f + w / 2f;

            for (int i = 0; i < profiles.Count; i++)
            {
                var p = profiles[i];
                float x = x0 + i * (w + gap);
                var card = UI.Card(root, Color.white, x, -20f, w, 320f, 34f);
                card.raycastTarget = true;
                Avatar(card.transform, p, 0f, 45f, 160f);
                UI.Label(card.transform, p.name, 32, Theme.Ink, TextAnchor.MiddleCenter, true).RT().At(0f, -95f, w - 20f, 50f);
                int streak = Progress.CurrentStreak(p);
                UI.Label(card.transform, streak > 0 ? streak + " gün seri" : p.sessions.Count + " alıştırma", 22, Theme.InkSoft, TextAnchor.MiddleCenter).RT().At(0f, -132f, w - 20f, 34f);
                card.gameObject.AddComponent<Button>().onClick.AddListener(() => Select(p));
                card.transform.parent.gameObject.AddComponent<Hover>();
            }

            if (canAdd)
            {
                float x = x0 + profiles.Count * (w + gap);
                var add = UI.Card(root, Theme.A(Color.white, 0.6f), x, -20f, w, 320f, 34f);
                add.raycastTarget = true;
                UI.Img(add.transform, Gfx.Circle, Theme.TealLight).RT().At(0f, 45f, 160f, 160f);
                UI.Label(add.transform, "+", 96, Theme.Teal, TextAnchor.MiddleCenter, true).RT().At(0f, 52f, 160f, 160f);
                UI.Label(add.transform, "Yeni oyuncu", 30, Theme.Teal, TextAnchor.MiddleCenter, true).RT().At(0f, -95f, w - 20f, 50f);
                add.gameObject.AddComponent<Button>().onClick.AddListener(ShowForm);
                add.transform.parent.gameObject.AddComponent<Hover>();
            }

            BuildForm(root);
            if (profiles.Count == 0) ShowForm();
        }

        void BuildForm(RectTransform root)
        {
            form = UI.Rect("Form", root).Stretch();
            var dim = UI.Img(form, null, new Color(0.08f, 0.15f, 0.17f, 0.45f), "Dim");
            dim.raycastTarget = true;
            dim.RT().Stretch();
            var card = UI.Card(form, Theme.Bg, 0f, 0f, 820f, 560f, 40f);
            card.raycastTarget = true;
            var c = card.transform;
            UI.Label(c, "Yeni oyuncu", 48, Theme.Ink, TextAnchor.MiddleCenter, true).RT().At(0f, 205f, 700f, 70f);
            UI.Label(c, "Adın ne?", 28, Theme.InkSoft, TextAnchor.MiddleLeft).RT().At(0f, 130f, 600f, 44f);
            nameInput = UI.TextInput(c, "Örneğin: Ada", 36);
            nameInput.characterLimit = 16;
            nameInput.RT().At(0f, 70f, 600f, 84f);
            UI.Label(c, "Rengini seç", 28, Theme.InkSoft, TextAnchor.MiddleLeft).RT().At(0f, -10f, 600f, 44f);

            swatchRings.Clear();
            for (int i = 0; i < Palette.Length; i++)
            {
                int index = i;
                float x = -250f + i * 100f;
                var ring = UI.Img(c, Gfx.Ring, Theme.Ink, "Ring");
                ring.RT().At(x, -80f, 92f, 92f);
                swatchRings.Add(ring);
                var sw = UI.Img(c, Gfx.Circle, Theme.Hex(Palette[i]), "Swatch");
                sw.raycastTarget = true;
                sw.RT().At(x, -80f, 70f, 70f);
                sw.gameObject.AddComponent<Button>().onClick.AddListener(() => Pick(index));
                sw.gameObject.AddComponent<Hover>().Amount = 1.12f;
            }
            Pick(UnityEngine.Random.Range(0, Palette.Length));

            formError = UI.Label(c, "", 24, Theme.Danger, TextAnchor.MiddleCenter);
            formError.RT().At(0f, -150f, 700f, 40f);

            UI.Button(c, "Vazgeç", HideForm, Color.white, Theme.Ink, 28).RT().At(-150f, -215f, 260f, 80f);
            UI.Button(c, "Kaydet", SaveNew, Theme.Teal, Color.white, 28).RT().At(150f, -215f, 260f, 80f);
            form.gameObject.SetActive(false);
        }

        void Pick(int i)
        {
            picked = i;
            for (int k = 0; k < swatchRings.Count; k++) swatchRings[k].enabled = k == i;
        }

        void ShowForm()
        {
            form.gameObject.SetActive(true);
            nameInput.text = "";
            formError.text = "";
            nameInput.ActivateInputField();
        }

        void HideForm()
        {
            if (Store.Data.profiles.Count == 0)
            {
                formError.text = "Başlamak için bir oyuncu oluşturmalısın.";
                return;
            }
            form.gameObject.SetActive(false);
        }

        void SaveNew()
        {
            string name = nameInput.text.Trim();
            if (name.Length == 0)
            {
                formError.text = "Bir isim yazmalısın.";
                return;
            }
            var p = new Profile { id = Guid.NewGuid().ToString("N"), name = name, color = picked };
            Store.Data.profiles.Add(p);
            Select(p);
        }

        void Select(Profile p)
        {
            Store.Data.lastProfile = p.id;
            Store.Save();
            A.Go(new MainMenuScreen());
        }

        public override void OnBack()
        {
            if (form.gameObject.activeSelf) HideForm();
            else if (Store.Current != null) A.Go(new MainMenuScreen());
        }
    }

    // ===================================================================== ANA MENÜ

    public class MainMenuScreen : AppScreen
    {
        static readonly string[] Tips =
        {
            "İpucu: Bir elini karnına, diğerini göğsüne koy. Nefes alırken karnındaki el yükselsin.",
            "İpucu: Nefesi burundan al, ağızdan yavaşça ver. Acele yok.",
            "İpucu: Konuşmaya nefes verirken başla; ilk sesi yumuşacık çıkar.",
            "İpucu: Omuzların kalkmıyorsa karından nefes alıyorsun demektir.",
            "İpucu: Her gün birkaç dakika, haftada bir uzun alıştırmadan daha etkilidir."
        };

        public override void Build(RectTransform root)
        {
            var p = P;
            if (p == null) { A.Go(new ProfileScreen()); return; }

            Common.Background(root, Theme.Hex("#EAF4F1"), Theme.Bg);
            Common.Blob(root, -900f, 520f, 640f, Theme.A(Theme.Teal, 0.10f));
            Common.Blob(root, 900f, -520f, 760f, Theme.A(Theme.Coral, 0.10f));

            var avatar = ProfileScreen.Avatar(root, p, -850f, 430f, 120f);
            var avatarBtn = avatar.gameObject.AddComponent<Button>();
            avatar.GetComponent<Image>().raycastTarget = true;
            avatarBtn.onClick.AddListener(() => A.Go(new ProfileScreen()));
            avatar.gameObject.AddComponent<Hover>();

            UI.Label(root, "Merhaba, " + p.name + "!", 60, Theme.Ink, TextAnchor.MiddleLeft, true).RT().Corner(0f, 1f, 200f, -42f, 1100f, 84f);
            UI.Label(root, "Bugün hangi alıştırmayı yapalım?", 30, Theme.InkSoft).RT().Corner(0f, 1f, 202f, -122f, 1100f, 48f);
            StatusChip.Create(root);

            int streak = Progress.CurrentStreak(p);
            Text streakLabel;
            var streakChip = UI.Chip(root, streak > 0 ? streak + " gün üst üste!" : "Bugün ilk alıştırmanı yap", Theme.SunLight, Theme.Hex("#8A5A00"), out streakLabel, 22);
            streakChip.RT().Corner(1f, 1f, -40f, -110f, 200f, 50f);

            GameCard(root, -560f, 180f, Theme.CoralLight, "Sıcak Hava Balonu", "Karnınla nefes al, balonu yükselt. Yavaşça ver, süzül.", Icons.Balloon, () => new BalloonGame());
            GameCard(root, 80f, 180f, Theme.SunLight, "Mum", "Mumu söndürmeden yavaş ve uzun nefes ver.", Icons.Candle, () => new CandleGame());
            GameCard(root, -560f, -150f, Theme.TealLight, "Yelkenli", "Nefes verirken yumuşacık bir sesle rüzgâr estir.", Icons.Boat, () => new SailGame());
            GameCard(root, 80f, -150f, Theme.Lilac, "Melodiden Konuşmaya", "Cümleyi ezgiden günlük konuşmaya taşı.", Icons.Melody, () => new MelodyGame());

            // Bahçe kartı
            var garden = UI.Card(root, Color.white, 650f, 140f, 440f, 400f, 34f);
            garden.raycastTarget = true;
            var area = UI.Rect("GardenArea", garden.transform).At(0f, 30f, 400f, 280f);
            area.gameObject.AddComponent<RectMask2D>();
            int water = Progress.Water(p);
            GardenView.Build(area, 400f, 280f, water, false);
            UI.Label(garden.transform, "Bahçem", 32, Theme.Ink, TextAnchor.MiddleLeft, true).RT().At(0f, -145f, 380f, 46f);
            int next = Progress.WaterPerFlower - water % Progress.WaterPerFlower;
            UI.Label(garden.transform, water + " damla · sonraki çiçeğe " + next, 22, Theme.InkSoft, TextAnchor.MiddleLeft).RT().At(0f, -180f, 380f, 34f);
            garden.gameObject.AddComponent<Button>().onClick.AddListener(() => A.Go(new ProgressScreen()));
            garden.transform.parent.gameObject.AddComponent<Hover>().Amount = 1.02f;

            UI.Button(root, "İlerlemem ve rozetler", () => A.Go(new ProgressScreen()), Theme.Teal, Color.white, 28).RT().At(650f, -140f, 440f, 84f);
            UI.Button(root, "Veli / terapist paneli", () => A.Go(new ParentGateScreen()), Color.white, Theme.Ink, 26).RT().At(650f, -240f, 440f, 76f);
            UI.Button(root, "Ayarlar", () => A.Go(new SettingsScreen()), Color.white, Theme.Ink, 26).RT().At(650f, -330f, 440f, 76f);

            var tip = UI.Label(root, Tips[UnityEngine.Random.Range(0, Tips.Length)], 26, Theme.InkSoft, TextAnchor.MiddleLeft);
            tip.fontStyle = FontStyle.Italic;
            tip.RT().At(-240f, -400f, 1240f, 80f);
        }

        void GameCard(RectTransform root, float x, float y, Color color, string title, string desc,
            Action<RectTransform> icon, Func<AppScreen> factory)
        {
            var card = UI.Card(root, color, x, y, 600f, 290f, 36f);
            card.raycastTarget = true;
            var iconRt = UI.Rect("Icon", card.transform).At(-195f, 0f, 200f, 200f);
            icon(iconRt);
            var titleText = UI.Label(card.transform, title, 38, Theme.Ink, TextAnchor.MiddleLeft, true);
            titleText.resizeTextForBestFit = true;
            titleText.resizeTextMinSize = 26;
            titleText.resizeTextMaxSize = 38;
            titleText.RT().At(95f, 78f, 380f, 56f);
            UI.Label(card.transform, desc, 24, Theme.InkSoft, TextAnchor.UpperLeft).RT().At(95f, 0f, 380f, 90f);
            var play = UI.Box(card.transform, Theme.Ink, 26f, "Play");
            play.RT().At(185f, -95f, 150f, 56f);
            UI.Label(play.transform, "Oyna  ›", 24, Color.white, TextAnchor.MiddleCenter, true).RT().Stretch();
            card.gameObject.AddComponent<Button>().onClick.AddListener(() => { A.Sfx.Click(); A.StartGame(factory); });
            card.transform.parent.gameObject.AddComponent<Hover>().Amount = 1.025f;
        }

        public override void OnBack() { }
    }
}
