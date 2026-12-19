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
        public const int Muscle = 5, Suv = 6, Super = 7, Interceptor = 8;
        public const int Sedan = 10, Van = 11, Truck = 12, Bus = 13, Compact = 14;
        public const int Moto = 15, Police = 16, SportsT = 17, Tractor = 18, Tanker = 19, SuvT = 20, PickupT = 21, Ambulance = 22, MuscleT = 23;
        /// <summary>Weighted traffic mix. Rare ones (police, ambulance, tractor) are added by events or difficulty.</summary>
        public static readonly int[] TrafficTypes = { Sedan, Sedan, Sedan, Compact, Compact, Van, Truck, Bus, Moto, SportsT, SuvT, SuvT, PickupT, Tanker, MuscleT, Tractor, Police };

        /// <summary>Optional looks for the player's car.</summary>
        public class Custom
        {
            public int rim, rimColor, spoiler, livery, number = 7;
            public Color second = Color.white;
            public Color[] flame;   // seasonal flame colours
            public bool topper;     // a roof topper is fitted: leave the roof clear (no taxi sign)
            public static readonly Color[] Base = { Pal.H("C9CED3"), Pal.H("1E1F22"), Pal.H("D4AF37"), Pal.H("B87333"), Pal.H("F4F8FB") }; // 4 = chrome (mastery 10)
            public static readonly Color[] RimColors = Join(Base, Cosmetics.ExtraRims()); // 5+ = seasonal
            static Color[] Join(Color[] a, Color[] b) { var r = new Color[a.Length + b.Length]; a.CopyTo(r, 0); b.CopyTo(r, a.Length); return r; }
        }

        /// <summary>Traffic types that share a body shape with a player car.</summary>
        static int ShapeOf(int body)
        {
            switch (body)
            {
                case Police: return Interceptor;
                case SportsT: return 3;
                case SuvT: return Suv;
                case PickupT: return 2;
                case Ambulance: return Van;
                case MuscleT: return Muscle;
                default: return body;
            }
        }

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
            body = ShapeOf(body);
            switch (body)
            {
                case Muscle: return new Spec { L = 4.75f, W = 1.96f, clear = 0.26f, nose = 0.66f, hood = 0.92f, belt = 0.98f, roof = 1.36f, deck = 1.0f, tail = 0.96f, hoodEnd = 0.38f, wsTop = 0.5f, roofEnd = 0.68f, rearBase = 0.84f, cabin = 0.8f, wheelR = 0.37f, wheelW = 0.3f, wheelF = 0.16f, wheelB = 0.8f, paintSmooth = 0.9f, paintMetal = 0.35f };
                case Suv: return new Spec { L = 4.75f, W = 2.0f, clear = 0.46f, nose = 0.95f, hood = 1.14f, belt = 1.22f, roof = 1.84f, deck = 1.76f, tail = 1.25f, hoodEnd = 0.22f, wsTop = 0.36f, roofEnd = 0.9f, rearBase = 0.975f, cabin = 0.9f, wheelR = 0.42f, wheelW = 0.3f, wheelF = 0.16f, wheelB = 0.82f, paintSmooth = 0.8f, paintMetal = 0.25f };
                case Super: return new Spec { L = 4.55f, W = 2.02f, clear = 0.17f, nose = 0.36f, hood = 0.6f, belt = 0.7f, roof = 1.1f, deck = 0.9f, tail = 0.88f, hoodEnd = 0.33f, wsTop = 0.5f, roofEnd = 0.6f, rearBase = 0.8f, cabin = 0.68f, wheelR = 0.35f, wheelW = 0.32f, wheelF = 0.16f, wheelB = 0.81f, paintSmooth = 0.94f, paintMetal = 0.5f };
                case Interceptor: return new Spec { L = 4.6f, W = 1.88f, nose = 0.64f, hood = 0.9f, belt = 0.97f, roof = 1.48f, deck = 1.02f, tail = 0.95f, hoodEnd = 0.29f, wsTop = 0.43f, roofEnd = 0.67f, rearBase = 0.82f, wheelR = 0.36f, wheelF = 0.17f, wheelB = 0.81f, paintSmooth = 0.85f, paintMetal = 0.2f };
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
                case Tanker: return new Vector2(4.6f, 1.15f);
                case Bus: return new Vector2(5.2f, 1.2f);
                case Moto: return new Vector2(1.1f, 0.45f);
                case Tractor: return new Vector2(1.9f, 1.05f);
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

        static void Body(MB mb, Spec s, Color paint, int bodyKind, Custom cu = null)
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
                        else if (roofPanel && cu != null && cu.livery == 4) col = cu.second;
                        if (bodyKind == Ambulance && r <= 5 && u > s.wsTop + 0.05f && !roofPanel) { col = paint; mat = 0; }
                        if ((bodyKind == Van || bodyKind == Ambulance) && u > s.wsTop + 0.05f && r <= 6 && !roofPanel) { col = paint; mat = 0; } // panel van: no rear side glass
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
                {
                    // stalk from the door, housing angled slightly back, dark glass facing the rear
                    Kit.Box(mb, Matrix4x4.TRS(new Vector3(sd * (w - 0.03f), s.belt + 0.03f, mz - 0.08f), Quaternion.identity, Vector3.one), new Vector3(0.14f, 0.035f, 0.05f), Trim);
                    var rot = Quaternion.Euler(0f, sd * 12f, 0f);
                    var hp = new Vector3(sd * (w + 0.07f), s.belt + 0.08f, mz - 0.09f);
                    Kit.Box(mb, Matrix4x4.TRS(hp, rot, Vector3.one), new Vector3(0.15f, 0.095f, 0.06f), paint);
                    Kit.Box(mb, Matrix4x4.TRS(hp + rot * new Vector3(0f, 0f, -0.032f), rot, Vector3.one), new Vector3(0.125f, 0.075f, 0.01f), Pal.H("1C2530"));
                }
            }
            mb.Mat(0.12f);
        }

        // ------------------------------------------------------------------ wheels

        /// <summary>A wheel centred at the origin, axle along X, outer face toward +X (side = 1) or -X (side = -1).</summary>
        public static void Wheel(MB mb, Matrix4x4 m, float r, float w, int side, int style = 0, int rimColor = 0)
        {
            Color rimCol = Custom.RimColors[Mathf.Clamp(rimColor, 0, Custom.RimColors.Length - 1)];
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
            // alloy rim: dish, spokes by style, hub
            mb.Mat(rimColor == 1 ? 0.6f : 0.82f, 1f);
            float rr = r * 0.7f;
            Kit.Tube(mb, basis * Matrix4x4.Translate(Vector3.up * (w - 0.04f)), 18, rr, rr, 0.04f, rimCol * 0.55f, true);
            Kit.Tube(mb, basis * Matrix4x4.Translate(Vector3.up * w), 18, rr, rr * 0.94f, 0.025f, style == 3 ? Chrome : rimCol, false);
            switch (style)
            {
                case 1: // multi-spoke mesh
                    for (int k = 0; k < 10; k++)
                    {
                        var sm = basis * Matrix4x4.TRS(new Vector3(0, w + 0.012f, 0), Quaternion.Euler(0, k * 36f, 0), Vector3.one);
                        Kit.Box(mb, sm * Matrix4x4.Translate(new Vector3(rr * 0.5f, 0, 0)), new Vector3(rr * 0.92f, 0.025f, rr * 0.07f), rimCol);
                    }
                    break;
                case 2: // turbine: solid dish with vents
                    Kit.Tube(mb, basis * Matrix4x4.Translate(Vector3.up * (w + 0.005f)), 18, rr * 0.92f, rr * 0.3f, 0.03f, rimCol, false);
                    for (int k = 0; k < 8; k++)
                    {
                        var sm = basis * Matrix4x4.TRS(new Vector3(0, w + 0.03f, 0), Quaternion.Euler(0, k * 45f + 15f, 0), Vector3.one);
                        Kit.Box(mb, sm * Matrix4x4.Translate(new Vector3(rr * 0.62f, 0, 0)), new Vector3(rr * 0.42f, 0.012f, rr * 0.1f), rimCol * 0.5f);
                    }
                    break;
                case 3: // deep dish: chrome lip, 6 spokes set back
                    for (int k = 0; k < 6; k++)
                    {
                        var sm = basis * Matrix4x4.TRS(new Vector3(0, w - 0.01f, 0), Quaternion.Euler(0, k * 60f, 0), Vector3.one);
                        Kit.Box(mb, sm * Matrix4x4.Translate(new Vector3(rr * 0.42f, 0, 0)), new Vector3(rr * 0.75f, 0.03f, rr * 0.16f), rimCol);
                    }
                    break;
                default: // 5 spokes
                    for (int k = 0; k < 5; k++)
                    {
                        var sm = basis * Matrix4x4.TRS(new Vector3(0, w + 0.012f, 0), Quaternion.Euler(0, k * 72f, 0), Vector3.one);
                        Kit.Box(mb, sm * Matrix4x4.Translate(new Vector3(rr * 0.5f, 0, 0)), new Vector3(rr * 0.9f, 0.03f, rr * 0.2f), rimCol);
                    }
                    break;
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
        public static void Build(MB mb, int body, Color paint, bool withWheels = true, Custom cu = null)
        {
            if (body == Truck) { BuildTruck(mb, paint, false); return; }
            if (body == Tanker) { BuildTruck(mb, paint, true); return; }
            if (body == Bus) { BuildBus(mb, paint); return; }
            if (body == Moto) { BuildMoto(mb, paint); return; }
            if (body == Tractor) { BuildTractor(mb, paint); return; }
            if (body == Police) paint = Pal.H("F5F5F5");
            if (body == Ambulance) paint = Pal.H("F7F7F2");
            var s = SpecFor(body);
            Body(mb, s, paint, body, cu);
            float w = s.W * 0.5f;
            Extras(mb, body, s, paint);
            if (cu != null) Decorate(mb, body, s, paint, cu);
            if (body == 1)
            {
                // taxi sign + chequer stripe
                mb.Mat(0.6f);
                float rz = s.L * 0.5f - (s.wsTop + s.roofEnd) * 0.5f * s.L;
                if (cu == null || !cu.topper) Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, s.roof + 0.1f, rz), Quaternion.identity, Vector3.one), new Vector3(0.72f, 0.2f, 0.32f), new Color(1f, 0.98f, 0.9f, 0.6f));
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
                        Wheel(mb, Matrix4x4.Translate(new Vector3(sd * ws.track, ws.r, z)), ws.r, ws.w, sd, cu != null ? cu.rim : 0, cu != null ? cu.rimColor : 0);
            }
        }

        /// <summary>Where a roof topper sits: the middle of the roof, on top of any light bar or rails.</summary>
        public static Vector3 TopperAnchor(int body)
        {
            var s = SpecFor(body);
            int b = ShapeOf(body);
            float lift = b == Suv || b == SuvT ? 0.07f : 0f;
            // police cars keep their light bar: the topper sits on the roof just behind it
            float back = b == Interceptor || b == Police ? -0.42f : 0f;
            return new Vector3(0, s.roof - 0.01f + lift, RoofZ(s) + back);
        }

        public static float RoofZ(Spec s) => s.L * 0.5f - (s.wsTop + s.roofEnd) * 0.5f * s.L;

        /// <summary>Body-specific details for the newer cars and traffic.</summary>
        static void Extras(MB mb, int body, Spec s, Color paint)
        {
            float w = s.W * 0.5f, zf = s.L * 0.5f, zb = -s.L * 0.5f;
            switch (body)
            {
                case Muscle: case MuscleT:
                    mb.Mat(s.paintSmooth, s.paintMetal); // hood scoop
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, s.hood + 0.05f, zf - s.hoodEnd * s.L * 0.55f)), new Vector3(0.5f, 0.1f, 0.6f), paint);
                    mb.Mat(0.3f);
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, s.hood + 0.06f, zf - s.hoodEnd * s.L * 0.55f + 0.31f)), new Vector3(0.4f, 0.06f, 0.02f), Trim);
                    mb.Mat(0.85f, 1f); // twin exhausts
                    for (int sd = -1; sd <= 1; sd += 2)
                        Kit.Tube(mb, Matrix4x4.TRS(new Vector3(sd * 0.45f, s.clear + 0.06f, zb + 0.02f), Quaternion.Euler(-90, 0, 0), Vector3.one), 8, 0.05f, 0.05f, 0.12f, Chrome, true);
                    break;
                case Suv: case SuvT:
                    mb.Mat(0.6f, 0.9f); // roof rails
                    for (int sd = -1; sd <= 1; sd += 2)
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * w * s.cabin * 0.8f, s.roof + 0.05f, RoofZ(s) - 0.2f)), new Vector3(0.05f, 0.05f, s.L * 0.45f), Pal.H("8A9096"));
                    mb.Mat(0.3f); // spare wheel cover
                    Kit.Tube(mb, Matrix4x4.TRS(new Vector3(0, s.tail + 0.25f, zb - 0.02f), Quaternion.Euler(-90, 0, 0), Vector3.one), 14, 0.36f, 0.34f, 0.16f, Trim, true);
                    break;
                case Super:
                    mb.Mat(0.3f); // side intakes and diffuser
                    for (int sd = -1; sd <= 1; sd += 2)
                        Kit.Box(mb, Matrix4x4.TRS(new Vector3(sd * (w - 0.04f), s.belt - 0.2f, zf - s.L * 0.62f), Quaternion.Euler(0, sd * 8f, 0), Vector3.one), new Vector3(0.08f, 0.22f, 0.6f), Trim);
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, s.clear + 0.05f, zb + 0.1f)), new Vector3(s.W * 0.8f, 0.1f, 0.3f), Trim);
                    break;
                case Interceptor: case Police:
                    PoliceKit(mb, s, body == Police);
                    break;
                case Ambulance:
                    mb.Mat(0.6f);
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (w + 0.005f), s.belt + 0.05f, -0.2f)), new Vector3(0.01f, 0.2f, s.L * 0.75f), Pal.H("D32F2F"));
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (w + 0.007f), s.belt + 0.45f, -0.6f)), new Vector3(0.01f, 0.36f, 0.12f), Pal.H("D32F2F"));
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (w + 0.007f), s.belt + 0.45f, -0.6f)), new Vector3(0.012f, 0.12f, 0.36f), Pal.H("D32F2F"));
                    }
                    LightBar(mb, s.roof + 0.06f, zf - s.wsTop * s.L - 0.1f, 1.1f);
                    break;
            }
        }

        static void PoliceKit(MB mb, Spec s, bool traffic)
        {
            float w = s.W * 0.5f, zf = s.L * 0.5f;
            // black doors / white body, push bar, light bar
            mb.Mat(s.paintSmooth, s.paintMetal);
            for (int sd = -1; sd <= 1; sd += 2)
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (w + 0.004f), (s.clear + s.belt) * 0.5f + 0.05f, RoofZ(s))), new Vector3(0.01f, s.belt - s.clear - 0.15f, 1.9f), Pal.H("1A1C20"));
            mb.Mat(0.4f, 0.6f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, s.clear + 0.3f, zf + 0.12f)), new Vector3(1.2f, 0.36f, 0.08f), Pal.H("2A2C30"));
            LightBar(mb, s.roof + 0.05f, RoofZ(s), 1.2f);
        }

        static void LightBar(MB mb, float y, float z, float width)
        {
            mb.Mat(0.6f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, y, z)), new Vector3(width, 0.06f, 0.26f), Pal.H("2A2C30"));
            mb.Mat(0.9f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(-width * 0.25f, y + 0.07f, z)), new Vector3(width * 0.45f, 0.09f, 0.22f), new Color(0.1f, 0.3f, 1f, 0.55f));
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(width * 0.25f, y + 0.07f, z)), new Vector3(width * 0.45f, 0.09f, 0.22f), new Color(1f, 0.1f, 0.1f, 0.55f));
        }

        /// <summary>Top surface height of the body at |x| for a station (walks the section outline).</summary>
        static float TopAt(Vector3[] sec, float x)
        {
            x = Mathf.Abs(x);
            for (int r = Ring - 1; r > 3; r--)
            {
                Vector3 a = sec[r], b = sec[r - 1];
                if (x >= a.x && x <= b.x) return Mathf.Lerp(a.y, b.y, Mathf.InverseLerp(a.x, b.x, x));
            }
            return sec[Ring - 1].y;
        }

        /// <summary>Side surface x at height y (walks the lower outline).</summary>
        static float SideAt(Vector3[] sec, float y)
        {
            for (int r = 1; r < 5; r++)
            {
                Vector3 a = sec[r], b = sec[r + 1];
                if (y >= a.y && y <= b.y) return Mathf.Lerp(a.x, b.x, Mathf.InverseLerp(a.y, b.y, y));
            }
            return sec[3].x;
        }

        static void Disc(MB mb, Vector3 c, Vector3 n, Vector3 u, Vector3 v, float r, Color col)
        {
            for (int k = 0; k < 8; k++)
            {
                float a0 = k * Mathf.PI / 4f, a1 = (k + 1) * Mathf.PI / 4f;
                Vector3 p0 = c + (u * Mathf.Cos(a0) + v * Mathf.Sin(a0)) * r, p1 = c + (u * Mathf.Cos(a1) + v * Mathf.Sin(a1)) * r;
                mb.Tri(Matrix4x4.identity, c, p0, p1, col, n);
                mb.Tri(Matrix4x4.identity, c, p1, p0, col, n);
            }
        }

        /// <summary>Spoilers, liveries and the door number.</summary>
        static void Decorate(MB mb, int body, Spec s, Color paint, Custom cu)
        {
            var top = TopProfile(s);
            float zb = -s.L * 0.5f, w = s.W * 0.5f;
            Vector3[] Sec(int i) => Section(s, i / (float)Stations, top[i], s.L * 0.5f - i / (float)Stations * s.L);
            Color sc = cu.second;

            // liveries
            mb.Mat(s.paintSmooth, s.paintMetal);
            if (cu.livery == 1) // twin racing stripes over hood, roof and boot
            {
                for (int i = 0; i < Stations; i++)
                {
                    float u = (i + 0.5f) / Stations;
                    bool glass = (u > s.hoodEnd + 0.01f && u < s.wsTop) || (u > s.roofEnd && u < s.rearBase - 0.01f);
                    if (glass && top[i] > s.belt + 0.14f) continue;
                    var A = Sec(i); var B = Sec(i + 1);
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        float x0 = sd * 0.12f, x1 = sd * 0.3f;
                        Vector3 a0 = new Vector3(x0, TopAt(A, x0) + 0.006f, A[0].z), a1 = new Vector3(x1, TopAt(A, x1) + 0.006f, A[0].z);
                        Vector3 b0 = new Vector3(x0, TopAt(B, x0) + 0.006f, B[0].z), b1 = new Vector3(x1, TopAt(B, x1) + 0.006f, B[0].z);
                        mb.Tri(Matrix4x4.identity, a0, a1, b0, sc, Vector3.up);
                        mb.Tri(Matrix4x4.identity, a1, b1, b0, sc, Vector3.up);
                    }
                }
            }
            else if (cu.livery == 2) // side stripe
            {
                float y0 = s.belt - 0.2f, y1 = s.belt - 0.1f;
                for (int i = 1; i < Stations - 1; i++)
                {
                    var A = Sec(i); var B = Sec(i + 1);
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        Vector3 a0 = new Vector3(sd * (SideAt(A, y0) + 0.006f), y0, A[0].z), a1 = new Vector3(sd * (SideAt(A, y1) + 0.006f), y1, A[0].z);
                        Vector3 b0 = new Vector3(sd * (SideAt(B, y0) + 0.006f), y0, B[0].z), b1 = new Vector3(sd * (SideAt(B, y1) + 0.006f), y1, B[0].z);
                        mb.Tri(Matrix4x4.identity, a0, a1, b0, sc, new Vector3(sd, 0, 0));
                        mb.Tri(Matrix4x4.identity, a1, b1, b0, sc, new Vector3(sd, 0, 0));
                    }
                }
            }
            else if (cu.livery == 3) // flames licking back from the front wheel arches
            {
                var rnd = new System.Random(3);
                Color[] fc = cu.flame ?? new[] { Pal.H("F44336"), Pal.H("FF9800"), Pal.H("FFD54F") };
                for (int layer = 0; layer < 3; layer++)
                    for (int k = 0; k < 7; k++)
                    {
                        float z0 = s.L * 0.5f - 0.45f;
                        float span = (s.belt - s.clear - 0.12f);
                        float yc = s.clear + 0.1f + span * (k + 0.5f) / 7f;
                        float len = (1.6f + (float)rnd.NextDouble() * 1.4f) * (1f - layer * 0.28f);
                        float hh = span / 7f * (1.4f - layer * 0.3f);
                        float off = 0.008f + layer * 0.005f;
                        float SX(float z, float y)
                        {
                            float fi = Mathf.Clamp((s.L * 0.5f - z) / s.L * Stations, 0f, Stations - 0.001f);
                            int ii = (int)fi;
                            return Mathf.Lerp(SideAt(Sec(ii), y), SideAt(Sec(ii + 1), y), fi - ii) + off;
                        }
                        float YC(float z, float y)
                        {
                            int ii = Mathf.Clamp(Mathf.RoundToInt((s.L * 0.5f - z) / s.L * Stations), 0, Stations);
                            return Mathf.Min(y, Mathf.Min(top[ii], s.belt) - 0.05f);
                        }
                        for (int sd = -1; sd <= 1; sd += 2)
                        {
                            float zm = z0 - len * 0.55f, zt = z0 - len;
                            float y0 = YC(z0, yc - hh), y1 = YC(z0, yc + hh), ym = YC(zm, yc + hh * 0.3f), yt = YC(zt, yc + hh * 0.9f);
                            Vector3 p0 = new Vector3(sd * SX(z0, y0), y0, z0), p1 = new Vector3(sd * SX(z0, y1), y1, z0);
                            Vector3 mid = new Vector3(sd * SX(zm, ym), ym, zm);
                            Vector3 tip = new Vector3(sd * SX(zt, yt), yt, zt);
                            mb.Tri(Matrix4x4.identity, p0, p1, mid, fc[layer], new Vector3(sd, 0, 0));
                            mb.Tri(Matrix4x4.identity, mid, p1, tip, fc[layer], new Vector3(sd, 0, 0));
                        }
                    }
            }
            else if (cu.livery == 6) // seasonal dots: confetti over the top and down the sides
            {
                var rnd = new System.Random(7);
                for (int i = 1; i < Stations - 1; i++)
                {
                    float u = (i + 0.5f) / Stations;
                    bool glass = (u > s.hoodEnd + 0.01f && u < s.wsTop) || (u > s.roofEnd && u < s.rearBase - 0.01f);
                    var A = Sec(i);
                    for (int d = 0; d < 3; d++)
                    {
                        float rr = 0.05f + (float)rnd.NextDouble() * 0.04f;
                        if (!glass || top[i] <= s.belt + 0.14f)
                        {
                            float xx = ((float)rnd.NextDouble() * 2f - 1f) * (w * 0.62f);
                            var c = new Vector3(xx, TopAt(A, xx) + 0.007f, A[0].z);
                            Disc(mb, c, Vector3.up, Vector3.right, Vector3.forward, rr, sc);
                        }
                        for (int sd = -1; sd <= 1; sd += 2)
                        {
                            float yy = s.clear + 0.16f + (float)rnd.NextDouble() * (s.belt - s.clear - 0.3f);
                            var c = new Vector3(sd * (SideAt(A, yy) + 0.008f), yy, A[0].z + ((float)rnd.NextDouble() - 0.5f) * 0.2f);
                            Disc(mb, c, new Vector3(sd, 0, 0), Vector3.up, Vector3.forward, rr * 0.9f, sc);
                        }
                    }
                }
            }
            // door number roundel
            if (cu.livery == 5)
            {
                int i0 = Mathf.RoundToInt((s.wsTop + s.roofEnd) * 0.5f * Stations);
                var A = Sec(i0);
                float yc = (s.clear + s.belt) * 0.5f + 0.04f, zc = A[0].z;
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float x = sd * (SideAt(A, yc) + 0.012f);
                    var m = Matrix4x4.TRS(new Vector3(x, yc, zc), Quaternion.Euler(0, 0, sd > 0 ? -90f : 90f), Vector3.one);
                    Kit.Tube(mb, m, 20, 0.24f, 0.24f, 0.004f, Color.white, true);
                    Digits(mb, cu.number, new Vector3(x + sd * 0.006f, yc, zc), sd);
                }
            }

            // spoilers
            float zs = zb + 0.18f;
            switch (cu.spoiler)
            {
                case 1: // lip
                    mb.Mat(s.paintSmooth, s.paintMetal);
                    Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, s.deck + 0.03f, zs - 0.05f), Quaternion.Euler(-12, 0, 0), Vector3.one), new Vector3(s.W * 0.8f, 0.04f, 0.18f), paint);
                    break;
                case 2: // wing
                    mb.Mat(s.paintSmooth, s.paintMetal);
                    Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, s.deck + 0.18f, zs), Quaternion.Euler(-6, 0, 0), Vector3.one), new Vector3(s.W * 0.86f, 0.04f, 0.3f), paint);
                    mb.Mat(0.4f);
                    for (int sd = -1; sd <= 1; sd += 2)
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * 0.5f, s.deck + 0.09f, zs)), new Vector3(0.05f, 0.18f, 0.14f), Trim);
                    break;
                case 3: // GT wing with end plates
                    mb.Mat(0.5f, 0.3f);
                    Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, s.deck + 0.34f, zs - 0.05f), Quaternion.Euler(-8, 0, 0), Vector3.one), new Vector3(s.W * 0.98f, 0.05f, 0.4f), Trim);
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * s.W * 0.49f, s.deck + 0.32f, zs - 0.05f)), new Vector3(0.03f, 0.22f, 0.46f), Trim);
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * 0.45f, s.deck + 0.16f, zs)), new Vector3(0.05f, 0.32f, 0.12f), Trim);
                    }
                    break;
            }
            mb.Mat(0.12f);
        }

        /// <summary>Seven-segment digits on a side roundel (side = +1 right, -1 left).</summary>
        static void Digits(MB mb, int n, Vector3 c, int side)
        {
            string t = Mathf.Clamp(n, 0, 99).ToString();
            int[] seg = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };
            float dw = 0.1f, dh = 0.2f, th = 0.028f;
            for (int d = 0; d < t.Length; d++)
            {
                int v = seg[t[d] - '0'];
                // z runs along the car; on the right side the text reads front-to-back toward -z
                float off = (d - (t.Length - 1) * 0.5f) * (dw + 0.05f) * side;
                Vector3 o = c + new Vector3(0, 0, off);
                void S(float zc, float yc, bool horiz)
                {
                    var size = horiz ? new Vector3(0.006f, th, dw) : new Vector3(0.006f, dh * 0.5f, th);
                    Kit.Box(mb, Matrix4x4.Translate(o + new Vector3(0, yc, zc * side)), size, Trim);
                }
                if ((v & 1) != 0) S(0, dh * 0.5f, true);
                if ((v & 2) != 0) S(dw * 0.5f, dh * 0.25f, false);
                if ((v & 4) != 0) S(dw * 0.5f, -dh * 0.25f, false);
                if ((v & 8) != 0) S(0, -dh * 0.5f, true);
                if ((v & 16) != 0) S(-dw * 0.5f, -dh * 0.25f, false);
                if ((v & 32) != 0) S(-dw * 0.5f, dh * 0.25f, false);
                if ((v & 64) != 0) S(0, 0, true);
            }
        }

        static void BuildMoto(MB mb, Color paint)
        {
            // two thin wheels, tank, seat, rider with helmet
            for (int k = -1; k <= 1; k += 2)
                Wheel(mb, Matrix4x4.Translate(new Vector3(0.06f, 0.33f, k * 0.72f)), 0.33f, 0.12f, 1);
            mb.Mat(0.85f, 0.3f);
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 0.75f, 0.15f), Quaternion.Euler(-12, 0, 0), Vector3.one), new Vector3(0.3f, 0.26f, 0.7f), paint);
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 0.9f, 0.62f), Quaternion.Euler(-35, 0, 0), Vector3.one), new Vector3(0.36f, 0.3f, 0.1f), paint);
            mb.Mat(0.3f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.78f, -0.35f)), new Vector3(0.28f, 0.1f, 0.6f), Trim);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.5f, 0.0f)), new Vector3(0.22f, 0.3f, 0.6f), Pal.H("3A3D42"));
            // rider
            Color jacket = Pal.H("263238");
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 1.15f, -0.15f), Quaternion.Euler(25, 0, 0), Vector3.one), new Vector3(0.42f, 0.55f, 0.26f), jacket);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(sd * 0.2f, 1.1f, 0.25f), Quaternion.Euler(60, 0, 0), Vector3.one), new Vector3(0.1f, 0.45f, 0.1f), jacket);
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(sd * 0.16f, 0.75f, -0.05f), Quaternion.Euler(-70, 0, 0), Vector3.one), new Vector3(0.13f, 0.5f, 0.14f), Pal.H("1F2A44"));
            }
            mb.Mat(0.85f, 0.2f);
            Kit.Ball(mb, Matrix4x4.TRS(new Vector3(0, 1.55f, 0.02f), Quaternion.identity, Vector3.one * 0.15f), 12, paint);
            mb.Mat(0.9f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.82f, -0.66f)), new Vector3(0.14f, 0.08f, 0.05f), Tail);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.9f, 0.7f)), new Vector3(0.14f, 0.1f, 0.05f), Head);
            mb.Mat(0.12f);
        }

        static void BuildTractor(MB mb, Color paint)
        {
            paint = Pal.H("2E7D32");
            mb.Mat(0.65f, 0.1f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 1.05f, 0.75f)), new Vector3(0.9f, 0.75f, 1.6f), paint); // engine hood
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 1.75f, -0.55f)), new Vector3(1.4f, 1.5f, 1.3f), paint); // cab
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 1.95f, -0.55f)), new Vector3(1.42f, 0.8f, 1.32f), Glass);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 2.55f, -0.55f)), new Vector3(1.6f, 0.08f, 1.5f), Pal.H("ECEFF1"));
            mb.Mat(0.8f, 1f);
            Kit.Tube(mb, Matrix4x4.Translate(new Vector3(0.3f, 1.4f, 1.2f)), 8, 0.06f, 0.06f, 0.9f, Chrome, true); // exhaust stack
            mb.Mat(0.9f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 1.0f, -1.24f)), new Vector3(1.2f, 0.1f, 0.05f), Tail);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 2.62f, -0.55f)), new Vector3(0.25f, 0.12f, 0.25f), new Color(1f, 0.6f, 0f, 0.4f)); // beacon
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Wheel(mb, Matrix4x4.Translate(new Vector3(sd * 0.82f, 0.82f, -0.75f)), 0.82f, 0.45f, sd);
                Wheel(mb, Matrix4x4.Translate(new Vector3(sd * 0.65f, 0.48f, 1.35f)), 0.48f, 0.3f, sd);
            }
            mb.Mat(0.12f);
        }

        static void BoxM(MB mb, Vector3 c, Vector3 size, Color col, float smooth, float metal = 0f)
        {
            mb.Mat(smooth, metal);
            Kit.Box(mb, Matrix4x4.Translate(c), size, col);
        }

        static void BuildTruck(MB mb, Color paint, bool tanker)
        {
            BoxM(mb, new Vector3(0, 1.45f, 3.45f), new Vector3(2.3f, 2.1f, 1.9f), paint, 0.8f, 0.25f); // cab
            BoxM(mb, new Vector3(0, 2.75f, 3.2f), new Vector3(2.2f, 0.5f, 1.4f), paint, 0.8f, 0.25f); // roof fairing
            BoxM(mb, new Vector3(0, 1.85f, 4.41f), new Vector3(2.1f, 0.8f, 0.04f), Glass, 0.96f, 0.15f);
            BoxM(mb, new Vector3(0, 0.95f, 4.42f), new Vector3(1.5f, 0.6f, 0.04f), Chrome, 0.85f, 1f); // grille
            BoxM(mb, new Vector3(0, 0.5f, 4.45f), new Vector3(2.3f, 0.3f, 0.15f), Trim, 0.3f);
            if (tanker)
            {
                mb.Mat(0.9f, 1f); // polished steel tank
                Kit.Tube(mb, Matrix4x4.TRS(new Vector3(0, 1.85f, -4.4f), Quaternion.Euler(90, 0, 0), new Vector3(1f, 1f, 0.88f)), 20, 1.15f, 1.15f, 6.8f, Pal.H("D5DADF"), true);
                BoxM(mb, new Vector3(0, 3.02f, -0.95f), new Vector3(0.4f, 0.1f, 5.5f), Pal.H("9AA0A6"), 0.5f, 0.8f);
                BoxM(mb, new Vector3(-1.02f, 1.6f, -0.95f), new Vector3(0.02f, 0.25f, 6.6f), paint, 0.7f, 0.2f);
                BoxM(mb, new Vector3(1.02f, 1.6f, -0.95f), new Vector3(0.02f, 0.25f, 6.6f), paint, 0.7f, 0.2f);
            }
            else
            {
                BoxM(mb, new Vector3(0, 2.0f, -0.95f), new Vector3(2.44f, 2.8f, 7.0f), Pal.H("EEF1F3"), 0.55f, 0.1f); // trailer
                BoxM(mb, new Vector3(-1.225f, 2.0f, -0.95f), new Vector3(0.01f, 1.0f, 6.0f), paint, 0.7f, 0.2f);
                BoxM(mb, new Vector3(1.225f, 2.0f, -0.95f), new Vector3(0.01f, 1.0f, 6.0f), paint, 0.7f, 0.2f);
            }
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

        public static float TailY(int body)
        {
            switch (body)
            {
                case Truck: case Tanker: return 0.85f;
                case Bus: return 0.95f;
                case Moto: return 0.82f;
                case Tractor: return 1.0f;
            }
            var s = SpecFor(body);
            return Mathf.Min(s.tail - 0.14f, s.belt - 0.05f);
        }

        /// <summary>Underglow: a soft coloured pool on the road under the car.</summary>
        public static Mesh Underglow(int body, Color c)
        {
            var mb = new MB();
            var hs = HalfSize(body);
            int n = 24;
            Vector3 cen = new Vector3(0, 0.03f, 0);
            Color inner = new Color(c.r, c.g, c.b, 0.85f), outer = new Color(c.r, c.g, c.b, 0f);
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                Vector3 e0 = new Vector3(Mathf.Cos(a0) * (hs.y + 0.5f), 0.03f, Mathf.Sin(a0) * (hs.x + 0.4f));
                Vector3 e1 = new Vector3(Mathf.Cos(a1) * (hs.y + 0.5f), 0.03f, Mathf.Sin(a1) * (hs.x + 0.4f));
                mb.TriC(cen, e0, e1, inner, outer, outer);
            }
            return mb.Build("underglow");
        }

        /// <summary>Soft glow quads: tail lights, and headlight beams on the road (night).</summary>
        /// <param name="oncoming">Oncoming traffic: bright headlight glows facing you and stronger beams, so they read well at night.</param>
        public static void Glows(MB mb, int body, bool headBeams, bool oncoming = false)
        {
            var hs = HalfSize(body);
            float hw = hs.y - 0.3f, back = -hs.x - 0.06f, front = hs.x + 0.05f;
            float ty = TailY(body);
            if (body == Moto) hw = 0.02f;
            // soft round halo around each tail light: bright in the middle, fading to nothing at the edge
            Color tail = new Color(1f, 0.1f, 0.05f, 0.3f), tailEdge = new Color(1f, 0.1f, 0.05f, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 c = new Vector3(s * hw, ty, back);
                const int seg = 14;
                for (int k = 0; k < seg; k++)
                {
                    float a0 = k * Mathf.PI * 2f / seg, a1 = (k + 1) * Mathf.PI * 2f / seg;
                    mb.TriC(c, c + new Vector3(Mathf.Cos(a0) * 0.3f, Mathf.Sin(a0) * 0.16f, 0), c + new Vector3(Mathf.Cos(a1) * 0.3f, Mathf.Sin(a1) * 0.16f, 0), tail, tailEdge, tailEdge);
                }
                if (!headBeams) continue;
                // headlight pool on the road: straight ahead, widening a little, faint near the car,
                // brightest a few metres out and fading away (no crossing beams)
                Vector3 h = new Vector3(s * hw, 0.04f, front);
                float bk = oncoming ? 2.2f : 1f;
                Color c0 = new Color(1f, 0.96f, 0.85f, 0.02f * bk), c1 = new Color(1f, 0.96f, 0.85f, 0.075f * bk), c2 = new Color(1f, 0.96f, 0.85f, 0f);
                if (oncoming)
                {
                    // headlight glow facing the other way's drivers: white core, soft warm edge
                    Vector3 hc = new Vector3(s * hw, ty, front + 0.04f);
                    Color core = new Color(1f, 0.97f, 0.9f, 0.75f), edge = new Color(1f, 0.92f, 0.75f, 0f);
                    for (int k = 0; k < 16; k++)
                    {
                        float q0 = k * Mathf.PI / 8f, q1 = (k + 1) * Mathf.PI / 8f;
                        mb.TriC(hc, hc + new Vector3(Mathf.Cos(q0) * 0.62f, Mathf.Sin(q0) * 0.36f, 0), hc + new Vector3(Mathf.Cos(q1) * 0.62f, Mathf.Sin(q1) * 0.36f, 0), core, edge, edge);
                    }
                }
                Vector3 a0v = h + new Vector3(-0.3f, 0, 0.2f), a1v = h + new Vector3(0.3f, 0, 0.2f);
                Vector3 b0 = h + new Vector3(-0.75f + s * 0.25f, 0, 6f), b1 = h + new Vector3(0.75f + s * 0.25f, 0, 6f);
                Vector3 e0 = h + new Vector3(-1.3f + s * 0.6f, 0, 20f), e1 = h + new Vector3(1.3f + s * 0.6f, 0, 20f);
                mb.TriC(a0v, a1v, b1, c0, c0, c1); mb.TriC(a0v, b1, b0, c0, c1, c1);
                mb.TriC(b0, b1, e1, c1, c1, c2); mb.TriC(b0, e1, e0, c1, c2, c2);
            }
        }

        // ------------------------------------------------------------------ first-person cockpit

        /// <summary>
        /// Driver's view: the hood ahead, a low dashboard with a small binnacle, thin A-pillars and the top
        /// edge of the windscreen. No roof panel, so nothing hangs over the road. Steering wheel is separate.
        /// </summary>
        public static void Cockpit(MB mb, int body, Color paint, out Vector3 eye, out Vector3 wheelPos)
        {
            var s = SpecFor(body);
            float zf = s.L * 0.5f;
            float wsBaseZ = zf - s.hoodEnd * s.L, wsTopZ = zf - s.wsTop * s.L;
            float w = s.W * 0.5f, cw = w * s.cabin;
            float eyeY = Mathf.Min(s.belt + 0.34f, s.roof - 0.16f);
            eye = new Vector3(-0.36f, eyeY, wsTopZ - 0.5f);
            wheelPos = new Vector3(-0.36f, eyeY - 0.5f, eye.z + 0.5f);

            // hood: the lofted top of the body in front of the windscreen
            var top = TopProfile(s);
            mb.Mat(Mathf.Min(s.paintSmooth, 0.45f), 0f); // satin from the driver's seat: a mirror hood glared like fire
            int iEnd = Mathf.RoundToInt(s.hoodEnd * Stations) + 1;
            for (int i = 0; i < iEnd; i++)
            {
                var a = Section(s, i / (float)Stations, top[i], zf - i / (float)Stations * s.L);
                var b = Section(s, (i + 1) / (float)Stations, top[i + 1], zf - (i + 1) / (float)Stations * s.L);
                for (int r = 3; r < Ring - 1; r++)
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        Vector3 X(Vector3 v) => new Vector3(v.x * sd, v.y, v.z);
                        Vector3 n0 = (Vector3.up * 2f + new Vector3(sd * (r < 6 ? 1.2f : 0.15f), 0, 0.2f)).normalized;
                        mb.TriN(Matrix4x4.identity, X(a[r]), X(a[r + 1]), X(b[r]), n0, n0, n0, paint);
                        mb.TriN(Matrix4x4.identity, X(a[r + 1]), X(b[r + 1]), X(b[r]), n0, n0, n0, paint);
                    }
            }

            // dashboard: a slim shelf under the windscreen, top just below the hood line from the eye
            Color dash = Pal.H("2E3238"), pad = Pal.H("3B4048"), trim = Pal.H("1C1E22");
            float dashTop = s.belt - 0.04f;
            float dz0 = wsBaseZ + 0.02f, dz1 = eye.z + 0.62f;
            mb.Mat(0.32f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, dashTop - 0.12f, (dz0 + dz1) * 0.5f)), new Vector3(cw * 2f, 0.24f, dz0 - dz1), dash);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, dashTop + 0.005f, (dz0 + dz1) * 0.5f)), new Vector3(cw * 2f - 0.04f, 0.02f, dz0 - dz1 - 0.04f), pad);
            // binnacle hood and two small glowing dials, low behind the wheel
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(eye.x, dashTop + 0.01f, dz1 + 0.12f)), new Vector3(0.26f, 0.045f, 0.18f), dash);
            mb.Mat(0.9f);
            for (int g = -1; g <= 1; g += 2)
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(eye.x + g * 0.065f, dashTop - 0.02f, dz1 + 0.035f), Quaternion.Euler(-35, 0, 0), Vector3.one), new Vector3(0.1f, 0.055f, 0.01f), new Color(0.4f, 0.8f, 1f, 0.5f));
            // centre screen
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0.1f, dashTop - 0.03f, dz1 + 0.1f), Quaternion.Euler(-30, 0, 0), Vector3.one), new Vector3(0.2f, 0.12f, 0.01f), new Color(0.2f, 0.35f, 0.5f, 0.6f));

            // thin A-pillars from the dash corners up to the windscreen top, and the screen's top edge
            mb.Mat(0.35f);
            float roofY = s.roof - 0.03f;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Vector3 p0 = new Vector3(sd * (w * 0.92f), dashTop, wsBaseZ), p1 = new Vector3(sd * cw * 0.96f, roofY, wsTopZ);
                Vector3 mid = (p0 + p1) * 0.5f, dir = p1 - p0;
                Kit.Box(mb, Matrix4x4.TRS(mid, Quaternion.LookRotation(dir), Vector3.one), new Vector3(0.055f, 0.045f, dir.magnitude), trim);
                // door top / window sill
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (w * 0.93f), dashTop - 0.02f, eye.z + 0.2f)), new Vector3(0.08f, 0.06f, 1.6f), dash);
            }
            mb.Mat(0.5f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0.05f, roofY - 0.04f, wsTopZ - 0.1f)), new Vector3(0.2f, 0.05f, 0.02f), Pal.H("4A4F57")); // mirror
            mb.Mat(0.12f);
        }

        public static Mesh SteeringWheel()
        {
            var mb = new MB();
            mb.Mat(0.38f);
            Color rim = Pal.H("3A3530"), hub = Pal.H("4A4D52");
            int n = 22; float R = 0.165f, t = 0.017f;
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n;
                var m = Matrix4x4.TRS(Quaternion.Euler(0, 0, a) * new Vector3(R, 0, 0), Quaternion.Euler(0, 0, a), Vector3.one);
                Kit.Box(mb, m, new Vector3(t * 2.2f, 2f * Mathf.PI * R / n + 0.008f, t * 2.2f), rim);
            }
            // three spokes and a hub with a small badge
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(-R * 0.5f, -0.01f, 0.01f)), new Vector3(R, 0.035f, 0.02f), hub);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(R * 0.5f, -0.01f, 0.01f)), new Vector3(R, 0.035f, 0.02f), hub);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, -R * 0.55f, 0.01f)), new Vector3(0.035f, R * 0.9f, 0.02f), hub);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, -0.01f, 0.015f)), new Vector3(0.09f, 0.07f, 0.03f), hub);
            mb.Mat(0.85f, 1f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, -0.01f, -0.002f)), new Vector3(0.035f, 0.025f, 0.01f), Pal.H("B8BEC4"));
            return mb.Build("steering");
        }
    }
}
