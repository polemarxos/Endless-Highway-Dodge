using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>Crash effects: flying debris (body panels, trim, glass shards) and a burst of sparks.</summary>
    public partial class GameManager
    {
        class Bit { public Transform t; public Vector3 v, spin; public float life; public MeshFilter mf; }
        readonly List<Bit> bits = new List<Bit>();
        readonly List<Bit> bitPool = new List<Bit>();
        readonly Dictionary<int, Mesh> bitMeshes = new Dictionary<int, Mesh>();
        ParticleSystem sparks;

        Mesh BitMesh(int kind, Color paint)
        {
            int key = kind == 0 ? ((int)(paint.r * 255) << 16 | (int)(paint.g * 255) << 8 | (int)(paint.b * 255)) : -kind;
            if (bitMeshes.TryGetValue(key, out var m)) return m;
            var mb = new MB();
            switch (kind)
            {
                case 0: mb.Mat(0.85f, 0.3f); Kit.Box(mb, Matrix4x4.identity, new Vector3(0.45f, 0.06f, 0.35f), paint); break;       // body panel
                case 1: mb.Mat(0.3f); Kit.Box(mb, Matrix4x4.identity, new Vector3(0.3f, 0.12f, 0.12f), Pal.H("202224")); break;      // bumper trim
                case 2: mb.Mat(0.97f, 0.2f); Kit.Box(mb, Matrix4x4.identity, new Vector3(0.14f, 0.02f, 0.1f), new Color(0.7f, 0.85f, 0.95f)); break; // glass
                default: mb.Mat(0.8f, 1f); Kit.Box(mb, Matrix4x4.identity, new Vector3(0.2f, 0.04f, 0.06f), Pal.H("C9CED3")); break;  // chrome
            }
            m = mb.Build("bit");
            bitMeshes[key] = m;
            return m;
        }

        /// <summary>Throws debris and sparks from a point. heavy = a proper impact with glass.</summary>
        void Burst(Vector3 at, Color paint, int n, bool heavy)
        {
            for (int i = 0; i < n; i++)
            {
                Bit b;
                if (bitPool.Count > 0) { b = bitPool[bitPool.Count - 1]; bitPool.RemoveAt(bitPool.Count - 1); }
                else
                {
                    var go = new GameObject("Bit");
                    b = new Bit { t = go.transform, mf = go.AddComponent<MeshFilter>() };
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = World.Mat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                int kind = heavy ? (i % 5 == 0 ? 2 : i % 5 == 1 ? 2 : i % 5 == 2 ? 1 : i % 5 == 3 ? 3 : 0) : (i % 3 == 0 ? 1 : 0);
                b.mf.sharedMesh = BitMesh(kind, paint);
                b.t.position = at + Random.insideUnitSphere * 0.5f;
                b.t.rotation = Random.rotation;
                b.t.localScale = Vector3.one * Random.Range(0.6f, 1.3f);
                b.v = new Vector3(Random.Range(-7f, 7f), Random.Range(3f, 10f), Random.Range(-2f, 8f) + speed * 0.6f);
                b.spin = Random.insideUnitSphere * 900f;
                b.life = Random.Range(1.8f, 3f);
                b.t.gameObject.SetActive(true);
                bits.Add(b);
            }
            if (sparks == null)
            {
                var go = new GameObject("Sparks");
                sparks = go.AddComponent<ParticleSystem>();
                sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = sparks.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 16f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.4f, 1f), new Color(1f, 0.5f, 0.1f, 1f));
                main.gravityModifier = 1.5f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 300;
                var em = sparks.emission; em.rateOverTime = 0f;
                var sh = sparks.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 0.3f;
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.06f; r.lengthScale = 1f;
                r.sharedMaterial = World.GlowMat;
            }
            sparks.transform.position = at;
            sparks.transform.rotation = Quaternion.Euler(-90f, 0, 0);
            sparks.Emit(heavy ? 70 : 30);
        }

        void UpdateBits(float dt)
        {
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                b.life -= dt;
                b.v += Vector3.down * 20f * dt;
                var p = b.t.position + (b.v + Vector3.back * speed) * dt;
                if (p.y < 0.03f && b.v.y < 0f)
                {
                    p.y = 0.03f;
                    b.v = new Vector3(b.v.x * 0.55f, -b.v.y * 0.3f, b.v.z * 0.55f);
                    b.spin *= 0.5f;
                }
                b.t.position = p;
                b.t.rotation = Quaternion.Euler(b.spin * dt) * b.t.rotation;
                if (b.life < 0.4f) b.t.localScale *= Mathf.Max(0f, 1f - dt * 3f);
                if (b.life <= 0f || p.z < -40f)
                {
                    b.t.gameObject.SetActive(false);
                    bits.RemoveAt(i);
                    bitPool.Add(b);
                }
            }
        }

        void ClearBits()
        {
            foreach (var b in bits) { b.t.gameObject.SetActive(false); bitPool.Add(b); }
            bits.Clear();
            if (sparks != null) sparks.Clear();
        }
    }
}
