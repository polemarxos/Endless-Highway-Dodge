using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    public enum Screen2 { Title, Garage, Missions, Settings, Run, Pause, Over, Ghosts, Awards, Ranks, Map, Season, Friends, Cloud, Shelf, Event }

    /// <summary>Run flow: driving, traffic, pickups, power-ups, near misses, fuel, crashes, day/night and rain.</summary>
    public partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance;

        public Screen2 screen = Screen2.Title;
        Camera cam;
        World world;

        // ---------- tuning ----------
        const float TrafficSpeed = 14f;
        const float SpawnZ = 240f; // cars appear further ahead (was 150)
        const float StartSpeed = 22f, MaxSpeedGain = 34f;
        const float NitroMul = 1.55f;
        const float FuelCan = 35f;

        // ---------- player ----------
        GameObject player;
        MeshFilter playerMF;
        GameObject playerGlow, shieldBubble, nitroFlame;
        Vector2 pHalf;
        int targetLane = 4;
        float px, pvx, tiltZ, spinY;

        // ---------- run state ----------
        public float speed, dist, fuel, tank, coinsRun;
        public int nearMisses, overtakes, fuelCans, powerUsed, combo;
        string missTxt = ""; float missT;
        float comboT, shieldT, magnetT, nitroT, graceT, rowT, crashT, coastT;
        float nextCoins, nextFuel, nextPower, lastFuelAt, bestStretch;
        float nightM, rainM;
        int savesUsed; bool crashed, outOfFuel;
        public string endReason = "";
        float mTick;
        int repFuel, repPower, repOver, repCoins; float repNight, repRain;
        bool newBest;

        // ---------- weather / time of day ----------
        public float daylight = 1f, rainK, tunnelK;
        public bool snowing;
        bool raining; float rainUntil, nextRainCheck = 1400f;
        bool nightOn;

        // ---------- effects ----------
        float shake;
        float menuScroll;

        class Car
        {
            public Transform t; public int type; public Vector2 half; public int lane, laneTo = -1;
            public bool threat, passedMid, overtaken, flying, cone, decor, emergency, gaveWay, cop, police, oncoming, ice, rival, solid;
            public float laneT, signalT, brakeT, spd = TrafficSpeed, blockT, thinkT;
            public Vector3 vel, spin; public GameObject glow, brake, indL, indR;
            public bool Changing => laneTo >= 0;
        }
        class Pick { public Transform t; public int kind; }
        const int PCoin = 0, PFuel = 1, PShield = 2, PMagnet = 3, PNitro = 4;

        readonly List<Car> cars = new List<Car>();
        readonly List<Car> carPool = new List<Car>();
        readonly List<Pick> picks = new List<Pick>();
        readonly List<Pick> pickPool = new List<Pick>();
        readonly Dictionary<int, Mesh> carMeshes = new Dictionary<int, Mesh>();
        readonly Dictionary<int, Mesh> carGlowMeshes = new Dictionary<int, Mesh>();
        Mesh[] pickMesh;

        static readonly Color[] TrafficPaints =
        {
            Pal.H("D32F2F"), Pal.H("1976D2"), Pal.H("388E3C"), Pal.H("FBC02D"), Pal.H("ECEFF1"), Pal.H("455A64"),
            Pal.H("7B1FA2"), Pal.H("F57C00"), Pal.H("5D4037"), Pal.H("00897B"),
        };

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Input.multiTouchEnabled = false;

            Prefs.Scan();
            px = World.LaneX(4);
            World.InitMaterials();
            cam = Camera.main;
            if (cam == null) { cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.gameObject.AddComponent<AudioListener>(); }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 480f;
            cam.fieldOfView = 62f;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.gameObject.SetActive(false);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 140f;
            RenderSettings.fogEndDistance = 330f;

            world = new GameObject("World").AddComponent<World>();
            new GameObject("Visuals").AddComponent<Visuals>().Init(cam);
            new GameObject("Sfx").AddComponent<Sfx>();

            BuildPickMeshes();
            BuildPlayer();
            Missions.Ensure();
            ApplyTimeOfDay(1f, true);
            InitUI();
        }

        // ---------- building ----------

        void BuildPlayer()
        {
            player = new GameObject("Player");
            playerMF = player.AddComponent<MeshFilter>();
            player.AddComponent<MeshRenderer>().sharedMaterial = World.Mat;
            playerGlow = new GameObject("Lights");
            playerGlow.transform.SetParent(player.transform, false);
            playerGlow.AddComponent<MeshFilter>();
            playerGlow.AddComponent<MeshRenderer>().sharedMaterial = World.GlowMat;

            shieldBubble = new GameObject("Shield");
            shieldBubble.transform.SetParent(player.transform, false);
            shieldBubble.AddComponent<MeshFilter>().sharedMesh = Bubble();
            shieldBubble.AddComponent<MeshRenderer>().sharedMaterial = World.GlowMat;
            shieldBubble.SetActive(false);

            nitroFlame = new GameObject("Nitro");
            nitroFlame.transform.SetParent(player.transform, false);
            var fb = new MB();
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 b = new Vector3(s * 0.45f, 0.4f, -2.2f);
                Color c = new Color(0.4f, 0.7f, 1f, 0.9f), c2 = new Color(1f, 0.5f, 0.2f, 0.6f);
                fb.Tri(Matrix4x4.identity, b + new Vector3(-0.18f, 0, 0), b + new Vector3(0.18f, 0, 0), b + new Vector3(0, 0, -1.6f), c, Vector3.up);
                fb.Tri(Matrix4x4.identity, b + new Vector3(0, -0.15f, 0), b + new Vector3(0, 0.15f, 0), b + new Vector3(0, 0, -2.2f), c2, Vector3.right);
            }
            nitroFlame.AddComponent<MeshFilter>().sharedMesh = fb.Build("flame");
            nitroFlame.AddComponent<MeshRenderer>().sharedMaterial = World.GlowMat;
            nitroFlame.SetActive(false);

            for (int i = 0; i < 4; i++)
            {
                var w = new GameObject("Wheel" + i);
                w.transform.SetParent(player.transform, false);
                w.AddComponent<MeshFilter>();
                w.AddComponent<MeshRenderer>().sharedMaterial = World.Mat;
                wheels[i] = w.transform;
            }
            cockpit = new GameObject("Cockpit");
            cockpit.transform.SetParent(player.transform, false);
            cockpit.AddComponent<MeshFilter>();
            var cmr = cockpit.AddComponent<MeshRenderer>();
            cmr.sharedMaterial = World.Mat;
            cmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            steering = new GameObject("Steering").transform;
            steering.SetParent(cockpit.transform, false);
            steering.gameObject.AddComponent<MeshFilter>().sharedMesh = CarArt.SteeringWheel();
            steering.gameObject.AddComponent<MeshRenderer>().sharedMaterial = World.Mat;
            cockpit.SetActive(false);

            headlight = new GameObject("Headlights").AddComponent<Light>();
            headlight.transform.SetParent(player.transform, false);
            headlight.transform.localPosition = new Vector3(0, 0.75f, 2.0f);
            headlight.transform.localRotation = Quaternion.Euler(9f, 0, 0);
            headlight.type = LightType.Spot;
            headlight.spotAngle = 70f;
            headlight.range = 55f;
            headlight.intensity = 2.6f;
            headlight.color = new Color(1f, 0.95f, 0.85f);
            headlight.shadows = LightShadows.None;
            headlight.enabled = false;

            RefreshPlayerCar();
            SetLayer(player, PlayerLayer);
        }

        public const int PlayerLayer = 8;
        float yaw, lastSpeed;
        CarDef CurCar => Cars.All[RunCar];
        /// <summary>The car being driven (the selected one, or the showroom car during a test drive).</summary>
        public static int RunCar;
        public bool testDrive;
        readonly Transform[] wheels = new Transform[4];
        GameObject cockpit; Transform steering; Light headlight;
        Vector3 eyePos; float wheelR = 0.34f, wheelSpin;
        public bool FirstPerson => Save.CamMode == 1;

        static void SetLayer(GameObject g, int layer)
        {
            g.layer = layer;
            foreach (Transform t in g.transform) SetLayer(t.gameObject, layer);
        }

        public void ToggleCamera()
        {
            Save.CamMode = 1 - Save.CamMode;
            Toast(FirstPerson ? "Driver's view" : "Chase camera");
        }

        /// <summary>Shows the outside of the car or the cockpit, depending on the view.</summary>
        void ApplyView(bool fp)
        {
            var mr = player.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = fp ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            foreach (var w in wheels) w.gameObject.SetActive(!fp);
            cockpit.SetActive(fp);
        }

        GameObject underglow; TextMesh plate;

        /// <summary>Rebuilds the player's car (or another car for the showroom) with its paint and looks.</summary>
        public void RefreshPlayerCar(int c = -1)
        {
            if (c < 0) c = screen == Screen2.Run && testDrive ? RunCar : Save.Car;
            var def = Cars.All[c];
            var cu = Looks.Custom(c);
            if (Sfx.I != null) Sfx.I.SetEngine(def.engine);
            var mb = new MB();
            CarArt.Build(mb, def.body, Save.PaintColor(c), false, cu);
            playerMF.sharedMesh = mb.Build("player");
            baseVerts = null; damage = 0;
            BuildWheels(def.body, cu);
            var cb = new MB();
            CarArt.Cockpit(cb, def.body, Save.PaintColor(c), out eyePos, out var wp);
            cockpit.GetComponent<MeshFilter>().sharedMesh = cb.Build("cockpit");
            steering.localPosition = wp;
            steering.localRotation = Quaternion.Euler(-24f, 0, 0);
            var gb = new MB();
            CarArt.Glows(gb, def.body, true);
            playerGlow.GetComponent<MeshFilter>().sharedMesh = gb.Build("playerglow");
            pHalf = CarArt.HalfSize(def.body);

            // underglow
            if (underglow == null)
            {
                underglow = new GameObject("Underglow");
                underglow.transform.SetParent(player.transform, false);
                underglow.AddComponent<MeshFilter>();
                underglow.AddComponent<MeshRenderer>().sharedMaterial = World.GlowMat;
                underglow.layer = PlayerLayer;
            }
            Color gc = Looks.Glow(c);
            underglow.SetActive(gc.a > 0f);
            if (gc.a > 0f) underglow.GetComponent<MeshFilter>().sharedMesh = CarArt.Underglow(def.body, gc);

            // number plate text
            if (plate == null)
            {
                var pg = new GameObject("Plate");
                pg.transform.SetParent(player.transform, false);
                pg.layer = PlayerLayer;
                plate = pg.AddComponent<TextMesh>();
                var f = Resources.Load<Font>("Fonts/Rajdhani-Bold");
                if (f != null)
                {
                    plate.font = f;
                    var ts = Shader.Find("Highway/Text");
                    var pm = ts != null ? new Material(ts) { mainTexture = f.material.mainTexture } : f.material;
                    pg.GetComponent<MeshRenderer>().sharedMaterial = pm;
                    // the font atlas is rebuilt when new letters are added: keep the material pointing at it
                    Font.textureRebuilt += font => { if (font == f && pm != null) pm.mainTexture = f.material.mainTexture; };
                }
                plate.anchor = TextAnchor.MiddleCenter;
                plate.alignment = TextAlignment.Center;
                plate.fontSize = 64;
                plate.characterSize = 0.012f;
                plate.color = new Color(0.08f, 0.08f, 0.1f);
            }
            plate.text = Looks.Plate;
            var spec = CarArt.SpecFor(def.body);
            plate.transform.localPosition = new Vector3(0, spec.clear + 0.3f, -spec.L * 0.5f - 0.025f);
            plate.transform.localRotation = Quaternion.identity; // TextMesh reads correctly from behind (camera looking +Z)
            PrestigeLooks(c, def.body, spec);
        }

        void BuildWheels(int body, CarArt.Custom cu = null)
        {
            var ws = CarArt.Wheels(body);
            wheelR = ws.r;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var mb = new MB();
                CarArt.Wheel(mb, Matrix4x4.identity, ws.r, ws.w, sd, cu != null ? cu.rim : 0, cu != null ? cu.rimColor : 0);
                var mesh = mb.Build("wheel");
                for (int k = 0; k < 2; k++)
                {
                    var t = wheels[(sd < 0 ? 0 : 2) + k];
                    t.GetComponent<MeshFilter>().sharedMesh = mesh;
                    t.localPosition = new Vector3(sd * ws.track, ws.r, k == 0 ? ws.front : ws.back);
                }
            }
        }

        void SpinWheels(float move, float steer)
        {
            wheelSpin = Mathf.Repeat(wheelSpin + move / (wheelR * Mathf.PI * 2f) * 360f, 360f);
            for (int i = 0; i < 4; i++)
            {
                bool front = i % 2 == 0;
                wheels[i].localRotation = Quaternion.Euler(0, front ? steer : 0f, 0) * Quaternion.Euler(wheelSpin, 0, 0);
            }
        }

        static Mesh Bubble()
        {
            var mb = new MB();
            Kit.Ico(mb, Matrix4x4.TRS(new Vector3(0, 0.9f, 0), Quaternion.identity, new Vector3(1.5f, 1.3f, 2.8f)), 1, new Color(0.3f, 0.7f, 1f, 0.18f), 0f, 0.3f, 2);
            return mb.Build("bubble");
        }

        void BuildPickMeshes()
        {
            pickMesh = new Mesh[5];
            var mb = new MB(); // coin: gold disc standing up
            Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 1.0f, -0.08f), Quaternion.Euler(90, 0, 0), Vector3.one), 12, 0.55f, 0.55f, 0.16f, Pal.H("FFC107"), 0.08f, 1);
            Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 1.0f, -0.1f), Quaternion.Euler(90, 0, 0), Vector3.one), 12, 0.36f, 0.36f, 0.2f, Pal.H("FFE082"), 0.05f, 2);
            pickMesh[PCoin] = mb.Build("coin");

            mb = new MB(); // fuel can (jerrycan)
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 0.85f, 0), Quaternion.identity, Vector3.one), new Vector3(0.95f, 1.2f, 0.45f), Pal.H("E53935"));
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 0.85f, 0.235f), Quaternion.identity, Vector3.one), new Vector3(0.6f, 0.7f, 0.02f), Pal.H("FFCDD2"));
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(-0.1f, 1.55f, 0), Quaternion.identity, Vector3.one), new Vector3(0.55f, 0.14f, 0.2f), Pal.H("B71C1C"));
            Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0.32f, 1.45f, 0), Quaternion.Euler(0, 0, -25), Vector3.one), 6, 0.1f, 0.08f, 0.35f, Pal.H("FFD54F"), 0.05f, 3);
            pickMesh[PFuel] = mb.Build("fuel");

            mb = new MB(); // shield: blue gem
            Kit.Ico(mb, Matrix4x4.TRS(new Vector3(0, 1.1f, 0), Quaternion.identity, new Vector3(0.7f, 0.85f, 0.7f)), 0, Pal.H("42A5F5"), 0f, 0.2f, 4);
            Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 0.1f, 0), Quaternion.identity, Vector3.one), 8, 0.5f, 0.35f, 0.12f, Pal.H("90CAF9"), 0.05f, 4);
            pickMesh[PShield] = mb.Build("shield");

            mb = new MB(); // magnet: red U with silver tips
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 0.7f, 0), Quaternion.identity, Vector3.one), new Vector3(1.1f, 0.3f, 0.35f), Pal.H("E53935"));
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(-0.4f, 1.15f, 0), Quaternion.identity, Vector3.one), new Vector3(0.3f, 0.7f, 0.35f), Pal.H("E53935"));
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0.4f, 1.15f, 0), Quaternion.identity, Vector3.one), new Vector3(0.3f, 0.7f, 0.35f), Pal.H("E53935"));
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(-0.4f, 1.6f, 0), Quaternion.identity, Vector3.one), new Vector3(0.32f, 0.22f, 0.37f), Pal.H("ECEFF1"));
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0.4f, 1.6f, 0), Quaternion.identity, Vector3.one), new Vector3(0.32f, 0.22f, 0.37f), Pal.H("ECEFF1"));
            pickMesh[PMagnet] = mb.Build("magnet");

            mb = new MB(); // nitro bottle
            Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 0.3f, 0), Quaternion.identity, Vector3.one), 10, 0.32f, 0.32f, 1.1f, Pal.H("1E88E5"), 0.06f, 5);
            Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 1.4f, 0), Quaternion.identity, Vector3.one), 10, 0.32f, 0.12f, 0.3f, Pal.H("1565C0"), 0.06f, 6);
            Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 1.7f, 0), Quaternion.identity, Vector3.one), 6, 0.1f, 0.1f, 0.2f, Pal.H("CFD8DC"), 0.05f, 7);
            Kit.Box(mb, Matrix4x4.TRS(new Vector3(0, 0.85f, 0.31f), Quaternion.identity, Vector3.one), new Vector3(0.4f, 0.35f, 0.04f), Pal.H("FFEB3B"));
            pickMesh[PNitro] = mb.Build("nitro");
        }

        Mesh CarMesh(int type, int paint, out Mesh glow)
        {
            int key = type * 100 + paint;
            if (!carMeshes.TryGetValue(key, out var m))
            {
                var mb = new MB();
                CarArt.Build(mb, type, TrafficPaints[paint]);
                m = mb.Build("car" + key);
                carMeshes[key] = m;
            }
            if (!carGlowMeshes.TryGetValue(type, out glow))
            {
                var gb = new MB();
                CarArt.Glows(gb, type, true);
                glow = gb.Build("carglow" + type);
                carGlowMeshes[type] = glow;
            }
            return m;
        }

        // ---------- run control ----------

        public void StartRun(bool test = false, Ghost race = null, bool dailyRun = false)
        {
            ClearRun();
            testDrive = test;
            daily = dailyRun && !test;
            dailyGoalHit = false;
            RunCar = test && previewCar >= 0 ? previewCar : daily ? Daily.Car : Save.Car;
            screen = Screen2.Run;
            RefreshPlayerCar(RunCar);
            ClearDamage();
            runSeed = daily ? Daily.Seed : race != null ? race.seed : UnityEngine.Random.Range(1, 1000000);
            UnityEngine.Random.InitState(runSeed);
            // start where you are on the road trip (dailies and ghost races: a fixed route, the same for everyone)
            SetupRoute(race, test);
            Visuals.I.SnapRegion(world.RegionAt(0f));
            lastRegion = world.RegionAt(0f);
            ResetEvents();
            ResetEvents2();
            GhostStart(race);
            if (test) { Stats.Add("testdrive"); ShowEvent("TEST DRIVE: " + CurCar.name.ToUpper(), 3f); }
            else if (race != null) ShowEvent("GHOST RACE vs " + race.name.ToUpper() + "  (" + race.dist.ToString("N0") + " m)", 3.5f);
            if (daily) ShowEvent("DAILY: " + Daily.RuleNames[(int)Daily.TodayRule].ToUpper() + "  ·  GOAL: " + Daily.GoalText(Daily.Target).ToUpper() + (race != null ? "  ·  BEAT " + race.name.ToUpper() + "'S GHOST" : ""), 4f);
            speed = StartSpeed; dist = 0f;
            tank = Upgrades.TankSize; fuel = tank;
            coinsRun = 0f; nearMisses = overtakes = fuelCans = powerUsed = combo = 0;
            shieldT = magnetT = nitroT = graceT = 0f;
            rowT = 1.2f; crashT = 0f; coastT = 0f;
            nextCoins = 60f; nextFuel = Upgrades.FuelGap * 0.8f; nextPower = 450f + Random.value * 300f;
            lastFuelAt = 0f; bestStretch = 0f; nightM = rainM = 0f;
            savesUsed = 0; crashed = outOfFuel = false; endReason = "";
            targetLane = 4; px = World.LaneX(4); pvx = 0f; tiltZ = 0f; spinY = 0f; yaw = 0f; lastSpeed = StartSpeed;
            freeMask[0] = freeMask[1] = 7; lastRow[0].Clear(); lastRow[1].Clear(); sideRowT[0] = 2.5f; sideRowT[1] = 1.2f;
            raining = false; rainK = 0f; nextRainCheck = 1400f + Random.value * 600f;
            repFuel = repPower = repOver = repCoins = 0; repNight = repRain = 0f; mTick = 0f;
            newBest = false;
            Missions.StartRun();
            tutorialT = 0f;
            StartTutorial(!Save.Tutorial && !test && race == null && !dailyRun && !shots);
            Sfx.I.Play("click");
        }

        bool worldNightOn;
        int runStartM, shotStartM = -1;
        Region lastRegion;

        void ClearRun()
        {
            Time.timeScale = 1f;
            targetLane = 4; px = World.LaneX(4); pvx = 0f;
            ClearBits();
            foreach (var c in cars) { c.t.gameObject.SetActive(false); carPool.Add(c); }
            cars.Clear();
            foreach (var p in picks) { p.t.gameObject.SetActive(false); pickPool.Add(p); }
            picks.Clear();
            popups.Clear();
            if (ghostCar != null) ghostCar.SetActive(false);
            emergencyCar = null;
            mirrorK = 0f; if (mirrorCam != null) mirrorCam.enabled = false;
            player.transform.rotation = Quaternion.identity;
            player.transform.position = Vector3.zero;
        }

        void EndRun()
        {
            GhostEnd();
            Sfx.I.Siren(0f);
            if (testDrive)
            {
                // back to the showroom: nothing counts
                testDrive = false;
                ClearRun();
                screen = Screen2.Garage; garageTab = 1;
                RefreshPlayerCar(previewCar >= 0 ? previewCar : Save.Car);
                return;
            }
            screen = Screen2.Over;
            TrackMissions();
            // record the run first: leaderboards and the road trip read these
            if ((int)dist > Save.Best) { Save.Best = (int)dist; newBest = true; }
            Save.Runs++;
            Save.TotalMeters += (int)dist;
            earned = Mathf.FloorToInt(coinsRun);
            earned += Progression();
            Save.Coins += earned;
            // lifetime stats (achievements check themselves)
            Stats.Max("best", (int)dist); Stats.Add("km", (int)dist);
            Stats.Max("near_run", nearMisses); Stats.Add("near", nearMisses);
            Stats.Add("coins", earned); Stats.Add("fuel", fuelCans); Stats.Add("power", powerUsed);
            Stats.Add("smash", runSmashes); Stats.Add("shieldsave", runShieldSaves); Stats.Add("overtake", overtakes);
            Stats.Add("night_m", (int)nightM); Stats.Add("rain_m", (int)rainM); Stats.Add("tunnels", runTunnels);
            Stats.Add("gaveway", runGaveWay); Stats.Add("roadworks", runRoadworks); Stats.Add("honks", runHonks);
            Stats.Add("cockpit_m", (int)cockpitM);
            Achievements.CheckAll();
            Prefs.Save();
        }
        public int earned;
        public bool NewBest => newBest;

        public void GoTitle()
        {
            ClearRun();
            Sfx.I.Storm(0f, 100f);
            Festival.SetWorld(true);
            world.ResetRoad(Random.Range(1, 100000), Trip.Mine); // the menu shows where you are
            Visuals.I.SnapRegion(world.RegionAt(0f));
            screen = Screen2.Title;
            RunCar = Save.Car; daily = false;
            RefreshPlayerCar(Save.Car);
            ClearDamage();
        }

        // ---------- update ----------

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (Input.GetKeyDown(KeyCode.Escape)) OnBack();

            NetTick();
            CloudUpdate();
            TrailTick();
            if (screen != Screen2.Run) Sfx.I.Siren(0f);
            if (screen == Screen2.Run) RunUpdate(dt);
            else if (screen != Screen2.Pause && screen != Screen2.Over) MenuUpdate(dt);
            else if (screen == Screen2.Over) { world.Scroll(0f); }

            bool running = screen == Screen2.Run;
            Sfx.I.Drive(running && !crashed && screen != Screen2.Pause, screen == Screen2.Run || screen == Screen2.Pause ? speed : 16f, nitroT > 0f, screen == Screen2.Pause ? 0f : rainK * (1f - tunnelK * 0.85f), dt);
            UpdatePopups(dt);
        }

        void OnBack()
        {
            if (levelCard >= 0) { levelCard = -1; return; }
            switch (screen)
            {
                case Screen2.Run: if (!crashed) screen = Screen2.Pause; break;
                case Screen2.Pause: screen = Screen2.Run; break;
                case Screen2.Garage: BackFromGarage(); break;
                case Screen2.Missions: case Screen2.Settings: case Screen2.Ghosts: case Screen2.Awards: case Screen2.Ranks: case Screen2.Map: case Screen2.Season: screen = Screen2.Title; break;
                case Screen2.Friends: screen = friendsBack; break;
                case Screen2.Cloud: screen = Screen2.Settings; break;
                case Screen2.Shelf: screen = Screen2.Map; break;
                case Screen2.Event: screen = eventBack; break;
                case Screen2.Over: GoTitle(); break;
                case Screen2.Title: Application.Quit(); break;
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && screen == Screen2.Run && !crashed) screen = Screen2.Pause;
            if (paused) CloudUploadNow();
        }

        void MenuUpdate(float dt)
        {
            // idle drive behind the menus
            menuScroll += dt;
            world.Scroll(16f * dt);
            px = Mathf.Lerp(px, 0f, dt * 3f);
            player.transform.position = new Vector3(px, 0, 0);
            player.transform.rotation = Quaternion.identity;
            playerGlow.SetActive(nightOn);
            headlight.enabled = nightOn;
            shieldBubble.SetActive(false); nitroFlame.SetActive(false);
            ApplyView(false);
            SpinWheels(16f * dt, 0f);
            rainK = Mathf.MoveTowards(rainK, 0f, dt * 0.3f);
            world.SetWet(rainK);
            tunnelK = Mathf.MoveTowards(tunnelK, world.TunnelK(0f), dt * 2.5f);
            Visuals.I.tunnel = tunnelK;
            Visuals.I.SetRegion(world.RegionAt(0f), dt);
            Visuals.I.fogK = Mathf.MoveTowards(Visuals.I.fogK, 0f, dt);
            Visuals.I.dustK = Mathf.MoveTowards(Visuals.I.dustK, 0f, dt);
            Visuals.I.flash = 0f;
            ApplyTimeOfDay(1f, false);

            float a = menuScroll * 0.18f;
            Vector3 target = new Vector3(0, 1.0f, 0.4f);
            Vector3 pos;
            if (screen == Screen2.Garage)
                pos = target + new Vector3(Mathf.Sin(a * 1.4f) * 13f, 3.6f, Mathf.Cos(a * 1.4f) * 13f);
            else
                pos = target + new Vector3(-(Mathf.Sin(a) * 1.5f + 3.0f), 3.0f, 9.5f + Mathf.Cos(a) * 1.5f); // over the road, on the side with no lamp posts
            cam.transform.position = Vector3.Lerp(cam.transform.position, pos, dt * 2.5f);
            // look below the car in the garage so it sits in the top half, above the panel
            // look a little below the car on the title so it sits between the logo and the buttons
            Vector3 lookAt = screen == Screen2.Garage ? target + Vector3.down * 3.6f : target + Vector3.down * 1.2f;
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(lookAt - cam.transform.position), dt * 4f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, screen == Screen2.Garage ? 48f : 50f, dt * 3f);
            cam.nearClipPlane = 0.3f;
        }

        float Difficulty => 1f - Mathf.Exp(-dist / 6000f);

        void RunUpdate(float dt)
        {
            if (tutorialT > 0f) tutorialT -= dt;
            TutorialTick(dt);
            DailyTick();
            HandleInput();

            // ----- speed and fuel -----
            float baseSpeed = StartSpeed + MaxSpeedGain * Difficulty;
            float target = baseSpeed * (nitroT > 0f ? 1f + (NitroMul - 1f) * Tuning.NitroBoost : 1f);
            if (crashed) speed = Mathf.MoveTowards(speed, 0f, 45f * dt);
            else if (outOfFuel) speed = Mathf.MoveTowards(speed, 0f, 9f * dt);
            else speed = Mathf.MoveTowards(speed, target, (nitroT > 0f ? 30f : 12f) * Tuning.Pickup * dt);

            float move = speed * dt;
            dist += move;
            world.Scroll(move);

            if (testDrive && runTime > 40f && !crashed) { EndRun(); return; }
            if (!crashed && !outOfFuel && nitroT <= 0f && !testDrive)
            {
                float perM = (0.085f + speed * 0.0011f) * CurCar.fuelUse * Tuning.FuelUse;
                fuel -= perM * move;
                if (fuel <= 0f)
                {
                    fuel = 0f; outOfFuel = true; endReason = "Out of fuel";
                    Sfx.I.Play("sputter");
                    Toast("Out of fuel!");
                }
            }
            if (outOfFuel && !crashed && speed < 0.5f) { coastT += dt; if (coastT > 0.6f) EndRun(); }
            bestStretch = Mathf.Max(bestStretch, dist - lastFuelAt);

            // ----- timers -----
            if (shieldT > 0f) { shieldT -= dt; }
            if (magnetT > 0f) magnetT -= dt;
            if (nitroT > 0f) { nitroT -= dt; if (nitroT <= 0f) graceT = 1f; }
            if (graceT > 0f) graceT -= dt;
            if (comboT > 0f) { comboT -= dt; if (comboT <= 0f) combo = 0; }
            if (missT > 0f) missT -= dt;

            // ----- player lateral motion -----
            // Lane change as a damped spring: the car eases out, swings across and settles. Dry road is
            // critically damped; on a wet road the damping drops, so it slides a little past the lane.
            float tx = World.LaneX(targetLane);
            float w = Upgrades.SteerRate * CurCar.handling * Tuning.Steer * (iceT > 0f ? Mathf.Lerp(0.55f, 1f, Tuning.Grip) : 1f);
            float zeta = iceT > 0f ? Mathf.Lerp(0.28f, 1f, Tuning.Grip) : Mathf.Lerp(1f, 0.6f, rainK * (1f - Tuning.Grip));
            float ax = (tx - px) * w * w - 2f * zeta * w * pvx;
            ax = Mathf.Clamp(ax, -90f, 90f);
            pvx += ax * dt;
            px += pvx * dt;
            if (!crashed)
            {
                // heading follows the sideways speed; the body leans away from the turn
                float yawT = Mathf.Clamp(Mathf.Atan2(pvx, Mathf.Max(speed, 8f)) * Mathf.Rad2Deg, -12f, 12f);
                yaw = Mathf.Lerp(yaw, yawT, dt * 14f);
                tiltZ = Mathf.Lerp(tiltZ, Mathf.Clamp(-ax * 0.045f, -5f, 5f), dt * 8f);
                float pitch = Mathf.Lerp(0f, -0.6f, Mathf.Clamp01((speed - lastSpeed) / Mathf.Max(dt, 0.001f) / 20f));
                player.transform.position = new Vector3(px, 0, 0);
                player.transform.rotation = Quaternion.Euler(pitch, yaw, tiltZ);
            }
            else if (endReason == "Busted by the police")
            {
                // pulled over: the car slows to a stop, no crash
                crashT += dt;
                speed = Mathf.MoveTowards(speed, 0f, dt * 14f);
                if (crashT > 2.2f) EndRun();
            }
            else
            {
                // slow-motion crash: real seconds drive the timeline, game time runs slow
                crashT += Time.unscaledDeltaTime;
                Time.timeScale = crashT < 1.5f ? 0.28f : Mathf.MoveTowards(Time.timeScale, 1f, Time.unscaledDeltaTime * 2f);
                spinY += dt * Mathf.Lerp(540f, 0f, Mathf.Clamp01(crashT / 2.4f));
                player.transform.rotation = Quaternion.Euler(0, spinY, Mathf.Sin(crashT * 3f) * 6f * Mathf.Max(0f, 1f - crashT));
                if (crashT > 2.5f) { Time.timeScale = 1f; EndRun(); }
            }

            SpinWheels(move, yaw * 1.6f);
            lastSpeed = speed;
            ApplyView(FirstPerson && !crashed);
            headlight.enabled = nightOn;
            var pf = cam.GetComponent<PostFX>();
            if (pf != null) pf.nitro = Mathf.MoveTowards(pf.nitro, nitroT > 0f ? 1f : 0f, dt * 3f);
            shieldBubble.SetActive(shieldT > 0f && (shieldT > 2f || Mathf.Repeat(shieldT, 0.3f) > 0.15f) && !FirstPerson);
            nitroFlame.SetActive(nitroT > 0f);
            if (nitroT > 0f) nitroFlame.transform.localScale = new Vector3(1f, 1f, 0.8f + Random.value * 0.5f);

            // ----- spawning -----
            if (!crashed && !outOfFuel)
            {
                for (int side = 0; side < 2; side++)
                {
                    sideRowT[side] -= dt;
                    if (sideRowT[side] > 0f) continue;
                    SpawnRow(side);
                    if (sideRowT[side] > 0f) continue; // waiting for room
                    sideRowT[side] = Mathf.Lerp(1.25f, 0.62f, Difficulty) * Random.Range(0.85f, 1.25f) * RowMul;
                }
            }

            UpdateCars(dt);
            UpdateBits(dt);
            UpdatePicks(dt);
            UpdateWeather(dt);
            UpdateEvents(dt);
            GhostUpdate(dt);
            UpdateCamera(dt);

            mTick += dt;
            if (mTick > 1f && !testDrive) { mTick = 0f; TrackMissions(); }
        }

        // ---------- input ----------
        Vector2 touchStart; bool touchActive; float tutorialT;

        void HandleInput()
        {
            if (crashed) return;
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Steer(-1);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Steer(1);

            Vector2 pos; bool down, began;
            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                pos = t.position; began = t.phase == TouchPhase.Began; down = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled;
            }
            else
            {
                pos = Input.mousePosition; began = Input.GetMouseButtonDown(0); down = Input.GetMouseButton(0);
            }
            int mode = Save.Steer;
            if (mode == 2)
            {
                // tilt: the phone's left/right tilt picks the lane (with a little hysteresis)
                float ax = Input.acceleration.x;
                // tilt picks one of six lanes; a lane needs a clear margin before it changes (no flicker)
                float f = Mathf.Clamp((ax + 0.42f) / 0.84f, 0f, 0.999f) * World.Lanes;
                int want = targetLane;
                if (f < targetLane - 0.15f || f > targetLane + 1.15f) want = Mathf.Clamp(Mathf.FloorToInt(f), 0, World.Lanes - 1);
                if (want != targetLane) Steer(want > targetLane ? 1 : -1);
                return;
            }
            if (began) { touchStart = pos; touchActive = !OverPauseButton(pos); }
            if (mode == 1)
            {
                // tap the left or right half of the screen
                if (began && touchActive) Steer(pos.x < Screen.width * 0.5f ? -1 : 1);
                return;
            }
            if (!down) { touchActive = false; return; }
            if (!touchActive) return;
            float th = Mathf.Max(30f, Screen.width * 0.06f);
            float dx = pos.x - touchStart.x;
            if (Mathf.Abs(dx) > th && Mathf.Abs(dx) > Mathf.Abs(pos.y - touchStart.y))
            {
                Steer(dx > 0 ? 1 : -1);
                touchActive = false; // one lane per swipe: a long swipe used to count twice
            }
        }

        void Steer(int dir)
        {
            int nl = Mathf.Clamp(targetLane + dir, 0, World.Lanes - 1);
            if (nl == targetLane) { shake = Mathf.Max(shake, 0.08f); return; }
            targetLane = nl;
            tutLanes++;
        }

        // ---------- traffic ----------

        // Traffic comes in rows, separately on each side of the road (side 1 = your way, lanes 3-5;
        // side 0 = oncoming, lanes 0-2). Each side keeps the old three-lane rule, so staying on one
        // side always leaves a way through. freeMask is per side, in local lanes 0-2.
        readonly int[] freeMask = { 7, 7 };
        readonly List<Car>[] lastRow = { new List<Car>(), new List<Car>() };
        readonly float[] sideRowT = { 2f, 1.2f };
        const float OncomingSpeed = -15f;

        /// <summary>Front edge (z) of a side's last row, so a long bus never overlaps the next row.</summary>
        float LastRowFront(int side)
        {
            float f = float.MinValue;
            foreach (var c in lastRow[side]) if (!c.flying && c.t.gameObject.activeSelf) f = Mathf.Max(f, c.t.position.z + c.half.x);
            return f;
        }

        void SpawnRow(int side)
        {
            float d = Difficulty;
            int b = side == 1 ? 3 : 0;
            float rel = side == 1 ? Mathf.Max(6f, speed - TrafficSpeed) : speed - OncomingSpeed;
            // enough room after the last row to dodge again
            if (SpawnZ - LastRowFront(side) < Mathf.Max(10f, rel * 0.62f)) { sideRowT[side] = 0.05f; return; }
            if (tutStep >= 0 && tutStep < 3 && side == 0) return; // tutorial: the oncoming side stays empty at first
            if (side == 0 && tollAbs >= 0f) return; // no oncoming cars through the toll plaza

            float r = Random.value;
            if (tutStep >= 0 && r > 0.3f) r = 0.99f; // tutorial: single cars only
            // both sides use the same traffic settings (your side's, as in 0.6.0)
            float pEmpty = Mathf.Lerp(0.18f, 0.06f, d);
            float pDouble = Mathf.Clamp(Mathf.Lerp(0.22f, 0.55f, d) + DoubleAdj, 0.05f, 0.75f);
            int free;
            lastRow[side].Clear();
            // a lane closed ahead (roadworks, toll booths) takes no traffic, and no two-car rows then
            int closed = ClosedLaneAt(dist + SpawnZ) - b;
            if (closed < 0 || closed > 2) closed = -1;
            int fm = freeMask[side];
            if (closed >= 0)
            {
                fm &= ~(1 << closed);
                if (fm == 0) fm = 7 & ~(1 << closed);
                if (r >= pEmpty) r = pEmpty + pDouble + 0.01f; // single cars only
            }
            if (r < pEmpty)
            {
                free = PickLane(fm);
            }
            else if (r < pEmpty + pDouble)
            {
                // two cars: the open lane must be one move away from every lane the player could be in
                int cand = 0;
                for (int l = 0; l < 3; l++)
                {
                    bool ok = true;
                    for (int f = 0; f < 3; f++) if ((fm & (1 << f)) != 0 && Mathf.Abs(l - f) > 1) ok = false;
                    if (ok) cand |= 1 << l;
                }
                free = PickLane(cand == 0 ? 2 : cand);
                for (int l = 0; l < 3; l++) if (l != free) SpawnSideCar(side, b + l, SpawnZ + Random.Range(-1.5f, 1.5f));
                fm = 1 << free;
            }
            else
            {
                int carLane = Random.Range(0, 3);
                if (closed >= 0)
                {
                    // put the car in an open lane, and only if the other open lane can be reached
                    int open = 7 & ~(1 << closed);
                    carLane = PickLane(open);
                    int other = open & ~(1 << carLane);
                    if (other == 0) { free = PickLane(open); freeMask[side] = fm; goto pickups; }
                }
                SpawnSideCar(side, b + carLane, SpawnZ);
                fm = 7 & ~(1 << carLane);
                if (closed >= 0) fm &= ~(1 << closed);
                free = PickLane(fm);
            }
            freeMask[side] = fm;
            pickups:

            // pickups go in an open lane, a little behind the row
            float pz = SpawnZ - 6f;
            int pl = b + free;
            if (tollAbs >= 0f && (tollMask & (1 << pl)) != 0) return; // no coin trail into a closed booth
            if (side == 0)
            {
                // the oncoming side tempts you with coin trails
                if (Random.value < (DailyRule(Daily.Rule.OncomingRush) ? 0.65f : 0.3f)) { int n = Random.Range(4, 7); for (int i = 0; i < n; i++) SpawnPick(PCoin, pl, pz - i * 3.2f); }
                return;
            }
            if (dist >= nextFuel && !DailyRule(Daily.Rule.NoFuel))
            {
                SpawnPick(PFuel, pl, pz);
                nextFuel = dist + Upgrades.FuelGap * Random.Range(0.85f, 1.15f) * (daily && Daily.TodayRule == Daily.Rule.Thrifty ? 1.7f : 1f);
            }
            else if (dist >= nextPower)
            {
                bool rush = daily && Daily.TodayRule == Daily.Rule.NitroRush;
                int k = rush ? PNitro : Random.value < 0.4f ? PShield : (Random.value < 0.55f ? PMagnet : PNitro);
                SpawnPick(k, pl, pz);
                nextPower = dist + (rush ? 300f : Random.Range(550f, 900f));
            }
            else if (dist >= nextCoins && !DailyRule(Daily.Rule.OncomingRush))
            {
                int n = Random.Range(4, 8);
                for (int i = 0; i < n; i++) SpawnPick(PCoin, pl, pz - i * 3.2f);
                nextCoins = dist + Random.Range(50f, 110f);
            }
        }

        void SpawnSideCar(int side, int lane, float z)
        {
            if (side == 1) { SpawnCar(lane, z); lastRow[1].Add(cars[cars.Count - 1]); return; }
            // oncoming: no lorries or emergency look-alikes, headlights on, facing you
            int[] types = { CarArt.Sedan, CarArt.Sedan, CarArt.Compact, CarArt.Van, CarArt.SportsT, CarArt.SuvT, CarArt.PickupT, CarArt.MuscleT, CarArt.Moto, CarArt.Bus, CarArt.Truck };
            int ot = types[Random.Range(0, types.Length)];
            if (Random.value < 0.45f) { var rt = RegionTraffic[(int)world.RegionAt(z)]; ot = rt[Random.Range(0, rt.Length)]; }
            SpawnCar(lane, z, ot);
            var c = cars[cars.Count - 1];
            c.spd = OncomingSpeed; c.oncoming = true;
            c.t.rotation = Quaternion.Euler(0, 180f, 0);
            c.glow.GetComponent<MeshFilter>().sharedMesh = OncomingGlow(c.type);
            c.glow.SetActive(nightOn); // lights only at night or in tunnels, like everyone else
            lastRow[0].Add(c);
        }

        readonly Dictionary<int, Mesh> oncomingGlows = new Dictionary<int, Mesh>();
        Mesh OncomingGlow(int type)
        {
            if (!oncomingGlows.TryGetValue(type, out var m))
            {
                var gb = new MB();
                CarArt.Glows(gb, type, true, true);
                m = gb.Build("oncglow" + type);
                oncomingGlows[type] = m;
            }
            return m;
        }

        static readonly int[][] RegionTraffic =
        {
            new[] { CarArt.Sedan, CarArt.Compact, CarArt.Van },                                  // Home Town
            new[] { CarArt.Van, CarArt.SuvT, CarArt.Compact },                                   // Lakeside
            new[] { CarArt.Tractor, CarArt.Tractor, CarArt.PickupT, CarArt.PickupT },           // Old Mill
            new[] { CarArt.Truck, CarArt.Truck, CarArt.Tanker, CarArt.Bus },                     // Harbour City
            new[] { CarArt.PickupT, CarArt.SuvT, CarArt.Moto, CarArt.Moto },                     // Red Canyon
            new[] { CarArt.SuvT, CarArt.SuvT, CarArt.PickupT },                                  // Frost Peak
            new[] { CarArt.SportsT, CarArt.SportsT, CarArt.MuscleT, CarArt.Moto },               // Neon Bay
            new[] { CarArt.SportsT, CarArt.SportsT, CarArt.Moto, CarArt.Compact },               // Gold Coast
            new[] { CarArt.MuscleT, CarArt.Truck, CarArt.PickupT },                              // End of the Road
        };

        static int PickLane(int mask)
        {
            int n = 0; for (int l = 0; l < 3; l++) if ((mask & (1 << l)) != 0) n++;
            if (n == 0) return 1;
            int k = Random.Range(0, n);
            for (int l = 0; l < 3; l++) if ((mask & (1 << l)) != 0 && k-- == 0) return l;
            return 1;
        }

        void SpawnCar(int l, float z, int forceType = -1)
        {
            int type = forceType >= 0 ? forceType : CarArt.TrafficTypes[Random.Range(0, CarArt.TrafficTypes.Length)];
            if (forceType < 0 && Random.value < 0.45f) { var rt = RegionTraffic[(int)world.RegionAt(z)]; type = rt[Random.Range(0, rt.Length)]; } // each place's typical traffic
            if (forceType < 0 && Difficulty < 0.08f && (type == CarArt.Bus || type == CarArt.Truck || type == CarArt.Tanker)) type = CarArt.Sedan;
            Car c;
            if (carPool.Count > 0) { c = carPool[carPool.Count - 1]; carPool.RemoveAt(carPool.Count - 1); }
            else
            {
                var go = new GameObject("Car");
                go.AddComponent<MeshFilter>();
                go.AddComponent<MeshRenderer>().sharedMaterial = World.Mat;
                c = new Car { t = go.transform, glow = Child(go, "Glow"), brake = Child(go, "Brake"), indL = Child(go, "IndL"), indR = Child(go, "IndR") };
            }
            ResetCar(c, type, l);
            c.t.GetComponent<MeshFilter>().sharedMesh = CarMesh(type, Random.Range(0, TrafficPaints.Length), out var glow);
            c.glow.GetComponent<MeshFilter>().sharedMesh = glow;
            c.glow.SetActive(nightOn);
            c.brake.GetComponent<MeshFilter>().sharedMesh = BrakeMesh(type);
            c.indL.GetComponent<MeshFilter>().sharedMesh = IndicatorMesh(type, -1);
            c.indR.GetComponent<MeshFilter>().sharedMesh = IndicatorMesh(type, 1);
            c.t.position = new Vector3(World.LaneX(l), 0, z + c.half.x);
            c.t.rotation = Quaternion.identity;
            c.t.gameObject.SetActive(true);
            cars.Add(c);
        }

        void UpdateCars(float dt)
        {
            for (int i = cars.Count - 1; i >= 0; i--)
            {
                var c = cars[i];
                if (c.flying)
                {
                    c.vel += Vector3.down * 22f * dt;
                    c.t.position += (c.vel + Vector3.back * speed) * dt;
                    c.t.rotation = Quaternion.Euler(c.spin * dt) * c.t.rotation;
                    if (c.t.position.y < -6f || c.t.position.z < -30f) Despawn(i);
                    continue;
                }
                if (!crashed && !c.cone && !c.decor && !c.oncoming) TrafficAI(c, dt);
                float rel = speed - c.spd;
                var pos = c.t.position + Vector3.back * rel * dt;
                if (c.Changing)
                {
                    float k = Mathf.SmoothStep(0f, 1f, c.laneT);
                    pos.x = Mathf.Lerp(World.LaneX(c.lane), World.LaneX(c.laneTo), k);
                    float yawC = Mathf.Sin(c.laneT * Mathf.PI) * 7f * Mathf.Sign(c.laneTo - c.lane);
                    c.t.rotation = Quaternion.Euler(0, yawC, 0);
                }
                c.t.position = pos;
                float z = pos.z;
                bool keep = c.rival && !rivalDone; // the rival stays in the race however far ahead or behind
                if (!keep && (z < (c.cop ? -100f : -45f) || (!c.cone && !c.decor && z > SpawnZ + 80f))) { Despawn(i); continue; }
                if (c.decor) { if (!crashed) CheckIce(c); continue; }
                if (crashed) continue;

                float dx = Mathf.Abs(pos.x - px);
                float gap = z - c.half.x - pHalf.x;
                // collision (police never ram you from behind; that is handled as a bust)
                if (dx < c.half.y + pHalf.y - 0.12f && Mathf.Abs(z) < c.half.x + pHalf.x - 0.2f && !((c.cop || c.rival) && z < 0f))
                {
                    Hit(c);
                    continue;
                }
                if (c.cone || c.emergency || c.cop || c.rival) continue;
                // threat: the car was right in front of you, closing fast
                if (dx < 1.6f && gap > 0f && gap < rel * 0.45f + 2f) c.threat = true;
                if (!c.passedMid && z < 0f)
                {
                    c.passedMid = true;
                    if ((c.threat || dx < 2.5f) && !outOfFuel) NearMiss(c);
                }
                if (!c.overtaken && !c.oncoming && z < -c.half.x - pHalf.x - 1f) { c.overtaken = true; overtakes++; }
            }
        }

        void Despawn(int i)
        {
            var c = cars[i];
            c.t.gameObject.SetActive(false);
            cars.RemoveAt(i);
            carPool.Add(c);
        }

        void Hit(Car c)
        {
            if (shots) { Smash(c, false); return; }
            if (nitroT > 0f || graceT > 0f)
            {
                if (graceT > 0f && nitroT <= 0f) return;
                if (c.solid) { graceT = 0.6f; Damage(c.t.position); shake = 0.5f; Sfx.I.Play("crash", 0.7f, 0.9f); return; } // nitro can't flatten a toll booth
                Smash(c, true);
                coinsRun += 3 * CoinMul;
                if (nitroT > 0f) runSmashes++;
                Popup(c.t.position + Vector3.up * 2f, "SMASH +" + Mathf.RoundToInt(3 * CoinMul), Pal.H("4FC3F7"));
                return;
            }
            if (shieldT > 0f)
            {
                shieldT = 0f; graceT = 1.2f;
                if (!c.solid) Smash(c, false);
                runShieldSaves++;
                Damage(c.t.position);
                Sfx.I.Play("shield");
                Popup(player.transform.position + Vector3.up * 2.5f, "SHIELD SAVED YOU", Pal.H("64B5F6"));
                return;
            }
            if (savesUsed < CurCar.saves)
            {
                savesUsed++; graceT = 1.5f;
                if (!c.solid) Smash(c, false);
                Damage(c.t.position);
                Popup(player.transform.position + Vector3.up * 2.5f, "TOUGH AS NAILS", Pal.H("FFB74D"));
                return;
            }
            if (TutorialForgives) { graceT = 1.5f; if (!c.solid) Smash(c, false); Damage(c.t.position); Toast("Careful! (crashes don't count yet)"); return; }
            if (testDrive) { graceT = 1.5f; if (!c.solid) Smash(c, false); Damage(c.t.position); Toast("Test drive: crashes don't count"); return; }
            crashed = true; crashT = 0f;
            Burst(player.transform.position + new Vector3(0, 0.8f, pHalf.x * 0.6f), Save.PaintColor(RunCar), 18, true);
            Haptics.Pulse(300);
            endReason = c.solid ? "Hit the toll plaza" : c.rival ? "Crashed into the rival" : c.cone ? "Hit the roadworks" : c.emergency ? "Hit an emergency vehicle" : "Crashed";
            Damage(c.t.position); Damage(c.t.position);
            shake = 0.9f;
            if (!c.solid) Smash(c, false);
            Sfx.I.Play("crash");
#if UNITY_ANDROID || UNITY_IOS
            if (Save.Vibrate) Handheld.Vibrate();
#endif
        }

        void Smash(Car c, bool hard)
        {
            c.flying = true;
            float side = c.t.position.x >= px ? 1f : -1f;
            float mass = c.cone ? 0.4f : (c.type == CarArt.Truck || c.type == CarArt.Tanker || c.type == CarArt.Bus) ? 0.45f : 1f;
            c.vel = new Vector3(side * Random.Range(5f, 9f), Random.Range(7f, hard ? 13f : 9f) * mass, (speed + Random.Range(4f, 12f)) * (c.cone ? 0.6f : 1f));
            c.brake.SetActive(false); c.indL.SetActive(false); c.indR.SetActive(false);
            Burst((c.t.position + player.transform.position) * 0.5f + Vector3.up * 0.7f, c.cone ? Pal.H("FF6D00") : TrafficPaints[Random.Range(0, TrafficPaints.Length)], c.cone ? 6 : 10, !c.cone);
            c.spin = new Vector3(Random.Range(-300f, 300f), Random.Range(-400f, 400f), Random.Range(-500f, 500f));
            shake = Mathf.Max(shake, hard ? 0.35f : 0.6f);
            if (hard) Sfx.I.Play("crash", 0.6f, 1.3f);
            else Sfx.I.Play("crash", 0.8f, 1.1f);
        }

        float CoinMul => testDrive ? 0f : CurCar.coinMul * Mastery.CoinBonus(RunCar) * RouteCoinMul;

        void NearMiss(Car c)
        {
            nearMisses++;
            combo++; comboT = 4f;
            int v = Mathf.RoundToInt(Mathf.Min(1 + combo / 3, 5) * CurCar.nearMul * (c.oncoming ? 2f : 1f));
            coinsRun += v * CoinMul;
            string txt = c.oncoming ? "HEAD-ON MISS!" : combo >= 3 ? "CLOSE! x" + combo : "CLOSE!";
            Haptics.Pulse(25);
            // shown in the small tag at the top left, never over the road
            missTxt = txt + "  +" + Mathf.RoundToInt(v * CoinMul); missT = 1.2f;
            Sfx.I.Play("whoosh", 0.8f, 0.9f + Random.value * 0.3f);
            if (Random.value < 0.3f) Sfx.I.Play("horn", 0.6f, 0.9f + Random.value * 0.2f);
        }

        // ---------- pickups ----------

        void SpawnPick(int kind, int l, float z)
        {
            Pick p;
            if (pickPool.Count > 0) { p = pickPool[pickPool.Count - 1]; pickPool.RemoveAt(pickPool.Count - 1); }
            else
            {
                var go = new GameObject("Pick");
                go.AddComponent<MeshFilter>();
                go.AddComponent<MeshRenderer>().sharedMaterial = World.Mat;
                p = new Pick { t = go.transform };
            }
            p.kind = kind;
            p.t.GetComponent<MeshFilter>().sharedMesh = pickMesh[kind];
            p.t.position = new Vector3(World.LaneX(l), 0, z);
            p.t.rotation = Quaternion.identity;
            p.t.localScale = Vector3.one;
            p.t.gameObject.SetActive(true);
            picks.Add(p);
        }

        void RemovePick(int i)
        {
            var p = picks[i];
            p.t.gameObject.SetActive(false);
            picks.RemoveAt(i);
            pickPool.Add(p);
        }

        void UpdatePicks(float dt)
        {
            float spin = Time.time * 160f;
            float range = Upgrades.MagnetRange;
            for (int i = picks.Count - 1; i >= 0; i--)
            {
                var p = picks[i];
                Vector3 pos = p.t.position + Vector3.back * speed * dt;
                if (p.kind == PCoin && magnetT > 0f && !crashed)
                {
                    Vector3 to = new Vector3(px, 0, 0) - pos;
                    if (to.magnitude < range * 3f && pos.z < range * 4f) pos += to.normalized * Mathf.Min(to.magnitude, 40f * dt);
                }
                p.t.position = pos;
                p.t.rotation = Quaternion.Euler(0, spin + i * 17f, 0);
                if (pos.z < -12f)
                {
                    if (p.kind == PFuel) nextFuel = Mathf.Min(nextFuel, dist + 60f); // missed it: another one comes soon
                    RemovePick(i); continue;
                }
                // traffic never takes pickups: they stay until you collect them or pass them
                if (crashed) continue;
                if (Mathf.Abs(pos.x - px) < 1.5f && Mathf.Abs(pos.z) < pHalf.x + 0.6f)
                {
                    Collect(p.kind, pos);
                    RemovePick(i);
                }
            }
        }

        void Collect(int kind, Vector3 pos)
        {
            switch (kind)
            {
                case PCoin:
                    coinsRun += CoinMul;
                    Sfx.I.Play("coin", 0.7f, 0.95f + Random.value * 0.1f);
                    break;
                case PFuel:
                    fuel = Mathf.Min(tank, fuel + FuelCan);
                    fuelCans++; lastFuelAt = dist;
                    if (outOfFuel) { outOfFuel = false; endReason = ""; }
                    Sfx.I.Play("fuel");
                    Popup(pos + Vector3.up * 2.5f, "+FUEL", Pal.H("FF8A80"));
                    break;
                case PShield:
                    shieldT = Upgrades.ShieldTime; powerUsed++;
                    Sfx.I.Play("power");
                    Popup(pos + Vector3.up * 2.5f, "SHIELD", Pal.H("64B5F6"));
                    break;
                case PMagnet:
                    magnetT = Upgrades.MagnetTime; powerUsed++;
                    Sfx.I.Play("power");
                    Popup(pos + Vector3.up * 2.5f, "MAGNET", Pal.H("EF9A9A"));
                    break;
                case PNitro:
                    nitroT = Upgrades.NitroTime; powerUsed++;
                    Sfx.I.Play("nitro");
                    Popup(pos + Vector3.up * 2.5f, "NITRO!", Pal.H("4FC3F7"));
                    shake = Mathf.Max(shake, 0.25f);
                    break;
            }
        }

        // ---------- weather and time of day ----------

        void UpdateWeather(float dt)
        {
            float phase = Mathf.Repeat((dist + 300f) / 4200f, 1f);
            // day 0-.42, dusk .42-.55, night .55-.88, dawn .88-1
            float d;
            if (phase < 0.42f) d = 1f;
            else if (phase < 0.55f) d = 1f - (phase - 0.42f) / 0.13f;
            else if (phase < 0.88f) d = 0f;
            else d = (phase - 0.88f) / 0.12f;
            d = Visuals.I.RegionDaylight(d);
            if (daily && Daily.TodayRule == Daily.Rule.NightDrive) d = 0f;
            ApplyTimeOfDay(d, false);

            // weather depends on where you are: never rain in the desert, snow on the pass
            var biome = world.BiomeAt(0f);
            snowing = biome == Biome.Snow;
            if (!raining && dist > nextRainCheck)
            {
                if (biome != Biome.Desert && Random.value < 0.5f)
                {
                    raining = true; rainUntil = dist + Random.Range(700f, 1300f);
                    Toast(snowing ? "Snowfall! Take it easy" : "Rain! The road is slippery");
                }
                nextRainCheck = dist + Random.Range(900f, 1500f);
            }
            if (raining && (dist > rainUntil || biome == Biome.Desert)) { raining = false; nextRainCheck = dist + Random.Range(900f, 1500f); }
            rainK = Mathf.MoveTowards(rainK, raining ? 1f : 0f, dt * 0.4f);
            tunnelK = Mathf.MoveTowards(tunnelK, world.TunnelK(0f), dt * 2.5f);
            world.SetWet(snowing ? 0f : rainK);
            Visuals.I.tunnel = tunnelK;
            Visuals.I.SetRegion(world.RegionAt(0f), dt);

            float m = speed * dt;
            if (daylight < 0.35f) nightM += m;
            if (rainK > 0.5f) rainM += m;
        }

        void ApplyTimeOfDay(float d, bool instant)
        {
            daylight = instant ? d : Mathf.MoveTowards(daylight, d, Time.deltaTime * 0.5f);
            if (Visuals.I != null) Visuals.I.SetTime(daylight, rainK);
            // lights on at night, and from a little before a tunnel (so the cars inside show their lights)
            bool tunnelNear = tunnelK > 0.3f || world.TunnelK(35f) > 0.3f || world.TunnelK(70f) > 0.3f || world.TunnelK(105f) > 0.3f;
            bool night = daylight < 0.45f || tunnelNear;          // car lights
            bool worldNight = daylight < 0.45f || tunnelK > 0.5f;  // street lamps (not in daylight before a tunnel)
            if (worldNight != worldNightOn || instant) { worldNightOn = worldNight; world.SetNight(worldNight); }
            if (night != nightOn || instant)
            {
                nightOn = night;
                playerGlow.SetActive(night);
                foreach (var c in cars) c.glow.SetActive(night);
            }
        }

        // ---------- camera ----------

        void UpdateCamera(float dt)
        {
            float sp01 = Mathf.InverseLerp(StartSpeed, StartSpeed + MaxSpeedGain, speed);
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.6f);
            Vector3 jitter = Random.insideUnitSphere * shake * 0.35f;
            if (crashed)
            {
                // crash cam: swing around the car in slow motion
                float a = Mathf.Lerp(-70f, 40f, Mathf.Clamp01(crashT / 2.2f)) * Mathf.Deg2Rad;
                Vector3 cpos = player.transform.position + new Vector3(Mathf.Sin(a) * 7.5f, 2.6f, -Mathf.Cos(a) * 7.5f);
                float k = Mathf.Clamp01(Time.unscaledDeltaTime * 5f);
                cam.transform.position = Vector3.Lerp(cam.transform.position, cpos, k) + jitter * 0.5f;
                cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(player.transform.position + Vector3.up * 0.8f - cam.transform.position), k * 1.5f);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 50f, k);
                cam.nearClipPlane = 0.3f;
                return;
            }
            if (FirstPerson && !crashed)
            {
                // driver's eye: tied to the car, a little road buzz at speed
                Vector3 buzz = new Vector3(0, Mathf.Sin(Time.time * 37f) * 0.004f * sp01, 0);
                cam.transform.position = player.transform.TransformPoint(eyePos) + buzz + jitter * 0.3f;
                cam.transform.rotation = Quaternion.Euler(4f, yaw * 0.85f, tiltZ * 0.5f);
                cam.nearClipPlane = 0.05f;
                float fovF = 80f + sp01 * 4f + (nitroT > 0f ? 7f : 0f);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovF, dt * 3f);
                steering.localRotation = Quaternion.Euler(-24f, 0, -yaw * 9f);
                return;
            }
            cam.nearClipPlane = 0.3f;
            // follow the car most of the way into a side lane: on tall, narrow phones a looser follow cut it off
            // follow the car fully across the six lanes, and tilt down a little so the car sits above the speedometer
            Vector3 pos = new Vector3(px, 4.6f - sp01 * 0.4f, -8.0f + sp01 * 0.6f);
            Vector3 look = new Vector3(px * 0.94f, -0.4f, 13f);
            cam.transform.position = Vector3.Lerp(cam.transform.position, pos, dt * 6f) + jitter;
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(look - cam.transform.position), dt * 8f);
            // a wide view: at least ~40 degrees across, however tall the screen
            float aspect = Mathf.Max(0.3f, cam.aspect);
            float minV = 2f * Mathf.Atan(Mathf.Tan(20f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg;
            float fov = Mathf.Clamp(Mathf.Max(64f, minV), 64f, 80f) + sp01 * 5f + (nitroT > 0f ? 10f : 0f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, dt * 3f);
        }

        // ---------- missions ----------

        void TrackMissions()
        {
            Missions.Add(MKind.Distance, (int)dist, true);
            Missions.Add(MKind.CoinsRun, Mathf.FloorToInt(coinsRun), true);
            Missions.Add(MKind.NearMiss, nearMisses, true);
            Missions.Add(MKind.NoFuelStretch, (int)bestStretch, true);
            Missions.Add(MKind.Fuel, fuelCans - repFuel); repFuel = fuelCans;
            Missions.Add(MKind.PowerUps, powerUsed - repPower); repPower = powerUsed;
            Missions.Add(MKind.Overtake, overtakes - repOver); repOver = overtakes;
            int cr = Mathf.FloorToInt(coinsRun);
            Missions.Add(MKind.CoinsTotal, cr - repCoins); repCoins = cr;
            Missions.Add(MKind.Night, (int)(nightM - repNight)); repNight = (int)nightM;
            Missions.Add(MKind.Rain, (int)(rainM - repRain)); repRain = (int)rainM;
        }

        // ---------- shared HUD feedback ----------

        class Pop { public Vector3 pos; public string text; public float t; public Color col; }
        readonly List<Pop> popups = new List<Pop>();
        readonly List<string> toasts = new List<string>();
        float toastT;

        void Popup(Vector3 p, string text, Color col) => popups.Add(new Pop { pos = p, text = text, t = 0f, col = col });

        public void Toast(string msg)
        {
            toasts.Add(msg);
            if (msg.StartsWith("Mission")) Sfx.I.Play("mission");
        }

        void UpdatePopups(float dt)
        {
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                popups[i].t += dt;
                popups[i].pos += Vector3.up * dt * 1.5f;
                if (popups[i].t > 1.1f) popups.RemoveAt(i);
            }
            if (toasts.Count > 0) { toastT += Time.unscaledDeltaTime; if (toastT > 2.4f) { toasts.RemoveAt(0); toastT = 0f; } }
        }
    }
}
