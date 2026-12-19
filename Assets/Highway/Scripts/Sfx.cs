using System;
using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// Sound. The engine is synthesised live (EngineSynth: RPM, gears, combustion pulses through
    /// resonant filters); effects are synthesised once at start with layered partials, noise and a short reverb.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;
        const int SR = 44100;
        const float TAU = 6.2831853f;

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource[] pool;
        int next;
        AudioSource rain, wind, road, siren, stormRain, stormWind, thunderA, thunderB, hornSrc;
        bool thunderFlip;
        float stormK;
        // 0.8.1 sounds are synthesised on a worker thread at start, then swapped in
        readonly Dictionary<string, float[]> ready = new Dictionary<string, float[]>();
        volatile bool genDone;
        EngineSynth engine;
        readonly System.Random rng = new System.Random(11);

        public int Gear => engine != null ? engine.gear : 1;

        void Awake()
        {
            I = this;
            pool = new AudioSource[14];
            for (int i = 0; i < pool.Length; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                pool[i] = s;
            }
            BuildAll();
            rain = Loop("rain", 0f);
            wind = Loop("wind", 0f);
            road = Loop("road", 0f);
            siren = Loop("sirenloop", 0f);
            stormRain = Loop("rain", 0f);
            stormWind = Loop("wind", 0f);
            thunderA = gameObject.AddComponent<AudioSource>(); thunderA.playOnAwake = false;
            thunderB = gameObject.AddComponent<AudioSource>(); thunderB.playOnAwake = false;
            hornSrc = gameObject.AddComponent<AudioSource>(); hornSrc.playOnAwake = false;
            new System.Threading.Thread(Generate) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal }.Start();

            var eg = new GameObject("Engine");
            eg.transform.SetParent(transform, false);
            var es = eg.AddComponent<AudioSource>();
            es.playOnAwake = false;
            es.loop = true;
            es.clip = AudioClip.Create("silence", SR, 1, SR, false); // the synth adds its signal on top
            es.volume = 1f;
            engine = eg.AddComponent<EngineSynth>();
            es.Play();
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

        void Generate()
        {
            try
            {
                void Put(string k, float[] d) { lock (ready) ready[k] = d; }
                Put("rain2", SoundGen.Rain(4, 0f));
                Put("wind2", SoundGen.Wind(6, 0.3f));
                Put("rainstorm", SoundGen.Rain(5, 1f));
                Put("windstorm", SoundGen.Wind(7, 1f));
                Put("thunder_near0", SoundGen.Thunder(1, 0.05f));
                Put("thunder_near1", SoundGen.Thunder(11, 0.15f));
                Put("thunder_mid0", SoundGen.Thunder(2, 0.45f));
                Put("thunder_mid1", SoundGen.Thunder(12, 0.6f));
                Put("thunder_far0", SoundGen.Thunder(3, 1f));
                for (int h = 1; h <= 12; h++) Put("horn_e" + h, SoundGen.Horn(h));
                Put("whoosh", SoundGen.PassBy(21));
                Put("horn", SoundGen.CarHorn());
                Put("road2", SoundGen.Road(22));
            }
            catch (Exception e) { Debug.LogWarning("[Highway] sound synthesis: " + e.Message); }
            genDone = true;
        }

        /// <summary>Turns finished arrays into clips (main thread only) and swaps the loops over.</summary>
        void Update()
        {
            if (ready.Count == 0) return;
            KeyValuePair<string, float[]>[] items;
            lock (ready) { items = new KeyValuePair<string, float[]>[ready.Count]; int i = 0; foreach (var kv in ready) items[i++] = kv; ready.Clear(); }
            foreach (var kv in items)
            {
                var c = AudioClip.Create(kv.Key, kv.Value.Length, 1, SR, false);
                c.SetData(kv.Value, 0);
                clips[kv.Key] = c;
                if (kv.Key == "rain2") Swap(rain, c);
                else if (kv.Key == "wind2") Swap(wind, c);
                else if (kv.Key == "rainstorm") Swap(stormRain, c);
                else if (kv.Key == "windstorm") Swap(stormWind, c);
                else if (kv.Key == "road2") Swap(road, c);
            }
        }

        static void Swap(AudioSource s, AudioClip c)
        {
            float t = s.time;
            s.clip = c; s.time = c.length > 0f ? t % c.length : 0f; s.Play();
        }

        /// <summary>Thunder from a strike at dist 0 (right here) .. 1 (far away). Has its own voices so it is never cut off.</summary>
        public void Thunder(float dist)
        {
            if (!Save.Sound) return;
            string key = dist < 0.3f ? "thunder_near" + UnityEngine.Random.Range(0, 2) : dist < 0.75f ? "thunder_mid" + UnityEngine.Random.Range(0, 2) : "thunder_far0";
            if (!clips.TryGetValue(key, out var c)) c = clips["thunder"];
            var s = (thunderFlip = !thunderFlip) ? thunderA : thunderB;
            s.clip = c;
            s.volume = 1f - dist * 0.35f;
            s.pitch = UnityEngine.Random.Range(0.92f, 1.05f);
            s.Play();
        }

        /// <summary>Your horn (its own voice, so a long seasonal horn is never cut off).</summary>
        public void Horn(string clip, float vol = 0.9f)
        {
            if (!Save.Sound) return;
            if (!clips.TryGetValue(clip, out var c)) c = clips["horn"];
            hornSrc.clip = c; hornSrc.volume = vol; hornSrc.pitch = 1f; hornSrc.Play();
        }

        /// <summary>Storm strength 0..1: a heavier downpour and gusting wind on top of the normal rain.</summary>
        public void Storm(float k, float dt) { stormK = Mathf.MoveTowards(stormK, k, dt * 0.4f); stormRain.volume = stormK * 0.42f; stormWind.volume = stormK * 0.3f; }

        /// <summary>Sound off means silence: the listener, every voice and the live engine synth (whose filter output can bypass the listener volume on some phones).</summary>
        public void ApplySettings()
        {
            bool on = Save.Sound;
            AudioListener.volume = on ? 1f : 0f;
            foreach (var s in GetComponentsInChildren<AudioSource>(true)) s.mute = !on;
            EngineSynth.Muted = !on;
        }

        public void Play(string name, float vol = 1f, float pitch = 1f)
        {
            if (!Save.Sound || !clips.TryGetValue(name, out var c)) return;
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.Stop();
            s.clip = c;
            s.volume = Mathf.Clamp01(vol);
            s.pitch = pitch;
            s.Play();
        }

        public void Siren(float vol) { siren.volume = Mathf.MoveTowards(siren.volume, vol * 0.45f, Time.deltaTime * 2f); }
        public void SetEngine(Engine e) { if (engine != null) engine.Configure(e); }

        /// <summary>Engine, road, wind and rain. speed in m/s.</summary>
        public void Drive(bool running, float speed, bool nitro, float rainK, float dt)
        {
            engine.SetState(running && Save.Music && Save.Sound, speed, nitro, running ? 1f : 0.35f);
            float sp = Mathf.Clamp01(speed / 60f);
            road.volume = Mathf.MoveTowards(road.volume, running ? 0.05f + sp * 0.22f : 0f, dt);
            road.pitch = 0.7f + sp * 0.6f;
            wind.volume = Mathf.MoveTowards(wind.volume, running ? sp * sp * 0.28f + (nitro ? 0.12f : 0f) : 0.02f, dt);
            rain.volume = Mathf.MoveTowards(rain.volume, rainK * 0.45f, dt * 0.5f);
        }

        // ---------- synthesis helpers ----------

        float Noise() => (float)rng.NextDouble() * 2f - 1f;

        AudioClip Make(string name, float seconds, Func<float, float, float> f, float reverb = 0f, bool loop = false)
        {
            int n = Mathf.Max(1, (int)(seconds * SR));
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                data[i] = f(t, t / seconds);
            }
            if (reverb > 0f) Reverb(data, reverb);
            if (loop) // crossfade the ends so the loop is seamless
            {
                int fade = Mathf.Min(n / 4, SR / 10);
                for (int i = 0; i < fade; i++)
                {
                    float k = i / (float)fade;
                    data[i] = data[i] * k + data[n - fade + i] * (1f - k);
                }
                Array.Resize(ref data, n - fade);
                n -= fade;
            }
            float peak = 0f;
            foreach (var x in data) peak = Mathf.Max(peak, Mathf.Abs(x));
            if (peak > 0.98f) for (int i = 0; i < n; i++) data[i] *= 0.98f / peak;
            var c = AudioClip.Create(name, n, 1, SR, false);
            c.SetData(data, 0);
            clips[name] = c;
            return c;
        }

        /// <summary>Small room / outdoor slap reverb: a few damped comb filters.</summary>
        static void Reverb(float[] d, float mix)
        {
            int[] delays = { 1557, 1617, 1491, 1422 };
            var outp = new float[d.Length];
            foreach (int dl in delays)
            {
                var buf = new float[dl];
                int idx = 0; float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float y = buf[idx];
                    lp = lp + (y - lp) * 0.45f;
                    buf[idx] = d[i] + lp * 0.72f;
                    idx = (idx + 1) % dl;
                    outp[i] += y * 0.25f;
                }
            }
            for (int i = 0; i < d.Length; i++) d[i] = d[i] * (1f - mix * 0.5f) + outp[i] * mix;
        }

        static float Env(float k, float attack, float release)
        {
            if (k < attack) return k / attack;
            return Mathf.Pow(1f - Mathf.Clamp01((k - attack) / (1f - attack)), release);
        }

        /// <summary>Struck metal / bell: inharmonic partials with their own decays.</summary>
        static float Bell(float t, float f, float decay)
        {
            float[] ratio = { 1f, 2.76f, 5.4f, 8.93f };
            float[] amp = { 1f, 0.5f, 0.25f, 0.12f };
            float s = 0f;
            for (int i = 0; i < 4; i++) s += Mathf.Sin(t * f * ratio[i] * TAU) * amp[i] * Mathf.Exp(-t * decay * (1f + i * 0.8f));
            return s * 0.5f;
        }

        void BuildAll()
        {
            // tyre roar on asphalt: band-limited noise with slow grain
            float r1 = 0f, r2 = 0f;
            Make("road", 2.2f, (t, k) =>
            {
                r1 += (Noise() - r1) * 0.08f;
                r2 += (r1 - r2) * 0.3f;
                return (r1 - r2) * 3.2f * (0.85f + 0.15f * Mathf.Sin(t * TAU * 3.7f));
            }, 0f, true);

            float rl = 0f, rh = 0f;
            Make("rain", 2.5f, (t, k) =>
            {
                rl += (Noise() - rl) * 0.5f;
                rh = Noise() - rl;
                float drop = rng.NextDouble() < 0.004 ? Noise() * 0.5f : 0f;
                return rl * 0.25f + rh * 0.12f + drop;
            }, 0.2f, true);

            float w1 = 0f, w2 = 0f;
            Make("wind", 3f, (t, k) =>
            {
                w1 += (Noise() - w1) * 0.03f;
                w2 += (w1 - w2) * 0.05f;
                return (w1 - w2 * 0.5f) * 2.4f * (0.7f + 0.3f * Mathf.Sin(t * TAU * 0.6f));
            }, 0f, true);

            Make("coin", 0.55f, (t, k) =>
            {
                float a = t < 0.07f ? Bell(t, 1568f, 18f) : Bell(t - 0.07f, 2093f, 9f) + Bell(t, 1568f, 18f) * 0.4f;
                return a * 0.45f;
            }, 0.25f);

            float gl = 0f;
            Make("fuel", 0.7f, (t, k) =>
            {
                // liquid glugs + a cap click + a bright chime
                float glugT = Mathf.Repeat(t, 0.11f);
                float glug = Mathf.Sin(glugT * TAU * (260f + 400f * glugT)) * Mathf.Exp(-glugT * 30f) * (t < 0.42f ? 1f : 0f);
                gl += (Noise() - gl) * 0.1f;
                float chime = t > 0.38f ? Bell(t - 0.38f, 1318f, 7f) * 0.6f : 0f;
                return (glug * 0.55f + gl * 0.15f * (1f - k)) + chime * 0.5f;
            }, 0.2f);

            float wl = 0f, wb = 0f;
            Make("whoosh", 0.6f, (t, k) =>
            {
                // passing car: noise swept through a band, louder at the middle (doppler-ish)
                float cut = 0.03f + 0.5f * Mathf.Pow(Mathf.Sin(k * Mathf.PI), 2f) * (k < 0.5f ? 1f : 0.6f);
                wl += (Noise() - wl) * cut;
                wb += (wl - wb) * 0.08f;
                return (wl - wb) * Mathf.Pow(Mathf.Sin(k * Mathf.PI), 1.5f) * 1.6f;
            });

            Make("horn", 0.6f, (t, k) =>
            {
                // two-tone car horn, buzzy then low-passed
                float s = 0f;
                foreach (float f in new[] { 415f, 523f })
                    for (int h = 1; h <= 6; h++) s += Mathf.Sin(t * f * h * TAU + h) / h;
                float env = Mathf.Clamp01(t * 40f) * (k > 0.8f ? (1f - k) / 0.2f : 1f);
                return s * env * 0.11f * (t > 0.5f ? 0.4f : 1f);
            }, 0.3f);

            float cl = 0f, cl2 = 0f;
            Make("crash", 1.6f, (t, k) =>
            {
                // impact thump + crunching metal + scattering glass and debris
                cl += (Noise() - cl) * (0.75f - 0.6f * k);
                cl2 += (cl - cl2) * 0.2f;
                float thump = Mathf.Sin(t * TAU * (70f - 30f * Mathf.Min(1f, t * 4f))) * Mathf.Exp(-t * 7f);
                float metal = Bell(t, 311f, 5f) * 0.7f + Bell(Mathf.Max(0f, t - 0.05f), 457f, 7f) * 0.5f;
                float glass = 0f;
                if (t > 0.04f && rng.NextDouble() < 0.025 * Math.Exp(-t * 2.5)) glass = Noise() * 0.9f;
                float debris = t > 0.25f && rng.NextDouble() < 0.004 * (1f - k) ? Noise() : 0f;
                return thump * 1.0f + (cl - cl2) * Mathf.Exp(-t * 3.5f) * 1.6f + metal * Mathf.Exp(-t * 2f) * 0.6f + glass * 0.5f + debris * 0.4f;
            }, 0.35f);

            Make("power", 0.8f, (t, k) =>
            {
                float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f };
                float s = 0f;
                for (int i = 0; i < notes.Length; i++)
                {
                    float st = i * 0.06f;
                    if (t > st) s += Bell(t - st, notes[i], 5f) * 0.4f;
                }
                return s;
            }, 0.4f);

            float sh = 0f;
            Make("shield", 0.9f, (t, k) =>
            {
                sh += (Noise() - sh) * 0.6f;
                float zap = Mathf.Sin(t * TAU * (1800f - 1400f * k)) * Mathf.Exp(-t * 6f);
                return (zap * 0.5f + sh * Mathf.Exp(-t * 12f) * 0.5f + Bell(t, 880f, 6f) * 0.4f);
            }, 0.4f);

            float nb = 0f;
            Make("nitro", 1.3f, (t, k) =>
            {
                // turbo whistle rising + exhaust burst
                nb += (Noise() - nb) * 0.35f;
                float whine = Mathf.Sin(t * TAU * (900f + 2200f * Mathf.Min(1f, t * 1.5f))) * 0.15f * Env(k, 0.1f, 1.5f);
                float burst = nb * Env(k, 0.02f, 2.2f) * 0.8f;
                float boom = Mathf.Sin(t * TAU * 55f) * Mathf.Exp(-t * 6f) * 0.6f;
                return whine + burst + boom;
            }, 0.25f);

            // emergency siren: a wail sweeping up and down, square-ish and band-limited
            Make("sirenloop", 4f, (t, k) =>
            {
                float f = 650f + 450f * (0.5f - 0.5f * Mathf.Cos(t * TAU * 0.5f));
                float ph = t * f;
                float s = 0f;
                for (int h = 1; h <= 7; h += 2) s += Mathf.Sin(ph * h * TAU) / h;
                return s * 0.22f;
            }, 0.3f);
            Make("siren", 0.7f, (t, k) =>
            {
                // two quick "whoop" chirps
                float f = 500f + 900f * Mathf.Repeat(t * 3f, 1f);
                float s = 0f;
                for (int h = 1; h <= 5; h += 2) s += Mathf.Sin(t * f * h * TAU) / h;
                return s * Env(k, 0.02f, 0.8f) * 0.3f;
            }, 0.3f);

            Make("shutter", 0.35f, (t, k) =>
            {
                // speed camera: a mechanical clack and a capacitor whine
                float clack = t < 0.03f ? Noise() * (1f - t / 0.03f) : 0f;
                float whine = Mathf.Sin(t * TAU * (2400f + 3000f * k)) * Mathf.Exp(-t * 9f) * 0.25f;
                return clack * 0.9f + whine;
            }, 0.2f);
            float th1 = 0f, th2 = 0f;
            Make("thunder", 3.5f, (t, k) =>
            {
                // crack, then a long rolling rumble
                th1 += (Noise() - th1) * (t < 0.15f ? 0.6f : 0.03f);
                th2 += (th1 - th2) * 0.02f;
                float roll = 0.6f + 0.4f * Mathf.Sin(t * TAU * 1.3f) * Mathf.Sin(t * TAU * 0.37f);
                float crack = t < 0.2f ? Noise() * (1f - t / 0.2f) * 0.6f : 0f;
                return (th1 * 2.2f + th2 * 3f) * roll * Mathf.Pow(1f - k, 1.6f) + crack;
            }, 0.5f);

            Make("click", 0.07f, (t, k) => (Mathf.Sin(t * 1600f * TAU) * 0.6f + Mathf.Sin(t * 3200f * TAU) * 0.2f) * Mathf.Exp(-t * 70f) * 0.5f);

            float sp = 0f;
            Make("sputter", 1.6f, (t, k) =>
            {
                // engine dying: misfires getting further apart
                float rate = Mathf.Lerp(14f, 3f, k);
                float ph = Mathf.Repeat(t * rate, 1f);
                sp += (Noise() - sp) * 0.25f;
                float pop = Mathf.Exp(-ph * 14f) * (rng.NextDouble() < 0.85 ? 1f : 0.2f);
                return (Mathf.Sin(t * TAU * 48f) * 0.6f + sp * 0.8f) * pop * (1f - k) * 0.9f;
            }, 0.2f);

            Make("buy", 0.6f, (t, k) => (Bell(t, 1046.5f, 8f) + (t > 0.08f ? Bell(t - 0.08f, 1568f, 7f) : 0f)) * 0.45f, 0.3f);

            Make("mission", 1.1f, (t, k) =>
            {
                float[] notes = { 659.25f, 783.99f, 987.77f, 1318.5f };
                float s = 0f;
                for (int i = 0; i < notes.Length; i++)
                {
                    float st = i * 0.1f;
                    if (t > st) s += Bell(t - st, notes[i], 4f) * 0.35f;
                }
                return s;
            }, 0.4f);
        }
    }

    /// <summary>
    /// Live engine sound. A 4-cylinder firing at rpm/30 Hz drives two resonators (exhaust body and
    /// intake/induction), plus filtered noise for combustion roughness. RPM comes from road speed
    /// through a 6-speed gearbox, with a quick dip on each upshift.
    /// </summary>
    public class EngineSynth : MonoBehaviour
    {
        public int gear = 1;
        public static volatile bool Muted;
        volatile float targetRpm = 900f, targetLoad = 0.3f, targetVol;
        float rpm = 900f, load, vol, phase;
        float b1x1, b1x2, b1y1, b1y2, b2x1, b2x2, b2y1, b2y2, lpN;
        uint seed = 12345;
        int sr = 44100;
        float shiftT;

        static readonly float[] Ratio = { 0f, 3.4f, 2.2f, 1.6f, 1.25f, 1.0f, 0.84f };
        const float FinalDrive = 3.6f, WheelR = 0.33f;

        // engine character
        volatile float cyl = 4f, exhaustMul = 2.2f, intakeHz = 520f, rough = 0.12f, idle = 900f, redline = 5800f, uneven, whine;
        bool electric;

        public void Configure(Engine e)
        {
            electric = e == Engine.Electric;
            switch (e)
            {
                case Engine.V8: cyl = 8f; exhaustMul = 1.2f; intakeHz = 380f; rough = 0.18f; idle = 750f; redline = 5600f; uneven = 0.35f; break;
                case Engine.Diesel: cyl = 4f; exhaustMul = 1.6f; intakeHz = 300f; rough = 0.35f; idle = 750f; redline = 4200f; uneven = 0.1f; break;
                case Engine.Sports: cyl = 6f; exhaustMul = 2.6f; intakeHz = 900f; rough = 0.1f; idle = 1000f; redline = 7800f; uneven = 0.05f; break;
                case Engine.Electric: cyl = 1f; exhaustMul = 1f; intakeHz = 0f; rough = 0.02f; idle = 0f; redline = 12000f; uneven = 0f; break;
                default: cyl = 4f; exhaustMul = 2.2f; intakeHz = 520f; rough = 0.12f; idle = 900f; redline = 5800f; uneven = 0f; break;
            }
        }

        void Awake() { sr = AudioSettings.outputSampleRate; }

        public void SetState(bool on, float speed, bool nitro, float throttle)
        {
            // pick the gear like an automatic: shift up near 5800 rpm, down below 2200
            float wheelRpm = speed / (2f * Mathf.PI * WheelR) * 60f;
            float r = wheelRpm * Ratio[gear] * FinalDrive;
            if (electric) { gear = 1; targetRpm = wheelRpm * 9f; targetLoad = throttle; targetVol = on ? 0.5f : 0f; return; }
            if (r > redline && gear < 6) { gear++; shiftT = 0.18f; }
            else if (r < redline * 0.38f && gear > 1) gear--;
            r = wheelRpm * Ratio[gear] * FinalDrive;
            if (shiftT > 0f) { shiftT -= Time.deltaTime; r *= 0.88f; }
            targetRpm = Mathf.Clamp(Mathf.Max(r, idle), idle, redline * 1.25f) * (nitro ? 1.06f : 1f);
            targetLoad = shiftT > 0f ? 0.1f : Mathf.Clamp01(throttle * (nitro ? 1f : 0.75f));
            targetVol = on ? 0.55f : 0f;
            if (speed < 0.5f) gear = 1;
        }

        float Rand() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / 8388608f - 1f; }

        float ePhase, ePhase2, cycle;

        void OnAudioFilterRead(float[] data, int channels)
        {
            float tr = targetRpm, tl = targetLoad, tv = targetVol;
            float dt = 1f / sr;
            for (int i = 0; i < data.Length; i += channels)
            {
                rpm += (tr - rpm) * 0.0009f;
                load += (tl - load) * 0.0006f;
                vol += (tv - vol) * 0.0003f;
                float s;
                if (electric)
                {
                    // inverter whine: two tones tied to motor speed, plus a soft hum
                    float f1 = 80f + rpm * 0.12f, f2 = f1 * 2.5f;
                    ePhase += f1 * dt; ePhase2 += f2 * dt;
                    if (ePhase > 1f) ePhase -= 1f; if (ePhase2 > 1f) ePhase2 -= 1f;
                    lpN += (Rand() - lpN) * 0.05f;
                    s = Mathf.Sin(ePhase * 6.2831853f) * 0.25f + Mathf.Sin(ePhase2 * 6.2831853f) * 0.12f * (0.5f + load) + lpN * 0.2f;
                }
                else
                {
                    float fire = rpm / 120f * cyl;             // firing frequency for a 4-stroke engine
                    phase += fire * dt;
                    if (phase >= 1f) { phase -= 1f; cycle = (cycle + 1f) % cyl; }
                    // V8 burble: alternate firings are uneven in strength
                    float amp = 1f + (cycle % 2f < 1f ? uneven : -uneven) + Rand() * 0.06f;
                    float pulse = Mathf.Exp(-phase * 9f) * amp;
                    lpN += (Rand() - lpN) * 0.25f;
                    float exc = pulse + lpN * (rough + load * 0.25f);
                    float y1 = BP(exc, fire * exhaustMul + 60f, 3.5f, ref b1x1, ref b1x2, ref b1y1, ref b1y2);
                    float y2 = BP(exc, intakeHz + rpm * 0.08f, 5f, ref b2x1, ref b2x2, ref b2y1, ref b2y2);
                    s = y1 * (0.9f + load * 0.4f) + y2 * (0.25f + load * 0.5f) + pulse * 0.12f;
                }
                s = s / (1f + Mathf.Abs(s) * 0.6f); // gentle saturation
                s *= vol;
                if (Muted) s = 0f;
                for (int c = 0; c < channels; c++) data[i + c] += s;
            }
        }

        float BP(float x, float f, float q, ref float x1, ref float x2, ref float y1, ref float y2)
        {
            float w = 2f * Mathf.PI * Mathf.Min(f, sr * 0.45f) / sr;
            float alpha = Mathf.Sin(w) / (2f * q);
            float cw = Mathf.Cos(w);
            float a0 = 1f + alpha;
            float b0 = alpha / a0, b2 = -alpha / a0, a1 = -2f * cw / a0, a2 = (1f - alpha) / a0;
            float y = b0 * x + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x; y2 = y1; y1 = y;
            return y * 2.2f;
        }
    }
}
