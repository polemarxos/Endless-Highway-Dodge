using System;

namespace Highway
{
    /// <summary>
    /// Physical engine sound (0.8.7). A crankshaft turns the cylinders; each one opens its exhaust valve once
    /// every two turns and sends a pressure pulse into the exhaust. The pulses ring through the exhaust pipe
    /// (a delay line with a reflection at the open end) and the muffler (three short resonators and a low-pass).
    /// Intake roar and mechanical noise sit underneath. A gearbox turns road speed into RPM and shifts gears
    /// with a short throttle cut, so you hear every change. Plain C#: runs on the audio thread and offline.
    /// </summary>
    public class EngineModel
    {
        public struct Kind
        {
            public int cylinders; public float[] fireAt;   // firing points in the 720° cycle (0..1)
            public float idle, redline, shiftWot, shiftCruise;
            public float exhaustM, mufflerHz, reflect, intakeHz, mech, unevenness, gain, pops, rasp;
            public float[] ratios; public float finalDrive;
            public bool electric;
        }

        public static Kind Four => new Kind
        {
            cylinders = 4, fireAt = new[] { 0f, 0.5f, 0.25f, 0.75f }, idle = 850, redline = 6200, shiftWot = 5200, shiftCruise = 2600,
            exhaustM = 2.6f, mufflerHz = 1700, reflect = 0.55f, intakeHz = 520, mech = 0.10f, unevenness = 0.04f, gain = 1.0f, pops = 0f, rasp = 0.35f,
            ratios = new[] { 3.6f, 2.1f, 1.45f, 1.1f, 0.88f, 0.74f }, finalDrive = 3.9f,
        };
        public static Kind V8 => new Kind
        {
            // cross-plane V8: uneven firing on each bank gives the burble
            cylinders = 8, fireAt = new[] { 0f, 0.125f, 0.25f, 0.375f, 0.5f, 0.625f, 0.75f, 0.875f }, idle = 700, redline = 6000, shiftWot = 5000, shiftCruise = 2200,
            exhaustM = 3.4f, mufflerHz = 1100, reflect = 0.62f, intakeHz = 360, mech = 0.06f, unevenness = 0.32f, gain = 1.1f, pops = 0.6f, rasp = 0.25f,
            ratios = new[] { 3.0f, 1.95f, 1.4f, 1.1f, 0.87f, 0.69f }, finalDrive = 3.5f,
        };
        public static Kind Diesel => new Kind
        {
            cylinders = 4, fireAt = new[] { 0f, 0.5f, 0.25f, 0.75f }, idle = 760, redline = 4300, shiftWot = 3600, shiftCruise = 1900,
            exhaustM = 3.0f, mufflerHz = 900, reflect = 0.5f, intakeHz = 300, mech = 0.45f, unevenness = 0.08f, gain = 1.0f, pops = 0f, rasp = 0.15f,
            ratios = new[] { 3.8f, 2.2f, 1.45f, 1.05f, 0.82f, 0.66f }, finalDrive = 3.4f,
        };
        public static Kind Sports => new Kind
        {
            cylinders = 6, fireAt = new[] { 0f, 0.333f, 0.667f, 0.167f, 0.5f, 0.833f }, idle = 950, redline = 8000, shiftWot = 7000, shiftCruise = 3200,
            exhaustM = 2.0f, mufflerHz = 2800, reflect = 0.6f, intakeHz = 820, mech = 0.08f, unevenness = 0.03f, gain = 0.95f, pops = 1f, rasp = 0.6f,
            ratios = new[] { 3.3f, 2.2f, 1.6f, 1.25f, 1.0f, 0.84f }, finalDrive = 3.9f,
        };
        public static Kind Electric => new Kind { electric = true, cylinders = 1, fireAt = new[] { 0f }, idle = 0, redline = 14000, gain = 0.22f, ratios = new[] { 9f }, finalDrive = 1f };

        public Kind k = Four;
        readonly int sr;
        public EngineModel(int sampleRate) { sr = sampleRate; exBuf = new float[sr / 20]; for (int i = 0; i < 3; i++) mufBuf[i] = new float[sr / 100]; mufLen = new[] { (int)(0.0021f * sr), (int)(0.0033f * sr), (int)(0.0047f * sr) }; }

        // ---- state shared with the game thread ----
        public volatile float targetSpeed;   // m/s
        public volatile float throttle = 1f; // 0..1 what the driver asks
        public volatile bool on, nitro, muted;
        public volatile float volume = 1f;
        public int gear = 1;

        // ---- audio-thread state ----
        float speed, rpm = 800f, load, vol, crank, shiftT, popT, demand, sinceShift = 9f;
        bool wasNitro;
        int popsLeft;
        uint seed = 22222;
        float[] exBuf; int exPos;
        readonly float[][] mufBuf = new float[3][]; readonly int[] mufPos = new int[3];
        int[] mufLen;
        float mufLp, mufLp2, refLp, inLp, inBand, inBand2, dc, mechHp, eP1, eP2, eLp;
        float lastP, raspLp, raspHp;

        float Rand() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / 8388608f - 1f; }

        public void Configure(Kind kind) { k = kind; gear = 1; }

        float RpmFor(float v, int g) => v / (2f * (float)Math.PI * 0.33f) * 60f * k.ratios[g - 1] * k.finalDrive;

        /// <summary>The engine follows road speed, but after a standstill it pulls away through the gears.</summary>
        void ControlStep(float dt)
        {
            float tv = on ? targetSpeed : 0f;
            // the car's audible speed catches up with the game's at a real car's pace (≈ 0–80 km/h in 3.5 s)
            float accel = nitro ? 11f : 6.5f;
            bool accelerating = speed < tv - 0.3f;
            speed = accelerating ? Math.Min(tv, speed + accel * dt) : Math.Max(tv, speed - 9f * dt);
            float want = !on ? 0f : (accelerating || nitro) ? 1f : 0.28f + 0.2f * throttle;
            // what the driver asks (not the momentary throttle cut) decides the shift points
            demand += (want - demand) * Math.Min(1f, dt * 2.5f);
            sinceShift += dt;
            float vt0 = on ? volume : 0f;
            vol += (vt0 - vol) * Math.Min(1f, dt * 3f);
            if (k.electric) { rpm += (speed * 30f - rpm) * Math.Min(1f, dt * 8f); load += (want - load) * Math.Min(1f, dt * 6f); return; }

            // gearbox: shift up later when pulling hard, early when cruising; never below idle
            float shiftUp = k.shiftCruise + (k.shiftWot - k.shiftCruise) * demand;
            int maxG = k.ratios.Length;
            bool kick = nitro && !wasNitro; wasNitro = nitro;
            if (shiftT <= 0f && sinceShift > 0.7f)
            {
                if (gear < maxG && RpmFor(speed, gear) > shiftUp) { gear++; sinceShift = 0f; shiftT = nitro ? 0.12f : 0.22f; if (k.pops > 0f && load > 0.6f) { popsLeft = 2 + (int)(Math.Abs(Rand()) * 3); popT = 0f; } }
                else if (gear > 1 && RpmFor(speed, gear) < shiftUp * 0.42f) { gear--; sinceShift = 0f; shiftT = 0.15f; }
                else if (kick && gear > 2 && RpmFor(speed, gear - 1) < k.shiftWot * 0.9f) { gear--; sinceShift = 0f; shiftT = 0.1f; }   // kick-down when nitro fires
                if (speed < 0.5f) gear = 1;
            }
            float target = Math.Max(k.idle, RpmFor(speed, gear));
            if (shiftT > 0f)
            {
                shiftT -= dt;
                want = 0.05f;                                   // throttle lifts while the clutch is in
            }
            if (!on) target = k.idle;
            rpm += (target - rpm) * Math.Min(1f, dt * (shiftT > 0f ? 9f : 6f));
            rpm = Math.Min(rpm, k.redline * 1.03f);
            load += (want - load) * Math.Min(1f, dt * 10f);
        }

        /// <summary>Fills a mono buffer (adds nothing when muted).</summary>
        public void Render(float[] data, int channels)
        {
            float dt = 1f / sr;
            int frames = data.Length / channels;
            // control rate: once per buffer is plenty
            ControlStep(frames * dt);
            int exLen = Math.Max(16, Math.Min(exBuf.Length - 1, (int)(k.exhaustM / 343f * 2f * sr)));
            float kMuf = 1f - (float)Math.Exp(-2 * Math.PI * k.mufflerHz * 2.2f / sr);
            float kHp = 1f - (float)Math.Exp(-2 * Math.PI * 70f / sr);
            float kRef = 1f - (float)Math.Exp(-2 * Math.PI * 900f / sr);
            for (int i = 0; i < frames; i++)
            {
                float s;
                if (k.electric)
                {
                    float f1 = 180f + rpm * 0.12f;
                    eP1 += f1 * dt; eP2 += f1 * 2.5f * dt;
                    if (eP1 > 1f) eP1 -= 1f; if (eP2 > 1f) eP2 -= 1f;
                    eLp += (Rand() - eLp) * 0.04f;
                    // a quiet inverter hum and a faint whine that rises with speed, plus a little tyre/air noise
                    s = ((float)Math.Sin(eP1 * 6.2831853) * 0.12f + (float)Math.Sin(eP2 * 6.2831853) * 0.05f * (0.3f + load) + eLp * 0.15f) * 0.6f;
                }
                else
                {
                    // crank: two turns per 4-stroke cycle; p runs 0..1 over one full cycle
                    crank += rpm / 60f * dt * 0.5f;
                    if (crank >= 1f) crank -= 1f;
                    float pulse = 0f, intake = 0f;
                    float w = (0.035f + 0.025f * load) * (k.cylinders >= 6 ? 0.8f : 1f);   // a sharp blow-down when the valve opens
                    for (int c = 0; c < k.cylinders; c++)
                    {
                        float p = crank - k.fireAt[c]; if (p < 0f) p += 1f;
                        if (p < w)
                        {
                            float x = p / w;
                            float bank = k.unevenness > 0f ? (c % 2 == 0 ? 1f + k.unevenness : 1f - k.unevenness) : 1f;
                            pulse += (float)(Math.Sin(Math.PI * x) * Math.Pow(1 - x, 1.5)) * bank;
                        }
                        float q = p - 0.5f; if (q < 0f) q += 1f;
                        if (q < 0.12f) intake += (1f - q / 0.12f);
                    }
                    pulse *= 0.35f + 0.65f * load + Rand() * 0.05f;
                    // diesel clatter and valvetrain: sharp ticks on each new pulse
                    float mech = 0f;
                    if (pulse > 0.05f && lastP <= 0.05f) mech = k.mech * (0.6f + 0.4f * Rand());
                    lastP = pulse;
                    mechHp += (mech - mechHp) * 0.5f;
                    float tick = (mech - mechHp) * 3f;

                    // exhaust pipe: delay line, the open end reflects back inverted and softened
                    float back = exBuf[(exPos - exLen + exBuf.Length) % exBuf.Length];
                    refLp += (back - refLp) * kRef;
                    float ex = pulse - k.reflect * refLp;
                    exBuf[exPos] = ex; exPos = (exPos + 1) % exBuf.Length;

                    // muffler: three small chambers, then a low-pass
                    float m = ex * 0.4f;
                    for (int j = 0; j < 3; j++)
                    {
                        var b = mufBuf[j]; int L = Math.Max(4, Math.Min(b.Length - 1, mufLen[j]));
                        float y = b[(mufPos[j] - L + b.Length) % b.Length];
                        b[mufPos[j]] = ex + y * 0.45f; mufPos[j] = (mufPos[j] + 1) % b.Length;
                        m += y * 0.2f;
                    }
                    mufLp += (m - mufLp) * kMuf;

                    // intake roar: breathy noise shaped by the intake strokes, louder under load
                    float n = Rand();
                    inLp += (n * intake - inLp) * 0.3f;
                    float fI = 2f * (float)Math.Sin(Math.PI * k.intakeHz / sr);
                    inBand2 += fI * inBand; float hi = inLp - inBand2 - inBand / 2f; inBand += fI * hi;
                    float intakeS = inBand * (0.15f + 0.5f * load);

                    // gear-change pops from sporty exhausts
                    float pop = 0f;
                    if (popsLeft > 0)
                    {
                        popT -= dt;
                        if (popT <= 0f) { pop = 1f; popsLeft--; popT = 0.05f + Math.Abs(Rand()) * 0.07f; }
                    }
                    // phone speakers can't play the deep end: high-pass the exhaust note at ~70 Hz
                    mufLp2 += (mufLp - mufLp2) * kHp;
                    // exhaust rasp: turbulent noise riding on each pulse, in the 1–3 kHz band
                    float rn = Rand() * pulse;
                    raspLp += (rn - raspLp) * 0.35f;
                    raspHp += (raspLp - raspHp) * 0.06f;
                    float rasp = (raspLp - raspHp) * k.rasp * (0.4f + 0.6f * load);
                    s = (mufLp - mufLp2) * 2.6f + rasp * 5f + intakeS * 0.6f + tick * 0.5f + pop * 0.8f * k.pops;
                }
                // remove DC, gentle saturation, volume
                dc += (s - dc) * 0.0015f;
                s -= dc;
                s = (float)Math.Tanh(s * 1.4f) * 0.75f;
                s *= vol * k.gain * (0.55f + 0.45f * load);
                if (muted) s = 0f;
                for (int c = 0; c < channels; c++) data[i * channels + c] += s;
            }
        }
    }
}
