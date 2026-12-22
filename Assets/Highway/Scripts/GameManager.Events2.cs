using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// 0.4 road events, run one at a time by a scheduler: roadworks, emergency vehicles, speed cameras
    /// (police chase), forks (risky / safe route), pit stops, two-way stretches. Weather runs on its own clock.
    /// </summary>
    public partial class GameManager
    {
        enum Ev { None, Roadworks, Emergency, SpeedCam, Fork, PitStop, TwoWay, Rival, Toll }
        Ev activeEv;
        float nextEvent, evAbs;           // evAbs: road position (absolute metres) of the event's key point
        int camMask;

        // police chase
        readonly List<Car> cops = new List<Car>();
        Wx shotWeather = Wx.None;
        bool chase; float chaseT, bustT; int runEscapes, runBusted, runPits, runTwoWay;

        // route chosen at a fork: +1 risky, -1 safe, 0 none
        int route; float routeEnd;
        // two-way stretch (absolute road positions)
        float twStart = -1f, twEnd = -1f, oncomingT;
        // weather extremes
        public enum Wx { None, Fog, Sandstorm, Ice, Storm }
        public Wx weather;
        float wxEnd, nextWeather, nextIce, iceT, lightningT, thunderT, flash, thunderDist;
        bool iceWarned;

        void ResetEvents2()
        {
            activeEv = Ev.None;
            nextEvent = 700f + Random.value * 500f;
            if (EventDay) nextEvent = 300f;
            ResetEvents3();
            cops.Clear(); chase = false; chaseT = bustT = 0f;
            runEscapes = runBusted = runPits = runTwoWay = 0;
            route = 0; routeEnd = 0f;
            twStart = twEnd = -1f; oncomingT = 0f;
            weather = Wx.None; wxEnd = 0f; nextWeather = 1100f + Random.value * 900f; iceT = 0f; flash = 0f; iceWarned = false;
            if (daily && Daily.TodayRule == Daily.Rule.WildWeather) nextWeather = 150f;
            Visuals.I.fogBoost = daily && Daily.TodayRule == Daily.Rule.WildWeather ? 1f : 0f;
        }

        // ---------- multipliers used by the spawner and coins ----------

        bool InTwoWayAbs(float abs) => false; // the two-way stretches were removed (0.4.1)
        /// <summary>The player is on the oncoming side of the road.</summary>
        bool OnOncoming => World.LaneOf(px) < 3;

        /// <summary>Lane that traffic must not use at a point ahead (roadworks or the oncoming lane), or -1.</summary>
        int LaneBlockedAt(float z)
        {
            if (InRoadworks(z)) return rwLane;
            if (InTwoWayAbs(dist + z)) return 0;
            return -1;
        }

        float RouteCoinMul => (route > 0 ? 2f : 1f) * (OnOncoming ? (DailyRule(Daily.Rule.OncomingRush) ? 3f : 2f) : 1f);
        float RowMul => (route > 0 ? 0.8f : route < 0 ? 1.15f : 1f) * (daily && Daily.TodayRule == Daily.Rule.RushHour ? 0.78f : 1f);
        float DoubleAdj => (route > 0 ? 0.2f : route < 0 ? -0.15f : 0f) + (daily && Daily.TodayRule == Daily.Rule.RushHour ? 0.15f : 0f);

        // ---------- scheduler ----------

        void ScheduleEvents(float dt)
        {
            if (shots || tutStep >= 0) { if (shots) UpdateWeatherEvents(dt); return; } // store screenshots and the tutorial: a plain drive
            UpdateRival();
            UpdateToll();
            // finish the active event
            switch (activeEv)
            {
                case Ev.Roadworks:
                    if (rwLane < 0 || dist > rwEnd + 40f) { if (rwLane >= 0) runRoadworks++; rwLane = -1; EndEvent(); }
                    break;
                case Ev.Emergency:
                    if (emergencyWarn <= 0f && emergencyCar == null) EndEvent();
                    break;
                case Ev.SpeedCam:
                    if (dist >= evAbs && camMask >= 0)
                    {
                        int lane = World.LaneOf(px) - 3; // cameras watch your side only
                        if ((camMask & (1 << lane)) != 0) { flash = 1f; Sfx.I.Play("shutter"); StartChase(); }
                        else { int v = Mathf.RoundToInt(10 * CoinMul); coinsRun += v; ShowEvent("DODGED THE SPEED CAMERA  +" + v, 2f); }
                        camMask = -1;
                    }
                    if (camMask < 0 && !chase) EndEvent();
                    break;
                case Ev.Fork:
                    if (dist >= evAbs)
                    {
                        route = targetLane <= 3 ? 1 : targetLane == 5 ? -1 : 0; // left of your side (or the oncoming side) = risky
                        routeEnd = dist + 900f;
                        ShowEvent(route > 0 ? "RISKY ROUTE: DOUBLE COINS!" : route < 0 ? "SAFE ROUTE: LIGHTER TRAFFIC" : "STRAIGHT ON", 2.5f);
                        EndEvent();
                    }
                    break;
                case Ev.PitStop:
                    if (dist >= evAbs)
                    {
                        if (targetLane == 5 && !crashed) PitStop();
                        EndEvent();
                    }
                    break;
                case Ev.TwoWay:
                    if (dist > twEnd + 40f) { twStart = twEnd = -1f; runTwoWay++; EndEvent(); }
                    break;
                case Ev.Rival:
                    if (rivalDone) EndEvent();
                    break;
                case Ev.Toll:
                    if (tollAbs < 0f) EndEvent();
                    break;
            }
            if (route != 0 && dist > routeEnd) route = 0;

            // start a new one
            if (activeEv == Ev.None && dist > nextEvent && world.KindAt(SpawnZ) == World.Kind.Normal && world.KindAt(SpawnZ + 60f) == World.Kind.Normal && !chase)
            {
                var pool = new List<Ev> { Ev.Roadworks, Ev.Emergency, Ev.SpeedCam, Ev.SpeedCam, Ev.Fork, Ev.PitStop, Ev.Rival, Ev.Rival, Ev.Toll, Ev.Toll };
                if (fuel / Mathf.Max(1f, tank) < 0.45f || damage > 0) { pool.Add(Ev.PitStop); pool.Add(Ev.PitStop); }
                if (DailyRule(Daily.Rule.NoFuel)) pool.RemoveAll(x => x == Ev.PitStop);
                var e = pool[Random.Range(0, pool.Count)];
                // event days: mostly that day's event
                if (Random.value < 0.8f)
                {
                    if (DailyRule(Daily.Rule.PoliceDay)) e = Ev.SpeedCam;
                    else if (DailyRule(Daily.Rule.RivalDay)) e = Ev.Rival;
                    else if (DailyRule(Daily.Rule.TollRun)) e = Ev.Toll;
                }
                StartEvent(e);
            }

            // two-way stretch: oncoming cars in the left lane
            if (twStart >= 0f && dist + SpawnZ > twStart && dist + SpawnZ < twEnd)
            {
                oncomingT -= dt;
                if (oncomingT <= 0f)
                {
                    oncomingT = Random.Range(1.4f, 2.6f);
                    if (LaneClear(null, 0, SpawnZ - 25f, SpawnZ + 15f))
                    {
                        SpawnCar(0, SpawnZ, CarArt.TrafficTypes[Random.Range(0, 9)]);
                        var c = cars[cars.Count - 1];
                        c.spd = -15f; c.oncoming = true;
                        c.t.rotation = Quaternion.Euler(0, 180f, 0);
                        c.glow.SetActive(true);
                    }
                }
            }

            UpdateChase(dt);
            UpdateWeatherEvents(dt);
        }

        /// <summary>Police day, rival day and toll run: that event comes round much more often.</summary>
        bool EventDay => DailyRule(Daily.Rule.PoliceDay) || DailyRule(Daily.Rule.RivalDay) || DailyRule(Daily.Rule.TollRun);

        void EndEvent()
        {
            activeEv = Ev.None;
            nextEvent = dist + (EventDay ? Random.Range(250f, 450f) : Random.Range(650f, 1200f));
        }

        void StartEvent(Ev e)
        {
            activeEv = e;
            switch (e)
            {
                case Ev.Roadworks: StartRoadworks(); break;
                case Ev.Rival: StartRival(); break;
                case Ev.Toll: StartToll(); break;
                case Ev.Emergency: StartEmergency(); break;
                case Ev.SpeedCam:
                {
                    // watch one or two lanes, never all three
                    int[] masks = { 1, 2, 4, 3, 5, 6 };
                    camMask = masks[Random.Range(0, masks.Length)];
                    evAbs = dist + SpawnZ;
                    SpawnStatic(EventArt.SpeedCam(camMask), new Vector3(0, 0, SpawnZ), true, Vector2.one);
                    SpawnStatic(EventArt.CamStripes(camMask), new Vector3(0, 0, SpawnZ), true, Vector2.one, true);
                    ShowEvent("SPEED CAMERA AHEAD: AVOID THE RED LANES", 3f);
                    break;
                }
                case Ev.Fork:
                    evAbs = dist + SpawnZ;
                    SpawnStatic(EventArt.Fork(), new Vector3(0, 0, SpawnZ), true, Vector2.one);
                    ShowEvent("FORK AHEAD: LEFT = RISKY x2  ·  RIGHT = SAFE", 3.5f);
                    break;
                case Ev.PitStop:
                    evAbs = dist + SpawnZ + 120f;
                    SpawnStatic(EventArt.Sign(Pal.H("1B5E20"), 0), new Vector3(World.Lane * 3f + 1.3f, 0, SpawnZ), true, Vector2.one);
                    SpawnStatic(EventArt.Station(), new Vector3(0, 0, SpawnZ + 120f), true, Vector2.one);
                    ShowEvent("PIT STOP AHEAD: KEEP RIGHT TO REFUEL AND REPAIR", 3.5f);
                    break;
                case Ev.TwoWay:
                {
                    twStart = dist + SpawnZ + 40f;
                    twEnd = twStart + Random.Range(700f, 1000f);
                    oncomingT = 0f;
                    SpawnStatic(EventArt.Sign(Pal.H("FFC107"), 1), new Vector3(World.Lane * 3f + 1.3f, 0, SpawnZ), true, Vector2.one);
                    SpawnStatic(EventArt.Sign(Pal.H("FFC107"), 1), new Vector3(-(World.Lane * 1.5f + 1.3f), 0, SpawnZ), true, Vector2.one);
                    for (float a = twStart; a < twEnd; a += 40f)
                        SpawnStatic(EventArt.CentreLine(), new Vector3(0, 0, a - dist + 20f), true, Vector2.one);
                    ShowEvent("TWO-WAY TRAFFIC: ONCOMING IN THE LEFT LANE  ·  COINS x2", 3.5f);
                    break;
                }
            }
        }

        void PitStop()
        {
            fuel = tank;
            bool repaired = damage > 0;
            RefreshPlayerCar(RunCar);   // fresh body: dents gone
            ClearDamage();
            runPits++;
            Sfx.I.Play("fuel");
            ShowEvent(repaired ? "PIT STOP: FULL TANK AND REPAIRED" : "PIT STOP: FULL TANK", 2.5f);
            Popup(player.transform.position + Vector3.up * 2.5f, "FULL TANK", Pal.H("A5D6A7"));
        }

        // ---------- police chase ----------

        void StartChase()
        {
            chase = true; chaseT = 0f; bustT = 0f;
            ShowEvent("CAUGHT SPEEDING! POLICE ON YOUR TAIL", 3f);
            int n = Difficulty > 0.35f ? 2 : 1;
            for (int i = 0; i < n; i++)
            {
                int lane = i == 0 ? targetLane : (targetLane == 0 ? 1 : targetLane == World.Lanes - 1 ? targetLane - 1 : targetLane + (Random.value < 0.5f ? -1 : 1));
                SpawnCar(lane, -55f - i * 14f, CarArt.Police);
                var c = cars[cars.Count - 1];
                c.cop = true; c.police = true;
                c.spd = speed + 9f;
                c.indL.GetComponent<MeshFilter>().sharedMesh = BeaconMesh(CarArt.Police, -1);
                c.indR.GetComponent<MeshFilter>().sharedMesh = BeaconMesh(CarArt.Police, 1);
                cops.Add(c);
            }
        }

        void UpdateChase(float dt)
        {
            for (int i = cops.Count - 1; i >= 0; i--) if (!cars.Contains(cops[i])) cops.RemoveAt(i);
            if (!chase) return;
            chaseT += dt;
            bool escaped = chaseT > 25f || tunnelK > 0.6f || cops.Count == 0;
            if (cops.Count > 0)
            {
                bool allFar = true;
                foreach (var c in cops) if (c.t.position.z > -60f) allFar = false;
                if (allFar && chaseT > 6f) escaped = true;
            }
            if (escaped && !crashed)
            {
                chase = false;
                runEscapes++;
                int v = Mathf.RoundToInt(50 * CoinMul);
                coinsRun += v;
                ShowEvent("YOU LOST THE POLICE!  +" + v, 2.5f);
                Popup(player.transform.position + Vector3.up * 3f, "ESCAPED +" + v, Pal.H("80DEEA"));
                foreach (var c in cops) c.police = false; // they give up and drop back
            }
        }

        /// <summary>Police: get into the player's lane behind them and close in; three seconds on the bumper is a bust.</summary>
        void PoliceAI(Car c, float dt)
        {
            float z = c.t.position.z;
            bool blink = Mathf.Repeat(Time.time * 3f, 1f) < 0.5f;
            c.indL.SetActive(blink); c.indR.SetActive(!blink);
            c.glow.SetActive(true);
            if (!c.police || !chase)
            {
                // giving up: drop back and leave
                c.spd = Mathf.MoveTowards(c.spd, speed - 10f, dt * 10f);
                c.indL.SetActive(false); c.indR.SetActive(false);
                return;
            }
            int myLane = c.Changing ? c.laneTo : c.lane;
            if (c.Changing)
            {
                c.laneT += dt / 0.7f;
                if (c.laneT >= 1f) { c.lane = c.laneTo; c.laneTo = -1; c.laneT = 0f; c.t.rotation = Quaternion.identity; }
            }
            float want = speed + 9f;
            // chase the player's lane
            if (!c.Changing && myLane != targetLane)
            {
                int dir = targetLane > myLane ? 1 : -1;
                int nl = myLane + dir;
                bool besidePlayer = z > -pHalf.x - c.half.x - 1f && z < pHalf.x + c.half.x + 1f && Mathf.Abs(World.LaneX(nl) - px) < 2.2f;
                if (nl != LaneBlockedAt(z) && !besidePlayer && LaneClear(c, nl, z - c.half.x - 4f, z + c.half.x + 14f))
                { c.laneTo = nl; c.laneT = 0f; }
            }
            // traffic ahead: slow to traffic speed (that's how you lose them)
            if (!LaneClear(c, myLane, z + c.half.x, z + c.half.x + 16f)) want = TrafficSpeed;
            // close in behind the player
            bool sameLane = Mathf.Abs(World.LaneX(myLane) - px) < 1.6f;
            float gap = -z - c.half.x - pHalf.x; // distance from the cop's nose to the player's tail
            if (sameLane && z < 0f)
            {
                want = gap > 6f ? speed + 6f : speed + Mathf.Clamp(gap - 0.6f, -2f, 2f);
                if (gap < 1.6f) bustT += dt; else bustT = Mathf.Max(0f, bustT - dt * 0.5f);
                if (gap < 0f) c.t.position = new Vector3(c.t.position.x, 0, -(c.half.x + pHalf.x)); // never ram
            }
            c.spd = Mathf.MoveTowards(c.spd, want, dt * 16f);
            if (bustT > 3f) Busted();
        }

        /// <summary>Caught: the run is over, unless a shield or the car's toughness gets you away once.</summary>
        void Busted()
        {
            chase = false; bustT = 0f;
            foreach (var c in cops) c.police = false;
            if (shieldT > 0f)
            {
                shieldT = 0f; graceT = 1.2f; runShieldSaves++;
                Sfx.I.Play("shield");
                ShowEvent("SHIELD! YOU SLIPPED AWAY FROM THE POLICE", 3f);
                return;
            }
            if (savesUsed < CurCar.saves)
            {
                savesUsed++; graceT = 1.5f;
                ShowEvent("TOUGH AS NAILS! THE POLICE LET YOU GO", 3f);
                return;
            }
            runBusted++;
            Sfx.I.Play("siren", 0.8f);
            ShowEvent("BUSTED!", 3f);
            endReason = "Busted by the police";
            crashed = true; crashT = 0f;
            Haptics.Pulse(200);
        }

        // ---------- weather extremes ----------

        /// <summary>Each place's typical weather.</summary>
        List<Wx> RegionWeather(Region rg)
        {
            switch (rg)
            {
                case Region.Lakeside: return new List<Wx> { Wx.Fog, Wx.Fog, Wx.Fog, Wx.Storm };
                case Region.OldMill: return new List<Wx> { Wx.Storm, Wx.Storm, Wx.Fog };
                case Region.HarbourCity: return new List<Wx> { Wx.Fog, Wx.Fog, Wx.Storm };
                case Region.RedCanyon: return new List<Wx> { Wx.Sandstorm };
                case Region.FrostPeak: return new List<Wx> { Wx.Ice, Wx.Ice, Wx.Fog };
                case Region.NeonBay: return new List<Wx> { Wx.Storm, Wx.Storm, Wx.Fog };
                case Region.GoldCoast: return new List<Wx> { Wx.Fog };
                case Region.EndOfRoad: return new List<Wx> { Wx.Sandstorm, Wx.Storm };
                default: return new List<Wx> { Wx.Fog, Wx.Fog, Wx.Storm };
            }
        }

        void UpdateWeatherEvents(float dt)
        {
            if (shots)
            {
                // screenshots: clear weather unless a shot asks for one
                weather = shotWeather;
                Visuals.I.fogK = weather == Wx.Fog ? 1f : 0f;
                Visuals.I.denseK = weather == Wx.Fog ? 1f : 0f;
                Visuals.I.dustK = weather == Wx.Sandstorm ? 1f : 0f;
                return;
            }
            var b = world.BiomeAt(0f);
            if (weather == Wx.None && dist > nextWeather)
            {
                var opts = RegionWeather(world.RegionAt(0f));
                // keep what the ground allows: sandstorms in the desert, ice on snow
                opts.RemoveAll(w => (w == Wx.Sandstorm && b != Biome.Desert) || (w == Wx.Ice && b != Biome.Snow) || (w == Wx.Storm && b == Biome.Desert && world.RegionAt(0f) != Region.EndOfRoad));
                if (opts.Count == 0) opts.Add(Wx.Fog);
                weather = opts[Random.Range(0, opts.Count)];
                wxEnd = dist + Random.Range(600f, 900f);
                nextIce = dist + 60f; iceWarned = false;
                switch (weather)
                {
                    case Wx.Fog: ShowEvent("THICK FOG AHEAD", 2.5f); break;
                    case Wx.Sandstorm: ShowEvent("SANDSTORM!", 2.5f); break;
                    case Wx.Ice: ShowEvent("BLACK ICE: WATCH THE SHINY PATCHES", 3f); SpawnStatic(EventArt.Sign(Pal.H("ECEFF1"), 2), new Vector3(World.Lane * 3f + 1.3f, 0, SpawnZ), true, Vector2.one); break;
                    case Wx.Storm: ShowEvent("THUNDERSTORM!", 2.5f); raining = true; rainUntil = wxEnd; lightningT = 2f; break;
                }
            }
            if (weather != Wx.None && (dist > wxEnd || (weather == Wx.Sandstorm && b != Biome.Desert) || (weather == Wx.Ice && b != Biome.Snow)))
            {
                weather = Wx.None;
                nextWeather = dist + (daily && Daily.TodayRule == Daily.Rule.WildWeather ? Random.Range(30f, 120f) : world.RegionAt(0f) == Region.GoldCoast ? Random.Range(2500f, 3500f) : Random.Range(1100f, 1900f));
            }

            // fog / dust strength for the renderer
            float fogT = weather == Wx.Fog ? 1f : weather == Wx.Storm ? (DailyRule(Daily.Rule.WildWeather) ? 0.6f : 0.35f) : 0f;
            float dustT = weather == Wx.Sandstorm ? 1f : 0f;
            Visuals.I.fogK = Mathf.MoveTowards(Visuals.I.fogK, fogT, dt * 0.35f);
            Visuals.I.dustK = Mathf.MoveTowards(Visuals.I.dustK, dustT, dt * 0.35f);
            Visuals.I.denseK = Mathf.MoveTowards(Visuals.I.denseK, weather == Wx.Fog ? 1f : 0f, dt * 0.35f);   // thick fog: about 10 m clear

            // black ice patches in random lanes
            if (weather == Wx.Ice && dist > nextIce && dist + SpawnZ < wxEnd)
            {
                int l = Random.Range(0, World.Lanes);
                if (l != LaneBlockedAt(SpawnZ))
                {
                    var ice = SpawnStatic(EventArt.Ice(), new Vector3(World.LaneX(l), 0, SpawnZ), true, new Vector2(7f, 1.4f));
                    ice.ice = true;
                }
                nextIce = dist + Random.Range(45f, 95f);
            }
            if (iceT > 0f) iceT -= dt;

            // lightning
            if (weather == Wx.Storm)
            {
                lightningT -= dt;
                if (lightningT <= 0f && tunnelK < 0.1f) // no lightning inside tunnels
                {
                    // near strikes: a bright flash and the crack right away; far ones: a dim flicker, the rumble seconds later
                    thunderDist = Random.value;
                    flash = Mathf.Lerp(0.6f, 0.22f, thunderDist);
                    lightningT = Random.Range(6f, 12f);
                    thunderT = 0.12f + thunderDist * thunderDist * 2.6f;
                }
            }
            if (thunderT > 0f) { thunderT -= dt; if (thunderT <= 0f) Sfx.I.Thunder(Mathf.Clamp01(thunderDist + tunnelK * 0.5f)); }
            Sfx.I.Storm(weather == Wx.Storm && screen == Screen2.Run ? 1f - tunnelK : 0f, dt);
            flash = Mathf.MoveTowards(flash, 0f, dt * 3f);
            Visuals.I.flash = flash;
        }

        /// <summary>Called by UpdateCars for decor objects: black ice under the player makes the car slide.</summary>
        void CheckIce(Car c)
        {
            if (!c.ice) return;
            float z = c.t.position.z;
            if (Mathf.Abs(z) < c.half.x && Mathf.Abs(c.t.position.x - px) < 1.4f)
            {
                if (iceT <= 0f) Sfx.I.Play("whoosh", 0.5f, 1.6f);
                iceT = 1.3f;
                if (!iceWarned) { iceWarned = true; Popup(player.transform.position + Vector3.up * 2.5f, "ICE!", Pal.H("B3E5FC")); }
            }
        }
    }
}
