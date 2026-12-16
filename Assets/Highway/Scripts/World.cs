using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    public enum Biome { Country = 0, City = 1, Coast = 2, Desert = 3, Snow = 4 }

    /// <summary>
    /// The road trip's places. Each run starts where you are on the map; each place is built on a base
    /// biome plus its own landmarks, ground, light, weather and traffic.
    /// </summary>
    public enum Region { HomeTown, Lakeside, OldMill, HarbourCity, RedCanyon, FrostPeak, NeonBay, GoldCoast, EndOfRoad }

    public static class Regions
    {
        public const int Count = 9;
        public static readonly Biome[] Base = { Biome.Country, Biome.Coast, Biome.Country, Biome.City, Biome.Desert, Biome.Snow, Biome.City, Biome.Coast, Biome.Desert };
        public static string Name(Region r) => RoadTrip.Stops[(int)r].name;
        /// <summary>Road-trip metres where a place starts.</summary>
        public static int StartM(Region r) => RoadTrip.Stops[(int)r].km * 1000;
        public static Region At(float metres)
        {
            int r = 0;
            for (int i = 0; i < Count; i++) if (metres >= RoadTrip.Stops[i].km * 1000f) r = i;
            return (Region)r;
        }
    }

    /// <summary>
    /// The endless road. The player car stays at z = 0 and the world scrolls toward -Z.
    /// The road is made of 40 m pieces with six lanes: 0–2 carry oncoming traffic (left), 3–5 go your way.
    /// Every 25 pieces (1 km) the biome changes inside a tunnel;
    /// countryside and coast also get the odd bridge. All piece meshes are built once and recycled.
    /// </summary>
    public partial class World : MonoBehaviour
    {
        public const float Lane = 3.2f;
        public const float ChunkLen = 40f;
        public const int BiomeChunks = 25;
        public const int Lanes = 6;
        public const int BiomeCount = 5;
        const int Chunks = 12; // ~400 m of road ahead
        const int Variants = 4;

        public enum Kind { Normal, TunnelIn, Tunnel, TunnelOut, BridgeIn, Bridge, BridgeOut }

        public static Material Mat, GlowMat;
        class Piece { public Transform t; public GameObject glow; public int index; }
        readonly List<Piece> pieces = new List<Piece>();
        readonly Dictionary<long, Mesh> meshes = new Dictionary<long, Mesh>();
        readonly Dictionary<long, Mesh> glows = new Dictionary<long, Mesh>();
        Material roadMat;
        int seed = 1;
        bool night;

        public static float LaneX(int lane) => (lane - 2.5f) * Lane;
        /// <summary>The lane nearest to a sideways position.</summary>
        public static int LaneOf(float x) => Mathf.Clamp(Mathf.RoundToInt(x / Lane + 2.5f), 0, Lanes - 1);
        /// <summary>Lanes 0–2 are the oncoming side.</summary>
        public static bool Oncoming(int lane) => lane < 3;

        public static void InitMaterials()
        {
            if (Mat != null) return;
            Visuals.InitDetail();
            var sh = Shader.Find("Highway/PBR");
            Mat = new Material(sh != null ? sh : Shader.Find("Diffuse")) { enableInstancing = true };
            Mat.SetTexture("_Detail", Visuals.Detail);
            var g = Shader.Find("Highway/Glow");
            GlowMat = new Material(g != null ? g : Shader.Find("Sprites/Default"));
        }

        void Awake()
        {
            InitMaterials();
            roadMat = new Material(Mat);
            for (int i = 0; i < Chunks; i++)
            {
                var go = new GameObject("Road " + i);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>();
                go.AddComponent<MeshRenderer>().sharedMaterial = roadMat;
                var gl = new GameObject("Glow");
                gl.transform.SetParent(go.transform, false);
                gl.AddComponent<MeshFilter>();
                var gr = gl.AddComponent<MeshRenderer>();
                gr.sharedMaterial = GlowMat;
                gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pieces.Add(new Piece { t = go.transform, glow = gl });
            }
            ResetRoad(1);
        }

        /// <summary>Starts the road from the beginning (countryside) with a seed for the scenery.</summary>
        public void ResetRoad(int s, int startMetres = 0)
        {
            seed = s;
            startM = Mathf.Max(0, startMetres);
            for (int i = 0; i < pieces.Count; i++) Place(pieces[i], i - 1, -ChunkLen * 1.5f + i * ChunkLen);
        }

        // ---------- layout ----------

        /// <summary>Road-trip metres at piece 0 (the start of the run).</summary>
        public int startM;
        public Region RegionOf(int index) => Regions.At(startM + Mathf.Max(0, index) * ChunkLen);
        public Biome BiomeOf(int index) => Regions.Base[(int)RegionOf(index)];
        /// <summary>Piece index where the next place starts after index (or -1), relative search.</summary>
        int BoundaryNear(int index)
        {
            for (int i = index - 3; i <= index + 3; i++)
                if (i > 0 && RegionOf(i) != RegionOf(i - 1)) return i;
            return -1;
        }

        public Kind KindOf(int index, int seed)
        {
            if (index < 4) return Kind.Normal;
            int m = index % BiomeChunks;
            // crossing into the next place: always through a tunnel (2 pieces before, 3 after the border)
            int bnd = BoundaryNear(index);
            if (bnd >= 0)
            {
                int o = index - bnd;
                if (o == -2) return Kind.TunnelIn;
                if (o >= -1 && o <= 1) return Kind.Tunnel;
                if (o == 2) return Kind.TunnelOut;
                return Kind.Normal;
            }
            for (int i = index - 8; i <= index + 8; i++) if (i > 0 && RegionOf(i) != RegionOf(i - 1)) return Kind.Normal; // no extra tunnel right next to a border
            // and a tunnel every kilometre for variety
            if (index >= BiomeChunks - 2)
            {
                if (m == BiomeChunks - 2) return Kind.TunnelIn;
                if (m == BiomeChunks - 1 || m == 0 || m == 1) return Kind.Tunnel;
                if (m == 2) return Kind.TunnelOut;
            }
            // bridges in the countryside and on the coast, on some stretches
            var b = BiomeOf(index);
            if (RegionOf(index) != Region.OldMill && (b == Biome.Country || b == Biome.Coast) && Hash(index / BiomeChunks, seed) % 2 == 0)
            {
                if (m == 11) return Kind.BridgeIn;
                if (m >= 12 && m <= 14) return Kind.Bridge;
                if (m == 15) return Kind.BridgeOut;
            }
            return Kind.Normal;
        }

        static int Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return (int)((h ^ (h >> 16)) & 0x7fffffff);
            }
        }

        void Place(Piece p, int index, float z)
        {
            p.index = index;
            p.t.position = new Vector3(0, 0, z);
            var kind = KindOf(index, seed);
            var region = RegionOf(index);
            int v = kind == Kind.Normal ? Hash(index, seed) % Variants : 0;
            long key = ((long)region * 100 + (int)kind) * 100 + v;
            if (!meshes.TryGetValue(key, out var m))
            {
                BuildPiece(region, kind, v, out m, out var g);
                meshes[key] = m; glows[key] = g;
            }
            p.t.GetComponent<MeshFilter>().sharedMesh = m;
            p.glow.GetComponent<MeshFilter>().sharedMesh = glows[key];
            bool tunnel = kind == Kind.Tunnel || kind == Kind.TunnelIn || kind == Kind.TunnelOut;
            p.glow.SetActive(night || tunnel);
            // tunnels cast the sun's shadow (dark inside, as seen from outside); cars switch their lights on before them
            p.t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        /// <summary>Scrolls the road by dz metres.</summary>
        public void Scroll(float dz)
        {
            float maxZ = float.MinValue; int maxI = 0;
            foreach (var p in pieces)
            {
                p.t.position += Vector3.back * dz;
                if (p.t.position.z > maxZ) { maxZ = p.t.position.z; maxI = p.index; }
            }
            foreach (var p in pieces)
            {
                if (p.t.position.z < -ChunkLen * 2f)
                {
                    maxZ += ChunkLen; maxI++;
                    Place(p, maxI, maxZ);
                }
            }
        }

        Piece PieceAt(float z)
        {
            foreach (var p in pieces)
                if (z >= p.t.position.z - ChunkLen * 0.5f && z < p.t.position.z + ChunkLen * 0.5f) return p;
            return null;
        }

        public Biome BiomeAt(float z) { var p = PieceAt(z); return p != null ? BiomeOf(p.index) : Biome.Country; }
        public Region RegionAt(float z) { var p = PieceAt(z); return p != null ? RegionOf(p.index) : RegionOf(0); }
        public Kind KindAt(float z) { var p = PieceAt(z); return p != null ? KindOf(p.index, seed) : Kind.Normal; }
        public int IndexAt(float z) { var p = PieceAt(z); return p != null ? p.index : 0; }

        /// <summary>0..1: how far under a tunnel roof the point z is.</summary>
        public float TunnelK(float z)
        {
            var p = PieceAt(z);
            if (p == null) return 0f;
            float local = z - p.t.position.z; // -20..20
            switch (KindOf(p.index, seed))
            {
                case Kind.Tunnel: return 1f;
                case Kind.TunnelIn: return Mathf.Clamp01((local + 2f) / 6f);
                case Kind.TunnelOut: return Mathf.Clamp01((2f - local) / 6f);
            }
            return 0f;
        }

        public void SetNight(bool on)
        {
            night = on;
            foreach (var p in pieces)
            {
                var k = KindOf(p.index, seed);
                p.glow.SetActive(on || k == Kind.Tunnel || k == Kind.TunnelIn || k == Kind.TunnelOut);
            }
        }

        public void SetWet(float wet) => roadMat.SetFloat("_Wet", wet);

        // ---------- building ----------

        static readonly Color Asphalt = Pal.H("3A3C40"), Asphalt2 = Pal.H("37393D"), Line = Pal.H("E8E8E4"), Yellow = Pal.H("E9B83A");
        static readonly Color Shoulder = Pal.H("5E6064"), Rail = Pal.H("B8BEC4"), Post = Pal.H("7D838A"), Concrete = Pal.H("A7A9A6");

        static Color Ground(Biome b, int v)
        {
            switch (b)
            {
                case Biome.City: return Pal.H("8C8E8F");
                case Biome.Desert: return v % 2 == 0 ? Pal.H("D9B47A") : Pal.H("D4AD72");
                case Biome.Snow: return v % 2 == 0 ? Pal.H("E9EEF3") : Pal.H("E3E9EF");
                case Biome.Coast: return v % 2 == 0 ? Pal.H("5C9A3A") : Pal.H("578F37");
                default: return v % 2 == 0 ? Pal.H("4F8A34") : Pal.H("4A8331");
            }
        }

        public static void BuildPiece(Region region, Kind kind, int v, out Mesh body, out Mesh glow)
        {
            var biome = Regions.Base[(int)region];
            var mb = new MB();
            var gb = new MB();
            var r = new System.Random(100 + v * 31 + (int)region * 977 + (int)kind * 131);
            float L = ChunkLen, half = L * 0.5f;
            float roadW = Lane * Lanes;
            bool bridge = kind == Kind.Bridge || kind == Kind.BridgeIn || kind == Kind.BridgeOut;
            bool tunnel = kind == Kind.Tunnel || kind == Kind.TunnelIn || kind == Kind.TunnelOut;

            Road(mb, roadW, L, biome);

            if (bridge) BridgePiece(mb, gb, roadW, L, kind, biome);
            else
            {
                // ground on both sides (the coast has sea on the left)
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float x0 = roadW * 0.5f + 1.8f;
                    if (region == Region.HarbourCity && sd < 0)
                    {
                        // the harbour: a concrete quay, then the water
                        mb.Mat(0.2f, 0f, 0.6f, 0f);
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(-(x0 + 13f), -0.12f, 0)), new Vector3(26f, 0.1f, L), Pal.H("8D8F8C"));
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(-(x0 + 26.2f), -1.2f, 0)), new Vector3(0.6f, 2.3f, L), Pal.H("6E706C"));
                        mb.Mat(0.92f);
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(-(x0 + 26f + 120f), -1.6f, 0)), new Vector3(240f, 0.1f, L), Pal.H("24566E"));
                        continue;
                    }
                    if (biome == Biome.Coast && sd < 0)
                    {
                        mb.Mat(0.1f, 0f, 0f, 0.4f);
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(-(x0 + 7f), -0.14f, 0)), new Vector3(14f, 0.1f, L), Pal.H("E4CF9A")); // beach
                        mb.Mat(0.92f);
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(-(x0 + 14f + 120f), -0.5f, 0)), new Vector3(240f, 0.1f, L), Pal.H("2B7BA8")); // sea
                        continue;
                    }
                    mb.Mat(biome == Biome.Snow ? 0.35f : 0.08f, 0f, biome == Biome.City ? 0.6f : 0f, biome == Biome.City ? 0f : 1f);
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (x0 + 40f), -0.12f, 0)), new Vector3(80f, 0.1f, L), RegionGround(region, v) ?? Ground(biome, v));
                }
                if (!tunnel)
                {
                    if (!RegionReplacesRoadside(region)) Roadside(mb, gb, r, roadW, L, biome, v);
                    RegionLandmarks(mb, gb, r, roadW, L, region, v);
                }
            }
            if (tunnel)
            {
                TunnelPiece(mb, gb, roadW, L, kind);
                // inside a tunnel the sun never reaches: dark surfaces, so it looks dark from outside too
                float z0 = kind == Kind.TunnelIn ? 0f : -half, z1 = kind == Kind.TunnelOut ? 0f : half, xi = roadW * 0.5f + 2.9f;
                float zlo = kind == Kind.TunnelIn ? z0 + 0.65f : z0 - 0.01f, zhi = kind == Kind.TunnelOut ? z1 - 0.65f : z1 + 0.01f; // behind the portal face
                mb.Shade(p => p.z >= zlo && p.z <= zhi && Mathf.Abs(p.x) < xi && p.y < 7.05f, 0.3f);
            }
            if (!tunnel && !bridge && region != Region.RedCanyon) Lamps(mb, gb, roadW, L, region == Region.NeonBay || region == Region.HarbourCity ? Biome.City : biome);

            body = mb.Build("road");
            glow = gb.Build("roadglow");
        }

        static void Road(MB mb, float roadW, float L, Biome biome)
        {
            float half = L * 0.5f;
            Color a1 = biome == Biome.Desert ? Pal.H("4A4743") : Asphalt, a2 = biome == Biome.Desert ? Pal.H("47443F") : Asphalt2;
            mb.Mat(0.22f, 0f, 1f, 0f);
            for (int s = 0; s < 4; s++)
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, -0.05f, -half + L * 0.125f + s * L * 0.25f)), new Vector3(roadW, 0.1f, L * 0.25f), s % 2 == 0 ? a1 : a2);
            mb.Mat(0.15f, 0f, 1f, 0f);
            Color sh = biome == Biome.Snow ? Pal.H("C9D2DA") : Shoulder;
            for (int sd = -1; sd <= 1; sd += 2)
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (roadW * 0.5f + 0.9f), -0.06f, 0)), new Vector3(1.8f, 0.1f, L), sh);
            mb.Mat(0.45f, 0f, 0.35f, 0f);
            for (int sd = -1; sd <= 1; sd += 2)
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (roadW * 0.5f - 0.15f), 0.005f, 0)), new Vector3(0.16f, 0.02f, L), Line);
            // solid double yellow between the two directions
            for (int sd = -1; sd <= 1; sd += 2)
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * 0.13f, 0.006f, 0)), new Vector3(0.13f, 0.02f, L), Yellow);
            // dashed lane lines on each side
            foreach (float x in new[] { -2f * Lane, -Lane, Lane, 2f * Lane })
            {
                for (int d = 0; d < 4; d++)
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(x, 0.005f, -half + 2.5f + d * 10f)), new Vector3(0.14f, 0.02f, 4.5f), Line);
            }
        }

        static void RailRun(MB mb, float x, float L, int sd)
        {
            mb.Mat(0.62f, 0.85f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(x, 0.62f, 0)), new Vector3(0.08f, 0.26f, L), Rail);
            for (int p = 0; p < 10; p++)
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(x + sd * 0.08f, 0.35f, -L * 0.5f + 2f + p * 4f)), new Vector3(0.12f, 0.7f, 0.12f), Post);
        }

        static void Lamps(MB mb, MB gb, float roadW, float L, Biome biome)
        {
            if (biome == Biome.Desert) return;
            float half = L * 0.5f;
            mb.Mat(0.55f, 0.8f);
            int[] sides = biome == Biome.City ? new[] { -1, 1 } : new[] { 1 };
            foreach (int sd in sides)
                for (int p = 0; p < 2; p++)
                {
                    float z = -half + 10f + p * 20f + (sd < 0 ? 10f : 0f);
                    float x = sd * (roadW * 0.5f + 1.4f);
                    Kit.Tube(mb, Matrix4x4.Translate(new Vector3(x, 0, z)), 8, 0.1f, 0.08f, 6.5f, Post);
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(x - sd * 0.9f, 6.45f, z)), new Vector3(1.9f, 0.1f, 0.14f), Post);
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(x - sd * 1.7f, 6.32f, z)), new Vector3(0.5f, 0.12f, 0.3f), new Color(1f, 0.95f, 0.8f, 0.3f));
                    Color pool = new Color(1f, 0.85f, 0.5f, 0.14f);
                    Vector3 c = new Vector3(x - sd * 3.5f, 0.03f, z);
                    for (int k = 0; k < 10; k++)
                    {
                        float a0 = k * Mathf.PI / 5f, a1 = (k + 1) * Mathf.PI / 5f;
                        gb.TriC(c, c + new Vector3(Mathf.Cos(a0) * 4.5f, 0, Mathf.Sin(a0) * 4.5f), c + new Vector3(Mathf.Cos(a1) * 4.5f, 0, Mathf.Sin(a1) * 4.5f), pool, new Color(1f, 0.85f, 0.5f, 0f), new Color(1f, 0.85f, 0.5f, 0f));
                    }
                    Vector3 h = new Vector3(x - sd * 1.7f, 6.2f, z);
                    gb.Tri(Matrix4x4.identity, h + new Vector3(-0.7f, 0, 0), h + new Vector3(0.7f, 0, 0), h + new Vector3(0, -0.9f, 0), new Color(1f, 0.9f, 0.6f, 0.5f), Vector3.back);
                }
            mb.Mat(0.1f);
        }

        static void Roadside(MB mb, MB gb, System.Random r, float roadW, float L, Biome biome, int v)
        {
            float half = L * 0.5f;
            float x0 = roadW * 0.5f + 1.8f;
            switch (biome)
            {
                case Biome.City:
                    // raised sidewalks, then buildings right behind them
                    mb.Mat(0.2f, 0f, 0.5f, 0f);
                    for (int sd = -1; sd <= 1; sd += 2)
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (x0 + 1.5f), 0.1f, 0)), new Vector3(3f, 0.25f, L), Pal.H("B5B7B4"));
                    mb.Mat(0.4f, 0.3f);
                    for (int sd = -1; sd <= 1; sd += 2)
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (x0 - 0.1f), 0.45f, 0)), new Vector3(0.3f, 0.9f, L), Concrete);
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        float z = -half;
                        while (z < half - 4f)
                        {
                            float w = 10f + (float)r.NextDouble() * 10f;
                            w = Mathf.Min(w, half - z);
                            Building(mb, gb, r, new Vector3(sd * (x0 + 4f), 0, z + w * 0.5f), w - 1.5f, sd);
                            z += w;
                        }
                    }
                    return;
                case Biome.Desert:
                    for (int sd = -1; sd <= 1; sd += 2) RailRun(mb, sd * (x0 - 0.2f), L, sd);
                    for (int i = 0; i < 10; i++)
                    {
                        int sd = r.NextDouble() < 0.5 ? -1 : 1;
                        float x = sd * (x0 + 4f + (float)r.NextDouble() * 34f), z = -half + (float)r.NextDouble() * L;
                        if (r.NextDouble() < 0.55) Cactus(mb, new Vector3(x, -0.08f, z), r);
                        else { mb.Mat(0.15f); Kit.Rock(mb, Matrix4x4.TRS(new Vector3(x, -0.1f, z), Quaternion.Euler(0, r.Next(360), 0), Vector3.one * 1.3f), r.Next(1000), 1.4f); }
                    }
                    if (v % 2 == 0)
                    {
                        // a mesa in the distance
                        int sd = v % 4 == 0 ? -1 : 1;
                        mb.Mat(0.1f);
                        Kit.Box(mb, Matrix4x4.TRS(new Vector3(sd * 55f, 8f, 0), Quaternion.Euler(0, 12, 0), Vector3.one), new Vector3(24f, 16f, 30f), Pal.H("B5643A"));
                        Kit.Box(mb, Matrix4x4.TRS(new Vector3(sd * 55f, 16.5f, 0), Quaternion.Euler(0, 12, 0), Vector3.one), new Vector3(26f, 1.2f, 32f), Pal.H("C47547"));
                    }
                    return;
                case Biome.Snow:
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        RailRun(mb, sd * (x0 - 0.2f), L, sd);
                        mb.Mat(0.4f);
                        for (int k = 0; k < 5; k++) // snow banks
                            Kit.Ico(mb, Matrix4x4.TRS(new Vector3(sd * (x0 + 0.8f), -0.1f, -half + 4f + k * 8f + (float)r.NextDouble() * 3f), Quaternion.identity, new Vector3(1.4f, 0.55f, 3.2f)), 1, Pal.H("F4F7FA"), 0.2f, 0.05f, r.Next(1000));
                    }
                    for (int i = 0; i < 18; i++)
                    {
                        int sd = r.NextDouble() < 0.5 ? -1 : 1;
                        float x = sd * (x0 + 4f + (float)r.NextDouble() * 34f), z = -half + (float)r.NextDouble() * L;
                        SnowPine(mb, new Vector3(x, -0.08f, z), r);
                    }
                    return;
                case Biome.Coast:
                    RailRun(mb, -(x0 - 0.2f), L, -1);
                    RailRun(mb, x0 - 0.2f, L, 1);
                    for (int i = 0; i < 4; i++) Palm(mb, new Vector3(-(x0 + 3f + (float)r.NextDouble() * 9f), -0.1f, -half + (float)r.NextDouble() * L), r);
                    for (int i = 0; i < 10; i++)
                    {
                        float x = x0 + 4f + (float)r.NextDouble() * 34f, z = -half + (float)r.NextDouble() * L;
                        if (r.NextDouble() < 0.5) Palm(mb, new Vector3(x, -0.1f, z), r);
                        else { mb.Mat(0.1f); Kit.Bush(mb, Matrix4x4.TRS(new Vector3(x, -0.08f, z), Quaternion.Euler(0, r.Next(360), 0), Vector3.one * 1.4f), r.Next(1000)); }
                    }
                    if (v == 1) { mb.Mat(0.1f); House(mb, new Vector3(x0 + 16f, 0, -8f), r); }
                    return;
                default: // countryside
                    for (int sd = -1; sd <= 1; sd += 2) RailRun(mb, sd * (x0 - 0.2f), L, sd);
                    mb.Mat(0.1f);
                    int props = 14 + r.Next(10);
                    for (int i = 0; i < props; i++)
                    {
                        int sd = r.NextDouble() < 0.5 ? -1 : 1;
                        float x = sd * (roadW * 0.5f + 4f + (float)r.NextDouble() * 34f);
                        float z = -half + (float)r.NextDouble() * L;
                        int sdd = r.Next(10000);
                        var m = Matrix4x4.TRS(new Vector3(x, -0.08f, z), Quaternion.Euler(0, r.Next(360), 0), Vector3.one * (1.2f + (float)r.NextDouble() * 0.8f));
                        double k = r.NextDouble();
                        if (k < 0.4) Kit.PineTree(mb, m, sdd);
                        else if (k < 0.72) Kit.RoundTree(mb, m, sdd);
                        else if (k < 0.88) Kit.Bush(mb, m, sdd);
                        else Kit.Rock(mb, m, sdd, 1.2f);
                    }
                    if (v % 3 == 1) House(mb, new Vector3(-(roadW * 0.5f + 18f), 0, 4f), r);
                    if (v % 3 == 2) House(mb, new Vector3(roadW * 0.5f + 16f, 0, -8f), r);
                    return;
            }
        }

        static void Building(MB mb, MB gb, System.Random r, Vector3 p, float w, int sd)
        {
            Color[] walls = { Pal.H("9AA3AB"), Pal.H("B9A88F"), Pal.H("7D8690"), Pal.H("C7C2B8"), Pal.H("5E6B78"), Pal.H("A86F57") };
            Color wall = walls[r.Next(walls.Length)];
            float h = 9f + (float)r.NextDouble() * 34f, d = 12f + (float)r.NextDouble() * 10f;
            Vector3 c = p + new Vector3(sd * d * 0.5f, h * 0.5f, 0);
            mb.Mat(0.3f, 0.1f);
            Kit.Box(mb, Matrix4x4.Translate(c), new Vector3(d, h, w), wall);
            Kit.Box(mb, Matrix4x4.Translate(c + new Vector3(0, h * 0.5f + 0.3f, 0)), new Vector3(d + 0.4f, 0.6f, w + 0.4f), wall * 0.85f);
            // windows on the road side: glassy by day, some lit at night
            float face = p.x - sd * 0.02f;
            int floors = Mathf.FloorToInt((h - 3f) / 3.2f), cols = Mathf.Max(1, Mathf.FloorToInt((w - 1f) / 2.4f));
            for (int f = 0; f < floors; f++)
                for (int k = 0; k < cols; k++)
                {
                    float y = 3.6f + f * 3.2f, z = p.z - w * 0.5f + 1.2f + k * ((w - 2.4f) / Mathf.Max(1, cols - 1));
                    if (cols == 1) z = p.z;
                    bool lit = r.NextDouble() < 0.45;
                    mb.Mat(0.92f, 0.3f);
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(face, y, z)), new Vector3(0.06f, 1.7f, 1.5f), lit ? new Color(1f, 0.85f, 0.55f, 0.55f) : Pal.H("2D3B4A"));
                }
            // shop front at street level
            mb.Mat(0.9f, 0.2f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(face, 1.4f, p.z)), new Vector3(0.06f, 2.2f, w * 0.8f), new Color(0.75f, 0.9f, 1f, 0.6f));
        }

        static void Cactus(MB mb, Vector3 p, System.Random r)
        {
            Color g = Pal.H("4E7D3A");
            mb.Mat(0.25f);
            float h = 2.5f + (float)r.NextDouble() * 2.5f;
            Kit.Tube(mb, Matrix4x4.Translate(p), 8, 0.3f, 0.26f, h, g);
            Kit.Ball(mb, Matrix4x4.TRS(p + Vector3.up * h, Quaternion.identity, Vector3.one * 0.26f), 8, g);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                if (r.NextDouble() < 0.3) continue;
                float y = h * (0.35f + (float)r.NextDouble() * 0.25f);
                Kit.Box(mb, Matrix4x4.Translate(p + new Vector3(sd * 0.5f, y, 0)), new Vector3(0.7f, 0.36f, 0.36f), g);
                Kit.Tube(mb, Matrix4x4.Translate(p + new Vector3(sd * 0.75f, y, 0)), 8, 0.18f, 0.16f, 1.2f, g);
            }
        }

        static void SnowPine(MB mb, Vector3 p, System.Random r)
        {
            float s = 1.1f + (float)r.NextDouble() * 0.9f;
            mb.Mat(0.15f);
            Kit.Cone(mb, Matrix4x4.TRS(p, Quaternion.identity, Vector3.one * s), 6, 0.28f, 0.2f, 1.1f, Pal.H("5D4037"), 0.1f, 1);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.8f + i * 0.85f, rad = 1.5f - i * 0.38f;
                var m = Matrix4x4.TRS(p + Vector3.up * y * s, Quaternion.Euler(0, i * 23, 0), Vector3.one * s);
                Kit.Cone(mb, m, 7, rad, 0f, 1.5f, Pal.H("2F5D46"), 0.15f, i + 3);
                mb.Mat(0.45f);
                Kit.Cone(mb, m * Matrix4x4.Translate(Vector3.up * 0.55f), 7, rad * 0.66f, 0f, 1.0f, Pal.H("F3F6F9"), 0.04f, i + 9);
                mb.Mat(0.15f);
            }
        }

        static void Palm(MB mb, Vector3 p, System.Random r)
        {
            float h = 5f + (float)r.NextDouble() * 3f;
            float lean = ((float)r.NextDouble() - 0.5f) * 0.25f;
            mb.Mat(0.2f);
            Vector3 cur = p;
            for (int i = 0; i < 6; i++)
            {
                Vector3 next = p + new Vector3(lean * h * Mathf.Pow((i + 1) / 6f, 2f), h * (i + 1) / 6f, 0);
                var dir = next - cur;
                Kit.Tube(mb, Matrix4x4.TRS(cur, Quaternion.FromToRotation(Vector3.up, dir), Vector3.one), 7, 0.22f - i * 0.02f, 0.2f - i * 0.02f, dir.magnitude + 0.05f, Pal.H("8D6E4A"));
                cur = next;
            }
            Color leaf = Pal.H("3F8F3A");
            for (int k = 0; k < 7; k++)
            {
                float a = k * Mathf.PI * 2f / 7f + (float)r.NextDouble() * 0.3f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 side = Vector3.Cross(d, Vector3.up) * 0.45f;
                Vector3 mid = cur + d * 1.6f + Vector3.up * 0.25f, tip = cur + d * 3.0f + Vector3.down * 0.9f;
                mb.Tri(Matrix4x4.identity, cur, mid + side, mid - side, leaf, Vector3.up);
                mb.Tri(Matrix4x4.identity, mid + side, tip, mid - side, leaf * 0.9f, Vector3.up);
            }
        }

        static void TunnelPiece(MB mb, MB gb, float roadW, float L, Kind kind)
        {
            float half = L * 0.5f, x0 = roadW * 0.5f + 1.8f, H = 7f;
            // covered stretch (the portal sits in the middle of the in/out pieces)
            float z0 = kind == Kind.TunnelIn ? 0f : -half, z1 = kind == Kind.TunnelOut ? 0f : half;
            float len = z1 - z0, zc = (z0 + z1) * 0.5f;
            Color wall = Pal.H("8E8F8C"), tile = Pal.H("D8D6CF");
            mb.Mat(0.35f);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (x0 + 0.5f), H * 0.5f, zc)), new Vector3(1f, H, len), wall);
                mb.Mat(0.6f);
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (x0 - 0.02f), 2.2f, zc)), new Vector3(0.04f, 3.2f, len), tile); // tiled lower wall
                mb.Mat(0.35f);
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (x0 - 0.3f), 0.25f, zc)), new Vector3(0.6f, 0.5f, len), Concrete); // kerb
            }
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, H + 0.5f, zc)), new Vector3(roadW + 6f, 1f, len), Pal.H("6E6F6C"));
            // ceiling light strips (always lit)
            for (float z = z0 + 2f; z < z1; z += 6f)
            {
                mb.Mat(0.9f);
                for (int sd = -1; sd <= 1; sd += 2)
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * 1.5f * Lane, H - 0.05f, z + 1.5f)), new Vector3(0.35f, 0.08f, 3f), new Color(1f, 0.92f, 0.7f, 0f)); // over each carriageway
                Color pool = new Color(1f, 0.8f, 0.5f, 0.12f), edge = new Color(1f, 0.8f, 0.5f, 0f);
                Vector3 c = new Vector3(0, 0.03f, z + 1.5f);
                for (int k = 0; k < 10; k++)
                {
                    float a0 = k * Mathf.PI / 5f, a1 = (k + 1) * Mathf.PI / 5f;
                    gb.TriC(c, c + new Vector3(Mathf.Cos(a0) * 10f, 0, Mathf.Sin(a0) * 3.5f), c + new Vector3(Mathf.Cos(a1) * 10f, 0, Mathf.Sin(a1) * 3.5f), pool, edge, edge);
                }
            }
            if (kind == Kind.TunnelIn || kind == Kind.TunnelOut)
            {
                // portal face and the hillside above it
                float pz = kind == Kind.TunnelIn ? z0 : z1;
                mb.Mat(0.3f);
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, H + 2.5f, pz)), new Vector3(roadW + 12f, 4f, 1.2f), Pal.H("7A7B78"));
                for (int sd = -1; sd <= 1; sd += 2)
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (x0 + 6f), (H + 4.5f) * 0.5f, pz)), new Vector3(10f, H + 4.5f, 1.2f), Pal.H("7A7B78"));
                mb.Mat(0.08f);
                float hz = kind == Kind.TunnelIn ? 20f : -20f;
                // the hill: a cap over the roof plus a hill on each side, all clear of the roadway
                // (one big blob used to reach down through the road and fill the first 40 m of the tunnel)
                Kit.Ico(mb, Matrix4x4.TRS(new Vector3(0, H + 6.8f, pz + hz), Quaternion.identity, new Vector3(x0 + 10f, 4.6f, 17f)), 1, Pal.H("5E6B50"), 0.15f, 0.12f, 7);
                for (int sd = -1; sd <= 1; sd += 2)
                    Kit.Ico(mb, Matrix4x4.TRS(new Vector3(sd * (x0 + 30f), 3f, pz + hz), Quaternion.identity, new Vector3(24f, 12f, 19f)), 1, Pal.H("5E6B50"), 0.15f, 0.12f, 8 + sd);
                // a stripe of chevrons over the entrance
                mb.Mat(0.6f);
                for (int k = -3; k <= 3; k++)
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(k * 1.6f, H + 0.9f, pz + (kind == Kind.TunnelIn ? -0.62f : 0.62f))), new Vector3(0.8f, 0.5f, 0.02f), k % 2 == 0 ? Yellow : Pal.H("222222"));
            }
        }

        static void BridgePiece(MB mb, MB gb, float roadW, float L, Kind kind, Biome biome)
        {
            float half = L * 0.5f, x0 = roadW * 0.5f + 1.8f;
            mb.Mat(0.25f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, -0.9f, 0)), new Vector3(roadW + 4.6f, 1.6f, L), Concrete); // deck
            mb.Mat(0.92f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, -14f, 0)), new Vector3(600f, 0.1f, L), biome == Biome.Coast ? Pal.H("2B7BA8") : Pal.H("356F8E")); // water
            for (int sd = -1; sd <= 1; sd += 2)
            {
                mb.Mat(0.35f);
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (x0 + 0.2f), 0.5f, 0)), new Vector3(0.5f, 1.0f, L), Concrete); // parapet
                mb.Mat(0.6f, 0.9f);
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (x0 + 0.2f), 1.2f, 0)), new Vector3(0.08f, 0.08f, L), Rail);
            }
            if (kind == Kind.Bridge)
            {
                // a pier below and a cable tower with stays
                mb.Mat(0.3f);
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, -8f, 0)), new Vector3(6f, 12f, 4f), Concrete);
                mb.Mat(0.45f, 0.4f);
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (x0 + 1.2f), 11f, 0)), new Vector3(1.2f, 22f, 1.6f), Pal.H("C8483C"));
                    for (int k = 1; k <= 4; k++)
                        for (int dz = -1; dz <= 1; dz += 2)
                        {
                            Vector3 a = new Vector3(sd * (x0 + 1.2f), 21f - k * 1.2f, 0), b = new Vector3(sd * (x0 + 0.3f), 1.2f, dz * k * 4.6f);
                            var dir = b - a;
                            Kit.Box(mb, Matrix4x4.TRS((a + b) * 0.5f, Quaternion.LookRotation(dir), Vector3.one), new Vector3(0.06f, 0.06f, dir.magnitude), Pal.H("E0E0E0"));
                        }
                }
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 21.5f, 0)), new Vector3(roadW + 8f, 1.2f, 1.6f), Pal.H("C8483C"));
            }
            else
            {
                // abutment and embankment back onto land
                float ez = kind == Kind.BridgeIn ? -half + 6f : half - 6f;
                mb.Mat(0.08f, 0f, 0f, 1f);
                for (int sd = -1; sd <= 1; sd += 2)
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * (x0 + 40f), -0.12f, ez)), new Vector3(80f, 0.1f, 12f), Ground(biome, 0));
                mb.Mat(0.3f);
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, -7f, ez + (kind == Kind.BridgeIn ? 6f : -6f))), new Vector3(roadW + 10f, 14f, 1.5f), Concrete);
            }
        }

        static void House(MB mb, Vector3 p, System.Random r)
        {
            Color[] walls = { Pal.H("F5E6CA"), Pal.H("E8D5B9"), Pal.H("CFD8DC"), Pal.H("FFE0B2") };
            Color wall = walls[r.Next(walls.Length)];
            Kit.Box(mb, Matrix4x4.TRS(p + new Vector3(0, 2f, 0), Quaternion.identity, Vector3.one), new Vector3(7f, 4f, 6f), wall);
            Color roof = Pal.H("B5483B");
            for (int s = -1; s <= 1; s += 2)
                Kit.Box(mb, Matrix4x4.TRS(p + new Vector3(0, 4.9f, s * 1.55f), Quaternion.Euler(s * 32f, 0, 0), Vector3.one), new Vector3(7.6f, 0.25f, 3.9f), roof);
            Kit.Box(mb, Matrix4x4.TRS(p + new Vector3(3.51f, 1.0f, 0), Quaternion.identity, Vector3.one), new Vector3(0.05f, 2f, 1.1f), Pal.H("6D4C41"));
            for (int w = -1; w <= 1; w += 2)
                Kit.Box(mb, Matrix4x4.TRS(p + new Vector3(3.51f, 2.4f, w * 1.8f), Quaternion.identity, Vector3.one), new Vector3(0.05f, 1f, 1f), Pal.H("90CAF9"));
        }
    }
}
