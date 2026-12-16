using System;
using System.Collections.Generic;

namespace Highway
{
    /// <summary>
    /// Offline sound synthesis (0.8.1): thunder, rain, storm, wind and the seasonal horns.
    /// Plain float arrays at 44.1 kHz, so they can be rendered and checked outside Unity.
    /// </summary>
    public static class SoundGen
    {
        public const int SR = 44100;
        const float TAU = 6.2831853f;
        static Random R = new Random(5);
        static float N() => (float)R.NextDouble() * 2f - 1f;
        static float U() => (float)R.NextDouble();
        static float Sin(float x) => (float)Math.Sin(x);
        static float Exp(float x) => (float)Math.Exp(x);

        /// <summary>One-pole low-pass coefficient for a cutoff in Hz.</summary>
        static float LpK(float hz) => 1f - Exp(-TAU * hz / SR);

        // ---------- utilities ----------

        public static void Normalize(float[] d, float peak = 0.95f)
        {
            float m = 0f;
            foreach (var x in d) m = Math.Max(m, Math.Abs(x));
            if (m < 1e-6f) return;
            for (int i = 0; i < d.Length; i++) d[i] *= peak / m;
        }

        static void LowPass(float[] d, float hz) { float k = LpK(hz), a = 0f, b = 0f; for (int i = 0; i < d.Length; i++) { a += (d[i] - a) * k; b += (a - b) * k; d[i] = b; } }

        /// <summary>Crossfades the tail into the head so the clip loops without a click.</summary>
        static float[] MakeLoop(float[] d, float fadeSec)
        {
            int fade = (int)(fadeSec * SR), n = d.Length - fade;
            var o = new float[n];
            Array.Copy(d, o, n);
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                // equal-power crossfade
                o[i] = d[i] * (float)Math.Sin(k * Math.PI * 0.5) + d[n + i] * (float)Math.Cos(k * Math.PI * 0.5);
            }
            return o;
        }

        /// <summary>Schroeder reverb: 4 damped combs + 2 allpasses. size scales the delays (1 = small space).</summary>
        static void Reverb(float[] d, float mix, float size, float feedback, float damp = 0.4f)
        {
            int[] baseD = { 1557, 1617, 1491, 1422 };
            var wet = new float[d.Length];
            foreach (int bd in baseD)
            {
                int dl = (int)(bd * size);
                var buf = new float[dl]; int idx = 0; float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float y = buf[idx];
                    lp += (y - lp) * (1f - damp);
                    buf[idx] = d[i] + lp * feedback;
                    idx = (idx + 1) % dl;
                    wet[i] += y * 0.25f;
                }
            }
            foreach (int ad in new[] { 225, 556 })
            {
                int dl = (int)(ad * Math.Max(1f, size * 0.7f));
                var buf = new float[dl]; int idx = 0;
                for (int i = 0; i < wet.Length; i++)
                {
                    float b = buf[idx];
                    float y = -wet[i] + b;
                    buf[idx] = wet[i] + b * 0.5f;
                    idx = (idx + 1) % dl;
                    wet[i] = y;
                }
            }
            for (int i = 0; i < d.Length; i++) d[i] = d[i] * (1f - mix * 0.4f) + wet[i] * mix;
        }

        /// <summary>A two-pole resonant band-pass (state-variable filter) as a reusable struct.</summary>
        struct Svf
        {
            float low, band;
            public float Band(float x, float hz, float q)
            {
                float f = 2f * Sin((float)Math.PI * Math.Min(hz, SR * 0.2f) / SR);
                low += f * band;
                float high = x - low - band / q;
                band += f * high;
                return band;
            }
            public float Low(float x, float hz, float q) { Band(x, hz, q); return low; }
        }

        // ---------- thunder ----------

        /// <summary>
        /// Thunder. dist 0 = close strike (a ripping crack, then a heavy roll), 1 = far away (only a low, soft rumble).
        /// Built from brown noise rolled by several overlapping swells (echoes from different parts of the bolt),
        /// with a long outdoor reverb.
        /// </summary>
        public static float[] Thunder(int seed, float dist)
        {
            R = new Random(seed);
            float len = 6.5f + dist * 1.5f;
            int n = (int)(len * SR);
            var d = new float[n];

            // swells: when each part of the bolt's sound arrives
            int swells = 4 + R.Next(3);
            var st = new float[swells]; var sa = new float[swells]; var sAtt = new float[swells]; var sTau = new float[swells];
            float t0 = dist * 0.25f;
            for (int i = 0; i < swells; i++)
            {
                st[i] = t0; t0 += 0.15f + U() * (0.4f + i * 0.35f);
                sa[i] = (i == 0 ? 1f : 0.45f + U() * 0.55f) * (float)Math.Pow(0.82, i);
                sAtt[i] = 0.04f + dist * 0.35f + U() * 0.15f;
                sTau[i] = 0.7f + U() * 1.1f + dist * 0.6f;
            }

            float trem = 0f, tremLp = 0f;
            float kT = LpK(5f);
            // two bands of noise: the deep roll (~70 Hz) and the low-mid growl (~250 Hz) that phone speakers can play
            var deep = new Svf(); var deep2 = new Svf(); var growl = new Svf();
            float growlHz = 300f - dist * 150f, growlAmt = 0.9f * (1f - dist * 0.65f);
            var crackF = new Svf(); var crackF2 = new Svf();
            float hpLp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float w0 = N();
                float lowRoll = deep2.Band(deep.Band(w0, 70f, 0.8f), 70f, 0.8f);
                float mid = growl.Band(N(), growlHz, 0.9f);
                trem += (N() - trem) * kT; tremLp += (trem - tremLp) * kT;
                float env = 0f;
                for (int s = 0; s < swells; s++)
                {
                    float u = t - st[s];
                    if (u <= 0f) continue;
                    env += sa[s] * (1f - Exp(-u / sAtt[s])) * Exp(-u / sTau[s]);
                }
                float roll = 0.65f + 0.9f * Math.Abs(tremLp) * 6f;   // the rolling, grumbling texture
                float rumble = (lowRoll * 1.0f + mid * growlAmt) * env * roll * 4f;
                rumble = (float)Math.Tanh(rumble * 1.6f) * 0.8f;   // a little saturation adds harmonics small speakers can play

                float crack = 0f;
                if (dist < 0.6f && t < 1.2f)
                {
                    float near = 1f - dist / 0.6f;
                    // the rip: dense crackles that thin out, through a bright band
                    float p = 0.03f * Exp(-t / 0.18f);
                    float imp = U() < p ? N() * (0.5f + U()) : 0f;
                    float crk = crackF.Band(imp, 1400f + 1600f * U(), 3f) + crackF2.Band(imp, 380f + 300f * U(), 2f) * 0.7f;
                    // and the first air blast: bright noise, very fast decay
                    float w = N(); hpLp += (w - hpLp) * LpK(500f);
                    float blast = (w - hpLp) * Exp(-t / 0.05f) * 0.6f;
                    // a deep boom under it
                    float boom = Sin(TAU * (55f - 20f * Math.Min(1f, t * 2f)) * t) * Exp(-t / 0.35f) * 0.9f;
                    crack = (crk * 1.2f + blast + boom) * near * near;
                }
                d[i] = rumble + crack;
            }
            Reverb(d, 0.35f + dist * 0.2f, 2.2f, 0.82f, 0.55f);
            // fade the very end
            int fo = SR / 2;
            for (int i = 0; i < fo; i++) d[n - 1 - i] *= i / (float)fo;
            Normalize(d, 0.95f - dist * 0.35f);
            return d;
        }

        // ---------- rain ----------

        class Drop { public float f, ph, a, k; }

        /// <summary>
        /// Rain loop. heavy 0 = steady rain, 1 = storm downpour. A hiss bed (high-passed noise) plus hundreds of
        /// little droplet "ticks" (tiny decaying tones) and some fat drops on the car.
        /// </summary>
        public static float[] Rain(int seed, float heavy, float seconds = 4f)
        {
            R = new Random(seed);
            int n = (int)((seconds + 0.5f) * SR);
            var d = new float[n];
            var drops = new List<Drop>();
            float lpA = 0f, lpB = 0f, lpC = 0f, mod = 0f;
            float kHp = LpK(450f), kLp = LpK(5500f + heavy * 2000f), kMod = LpK(0.7f);
            float pSmall = (0.0022f + heavy * 0.004f), pFat = 0.00012f + heavy * 0.0003f;
            for (int i = 0; i < n; i++)
            {
                float w = N();
                lpA += (w - lpA) * kHp;            // remove the lows
                float hp = w - lpA;
                lpB += (hp - lpB) * kLp;            // soften the top
                lpC += (lpB - lpC) * kLp;
                mod += (N() - mod) * kMod;
                float bed = lpC * (0.32f + heavy * 0.28f) * (0.85f + mod * 1.5f);

                if (U() < pSmall) drops.Add(new Drop { f = 2200f + U() * 5500f, a = 0.05f + U() * U() * 0.35f, k = 1f / (0.0012f + U() * 0.0025f) });
                if (U() < pFat) drops.Add(new Drop { f = 380f + U() * 700f, a = 0.25f + U() * 0.35f, k = 1f / (0.006f + U() * 0.008f) });
                float ds = 0f;
                for (int j = drops.Count - 1; j >= 0; j--)
                {
                    var dr = drops[j];
                    dr.ph += dr.f / SR;
                    ds += Sin(dr.ph * TAU) * dr.a;
                    dr.a *= 1f - dr.k / SR;
                    dr.f *= 1.00002f;  // drops chirp up slightly as the bubble shrinks
                    if (dr.a < 0.002f) drops.RemoveAt(j);
                }
                d[i] = bed + ds * 0.6f;
            }
            Reverb(d, 0.12f, 1f, 0.6f);
            var o = MakeLoop(d, 0.5f);
            Normalize(o, 0.9f);
            return o;
        }

        // ---------- wind ----------

        /// <summary>Wind loop: noise through a slowly wandering resonance, with gusts.</summary>
        public static float[] Wind(int seed, float gusty, float seconds = 8f)
        {
            R = new Random(seed);
            int n = (int)((seconds + 1f) * SR);
            var d = new float[n];
            var f1 = new Svf(); var f2 = new Svf();
            float g = 0f, g2 = 0f, c = 0f, c2 = 0f, low = 0f;
            float kG = LpK(0.25f + gusty * 0.3f), kC = LpK(0.15f);
            for (int i = 0; i < n; i++)
            {
                g += (N() - g) * kG; g2 += (g - g2) * kG;
                c += (N() - c) * kC; c2 += (c - c2) * kC;
                float gust = Math.Max(0.15f, 0.55f + g2 * (25f + gusty * 25f));
                float centre = 420f + c2 * 3000f + gust * 120f;
                float w = N();
                low += (w - low) * LpK(160f);
                float s = f1.Band(w, Math.Max(150f, centre), 2.2f) * 0.5f + f2.Band(w, Math.Max(500f, centre * 2.6f), 6f) * 0.12f * gusty + low * 0.8f;
                d[i] = s * gust;
            }
            var o = MakeLoop(d, 1f);
            Normalize(o, 0.85f);
            return o;
        }

        // ---------- traffic ----------

        /// <summary>A car flashing past: tyre roar and engine through a falling Doppler sweep, loudest as it passes.</summary>
        public static float[] PassBy(int seed)
        {
            R = new Random(seed);
            float len = 0.9f; int n = (int)(len * SR);
            var d = new float[n];
            var tyre = new Svf(); var tyre2 = new Svf();
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR, k = t / len;
                float x = (k - 0.42f) * 6f;                       // position relative to us
                float dop = 1f - 0.16f * (float)Math.Tanh(x * 1.6f); // higher coming, lower going
                float near = 1f / (1f + x * x * 1.4f);              // loudness by distance
                float noise = tyre.Band(N(), 900f * dop, 0.8f) * 0.7f + tyre2.Band(N(), 2600f * dop, 1.2f) * 0.25f;
                ph += 95f * dop / SR;
                float eng = (Sin(TAU * ph) + 0.5f * Sin(TAU * 2f * ph) + 0.3f * Sin(TAU * 3f * ph)) * 0.25f;
                d[i] = (noise + eng * 0.6f) * near * (k < 0.05f ? k / 0.05f : 1f) * (k > 0.9f ? (1f - k) / 0.1f : 1f);
            }
            LowPass(d, 7000f);
            Reverb(d, 0.12f, 1f, 0.5f);
            Normalize(d, 0.8f);
            return d;
        }

        /// <summary>A real car horn: two detuned buzzy tones through the horn's resonances.</summary>
        public static float[] CarHorn()
        {
            R = new Random(9);
            int n = (int)(0.55f * SR);
            var d = new float[n];
            var f1 = new Svf(); var f2 = new Svf();
            float p1 = 0f, p2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                p1 += 415f / SR; p2 += 494f / SR;
                float sq = (p1 % 1f < 0.5f ? 1f : -1f) + (p2 % 1f < 0.5f ? 0.9f : -0.9f);
                float s = f1.Band(sq, 1100f, 2.5f) * 0.6f + f2.Band(sq, 2400f, 3f) * 0.3f + sq * 0.05f;
                float env = Math.Min(1f, t * 80f) * (t > 0.48f ? Math.Max(0f, (0.55f - t) / 0.07f) : 1f);
                d[i] = (float)Math.Tanh(s * 2f) * env;
            }
            Reverb(d, 0.18f, 1.2f, 0.55f);
            Normalize(d, 0.85f);
            return d;
        }

        /// <summary>Tyre roar on asphalt (loop): broadband road noise with coarse texture and a low drone.</summary>
        public static float[] Road(int seed, float seconds = 3f)
        {
            R = new Random(seed);
            int n = (int)((seconds + 0.4f) * SR);
            var d = new float[n];
            var b1 = new Svf(); var b2 = new Svf(); var lo = new Svf();
            float tex = 0f;
            for (int i = 0; i < n; i++)
            {
                tex += (N() - tex) * LpK(18f);    // the asphalt's grain
                float w = N();
                d[i] = (b1.Band(w, 650f, 0.7f) * 0.6f + b2.Band(w, 1800f, 1f) * 0.25f + lo.Band(N(), 110f, 1.2f) * 0.5f) * (0.8f + tex * 3f);
            }
            LowPass(d, 4200f);
            var o = MakeLoop(d, 0.4f);
            Normalize(o, 0.8f);
            return o;
        }

        // ---------- the seasonal horns ----------

        static float Note(int semis) => 440f * (float)Math.Pow(2, semis / 12.0); // semitones from A4

        /// <summary>A bright, slightly buzzy horn/brass voice.</summary>
        static float Brass(float t, float f, float len)
        {
            float s = 0f;
            for (int h = 1; h <= 7; h++) s += Sin(TAU * f * h * t + h * 0.7f) / (h * 1.1f);
            float env = Math.Min(1f, t * 60f) * (t > len - 0.03f ? Math.Max(0f, (len - t) / 0.03f) : 1f);
            return s * env * 0.25f;
        }
        static float BellTone(float t, float f, float decay)
        {
            float[] ratio = { 1f, 2.76f, 5.4f, 8.93f }; float[] amp = { 1f, 0.5f, 0.25f, 0.12f };
            float s = 0f;
            for (int i = 0; i < 4; i++) s += Sin(t * f * ratio[i] * TAU) * amp[i] * Exp(-t * decay * (1f + i * 0.8f));
            return s * 0.5f;
        }
        static float Organ(float t, float f)
        {
            float vib = 1f + 0.004f * Sin(TAU * 6f * t);
            return (Sin(TAU * f * vib * t) + 0.6f * Sin(TAU * 2f * f * vib * t) + 0.4f * Sin(TAU * 3f * f * vib * t) + 0.3f * Sin(TAU * 4f * f * t) + 0.25f * Sin(TAU * 0.5f * f * t)) * 0.3f;
        }

        /// <summary>A melody of (semitone, beats) with a voice; rest = int.MinValue.</summary>
        static float[] Melody((int n, float b)[] notes, float beat, Func<float, float, float, float> voice, float tail = 0.3f)
        {
            float total = 0f; foreach (var nb in notes) total += nb.b * beat;
            int len = (int)((total + tail) * SR);
            var d = new float[len];
            float start = 0f;
            foreach (var nb in notes)
            {
                float dur = nb.b * beat;
                if (nb.n != int.MinValue)
                {
                    float f = Note(nb.n);
                    int s0 = (int)(start * SR), s1 = Math.Min(len, (int)((start + dur + tail) * SR));
                    for (int i = s0; i < s1; i++) { float t = (i - s0) / (float)SR; d[i] += voice(t, f, dur * 0.92f); }
                }
                start += dur;
            }
            return d;
        }

        public static float[] Horn(int style)
        {
            R = new Random(100 + style);
            float[] d;
            const int REST = int.MinValue;
            switch (style)
            {
                case 1: // Jingle Bells (traditional, 1857): E E E, E E E, E G C D E
                    d = Melody(new[] { (7, 1f), (7, 1f), (7, 2f), (7, 1f), (7, 1f), (7, 2f), (7, 1f), (10, 1f), (3, 1.5f), (5, 0.5f), (7, 3f) }, 0.12f,
                        (t, f, l) => Brass(t, f * 2f, l) * 0.6f + BellTone(t, f * 4f, 6f) * 0.5f);
                    break;
                case 2: // sleigh bells over a two-tone horn
                    d = new float[(int)(1.3f * SR)];
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)SR;
                        float shake = Math.Max(0f, Sin(TAU * 7f * t));
                        float jingle = 0f;
                        if (U() < 0.03f * shake) jingle = N();
                        d[i] = jingle * 0.6f + Brass(t, 415f, 1.1f) * 0.35f + Brass(t, 523f, 1.1f) * 0.25f;
                    }
                    var sv = new Svf();
                    for (int i = 0; i < d.Length; i++) d[i] += sv.Band(d[i], 6000f, 4f) * 0.8f;
                    break;
                case 3: // church bells: two big strikes
                    d = new float[(int)(2.6f * SR)];
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)SR;
                        d[i] = BellTone(t, Note(-2), 1.2f) + (t > 0.45f ? BellTone(t - 0.45f, Note(-7), 1.1f) : 0f);
                    }
                    break;
                case 4: // cuckoo, twice
                    d = Melody(new[] { (10, 1f), (7, 1.4f), (REST, 0.6f), (10, 1f), (7, 1.6f) }, 0.16f,
                        (t, f, l) => (Sin(TAU * f * t) + 0.15f * Sin(TAU * 2 * f * t) + N() * 0.03f) * Math.Min(1f, t * 40f) * Exp(-Math.Max(0f, t - l) * 30f) * 0.5f, 0.1f);
                    break;
                case 5: // kiss chime: a harp sweep up and a sparkle
                    d = new float[(int)(1.4f * SR)];
                    int[] up = { 0, 4, 7, 12, 16, 19, 24 };
                    for (int k = 0; k < up.Length; k++)
                    {
                        int s0 = (int)(k * 0.06f * SR);
                        for (int i = s0; i < d.Length; i++) { float t = (i - s0) / (float)SR; d[i] += BellTone(t, Note(up[k] + 3), 4f) * 0.35f; }
                    }
                    break;
                case 6: // love song: a sweet little phrase (original)
                    d = Melody(new[] { (3, 1f), (7, 1f), (10, 1f), (12, 2f), (10, 1f), (7, 2f) }, 0.15f,
                        (t, f, l) => (Sin(TAU * f * t) + 0.3f * Sin(TAU * 2 * f * t) + 0.1f * Sin(TAU * 3 * f * t)) * Math.Min(1f, t * 25f) * Exp(-Math.Max(0f, t - l) * 18f) * 0.45f * (1f + 0.01f * Sin(TAU * 5.5f * t)));
                    break;
                case 7: // spooky organ (Bach's Toccata opening, public domain)
                    d = Melody(new[] { (0, 0.5f), (-2, 0.5f), (0, 2.2f), (REST, 0.4f), (-2, 0.4f), (-4, 0.4f), (-5, 0.4f), (-7, 0.4f), (-8, 1.4f), (-7, 2.4f) }, 0.12f,
                        (t, f, l) => (Organ(t, f) + Organ(t, f * 0.5f) * 0.7f) * Math.Min(1f, t * 30f) * (t > l ? Exp(-(t - l) * 12f) : 1f), 0.4f);
                    Reverb(d, 0.5f, 2f, 0.8f);
                    break;
                case 8: // ghost wail: a theremin gliding up and down
                    d = new float[(int)(1.6f * SR)];
                    float ph = 0f;
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)SR, k = t / 1.6f;
                        float f = 330f + 330f * Sin((float)Math.PI * k) + 18f * Sin(TAU * 6f * t);
                        ph += f / SR;
                        d[i] = Sin(TAU * ph) * Sin((float)Math.PI * k) * 0.5f;
                    }
                    Reverb(d, 0.4f, 1.6f, 0.75f);
                    break;
                case 9: // gong: inharmonic partials that bloom then fade
                    d = new float[(int)(3f * SR)];
                    float[] gr = { 1f, 1.52f, 2.16f, 2.9f, 3.7f, 4.6f, 5.8f };
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)SR, s = 0f;
                        for (int p = 0; p < gr.Length; p++)
                        {
                            float bloom = p < 2 ? 1f : (1f - Exp(-t * (1.5f + p))) * 1.4f;
                            s += Sin(TAU * 98f * gr[p] * t + p) * Exp(-t * (0.9f + p * 0.35f)) * bloom / (1f + p * 0.4f);
                        }
                        d[i] = s * 0.3f + (t < 0.02f ? N() * (1f - t / 0.02f) * 0.4f : 0f);
                    }
                    break;
                case 10: // a string of firecrackers
                    d = new float[(int)(1.3f * SR)];
                    var bp = new Svf();
                    float pt = 0f;
                    while (pt < 1.05f)
                    {
                        int s0 = (int)(pt * SR); float a = 0.5f + U() * 0.5f;
                        for (int i = s0; i < Math.Min(d.Length, s0 + SR / 25); i++) { float t = (i - s0) / (float)SR; d[i] += N() * a * Exp(-t / 0.006f) + Sin(TAU * 180f * t) * a * 0.5f * Exp(-t / 0.012f); }
                        pt += 0.035f + U() * 0.08f;
                    }
                    for (int i = 0; i < d.Length; i++) d[i] = d[i] * 0.7f + bp.Band(d[i], 2500f, 1.5f) * 0.4f;
                    LowPass(d, 6000f);
                    Reverb(d, 0.25f, 1.3f, 0.6f);
                    break;
                case 11: // ice-cream-van chime (original little tune on a music box)
                    d = Melody(new[] { (10, 1f), (12, 1f), (14, 1f), (17, 1f), (14, 1f), (12, 1f), (10, 2f), (5, 1f), (10, 2f) }, 0.13f,
                        (t, f, l) => (BellTone(t, f * 2f, 5f) * 0.6f + Sin(TAU * f * t) * Exp(-t * 6f) * 0.3f), 0.5f);
                    break;
                default: // ship horn: deep, two-tone, rich
                    d = new float[(int)(1.8f * SR)];
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)SR, s = 0f;
                        foreach (float f in new[] { 110f, 138.6f })
                            for (int h = 1; h <= 12; h++) s += Sin(TAU * f * h * t + h) / h;
                        float env = Math.Min(1f, t * 6f) * (t > 1.5f ? Math.Max(0f, (1.8f - t) / 0.3f) : 1f);
                        d[i] = s * env * 0.12f;
                    }
                    Reverb(d, 0.4f, 2.5f, 0.8f);
                    break;
            }
            Normalize(d, 0.9f);
            return d;
        }
    }
}
