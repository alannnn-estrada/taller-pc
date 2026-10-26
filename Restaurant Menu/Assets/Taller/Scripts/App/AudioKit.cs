using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Taller
{
    /// <summary>All sounds are generated at startup, so the app ships no audio files.</summary>
    public class AudioKit : MonoBehaviour
    {
        const int Rate = 44100;

        public bool enabledSounds = true;

        AudioSource sfx, hum, beeper;
        readonly Dictionary<string, AudioClip> clips = new();
        AudioClip beepShort, beepLong;
        Coroutine beepRun;

        void Awake()
        {
            sfx = gameObject.AddComponent<AudioSource>();
            beeper = gameObject.AddComponent<AudioSource>();
            hum = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = beeper.playOnAwake = hum.playOnAwake = false;

            clips["click"] = Burst("click", 0.035f, 1800f, 0.8f, 60f);
            clips["plug"] = Burst("plug", 0.14f, 150f, 0.9f, 25f);
            clips["panel"] = Noise("panel", 0.3f, 0.35f, 6f);
            clips["clean"] = Noise("clean", 0.55f, 0.4f, 2.5f);
            clips["error"] = Tones("error", new[] { 190f, 150f }, 0.14f, 0.5f, true);
            clips["boot"] = Tones("boot", new[] { 523f, 659f, 784f }, 0.11f, 0.4f, false);
            clips["win"] = Tones("win", new[] { 523f, 659f, 784f, 1046f }, 0.14f, 0.45f, false);
            clips["tap"] = Burst("tap", 0.05f, 900f, 0.5f, 45f);
            beepShort = Tones("beepS", new[] { 1000f }, 0.12f, 0.35f, true);
            beepLong = Tones("beepL", new[] { 1000f }, 0.45f, 0.35f, true);

            hum.clip = Hum();
            hum.loop = true;
            hum.volume = 0f;
        }

        public void Play(string name)
        {
            if (!enabledSounds || name == null || !clips.TryGetValue(name, out var clip)) return;
            sfx.PlayOneShot(clip, 0.7f);
        }

        /// <summary>Plays a motherboard beep code: s = short, l = long.</summary>
        public void Beeps(string pattern)
        {
            if (!enabledSounds || string.IsNullOrEmpty(pattern)) return;
            if (beepRun != null) StopCoroutine(beepRun);
            beepRun = StartCoroutine(BeepRoutine(pattern));
        }

        IEnumerator BeepRoutine(string pattern)
        {
            foreach (char c in pattern)
            {
                var clip = c == 'l' ? beepLong : beepShort;
                beeper.PlayOneShot(clip, 0.8f);
                yield return new WaitForSecondsRealtime(clip.length + 0.12f);
            }
        }

        /// <summary>Fan noise follows the PC: silent when off, louder when the fans struggle.</summary>
        public void SetFans(bool running, float noise)
        {
            if (!enabledSounds || !running)
            {
                hum.volume = Mathf.MoveTowards(hum.volume, 0f, Time.unscaledDeltaTime * 2f);
                if (hum.volume <= 0f && hum.isPlaying) hum.Pause();
                return;
            }
            if (!hum.isPlaying) hum.Play();
            hum.volume = Mathf.MoveTowards(hum.volume, 0.06f + 0.34f * noise, Time.unscaledDeltaTime * 1.5f);
            hum.pitch = 0.9f + noise * 0.5f;
        }

        // ---- synthesis ----

        static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Burst(string name, float seconds, float freq, float gain, float decay)
        {
            var d = new float[(int)(seconds * Rate)];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                d[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-decay * t) * gain;
            }
            return Make(name, d);
        }

        static AudioClip Noise(string name, float seconds, float gain, float shape)
        {
            var rnd = new System.Random(5);
            var d = new float[(int)(seconds * Rate)];
            float low = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)d.Length;
                float env = Mathf.Pow(Mathf.Sin(Mathf.PI * t), shape * 0.35f);
                low += ((float)rnd.NextDouble() * 2f - 1f - low) * 0.3f;
                d[i] = low * env * gain;
            }
            return Make(name, d);
        }

        static AudioClip Tones(string name, float[] freqs, float each, float gain, bool square)
        {
            int per = (int)(each * Rate);
            var d = new float[per * freqs.Length];
            for (int n = 0; n < freqs.Length; n++)
                for (int i = 0; i < per; i++)
                {
                    float t = i / (float)Rate;
                    float edge = Mathf.Min(1f, Mathf.Min(i, per - i) / (0.012f * Rate));
                    float s = Mathf.Sin(2f * Mathf.PI * freqs[n] * t);
                    if (square) s = Mathf.Sign(s) * 0.6f + s * 0.4f;
                    d[n * per + i] = s * edge * gain;
                }
            return Make(name, d);
        }

        static AudioClip Hum()
        {
            var rnd = new System.Random(8);
            var d = new float[Rate];
            float low = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                low += ((float)rnd.NextDouble() * 2f - 1f - low) * 0.08f;
                d[i] = (Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.25f + Mathf.Sin(2f * Mathf.PI * 240f * t) * 0.1f + low * 0.9f) * 0.5f;
            }
            return Make("hum", d);
        }
    }
}
