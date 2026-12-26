using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Stutterless
{
    /// <summary>
    /// Uygulamanın giriş noktası. Boş bir sahnede Play'e basıldığında kendini kurar:
    /// kamera, EventSystem, Canvas, sensör, mikrofon, ses ve ekran yöneticisi.
    /// </summary>
    public class App : MonoBehaviour
    {
        public static App I { get; private set; }

        public BreathSensor Sensor { get; private set; }
        public VoiceInput Voice { get; private set; }
        public Sfx Sfx { get; private set; }

        /// <summary>Bu çalıştırmada ESP32 kalibrasyonu yapıldı mı?</summary>
        public bool CalibratedThisRun;

        RectTransform screenLayer;
        AppScreen current;
        CanvasGroup currentGroup;
        readonly List<TweenJob> tweens = new List<TweenJob>();

        class TweenJob
        {
            public GameObject Owner;
            public float Time, Duration, Delay;
            public Action<float> Step;
            public Action Done;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("Stutterless App");
            DontDestroyOnLoad(go);
            go.AddComponent<App>();
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;

            Store.Load();
            UI.Font = LoadFont();

            EnsureCamera();
            EnsureEventSystem();
            BuildCanvas();

            Sfx = gameObject.AddComponent<Sfx>();
            Sensor = gameObject.AddComponent<BreathSensor>();
            Voice = gameObject.AddComponent<VoiceInput>();
            Sensor.ApplySettings();

            Go(new SplashScreen());
        }

        static Font LoadFont()
        {
            Font font = null;
            try
            {
                font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Nunito", "Helvetica Neue", "Arial" }, 32);
            }
            catch (Exception)
            {
                font = null;
            }
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }

        static void EnsureCamera()
        {
            if (Camera.main != null) return;
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Theme.Bg;
            cam.orthographic = true;
            DontDestroyOnLoad(go);
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            var module = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
            DontDestroyOnLoad(go);
        }

        void BuildCanvas()
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            UI.Img(canvasGo.transform, null, Theme.Bg, "Background").RT().Stretch();
            screenLayer = UI.Rect("Screens", canvasGo.transform).Stretch();
        }

        /// <summary>Ekran değiştirir. Eski ekran yok edilir, yenisi yumuşakça belirir.</summary>
        public void Go(AppScreen next)
        {
            if (current != null)
            {
                try { current.Exit(); }
                catch (Exception e) { Debug.LogException(e); }
                if (current.Root != null) Destroy(current.Root.gameObject);
            }

            var root = UI.Rect(next.GetType().Name, screenLayer).Stretch();
            currentGroup = root.gameObject.AddComponent<CanvasGroup>();
            currentGroup.alpha = 0f;
            next.Root = root;
            current = next;
            next.Build(root);
        }

        /// <summary>Oyunu başlatır; ESP32 modunda gerekiyorsa önce kalibrasyona yönlendirir.</summary>
        public void StartGame(Func<AppScreen> factory)
        {
            if (Sensor.Mode == InputMode.Sensor && !CalibratedThisRun)
                Go(new CalibrationScreen(factory));
            else
                Go(factory());
        }

        /// <summary>Basit animasyon: step(0..1) her karede çağrılır. Owner yok olursa iptal edilir.</summary>
        public void Animate(GameObject owner, float duration, Action<float> step, Action done = null, float delay = 0f)
        {
            tweens.Add(new TweenJob { Owner = owner, Duration = Mathf.Max(0.0001f, duration), Step = step, Done = done, Delay = delay });
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (currentGroup != null && currentGroup.alpha < 1f)
                currentGroup.alpha = Mathf.Min(1f, currentGroup.alpha + dt * 5f);

            for (int i = tweens.Count - 1; i >= 0; i--)
            {
                if (i >= tweens.Count) continue;
                var tw = tweens[i];
                if (tw.Owner == null) { tweens.RemoveAt(i); continue; }
                if (tw.Delay > 0f) { tw.Delay -= dt; continue; }
                tw.Time += dt;
                float k = Mathf.Clamp01(tw.Time / tw.Duration);
                try { tw.Step(k); }
                catch (Exception e) { Debug.LogException(e); tweens.RemoveAt(i); continue; }
                if (k >= 1f)
                {
                    tweens.RemoveAt(i);
                    if (tw.Done != null)
                    {
                        try { tw.Done(); }
                        catch (Exception e) { Debug.LogException(e); }
                    }
                }
            }

            if (current != null)
            {
                var screen = current;
                screen.Tick(dt);
                if (screen == current && Keys.EscapeDown) screen.OnBack();
            }
        }

        void OnApplicationQuit()
        {
            if (Sensor != null) Sensor.Close();
            Store.Save();
        }
    }

    public static class Ease
    {
        public static float OutCubic(float t) { t = 1f - t; return 1f - t * t * t; }
        public static float InOut(float t) { return t * t * (3f - 2f * t); }
        public static float OutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
