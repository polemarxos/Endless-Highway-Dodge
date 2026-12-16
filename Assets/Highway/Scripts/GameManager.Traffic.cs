using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// Smart traffic (lane changes with indicators, braking), road events (roadworks, emergency vehicles),
    /// the horn, and damage. Every traffic move is checked first so there is always a way through.
    /// </summary>
    public partial class GameManager
    {
        // ---------- per-run counters (stats and achievements) ----------
        int runSmashes, runShieldSaves, runGaveWay, runRoadworks, runTunnels, runHonks;
        int lastPieceIndex = -1;
        bool inTunnel;
        float hornT, sirenT, cockpitM;

        // ---------- events ----------
        int rwLane = -1; float rwStart, rwEnd, nextRoadworks, nextEmergency;
        Car emergencyCar; float emergencyWarn; int emergencyLane;
        public string eventMsg = ""; float eventT;

        void ResetEvents()
        {
            runSmashes = runShieldSaves = runGaveWay = runRoadworks = runTunnels = runHonks = 0;
            lastPieceIndex = -1; inTunnel = false; hornT = 0f; sirenT = 0f; cockpitM = 0f;
            rwLane = -1; rwStart = rwEnd = 0f;
            nextRoadworks = 1400f + Random.value * 900f;
            nextEmergency = 900f + Random.value * 900f;
            emergencyCar = null; emergencyWarn = 0f;
            eventMsg = ""; eventT = 0f;
        }

        void ShowEvent(string msg, float time = 3f) { eventMsg = msg; eventT = time; }

        static GameObject Child(GameObject parent, string name)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent.transform, false);
            g.AddComponent<MeshFilter>();
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = World.GlowMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.SetActive(false);
            return g;
        }

        void ResetCar(Car c, int type, int lane)
        {
            c.type = type; c.lane = lane; c.laneTo = -1; c.half = CarArt.HalfSize(type);
            c.threat = c.passedMid = c.overtaken = c.flying = c.cone = c.decor = c.emergency = c.gaveWay = false;
            c.cop = c.police = c.oncoming = c.ice = c.rival = c.solid = false;
            c.t.GetComponent<MeshRenderer>().sharedMaterial = World.Mat;
            c.t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            c.laneT = 0f; c.signalT = 0f; c.brakeT = 0f; c.spd = TrafficSpeed; c.blockT = 0f; c.thinkT = Random.Range(0.5f, 2f);
            c.brake.SetActive(false); c.indL.SetActive(false); c.indR.SetActive(false);
        }

        readonly Dictionary<int, Mesh> brakeMeshes = new Dictionary<int, Mesh>();
        readonly Dictionary<int, Mesh> indMeshes = new Dictionary<int, Mesh>();

        Mesh BrakeMesh(int type)
        {
            if (brakeMeshes.TryGetValue(type, out var m)) return m;
            var hs = CarArt.HalfSize(type);
            float y = CarArt.TailY(type), z = -hs.x - 0.07f, hw = type == CarArt.Moto ? 0.02f : hs.y - 0.3f;
            var mb = new MB();
            Color c = new Color(1f, 0.05f, 0.02f, 0.95f), e = new Color(1f, 0.05f, 0.02f, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 cen = new Vector3(s * hw, y, z);
                for (int k = 0; k < 10; k++)
                {
                    float a0 = k * Mathf.PI / 5f, a1 = (k + 1) * Mathf.PI / 5f;
                    Vector3 p0 = cen + new Vector3(Mathf.Cos(a0) * 0.8f, Mathf.Sin(a0) * 0.5f, 0), p1 = cen + new Vector3(Mathf.Cos(a1) * 0.8f, Mathf.Sin(a1) * 0.5f, 0);
                    mb.TriC(cen, p0, p1, c, e, e);
                }
            }
            m = mb.Build("brake");
            brakeMeshes[type] = m;
            return m;
        }

        Mesh IndicatorMesh(int type, int side)
        {
            int key = type * 10 + side + 1;
            if (indMeshes.TryGetValue(key, out var m)) return m;
            var hs = CarArt.HalfSize(type);
            float y = CarArt.TailY(type), hw = type == CarArt.Moto ? 0.25f : hs.y - 0.08f;
            var mb = new MB();
            Color c = new Color(1f, 0.6f, 0.05f, 1f), e = new Color(1f, 0.6f, 0.05f, 0f);
            foreach (float z in new[] { -hs.x - 0.07f, hs.x + 0.07f })
            {
                Vector3 cen = new Vector3(side * hw, y, z);
                for (int k = 0; k < 8; k++)
                {
                    float a0 = k * Mathf.PI / 4f, a1 = (k + 1) * Mathf.PI / 4f;
                    mb.TriC(cen, cen + new Vector3(Mathf.Cos(a0) * 0.45f, Mathf.Sin(a0) * 0.35f, 0), cen + new Vector3(Mathf.Cos(a1) * 0.45f, Mathf.Sin(a1) * 0.35f, 0), c, e, e);
                }
            }
            m = mb.Build("ind");
            indMeshes[key] = m;
            return m;
        }

        // ---------- passability ----------

        /// <summary>
        /// True if, with car c moved to lanes (laneA, laneB) and shifted dz closer, every stretch of road
        /// within sight still has at least one open lane.
        /// </summary>
        bool Passable(Car moving, int laneA, int laneB, float dz)
        {
            const float step = 2f;
            int n = Mathf.CeilToInt((SpawnZ + 20f) / step);
            var blocked = new int[n + 1];
            void Mark(int lane, float z0, float z1)
            {
                if (lane < 0) return;
                int a = Mathf.Max(0, Mathf.FloorToInt(z0 / step)), b = Mathf.Min(n, Mathf.CeilToInt(z1 / step));
                for (int k = a; k <= b; k++) blocked[k] |= 1 << lane;
            }
            float m = 3.5f;
            foreach (var c in cars)
            {
                if (c.flying || c.decor || c.emergency || c.cop) continue;
                float z = c.t.position.z;
                if (z < -3f) continue;
                int la = c.lane, lb = c.Changing ? c.laneTo : -1;
                if (c == moving) { la = laneA; lb = laneB; z -= dz; }
                Mark(la, z - c.half.x - m, z + c.half.x + m);
                Mark(lb, z - c.half.x - m, z + c.half.x + m);
            }
            for (int k = 0; k <= n; k++) if ((blocked[k] & 0x38) == 0x38) return false; // your side (lanes 3-5) must keep an opening
            return true;
        }

        bool LaneClear(Car self, int lane, float z0, float z1)
        {
            foreach (var c in cars)
            {
                if (c == self || c.flying || c.decor) continue;
                bool inLane = c.lane == lane || (c.Changing && c.laneTo == lane);
                if (!inLane) continue;
                float z = c.t.position.z;
                if (z + c.half.x > z0 && z - c.half.x < z1) return false;
            }
            return true;
        }

        // ---------- traffic behaviour ----------

        void TrafficAI(Car c, float dt)
        {
            float z = c.t.position.z;
            if (c.cop) { PoliceAI(c, dt); return; }
            if (c.emergency) { EmergencyAI(c, dt); return; }
            if (c.rival) { RivalAI(c, dt); return; }
            if (TollTraffic(c, dt)) return;

            // lane change in progress: signal first, then move across
            if (c.Changing)
            {
                if (c.signalT > 0f) { c.signalT -= dt; c.laneT = 0f; }
                else c.laneT += dt / 1.25f;
                bool blink = Mathf.Repeat(Time.time, 0.5f) < 0.28f;
                (c.laneTo < c.lane ? c.indL : c.indR).SetActive(blink);
                if (c.laneT >= 1f)
                {
                    c.lane = c.laneTo; c.laneTo = -1; c.laneT = 0f;
                    c.indL.SetActive(false); c.indR.SetActive(false);
                    c.t.rotation = Quaternion.identity;
                }
                return;
            }
            // braking
            if (c.brakeT > 0f)
            {
                c.brakeT -= dt;
                c.spd = Mathf.MoveTowards(c.spd, TrafficSpeed - 6f, dt * 8f);
                c.brake.SetActive(true);
                if (c.brakeT <= 0f) c.brake.SetActive(false);
                return;
            }
            c.spd = Mathf.MoveTowards(c.spd, TrafficSpeed, dt * 4f);

            c.thinkT -= dt;
            if (c.thinkT > 0f || z < 35f || z > 125f) return;
            c.thinkT = Random.Range(0.8f, 1.8f);
            float d = Difficulty;
            bool small = c.type != CarArt.Truck && c.type != CarArt.Tanker && c.type != CarArt.Bus && c.type != CarArt.Tractor;
            float pChange = (small ? 0.12f : 0.04f) + d * 0.18f + (c.type == CarArt.Moto ? 0.2f : 0f);
            float pBrake = 0.05f + d * 0.08f;
            float r = Random.value;
            if (r < pChange)
            {
                int dir = Random.value < 0.5f ? -1 : 1;
                int nl = c.lane + dir;
                if (nl < 3 || nl > 5) nl = c.lane - dir;
                if (nl == LaneBlockedAt(z)) return;
                if (!LaneClear(c, nl, z - c.half.x - 8f, z + c.half.x + 8f)) return;
                if (!Passable(c, c.lane, nl, 0f)) return;
                c.laneTo = nl; c.laneT = 0f; c.signalT = 1.0f;
            }
            else if (r < pChange + pBrake)
            {
                // brake only with room ahead (toward the player) in the same lane, and if no wall would form
                if (!LaneClear(c, c.lane, z - c.half.x - 28f, z - c.half.x)) return;
                if (!Passable(c, c.lane, -1, 12f)) return;
                c.brakeT = 1.6f;
            }
        }

        // ---------- the horn ----------

        public bool HornReady => hornT <= 0f;
        public float HornCooldown => CurCar.siren ? 0.7f : 2.5f;

        public void Honk()
        {
            if (hornT > 0f || crashed) return;
            hornT = HornCooldown;
            runHonks++;
            if (CurCar.siren) Sfx.I.Play("siren", 0.7f); else Sfx.I.Play("horn", 0.9f);
            MoveOver(55f);
        }

        /// <summary>The nearest car ahead in the player's lane moves aside, if it safely can.</summary>
        void MoveOver(float range)
        {
            Car best = null; float bz = range;
            foreach (var c in cars)
            {
                if (c.flying || c.cone || c.decor || c.emergency || c.cop || c.oncoming || c.Changing) continue;
                float z = c.t.position.z;
                if (z < 3f || z > bz) continue;
                if (c.lane != targetLane) continue;
                best = c; bz = z;
            }
            if (best == null) return;
            foreach (int dir in Random.value < 0.5f ? new[] { -1, 1 } : new[] { 1, -1 })
            {
                int nl = best.lane + dir;
                if (nl < 3 || nl > 5 || nl == LaneBlockedAt(bz)) continue;
                float z = best.t.position.z;
                if (!LaneClear(best, nl, z - best.half.x - 6f, z + best.half.x + 6f)) continue;
                if (!Passable(best, best.lane, nl, 0f)) continue;
                best.laneTo = nl; best.laneT = 0f; best.signalT = 0.25f;
                Popup(best.t.position + Vector3.up * 2.5f, "MOVING OVER", Pal.H("FFD54F"));
                return;
            }
        }

        // ---------- roadworks ----------

        bool InRoadworks(float z) => rwLane >= 0 && dist + z > rwStart - 30f && dist + z < rwEnd + 30f;

        /// <summary>Lane closed at an absolute road position, or -1.</summary>
        int ClosedLaneAt(float abs) => rwLane >= 0 && abs > rwStart - 40f && abs < rwEnd + 20f ? rwLane : InTwoWayAbs(abs) ? 0 : -1;

        static Mesh coneMesh, barrierMesh, signMesh;

        static void BuildEventMeshes()
        {
            if (coneMesh != null) return;
            var mb = new MB();
            mb.Mat(0.5f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0.03f, 0)), new Vector3(0.55f, 0.06f, 0.55f), Pal.H("1E1E1E"));
            Kit.Tube(mb, Matrix4x4.identity, 12, 0.24f, 0.03f, 0.85f, Pal.H("FF6D00"));
            mb.Mat(0.8f);
            Kit.Tube(mb, Matrix4x4.Translate(new Vector3(0, 0.4f, 0)), 12, 0.138f, 0.112f, 0.18f, new Color(1f, 1f, 1f, 0.6f), false);
            coneMesh = mb.Build("cone");

            mb = new MB();
            mb.Mat(0.6f);
            for (int k = 0; k < 6; k++)
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(-1.25f + k * 0.5f, 0.9f, 0)), new Vector3(0.5f, 0.5f, 0.08f), k % 2 == 0 ? new Color(1f, 0.35f, 0.1f, 0.7f) : Color.white);
            for (int sd = -1; sd <= 1; sd += 2)
                Kit.Box(mb, Matrix4x4.Translate(new Vector3(sd * 1.2f, 0.4f, 0)), new Vector3(0.12f, 0.8f, 0.12f), Pal.H("555555"));
            mb.Mat(0.9f);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 1.35f, 0)), new Vector3(0.3f, 0.2f, 0.12f), new Color(1f, 0.65f, 0f, 0.2f));
            barrierMesh = mb.Build("barrier");

            mb = new MB();
            mb.Mat(0.5f, 0.7f);
            Kit.Tube(mb, Matrix4x4.identity, 8, 0.07f, 0.07f, 2.6f, Pal.H("9AA0A6"));
            mb.Mat(0.4f);
            var tri = Matrix4x4.Translate(new Vector3(0, 3.2f, 0));
            Kit.Box(mb, tri, new Vector3(1.6f, 1.2f, 0.06f), Pal.H("FFB300"));
            Kit.Box(mb, tri * Matrix4x4.Translate(new Vector3(0, 0, -0.04f)), new Vector3(1.4f, 1.0f, 0.02f), Pal.H("FFCA28"));
            // a simple worker-and-shovel pictogram
            Kit.Box(mb, tri * Matrix4x4.TRS(new Vector3(-0.1f, -0.1f, -0.06f), Quaternion.Euler(0, 0, 15), Vector3.one), new Vector3(0.12f, 0.5f, 0.01f), Pal.H("212121"));
            Kit.Box(mb, tri * Matrix4x4.Translate(new Vector3(-0.15f, 0.25f, -0.06f)), new Vector3(0.14f, 0.14f, 0.01f), Pal.H("212121"));
            Kit.Box(mb, tri * Matrix4x4.TRS(new Vector3(0.2f, -0.2f, -0.06f), Quaternion.Euler(0, 0, -30), Vector3.one), new Vector3(0.05f, 0.45f, 0.01f), Pal.H("212121"));
            signMesh = mb.Build("sign");
        }

        Car SpawnStatic(Mesh mesh, Vector3 pos, bool decor, Vector2 half, bool glow = false)
        {
            Car c;
            if (carPool.Count > 0) { c = carPool[carPool.Count - 1]; carPool.RemoveAt(carPool.Count - 1); }
            else
            {
                var go = new GameObject("Car");
                go.AddComponent<MeshFilter>();
                go.AddComponent<MeshRenderer>().sharedMaterial = World.Mat;
                c = new Car { t = go.transform, glow = Child(go, "Glow"), brake = Child(go, "Brake"), indL = Child(go, "IndL"), indR = Child(go, "IndR") };
            }
            ResetCar(c, CarArt.Sedan, World.LaneOf(pos.x));
            c.half = half;
            c.cone = !decor; c.decor = decor; c.spd = 0f;
            c.t.GetComponent<MeshFilter>().sharedMesh = mesh;
            if (glow)
            {
                var mr = c.t.GetComponent<MeshRenderer>();
                mr.sharedMaterial = World.GlowMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            c.glow.SetActive(false);
            c.t.position = pos;
            c.t.rotation = Quaternion.identity;
            c.t.gameObject.SetActive(true);
            cars.Add(c);
            return c;
        }

        void StartRoadworks()
        {
            BuildEventMeshes();
            rwLane = 3 + (Random.value < 0.4f ? 0 : Random.value < 0.67f ? 2 : 1);
            rwStart = dist + SpawnZ + 60f;
            rwEnd = rwStart + Random.Range(180f, 260f);
            string which = rwLane == 3 ? "LEFT" : rwLane == 5 ? "RIGHT" : "MIDDLE";
            ShowEvent("ROADWORKS AHEAD: " + which + " LANE CLOSED", 4f);
            // warning sign on the roadside, then barrier and cones
            SpawnStatic(signMesh, new Vector3(World.Lane * 3f + 1.3f, 0, rwStart - dist - 60f), true, Vector2.one);
            float x = World.LaneX(rwLane);
            SpawnStatic(barrierMesh, new Vector3(x, 0, rwStart - dist), false, new Vector2(0.3f, 1.3f));
            for (float a = rwStart + 6f; a < rwEnd; a += 7f)
            {
                SpawnStatic(coneMesh, new Vector3(x - 1.2f, 0, a - dist), false, new Vector2(0.25f, 0.25f));
                SpawnStatic(coneMesh, new Vector3(x + 1.2f, 0, a - dist + 3.5f), false, new Vector2(0.25f, 0.25f));
            }
            // a few parked work vehicles inside the closed lane
            for (float a = rwStart + 40f; a < rwEnd - 30f; a += 70f)
            {
                var v = SpawnStatic(null, new Vector3(x, 0, a - dist), false, CarArt.HalfSize(CarArt.Van));
                v.t.GetComponent<MeshFilter>().sharedMesh = CarMesh(CarArt.Van, 3, out _);
                v.type = CarArt.Van;
                v.indL.GetComponent<MeshFilter>().sharedMesh = IndicatorMesh(CarArt.Van, -1);
                v.indR.GetComponent<MeshFilter>().sharedMesh = IndicatorMesh(CarArt.Van, 1);
                v.decor = false;
            }
        }

        // ---------- emergency vehicles ----------

        void StartEmergency()
        {
            emergencyLane = Mathf.Clamp(targetLane + (Random.value < 0.5f ? 0 : (Random.value < 0.5f ? -1 : 1)), 3, 5);
            if (emergencyLane == rwLane) emergencyLane = 4;
            emergencyWarn = 2.5f;
            ShowEvent(Random.value < 0.5f ? "AMBULANCE BEHIND YOU: MAKE WAY!" : "POLICE BEHIND YOU: MAKE WAY!", 3f);
        }

        void SpawnEmergency()
        {
            int type = eventMsg.StartsWith("AMB") ? CarArt.Ambulance : CarArt.Police;
            SpawnCar(emergencyLane, -42f, type);
            var c = cars[cars.Count - 1];
            c.emergency = true;
            c.spd = speed + 10f;
            c.indL.GetComponent<MeshFilter>().sharedMesh = BeaconMesh(type, -1);
            c.indR.GetComponent<MeshFilter>().sharedMesh = BeaconMesh(type, 1);
            emergencyCar = c;
        }

        void EmergencyAI(Car c, float dt)
        {
            float z = c.t.position.z;
            sirenT += dt;
            bool blink = Mathf.Repeat(Time.time * 2.5f, 1f) < 0.5f;
            c.indL.SetActive(blink); c.indR.SetActive(!blink);
            c.glow.SetActive(true);
            float want = speed + 10f;
            // traffic ahead in its lane: change lane or slow down
            if (!c.Changing && !LaneClear(c, c.lane, z + c.half.x, z + c.half.x + 22f))
            {
                foreach (int dir in new[] { -1, 1 })
                {
                    int nl = c.lane + dir;
                    if (nl < 3 || nl > 5 || nl == LaneBlockedAt(z)) continue;
                    if (Mathf.Abs(World.LaneX(nl) - px) < 2f && z > -12f && z < 8f) continue; // don't cut into the player
                    if (!LaneClear(c, nl, z - c.half.x - 5f, z + c.half.x + 22f)) continue;
                    c.laneTo = nl; c.laneT = 0f; c.signalT = 0f;
                    break;
                }
                if (!c.Changing) want = TrafficSpeed;
            }
            if (c.Changing) { c.laneT += dt / 0.8f; if (c.laneT >= 1f) { c.lane = c.laneTo; c.laneTo = -1; c.laneT = 0f; c.t.rotation = Quaternion.identity; } }
            // the player is in its way: follow behind, flashing
            bool behindPlayer = z < 0f && z > -14f;
            bool playerInLane = Mathf.Abs(World.LaneX(c.Changing ? c.laneTo : c.lane) - px) < 1.8f;
            if (behindPlayer && playerInLane && !c.Changing)
            {
                want = Mathf.Min(want, speed - 0.5f);
                c.blockT += dt;
                if (c.blockT > 2.5f)
                {
                    if (c.blockT - dt <= 2.5f)
                    {
                        int pen = Mathf.Min(10, Mathf.FloorToInt(coinsRun));
                        coinsRun -= pen;
                        ShowEvent("YOU BLOCKED THE " + (c.type == CarArt.Ambulance ? "AMBULANCE" : "POLICE") + (pen > 0 ? "  -" + pen : ""), 2.5f);
                    }
                    // go round the player through a free lane
                    foreach (int dir in Random.value < 0.5f ? new[] { -1, 1 } : new[] { 1, -1 })
                    {
                        int nl = c.lane + dir;
                        if (nl < 3 || nl > 5 || nl == LaneBlockedAt(z)) continue;
                        if (Mathf.Abs(World.LaneX(nl) - World.LaneX(targetLane)) < 1f) continue;
                        if (!LaneClear(c, nl, z - c.half.x - 4f, z + c.half.x + 30f)) continue;
                        c.laneTo = nl; c.laneT = 0f; c.signalT = 0f;
                        break;
                    }
                }
            }
            // once it has been blocked, it drives past without a reward
            if (!c.gaveWay && z > pHalf.x + c.half.x && c.blockT >= 2.5f) c.gaveWay = true;
            c.spd = Mathf.MoveTowards(c.spd, want, dt * 14f);
            if (!c.gaveWay && z > pHalf.x + c.half.x && c.blockT < 2.5f)
            {
                c.gaveWay = true;
                runGaveWay++;
                int v = Mathf.RoundToInt(15 * CoinMul);
                coinsRun += v;
                Popup(new Vector3(c.t.position.x, 2.6f, 4f), "GAVE WAY +" + v, Pal.H("80DEEA"));
            }
            if (z > SpawnZ + 40f && emergencyCar == c) emergencyCar = null;
        }

        static readonly Dictionary<int, Mesh> beaconMeshes = new Dictionary<int, Mesh>();

        /// <summary>Big soft red (left) or blue (right) flash around the roof light bar.</summary>
        static Mesh BeaconMesh(int type, int side)
        {
            int key = type * 10 + side + 1;
            if (beaconMeshes.TryGetValue(key, out var m)) return m;
            var s = CarArt.SpecFor(type);
            float y = (type == CarArt.Ambulance ? s.roof : s.roof) + 0.12f;
            float z = type == CarArt.Ambulance ? s.L * 0.5f - s.wsTop * s.L - 0.1f : s.L * 0.5f - (s.wsTop + s.roofEnd) * 0.5f * s.L;
            Color c = side < 0 ? new Color(1f, 0.1f, 0.08f, 0.9f) : new Color(0.15f, 0.35f, 1f, 0.9f);
            Color e = new Color(c.r, c.g, c.b, 0f);
            var mb = new MB();
            Vector3 cen = new Vector3(side * 0.3f, y, z);
            // two crossed discs so the flash shows from behind and from the side
            for (int plane = 0; plane < 2; plane++)
                for (int k = 0; k < 12; k++)
                {
                    float a0 = k * Mathf.PI / 6f, a1 = (k + 1) * Mathf.PI / 6f;
                    Vector3 d0 = plane == 0 ? new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0) : new Vector3(0, Mathf.Sin(a0), Mathf.Cos(a0));
                    Vector3 d1 = plane == 0 ? new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0) : new Vector3(0, Mathf.Sin(a1), Mathf.Cos(a1));
                    mb.TriC(cen, cen + d0 * 1.1f, cen + d1 * 1.1f, c, e, e);
                }
            m = mb.Build("beacon");
            beaconMeshes[key] = m;
            return m;
        }

        // ---------- per-frame events ----------

        void UpdateEvents(float dt)
        {
            if (eventT > 0f) eventT -= dt;
            if (hornT > 0f) hornT -= dt;
            if (testDrive) return;

            // biomes and tunnels
            int idx = world.IndexAt(0f);
            if (idx != lastPieceIndex)
            {
                lastPieceIndex = idx;
                var b = world.BiomeOf(idx);
                Stats.Max("biome_" + (int)b, 1);
                var rg = world.RegionAt(0f);
                if (rg != lastRegion)
                {
                    lastRegion = rg;
                    Sfx.I.Play("mission", 0.7f);
                    ShowEvent("WELCOME TO " + Regions.Name(rg).ToUpper(), 3.5f);
                }
            }
            bool tun = world.TunnelK(0f) > 0.5f;
            if (tun && !inTunnel) runTunnels++;
            inTunnel = tun;
            if (FirstPerson) cockpitM += speed * dt;

            // emergency vehicle: warning, then it appears behind
            if (emergencyWarn > 0f)
            {
                emergencyWarn -= dt;
                if (emergencyWarn <= 0f) SpawnEmergency();
            }
            if (emergencyCar != null && !cars.Contains(emergencyCar)) emergencyCar = null;
            ScheduleEvents(dt);
            UpdateMirror(dt);
            float siren = emergencyCar != null && emergencyCar.t.position.z < 60f ? Mathf.Clamp01(1f - Mathf.Abs(emergencyCar.t.position.z) / 70f) : 0f;
            if (chase) foreach (var cp in cops) siren = Mathf.Max(siren, Mathf.Clamp01(1f - Mathf.Abs(cp.t.position.z) / 70f));
            Sfx.I.Siren(siren);

            // interceptor: traffic ahead moves aside by itself
            if (CurCar.siren && hornT <= 0f) { MoveOver(40f); hornT = 1.5f; }
        }

        public static string BiomeName(Biome b)
        {
            switch (b)
            {
                case Biome.City: return "City";
                case Biome.Coast: return "Coast road";
                case Biome.Desert: return "Desert";
                case Biome.Snow: return "Snowy pass";
                default: return "Countryside";
            }
        }

        // ---------- rear-view mirror (shown while an emergency vehicle is coming) ----------

        Camera mirrorCam;
        public RenderTexture mirrorRT;
        public float mirrorK;

        void UpdateMirror(float dt)
        {
            bool copsNear = false;
            if (chase) foreach (var cp in cops) if (cp.t.position.z < 6f && cp.t.position.z > -80f) copsNear = true;
            bool want = screen == Screen2.Run && !crashed && (emergencyWarn > 0f || copsNear || (emergencyCar != null && emergencyCar.t.position.z < 6f));
            mirrorK = Mathf.MoveTowards(mirrorK, want ? 1f : 0f, dt * 4f);
            if (mirrorK <= 0f) { if (mirrorCam != null) mirrorCam.enabled = false; return; }
            if (mirrorCam == null)
            {
                mirrorRT = new RenderTexture(384, 128, 16) { name = "mirror" };
                mirrorCam = new GameObject("Mirror").AddComponent<Camera>();
                mirrorCam.targetTexture = mirrorRT;
                mirrorCam.fieldOfView = 22f;
                mirrorCam.nearClipPlane = 0.5f; mirrorCam.farClipPlane = 140f;
                mirrorCam.cullingMask = ~(1 << PlayerLayer);
                mirrorCam.clearFlags = CameraClearFlags.Skybox;
                mirrorCam.allowHDR = false; mirrorCam.allowMSAA = false;
            }
            mirrorCam.enabled = true;
            mirrorCam.transform.position = new Vector3(px, 1.7f, 0.5f);
            mirrorCam.transform.rotation = Quaternion.Euler(4f, 180f, 0f);
        }

        // ---------- damage ----------

        Vector3[] baseVerts;
        int damage;
        ParticleSystem smoke;

        /// <summary>Dents the body near the hit, cracks the glass, and adds smoke as damage builds up.</summary>
        void Damage(Vector3 hitWorld)
        {
            damage = Mathf.Min(damage + 1, 4);
            var mesh = playerMF.sharedMesh;
            if (mesh == null) return;
            if (baseVerts == null) baseVerts = mesh.vertices;
            var v = mesh.vertices;
            Vector3 hit = player.transform.InverseTransformPoint(hitWorld);
            hit.y = 0.8f;
            hit = new Vector3(Mathf.Clamp(hit.x, -pHalf.y, pHalf.y), hit.y, Mathf.Clamp(hit.z, -pHalf.x, pHalf.x));
            var rnd = new System.Random(damage * 31 + (int)(hit.z * 10));
            for (int i = 0; i < v.Length; i++)
            {
                float d = (v[i] - hit).magnitude;
                if (d > 1.3f) continue;
                float k = (1f - d / 1.3f);
                Vector3 inward = new Vector3(-Mathf.Sign(v[i].x) * 0.6f, -0.3f, -Mathf.Sign(hit.z) * 0.4f).normalized;
                v[i] += inward * k * k * (0.1f + (float)rnd.NextDouble() * 0.06f);
            }
            mesh.vertices = v;
            mesh.RecalculateBounds();
            if (damage >= 2) EnsureSmoke();
        }

        void EnsureSmoke()
        {
            if (smoke == null)
            {
                var go = new GameObject("Smoke");
                go.transform.SetParent(player.transform, false);
                smoke = go.AddComponent<ParticleSystem>();
                smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = smoke.main;
                main.startLifetime = 1.4f; main.startSpeed = 1.2f; main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
                main.startColor = new Color(0.35f, 0.35f, 0.37f, 0.55f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.gravityModifier = -0.15f;
                main.maxParticles = 120;
                var sh = smoke.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.25f;
                var col = smoke.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(new Color(0.4f, 0.4f, 0.42f), 0f), new GradientColorKey(new Color(0.6f, 0.6f, 0.62f), 1f) },
                          new[] { new GradientAlphaKey(0.6f, 0f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var sz = smoke.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2.2f));
                var r = go.GetComponent<ParticleSystemRenderer>();
                var ps = Shader.Find("Highway/Smoke");
                r.sharedMaterial = new Material(ps != null ? ps : Shader.Find("Sprites/Default"));
            }
            var spec = CarArt.SpecFor(CurCar.body);
            smoke.transform.localPosition = new Vector3(0, spec.hood + 0.1f, spec.L * 0.5f - 0.6f);
            var em = smoke.emission; em.rateOverTime = 8f + damage * 8f;
            if (!smoke.isPlaying) smoke.Play();
        }

        void ClearDamage()
        {
            damage = 0;
            if (smoke != null) smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
