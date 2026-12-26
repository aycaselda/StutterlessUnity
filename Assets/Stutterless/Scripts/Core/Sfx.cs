using UnityEngine;

namespace Stutterless
{
    /// <summary>Kodla üretilen yumuşak efekt sesleri ve Melodiden Konuşmaya kayıtlarının çalınması.</summary>
    public class Sfx : MonoBehaviour
    {
        AudioSource fx, voice;
        AudioClip click, pop, chime, win, soft;

        void Awake()
        {
            fx = gameObject.AddComponent<AudioSource>();
            fx.playOnAwake = false;
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;

            click = Notes("click", 0.12f, new[] { 880f }, new[] { 0f }, 40f);
            pop = Notes("pop", 0.3f, new[] { 660f, 990f }, new[] { 0f, 0.05f }, 16f);
            chime = Notes("chime", 1.0f, new[] { 523.25f, 659.25f, 783.99f }, new[] { 0f, 0.09f, 0.18f }, 5f);
            win = Notes("win", 1.8f, new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, new[] { 0f, 0.12f, 0.24f, 0.4f }, 3.2f);
            soft = Notes("soft", 0.7f, new[] { 392f, 523.25f }, new[] { 0f, 0.12f }, 6f);
        }

        static float Volume { get { return Store.Data.settings.volume; } }

        public void Click() { fx.PlayOneShot(click, 0.25f * Volume); }
        public void Pop() { fx.PlayOneShot(pop, 0.5f * Volume); }
        public void Chime() { fx.PlayOneShot(chime, 0.6f * Volume); }
        public void Win() { fx.PlayOneShot(win, 0.7f * Volume); }
        public void Soft() { fx.PlayOneShot(soft, 0.45f * Volume); }

        public void PlayVoice(AudioClip clip)
        {
            voice.Stop();
            voice.clip = clip;
            voice.volume = Volume;
            voice.Play();
        }

        public void StopVoice() { if (voice != null) voice.Stop(); }
        public bool VoicePlaying { get { return voice != null && voice.isPlaying; } }

        static AudioClip Notes(string name, float duration, float[] freqs, float[] starts, float decay)
        {
            const int rate = 44100;
            int n = (int)(rate * duration);
            var data = new float[n];
            for (int k = 0; k < freqs.Length; k++)
            {
                int s0 = (int)(starts[k] * rate);
                for (int i = s0; i < n; i++)
                {
                    float t = (i - s0) / (float)rate;
                    float env = Mathf.Min(1f, t / 0.006f) * Mathf.Exp(-t * decay);
                    float w = Mathf.Sin(2f * Mathf.PI * freqs[k] * t) + 0.25f * Mathf.Sin(4f * Mathf.PI * freqs[k] * t);
                    data[i] += w * env * 0.5f;
                }
            }
            int fade = Mathf.Min(n, rate / 50);
            for (int i = 0; i < fade; i++) data[n - 1 - i] *= i / (float)fade;
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
