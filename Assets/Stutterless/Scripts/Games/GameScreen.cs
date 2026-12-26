using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Stutterless
{
    /// <summary>Nefes oyunlarının ortak iskeleti: çıkış, yönerge, puan, nefes göstergesi, oturum kaydı.</summary>
    public abstract class GameScreen : AppScreen
    {
        protected BreathSensor S { get { return App.I.Sensor; } }
        protected SessionTracker Tracker;
        protected RectTransform World, Hud;
        protected int Score;
        protected bool Done { get { return finished; } }

        Text cueText, scoreText;
        RectTransform cuePanel;
        BreathMeterView meter;
        bool finished;
        float endTimer;
        int finalStars;

        protected abstract string GameId { get; }
        protected abstract AppScreen CreateNew();
        protected abstract void BuildWorld(RectTransform world);
        protected abstract void Step(float dt);
        protected virtual void OnExit() { }

        protected virtual string KeyboardHint
        {
            get { return "Boşluk: karından nefes al   ·   C: göğüsten nefes al   ·   Bırak: yavaşça ver   ·   Shift: hızlı ver"; }
        }

        public override void Build(RectTransform root)
        {
            Tracker = new SessionTracker(GameId);
            World = UI.Rect("World", root).Stretch();
            BuildWorld(World);

            Hud = UI.Rect("Hud", root).Stretch();
            Common.Back(Hud, "‹  Çık", () => A.Go(new MainMenuScreen()));
            StatusChip.Create(Hud);

            var panel = UI.Box(Hud, Theme.A(Color.white, 0.9f), 34f, "Cue");
            cuePanel = panel.RT().Corner(0.5f, 1f, 0f, -30f, 1000f, 90f);
            cueText = UI.Label(panel.transform, "", 36, Theme.Ink, TextAnchor.MiddleCenter, true);
            cueText.RT().Stretch(20f, 0f, 20f, 0f);

            Text label;
            var chip = UI.Chip(Hud, "Puan  0", Theme.A(Theme.Ink, 0.85f), Color.white, out label, 26);
            chip.RT().Corner(1f, 1f, -40f, -112f, 200f, 56f);
            scoreText = label;

            meter = new BreathMeterView(Hud, -800f, -360f);

            if (S.Mode == InputMode.Keyboard)
            {
                var hint = UI.Label(Hud, KeyboardHint, 22, Theme.Ink, TextAnchor.MiddleCenter, true);
                hint.RT().Corner(0.5f, 0f, 0f, 18f, 1500f, 40f);
                var sh = hint.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(1f, 1f, 1f, 0.7f);
            }
        }

        public override void Tick(float dt)
        {
            meter.Update(S);
            Step(dt);
            if (!finished) return;
            endTimer -= dt;
            if (endTimer <= 0f) GoResult();
        }

        void GoResult()
        {
            var p = P;
            var before = Progress.Unlocked(p);
            var rec = Tracker.Finish(Score, finalStars);
            var fresh = new List<Badge>();
            if (p != null)
                foreach (var b in Progress.Badges)
                    if (!before.Contains(b.Id) && b.Test(p)) fresh.Add(b);
            A.Go(new ResultScreen(rec, fresh, CreateNew));
        }

        protected void Finish(int stars)
        {
            if (finished) return;
            finished = true;
            finalStars = Mathf.Clamp(stars, 1, 3);
            endTimer = 2.6f;
            A.Sfx.Win();
            SetCue("Tebrikler, tamamladın!");
        }

        protected void SetCue(string text)
        {
            if (cueText.text == text) return;
            cueText.text = text;
            UI.Punch(cuePanel, 0.05f);
        }

        protected void AddScore(int v)
        {
            Score += v;
            scoreText.text = "Puan  " + Score;
        }

        protected void Popup(string text, Vector2 pos, Color color)
        {
            UI.Popup(Hud, text, pos, color);
        }

        public override void Exit()
        {
            Tracker.Cancel();
            OnExit();
        }
    }
}
