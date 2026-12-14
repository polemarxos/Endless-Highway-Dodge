using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    public enum Screen2 { Title, Garage, Missions, Settings, Run, Pause, Over }

    /// <summary>Run flow: driving, traffic, pickups, power-ups, near misses, fuel, crashes, day/night and rain.</summary>
    public partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance;

        public Screen2 screen = Screen2.Title;
        Camera cam;
        World world;

        // ---------- tuning ----------
        const float TrafficSpeed = 14f;
        const float SpawnZ = 150f;
        const float StartSpeed = 22f, MaxSpeedGain = 34f;
        const float NitroMul = 1.55f;
        const float FuelCan = 35f;

        // ---------- player ----------
        GameObject player;
        MeshFilter playerMF;
        GameObject playerGlow, shieldBubble, nitroFlame;
        Vector2 pHalf;
        int targetLane = 1;
        float px, pvx, tiltZ, spinY;

        // ---------- run state ----------
        public float speed, dist, fuel, tank, coinsRun;
        public int nearMisses, overtakes, fuelCans, powerUsed, combo;
        float comboT, shieldT, magnetT, nitroT, graceT, rowT, crashT, coastT;
        float nextCoins, nextFuel, nextPower, lastFuelAt, bestStretch;
        float nightM, rainM;
        bool toughUsed, crashed, outOfFuel;
        public string endReason = "";
        float mTick;
        int repFuel, repPower, repOver, repCoins; float repNight, repRain;
        bool newBest;

        // ---------- weather / time of day ----------
        public float daylight = 1f, rainK;
        bool raining; float rainUntil, nextRainCheck = 1400f;
        bool nightOn;

        // ---------- effects ----------
        float shake;
        float menuScroll;

        class Car
        {
            public Transform t; public int type; public Vector2 half; public int lane;
            public bool threat, passedMid, overtaken, flying;
            public Vector3 vel, spin; public GameObject glow;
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
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.pixelLightCount = 2;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Input.multiTouchEnabled = false;

            World.InitMaterials();
            cam = Camera.main;
            if (cam == null) { cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.gameObject.AddComponent<AudioListener>(); }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 260f;
            cam.fieldOfView = 62f;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.gameObject.SetActive(false);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 175f;

            world = new GameObject("World").AddComponent<World>();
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
            RefreshPlayerCar();
        }

        public void RefreshPlayerCar()
        {
            int c = Save.Car;
            var mb = new MB();
            CarArt.Build(mb, Cars.All[c].body, Save.PaintColor(c));
            playerMF.sharedMesh = mb.Build("player");
            var gb = new MB();
            CarArt.Glows(gb, Cars.All[c].body, true);
            playerGlow.GetComponent<MeshFilter>().sharedMesh = gb.Build("playerglow");
            pHalf = CarArt.HalfSize(Cars.All[c].body);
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

        public void StartRun()
        {
            ClearRun();
            RefreshPlayerCar();
            screen = Screen2.Run;
            speed = StartSpeed; dist = 0f;
            tank = Upgrades.TankSize; fuel = tank;
            coinsRun = 0f; nearMisses = overtakes = fuelCans = powerUsed = combo = 0;
            shieldT = magnetT = nitroT = graceT = 0f;
            rowT = 1.2f; crashT = 0f; coastT = 0f;
            nextCoins = 60f; nextFuel = Upgrades.FuelGap * 0.8f; nextPower = 450f + Random.value * 300f;
            lastFuelAt = 0f; bestStretch = 0f; nightM = rainM = 0f;
            toughUsed = crashed = outOfFuel = false; endReason = "";
            targetLane = 1; px = 0f; pvx = 0f; tiltZ = 0f; spinY = 0f; freeMask = 7; lastRow.Clear();
            raining = false; rainK = 0f; nextRainCheck = 1400f + Random.value * 600f;
            repFuel = repPower = repOver = repCoins = 0; repNight = repRain = 0f; mTick = 0f;
            newBest = false;
            Missions.StartRun();
            tutorialT = Save.Tutorial ? 0f : 7f;
            Save.Tutorial = true;
            Sfx.I.Play("click");
        }

        void ClearRun()
        {
            foreach (var c in cars) { c.t.gameObject.SetActive(false); carPool.Add(c); }
            cars.Clear();
            foreach (var p in picks) { p.t.gameObject.SetActive(false); pickPool.Add(p); }
            picks.Clear();
            popups.Clear();
            player.transform.rotation = Quaternion.identity;
            player.transform.position = Vector3.zero;
        }

        void EndRun()
        {
            screen = Screen2.Over;
            TrackMissions();
            earned = Mathf.FloorToInt(coinsRun);
            Save.Coins += earned;
            if ((int)dist > Save.Best) { Save.Best = (int)dist; newBest = true; }
            Save.Runs++;
            Save.TotalMeters += (int)dist;
            PlayerPrefs.Save();
        }
        public int earned;
        public bool NewBest => newBest;

        public void GoTitle()
        {
            ClearRun();
            screen = Screen2.Title;
            RefreshPlayerCar();
        }

        // ---------- update ----------

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (Input.GetKeyDown(KeyCode.Escape)) OnBack();

            if (screen == Screen2.Run) RunUpdate(dt);
            else if (screen != Screen2.Pause && screen != Screen2.Over) MenuUpdate(dt);
            else if (screen == Screen2.Over) { world.Scroll(0f); }

            bool running = screen == Screen2.Run;
            Sfx.I.Drive(running && !crashed, Mathf.InverseLerp(StartSpeed, StartSpeed + MaxSpeedGain, speed), nitroT > 0f, screen == Screen2.Pause ? 0f : rainK, dt);
            UpdatePopups(dt);
        }

        void OnBack()
        {
            switch (screen)
            {
                case Screen2.Run: if (!crashed) screen = Screen2.Pause; break;
                case Screen2.Pause: screen = Screen2.Run; break;
                case Screen2.Garage: case Screen2.Missions: case Screen2.Settings: screen = Screen2.Title; break;
                case Screen2.Over: GoTitle(); break;
                case Screen2.Title: Application.Quit(); break;
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && screen == Screen2.Run && !crashed) screen = Screen2.Pause;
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
            shieldBubble.SetActive(false); nitroFlame.SetActive(false);
            rainK = Mathf.MoveTowards(rainK, 0f, dt * 0.3f);
            world.SetWet(rainK);
            ApplyTimeOfDay(1f, false);

            float a = menuScroll * 0.18f;
            Vector3 target = new Vector3(0, 1.0f, 0.4f);
            Vector3 pos;
            if (screen == Screen2.Garage)
                pos = target + new Vector3(Mathf.Sin(a * 2.2f) * 6.2f, 2.2f, Mathf.Cos(a * 2.2f) * 6.2f);
            else
                pos = target + new Vector3(Mathf.Sin(a) * 4.5f + 3.5f, 2.6f, 8.5f + Mathf.Cos(a) * 1.5f);
            cam.transform.position = Vector3.Lerp(cam.transform.position, pos, dt * 2.5f);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(target + (screen == Screen2.Garage ? Vector3.zero : Vector3.up * 1.4f) - cam.transform.position), dt * 4f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, screen == Screen2.Garage ? 48f : 55f, dt * 3f);
        }

        float Difficulty => 1f - Mathf.Exp(-dist / 6000f);

        void RunUpdate(float dt)
        {
            if (tutorialT > 0f) tutorialT -= dt;
            HandleInput();

            // ----- speed and fuel -----
            float baseSpeed = StartSpeed + MaxSpeedGain * Difficulty;
            float target = baseSpeed * (nitroT > 0f ? NitroMul : 1f);
            if (crashed) speed = Mathf.MoveTowards(speed, 0f, 45f * dt);
            else if (outOfFuel) speed = Mathf.MoveTowards(speed, 0f, 9f * dt);
            else speed = Mathf.MoveTowards(speed, target, (nitroT > 0f ? 30f : 12f) * dt);

            float move = speed * dt;
            dist += move;
            world.Scroll(move);

            if (!crashed && !outOfFuel && nitroT <= 0f)
            {
                float perM = (0.085f + speed * 0.0011f) * (Cars.All[Save.Car].perk == Perk.Frugal ? 0.7f : 1f);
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

            // ----- player lateral motion -----
            float tx = World.LaneX(targetLane);
            float laneSpeed = Upgrades.LaneSpeed * (Cars.All[Save.Car].perk == Perk.Agile ? 1.3f : 1f);
            float prevX = px;
            if (rainK > 0.5f)
            {
                // wet road: springy, slight slide past the lane
                float k = laneSpeed * laneSpeed * 0.9f;
                pvx += (tx - px) * k * dt;
                pvx *= Mathf.Exp(-dt * laneSpeed * 0.85f);
                px += pvx * dt;
            }
            else
            {
                px = Mathf.MoveTowards(px, tx, laneSpeed * dt);
                pvx = (px - prevX) / Mathf.Max(dt, 0.0001f);
            }
            if (!crashed)
            {
                tiltZ = Mathf.Lerp(tiltZ, -pvx * 0.9f, dt * 10f);
                player.transform.position = new Vector3(px, 0, 0);
                player.transform.rotation = Quaternion.Euler(0, pvx * 1.8f, tiltZ);
            }
            else
            {
                crashT += dt;
                spinY += dt * Mathf.Lerp(540f, 0f, crashT);
                player.transform.rotation = Quaternion.Euler(0, spinY, 0);
                if (crashT > 1.4f) EndRun();
            }

            shieldBubble.SetActive(shieldT > 0f && (shieldT > 2f || Mathf.Repeat(shieldT, 0.3f) > 0.15f));
            nitroFlame.SetActive(nitroT > 0f);
            if (nitroT > 0f) nitroFlame.transform.localScale = new Vector3(1f, 1f, 0.8f + Random.value * 0.5f);

            // ----- spawning -----
            if (!crashed && !outOfFuel)
            {
                rowT -= dt;
                if (rowT <= 0f)
                {
                    SpawnRow();
                    rowT = Mathf.Lerp(1.25f, 0.62f, Difficulty) * Random.Range(0.85f, 1.25f);
                }
            }

            UpdateCars(dt);
            UpdatePicks(dt);
            UpdateWeather(dt);
            UpdateCamera(dt);

            mTick += dt;
            if (mTick > 1f) { mTick = 0f; TrackMissions(); }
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
            if (began) { touchStart = pos; touchActive = !OverPauseButton(pos); }
            if (!down) { touchActive = false; return; }
            if (!touchActive) return;
            float th = Mathf.Max(30f, Screen.width * 0.06f);
            float dx = pos.x - touchStart.x;
            if (Mathf.Abs(dx) > th && Mathf.Abs(dx) > Mathf.Abs(pos.y - touchStart.y))
            {
                Steer(dx > 0 ? 1 : -1);
                touchStart = pos; // allow a second lane change in the same drag
            }
        }

        void Steer(int dir)
        {
            int nl = Mathf.Clamp(targetLane + dir, 0, 2);
            if (nl == targetLane) { shake = Mathf.Max(shake, 0.08f); return; }
            targetLane = nl;
        }

        // ---------- traffic ----------

        int freeMask = 7;                 // lanes the player may be in after the last row (bit per lane)
        readonly List<Car> lastRow = new List<Car>();

        /// <summary>Front edge (z) of the last row's cars, so a long bus never overlaps the next row.</summary>
        float LastRowFront()
        {
            float f = float.MinValue;
            foreach (var c in lastRow) if (!c.flying && c.t.gameObject.activeSelf) f = Mathf.Max(f, c.t.position.z + c.half.x);
            return f;
        }

        void SpawnRow()
        {
            float d = Difficulty;
            float rel = Mathf.Max(6f, speed - TrafficSpeed);
            // enough room after the last row to dodge again
            if (SpawnZ - LastRowFront() < Mathf.Max(10f, rel * 0.62f)) { rowT = 0.05f; return; }

            float r = Random.value;
            float pEmpty = Mathf.Lerp(0.18f, 0.06f, d), pDouble = Mathf.Lerp(0.22f, 0.55f, d);
            int free;
            lastRow.Clear();
            if (r < pEmpty)
            {
                free = PickLane(freeMask);
            }
            else if (r < pEmpty + pDouble)
            {
                // two cars: the open lane must be one move away from every lane the player could be in
                int cand = 0;
                for (int l = 0; l < 3; l++)
                {
                    bool ok = true;
                    for (int f = 0; f < 3; f++) if ((freeMask & (1 << f)) != 0 && Mathf.Abs(l - f) > 1) ok = false;
                    if (ok) cand |= 1 << l;
                }
                free = PickLane(cand == 0 ? 2 : cand);
                for (int l = 0; l < 3; l++) if (l != free) SpawnCar(l, SpawnZ + Random.Range(-1.5f, 1.5f));
                freeMask = 1 << free;
            }
            else
            {
                int carLane = Random.Range(0, 3);
                SpawnCar(carLane, SpawnZ);
                freeMask = 7 & ~(1 << carLane);
                free = PickLane(freeMask);
            }

            // pickups go in an open lane, a little behind the row
            float pz = SpawnZ - 6f;
            if (dist >= nextFuel)
            {
                SpawnPick(PFuel, free, pz);
                nextFuel = dist + Upgrades.FuelGap * Random.Range(0.85f, 1.15f);
            }
            else if (dist >= nextPower)
            {
                int k = Random.value < 0.4f ? PShield : (Random.value < 0.55f ? PMagnet : PNitro);
                SpawnPick(k, free, pz);
                nextPower = dist + Random.Range(550f, 900f);
            }
            else if (dist >= nextCoins)
            {
                int n = Random.Range(4, 8);
                for (int i = 0; i < n; i++) SpawnPick(PCoin, free, pz - i * 3.2f);
                nextCoins = dist + Random.Range(50f, 110f);
            }
        }

        static int PickLane(int mask)
        {
            int n = 0; for (int l = 0; l < 3; l++) if ((mask & (1 << l)) != 0) n++;
            if (n == 0) return 1;
            int k = Random.Range(0, n);
            for (int l = 0; l < 3; l++) if ((mask & (1 << l)) != 0 && k-- == 0) return l;
            return 1;
        }

        void SpawnCar(int l, float z)
        {
            int type = CarArt.TrafficTypes[Random.Range(0, CarArt.TrafficTypes.Length)];
            if (Difficulty < 0.08f && (type == CarArt.Bus || type == CarArt.Truck)) type = CarArt.Sedan;
            Car c;
            if (carPool.Count > 0) { c = carPool[carPool.Count - 1]; carPool.RemoveAt(carPool.Count - 1); }
            else
            {
                var go = new GameObject("Car");
                go.AddComponent<MeshFilter>();
                go.AddComponent<MeshRenderer>().sharedMaterial = World.Mat;
                var g = new GameObject("Glow");
                g.transform.SetParent(go.transform, false);
                g.AddComponent<MeshFilter>();
                g.AddComponent<MeshRenderer>().sharedMaterial = World.GlowMat;
                c = new Car { t = go.transform, glow = g };
            }
            c.type = type; c.lane = l; c.half = CarArt.HalfSize(type);
            c.threat = c.passedMid = c.overtaken = c.flying = false;
            c.t.GetComponent<MeshFilter>().sharedMesh = CarMesh(type, Random.Range(0, TrafficPaints.Length), out var glow);
            c.glow.GetComponent<MeshFilter>().sharedMesh = glow;
            c.glow.SetActive(nightOn);
            c.t.position = new Vector3(World.LaneX(l), 0, z + c.half.x);
            c.t.rotation = Quaternion.identity;
            c.t.gameObject.SetActive(true);
            cars.Add(c);
            lastRow.Add(c);
        }

        void UpdateCars(float dt)
        {
            float rel = speed - TrafficSpeed;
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
                c.t.position += Vector3.back * rel * dt;
                float z = c.t.position.z;
                if (z < -25f || z > SpawnZ + 60f) { Despawn(i); continue; }
                if (crashed) continue;

                float dx = Mathf.Abs(c.t.position.x - px);
                float gap = z - c.half.x - pHalf.x;
                // collision
                if (dx < c.half.y + pHalf.y - 0.12f && Mathf.Abs(z) < c.half.x + pHalf.x - 0.2f)
                {
                    Hit(c);
                    continue;
                }
                // threat: the car was right in front of you, closing fast
                if (dx < 1.6f && gap > 0f && gap < rel * 0.45f + 2f) c.threat = true;
                if (!c.passedMid && z < 0f)
                {
                    c.passedMid = true;
                    if ((c.threat || dx < 2.5f) && !outOfFuel) NearMiss(c);
                }
                if (!c.overtaken && z < -c.half.x - pHalf.x - 1f) { c.overtaken = true; overtakes++; }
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
            if (nitroT > 0f || graceT > 0f)
            {
                if (graceT > 0f && nitroT <= 0f) return;
                Smash(c, true);
                coinsRun += 3 * CoinMul;
                Popup(c.t.position + Vector3.up * 2f, "SMASH +" + Mathf.RoundToInt(3 * CoinMul), Pal.H("4FC3F7"));
                return;
            }
            if (shieldT > 0f)
            {
                shieldT = 0f; graceT = 1.2f;
                Smash(c, false);
                Sfx.I.Play("shield");
                Popup(player.transform.position + Vector3.up * 2.5f, "SHIELD SAVED YOU", Pal.H("64B5F6"));
                return;
            }
            if (Cars.All[Save.Car].perk == Perk.Tough && !toughUsed)
            {
                toughUsed = true; graceT = 1.5f;
                Smash(c, false);
                Popup(player.transform.position + Vector3.up * 2.5f, "TOUGH AS NAILS", Pal.H("FFB74D"));
                return;
            }
            crashed = true; crashT = 0f;
            endReason = "Crashed";
            shake = 0.9f;
            Smash(c, false);
            Sfx.I.Play("crash");
#if UNITY_ANDROID || UNITY_IOS
            if (Save.Vibrate) Handheld.Vibrate();
#endif
        }

        void Smash(Car c, bool hard)
        {
            c.flying = true;
            float side = c.t.position.x >= px ? 1f : -1f;
            c.vel = new Vector3(side * Random.Range(5f, 9f), Random.Range(7f, hard ? 13f : 9f), speed + Random.Range(4f, 12f));
            c.spin = new Vector3(Random.Range(-300f, 300f), Random.Range(-400f, 400f), Random.Range(-500f, 500f));
            shake = Mathf.Max(shake, hard ? 0.35f : 0.6f);
            if (hard) Sfx.I.Play("crash", 0.6f, 1.3f);
            else Sfx.I.Play("crash", 0.8f, 1.1f);
        }

        float CoinMul => Cars.All[Save.Car].perk == Perk.Coins ? 1.25f : 1f;

        void NearMiss(Car c)
        {
            nearMisses++;
            combo++; comboT = 4f;
            int v = Mathf.Min(1 + combo / 3, 5) * (Cars.All[Save.Car].perk == Perk.Agile ? 2 : 1);
            coinsRun += v * CoinMul;
            string txt = combo >= 3 ? "CLOSE! x" + combo : "CLOSE!";
            Popup(new Vector3((c.t.position.x + px) * 0.5f, 2.6f, 2f), txt + "  +" + Mathf.RoundToInt(v * CoinMul), Pal.H("FFEB3B"));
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
                // a car drove over it
                bool eaten = false;
                foreach (var c in cars)
                {
                    if (c.flying) continue;
                    if (Mathf.Abs(c.t.position.x - pos.x) < 1.2f && Mathf.Abs(c.t.position.z - pos.z) < c.half.x + 0.8f) { eaten = true; break; }
                }
                if (eaten)
                {
                    if (p.kind == PFuel) nextFuel = Mathf.Min(nextFuel, dist + 40f);
                    RemovePick(i); continue;
                }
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
            ApplyTimeOfDay(d, false);

            if (!raining && dist > nextRainCheck)
            {
                if (Random.value < 0.5f) { raining = true; rainUntil = dist + Random.Range(700f, 1300f); Toast("Rain! The road is slippery"); }
                nextRainCheck = dist + Random.Range(900f, 1500f);
            }
            if (raining && dist > rainUntil) { raining = false; nextRainCheck = dist + Random.Range(900f, 1500f); }
            rainK = Mathf.MoveTowards(rainK, raining ? 1f : 0f, dt * 0.4f);
            world.SetWet(rainK);

            float m = speed * dt;
            if (daylight < 0.35f) nightM += m;
            if (rainK > 0.5f) rainM += m;
        }

        static readonly Color SkyDay = Pal.H("8FD0F2"), SkyDusk = Pal.H("F49A6B"), SkyNight = Pal.H("0E1A33"), SkyRain = Pal.H("7C8B99");

        void ApplyTimeOfDay(float d, bool instant)
        {
            daylight = instant ? d : Mathf.MoveTowards(daylight, d, Time.deltaTime * 0.5f);
            float dl = daylight;
            Color sky = dl > 0.5f ? Color.Lerp(SkyDusk, SkyDay, (dl - 0.5f) * 2f) : Color.Lerp(SkyNight, SkyDusk, dl * 2f);
            sky = Color.Lerp(sky, SkyRain * Mathf.Lerp(0.35f, 1f, dl), rainK * 0.7f);
            cam.backgroundColor = sky;
            RenderSettings.fogColor = sky;
            RenderSettings.fogEndDistance = Mathf.Lerp(175f, 110f, rainK);
            RenderSettings.fogStartDistance = Mathf.Lerp(70f, 25f, rainK);
            RenderSettings.ambientLight = Color.Lerp(new Color(0.16f, 0.2f, 0.32f), new Color(0.55f, 0.58f, 0.62f), dl) * Mathf.Lerp(1f, 0.85f, rainK);
            if (world.sun != null)
            {
                world.sun.intensity = Mathf.Lerp(0.18f, 1.05f, dl) * Mathf.Lerp(1f, 0.6f, rainK);
                world.sun.color = Color.Lerp(Pal.H("8FA8FF"), dl < 0.8f ? Pal.H("FFC69A") : Pal.H("FFF4E0"), dl);
            }
            bool night = dl < 0.4f;
            if (night != nightOn || instant)
            {
                nightOn = night;
                world.SetNight(night);
                playerGlow.SetActive(night);
                foreach (var c in cars) c.glow.SetActive(night);
            }
        }

        // ---------- camera ----------

        void UpdateCamera(float dt)
        {
            float sp01 = Mathf.InverseLerp(StartSpeed, StartSpeed + MaxSpeedGain, speed);
            Vector3 pos = new Vector3(px * 0.55f, 5.0f - sp01 * 0.4f, -8.2f + sp01 * 0.6f);
            Vector3 look = new Vector3(px * 0.35f, 0.8f, 12f);
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.6f);
            Vector3 jitter = Random.insideUnitSphere * shake * 0.35f;
            cam.transform.position = Vector3.Lerp(cam.transform.position, pos, dt * 6f) + jitter;
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(look - cam.transform.position), dt * 8f);
            float fov = 60f + sp01 * 6f + (nitroT > 0f ? 12f : 0f);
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
