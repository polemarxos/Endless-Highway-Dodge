using System;
using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// White UI icons drawn once from signed distance shapes (antialiased, 96 px), tinted when drawn.
    /// Coordinates are in a 0..1 box, y up.
    /// </summary>
    public static class Icons
    {
        const int S = 96;
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        public static Texture2D Get(string name)
        {
            if (cache.TryGetValue(name, out var t)) return t;
            Func<Vector2, float> f = Shape(name);
            t = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "icon_" + name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var px = new Color32[S * S];
            float aa = 1.2f / S;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    var p = new Vector2((x + 0.5f) / S, (y + 0.5f) / S);
                    float d = f(p);
                    float a = Mathf.Clamp01(0.5f - d / aa);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px);
            t.Apply(true);
            cache[name] = t;
            return t;
        }

        // ---------- distance functions ----------
        static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;
        static float Box(Vector2 p, Vector2 c, Vector2 half, float round = 0f)
        {
            Vector2 d = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(round, round);
            return new Vector2(Mathf.Max(d.x, 0), Mathf.Max(d.y, 0)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0) - round;
        }
        static float Seg(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - r;
        }
        static float Poly(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i], w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s *= -1f;
            }
            return s * Mathf.Sqrt(d);
        }
        static float U(float a, float b) => Mathf.Min(a, b);
        static float Sub(float a, float b) => Mathf.Max(a, -b);
        static float Ring(Vector2 p, Vector2 c, float r, float w) => Mathf.Abs((p - c).magnitude - r) - w;
        static Vector2 V(float x, float y) => new Vector2(x, y);

        static Func<Vector2, float> Shape(string name)
        {
            switch (name)
            {
                case "circle": return p => Circle(p, V(0.5f, 0.5f), 0.46f);
                case "coin": return p => Sub(Circle(p, V(0.5f, 0.5f), 0.46f), Ring(p, V(0.5f, 0.5f), 0.31f, 0.035f));
                case "pause": return p => U(Box(p, V(0.36f, 0.5f), V(0.08f, 0.3f), 0.04f), Box(p, V(0.64f, 0.5f), V(0.08f, 0.3f), 0.04f));
                case "play": return p => Poly(p, new[] { V(0.3f, 0.18f), V(0.3f, 0.82f), V(0.82f, 0.5f) }) - 0.02f;
                case "back": return p => U(Seg(p, V(0.6f, 0.8f), V(0.32f, 0.5f), 0.07f), Seg(p, V(0.32f, 0.5f), V(0.6f, 0.2f), 0.07f));
                case "check": return p => U(Seg(p, V(0.18f, 0.5f), V(0.42f, 0.26f), 0.075f), Seg(p, V(0.42f, 0.26f), V(0.84f, 0.72f), 0.075f));
                case "lock":
                    return p => U(Box(p, V(0.5f, 0.35f), V(0.27f, 0.22f), 0.05f), Sub(Ring(p, V(0.5f, 0.6f), 0.17f, 0.055f), Box(p, V(0.5f, 0.42f), V(0.4f, 0.15f))));
                case "fuel":
                    return p =>
                    {
                        float body = Box(p, V(0.38f, 0.45f), V(0.2f, 0.35f), 0.05f);
                        body = Sub(body, Box(p, V(0.38f, 0.63f), V(0.12f, 0.09f), 0.02f));
                        float hose = U(Seg(p, V(0.58f, 0.62f), V(0.74f, 0.52f), 0.035f), Seg(p, V(0.74f, 0.52f), V(0.74f, 0.25f), 0.035f));
                        hose = U(hose, Seg(p, V(0.74f, 0.25f), V(0.84f, 0.32f), 0.035f));
                        hose = U(hose, Seg(p, V(0.84f, 0.32f), V(0.84f, 0.72f), 0.035f));
                        return U(U(body, hose), Box(p, V(0.38f, 0.08f), V(0.27f, 0.04f), 0.02f));
                    };
                case "camera":
                    return p =>
                    {
                        float b = Box(p, V(0.5f, 0.45f), V(0.4f, 0.26f), 0.08f);
                        b = U(b, Box(p, V(0.5f, 0.74f), V(0.14f, 0.06f), 0.03f));
                        b = Sub(b, Circle(p, V(0.5f, 0.45f), 0.17f));
                        return U(b, Circle(p, V(0.5f, 0.45f), 0.09f));
                    };
                case "gear":
                    return p =>
                    {
                        Vector2 d = p - V(0.5f, 0.5f);
                        float a = Mathf.Atan2(d.y, d.x);
                        float teeth = Mathf.Clamp(Mathf.Cos(a * 8f) * 3f, -1f, 1f) * 0.06f;
                        float g = d.magnitude - (0.33f + teeth);
                        return Sub(g, Circle(p, V(0.5f, 0.5f), 0.13f));
                    };
                case "car":
                    return p =>
                    {
                        float b = Box(p, V(0.5f, 0.42f), V(0.42f, 0.12f), 0.06f);
                        b = U(b, Poly(p, new[] { V(0.24f, 0.5f), V(0.34f, 0.72f), V(0.66f, 0.72f), V(0.78f, 0.5f) }));
                        b = Sub(b, Poly(p, new[] { V(0.33f, 0.53f), V(0.39f, 0.66f), V(0.48f, 0.66f), V(0.48f, 0.53f) }));
                        b = Sub(b, Poly(p, new[] { V(0.53f, 0.53f), V(0.53f, 0.66f), V(0.62f, 0.66f), V(0.69f, 0.53f) }));
                        b = Sub(b, Circle(p, V(0.28f, 0.3f), 0.12f));
                        b = Sub(b, Circle(p, V(0.72f, 0.3f), 0.12f));
                        return U(U(b, Circle(p, V(0.28f, 0.3f), 0.08f)), Circle(p, V(0.72f, 0.3f), 0.08f));
                    };
                case "flag":
                    return p => U(Seg(p, V(0.25f, 0.1f), V(0.25f, 0.88f), 0.045f), Poly(p, new[] { V(0.27f, 0.86f), V(0.82f, 0.74f), V(0.27f, 0.5f) }));
                case "trophy":
                    return p =>
                    {
                        float cup = Sub(Circle(p, V(0.5f, 0.62f), 0.26f), Box(p, V(0.5f, 0.95f), V(0.4f, 0.12f)));
                        cup = U(cup, Ring(p, V(0.22f, 0.66f), 0.09f, 0.035f));
                        cup = U(cup, Ring(p, V(0.78f, 0.66f), 0.09f, 0.035f));
                        cup = U(cup, Box(p, V(0.5f, 0.3f), V(0.05f, 0.1f)));
                        return U(cup, Box(p, V(0.5f, 0.15f), V(0.2f, 0.05f), 0.02f));
                    };
                case "shield":
                    return p => Poly(p, new[] { V(0.5f, 0.9f), V(0.84f, 0.76f), V(0.8f, 0.42f), V(0.5f, 0.1f), V(0.2f, 0.42f), V(0.16f, 0.76f) }) - 0.02f;
                case "magnet":
                    return p =>
                    {
                        float u = Sub(Ring(p, V(0.5f, 0.45f), 0.24f, 0.1f), Box(p, V(0.5f, 0.75f), V(0.4f, 0.3f)));
                        u = U(u, Box(p, V(0.26f, 0.62f), V(0.1f, 0.18f)));
                        return U(u, Box(p, V(0.74f, 0.62f), V(0.1f, 0.18f)));
                    };
                case "bolt":
                    return p => Poly(p, new[] { V(0.58f, 0.92f), V(0.24f, 0.46f), V(0.47f, 0.46f), V(0.38f, 0.08f), V(0.78f, 0.58f), V(0.54f, 0.58f) });
                case "star":
                    return p =>
                    {
                        var pts = new Vector2[10];
                        for (int i = 0; i < 10; i++)
                        {
                            float a = Mathf.PI / 2f + i * Mathf.PI / 5f, r = i % 2 == 0 ? 0.44f : 0.19f;
                            pts[i] = V(0.5f + Mathf.Cos(a) * r, 0.5f + Mathf.Sin(a) * r);
                        }
                        return Poly(p, pts);
                    };
                case "wrench":
                    return p =>
                    {
                        float h = Seg(p, V(0.28f, 0.28f), V(0.62f, 0.62f), 0.075f);
                        float head = Sub(Circle(p, V(0.68f, 0.68f), 0.18f), Box(p, V(0.8f, 0.8f), V(0.08f, 0.08f)));
                        return U(h, head);
                    };
                case "paint":
                    return p => U(Circle(p, V(0.5f, 0.36f), 0.26f), Poly(p, new[] { V(0.27f, 0.47f), V(0.73f, 0.47f), V(0.5f, 0.92f) }));
                case "sound":
                    return p =>
                    {
                        float s = Poly(p, new[] { V(0.12f, 0.38f), V(0.28f, 0.38f), V(0.48f, 0.2f), V(0.48f, 0.8f), V(0.28f, 0.62f), V(0.12f, 0.62f) });
                        float w1 = Sub(Ring(p, V(0.48f, 0.5f), 0.17f, 0.035f), Box(p, V(0.3f, 0.5f), V(0.18f, 0.5f)));
                        float w2 = Sub(Ring(p, V(0.48f, 0.5f), 0.32f, 0.035f), Box(p, V(0.3f, 0.5f), V(0.18f, 0.5f)));
                        return U(s, U(w1, w2));
                    };
                case "vibrate":
                    return p => U(Sub(Box(p, V(0.5f, 0.5f), V(0.16f, 0.32f), 0.05f), Box(p, V(0.5f, 0.52f), V(0.1f, 0.22f), 0.01f)),
                        U(Seg(p, V(0.18f, 0.35f), V(0.18f, 0.65f), 0.03f), Seg(p, V(0.82f, 0.35f), V(0.82f, 0.65f), 0.03f)));
                case "eye":
                    return p =>
                    {
                        float e = Mathf.Max(Circle(p, V(0.5f, 0.15f), 0.5f), Circle(p, V(0.5f, 0.85f), 0.5f));
                        e = Sub(e, Circle(p, V(0.5f, 0.5f), 0.17f));
                        return U(e, Circle(p, V(0.5f, 0.5f), 0.09f));
                    };
                case "gift":
                    return p =>
                    {
                        float b = Box(p, V(0.5f, 0.36f), V(0.32f, 0.24f), 0.03f);
                        b = U(b, Box(p, V(0.5f, 0.66f), V(0.37f, 0.07f), 0.02f));
                        b = Sub(b, Box(p, V(0.5f, 0.45f), V(0.05f, 0.4f)));
                        b = U(b, Ring(p, V(0.38f, 0.82f), 0.08f, 0.03f));
                        return U(b, Ring(p, V(0.62f, 0.82f), 0.08f, 0.03f));
                    };
                case "road":
                    return p => U(Sub(Poly(p, new[] { V(0.36f, 0.9f), V(0.64f, 0.9f), V(0.92f, 0.1f), V(0.08f, 0.1f) }),
                        U(Box(p, V(0.5f, 0.72f), V(0.025f, 0.08f)), U(Box(p, V(0.5f, 0.45f), V(0.035f, 0.1f)), Box(p, V(0.5f, 0.17f), V(0.045f, 0.07f))))), 1f);
                case "hand":
                    return p => U(Circle(p, V(0.5f, 0.5f), 0.12f), Ring(p, V(0.5f, 0.5f), 0.3f, 0.03f));
                // souvenirs (one per road trip place)
                case "house": return p => U(Poly(p, new[] { V(0.12f, 0.5f), V(0.5f, 0.86f), V(0.88f, 0.5f) }), Sub(Box(p, V(0.5f, 0.33f), V(0.28f, 0.2f)), Box(p, V(0.5f, 0.24f), V(0.07f, 0.11f))));
                case "float": return p => U(U(Circle(p, V(0.5f, 0.46f), 0.24f), Seg(p, V(0.5f, 0.7f), V(0.5f, 0.9f), 0.04f)), Seg(p, V(0.5f, 0.22f), V(0.5f, 0.08f), 0.04f));
                case "mill": return p => U(U(Poly(p, new[] { V(0.38f, 0.08f), V(0.62f, 0.08f), V(0.56f, 0.5f), V(0.44f, 0.5f) }), Seg(p, V(0.2f, 0.82f), V(0.8f, 0.22f), 0.05f)), Seg(p, V(0.2f, 0.22f), V(0.8f, 0.82f), 0.05f));
                case "anchor": return p => U(U(U(Ring(p, V(0.5f, 0.8f), 0.08f, 0.035f), Seg(p, V(0.5f, 0.72f), V(0.5f, 0.18f), 0.05f)), Seg(p, V(0.3f, 0.6f), V(0.7f, 0.6f), 0.045f)),
                    Sub(Ring(p, V(0.5f, 0.42f), 0.3f, 0.045f), Box(p, V(0.5f, 0.7f), V(0.5f, 0.28f))));
                case "cactus": return p => U(U(Seg(p, V(0.5f, 0.1f), V(0.5f, 0.85f), 0.1f), U(Seg(p, V(0.28f, 0.45f), V(0.28f, 0.68f), 0.07f), Seg(p, V(0.28f, 0.45f), V(0.45f, 0.45f), 0.07f))),
                    U(Seg(p, V(0.72f, 0.55f), V(0.72f, 0.78f), 0.07f), Seg(p, V(0.72f, 0.55f), V(0.55f, 0.55f), 0.07f)));
                case "globe": return p => U(Sub(Circle(p, V(0.5f, 0.56f), 0.32f), Circle(p, V(0.5f, 0.56f), 0.25f)), U(Box(p, V(0.5f, 0.15f), V(0.3f, 0.07f), 0.03f), Circle(p, V(0.5f, 0.5f), 0.08f)));
                case "shell": return p => Sub(Poly(p, new[] { V(0.5f, 0.12f), V(0.1f, 0.62f), V(0.3f, 0.86f), V(0.5f, 0.9f), V(0.7f, 0.86f), V(0.9f, 0.62f) }),
                    U(U(Seg(p, V(0.5f, 0.2f), V(0.5f, 0.86f), 0.02f), Seg(p, V(0.5f, 0.2f), V(0.28f, 0.8f), 0.02f)), Seg(p, V(0.5f, 0.2f), V(0.72f, 0.8f), 0.02f)));
                case "sign": return p => U(Box(p, V(0.5f, 0.66f), V(0.36f, 0.2f), 0.04f), Box(p, V(0.5f, 0.28f), V(0.05f, 0.22f)));
                // seasonal events and prestige
                case "heart": return p => U(U(Circle(p, V(0.34f, 0.62f), 0.19f), Circle(p, V(0.66f, 0.62f), 0.19f)), Poly(p, new[] { V(0.16f, 0.58f), V(0.84f, 0.58f), V(0.5f, 0.14f) }));
                case "pumpkin": return p => U(U(Circle(p, V(0.36f, 0.42f), 0.24f), U(Circle(p, V(0.64f, 0.42f), 0.24f), Circle(p, V(0.5f, 0.42f), 0.26f))), Seg(p, V(0.5f, 0.66f), V(0.56f, 0.86f), 0.05f));
                case "egg": return p => (new Vector2((p.x - 0.5f) / 0.3f, (p.y - 0.47f) / (p.y > 0.47f ? 0.4f : 0.34f))).magnitude * 0.3f - 0.3f;
                case "tree": return p => U(Poly(p, new[] { V(0.5f, 0.92f), V(0.16f, 0.28f), V(0.84f, 0.28f) }), Box(p, V(0.5f, 0.17f), V(0.07f, 0.11f)));
                case "lantern": return p => U(U(Circle(p, V(0.5f, 0.5f), 0.28f), Box(p, V(0.5f, 0.82f), V(0.14f, 0.05f))), Box(p, V(0.5f, 0.18f), V(0.14f, 0.05f)));
                case "sun": return p => { float d = Circle(p, V(0.5f, 0.5f), 0.2f); for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f; d = U(d, Seg(p, V(0.5f + Mathf.Cos(a) * 0.3f, 0.5f + Mathf.Sin(a) * 0.3f), V(0.5f + Mathf.Cos(a) * 0.42f, 0.5f + Mathf.Sin(a) * 0.42f), 0.04f)); } return d; };
                case "crown": return p => Poly(p, new[] { V(0.14f, 0.22f), V(0.86f, 0.22f), V(0.9f, 0.74f), V(0.68f, 0.5f), V(0.5f, 0.8f), V(0.32f, 0.5f), V(0.1f, 0.74f) });
                case "glow":
                    return p => Circle(p, V(0.5f, 0.5f), 0.02f) + 0.4f * Mathf.SmoothStep(0, 1, (p - V(0.5f, 0.5f)).magnitude * 2f);
            }
            return p => 1f;
        }

        /// <summary>Speedometer dial: 270° ring of ticks (every 20 km/h, long every 40).</summary>
        public static Texture2D Dial()
        {
            if (cache.TryGetValue("_dial", out var t)) return t;
            const int D = 256;
            t = new Texture2D(D, D, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var px = new Color32[D * D];
            float aa = 1.4f / D;
            for (int y = 0; y < D; y++)
                for (int x = 0; x < D; x++)
                {
                    var p = new Vector2((x + 0.5f) / D - 0.5f, (y + 0.5f) / D - 0.5f);
                    float r = p.magnitude;
                    float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg; // 0 = right, ccw
                    // arc from 225° (bottom-left) clockwise to -45° (bottom-right)
                    float k = Mathf.Repeat(225f - ang, 360f) / 270f;
                    float a = 0f;
                    if (k <= 1f)
                    {
                        float arc = Mathf.Abs(r - 0.455f) - 0.008f;
                        a = Mathf.Clamp01(0.5f - arc / aa) * 0.5f;
                        int ticks = 15;
                        float tk = k * ticks;
                        float frac = Mathf.Abs(tk - Mathf.Round(tk)) * 270f / ticks * Mathf.Deg2Rad * r;
                        bool major = Mathf.RoundToInt(tk) % 2 == 0;
                        float len = major ? 0.065f : 0.035f;
                        float td = Mathf.Max(frac - (major ? 0.006f : 0.004f), Mathf.Abs(r - (0.43f - len * 0.5f)) - len * 0.5f);
                        a = Mathf.Max(a, Mathf.Clamp01(0.5f - td / aa) * (major ? 1f : 0.7f));
                    }
                    px[y * D + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px);
            t.Apply(true);
            cache["_dial"] = t;
            return t;
        }
    }
}
