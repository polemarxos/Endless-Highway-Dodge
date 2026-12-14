using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// The endless road. The player car stays at z = 0 and the world scrolls toward -Z.
    /// Road pieces are built once (a few variants) and recycled.
    /// </summary>
    public class World : MonoBehaviour
    {
        public const float Lane = 3.2f;
        public const float ChunkLen = 40f;
        const int Chunks = 9;
        const int Variants = 6;

        public static Material Mat, GlowMat;
        readonly List<Transform> chunks = new List<Transform>();
        readonly List<GameObject> chunkGlows = new List<GameObject>();
        Mesh[] variantMesh, variantGlow;
        Material roadMat;

        public static float LaneX(int lane) => (lane - 1) * Lane;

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
            variantMesh = new Mesh[Variants];
            variantGlow = new Mesh[Variants];
            for (int v = 0; v < Variants; v++) BuildVariant(v, out variantMesh[v], out variantGlow[v]);
            for (int i = 0; i < Chunks; i++)
            {
                var go = new GameObject("Road " + i);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>();
                go.AddComponent<MeshRenderer>().sharedMaterial = roadMat;
                var gl = new GameObject("Glow");
                gl.transform.SetParent(go.transform, false);
                gl.AddComponent<MeshFilter>();
                gl.AddComponent<MeshRenderer>().sharedMaterial = GlowMat;
                chunkGlows.Add(gl);
                chunks.Add(go.transform);
                Place(i, -ChunkLen * 1.5f + i * ChunkLen);
            }
        }

        void Place(int i, float z)
        {
            var t = chunks[i];
            t.position = new Vector3(0, 0, z);
            int v = Random.Range(0, Variants);
            t.GetComponent<MeshFilter>().sharedMesh = variantMesh[v];
            chunkGlows[i].GetComponent<MeshFilter>().sharedMesh = variantGlow[v];
        }

        /// <summary>Scrolls the road by dz metres.</summary>
        public void Scroll(float dz)
        {
            float maxZ = float.MinValue;
            foreach (var t in chunks) { t.position += Vector3.back * dz; if (t.position.z > maxZ) maxZ = t.position.z; }
            for (int i = 0; i < chunks.Count; i++)
            {
                if (chunks[i].position.z < -ChunkLen * 2f)
                {
                    Place(i, maxZ + ChunkLen);
                    maxZ += ChunkLen;
                }
            }
        }

        public void SetNight(bool on) { foreach (var g in chunkGlows) g.SetActive(on); }

        public void SetWet(float wet)
        {
            roadMat.SetFloat("_Wet", wet);
        }

        // ---------- building ----------

        static readonly Color Asphalt = Pal.H("4A4D52"), Asphalt2 = Pal.H("46494D"), Line = Pal.H("E8E8E4"), Yellow = Pal.H("E9B83A");
        static readonly Color Shoulder = Pal.H("5E6064"), Grass = Pal.H("5E8E3E"), Grass2 = Pal.H("57873A"), Rail = Pal.H("B8BEC4"), Post = Pal.H("7D838A");

        void BuildVariant(int v, out Mesh body, out Mesh glow)
        {
            var mb = new MB();
            var gb = new MB();
            var r = new System.Random(100 + v * 31);
            float L = ChunkLen, half = L * 0.5f;
            float roadW = Lane * 3f;

            // asphalt in two shades of strips
            mb.Mat(0.22f, 0f, 1f, 0f);
            for (int s = 0; s < 4; s++)
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, -0.05f, -half + L * 0.125f + s * L * 0.25f), Quaternion.identity, Vector3.one), new Vector3(roadW, 0.1f, L * 0.25f), s % 2 == 0 ? Asphalt : Asphalt2);
            // shoulders
            mb.Mat(0.15f, 0f, 1f, 0f);
            for (int sd = -1; sd <= 1; sd += 2)
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(sd * (roadW * 0.5f + 0.9f), -0.06f, 0), Quaternion.identity, Vector3.one), new Vector3(1.8f, 0.1f, L), Shoulder);
            // edge lines (painted, slightly glossy)
            mb.Mat(0.45f, 0f, 0.35f, 0f);
            for (int sd = -1; sd <= 1; sd += 2)
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(sd * (roadW * 0.5f - 0.15f), 0.005f, 0), Quaternion.identity, Vector3.one), new Vector3(0.16f, 0.02f, L), sd < 0 ? Yellow : Line);
            // dashed lane lines
            for (int ln = 0; ln < 2; ln++)
            {
                float x = -Lane * 0.5f + ln * Lane;
                for (int d = 0; d < 4; d++)
                    Kit.Box(mb, Matrix4x4.TRS(new Vector3(x, 0.005f, -half + 2.5f + d * 10f), Quaternion.identity, Vector3.one), new Vector3(0.14f, 0.02f, 4.5f), Line);
            }

            // grass banks
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float x0 = roadW * 0.5f + 1.8f;
                mb.Mat(0.08f, 0f, 0f, 1f);
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(sd * (x0 + 40f), -0.12f, 0), Quaternion.identity, Vector3.one), new Vector3(80f, 0.1f, L), v % 2 == 0 ? Grass : Grass2);
                // guard rail (galvanised steel)
                mb.Mat(0.62f, 0.85f);
                float rx = sd * (x0 - 0.2f);
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(rx, 0.62f, 0), Quaternion.identity, Vector3.one), new Vector3(0.08f, 0.26f, L), Rail);
                for (int p = 0; p < 10; p++)
                    Kit.Box(mb, Matrix4x4.TRS(new Vector3(rx + sd * 0.08f, 0.35f, -half + 2f + p * 4f), Quaternion.identity, Vector3.one), new Vector3(0.12f, 0.7f, 0.12f), Post);
            }

            // street lamps on the right side (glow at night)
            mb.Mat(0.55f, 0.8f);
            for (int p = 0; p < 2; p++)
            {
                float z = -half + 10f + p * 20f;
                float x = roadW * 0.5f + 1.4f;
                Kit.Cone(mb, Matrix4x4.TRS(new Vector3(x, 0, z), Quaternion.identity, Vector3.one), 6, 0.1f, 0.08f, 6.5f, Post, 0.05f, p);
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(x - 0.9f, 6.45f, z), Quaternion.identity, Vector3.one), new Vector3(1.9f, 0.1f, 0.14f), Post);
                Kit.Box(mb, Matrix4x4.TRS(new Vector3(x - 1.7f, 6.32f, z), Quaternion.identity, Vector3.one), new Vector3(0.5f, 0.12f, 0.3f), new Color(1f, 0.95f, 0.8f, 0.3f));
                // light pool on the road
                Color pool = new Color(1f, 0.85f, 0.5f, 0.14f);
                Vector3 c = new Vector3(x - 3.5f, 0.03f, z);
                for (int k = 0; k < 8; k++)
                {
                    float a0 = k * Mathf.PI / 4f, a1 = (k + 1) * Mathf.PI / 4f;
                    gb.Tri(Matrix4x4.identity, c, c + new Vector3(Mathf.Cos(a0) * 4f, 0, Mathf.Sin(a0) * 4f), c + new Vector3(Mathf.Cos(a1) * 4f, 0, Mathf.Sin(a1) * 4f), pool, Vector3.up);
                }
                Vector3 h = new Vector3(x - 1.7f, 6.2f, z);
                Color halo = new Color(1f, 0.9f, 0.6f, 0.5f);
                gb.Tri(Matrix4x4.identity, h + new Vector3(-0.7f, 0, 0), h + new Vector3(0.7f, 0, 0), h + new Vector3(0, -0.9f, 0), halo, Vector3.back);
            }

            // scenery: trees, bushes, rocks, the odd house
            mb.Mat(0.1f);
            int props = 14 + r.Next(10);
            for (int i = 0; i < props; i++)
            {
                int sd = r.NextDouble() < 0.5 ? -1 : 1;
                float x = sd * (roadW * 0.5f + 4f + (float)r.NextDouble() * 34f);
                float z = -half + (float)r.NextDouble() * L;
                int seed = r.Next(10000);
                var m = Matrix4x4.TRS(new Vector3(x, -0.08f, z), Quaternion.Euler(0, r.Next(360), 0), Vector3.one * (1.2f + (float)r.NextDouble() * 0.8f));
                double k = r.NextDouble();
                if (k < 0.4) Kit.PineTree(mb, m, seed);
                else if (k < 0.72) Kit.RoundTree(mb, m, seed);
                else if (k < 0.88) Kit.Bush(mb, m, seed);
                else Kit.Rock(mb, m, seed, 1.2f);
            }
            if (v % 3 == 1) House(mb, new Vector3(-(roadW * 0.5f + 18f), 0, 4f), r);
            if (v % 3 == 2) House(mb, new Vector3(roadW * 0.5f + 16f, 0, -8f), r);

            body = mb.Build("road" + v);
            glow = gb.Build("roadglow" + v);
        }

        static void House(MB mb, Vector3 p, System.Random r)
        {
            Color[] walls = { Pal.H("F5E6CA"), Pal.H("E8D5B9"), Pal.H("CFD8DC"), Pal.H("FFE0B2") };
            Color wall = walls[r.Next(walls.Length)];
            Kit.Box(mb, Matrix4x4.TRS(p + new Vector3(0, 2f, 0), Quaternion.identity, Vector3.one), new Vector3(7f, 4f, 6f), wall);
            // roof (two slopes)
            Color roof = Pal.H("B5483B");
            for (int s = -1; s <= 1; s += 2)
                Kit.Box(mb, Matrix4x4.TRS(p + new Vector3(0, 4.9f, s * 1.55f), Quaternion.Euler(s * 32f, 0, 0), Vector3.one), new Vector3(7.6f, 0.25f, 3.9f), roof);
            Kit.Box(mb, Matrix4x4.TRS(p + new Vector3(3.51f, 1.0f, 0), Quaternion.identity, Vector3.one), new Vector3(0.05f, 2f, 1.1f), Pal.H("6D4C41"));
            for (int w = -1; w <= 1; w += 2)
                Kit.Box(mb, Matrix4x4.TRS(p + new Vector3(3.51f, 2.4f, w * 1.8f), Quaternion.identity, Vector3.one), new Vector3(0.05f, 1f, 1f), Pal.H("90CAF9"));
        }
    }
}
