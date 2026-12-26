using System;
using UnityEngine;

namespace Stutterless
{
    /// <summary>
    /// Mikrofondan ses şiddetini 0..1 olarak verir (gürültü tabanına ve konuşma düzeyine kendini ayarlar).
    /// Mikrofon yoksa klavyede V = yumuşak ses, Shift+V = sert ses başlangıcı.
    /// Simülasyon modunda ses, nefes vermenin başında yumuşakça başlar.
    /// </summary>
    public class VoiceInput : MonoBehaviour
    {
        public float Voice01 { get; private set; }
        public bool UsingMic { get; private set; }
        public string Device { get; private set; }

        AudioClip clip;
        readonly float[] buffer = new float[1024];
        float env, floor = 0.004f, top = 0.03f, fake;
        bool active;

        public void Begin()
        {
            End();
            active = true;
            Voice01 = 0f;
            env = 0f;
            fake = 0f;
            floor = 0.004f;
            top = 0.03f;

            var sensor = App.I.Sensor;
            if (Store.Data.settings.useMic && sensor.Mode != InputMode.Simulation && Microphone.devices.Length > 0)
            {
                Device = Microphone.devices[0];
                clip = Microphone.Start(Device, true, 2, 44100);
                UsingMic = clip != null;
            }
        }

        public void End()
        {
            if (UsingMic) Microphone.End(Device);
            UsingMic = false;
            clip = null;
            active = false;
            Voice01 = 0f;
        }

        void OnDisable() { End(); }

        void Update()
        {
            if (!active) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (UsingMic)
            {
                float rms;
                if (ReadRms(out rms)) env = Mathf.Lerp(env, rms, 1f - Mathf.Exp(-dt * 25f));

                // Gürültü tabanı: sessizlikte aşağı iner, konuşurken çok yavaş yükselir.
                if (env < floor) floor = Mathf.Lerp(floor, env, 1f - Mathf.Exp(-dt * 2f));
                else floor += dt * 0.0005f;
                floor = Mathf.Clamp(floor, 0.0005f, 0.05f);

                // Konuşma düzeyi: en yüksek değeri hatırlar, yavaşça unutur.
                top = Mathf.Max(top * (1f - dt * 0.02f), env, floor * 4f + 0.02f);

                float lo = floor * 2.5f + 0.003f;
                Voice01 = Mathf.Clamp01((env - lo) / Mathf.Max(0.01f, top * 0.8f - lo));
                return;
            }

            var sensor = App.I.Sensor;
            float target;
            float riseTime = 0.4f;
            if (sensor.Mode == InputMode.Simulation)
            {
                float e = Time.time - sensor.PhaseStart;
                target = sensor.Phase == BreathPhase.Exhale && e > 0.35f && e < 3.2f ? 1f : 0f;
                riseTime = 0.45f;
            }
            else
            {
                target = Keys.V ? 1f : 0f;
                if (Keys.V && Keys.Shift) fake = 1f; // sert başlangıç: ses birden yükselir
            }
            fake = Mathf.MoveTowards(fake, target, dt / (target > fake ? riseTime : 0.15f));
            Voice01 = Mathf.Lerp(Voice01, fake, 1f - Mathf.Exp(-dt * 25f));
        }

        bool ReadRms(out float rms)
        {
            rms = 0f;
            if (clip == null) return false;
            int pos = Microphone.GetPosition(Device);
            if (pos < buffer.Length) return false;
            clip.GetData(buffer, pos - buffer.Length);
            double sum = 0;
            for (int i = 0; i < buffer.Length; i++) sum += buffer[i] * buffer[i];
            rms = (float)Math.Sqrt(sum / buffer.Length);
            return true;
        }
    }
}
