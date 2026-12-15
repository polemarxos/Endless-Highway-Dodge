using UnityEngine;

namespace Highway
{
    /// <summary>Meshes for road events: gantries, the fuel station, signs, black ice and the centre line.</summary>
    public static class EventArt
    {
        const float Lane = 3.2f;
        static readonly float RoadHalf = Lane * 1.5f;
        static readonly Color Steel = Pal.H("8C939B"), Dark = Pal.H("2A2D31"), Green = Pal.H("1B6E3C"), Blue = Pal.H("1F4E9A"), White = Pal.H("F2F2F2");
        static readonly Color Red = Pal.H("D32F2F"), Yellow = Pal.H("FFC107");

        static void Gantry(MB mb, float h)
        {
            mb.Mat(0.55f, 0.85f);
            for (int sd = -1; sd <= 1; sd += 2)
                Kit.Tube(mb, Matrix4x4.Translate(new Vector3(sd * (RoadHalf + 1.6f), 0, 0)), 10, 0.22f, 0.2f, h + 0.6f, Steel);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, h + 0.4f, 0)), new Vector3(RoadHalf * 2f + 3.6f, 0.35f, 0.35f), Steel);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, h + 0.85f, 0)), new Vector3(RoadHalf * 2f + 3.6f, 0.12f, 0.2f), Steel);
        }

        /// <summary>Speed camera gantry: a camera box over each lane; watched lanes get a red lamp.</summary>
        public static Mesh SpeedCam(int mask)
        {
            var mb = new MB();
            Gantry(mb, 6f);
            for (int l = 0; l < 3; l++)
            {
                float x = (l - 1) * Lane;
                bool on = (mask & (1 << l)) != 0;
                mb.Mat(0.6f);
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(x, 6.0f, 0)), new Vector3(0.7f, 0.5f, 0.9f), on ? Pal.H("ECEFF1") : Pal.H("90979E"));
                mb.Mat(0.95f, 0.3f);
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(x, 6.0f, -0.47f)), new Vector3(0.3f, 0.3f, 0.05f), Dark);
                mb.Mat(0.9f);
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(x, 6.4f, -0.3f)), new Vector3(0.24f, 0.16f, 0.2f), on ? new Color(1f, 0.1f, 0.05f, 0.1f) : Pal.H("444444"));
            }
            // speed limit sign on the right pole
            mb.Mat(0.5f);
            var sm = Matrix4x4.TRS(new Vector3(RoadHalf + 1.6f, 3.2f, -0.3f), Quaternion.Euler(0, 0, 0), Vector3.one);
            Kit.Tube(mb, sm * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90, 0, 0), Vector3.one), 20, 0.55f, 0.55f, 0.05f, Red);
            Kit.Tube(mb, sm * Matrix4x4.TRS(new Vector3(0, 0, -0.06f), Quaternion.Euler(90, 0, 0), Vector3.one), 20, 0.42f, 0.42f, 0.02f, White);
            return mb.Build("speedcam");
        }

        /// <summary>Red stripes on the road in front of the camera, over the watched lanes (glow).</summary>
        public static Mesh CamStripes(int mask)
        {
            var mb = new MB();
            Color c = new Color(1f, 0.1f, 0.05f, 0.55f);
            for (int l = 0; l < 3; l++)
            {
                if ((mask & (1 << l)) == 0) continue;
                float x = (l - 1) * Lane;
                for (int k = 0; k < 6; k++)
                {
                    float z = -4f - k * 3f;
                    Vector3 a = new Vector3(x - 1.4f, 0.03f, z), b = new Vector3(x + 1.4f, 0.03f, z), d = new Vector3(x - 1.4f, 0.03f, z - 1.2f), e = new Vector3(x + 1.4f, 0.03f, z - 1.2f);
                    mb.Tri(Matrix4x4.identity, a, b, d, c, Vector3.up);
                    mb.Tri(Matrix4x4.identity, b, e, d, c, Vector3.up);
                }
            }
            return mb.Build("camstripes");
        }

        static void Arrow(MB mb, Vector3 c, float dir, Color col)
        {
            // an arrow on a sign face (z-facing), dir -1 = up-left, +1 = up-right, 0 = up
            var rot = Quaternion.Euler(0, 0, -dir * 35f);
            Vector3 P(float x, float y) => c + rot * new Vector3(x, y, 0);
            mb.Tri(Matrix4x4.identity, P(-0.12f, -0.6f), P(0.12f, -0.6f), P(-0.12f, 0.2f), col, Vector3.back);
            mb.Tri(Matrix4x4.identity, P(0.12f, -0.6f), P(0.12f, 0.2f), P(-0.12f, 0.2f), col, Vector3.back);
            mb.Tri(Matrix4x4.identity, P(-0.38f, 0.15f), P(0.38f, 0.15f), P(0, 0.62f), col, Vector3.back);
        }

        /// <summary>Fork gantry: red sign over the left lane (risky), green over the right (safe).</summary>
        public static Mesh Fork()
        {
            var mb = new MB();
            Gantry(mb, 6.6f);
            mb.Mat(0.4f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(-Lane, 6.0f, -0.25f)), new Vector3(3.0f, 2.0f, 0.12f), Pal.H("B71C1C"));
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(Lane, 6.0f, -0.25f)), new Vector3(3.0f, 2.0f, 0.12f), Green);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 6.0f, -0.25f)), new Vector3(3.0f, 2.0f, 0.12f), Blue);
            mb.Mat(0.6f);
            Arrow(mb, new Vector3(-Lane, 6.0f, -0.33f), -1f, White);
            Arrow(mb, new Vector3(0, 6.0f, -0.33f), 0f, White);
            Arrow(mb, new Vector3(Lane, 6.0f, -0.33f), 1f, White);
            // skull-ish danger marks on the risky sign, a tick on the safe one
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(-Lane - 1.1f, 6.7f, -0.33f)), new Vector3(0.3f, 0.3f, 0.02f), Yellow);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(-Lane + 1.1f, 6.7f, -0.33f)), new Vector3(0.3f, 0.3f, 0.02f), Yellow);
            return mb.Build("fork");
        }

        /// <summary>A roadside sign on a post (x = side * offset), coloured board with a simple pictogram.</summary>
        public static Mesh Sign(Color board, int picto)
        {
            var mb = new MB();
            mb.Mat(0.5f, 0.7f);
            Kit.Tube(mb, Matrix4x4.identity, 8, 0.08f, 0.08f, 3.2f, Steel);
            mb.Mat(0.45f);
            var b = Matrix4x4.Translate(new Vector3(0, 3.6f, 0));
            Kit.Box(mb, b, new Vector3(2.0f, 1.4f, 0.08f), board);
            Kit.Box(mb, b * Matrix4x4.Translate(new Vector3(0, 0, -0.05f)), new Vector3(1.8f, 1.2f, 0.02f), board * 1.15f);
            var f = b * Matrix4x4.Translate(new Vector3(0, 0, -0.07f));
            switch (picto)
            {
                case 0: // fuel pump
                    Kit.Box(mb, f * Matrix4x4.Translate(new Vector3(-0.15f, -0.05f, 0)), new Vector3(0.45f, 0.8f, 0.01f), White);
                    Kit.Box(mb, f * Matrix4x4.Translate(new Vector3(-0.15f, 0.15f, -0.005f)), new Vector3(0.28f, 0.2f, 0.01f), board);
                    Kit.Box(mb, f * Matrix4x4.Translate(new Vector3(0.22f, 0.0f, 0)), new Vector3(0.08f, 0.5f, 0.01f), White);
                    Kit.Box(mb, f * Matrix4x4.Translate(new Vector3(0.45f, -0.05f, 0)), new Vector3(0.16f, 0.16f, 0.01f), Yellow); // wrench dot
                    break;
                case 1: // two-way: an up arrow on the left, a down arrow on the right
                {
                    mb.Mat(0.45f);
                    Color k = Pal.H("111111");
                    Arrow(mb, new Vector3(-0.4f, 3.6f, -0.09f), 0f, k);
                    Vector3 c = new Vector3(0.4f, 3.6f, -0.09f);
                    mb.Tri(Matrix4x4.identity, c + new Vector3(0.12f, 0.6f, 0), c + new Vector3(-0.12f, 0.6f, 0), c + new Vector3(0.12f, -0.2f, 0), k, Vector3.back);
                    mb.Tri(Matrix4x4.identity, c + new Vector3(-0.12f, 0.6f, 0), c + new Vector3(-0.12f, -0.2f, 0), c + new Vector3(0.12f, -0.2f, 0), k, Vector3.back);
                    mb.Tri(Matrix4x4.identity, c + new Vector3(0.38f, -0.15f, 0), c + new Vector3(-0.38f, -0.15f, 0), c + new Vector3(0, -0.62f, 0), k, Vector3.back);
                    break;
                }
                case 2: // ice crystal
                    for (int k = 0; k < 3; k++)
                        Kit.Box(mb, f * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 0, k * 60f), Vector3.one), new Vector3(0.08f, 0.9f, 0.01f), Pal.H("0D47A1"));
                    break;
            }
            return mb.Build("sign");
        }

        /// <summary>Fuel station beside the right side of the road: canopy, pumps, shop.</summary>
        public static Mesh Station()
        {
            var mb = new MB();
            float x0 = RoadHalf + 0.4f; // the forecourt starts right at the shoulder
            // forecourt and a slip lane edge
            mb.Mat(0.22f, 0f, 1f, 0f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 9f, -0.03f, 0)), new Vector3(18f, 0.1f, 46f), Pal.H("4A4C50"));
            // canopy on four columns
            mb.Mat(0.55f, 0.6f);
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 9f + a * 4f, 2.6f, b * 7f)), new Vector3(0.4f, 5.2f, 0.4f), Pal.H("E0E0E0"));
            mb.Mat(0.6f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 9f, 5.5f, 0)), new Vector3(11f, 0.7f, 18f), Pal.H("F5F5F5"));
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 9f, 5.5f, 0)), new Vector3(11.05f, 0.3f, 18.05f), Pal.H("E53935"));
            // lights under the canopy (glow at night)
            mb.Mat(0.9f);
            for (int k = -2; k <= 2; k++)
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 9f, 5.12f, k * 3.2f)), new Vector3(8f, 0.05f, 0.5f), new Color(1f, 1f, 0.95f, 0.2f));
            // pumps
            for (int k = -1; k <= 1; k += 2)
            {
                mb.Mat(0.6f);
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 9f, 0.15f, k * 3.5f)), new Vector3(1.2f, 0.3f, 3f), Pal.H("BDBDBD"));
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 9f, 1.0f, k * 3.5f)), new Vector3(0.8f, 1.6f, 0.6f), Pal.H("E53935"));
                mb.Mat(0.9f);
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 8.58f, 1.35f, k * 3.5f)), new Vector3(0.02f, 0.4f, 0.4f), new Color(0.6f, 0.9f, 1f, 0.5f));
            }
            // shop
            mb.Mat(0.35f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 20f, 2f, 6f)), new Vector3(7f, 4f, 12f), Pal.H("ECEFF1"));
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 20f, 4.2f, 6f)), new Vector3(7.4f, 0.4f, 12.4f), Pal.H("E53935"));
            mb.Mat(0.9f, 0.2f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 16.48f, 1.6f, 6f)), new Vector3(0.04f, 2.2f, 8f), new Color(0.7f, 0.88f, 1f, 0.6f));
            // tall price pylon
            mb.Mat(0.5f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 1.5f, 4f, -18f)), new Vector3(0.5f, 8f, 0.5f), Pal.H("9E9E9E"));
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 1.5f, 8.5f, -18f)), new Vector3(1.8f, 2.4f, 0.4f), Pal.H("E53935"));
            mb.Mat(0.9f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 1.5f, 8.5f, -18.22f)), new Vector3(1.4f, 0.5f, 0.02f), new Color(1f, 0.95f, 0.7f, 0.3f));
            return mb.Build("station");
        }

        /// <summary>A long thin shiny patch of black ice in a lane.</summary>
        public static Mesh Ice()
        {
            var mb = new MB();
            mb.Mat(0.98f, 0.2f);
            var r = new System.Random(5);
            for (int k = 0; k < 6; k++)
            {
                float z = -6f + k * 2.2f, w = 1.0f + (float)r.NextDouble() * 0.9f;
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(((float)r.NextDouble() - 0.5f) * 0.6f, 0.012f, z), Quaternion.Euler(0, (float)r.NextDouble() * 30f - 15f, 0), Vector3.one), new Vector3(w * 1.6f, 0.01f, 2.4f), Pal.H("9FB8C8"));
            }
            return mb.Build("ice");
        }

        /// <summary>Solid double yellow centre line, 40 m.</summary>
        public static Mesh CentreLine()
        {
            var mb = new MB();
            mb.Mat(0.45f);
            for (int s = -1; s <= 1; s += 2)
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(-Lane * 0.5f + s * 0.13f, 0.03f, 0)), new Vector3(0.14f, 0.04f, 40f), Pal.H("F2C230"));
            return mb.Build("centreline");
        }
    }
}
