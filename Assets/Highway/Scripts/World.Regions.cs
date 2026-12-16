using UnityEngine;

namespace Highway
{
    /// <summary>The look of each road-trip place: ground colour and landmarks (on top of the base biome).</summary>
    public partial class World
    {
        static Color? RegionGround(Region rg, int v)
        {
            switch (rg)
            {
                case Region.Lakeside: return v % 2 == 0 ? Pal.H("4E9440") : Pal.H("4A8C3D");
                case Region.OldMill: return v % 2 == 0 ? Pal.H("C9A64A") : Pal.H("B9973F");   // wheat fields
                case Region.RedCanyon: return v % 2 == 0 ? Pal.H("B65A33") : Pal.H("AE522E");
                case Region.NeonBay: return Pal.H("3A3C46");
                case Region.GoldCoast: return v % 2 == 0 ? Pal.H("6FA544") : Pal.H("69A040");
                case Region.EndOfRoad: return v % 2 == 0 ? Pal.H("D9D2C3") : Pal.H("D2CBBB");  // salt flats
                default: return null;
            }
        }

        /// <summary>Places that bring their own roadside instead of the base biome's.</summary>
        static bool RegionReplacesRoadside(Region rg) =>
            rg == Region.Lakeside || rg == Region.OldMill || rg == Region.HarbourCity || rg == Region.RedCanyon || rg == Region.EndOfRoad;

        static float Rf(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        static void RegionLandmarks(MB mb, MB gb, System.Random r, float roadW, float L, Region rg, int v)
        {
            float half = L * 0.5f, x0 = roadW * 0.5f + 1.8f;
            switch (rg)
            {
                case Region.HomeTown:
                    // suburb: houses with picket fences, a water tower now and then
                    if (v % 2 == 0)
                    {
                        float hz = Rf(r, -10f, 10f);
                        House(mb, new Vector3(x0 + 14f, 0, hz), r);
                        mb.Mat(0.3f);
                        for (int k = 0; k < 9; k++) Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 7f, 0.5f, hz - 8f + k * 2f)), new Vector3(0.12f, 1f, 0.12f), Color.white);
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 7f, 0.75f, hz)), new Vector3(0.08f, 0.12f, 16f), Color.white);
                    }
                    if (v == 3) WaterTower(mb, new Vector3(-(x0 + 30f), 0, 4f));
                    break;

                case Region.Lakeside:
                    // birches and reeds on the shore side, a pier and sailing boats on the lake
                    for (int i = 0; i < 6; i++) Birch(mb, new Vector3(x0 + Rf(r, 4f, 30f), 0, Rf(r, -half, half)), r);
                    for (int i = 0; i < 8; i++) Reeds(mb, new Vector3(-(x0 + Rf(r, 10f, 14f)), -0.15f, Rf(r, -half, half)), r);
                    if (v % 2 == 0) Pier(mb, new Vector3(-(x0 + 14f), 0, Rf(r, -12f, 12f)));
                    if (v != 2) Sailboat(mb, new Vector3(-(x0 + Rf(r, 40f, 90f)), -0.5f, Rf(r, -half, half)), r);
                    break;

                case Region.OldMill:
                    // farmland: crop rows, windmills, a red barn, hay bales
                    mb.Mat(0.08f, 0f, 0f, 0.5f);
                    for (int sd = -1; sd <= 1; sd += 2)
                        for (int k = 0; k < 8; k++)
                            Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (x0 + 6f + k * 9f), -0.06f, 0)), new Vector3(3.2f, 0.08f, L), k % 2 == 0 ? Pal.H("D8B95A") : Pal.H("8FA243"));
                    if (v == 0 || v == 2) Windmill(mb, new Vector3((v == 0 ? 1 : -1) * (x0 + 26f), 0, Rf(r, -6f, 6f)), r);
                    if (v == 1) Barn(mb, new Vector3(-(x0 + 22f), 0, 2f));
                    for (int i = 0; i < 5; i++)
                    {
                        mb.Mat(0.15f);
                        var p = new Vector3((r.NextDouble() < 0.5 ? -1 : 1) * (x0 + Rf(r, 5f, 40f)), 0.6f, Rf(r, -half, half));
                        Kit.Tube(mb, Matrix4x4.TRS(p, Quaternion.Euler(0, 0, 90), Vector3.one), 10, 0.6f, 0.6f, 1.2f, Pal.H("D9B95C"));
                    }
                    break;

                case Region.HarbourCity:
                    // quay side (left): gantry cranes, containers, a ship. Town side (right): warehouses
                    if (v % 2 == 0) Crane(mb, gb, new Vector3(-(x0 + 14f), 0, Rf(r, -8f, 8f)));
                    for (int i = 0; i < 4; i++) ContainerStack(mb, new Vector3(-(x0 + Rf(r, 4f, 22f)), 0, Rf(r, -half + 3f, half - 3f)), r);
                    if (v == 1 || v == 3) Ship(mb, gb, new Vector3(-(x0 + 48f), -1.6f, Rf(r, -6f, 6f)), r);
                    Warehouse(mb, new Vector3(x0 + 18f, 0, Rf(r, -6f, 6f)), r);
                    break;

                case Region.RedCanyon:
                    // red rock: layered mesas far out, hoodoos and the odd cactus near the road
                    for (int sd = -1; sd <= 1; sd += 2)
                        if ((v + (sd > 0 ? 1 : 0)) % 2 == 0) Mesa(mb, new Vector3(sd * (x0 + Rf(r, 26f, 42f)), 0, Rf(r, -10f, 10f)), r);
                    for (int i = 0; i < 3; i++) Hoodoo(mb, new Vector3((r.NextDouble() < 0.5 ? -1 : 1) * (x0 + Rf(r, 6f, 20f)), 0, Rf(r, -half, half)), r);
                    for (int i = 0; i < 2; i++) Cactus(mb, new Vector3((r.NextDouble() < 0.5 ? -1 : 1) * (x0 + Rf(r, 4f, 18f)), 0, Rf(r, -half, half)), r);
                    break;

                case Region.FrostPeak:
                    // a ski lift running beside the road
                    SkiLift(mb, x0 + 24f, L, v);
                    break;

                case Region.NeonBay:
                    // neon signs on poles beside the road (they glow at night)
                    for (int sd = -1; sd <= 1; sd += 2)
                        if ((v + (sd > 0 ? 0 : 1)) % 2 == 0) NeonSign(mb, new Vector3(sd * (x0 + 3.5f), 0, Rf(r, -12f, 12f)), r, sd);
                    break;

                case Region.GoldCoast:
                    // beach umbrellas on the sand, white hotel towers inland
                    for (int i = 0; i < 4; i++) Umbrella(mb, new Vector3(-(x0 + Rf(r, 2f, 12f)), -0.12f, Rf(r, -half, half)), r);
                    if (v % 2 == 1) Hotel(mb, gb, new Vector3(x0 + 26f, 0, Rf(r, -4f, 4f)), r);
                    break;

                case Region.EndOfRoad:
                    // salt flats: telegraph poles, an old billboard, a rusty wreck
                    mb.Mat(0.3f);
                    for (int k = 0; k < 2; k++)
                    {
                        float z = -half + 10f + k * 20f;
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 9f, 4f, z)), new Vector3(0.25f, 8f, 0.25f), Pal.H("6B5A48"));
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 9f, 7.4f, z)), new Vector3(1.8f, 0.15f, 0.15f), Pal.H("6B5A48"));
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(x0 + 9.6f, 7.55f, 0)), new Vector3(0.03f, 0.03f, L), Pal.H("2A2A2A"));
                    }
                    if (v == 0) Billboard(mb, new Vector3(-(x0 + 12f), 0, 0));
                    if (v == 2) Wreck(mb, new Vector3(-(x0 + Rf(r, 6f, 18f)), 0, Rf(r, -10f, 10f)), r);
                    for (int i = 0; i < 2; i++) Kit.Rock(mb, Matrix4x4.Translate(new Vector3((r.NextDouble() < 0.5 ? -1 : 1) * (x0 + Rf(r, 8f, 40f)), 0, Rf(r, -half, half))), r.Next(), Rf(r, 0.8f, 2f));
                    break;
            }
        }

        // ---------- landmark builders ----------

        static void WaterTower(MB mb, Vector3 p)
        {
            mb.Mat(0.5f, 0.6f);
            for (int i = 0; i < 4; i++)
            {
                var o = new Vector3((i % 2 == 0 ? -1 : 1) * 2.2f, 0, (i < 2 ? -1 : 1) * 2.2f);
                Kit.Box(mb, Matrix4x4.TRS(p + o * 0.8f + Vector3.up * 7f, Quaternion.FromToRotation(Vector3.up, (-o * 0.4f + Vector3.up * 14f).normalized), Vector3.one), new Vector3(0.3f, 14.2f, 0.3f), Pal.H("9AA3A8"));
            }
            Kit.Tube(mb, Matrix4x4.Translate(p + Vector3.up * 14f), 16, 3.6f, 3.6f, 4.5f, Pal.H("B8C4CC"));
            Kit.Cone(mb, Matrix4x4.Translate(p + Vector3.up * 18.5f), 16, 3.8f, 0.3f, 2f, Pal.H("8D99A1"), 0f);
        }

        static void Birch(MB mb, Vector3 p, System.Random r)
        {
            float h = Rf(r, 5f, 8f);
            mb.Mat(0.2f);
            Kit.Tube(mb, Matrix4x4.Translate(p), 6, 0.18f, 0.12f, h, Pal.H("EEECE6"));
            Kit.Ico(mb, Matrix4x4.TRS(p + Vector3.up * (h + 0.5f), Quaternion.identity, new Vector3(1.8f, 2.6f, 1.8f)), 1, Pal.H("8DBE4E"), 0.2f, 0.15f, r.Next());
        }

        static void Reeds(MB mb, Vector3 p, System.Random r)
        {
            mb.Mat(0.15f);
            for (int k = 0; k < 6; k++)
            {
                var o = new Vector3(Rf(r, -0.8f, 0.8f), 0, Rf(r, -0.8f, 0.8f));
                Kit.Box(mb, Matrix4x4.TRS(p + o + Vector3.up * 0.9f, Quaternion.Euler(Rf(r, -8f, 8f), 0, Rf(r, -8f, 8f)), Vector3.one), new Vector3(0.06f, 1.8f, 0.06f), k % 3 == 0 ? Pal.H("8A6A3A") : Pal.H("7E9A44"));
            }
        }

        static void Pier(MB mb, Vector3 p)
        {
            mb.Mat(0.15f);
            Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(-10f, -0.05f, 0)), new Vector3(20f, 0.2f, 2.4f), Pal.H("8B6A46"));
            for (int k = 0; k < 6; k++)
                for (int sd = -1; sd <= 1; sd += 2)
                    Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(-1f - k * 3.6f, -0.8f, sd * 1.1f)), new Vector3(0.22f, 1.6f, 0.22f), Pal.H("6E5236"));
        }

        static void Sailboat(MB mb, Vector3 p, System.Random r)
        {
            float rot = Rf(r, 0f, 360f);
            var q = Quaternion.Euler(0, rot, 0);
            mb.Mat(0.6f);
            Kit.Box(mb, Matrix4x4.TRS(p + Vector3.up * 0.4f, q, Vector3.one), new Vector3(1.6f, 0.8f, 5f), Color.white);
            mb.Mat(0.4f);
            Kit.Box(mb, Matrix4x4.TRS(p + Vector3.up * 4f, q, Vector3.one), new Vector3(0.1f, 7f, 0.1f), Pal.H("C8C8C8"));
            mb.Tri(Matrix4x4.identity, p + q * new Vector3(0, 1.2f, 0.1f), p + q * new Vector3(0, 7.2f, 0.1f), p + q * new Vector3(0, 1.2f, 2.4f), Pal.H("F4F1E8"), q * Vector3.right);
            mb.Tri(Matrix4x4.identity, p + q * new Vector3(0, 1.2f, 0.1f), p + q * new Vector3(0, 1.2f, 2.4f), p + q * new Vector3(0, 7.2f, 0.1f), Pal.H("F4F1E8"), q * Vector3.left);
        }

        static void Windmill(MB mb, Vector3 p, System.Random r)
        {
            mb.Mat(0.25f);
            Kit.Cone(mb, Matrix4x4.Translate(p), 8, 3.2f, 2f, 12f, Pal.H("E8DFCF"), 0.04f);
            Kit.Cone(mb, Matrix4x4.Translate(p + Vector3.up * 12f), 8, 2.4f, 0.3f, 3f, Pal.H("7A4A32"), 0.05f);
            float a0 = Rf(r, 0f, 90f);
            var hub = p + new Vector3(0, 12.5f, -2.6f);
            mb.Mat(0.3f);
            for (int k = 0; k < 4; k++)
            {
                var q = Quaternion.Euler(0, 0, a0 + k * 90f);
                Kit.Box(mb, Matrix4x4.TRS(hub + q * new Vector3(0, 4.8f, 0), q, Vector3.one), new Vector3(0.25f, 9.5f, 0.15f), Pal.H("5C4033"));
                Kit.Box(mb, Matrix4x4.TRS(hub + q * new Vector3(0.75f, 5.6f, 0.02f), q, Vector3.one), new Vector3(1.3f, 7.4f, 0.06f), Pal.H("EDE6D6"));
            }
        }

        static void Barn(MB mb, Vector3 p)
        {
            mb.Mat(0.2f);
            Kit.Box(mb, Matrix4x4.Translate(p + Vector3.up * 3f), new Vector3(9f, 6f, 14f), Pal.H("A8322A"));
            for (int sd = -1; sd <= 1; sd += 2)
                Kit.Box(mb, Matrix4x4.TRS(p + new Vector3(sd * 2.35f, 7.3f, 0), Quaternion.Euler(0, 0, -sd * 35f), Vector3.one), new Vector3(5.8f, 0.3f, 14.6f), Pal.H("4A4542"));
            Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(4.52f, 2.2f, 0)), new Vector3(0.06f, 4.2f, 4f), Color.white);
        }

        static void Crane(MB mb, MB gb, Vector3 p)
        {
            mb.Mat(0.45f, 0.5f);
            Color c = Pal.H("E2A12B");
            for (int i = 0; i < 4; i++)
                Kit.Box(mb, Matrix4x4.Translate(p + new Vector3((i % 2 == 0 ? -1 : 1) * 4f, 9f, (i < 2 ? -1 : 1) * 4f)), new Vector3(0.7f, 18f, 0.7f), c);
            Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(0, 18.5f, 0)), new Vector3(9.5f, 1.4f, 9.5f), c);
            Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(-14f, 20f, 0)), new Vector3(46f, 1.2f, 1.6f), c);       // boom over the water
            Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(2f, 20.6f, 0)), new Vector3(4f, 2.4f, 3f), Pal.H("D7DBDD"));
            mb.Mat(0.9f);
            Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(-36f, 20.8f, 0)), new Vector3(0.3f, 0.3f, 0.3f), new Color(1f, 0.15f, 0.1f, 0.2f)); // warning light
        }

        static readonly Color[] ContainerCols = { Pal.H("B23A2E"), Pal.H("2D6CB5"), Pal.H("2E8B57"), Pal.H("D98C1F"), Pal.H("6C7A86"), Pal.H("8E3B8F") };

        static void ContainerStack(MB mb, Vector3 p, System.Random r)
        {
            mb.Mat(0.35f, 0.4f);
            int n = r.Next(1, 4);
            bool along = r.NextDouble() < 0.5;
            for (int k = 0; k < n; k++)
                Kit.Box(mb, Matrix4x4.Translate(p + Vector3.up * (1.3f + k * 2.6f)), along ? new Vector3(2.4f, 2.55f, 6f) : new Vector3(6f, 2.55f, 2.4f), ContainerCols[r.Next(ContainerCols.Length)]);
        }

        static void Ship(MB mb, MB gb, Vector3 p, System.Random r)
        {
            mb.Mat(0.4f, 0.3f);
            Kit.Box(mb, Matrix4x4.Translate(p + Vector3.up * 2.5f), new Vector3(14f, 5f, 60f), Pal.H("2B3440"));
            Kit.Box(mb, Matrix4x4.Translate(p + Vector3.up * 4.6f), new Vector3(14.2f, 0.8f, 60.2f), Pal.H("A8352B"));
            for (int k = 0; k < 6; k++) ContainerStack(mb, p + new Vector3(Rf(r, -4f, 4f), 5f, -22f + k * 8f), r);
            mb.Mat(0.5f);
            Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(0, 10f, 24f)), new Vector3(12f, 10f, 8f), Color.white);
            for (int k = 0; k < 4; k++)
                Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(6.02f, 7f + k * 2.2f, 24f)), new Vector3(0.05f, 0.9f, 6f), new Color(1f, 0.88f, 0.6f, 0.6f));
        }

        static void Warehouse(MB mb, Vector3 p, System.Random r)
        {
            mb.Mat(0.35f, 0.5f);
            Color c = new[] { Pal.H("8A9BA8"), Pal.H("A9785A"), Pal.H("7E8C72") }[r.Next(3)];
            Kit.Box(mb, Matrix4x4.Translate(p + Vector3.up * 4f), new Vector3(14f, 8f, 30f), c);
            for (int k = 0; k < 10; k++)
                Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(-7.03f, 4f, -13.5f + k * 3f)), new Vector3(0.06f, 7.6f, 0.3f), c * 0.85f);
            Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(-7.05f, 2.2f, 0)), new Vector3(0.06f, 4.2f, 5f), Pal.H("3A3F44"));
        }

        static void Mesa(MB mb, Vector3 p, System.Random r)
        {
            float w = Rf(r, 14f, 26f), d = Rf(r, 20f, 34f), h = Rf(r, 12f, 26f);
            Color[] bands = { Pal.H("A9472A"), Pal.H("C2643A"), Pal.H("9E3F25"), Pal.H("B95A33") };
            mb.Mat(0.08f);
            int n = 4;
            for (int k = 0; k < n; k++)
            {
                float s = 1f - k * 0.07f;
                Kit.Box(mb, Matrix4x4.Translate(p + Vector3.up * (h / n * (k + 0.5f))), new Vector3(w * s, h / n + 0.05f, d * s), bands[(k + r.Next(2)) % bands.Length]);
            }
            Kit.Rock(mb, Matrix4x4.Translate(p + new Vector3(w * 0.5f, 0, Rf(r, -6f, 6f))), r.Next(), 3f);
        }

        static void Hoodoo(MB mb, Vector3 p, System.Random r)
        {
            mb.Mat(0.08f);
            float y = 0f;
            int n = r.Next(2, 5);
            for (int k = 0; k < n; k++)
            {
                float s = Rf(r, 0.7f, 1.3f) * (1f - k * 0.12f);
                Kit.Ico(mb, Matrix4x4.TRS(p + Vector3.up * (y + s * 0.8f), Quaternion.identity, new Vector3(s * 1.2f, s, s * 1.2f)), 1, k % 2 == 0 ? Pal.H("B0532F") : Pal.H("C87344"), 0.15f, 0.1f, r.Next());
                y += s * 1.5f;
            }
        }

        static void SkiLift(MB mb, float x, float L, int v)
        {
            mb.Mat(0.5f, 0.8f);
            float z = (v % 2 == 0) ? -8f : 8f;
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(x, 6f, z)), new Vector3(0.6f, 12f, 0.6f), Pal.H("6E7A84"));
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(x, 12f, z)), new Vector3(5f, 0.4f, 0.5f), Pal.H("6E7A84"));
            for (int sd = -1; sd <= 1; sd += 2)
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(x + sd * 2.3f, 11.7f, 0)), new Vector3(0.05f, 0.05f, L), Pal.H("2A2E33"));
            mb.Mat(0.5f);
            for (int k = 0; k < 3; k++)
            {
                float cz = -L * 0.5f + 6f + k * 13f, cx = x + (k % 2 == 0 ? -2.3f : 2.3f);
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(cx, 10.6f, cz)), new Vector3(0.05f, 2.2f, 0.05f), Pal.H("2A2E33"));
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(cx, 9.4f, cz)), new Vector3(1.6f, 0.2f, 0.7f), k % 2 == 0 ? Pal.H("D33B2C") : Pal.H("2D6CB5"));
            }
        }

        static readonly Color[] Neon = { new Color(1f, 0.2f, 0.75f, 0.15f), new Color(0.2f, 0.9f, 1f, 0.15f), new Color(0.65f, 0.3f, 1f, 0.15f), new Color(1f, 0.85f, 0.2f, 0.15f) };

        static void NeonSign(MB mb, Vector3 p, System.Random r, int sd)
        {
            mb.Mat(0.6f, 0.8f);
            float h = Rf(r, 6f, 9f);
            Kit.Box(mb, Matrix4x4.Translate(p + Vector3.up * h * 0.5f), new Vector3(0.3f, h, 0.3f), Pal.H("2A2D35"));
            Color c = Neon[r.Next(Neon.Length)], c2 = Neon[r.Next(Neon.Length)];
            var b = p + new Vector3(-sd * 1.6f, h + 1.2f, 0);
            Kit.Box(mb, Matrix4x4.Translate(b), new Vector3(3.6f, 2.4f, 0.3f), Pal.H("1A1C22"));
            mb.Mat(0.9f);
            // a glowing frame and two bars: bright at night, coloured by day
            Kit.Box(mb, Matrix4x4.Translate(b + new Vector3(0, 1.1f, -0.17f)), new Vector3(3.6f, 0.12f, 0.05f), c);
            Kit.Box(mb, Matrix4x4.Translate(b + new Vector3(0, -1.1f, -0.17f)), new Vector3(3.6f, 0.12f, 0.05f), c);
            Kit.Box(mb, Matrix4x4.Translate(b + new Vector3(-1.74f, 0, -0.17f)), new Vector3(0.12f, 2.3f, 0.05f), c);
            Kit.Box(mb, Matrix4x4.Translate(b + new Vector3(1.74f, 0, -0.17f)), new Vector3(0.12f, 2.3f, 0.05f), c);
            Kit.Box(mb, Matrix4x4.Translate(b + new Vector3(0, 0.35f, -0.17f)), new Vector3(2.6f, 0.35f, 0.05f), c2);
            Kit.Box(mb, Matrix4x4.Translate(b + new Vector3(-0.3f, -0.4f, -0.17f)), new Vector3(2f, 0.3f, 0.05f), c);
        }

        static void Umbrella(MB mb, Vector3 p, System.Random r)
        {
            mb.Mat(0.3f);
            Kit.Box(mb, Matrix4x4.Translate(p + Vector3.up * 1.2f), new Vector3(0.08f, 2.4f, 0.08f), Color.white);
            Color c = new[] { Pal.H("E5483B"), Pal.H("2F7FD1"), Pal.H("F2C230"), Pal.H("37A86B") }[r.Next(4)];
            Kit.Cone(mb, Matrix4x4.Translate(p + Vector3.up * 2.2f), 8, 1.6f, 0.05f, 0.7f, c, 0.05f);
            Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(0.9f, 0.12f, 0)), new Vector3(0.8f, 0.1f, 1.8f), Pal.H("F4EFE6"));
        }

        static void Hotel(MB mb, MB gb, Vector3 p, System.Random r)
        {
            float h = Rf(r, 30f, 46f);
            mb.Mat(0.4f);
            Kit.Box(mb, Matrix4x4.Translate(p + Vector3.up * h * 0.5f), new Vector3(12f, h, 24f), Pal.H("F3F0E8"));
            int floors = Mathf.FloorToInt(h / 3f);
            for (int f = 1; f < floors; f++)
            {
                mb.Mat(0.85f, 0.3f);
                Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(-6.04f, f * 3f + 1f, 0)), new Vector3(0.05f, 1.6f, 22f), f % 3 == 0 ? new Color(1f, 0.85f, 0.55f, 0.6f) : Pal.H("5A8FB8"));
                mb.Mat(0.4f);
                Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(-6.5f, f * 3f, 0)), new Vector3(1f, 0.15f, 23f), Pal.H("E2DED4"));
            }
        }

        static void Billboard(MB mb, Vector3 p)
        {
            mb.Mat(0.3f);
            for (int sd = -1; sd <= 1; sd += 2)
                Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(0, 3f, sd * 3f)), new Vector3(0.3f, 6f, 0.3f), Pal.H("5B4A3B"));
            Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(0, 7.5f, 0)), new Vector3(0.3f, 4f, 10f), Pal.H("C9B48E"));
            Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(0.17f, 7.5f, 0)), new Vector3(0.05f, 3f, 8.6f), Pal.H("B8452F"));
            Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(0.2f, 7.5f, 0)), new Vector3(0.05f, 0.5f, 7f), Pal.H("F2E6C8"));
        }

        static void Wreck(MB mb, Vector3 p, System.Random r)
        {
            var q = Quaternion.Euler(Rf(r, -6f, 6f), Rf(r, 0f, 360f), Rf(r, -10f, 10f));
            mb.Mat(0.15f, 0.2f);
            Kit.Box(mb, Matrix4x4.TRS(p + Vector3.up * 0.6f, q, Vector3.one), new Vector3(1.9f, 0.9f, 4.4f), Pal.H("8A4B2C"));
            Kit.Box(mb, Matrix4x4.TRS(p + q * new Vector3(0, 1.3f, -0.3f), q, Vector3.one), new Vector3(1.7f, 0.6f, 2f), Pal.H("6E3C24"));
        }
    }
}
