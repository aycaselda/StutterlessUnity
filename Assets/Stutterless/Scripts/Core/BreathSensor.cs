using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Threading;
using UnityEngine;
#if NET_4_6
using System.IO.Ports;
#endif

namespace Stutterless
{
    public enum InputMode { Keyboard = 0, Simulation = 1, Sensor = 2 }
    public enum BreathPhase { Rest, Inhale, Exhale }

    /// <summary>Tamamlanan bir nefesin özeti.</summary>
    public struct BreathInfo
    {
        public float Inhale;   // nefes alma süresi (sn)
        public float Exhale;   // nefes verme süresi (sn)
        public float Depth;    // 0..1 en yüksek seviye
        public float Ratio;    // karın / (karın + göğüs), 0..1
        public float Time;

        public bool Good { get { return Depth >= 0.4f && Ratio >= 0.55f; } }
    }

    /// <summary>
    /// ESP32 + HX711 kemerlerinden "karın,göğüs\n" satırlarını okur (ayrı thread'de),
    /// kalibrasyonla 0..1 aralığına çevirir ve nefes evrelerini algılar.
    /// Sensör yokken klavye ya da simülasyon aynı veriyi üretir.
    /// </summary>
    public class BreathSensor : MonoBehaviour
    {
        public InputMode Mode { get; private set; }
        public string PortName { get; private set; }
        public string Status { get; private set; }

        [NonSerialized] public float RawAbd, RawChest;   // ham değerler
        [NonSerialized] public float Abd, Chest;         // 0..1
        [NonSerialized] public float Level;              // 0..1, iki kemerin büyüğü (nefes derinliği)
        [NonSerialized] public float Flow;               // >0 nefes veriliyor, <0 nefes alınıyor (seviye/sn)
        [NonSerialized] public float Ratio = 0.5f;       // anlık karın oranı

        public BreathPhase Phase { get; private set; }
        public float PhaseStart { get; private set; }
        public bool HasRaw { get; private set; }

        public bool Receiving
        {
            get { return Mode != InputMode.Sensor || Time.time - lastSample < 1.5f; }
        }

        public event Action<BreathInfo> BreathCompleted;
        public event Action InhaleStarted;
        public event Action ExhaleStarted;

        readonly ConcurrentQueue<Vector2> queue = new ConcurrentQueue<Vector2>();
        volatile bool running;
        volatile string threadError;
        float lastSample = -100f, prevLevel, kbA, kbC;
        float peak, maxAbd, maxChest, minLevel, inhaleStart, exhaleStart;

#if NET_4_6
        SerialPort port;
        Thread thread;
#endif

        public static bool SerialSupported
        {
            get
            {
#if NET_4_6
                return true;
#else
                return false;
#endif
            }
        }

        public static string[] Ports()
        {
#if NET_4_6
            try
            {
                var names = SerialPort.GetPortNames();
                Array.Sort(names, StringComparer.OrdinalIgnoreCase);
                return names;
            }
            catch (Exception)
            {
                return new string[0];
            }
#else
            return new string[0];
#endif
        }

        public void ApplySettings()
        {
            var s = Store.Data.settings;
            SetMode((InputMode)Mathf.Clamp(s.mode, 0, 2), s.port);
        }

        public void SetMode(InputMode mode, string portName)
        {
            Close();
            Mode = mode;
            PortName = portName;
            kbA = kbC = 0f;
            RawAbd = RawChest = Abd = Chest = 0f;
            HasRaw = false;
            lastSample = -100f;
            ResetDetector();
            switch (mode)
            {
                case InputMode.Keyboard: Status = "Klavye modu"; break;
                case InputMode.Simulation: Status = "Simülasyon modu"; break;
                default: Open(portName); break;
            }
        }

        public void ResetDetector()
        {
            Phase = BreathPhase.Rest;
            PhaseStart = Time.time;
            Level = prevLevel = 0f;
            Flow = 0f;
        }

        // ---------------------------------------------------------------- seri port

        void Open(string name)
        {
#if NET_4_6
            if (string.IsNullOrEmpty(name))
            {
                Status = "Ayarlar'dan bir seri port seç.";
                return;
            }
            try
            {
                port = new SerialPort(name, 115200);
                port.ReadTimeout = 250;
                port.NewLine = "\n";
                port.Open();
                threadError = null;
                running = true;
                thread = new Thread(ReadLoop);
                thread.IsBackground = true;
                thread.Name = "ESP32 Serial";
                thread.Start();
                Status = name + " açıldı, veri bekleniyor";
            }
            catch (Exception e)
            {
                Status = name + " açılamadı: " + e.Message;
                port = null;
            }
#else
            Status = "Seri port kapalı: Player Settings > Api Compatibility Level = .NET Framework yap.";
#endif
        }

#if NET_4_6
        void ReadLoop()
        {
            while (running)
            {
                try
                {
                    string line = port.ReadLine();
                    Vector2 v;
                    if (TryParse(line, out v)) queue.Enqueue(v);
                }
                catch (TimeoutException) { }
                catch (Exception e)
                {
                    threadError = e.Message;
                    running = false;
                }
            }
        }
#endif

        public static bool TryParse(string line, out Vector2 value)
        {
            value = Vector2.zero;
            if (string.IsNullOrEmpty(line)) return false;
            var parts = line.Trim().Split(',');
            if (parts.Length < 2) return false;
            float a, c;
            if (!float.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out a)) return false;
            if (!float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out c)) return false;
            value = new Vector2(a, c);
            return true;
        }

        public void Close()
        {
            running = false;
#if NET_4_6
            if (thread != null)
            {
                thread.Join(400);
                thread = null;
            }
            if (port != null)
            {
                try { port.Close(); } catch (Exception) { }
                port = null;
            }
#endif
            Vector2 drop;
            while (queue.TryDequeue(out drop)) { }
        }

        void OnDestroy() { Close(); }

        // ---------------------------------------------------------------- her kare

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            switch (Mode)
            {
                case InputMode.Keyboard:
                    StepKeyboard(dt);
                    Abd = RawAbd; Chest = RawChest;
                    break;
                case InputMode.Simulation:
                    StepSimulation();
                    Abd = RawAbd; Chest = RawChest;
                    break;
                default:
                    StepSerial();
                    break;
            }

            float target = Mathf.Max(Abd, Chest);
            Level = Mathf.Lerp(Level, target, 1f - Mathf.Exp(-dt * 14f));
            float d = (Level - prevLevel) / dt;
            prevLevel = Level;
            Flow = Mathf.Lerp(Flow, -d, 1f - Mathf.Exp(-dt * 8f));

            float sum = Abd + Chest;
            if (sum > 0.12f) Ratio = Mathf.Lerp(Ratio, Abd / sum, 1f - Mathf.Exp(-dt * 10f));

            Detect();
        }

        void StepKeyboard(float dt)
        {
            if (Keys.Space)
            {
                kbA = Mathf.MoveTowards(kbA, 1f, dt / 1.6f);
                kbC = Mathf.MoveTowards(kbC, 0.18f * kbA, dt);
            }
            else if (Keys.C)
            {
                kbC = Mathf.MoveTowards(kbC, 1f, dt / 1.6f);
                kbA = Mathf.MoveTowards(kbA, 0.22f * kbC, dt);
            }
            else
            {
                float rate = Keys.Shift ? 2.2f : 1f / 6f;
                kbA = Mathf.MoveTowards(kbA, 0f, dt * rate);
                kbC = Mathf.MoveTowards(kbC, 0f, dt * rate);
            }
            RawAbd = kbA;
            RawChest = kbC;
        }

        void StepSimulation()
        {
            float t = Time.time;
            const float cycle = 8f, inhale = 2.5f, rest = 0.6f;
            float p = t % cycle;
            float shape = p < inhale
                ? Smooth(p / inhale)
                : 1f - Smooth((p - inhale) / (cycle - inhale - rest));
            shape = Mathf.Clamp01(shape);
            float belly = 0.68f + 0.22f * Mathf.Sin(t * 0.21f);
            float depth = 0.85f + 0.1f * Mathf.Sin(t * 0.37f);
            float noise = (Mathf.PerlinNoise(t * 3f, 0.3f) - 0.5f) * 0.02f;
            RawAbd = Mathf.Clamp01(shape * depth * (0.35f + 0.65f * belly) + noise);
            RawChest = Mathf.Clamp01(shape * depth * (1.25f - belly) + noise);
        }

        static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        void StepSerial()
        {
            Vector2 v;
            bool got = false;
            while (queue.TryDequeue(out v))
            {
                RawAbd = v.x;
                RawChest = v.y;
                got = true;
            }
            if (got)
            {
                lastSample = Time.time;
                HasRaw = true;
            }

            string error = threadError;
            if (error != null)
            {
                threadError = null;
                Status = "Bağlantı koptu: " + error;
            }
            else if (running)
            {
                Status = Receiving ? PortName + " · veri geliyor" : PortName + " · veri bekleniyor";
            }

            if (!HasRaw)
            {
                Abd = Chest = 0f;
                return;
            }
            var c = Store.Data.calib;
            if (!c.valid)
            {
                Abd = Chest = 0f;
                return;
            }
            Abd = Normalize(RawAbd, ref c.abdRest, ref c.abdPeak);
            Chest = Normalize(RawChest, ref c.chestRest, ref c.chestPeak);
        }

        /// <summary>Ham değeri dinlenme(0) ile tam nefes(1) arasına oturtur; kemer kaymasına yavaşça uyum sağlar.</summary>
        static float Normalize(float raw, ref float rest, ref float peak)
        {
            float span = peak - rest;
            if (Mathf.Abs(span) < 1e-6f) return 0f;
            float v = (raw - rest) / span;
            if (v > 1.05f)
            {
                peak = Mathf.Lerp(peak, raw, 0.01f);
            }
            else if (v < -0.08f)
            {
                float shift = (raw - rest) * 0.01f;
                rest += shift;
                peak += shift;
            }
            return Mathf.Clamp01(v);
        }

        // ---------------------------------------------------------------- nefes algılama

        const float StartLevel = 0.2f, EndLevel = 0.13f, Turn = 0.05f;

        void Detect()
        {
            float now = Time.time;
            switch (Phase)
            {
                case BreathPhase.Rest:
                    if (Level > StartLevel) BeginInhale(now);
                    break;

                case BreathPhase.Inhale:
                    if (Level > peak) peak = Level;
                    maxAbd = Mathf.Max(maxAbd, Abd);
                    maxChest = Mathf.Max(maxChest, Chest);
                    if (Level < peak - Turn)
                    {
                        Phase = BreathPhase.Exhale;
                        PhaseStart = exhaleStart = now;
                        minLevel = Level;
                        if (ExhaleStarted != null) ExhaleStarted();
                    }
                    break;

                case BreathPhase.Exhale:
                    minLevel = Mathf.Min(minLevel, Level);
                    if (Level < EndLevel)
                    {
                        Complete(now);
                        Phase = BreathPhase.Rest;
                        PhaseStart = now;
                    }
                    else if (Level > minLevel + 0.15f)
                    {
                        Complete(now);
                        BeginInhale(now);
                    }
                    break;
            }
        }

        void BeginInhale(float now)
        {
            Phase = BreathPhase.Inhale;
            PhaseStart = inhaleStart = now;
            peak = Level;
            maxAbd = Abd;
            maxChest = Chest;
            if (InhaleStarted != null) InhaleStarted();
        }

        void Complete(float now)
        {
            var info = new BreathInfo
            {
                Inhale = exhaleStart - inhaleStart,
                Exhale = now - exhaleStart,
                Depth = peak,
                Ratio = maxAbd + maxChest > 0.01f ? maxAbd / (maxAbd + maxChest) : 0.5f,
                Time = now
            };
            if (BreathCompleted != null) BreathCompleted(info);
        }
    }
}
