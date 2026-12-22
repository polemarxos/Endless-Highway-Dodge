using UnityEngine;

namespace Highway
{
    /// <summary>
    /// Sky, sun, ambient light, fog, live reflections, shadows, distant hills and post-processing.
    /// High graphics: shadows, HDR + bloom/tone mapping, real-time reflections. Low: none of those.
    /// </summary>
    public class Visuals : MonoBehaviour
    {
        public static Visuals I;
        public static Texture2D Detail;

        public Light sun;
        Material sky, far;
        ReflectionProbe probe;
        PostFX post;
        Camera cam;
        Transform hills;
        float probeT;
        public bool high;

        public static void InitDetail()
        {
            if (Detail != null) return;
            const int S = 256;
            Detail = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = "detail" };
            var px = new Color32[S * S];
            var rnd = new System.Random(5);
            float[,] g1 = Grid(rnd, 8), g2 = Grid(rnd, 16), g3 = Grid(rnd, 4), g4 = Grid(rnd, 32);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = x / (float)S, v = y / (float)S;
                    // asphalt: fine grain with bright and dark stones
                    float grain = Noise(g4, u, v) * 0.5f + Noise(g2, u, v) * 0.25f + (float)rnd.NextDouble() * 0.35f;
                    double sp = rnd.NextDouble();
                    if (sp < 0.03) grain += 0.45f; else if (sp < 0.07) grain -= 0.3f;
                    float grass = Noise(g1, u, v) * 0.6f + Noise(g2, u, v) * 0.3f + (float)rnd.NextDouble() * 0.15f;
                    float patch = Noise(g3, u, v) * 0.7f + Noise(g1, u, v) * 0.3f;
                    px[y * S + x] = new Color32((byte)(Mathf.Clamp01(grain * 0.85f) * 255), (byte)(Mathf.Clamp01(grass) * 255), (byte)(Mathf.Clamp01(patch) * 255), 255);
                }
            Detail.SetPixels32(px);
            Detail.Apply(true);
        }

        static float[,] Grid(System.Random r, int n)
        {
            var g = new float[n, n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) g[i, j] = (float)r.NextDouble();
            return g;
        }

        /// <summary>Tileable value noise.</summary>
        static float Noise(float[,] g, float u, float v)
        {
            int n = g.GetLength(0);
            float x = u * n, y = v * n;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int a = ((x0 % n) + n) % n, b = (a + 1) % n, c = ((y0 % n) + n) % n, d = (c + 1) % n;
            return Mathf.Lerp(Mathf.Lerp(g[a, c], g[b, c], fx), Mathf.Lerp(g[a, d], g[b, d], fx), fy);
        }

        public void Init(Camera c)
        {
            I = this;
            cam = c;
            InitDetail();

            sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.shadowBias = 0.06f;
            sun.shadowNormalBias = 0.5f;
            sun.transform.rotation = Quaternion.Euler(42f, -32f, 0f);

            var ss = Shader.Find("Highway/Sky");
            if (ss != null)
            {
                sky = new Material(ss);
                RenderSettings.skybox = sky;
                cam.clearFlags = CameraClearFlags.Skybox;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.sun = sun;

            var pgo = new GameObject("Reflections");
            probe = pgo.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.resolution = 128;
            probe.size = new Vector3(400, 200, 400);
            probe.transform.position = new Vector3(0, 1.2f, 0);
            probe.cullingMask = ~(1 << GameManager.PlayerLayer);
            probe.farClipPlane = 180f;
            probe.hdr = true;

            BuildHills();
            post = cam.gameObject.AddComponent<PostFX>();
            ApplyQuality();
        }

        public void ApplyQuality()
        {
            high = Save.HighGraphics;
            QualitySettings.shadows = high ? ShadowQuality.All : ShadowQuality.Disable;
            QualitySettings.shadowDistance = 50f;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.realtimeReflectionProbes = true; // off by default on Android: metal looked black
            QualitySettings.shadowCascades = 1;
            QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.antiAliasing = high ? 4 : 0;
            QualitySettings.pixelLightCount = 2;
            cam.allowHDR = high;
            cam.allowMSAA = high;
            probe.gameObject.SetActive(high);
            post.enabled = high;
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Skybox;
        }

        void BuildHills()
        {
            var fs = Shader.Find("Highway/Far");
            far = new Material(fs != null ? fs : Shader.Find("Sprites/Default"));
            var mb = new MB();
            var r = new System.Random(9);
            int n = 72;
            float R = 380f;
            // two rings of hills, the back one bluer and higher
            for (int ring = 0; ring < 2; ring++)
            {
                float rad = R + ring * 40f;
                float[] h = new float[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    float a = i / (float)n * Mathf.PI * 2f;
                    h[i] = (ring == 0 ? 14f : 30f) + Mathf.Sin(a * 3f + ring) * 8f + Mathf.Sin(a * 7f + 2f) * 5f + (float)r.NextDouble() * 6f;
                }
                h[n] = h[0];
                Color col = ring == 0 ? new Color(0.62f, 0.62f, 0.62f, 0.45f) : new Color(0.7f, 0.72f, 0.75f, 0.75f);
                for (int i = 0; i < n; i++)
                {
                    float a0 = i / (float)n * Mathf.PI * 2f, a1 = (i + 1) / (float)n * Mathf.PI * 2f;
                    Vector3 b0 = new Vector3(Mathf.Cos(a0) * rad, -20f, Mathf.Sin(a0) * rad), b1 = new Vector3(Mathf.Cos(a1) * rad, -20f, Mathf.Sin(a1) * rad);
                    Vector3 t0 = new Vector3(b0.x, h[i], b0.z), t1 = new Vector3(b1.x, h[i + 1], b1.z);
                    Vector3 inward = -(b0 + b1);
                    mb.Tri(Matrix4x4.identity, b0, b1, t0, col, inward);
                    mb.Tri(Matrix4x4.identity, b1, t1, t0, col, inward);
                }
            }
            var go = new GameObject("Hills");
            go.AddComponent<MeshFilter>().sharedMesh = mb.Build("hills");
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = far;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            hills = go.transform;
        }

        static readonly Color TopDay = Pal.H("2A6BD1"), HorDay = Pal.H("A9D2F5"), TopDusk = Pal.H("2C3E74"), HorDusk = Pal.H("F59A5A");
        static readonly Color TopNight = Pal.H("050A18"), HorNight = Pal.H("16223D"), Rain = Pal.H("6F7C88");

        // each place's look: horizon tint, sky-top tint, hill colour, sun warmth,
        // and a time of day it leans towards (dl 1 day .. 0 night) with a weight
        struct Look { public Color hor, top, hills; public float warm, dl, dlW; }
        static readonly Look[] Looks =
        {
            new Look { hor = Color.white, top = Color.white, hills = Pal.H("4E7A3E"), warm = 0f },                                              // Home Town
            new Look { hor = Pal.H("E4F2FF"), top = Pal.H("DCEBFF"), hills = Pal.H("3F7A55"), warm = -0.05f, dl = 0.85f, dlW = 0.35f },     // Lakeside: fresh morning
            new Look { hor = Pal.H("FFF0D6"), top = Pal.H("F4F2EA"), hills = Pal.H("8A9A48"), warm = 0.3f },                                // Old Mill: warm fields
            new Look { hor = Pal.H("D5DCE2"), top = Pal.H("D9E0E8"), hills = Pal.H("66727C"), warm = -0.1f },                               // Harbour City: grey sea air
            new Look { hor = Pal.H("FFC994"), top = Pal.H("F6E6D6"), hills = Pal.H("A64A2A"), warm = 0.8f, dl = 0.6f, dlW = 0.55f },        // Red Canyon: golden light
            new Look { hor = Pal.H("F0F6FF"), top = Pal.H("D2E2F4"), hills = Pal.H("EEF3F8"), warm = -0.35f },                              // Frost Peak: cold and bright
            new Look { hor = Pal.H("E6B8FF"), top = Pal.H("C7A6FF"), hills = Pal.H("3A2F55"), warm = 0f, dl = 0.08f, dlW = 1f },            // Neon Bay: always night
            new Look { hor = Pal.H("FFCB9A"), top = Pal.H("F3D9E6"), hills = Pal.H("5F9A4A"), warm = 0.6f, dl = 0.52f, dlW = 0.85f },       // Gold Coast: sunset
            new Look { hor = Pal.H("D9B8E8"), top = Pal.H("B9A8DA"), hills = Pal.H("8B7BA0"), warm = 0.2f, dl = 0.42f, dlW = 0.8f },        // End of the Road: dusk
        };
        Look cur = Looks[0];
        public float tunnel, fogK, dustK, flash, fogBoost, denseK;

        public void SetRegion(Region rg, float dt)
        {
            var t = Looks[(int)rg];
            float k = Mathf.Clamp01(dt * 0.6f);
            cur.hor = Color.Lerp(cur.hor, t.hor, k); cur.top = Color.Lerp(cur.top, t.top, k);
            cur.hills = Color.Lerp(cur.hills, t.hills, k); cur.warm = Mathf.Lerp(cur.warm, t.warm, k);
            cur.dl = Mathf.Lerp(cur.dl, t.dl, k); cur.dlW = Mathf.Lerp(cur.dlW, t.dlW, k);
        }
        public void SnapRegion(Region rg) => cur = Looks[(int)rg];
        /// <summary>The time of day nudged towards the place's own light (Neon Bay is always night).</summary>
        public float RegionDaylight(float d) => Mathf.Lerp(d, cur.dl, cur.dlW);

        /// <summary>dl: 1 day .. 0 night. rain 0..1.</summary>
        public void SetTime(float dl, float rain)
        {
            Color top = dl > 0.5f ? Color.Lerp(TopDusk, TopDay, (dl - 0.5f) * 2f) : Color.Lerp(TopNight, TopDusk, dl * 2f);
            Color hor = dl > 0.5f ? Color.Lerp(HorDusk, HorDay, (dl - 0.5f) * 2f) : Color.Lerp(HorNight, HorDusk, dl * 2f);
            float rk = rain * 0.75f;
            top = Color.Lerp(top, Rain * Mathf.Lerp(0.25f, 0.85f, dl), rk);
            hor = Color.Lerp(hor, Rain * Mathf.Lerp(0.3f, 1.05f, dl), rk);
            top *= Color.Lerp(Color.white, cur.top, dl); hor *= Color.Lerp(Color.white, cur.hor, dl);

            // the sun sinks toward the horizon at dusk, ahead and to the left of the road
            float elev = Mathf.Lerp(-8f, 48f, dl);
            sun.transform.rotation = Quaternion.Euler(Mathf.Max(elev, 4f), -32f + (1f - dl) * 18f, 0f);
            Color sunCol = Color.Lerp(Pal.H("FF8A4C"), Pal.H("FFF1DC"), Mathf.Clamp01((dl - 0.35f) * 1.6f));
            sun.color = Color.Lerp(sunCol, Pal.H("8EA6FF"), Mathf.Clamp01(0.4f - dl) * 2.5f);
            if (cur.warm > 0f) sunCol = Color.Lerp(sunCol, Pal.H("FFD49A"), cur.warm * 0.6f);
            sunCol *= Festival.Tint(Festival.World);
            sun.color = Color.Lerp(sun.color, sunCol, 0.5f);
            sun.intensity = Mathf.Lerp(0.12f, 1.25f, Mathf.Clamp01(dl * 1.3f)) * Mathf.Lerp(1f, 0.45f, rain) * (1f - tunnel * 0.6f);
            sun.shadowStrength = Mathf.Lerp(0.75f, 0.2f, rain) * Mathf.Clamp01(dl * 2f);

            if (sky != null)
            {
                sky.SetColor("_Top", top);
                sky.SetColor("_Horizon", hor);
                sky.SetColor("_Ground", Color.Lerp(hor, Pal.H("2B3A2C"), 0.5f));
                Vector3 sd = -sun.transform.forward;
                if (elev < 4f) sd.y = Mathf.Lerp(-0.1f, 0.07f, (elev + 8f) / 12f);
                sky.SetVector("_SunDir", sd);
                sky.SetColor("_SunColor", sunCol * Mathf.Clamp01(dl * 2f) * (1f - rain * 0.9f));
                sky.SetFloat("_Stars", Mathf.Clamp01(0.3f - dl) * 3f * (1f - rain));
            }
            // weather extremes: thick fog, sandstorm dust, lightning
            Color dust = Pal.H("C9A06A") * Mathf.Lerp(0.35f, 1f, dl);
            Color fogCol = Color.Lerp(Color.Lerp(hor, Pal.H("B8BEC4") * Mathf.Lerp(0.3f, 1f, dl), fogK), dust, dustK);
            hor = Color.Lerp(hor, fogCol, Mathf.Max(fogK, dustK) * 0.8f);
            top = Color.Lerp(top, fogCol, Mathf.Max(fogK * 0.6f, dustK * 0.85f));
            float thick = Mathf.Max(denseK, dustK);   // thick fog / sandstorm: the sky is one wall of fog
            hor = Color.Lerp(hor, fogCol, thick); top = Color.Lerp(top, fogCol, thick);
            if (flash > 0f) { hor = Color.Lerp(hor, Color.white, flash * 0.6f); top = Color.Lerp(top, Pal.H("D6DEFF"), flash * 0.7f); }
            if (sky != null) { sky.SetColor("_Top", top); sky.SetColor("_Horizon", hor); }
            cam.backgroundColor = hor;
            RenderSettings.fogColor = fogCol;
            float heavy = Mathf.Max(fogK, dustK);
            // clear days see far (cars appear 240 m ahead); heavy weather closes in, and wild-weather dailies more so
            RenderSettings.fogStartDistance = Mathf.Lerp(Mathf.Lerp(140f, 50f, rain), Mathf.Lerp(4f, 1f, fogBoost), heavy);
            RenderSettings.fogEndDistance = Mathf.Lerp(Mathf.Lerp(330f, 190f, rain), Mathf.Lerp(62f, 36f, fogBoost), heavy);
            // thick fog: clear for about 10 m, gone by ~26 m
            RenderSettings.fogStartDistance = Mathf.Lerp(RenderSettings.fogStartDistance, 1f, denseK);
            RenderSettings.fogEndDistance = Mathf.Lerp(RenderSettings.fogEndDistance, 26f, denseK);
            // sandstorm: the road ahead fades out by ~45 m
            RenderSettings.fogStartDistance = Mathf.Lerp(RenderSettings.fogStartDistance, 1f, dustK);
            RenderSettings.fogEndDistance = Mathf.Lerp(RenderSettings.fogEndDistance, 45f, dustK);
            sun.intensity += flash * 2.5f;
            float amb = 1f + tunnel * 1.1f; // tunnel surfaces are dark; inside, the tunnel lighting lifts them so you can see
            RenderSettings.ambientSkyColor = Color.Lerp(top, hor, 0.4f) * Mathf.Lerp(0.55f, 1.05f, dl) * amb;
            RenderSettings.ambientEquatorColor = hor * Mathf.Lerp(0.45f, 0.85f, dl) * amb;
            RenderSettings.ambientGroundColor = Color.Lerp(Pal.H("3C4A35"), cur.hills, 0.4f) * Mathf.Lerp(0.3f, 0.75f, dl) * amb;
            Shader.SetGlobalFloat("_HW_LightsOn", Mathf.Max(Mathf.Clamp01((0.55f - dl) * 2.5f), tunnel));
            far.SetColor("_Tint", cur.hills * 1.6f);
            Shader.SetGlobalFloat("_HW_Light", Mathf.Lerp(0.15f, 1f, dl));
            far.SetColor("_Haze", hor);
            far.SetFloat("_Thick", thick);   // distant hills vanish in thick fog and sandstorms
            far.SetFloat("_K", Mathf.Lerp(Mathf.Lerp(0.55f, 0.9f, rain), 1f, Mathf.Max(thick, fogK * 0.7f)));
            if (post != null) post.night = 1f - dl;
        }

        void LateUpdate()
        {
            if (hills != null && cam != null) hills.position = new Vector3(cam.transform.position.x, 0, cam.transform.position.z);
            if (high && probe != null)
            {
                probeT -= Time.deltaTime;
                if (probeT <= 0f) { probe.RenderProbe(); probeT = 0.35f; }
            }
        }
    }

    /// <summary>Bloom + tone mapping + grade + vignette.</summary>
    [RequireComponent(typeof(Camera))]
    public class PostFX : MonoBehaviour
    {
        Material m;
        public float night;
        public float nitro;

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (m == null)
            {
                var sh = Shader.Find("Hidden/Highway/Post");
                if (sh == null || !sh.isSupported) { Graphics.Blit(src, dst); return; }
                m = new Material(sh);
            }
            int w = src.width / 4, h = src.height / 4;
            var fmt = src.format;
            var a = RenderTexture.GetTemporary(w, h, 0, fmt);
            var b = RenderTexture.GetTemporary(w / 2, h / 2, 0, fmt);
            var c = RenderTexture.GetTemporary(w, h, 0, fmt);
            m.SetFloat("_Threshold", Mathf.Lerp(0.95f, 0.6f, night));
            Graphics.Blit(src, a, m, 0);
            Graphics.Blit(a, b, m, 1);
            Graphics.Blit(b, c, m, 1);
            m.SetTexture("_Bloom", c);
            m.SetFloat("_BloomAmt", Mathf.Lerp(0.35f, 0.8f, night) + nitro * 0.4f);
            m.SetFloat("_Exposure", Mathf.Lerp(1.0f, 1.25f, night));
            m.SetFloat("_Sat", 1.22f + nitro * 0.15f);
            m.SetFloat("_Contrast", 1.1f);
            m.SetFloat("_Vig", 0.55f + nitro * 0.6f);
            m.SetColor("_Tint", Color.Lerp(Color.white, new Color(0.88f, 0.94f, 1.08f), night));
            Graphics.Blit(src, dst, m, 2);
            RenderTexture.ReleaseTemporary(a);
            RenderTexture.ReleaseTemporary(b);
            RenderTexture.ReleaseTemporary(c);
        }
    }
}
