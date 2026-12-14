using System;
using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>All sound is synthesised at startup. No audio assets.</summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;
        const int SR = 44100;
        const float TAU = 6.2831853f;

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource[] pool;
        int next;
        AudioSource engine, rain, wind;
        readonly System.Random rng = new System.Random(11);

        void Awake()
        {
            I = this;
            pool = new AudioSource[12];
            for (int i = 0; i < pool.Length; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                pool[i] = s;
            }
            BuildAll();
            engine = Loop("engine", 0f);
            rain = Loop("rain", 0f);
            wind = Loop("wind", 0f);
            ApplySettings();
        }

        AudioSource Loop(string clip, float vol)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clips[clip];
            s.loop = true;
            s.volume = vol;
            s.Play();
            return s;
        }

        public void ApplySettings() => AudioListener.volume = Save.Sound ? 1f : 0f;

        public void Play(string name, float vol = 1f, float pitch = 1f)
        {
            if (!clips.TryGetValue(name, out var c)) return;
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.Stop();
            s.clip = c;
            s.volume = Mathf.Clamp01(vol);
            s.pitch = pitch;
            s.Play();
        }

        /// <summary>Engine, wind and rain loops. speed01 0..1, running = in a run.</summary>
        public void Drive(bool running, float speed01, bool nitro, float rainK, float dt)
        {
            float ev = running && Save.Music ? 0.32f : 0f;
            engine.volume = Mathf.MoveTowards(engine.volume, ev, dt * 1.5f);
            engine.pitch = Mathf.Lerp(engine.pitch, 0.7f + speed01 * 0.9f + (nitro ? 0.35f : 0f), dt * 3f);
            wind.volume = Mathf.MoveTowards(wind.volume, running ? 0.05f + speed01 * 0.18f + (nitro ? 0.15f : 0f) : 0f, dt);
            rain.volume = Mathf.MoveTowards(rain.volume, rainK * 0.4f, dt * 0.5f);
        }

        // ---------- synthesis ----------

        float Noise() => (float)rng.NextDouble() * 2f - 1f;

        AudioClip Make(string name, float seconds, Func<float, float, float> f)
        {
            int n = Mathf.Max(1, (int)(seconds * SR));
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                data[i] = Mathf.Clamp(f(t, t / seconds), -1f, 1f);
            }
            var c = AudioClip.Create(name, n, 1, SR, false);
            c.SetData(data, 0);
            clips[name] = c;
            return c;
        }

        static float Env(float k, float attack, float release)
        {
            if (k < attack) return k / attack;
            return Mathf.Pow(1f - Mathf.Clamp01((k - attack) / (1f - attack)), release);
        }

        void BuildAll()
        {
            // engine loop: low buzzing harmonics, a whole number of cycles so it loops cleanly
            float f0 = 55f;
            Make("engine", 1f, (t, k) =>
            {
                float p = t * f0 * TAU;
                float s = 0.5f * Mathf.Sin(p) + 0.3f * Mathf.Sin(2 * p + 0.4f) + 0.18f * Mathf.Sin(3 * p) + 0.1f * Mathf.Sin(5 * p + 1f);
                s *= 0.8f + 0.2f * Mathf.Sin(t * TAU * 11f);
                return s * 0.55f;
            });

            float lp = 0f;
            Make("rain", 2f, (t, k) =>
            {
                lp += (Noise() - lp) * 0.35f;
                float drop = rng.NextDouble() < 0.0015 ? Noise() * 0.6f : 0f;
                return (lp * 0.5f + drop) * Mathf.Min(1f, Mathf.Min(k, 1f - k) * 40f);
            });

            float lw = 0f;
            Make("wind", 2f, (t, k) =>
            {
                lw += (Noise() - lw) * 0.04f;
                return lw * 2.2f * Mathf.Min(1f, Mathf.Min(k, 1f - k) * 40f);
            });

            Make("coin", 0.18f, (t, k) =>
            {
                float f = k < 0.35f ? 1318f : 1760f;
                return Mathf.Sin(t * f * TAU) * Env(k, 0.02f, 2f) * 0.35f;
            });

            Make("fuel", 0.45f, (t, k) =>
            {
                float f = 220f + 220f * k + 30f * Mathf.Sin(t * TAU * 18f);
                return (Mathf.Sin(t * f * TAU) * 0.6f + Mathf.Sin(t * f * 2 * TAU) * 0.2f) * Env(k, 0.05f, 1.5f) * 0.45f;
            });

            float wl = 0f;
            Make("whoosh", 0.5f, (t, k) =>
            {
                float a = 0.02f + 0.4f * Mathf.Sin(k * Mathf.PI);
                wl += (Noise() - wl) * a;
                return wl * Mathf.Sin(k * Mathf.PI) * 0.9f;
            });

            Make("horn", 0.5f, (t, k) =>
            {
                float s = Mathf.Sign(Mathf.Sin(t * 392f * TAU)) * 0.5f + Mathf.Sign(Mathf.Sin(t * 494f * TAU)) * 0.5f;
                return s * Env(k, 0.03f, 0.6f) * (k > 0.85f ? (1f - k) / 0.15f : 1f) * 0.16f;
            });

            float cl = 0f;
            Make("crash", 1.1f, (t, k) =>
            {
                cl += (Noise() - cl) * (0.6f - 0.5f * k);
                float thump = Mathf.Sin(t * TAU * (90f - 50f * k)) * Mathf.Exp(-t * 9f);
                float glass = rng.NextDouble() < 0.02 * (1f - k) ? Noise() : 0f;
                return (cl * Mathf.Exp(-t * 4f) * 0.9f + thump * 0.8f + glass * 0.4f);
            });

            Make("power", 0.5f, (t, k) =>
            {
                float[] notes = { 523f, 659f, 784f, 1047f };
                int i = Mathf.Min(3, (int)(k * 4f));
                return (Mathf.Sin(t * notes[i] * TAU) + 0.3f * Mathf.Sin(t * notes[i] * 2 * TAU)) * Env(k, 0.02f, 1.2f) * 0.3f;
            });

            Make("shield", 0.6f, (t, k) =>
            {
                float s = Mathf.Sin(t * 1200f * TAU) * Mathf.Sin(t * 37f * TAU) + Noise() * 0.3f;
                return s * Env(k, 0.01f, 2.5f) * 0.4f;
            });

            Make("nitro", 0.9f, (t, k) =>
            {
                float f = 120f + 400f * k;
                return (Mathf.Sin(t * f * TAU) * 0.4f + Noise() * 0.35f) * Env(k, 0.1f, 1f) * 0.5f;
            });

            Make("click", 0.06f, (t, k) => Mathf.Sin(t * 900f * TAU) * (1f - k) * 0.3f);

            Make("sputter", 1.2f, (t, k) =>
            {
                float pulse = Mathf.Sin(t * TAU * (9f - 6f * k)) > 0.3f ? 1f : 0.1f;
                return (Mathf.Sin(t * 70f * TAU) * 0.6f + Noise() * 0.3f) * pulse * (1f - k) * 0.5f;
            });

            Make("buy", 0.35f, (t, k) =>
            {
                float f = k < 0.5f ? 880f : 1320f;
                return (Mathf.Sin(t * f * TAU) + 0.4f * Mathf.Sin(t * f * 1.5f * TAU)) * Env(k, 0.02f, 1.5f) * 0.25f;
            });

            Make("mission", 0.8f, (t, k) =>
            {
                float[] notes = { 659f, 784f, 988f, 1319f };
                int i = Mathf.Min(3, (int)(k * 5f));
                return Mathf.Sin(t * notes[i] * TAU) * Env(k, 0.02f, 1.5f) * 0.3f;
            });
        }
    }
}
