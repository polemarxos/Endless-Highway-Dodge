using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// Car models. Bodies are lofted from cross-sections with smooth normals (glossy paint, glass,
    /// rubber trim), wheels have a tyre, sidewall and spoked alloy rim. Local frame: +Z forward, ground y = 0.
    /// Body styles 0-4 are the player's cars, 10+ are traffic.
    /// </summary>
    public static class CarArt
    {
        public const int Sedan = 10, Van = 11, Truck = 12, Bus = 13, Compact = 14;
        public static readonly int[] TrafficTypes = { Sedan, Sedan, Compact, Compact, Van, Truck, Bus };

        static readonly Color Glass = Pal.H("1B232C"), Tyre = Pal.H("1A1A1A"), Rim = Pal.H("C9CED3"), Chrome = Pal.H("E3E7EA");
        static readonly Color Trim = Pal.H("202224"), Head = new Color(1f, 0.97f, 0.88f, 0.35f), Tail = new Color(0.85f, 0.05f, 0.04f, 0.55f);
        static readonly Color Plate = Pal.H("F2F2F2");

        /// <summary>Body shape. u runs 0 (nose) .. 1 (tail).</summary>
        public class Spec
        {
            public float L = 4.2f, W = 1.8f, clear = 0.32f;
            public float nose = 0.62f, hood = 0.86f, belt = 0.92f, roof = 1.42f, deck = 0.95f, tail = 0.86f;
            public float hoodEnd = 0.3f, wsTop = 0.45f, roofEnd = 0.7f, rearBase = 0.86f;
            public float cabin = 0.8f;
            public float wheelR = 0.34f, wheelW = 0.24f, wheelF = 0.17f, wheelB = 0.82f; // wheel positions as u
            public float paintSmooth = 0.86f, paintMetal = 0.3f;
        }

        public static Spec SpecFor(int body)
        {
            switch (body)
            {
                case 0: return new Spec { L = 3.95f, W = 1.76f, nose = 0.6f, hood = 0.86f, belt = 0.94f, roof = 1.48f, deck = 1.3f, tail = 0.95f, hoodEnd = 0.25f, wsTop = 0.43f, roofEnd = 0.84f, rearBase = 0.97f, wheelF = 0.16f, wheelB = 0.84f };
                case 1: return new Spec { L = 4.45f, W = 1.82f, nose = 0.62f, hood = 0.88f, belt = 0.95f, roof = 1.46f, deck = 1.0f, tail = 0.92f, hoodEnd = 0.29f, wsTop = 0.43f, roofEnd = 0.67f, rearBase = 0.82f, wheelF = 0.17f, wheelB = 0.81f };
                case 2: return new Spec { L = 5.0f, W = 1.94f, clear = 0.45f, nose = 0.95f, hood = 1.12f, belt = 1.18f, roof = 1.86f, deck = 1.18f, tail = 1.15f, hoodEnd = 0.24f, wsTop = 0.33f, roofEnd = 0.56f, rearBase = 0.585f, wheelR = 0.42f, wheelW = 0.3f, wheelF = 0.17f, wheelB = 0.8f, cabin = 0.86f, paintSmooth = 0.78f };
                case 3: return new Spec { L = 4.4f, W = 1.92f, clear = 0.22f, nose = 0.42f, hood = 0.7f, belt = 0.76f, roof = 1.16f, deck = 0.86f, tail = 0.8f, hoodEnd = 0.36f, wsTop = 0.52f, roofEnd = 0.68f, rearBase = 0.86f, cabin = 0.74f, wheelR = 0.34f, wheelW = 0.28f, wheelF = 0.17f, wheelB = 0.8f, paintSmooth = 0.92f, paintMetal = 0.45f };
                case 4: return new Spec { L = 4.3f, W = 1.86f, clear = 0.28f, nose = 0.58f, hood = 0.82f, belt = 0.9f, roof = 1.42f, deck = 0.96f, tail = 0.94f, hoodEnd = 0.26f, wsTop = 0.4f, roofEnd = 0.66f, rearBase = 0.92f, cabin = 0.8f, paintSmooth = 0.9f, paintMetal = 0.2f };
                case Compact: return new Spec { L = 3.6f, W = 1.66f, nose = 0.62f, hood = 0.88f, belt = 0.96f, roof = 1.5f, deck = 1.34f, tail = 1.0f, hoodEnd = 0.22f, wsTop = 0.4f, roofEnd = 0.86f, rearBase = 0.97f, wheelR = 0.31f, wheelF = 0.16f, wheelB = 0.84f, paintSmooth = 0.7f, paintMetal = 0.15f };
                case Van: return new Spec { L = 4.9f, W = 1.98f, clear = 0.36f, nose = 0.75f, hood = 1.05f, belt = 1.15f, roof = 2.15f, deck = 2.05f, tail = 1.9f, hoodEnd = 0.12f, wsTop = 0.24f, roofEnd = 0.96f, rearBase = 0.99f, cabin = 0.95f, wheelR = 0.37f, wheelF = 0.15f, wheelB = 0.82f, paintSmooth = 0.65f, paintMetal = 0.1f };
                default: return new Spec { L = 4.3f, W = 1.8f, paintSmooth = 0.75f, paintMetal = 0.2f }; // sedan
            }
        }

        /// <summary>Half length and half width used for collisions.</summary>
        public static Vector2 HalfSize(int body)
        {
            switch (body)
            {
                case Truck: return new Vector2(4.6f, 1.15f);
                case Bus: return new Vector2(5.2f, 1.2f);
            }
            var s = SpecFor(body);
            return new Vector2(s.L * 0.5f, s.W * 0.5f);
        }

        // ------------------------------------------------------------------ body loft

        const int Stations = 34, Ring = 9;

        static float TopRaw(Spec s, float u)
        {
            float[] uu = { 0f, 0.035f, s.hoodEnd, s.wsTop, s.roofEnd, s.rearBase, 0.975f, 1f };
            float[] hh = { s.nose, s.hood * 0.96f, s.hood, s.roof, s.roof, s.deck, s.deck * 0.99f, s.tail };
            for (int i = 0; i < uu.Length - 1; i++)
                if (u <= uu[i + 1]) return Mathf.Lerp(hh[i], hh[i + 1], Mathf.InverseLerp(uu[i], uu[i + 1], u));
            return s.tail;
        }

        static float[] TopProfile(Spec s)
        {
            int n = Stations + 1;
            var a = new float[n];
            for (int i = 0; i < n; i++) a[i] = TopRaw(s, i / (float)Stations);
            // soften the corners (windscreen base, roof edges)
            for (int pass = 0; pass < 2; pass++)
            {
                var b = (float[])a.Clone();
                for (int i = 1; i < n - 1; i++) b[i] = (a[i - 1] + a[i] * 2f + a[i + 1]) * 0.25f;
                a = b;
            }
            return a;
        }

        static Vector3[] Section(Spec s, float u, float top, float z)
        {
            float end = Mathf.Abs(u * 2f - 1f);
            float w = s.W * 0.5f * (1f - 0.07f * Mathf.Pow(end, 6f));
            float clear = s.clear + 0.1f * Mathf.Pow(end, 8f);
            float bt = Mathf.Min(s.belt, top - 0.04f);
            float k = Mathf.SmoothStep(0f, 1f, (top - s.belt) / 0.28f); // 0 hood/boot, 1 cabin
            float cw = w * s.cabin;
            var p = new Vector3[Ring];
            p[0] = new Vector3(0, clear, z);
            p[1] = new Vector3(w * 0.86f, clear, z);
            p[2] = new Vector3(w * 0.985f, clear + 0.1f, z);
            p[3] = new Vector3(w, clear + (bt - clear) * 0.55f, z);
            p[4] = new Vector3(w * 0.975f, bt, z);
            Vector3 h5 = new Vector3(w * 0.94f, bt + (top - bt) * 0.55f, z), c5 = new Vector3(Mathf.Lerp(w * 0.95f, cw, 0.55f), bt + (top - bt) * 0.42f, z);
            Vector3 h6 = new Vector3(w * 0.82f, top - 0.012f, z), c6 = new Vector3(cw, top - (top - bt) * 0.1f, z);
            Vector3 h7 = new Vector3(w * 0.45f, top, z), c7 = new Vector3(cw * 0.72f, top - 0.008f, z);
            p[5] = Vector3.Lerp(h5, c5, k);
            p[6] = Vector3.Lerp(h6, c6, k);
            p[7] = Vector3.Lerp(h7, c7, k);
            p[8] = new Vector3(0, top, z);
            return p;
        }

        static void Body(MB mb, Spec s, Color paint, int bodyKind)
        {
            var top = TopProfile(s);
            var P = new Vector3[Stations + 1][];
            for (int i = 0; i <= Stations; i++)
            {
                float u = i / (float)Stations;
                P[i] = Section(s, u, top[i], s.L * 0.5f - u * s.L);
            }
            // smooth normals from the grid
            var N = new Vector3[Stations + 1][];
            for (int i = 0; i <= Stations; i++)
            {
                N[i] = new Vector3[Ring];
                for (int r = 0; r < Ring; r++)
                {
                    Vector3 tz = P[Mathf.Min(i + 1, Stations)][r] - P[Mathf.Max(i - 1, 0)][r];
                    Vector3 tr = P[i][Mathf.Min(r + 1, Ring - 1)] - P[i][Mathf.Max(r - 1, 0)];
                    Vector3 nn = Vector3.Cross(tr, tz).normalized;
                    Vector3 c = new Vector3(0, (s.clear + top[i]) * 0.5f, P[i][r].z);
                    Vector3 outw = P[i][r] - c;
                    if (r == 0) outw = Vector3.down;
                    if (r == Ring - 1) outw = Vector3.up;
                    if (Vector3.Dot(nn, outw) < 0) nn = -nn;
                    if (r == 0) nn = Vector3.down;
                    if (r == Ring - 1) nn = new Vector3(0, nn.y, nn.z).normalized;
                    N[i][r] = nn;
                }
            }

            float midCabin = (s.wsTop + s.roofEnd) * 0.5f;
            for (int i = 0; i < Stations; i++)
            {
                float u = (i + 0.5f) / Stations;
                float tp = (top[i] + top[i + 1]) * 0.5f;
                bool cabinHere = tp > s.belt + 0.14f;
                for (int r = 0; r < Ring - 1; r++)
                {
                    Vector3 a = P[i][r], b = P[i][r + 1], c = P[i + 1][r], d = P[i + 1][r + 1];
                    Vector3 cen = (a + b + c + d) * 0.25f;
                    Color col = paint; int mat = 0;
                    if (cabinHere && cen.y > s.belt + 0.03f)
                    {
                        bool roofPanel = r >= 6 && u > s.wsTop + 0.015f && u < s.roofEnd - 0.015f;
                        bool pillar = r >= 4 && r <= 6 && (Mathf.Abs(u - midCabin) < 0.012f || Mathf.Abs(u - s.wsTop) < 0.012f && r <= 5);
                        if (!roofPanel && !pillar) { col = Glass; mat = 1; }
                        if (bodyKind == Van && u > s.wsTop + 0.05f && r <= 6 && !roofPanel) { col = paint; mat = 0; } // panel van: no rear side glass
                    }
                    if (r == 0 || cen.y < s.clear + 0.1f) { col = Trim; mat = 2; }
                    if (mat == 0) mb.Mat(s.paintSmooth, s.paintMetal);
                    else if (mat == 1) mb.Mat(0.96f, 0.15f);
                    else mb.Mat(0.25f, 0f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 X(Vector3 v) => new Vector3(v.x * side, v.y, v.z);
                        Vector3 NX(Vector3 v) => new Vector3(v.x * side, v.y, v.z);
                        mb.TriN(Matrix4x4.identity, X(a), X(b), X(c), NX(N[i][r]), NX(N[i][r + 1]), NX(N[i + 1][r]), col);
                        mb.TriN(Matrix4x4.identity, X(b), X(d), X(c), NX(N[i][r + 1]), NX(N[i + 1][r + 1]), NX(N[i + 1][r]), col);
                    }
                }
            }
            // nose and tail caps
            mb.Mat(s.paintSmooth, s.paintMetal);
            foreach (int i in new[] { 0, Stations })
            {
                Vector3 dir = i == 0 ? Vector3.forward : Vector3.back;
                Vector3 cen = new Vector3(0, (s.clear + top[i]) * 0.5f, P[i][0].z);
                for (int side = -1; side <= 1; side += 2)
                    for (int r = 0; r < Ring - 1; r++)
                    {
                        Vector3 a = P[i][r], b = P[i][r + 1];
                        a.x *= side; b.x *= side;
                        mb.Tri(Matrix4x4.identity, cen, a, b, paint, dir);
                    }
            }

            // details: lights, grille, bumpers, mirrors, plate
            float zf = s.L * 0.5f, zb = -s.L * 0.5f, w = s.W * 0.5f;
            mb.Mat(0.9f, 0f);
            float hy = s.nose - 0.12f;
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(-(w - 0.33f), hy, zf - 0.04f), Quaternion.identity, Vector3.one), new Vector3(0.42f, 0.13f, 0.12f), Head);
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(w - 0.33f, hy, zf - 0.04f), Quaternion.identity, Vector3.one), new Vector3(0.42f, 0.13f, 0.12f), Head);
            float ty = Mathf.Min(s.tail - 0.14f, s.belt - 0.05f);
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(-(w - 0.3f), ty, zb + 0.04f), Quaternion.identity, Vector3.one), new Vector3(0.4f, 0.12f, 0.12f), Tail);
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(w - 0.3f, ty, zb + 0.04f), Quaternion.identity, Vector3.one), new Vector3(0.4f, 0.12f, 0.12f), Tail);
            mb.Mat(0.35f, 0f);
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, s.clear + 0.2f, zf - 0.02f), Quaternion.identity, Vector3.one), new Vector3(w * 0.9f, 0.16f, 0.1f), Trim);
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, s.clear + 0.1f, zf - 0.05f), Quaternion.identity, Vector3.one), new Vector3(w * 1.9f, 0.18f, 0.16f), Trim);
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, s.clear + 0.1f, zb + 0.05f), Quaternion.identity, Vector3.one), new Vector3(w * 1.9f, 0.18f, 0.16f), Trim);
            mb.Mat(0.6f, 0f);
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, s.clear + 0.3f, zb + 0.005f), Quaternion.identity, Vector3.one), new Vector3(0.52f, 0.12f, 0.03f), Plate);
            if (top[Stations / 2] > s.belt + 0.2f)
            {
                float mz = s.L * 0.5f - s.hoodEnd * s.L - 0.05f;
                mb.Mat(s.paintSmooth, s.paintMetal);
                for (int sd = -1; sd <= 1; sd += 2)
                    Kit.Box(mb, Matrix4x4.TRS(new Vector3(sd * (w + 0.02f), s.belt + 0.07f, mz - 0.12f), Quaternion.identity, Vector3.one), new Vector3(0.12f, 0.1f, 0.16f), paint);
            }
            mb.Mat(0.12f);
        }

        // ------------------------------------------------------------------ wheels

        /// <summary>A wheel centred at the origin, axle along X, outer face toward +X (side = 1) or -X (side = -1).</summary>
        public static void Wheel(MB mb, Matrix4x4 m, float r, float w, int side)
        {
            var rot = Quaternion.Euler(0, 0, side > 0 ? -90f : 90f);
            var basis = m * Matrix4x4.TRS(new Vector3(-side * w * 0.5f, 0, 0), rot, Vector3.one); // local +Y = outward axle
            int sides = 20;
            mb.Mat(0.18f);
            Kit.Tube(mb, basis, sides, r, r, w, Tyre, false);
            // sidewalls (rounded shoulder) and inner face
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Vector3 o0 = d0 * r + Vector3.up * w, o1 = d1 * r + Vector3.up * w;
                Vector3 s0 = d0 * r * 0.93f + Vector3.up * (w + 0.03f), s1 = d1 * r * 0.93f + Vector3.up * (w + 0.03f);
                Vector3 i0 = d0 * r * 0.7f + Vector3.up * (w + 0.02f), i1 = d1 * r * 0.7f + Vector3.up * (w + 0.02f);
                Vector3 n0 = (d0 + Vector3.up).normalized, n1 = (d1 + Vector3.up).normalized;
                mb.TriN(basis, o0, o1, s0, d0, d1, n0, Tyre);
                mb.TriN(basis, o1, s1, s0, d1, n1, n0, Tyre);
                mb.Tri(basis, s0, s1, i0, Tyre, Vector3.up);
                mb.Tri(basis, s1, i1, i0, Tyre, Vector3.up);
                mb.Tri(basis, Vector3.zero, d0 * r, d1 * r, Tyre, Vector3.down);
            }
            // alloy rim: dish, 5 spokes, hub
            mb.Mat(0.8f, 1f);
            float rr = r * 0.7f;
            Kit.Tube(mb, basis * Matrix4x4.Translate(Vector3.up * (w - 0.04f)), 16, rr, rr, 0.04f, Pal.H("6F757B"), true);
            Kit.Tube(mb, basis * Matrix4x4.Translate(Vector3.up * (w + 0.0f)), 16, rr, rr * 0.94f, 0.025f, Rim, false);
            for (int k = 0; k < 5; k++)
            {
                float a = k * 72f;
                var sm = basis * Matrix4x4.TRS(new Vector3(0, w + 0.012f, 0), Quaternion.Euler(0, a, 0), Vector3.one);
                Kit.Box(mb, sm * Matrix4x4.Translate(new Vector3(rr * 0.5f, 0, 0)), new Vector3(rr * 0.9f, 0.03f, rr * 0.2f), Rim);
            }
            Kit.Tube(mb, basis * Matrix4x4.Translate(Vector3.up * w), 10, rr * 0.22f, rr * 0.18f, 0.05f, Chrome, true);
            mb.Mat(0.12f);
        }

        public struct WheelSet { public float r, w, front, back, track; }

        public static WheelSet Wheels(int body)
        {
            var s = SpecFor(body);
            return new WheelSet
            {
                r = s.wheelR, w = s.wheelW,
                front = s.L * 0.5f - s.wheelF * s.L, back = s.L * 0.5f - s.wheelB * s.L,
                track = s.W * 0.5f - s.wheelW * 0.45f,
            };
        }

        // ------------------------------------------------------------------ public builders

        /// <summary>Builds a car into mb. Wheels are left out when withWheels is false (the player's spin separately).</summary>
        public static void Build(MB mb, int body, Color paint, bool withWheels = true)
        {
            if (body == Truck) { BuildTruck(mb, paint); return; }
            if (body == Bus) { BuildBus(mb, paint); return; }
            var s = SpecFor(body);
            Body(mb, s, paint, body);
            float w = s.W * 0.5f;
            if (body == 1)
            {
                // taxi sign + chequer stripe
                mb.Mat(0.6f);
                float rz = s.L * 0.5f - (s.wsTop + s.roofEnd) * 0.5f * s.L;
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, s.roof + 0.1f, rz), Quaternion.identity, Vector3.one), new Vector3(0.72f, 0.2f, 0.32f), new Color(1f, 0.98f, 0.9f, 0.6f));
                for (int k = 0; k < 10; k++)
                    for (int sd = -1; sd <= 1; sd += 2)
                        Kit.Box(mb, Matrix4x4.TRS(new Vector3(sd * (w + 0.005f), s.belt - 0.12f, s.L * 0.3f - k * 0.26f), Quaternion.identity, Vector3.one), new Vector3(0.01f, 0.09f, 0.13f), k % 2 == 0 ? Trim : Color.white);
            }
            if (body == 2)
            {
                // open bed
                mb.Mat(0.3f);
                float z0 = s.L * 0.5f - s.rearBase * s.L - 0.05f, z1 = -s.L * 0.5f + 0.12f;
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, s.belt - 0.02f, (z0 + z1) * 0.5f), Quaternion.identity, Vector3.one), new Vector3(s.W - 0.24f, 0.06f, z0 - z1), Trim);
                mb.Mat(0.85f, 1f);
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, s.clear + 0.12f, s.L * 0.5f - 0.03f), Quaternion.identity, Vector3.one), new Vector3(s.W * 0.96f, 0.2f, 0.12f), Chrome);
            }
            if (body == 3)
            {
                // rear wing
                mb.Mat(0.5f, 0.2f);
                float z = -s.L * 0.5f + 0.22f;
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, s.deck + 0.2f, z), Quaternion.identity, Vector3.one), new Vector3(s.W * 0.92f, 0.05f, 0.34f), Trim);
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(-0.55f, s.deck + 0.1f, z), Quaternion.identity, Vector3.one), new Vector3(0.06f, 0.2f, 0.16f), Trim);
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(0.55f, s.deck + 0.1f, z), Quaternion.identity, Vector3.one), new Vector3(0.06f, 0.2f, 0.16f), Trim);
            }
            if (body == 4)
            {
                // light bars front and back
                mb.Mat(0.9f);
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, s.nose - 0.06f, s.L * 0.5f - 0.02f), Quaternion.identity, Vector3.one), new Vector3(s.W * 0.8f, 0.04f, 0.06f), new Color(0.85f, 0.97f, 1f, 0.4f));
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, s.tail - 0.1f, -s.L * 0.5f + 0.02f), Quaternion.identity, Vector3.one), new Vector3(s.W * 0.86f, 0.05f, 0.06f), Tail);
            }
            if (withWheels)
            {
                var ws = Wheels(body);
                foreach (float z in new[] { ws.front, ws.back })
                    for (int sd = -1; sd <= 1; sd += 2)
                        Wheel(mb, Matrix4x4.Translate(new Vector3(sd * ws.track, ws.r, z)), ws.r, ws.w, sd);
            }
        }

        static void BoxM(MB mb, Vector3 c, Vector3 size, Color col, float smooth, float metal = 0f)
        {
            mb.Mat(smooth, metal);
            Kit.Box(mb, Matrix4x4.Translate(c), size, col);
        }

        static void BuildTruck(MB mb, Color paint)
        {
            BoxM(mb, new Vector3(0, 1.45f, 3.45f), new Vector3(2.3f, 2.1f, 1.9f), paint, 0.8f, 0.25f); // cab
            BoxM(mb, new Vector3(0, 2.75f, 3.2f), new Vector3(2.2f, 0.5f, 1.4f), paint, 0.8f, 0.25f); // roof fairing
            BoxM(mb, new Vector3(0, 1.85f, 4.41f), new Vector3(2.1f, 0.8f, 0.04f), Glass, 0.96f, 0.15f);
            BoxM(mb, new Vector3(0, 0.95f, 4.42f), new Vector3(1.5f, 0.6f, 0.04f), Chrome, 0.85f, 1f); // grille
            BoxM(mb, new Vector3(0, 0.5f, 4.45f), new Vector3(2.3f, 0.3f, 0.15f), Trim, 0.3f);
            BoxM(mb, new Vector3(0, 2.0f, -0.95f), new Vector3(2.44f, 2.8f, 7.0f), Pal.H("EEF1F3"), 0.55f, 0.1f); // trailer
            BoxM(mb, new Vector3(-1.225f, 2.0f, -0.95f), new Vector3(0.01f, 1.0f, 6.0f), paint, 0.7f, 0.2f);
            BoxM(mb, new Vector3(1.225f, 2.0f, -0.95f), new Vector3(0.01f, 1.0f, 6.0f), paint, 0.7f, 0.2f);
            BoxM(mb, new Vector3(0, 0.55f, -0.95f), new Vector3(2.2f, 0.18f, 7.0f), Trim, 0.3f);
            BoxM(mb, new Vector3(0, 1.0f, -4.47f), new Vector3(2.4f, 0.12f, 0.06f), Trim, 0.3f);
            mb.Mat(0.9f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(-1.0f, 0.85f, -4.46f)), new Vector3(0.3f, 0.14f, 0.06f), Tail);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(1.0f, 0.85f, -4.46f)), new Vector3(0.3f, 0.14f, 0.06f), Tail);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(-0.85f, 0.8f, 4.44f)), new Vector3(0.36f, 0.16f, 0.06f), Head);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0.85f, 0.8f, 4.44f)), new Vector3(0.36f, 0.16f, 0.06f), Head);
            foreach (float z in new[] { 3.6f, 1.7f, -3.2f, -4.2f })
                for (int sd = -1; sd <= 1; sd += 2)
                    Wheel(mb, Matrix4x4.Translate(new Vector3(sd * 1.02f, 0.5f, z)), 0.5f, 0.34f, sd);
            mb.Mat(0.12f);
        }

        static void BuildBus(MB mb, Color paint)
        {
            BoxM(mb, new Vector3(0, 1.8f, 0), new Vector3(2.5f, 3.0f, 10.4f), paint, 0.8f, 0.2f);
            BoxM(mb, new Vector3(-1.252f, 2.35f, 0.2f), new Vector3(0.01f, 0.9f, 9.2f), Glass, 0.96f, 0.15f);
            BoxM(mb, new Vector3(1.252f, 2.35f, 0.2f), new Vector3(0.01f, 0.9f, 9.2f), Glass, 0.96f, 0.15f);
            BoxM(mb, new Vector3(0, 2.1f, 5.205f), new Vector3(2.3f, 1.5f, 0.01f), Glass, 0.96f, 0.15f);
            BoxM(mb, new Vector3(0, 2.4f, -5.205f), new Vector3(2.0f, 0.8f, 0.01f), Glass, 0.96f, 0.15f);
            BoxM(mb, new Vector3(0, 0.55f, 0), new Vector3(2.52f, 0.3f, 10.42f), Trim, 0.3f);
            mb.Mat(0.9f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(-1.0f, 0.95f, -5.2f)), new Vector3(0.3f, 0.2f, 0.06f), Tail);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(1.0f, 0.95f, -5.2f)), new Vector3(0.3f, 0.2f, 0.06f), Tail);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(-0.9f, 0.9f, 5.2f)), new Vector3(0.36f, 0.18f, 0.06f), Head);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0.9f, 0.9f, 5.2f)), new Vector3(0.36f, 0.18f, 0.06f), Head);
            foreach (float z in new[] { 3.6f, -3.4f })
                for (int sd = -1; sd <= 1; sd += 2)
                    Wheel(mb, Matrix4x4.Translate(new Vector3(sd * 1.08f, 0.52f, z)), 0.52f, 0.34f, sd);
            mb.Mat(0.12f);
        }

        /// <summary>Soft glow quads: tail lights, and headlight beams on the road (night).</summary>
        public static void Glows(MB mb, int body, bool headBeams)
        {
            var hs = HalfSize(body);
            float hw = hs.y - 0.3f, back = -hs.x - 0.06f, front = hs.x + 0.05f;
            float ty = body == Truck ? 0.85f : body == Bus ? 0.95f : Mathf.Min(SpecFor(body).tail - 0.14f, SpecFor(body).belt - 0.05f);
            Color tail = new Color(1f, 0.08f, 0.04f, 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 c = new Vector3(s * hw, ty, back);
                for (int k = 0; k < 8; k++)
                {
                    float a0 = k * Mathf.PI / 4f, a1 = (k + 1) * Mathf.PI / 4f;
                    mb.Tri(Matrix4x4.identity, c, c + new Vector3(Mathf.Cos(a0) * 0.55f, Mathf.Sin(a0) * 0.35f, 0), c + new Vector3(Mathf.Cos(a1) * 0.55f, Mathf.Sin(a1) * 0.35f, 0), tail, Vector3.back);
                }
                if (!headBeams) continue;
                Vector3 h = new Vector3(s * hw, 0.04f, front);
                Color beam = new Color(1f, 0.95f, 0.8f, 0.16f);
                mb.Tri(Matrix4x4.identity, h + new Vector3(-0.3f, 0, 0), h + new Vector3(0.3f, 0, 0), h + new Vector3(s * 1.8f, 0, 26f), beam, Vector3.up);
                mb.Tri(Matrix4x4.identity, h + new Vector3(-0.3f, 0, 0), h + new Vector3(s * 1.8f, 0, 26f), h + new Vector3(-s * 1.5f, 0, 24f), beam, Vector3.up);
            }
        }

        // ------------------------------------------------------------------ first-person cockpit

        /// <summary>Driver's view: dashboard, hood, A-pillars, roof edge and mirror. Steering wheel is separate.</summary>
        public static void Cockpit(MB mb, int body, Color paint, out Vector3 eye, out Vector3 wheelPos)
        {
            var s = SpecFor(body);
            float zf = s.L * 0.5f;
            float wsBaseZ = zf - s.hoodEnd * s.L, wsTopZ = zf - s.wsTop * s.L;
            float w = s.W * 0.5f, cw = w * s.cabin;
            eye = new Vector3(-0.36f, s.belt + 0.47f, wsTopZ - 0.85f);
            wheelPos = new Vector3(-0.36f, s.belt - 0.02f, eye.z + 0.5f);

            // hood: lofted top surface in front of the windscreen
            var top = TopProfile(s);
            mb.Mat(s.paintSmooth, s.paintMetal);
            int iEnd = Mathf.RoundToInt(s.hoodEnd * Stations);
            for (int i = 0; i < iEnd; i++)
            {
                var a = Section(s, i / (float)Stations, top[i], zf - i / (float)Stations * s.L);
                var b = Section(s, (i + 1) / (float)Stations, top[i + 1], zf - (i + 1) / (float)Stations * s.L);
                for (int r = 4; r < Ring - 1; r++)
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        Vector3 X(Vector3 v) => new Vector3(v.x * sd, v.y, v.z);
                        Vector3 n = Vector3.up + new Vector3(sd * (r < 6 ? 0.8f : 0.1f), 0, 0.15f);
                        mb.TriN(Matrix4x4.identity, X(a[r]), X(a[r + 1]), X(b[r]), n, n, n, paint);
                        mb.TriN(Matrix4x4.identity, X(a[r + 1]), X(b[r + 1]), X(b[r]), n, n, n, paint);
                    }
            }
            // dashboard
            Color dash = Pal.H("26282B"), dash2 = Pal.H("34373B");
            mb.Mat(0.25f);
            float dz0 = wsBaseZ + 0.05f, dz1 = wheelPos.z + 0.12f;
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, s.belt - 0.16f, (dz0 + dz1) * 0.5f)), new Vector3(cw * 2f, 0.2f, dz0 - dz1), dash);
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, s.belt - 0.05f, (dz0 + dz1) * 0.5f + 0.05f), Quaternion.Euler(-4, 0, 0), Vector3.one), new Vector3(cw * 2f, 0.03f, dz0 - dz1 - 0.1f), dash2);
            // instrument binnacle with two glowing dials
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(eye.x, s.belt + 0.0f, wheelPos.z + 0.24f)), new Vector3(0.38f, 0.08f, 0.16f), dash);
            mb.Mat(0.9f);
            for (int g = -1; g <= 1; g += 2)
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(eye.x + g * 0.09f, s.belt - 0.005f, wheelPos.z + 0.155f), Quaternion.Euler(-20, 0, 0), Vector3.one), new Vector3(0.13f, 0.065f, 0.01f), new Color(0.35f, 0.75f, 1f, 0.55f));
            // A-pillars, roof header, door tops
            mb.Mat(0.3f);
            float roofY = s.roof - 0.04f;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Vector3 p0 = new Vector3(sd * (w * 0.93f), s.belt + 0.02f, wsBaseZ), p1 = new Vector3(sd * cw * 0.95f, roofY, wsTopZ);
                Vector3 mid = (p0 + p1) * 0.5f, dir = p1 - p0;
                Kit.Box(mb, Matrix4x4.TRS(mid, Quaternion.LookRotation(dir), Vector3.one), new Vector3(0.07f, 0.06f, dir.magnitude), Trim);
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (w * 0.9f), s.belt + 0.02f, eye.z)), new Vector3(0.12f, 0.12f, 2.2f), dash);
            }
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, roofY + 0.02f, wsTopZ - 0.6f)), new Vector3(cw * 2f, 0.06f, 1.3f), Pal.H("3B3E42"));
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0.05f, roofY - 0.08f, wsTopZ - 0.05f)), new Vector3(0.26f, 0.07f, 0.03f), Trim); // mirror
            mb.Mat(0.12f);
        }

        public static Mesh SteeringWheel()
        {
            var mb = new MB();
            mb.Mat(0.35f);
            Color c = Pal.H("1E1F21");
            int n = 18; float R = 0.19f, t = 0.022f;
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n;
                var m = Matrix4x4.TRS(Quaternion.Euler(0, 0, a) * new Vector3(R, 0, 0), Quaternion.Euler(0, 0, a), Vector3.one);
                Kit.Box(mb, m, new Vector3(t * 2f, 2f * Mathf.PI * R / n + 0.01f, t * 2f), c);
            }
            Kit.Box(mb, Matrix4x4.identity, new Vector3(R * 2f, 0.04f, 0.03f), c);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, -R * 0.5f, 0)), new Vector3(0.04f, R, 0.03f), c);
            mb.Mat(0.8f, 1f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0, -0.02f)), new Vector3(0.1f, 0.08f, 0.03f), Pal.H("8A9096"));
            return mb.Build("steering");
        }
    }
}
