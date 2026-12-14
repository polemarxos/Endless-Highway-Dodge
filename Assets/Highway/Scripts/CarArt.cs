using UnityEngine;

namespace Highway
{
    /// <summary>
    /// Low-poly car models built from boxes and cylinders. Local frame: +Z forward, ground at y = 0.
    /// Body styles 0-4 are the player's cars, 10+ are traffic.
    /// </summary>
    public static class CarArt
    {
        public const int Sedan = 10, Van = 11, Truck = 12, Bus = 13, Compact = 14;
        public static readonly int[] TrafficTypes = { Sedan, Sedan, Compact, Compact, Van, Truck, Bus };

        static readonly Color Glass = Pal.H("2B3A4A"), Tyre = Pal.H("1C1C1C"), Rim = Pal.H("B0B6BC"), Chrome = Pal.H("D8DDE2");
        static readonly Color Head = Pal.H("FFF6C8"), Tail = Pal.H("FF2A2A"), Dark = Pal.H("2E2E2E");

        /// <summary>Half length and half width used for collisions.</summary>
        public static Vector2 HalfSize(int body)
        {
            switch (body)
            {
                case Van: return new Vector2(2.4f, 0.98f);
                case Truck: return new Vector2(4.6f, 1.15f);
                case Bus: return new Vector2(5.2f, 1.2f);
                case Compact: return new Vector2(1.8f, 0.85f);
                case 2: return new Vector2(2.4f, 0.95f);
                default: return new Vector2(2.1f, 0.9f);
            }
        }

        static void B(MB mb, Vector3 c, Vector3 s, Color col, float tilt = 0f)
            => Kit.Box(mb, Matrix4x4.TRS(c, Quaternion.Euler(tilt, 0, 0), Vector3.one), s, col);

        static void Wheel(MB mb, float x, float z, float r = 0.36f, float w = 0.28f)
        {
            var m = Matrix4x4.TRS(new Vector3(x + (x > 0 ? w * 0.5f : -w * 0.5f), r, z), Quaternion.Euler(0, 0, x > 0 ? 90 : -90), Vector3.one);
            Kit.Cone(mb, m, 8, r, r, w, Tyre, 0.05f, 3);
            var hub = Matrix4x4.TRS(new Vector3(x + (x > 0 ? w + 0.005f : -w - 0.005f), r, z), Quaternion.Euler(0, 0, x > 0 ? 90 : -90), Vector3.one);
            Kit.Cone(mb, hub, 6, r * 0.55f, r * 0.55f, 0.01f, Rim, 0.05f, 4);
        }

        static void Wheels(MB mb, float halfW, float front, float back, float r = 0.36f)
        {
            Wheel(mb, -halfW, front, r); Wheel(mb, halfW, front, r);
            Wheel(mb, -halfW, back, r); Wheel(mb, halfW, back, r);
        }

        static void Lights(MB mb, float halfW, float front, float back, float y, float yBack = -1f)
        {
            if (yBack < 0) yBack = y;
            B(mb, new Vector3(-halfW + 0.25f, y, front), new Vector3(0.36f, 0.16f, 0.06f), Head);
            B(mb, new Vector3(halfW - 0.25f, y, front), new Vector3(0.36f, 0.16f, 0.06f), Head);
            B(mb, new Vector3(-halfW + 0.22f, yBack, back), new Vector3(0.34f, 0.16f, 0.06f), Tail);
            B(mb, new Vector3(halfW - 0.22f, yBack, back), new Vector3(0.34f, 0.16f, 0.06f), Tail);
        }

        /// <summary>Builds a car body into mb. Returns the height of the roof (for the shield bubble etc).</summary>
        public static float Build(MB mb, int body, Color paint)
        {
            Color low = paint * 0.78f; low.a = 1f;
            switch (body)
            {
                case 0: // hatchback
                    B(mb, new Vector3(0, 0.62f, 0), new Vector3(1.76f, 0.6f, 3.9f), paint);
                    B(mb, new Vector3(0, 1.15f, -0.35f), new Vector3(1.6f, 0.5f, 2.3f), paint);
                    B(mb, new Vector3(0, 1.15f, 0.8f), new Vector3(1.5f, 0.42f, 0.08f), Glass, -30f);
                    B(mb, new Vector3(0, 1.17f, -1.5f), new Vector3(1.5f, 0.42f, 0.06f), Glass);
                    B(mb, new Vector3(-0.81f, 1.17f, -0.35f), new Vector3(0.02f, 0.36f, 2.0f), Glass);
                    B(mb, new Vector3(0.81f, 1.17f, -0.35f), new Vector3(0.02f, 0.36f, 2.0f), Glass);
                    B(mb, new Vector3(0, 0.38f, 1.97f), new Vector3(1.7f, 0.22f, 0.12f), Dark);
                    B(mb, new Vector3(0, 0.38f, -1.97f), new Vector3(1.7f, 0.22f, 0.12f), Dark);
                    Wheels(mb, 0.82f, 1.25f, -1.25f);
                    Lights(mb, 0.88f, 1.96f, -1.96f, 0.7f);
                    return 1.4f;
                case 1: // taxi sedan with roof sign
                    B(mb, new Vector3(0, 0.6f, 0), new Vector3(1.8f, 0.56f, 4.3f), paint);
                    B(mb, new Vector3(0, 1.1f, -0.2f), new Vector3(1.6f, 0.48f, 2.1f), paint);
                    B(mb, new Vector3(0, 1.1f, 0.88f), new Vector3(1.5f, 0.4f, 0.08f), Glass, -35f);
                    B(mb, new Vector3(0, 1.1f, -1.28f), new Vector3(1.5f, 0.4f, 0.08f), Glass, 35f);
                    B(mb, new Vector3(-0.81f, 1.12f, -0.2f), new Vector3(0.02f, 0.34f, 1.8f), Glass);
                    B(mb, new Vector3(0.81f, 1.12f, -0.2f), new Vector3(0.02f, 0.34f, 1.8f), Glass);
                    B(mb, new Vector3(0, 1.48f, -0.2f), new Vector3(0.7f, 0.24f, 0.36f), Pal.H("FAFAFA"));
                    B(mb, new Vector3(0, 0.62f, 0), new Vector3(1.82f, 0.1f, 2.6f), Dark);
                    Wheels(mb, 0.84f, 1.35f, -1.35f);
                    Lights(mb, 0.9f, 2.16f, -2.16f, 0.68f);
                    return 1.6f;
                case 2: // pickup truck
                    B(mb, new Vector3(0, 0.75f, 0), new Vector3(1.9f, 0.7f, 4.8f), paint);
                    B(mb, new Vector3(0, 1.4f, 0.45f), new Vector3(1.8f, 0.65f, 1.7f), paint);
                    B(mb, new Vector3(0, 1.42f, 1.32f), new Vector3(1.66f, 0.52f, 0.06f), Glass, -18f);
                    B(mb, new Vector3(-0.91f, 1.45f, 0.45f), new Vector3(0.02f, 0.44f, 1.4f), Glass);
                    B(mb, new Vector3(0.91f, 1.45f, 0.45f), new Vector3(0.02f, 0.44f, 1.4f), Glass);
                    B(mb, new Vector3(0, 1.15f, -1.4f), new Vector3(1.6f, 0.12f, 1.9f), Dark); // bed
                    B(mb, new Vector3(0, 0.45f, 2.42f), new Vector3(1.9f, 0.3f, 0.16f), Chrome);
                    Wheels(mb, 0.92f, 1.55f, -1.55f, 0.42f);
                    Lights(mb, 0.95f, 2.41f, -2.41f, 0.9f);
                    return 1.8f;
                case 3: // sports car
                    B(mb, new Vector3(0, 0.5f, 0), new Vector3(1.9f, 0.42f, 4.3f), paint);
                    B(mb, new Vector3(0, 0.82f, -0.35f), new Vector3(1.5f, 0.36f, 1.7f), paint);
                    B(mb, new Vector3(0, 0.82f, 0.62f), new Vector3(1.42f, 0.32f, 0.08f), Glass, -55f);
                    B(mb, new Vector3(-0.76f, 0.84f, -0.35f), new Vector3(0.02f, 0.26f, 1.4f), Glass);
                    B(mb, new Vector3(0.76f, 0.84f, -0.35f), new Vector3(0.02f, 0.26f, 1.4f), Glass);
                    B(mb, new Vector3(0, 0.95f, -2.0f), new Vector3(1.8f, 0.06f, 0.4f), Dark); // spoiler
                    B(mb, new Vector3(-0.7f, 0.8f, -2.0f), new Vector3(0.08f, 0.3f, 0.2f), Dark);
                    B(mb, new Vector3(0.7f, 0.8f, -2.0f), new Vector3(0.08f, 0.3f, 0.2f), Dark);
                    B(mb, new Vector3(0, 0.72f, 0.0f), new Vector3(0.3f, 0.02f, 4.32f), Pal.H("FAFAFA")); // racing stripe
                    Wheels(mb, 0.9f, 1.35f, -1.35f, 0.34f);
                    Lights(mb, 0.95f, 2.16f, -2.16f, 0.55f);
                    return 1.0f;
                case 4: // electric
                    B(mb, new Vector3(0, 0.58f, 0), new Vector3(1.84f, 0.5f, 4.2f), paint);
                    B(mb, new Vector3(0, 1.0f, -0.2f), new Vector3(1.66f, 0.4f, 2.7f), Glass);
                    B(mb, new Vector3(0, 1.22f, -0.3f), new Vector3(1.5f, 0.06f, 2.0f), paint);
                    B(mb, new Vector3(0, 0.6f, 2.11f), new Vector3(1.6f, 0.06f, 0.04f), Pal.H("E0F7FA")); // light bar
                    B(mb, new Vector3(0, 0.72f, -2.11f), new Vector3(1.6f, 0.06f, 0.04f), Tail);
                    Wheels(mb, 0.86f, 1.35f, -1.35f, 0.36f);
                    Lights(mb, 0.92f, 2.1f, -2.1f, 0.62f);
                    return 1.3f;
                case Compact:
                    B(mb, new Vector3(0, 0.6f, 0), new Vector3(1.64f, 0.56f, 3.5f), paint);
                    B(mb, new Vector3(0, 1.08f, -0.2f), new Vector3(1.5f, 0.46f, 2.0f), paint);
                    B(mb, new Vector3(0, 1.08f, 0.82f), new Vector3(1.4f, 0.4f, 0.08f), Glass, -28f);
                    B(mb, new Vector3(-0.76f, 1.1f, -0.2f), new Vector3(0.02f, 0.32f, 1.7f), Glass);
                    B(mb, new Vector3(0.76f, 1.1f, -0.2f), new Vector3(0.02f, 0.32f, 1.7f), Glass);
                    B(mb, new Vector3(0, 1.1f, -1.21f), new Vector3(1.4f, 0.38f, 0.06f), Glass);
                    Wheels(mb, 0.76f, 1.1f, -1.1f, 0.33f);
                    Lights(mb, 0.8f, 1.76f, -1.76f, 0.66f);
                    return 1.35f;
                case Van:
                    B(mb, new Vector3(0, 1.15f, -0.2f), new Vector3(1.96f, 1.6f, 4.4f), paint);
                    B(mb, new Vector3(0, 0.75f, 2.2f), new Vector3(1.9f, 0.8f, 0.6f), paint);
                    B(mb, new Vector3(0, 1.55f, 2.03f), new Vector3(1.8f, 0.6f, 0.06f), Glass, -12f);
                    B(mb, new Vector3(-0.99f, 1.5f, 1.5f), new Vector3(0.02f, 0.5f, 0.9f), Glass);
                    B(mb, new Vector3(0.99f, 1.5f, 1.5f), new Vector3(0.02f, 0.5f, 0.9f), Glass);
                    B(mb, new Vector3(0, 0.45f, -2.42f), new Vector3(1.9f, 0.2f, 0.1f), Dark);
                    Wheels(mb, 0.9f, 1.6f, -1.6f, 0.38f);
                    Lights(mb, 0.95f, 2.51f, -2.42f, 0.8f, 0.85f);
                    return 2.0f;
                case Truck:
                    B(mb, new Vector3(0, 1.3f, 3.4f), new Vector3(2.2f, 1.9f, 1.9f), paint); // cab
                    B(mb, new Vector3(0, 1.65f, 4.36f), new Vector3(2.0f, 0.75f, 0.06f), Glass, -6f);
                    B(mb, new Vector3(0, 0.55f, 4.4f), new Vector3(2.2f, 0.35f, 0.15f), Chrome);
                    B(mb, new Vector3(0, 1.9f, -0.9f), new Vector3(2.3f, 2.6f, 6.8f), Pal.H("ECEFF1")); // trailer
                    B(mb, new Vector3(0, 0.62f, -0.9f), new Vector3(2.1f, 0.12f, 6.8f), Dark);
                    B(mb, new Vector3(-1.16f, 2.1f, -0.9f), new Vector3(0.02f, 0.9f, 5.6f), paint); // side band
                    B(mb, new Vector3(1.16f, 2.1f, -0.9f), new Vector3(0.02f, 0.9f, 5.6f), paint);
                    Wheel(mb, -1.0f, 3.6f, 0.5f, 0.32f); Wheel(mb, 1.0f, 3.6f, 0.5f, 0.32f);
                    Wheel(mb, -1.0f, 1.6f, 0.5f, 0.32f); Wheel(mb, 1.0f, 1.6f, 0.5f, 0.32f);
                    Wheel(mb, -1.0f, -3.2f, 0.5f, 0.32f); Wheel(mb, 1.0f, -3.2f, 0.5f, 0.32f);
                    Wheel(mb, -1.0f, -4.3f, 0.5f, 0.32f); Wheel(mb, 1.0f, -4.3f, 0.5f, 0.32f);
                    Lights(mb, 1.1f, 4.48f, -4.31f, 0.75f, 0.85f);
                    return 3.2f;
                case Bus:
                    B(mb, new Vector3(0, 1.75f, 0), new Vector3(2.4f, 2.9f, 10.4f), paint);
                    B(mb, new Vector3(0, 2.25f, 0), new Vector3(2.42f, 0.8f, 9.4f), Glass);
                    B(mb, new Vector3(0, 1.9f, 5.21f), new Vector3(2.2f, 1.3f, 0.06f), Glass);
                    B(mb, new Vector3(0, 0.75f, 0), new Vector3(2.42f, 0.2f, 10.4f), Pal.H("FAFAFA"));
                    Wheel(mb, -1.1f, 3.6f, 0.52f, 0.34f); Wheel(mb, 1.1f, 3.6f, 0.52f, 0.34f);
                    Wheel(mb, -1.1f, -3.4f, 0.52f, 0.34f); Wheel(mb, 1.1f, -3.4f, 0.52f, 0.34f);
                    Lights(mb, 1.2f, 5.22f, -5.22f, 0.8f, 1.0f);
                    return 3.3f;
                default: // Sedan
                    B(mb, new Vector3(0, 0.6f, 0), new Vector3(1.8f, 0.56f, 4.2f), paint);
                    B(mb, new Vector3(0, 1.08f, -0.2f), new Vector3(1.6f, 0.44f, 2.0f), paint);
                    B(mb, new Vector3(0, 1.08f, 0.85f), new Vector3(1.5f, 0.38f, 0.08f), Glass, -35f);
                    B(mb, new Vector3(0, 1.08f, -1.25f), new Vector3(1.5f, 0.38f, 0.08f), Glass, 35f);
                    B(mb, new Vector3(-0.81f, 1.1f, -0.2f), new Vector3(0.02f, 0.3f, 1.7f), Glass);
                    B(mb, new Vector3(0.81f, 1.1f, -0.2f), new Vector3(0.02f, 0.3f, 1.7f), Glass);
                    B(mb, new Vector3(0, 0.36f, 2.1f), new Vector3(1.7f, 0.2f, 0.1f), low);
                    Wheels(mb, 0.84f, 1.35f, -1.35f);
                    Lights(mb, 0.9f, 2.11f, -2.11f, 0.68f);
                    return 1.4f;
            }
        }

        /// <summary>Soft glow quads for headlights (front) and tail lights (back), shown at night.</summary>
        public static void Glows(MB mb, int body, bool headBeams)
        {
            var hs = HalfSize(body);
            float hw = hs.y - 0.2f, back = -hs.x - 0.05f, front = hs.x + 0.05f;
            Color tail = new Color(1f, 0.1f, 0.05f, 0.55f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 c = new Vector3(s * hw, 0.75f, back);
                mb.Tri(Matrix4x4.identity, c + new Vector3(-0.45f, -0.3f, 0), c + new Vector3(0.45f, -0.3f, 0), c + new Vector3(0, 0.35f, 0), tail, Vector3.back);
                if (!headBeams) continue;
                // a long faint cone of light on the road ahead
                Vector3 h = new Vector3(s * hw, 0.05f, front);
                Color beam = new Color(1f, 0.95f, 0.75f, 0.22f);
                mb.Tri(Matrix4x4.identity, h + new Vector3(-0.3f, 0, 0), h + new Vector3(0.3f, 0, 0), h + new Vector3(s * 1.6f, 0, 22f), beam, Vector3.up);
                mb.Tri(Matrix4x4.identity, h + new Vector3(-0.3f, 0, 0), h + new Vector3(s * 1.6f, 0, 22f), h + new Vector3(-s * 1.4f, 0, 20f), beam, Vector3.up);
            }
        }
    }
}
