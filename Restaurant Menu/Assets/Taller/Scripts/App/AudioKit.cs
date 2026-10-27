using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Taller
{
    /// <summary>All sounds and the background music are generated at startup, so the app ships no audio files.</summary>
    public class AudioKit : MonoBehaviour
    {
        const int Rate = 44100;

        public bool enabledSounds = true;
        public bool enabledMusic = true;

        public bool MusicPlaying => music != null && music.isPlaying;
        /// <summary>1 in the menus, lower while playing so the PC's own sounds stay clear.</summary>
        public float musicLevel = 1f;

        AudioSource sfx, hum, beeper, music;
        readonly Dictionary<string, AudioClip> clips = new();
        AudioClip beepShort, beepLong;
        Coroutine beepRun;

        void Awake()
        {
            sfx = gameObject.AddComponent<AudioSource>();
            beeper = gameObject.AddComponent<AudioSource>();
            hum = gameObject.AddComponent<AudioSource>();
            music = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = beeper.playOnAwake = hum.playOnAwake = music.playOnAwake = false;

            clips["click"] = Burst("click", 0.035f, 1800f, 0.8f, 60f);
            clips["plug"] = Burst("plug", 0.14f, 150f, 0.9f, 25f);
            clips["panel"] = Noise("panel", 0.3f, 0.35f, 6f);
            clips["clean"] = Noise("clean", 0.55f, 0.4f, 2.5f);
            clips["error"] = Tones("error", new[] { 190f, 150f }, 0.14f, 0.5f, true);
            clips["boot"] = Tones("boot", new[] { 523f, 659f, 784f }, 0.11f, 0.4f, false);
            clips["win"] = Tones("win", new[] { 523f, 659f, 784f, 1046f }, 0.14f, 0.45f, false);
            clips["tap"] = Burst("tap", 0.05f, 900f, 0.5f, 45f);
            clips["snap"] = Mix(Burst("a", 0.07f, 2500f, 0.7f, 80f), Burst("b", 0.09f, 140f, 0.9f, 40f));
            clips["screw"] = Ratchet();
            clips["star"] = Bell(988f, 0.8f);
            clips["hint"] = Tones("hint", new[] { 660f, 880f }, 0.09f, 0.35f, false);
            clips["whoosh"] = Noise("whoosh", 0.22f, 0.28f, 3f);
            clips["warn"] = Tones("warn", new[] { 330f, 277f, 330f }, 0.08f, 0.4f, true);
            clips["toggle"] = Burst("toggle", 0.05f, 1300f, 0.55f, 55f);
            beepShort = Tones("beepS", new[] { 1000f }, 0.12f, 0.35f, true);
            beepLong = Tones("beepL", new[] { 1000f }, 0.45f, 0.35f, true);

            hum.clip = Hum();
            hum.loop = true;
            hum.volume = 0f;

            music.loop = true;
            music.volume = 0f;
            musicJob = System.Threading.Tasks.Task.Run(MusicData);
        }

        System.Threading.Tasks.Task<float[]> musicJob;

        void Update()
        {
            if (musicJob != null && musicJob.IsCompleted)
            {
                if (!musicJob.IsFaulted) music.clip = Make("music", musicJob.Result);
                musicJob = null;
            }
            if (music.clip == null) return;
            float target = enabledMusic ? 0.34f * musicLevel : 0f;
            music.volume = Mathf.MoveTowards(music.volume, target, Time.unscaledDeltaTime * 0.5f);
            if (target > 0f && !music.isPlaying) music.Play();
            else if (target <= 0f && music.volume <= 0.001f && music.isPlaying) music.Pause();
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

        static float[] BurstData(float seconds, float freq, float gain, float decay)
        {
            var d = new float[(int)(seconds * Rate)];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                d[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-decay * t) * gain;
            }
            return d;
        }

        static AudioClip Burst(string name, float seconds, float freq, float gain, float decay) => Make(name, BurstData(seconds, freq, gain, decay));

        static AudioClip Mix(AudioClip a, AudioClip b)
        {
            int n = Mathf.Max(a.samples, b.samples);
            var da = new float[a.samples];
            var db = new float[b.samples];
            a.GetData(da, 0);
            b.GetData(db, 0);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = (i < da.Length ? da[i] : 0f) + (i < db.Length ? db[i] : 0f);
            return Make("mix", d);
        }

        /// <summary>A screwdriver turning: a few quick ticks.</summary>
        static AudioClip Ratchet()
        {
            var d = new float[(int)(0.42f * Rate)];
            for (int k = 0; k < 6; k++)
            {
                var tick = BurstData(0.05f, 1700f - k * 90f, 0.6f, 70f);
                int at = (int)(k * 0.065f * Rate);
                for (int i = 0; i < tick.Length && at + i < d.Length; i++) d[at + i] += tick[i];
            }
            return Make("screw", d);
        }

        static AudioClip Bell(float freq, float seconds)
        {
            var d = new float[(int)(seconds * Rate)];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Exp(-5f * t) * (1f - Mathf.Exp(-t * 200f));
                d[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * freq * 2.01f * t) + 0.2f * Mathf.Sin(2f * Mathf.PI * freq * 3.02f * t)) * env * 0.35f;
            }
            return Make("bell", d);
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

        // ---- calm background music: soft pads on a four-chord loop, sparse pentatonic plucks, a little echo ----

        static void AddNote(float[] buf, float start, float seconds, float freq, float amp, bool pad)
        {
            int n = buf.Length;
            int first = (int)(start * Rate);
            int count = (int)(seconds * Rate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float env, s;
                if (pad)
                {
                    env = Mathf.Min(1f, t / 1.3f) * Mathf.Clamp01((seconds - t) / 1.6f);
                    s = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * freq * 1.004f * t) + 0.18f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t);
                }
                else
                {
                    env = Mathf.Exp(-3.4f * t) * (1f - Mathf.Exp(-t * 90f));
                    s = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t);
                }
                buf[(first + i) % n] += s * env * amp;
            }
        }

        /// <summary>
        /// A short, calm loop (four bars, repeated): warm chord pads in the mid range, a soft bass with a strong second harmonic so phone
        /// speakers can play it, and a steady arpeggio of plucks. Computed on a worker thread so the first frames are not delayed.
        /// </summary>
        static float[] MusicData()
        {
            const float bpm = 72f;
            float beat = 60f / bpm;
            const int bars = 4;
            int n = (int)(bars * 4 * beat * Rate);
            var buf = new float[n];
            // Cmaj7 - Am7 - Fmaj7 - G6, voiced around middle C
            float[][] chords =
            {
                new[] { 261.63f, 329.63f, 392.00f, 493.88f },
                new[] { 220.00f, 261.63f, 329.63f, 392.00f },
                new[] { 174.61f, 220.00f, 261.63f, 329.63f },
                new[] { 196.00f, 246.94f, 293.66f, 329.63f },
            };
            float[] roots = { 65.41f, 55.00f, 87.31f, 98.00f };
            int[] pattern = { 0, 2, 1, 3, 2, 1, 3, 2 };
            for (int bar = 0; bar < bars; bar++)
            {
                var chord = chords[bar];
                float start = bar * 4 * beat;
                foreach (float f in chord) AddNote(buf, start, 4.6f * beat, f, 0.05f, true);
                AddNote(buf, start, 4.2f * beat, roots[bar], 0.09f, true);
                AddNote(buf, start, 4.2f * beat, roots[bar] * 2f, 0.07f, true);
                for (int step = 0; step < 8; step++)
                    AddNote(buf, start + step * beat * 0.5f, 1.4f, chord[pattern[step]] * 2f, 0.07f, false);
            }

            int delay = (int)(beat * 0.75f * Rate);
            for (int pass = 0; pass < 2; pass++)
            {
                var copy = (float[])buf.Clone();
                for (int i = 0; i < n; i++) buf[(i + delay) % n] += copy[i] * 0.3f;
            }
            float peak = 0.001f;
            for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(buf[i]));
            for (int i = 0; i < n; i++) buf[i] = buf[i] / peak * 0.85f;
            return buf;
        }
    }
}
