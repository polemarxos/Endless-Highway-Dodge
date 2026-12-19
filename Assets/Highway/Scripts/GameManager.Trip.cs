using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// The road trip in play (0.8): reach the next place in one run to unlock it, the trip back, prestige rewards,
    /// the souvenir shelf.
    /// </summary>
    public partial class GameManager
    {
        Route runRoute;
        bool tripRun;          // a normal run: it can move you along the road trip
        int lastRouteIndex;
        Route shotRoute;       // screenshots: drive a chosen route

        /// <summary>Picks the route for a run and where it starts.</summary>
        void SetupRoute(Ghost race, bool test)
        {
            int sm = 0;
            Route rt;
            if (shotRoute != null) { rt = shotRoute; sm = Mathf.Max(0, shotStartM); }
            else if (daily) { rt = Trip.From(Daily.Place, 0); sm = 300; }
            else if (race != null) rt = Route.FromCode(race.route);
            else rt = Trip.Mine;
            runRoute = rt; runStartM = sm;
            tripRun = !test && race == null && !daily && shotRoute == null;
            lastRouteIndex = rt.IndexAt(sm);
            Festival.SetWorld(false);
            world.ResetRoad(runSeed, rt, sm);
        }

        /// <summary>Called when the car crosses into a new place.</summary>
        void OnPlaceReached(Region rg)
        {
            // use the same metre the road itself uses for this piece: the car is in a piece from 20 m before its
            // start metre, so judging by runStartM + dist missed the crossing and left you stuck in the same place
            int idx = Mathf.Max(runRoute.IndexAt(runStartM + world.IndexAt(0f) * World.ChunkLen), runRoute.IndexAt(runStartM + dist));
            bool forward = idx > lastRouteIndex;
            lastRouteIndex = idx;
            if (!tripRun || !forward || crashed)
            {
                ShowEvent("WELCOME TO " + Regions.Name(rg).ToUpper(), 3.5f);
                return;
            }
            string pay = Trip.Advance(out bool done);
            Stats.Max("trip", 1);
            Sfx.I.Play("mission");
            if (done)
            {
                ShowEvent("ROAD TRIP COMPLETE!  " + pay, 5f);
                PrestigeRewards();
            }
            else ShowEvent("WELCOME TO " + Regions.Name(rg).ToUpper() + "!  " + pay, 4.5f);
            Achievements.Check("trip");
        }

        /// <summary>One more finished trip: the rewards for each prestige lap.</summary>
        void PrestigeRewards()
        {
            int laps = Trip.Laps;
            var got = new List<string>();
            if (!Save.Owned(Cars.LegendCar)) { Save.Own(Cars.LegendCar); got.Add("the Legend car"); }
            if (laps >= 1 && Prefs.GetInt("prest_plate", 0) == 0) { Prefs.SetInt("prest_plate", 1); got.Add("a gold number plate"); }
            if (laps >= 2 && !Save.PaintOwned(Cars.FirstPrestigePaint)) { Save.OwnPaint(Cars.FirstPrestigePaint); got.Add("Prestige Gold paint"); }
            if (laps >= 3 && Prefs.GetInt("prest_trail", 0) == 0) { Prefs.SetInt("prest_trail", 1); got.Add("light trails"); }
            if (laps >= 4 && !Save.PaintOwned(Cars.FirstPrestigePaint + 1)) { Save.OwnPaint(Cars.FirstPrestigePaint + 1); got.Add("Midnight paint"); }
            Save.Coins += 2000 * laps;
            Prefs.Save();
            Toast("Prestige " + laps + "!  +" + (2000 * laps) + " coins");
            foreach (var g in got) Toast("Unlocked " + g + "!");
            Toast(Trip.Dir == 1 ? "Now drive the trip back home!" : "Off on the trip again!");
            PublishLb();
        }

        /// <summary>Leg progress in this run (for the map's "best try").</summary>
        float LegProgress
        {
            get
            {
                if (runRoute == null) return 0f;
                float at = runStartM + dist;
                return at - runRoute.Start[Mathf.Clamp(lastRouteIndex, 0, runRoute.Start.Length - 1)];   // the leg you are on
            }
        }

        // ---------- prestige looks on the player's car ----------

        GameObject platePanel, trail, topper;
        int trailCar;

        /// <summary>Plate panel, light trail and roof topper (prestige and seasonal looks).</summary>
        void PrestigeLooks(int car, int body, CarArt.Spec spec)
        {
            // number plate: a seasonal plate, else the prestige gold plate, else the car's own
            int ps = Cosmetics.PlateStyle;   // -1 = trying the gold plate on
            bool gold = TryOn.IsGlobal("plate_style") ? ps == -1 : ps <= 0 && Prefs.GetInt("prest_plate", 0) == 1 && Prefs.GetInt("use_gold_plate", 1) == 1;
            bool seasonal = Cosmetics.Plate(out Color bg, out Color txt, out Color frame);
            if (platePanel == null)
            {
                platePanel = new GameObject("PlatePanel");
                platePanel.transform.SetParent(player.transform, false);
                platePanel.layer = PlayerLayer;
                platePanel.AddComponent<MeshFilter>();
                platePanel.AddComponent<MeshRenderer>().sharedMaterial = player.GetComponent<MeshRenderer>().sharedMaterial;
            }
            platePanel.SetActive(gold || seasonal);
            if (gold || seasonal)
            {
                var mb = new MB();
                if (seasonal)
                {
                    mb.Mat(0.5f);
                    Kit.Box(mb, Matrix4x4.identity, new Vector3(0.58f, 0.17f, 0.01f), frame);
                    Kit.Box(mb, Matrix4x4.Translate(new Vector3(0, 0, -0.004f)), new Vector3(0.53f, 0.13f, 0.01f), bg);
                }
                else
                {
                    mb.Mat(0.85f, 1f);
                    Kit.Box(mb, Matrix4x4.identity, new Vector3(0.56f, 0.15f, 0.012f), Pal.H("D4AF37"));
                }
                platePanel.GetComponent<MeshFilter>().sharedMesh = mb.Build("platepanel");
            }
            platePanel.transform.localPosition = new Vector3(0, spec.clear + 0.3f, -spec.L * 0.5f - 0.016f);
            plate.color = seasonal ? txt : new Color(0.08f, 0.08f, 0.1f);

            // light trail: a seasonal colour, or the prestige trail in the underglow colour
            int tv = Looks.Get(car, "trail");
            bool tr = TrailOn(car);
            if (trail == null)
            {
                trail = new GameObject("Trail");
                trail.transform.SetParent(player.transform, false);
                trail.layer = PlayerLayer;
                trail.AddComponent<MeshFilter>();
                var mr = trail.AddComponent<MeshRenderer>();
                mr.sharedMaterial = World.GlowMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            trailCar = car;
            trail.SetActive(tr && TrailVisibleHere);
            if (tr)
            {
                // two light ribbons streaming from the tail lights, fading away behind the car
                var hs = CarArt.HalfSize(body);
                float hw = hs.y - 0.3f, back = -hs.x - 0.1f, y = CarArt.TailY(body);
                Color c = tv > 0 ? Cosmetics.TrailColor(tv) : Looks.Glow(car).a > 0f ? Looks.Glow(car) : Pal.H("FF3355");
                Color c0 = new Color(c.r, c.g, c.b, 0.55f), c1 = new Color(c.r, c.g, c.b, 0f);
                var mb = new MB();
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a0 = new Vector3(s * hw - 0.07f, y, back), a1 = new Vector3(s * hw + 0.07f, y, back);
                    Vector3 b0 = new Vector3(s * hw - 0.02f, y - 0.05f, back - 5.5f), b1 = new Vector3(s * hw + 0.02f, y - 0.05f, back - 5.5f);
                    mb.TriC(a0, a1, b1, c0, c0, c1); mb.TriC(a0, b1, b0, c0, c1, c1);
                    Vector3 v0 = new Vector3(s * hw, y - 0.06f, back), v1 = new Vector3(s * hw, y + 0.06f, back);
                    Vector3 w0 = new Vector3(s * hw, y - 0.07f, back - 5.5f), w1 = new Vector3(s * hw, y - 0.03f, back - 5.5f);
                    mb.TriC(v0, v1, w1, c0, c0, c1); mb.TriC(v0, w1, w0, c0, c1, c1);
                }
                trail.GetComponent<MeshFilter>().sharedMesh = mb.Build("trail");
            }

            // roof topper
            int tp = Looks.Get(car, "topper");
            if (topper == null)
            {
                topper = new GameObject("Topper");
                topper.transform.SetParent(player.transform, false);
                topper.layer = PlayerLayer;
                topper.AddComponent<MeshFilter>();
                topper.AddComponent<MeshRenderer>().sharedMaterial = player.GetComponent<MeshRenderer>().sharedMaterial;
            }
            topper.SetActive(tp > 0);
            if (tp > 0)
            {
                var mb = new MB();
                Cosmetics.BuildTopper(mb, tp);
                topper.GetComponent<MeshFilter>().sharedMesh = mb.Build("topper");
                // toppers face backwards toward the chase camera: hearts and faces are built facing -z
                topper.transform.localPosition = CarArt.TopperAnchor(body);
                topper.transform.localScale = Vector3.one * Mathf.Clamp(spec.W / 1.8f, 0.85f, 1.15f) * 0.75f;
            }
        }

        bool TrailOn(int car) => TryOn.Is(car, "trail") ? TryOn.Value != 0 : Looks.Get(car, "trail") > 0 || (Prefs.GetInt("prest_trail", 0) == 1 && Prefs.GetInt("use_trail", 1) == 1);
        bool TrailVisibleHere => screen == Screen2.Run || screen == Screen2.Garage;

        /// <summary>The trail shows while driving and in the garage.</summary>
        void TrailTick() { if (trail != null) { bool v = TrailOn(trailCar) && TrailVisibleHere; if (trail.activeSelf != v) trail.SetActive(v); } }

        void PrestigeToggle(ref float y, float x, float w, string label, string earned, string use, string how, int car)
        {
            var r = new Rect(x, y, w, 72);
            Panel(r, 18);
            bool got = Prefs.GetInt(earned, 0) == 1;
            Txt(new Rect(r.x + 22, r.y, r.width - 220, 72), label, 24, got ? Color.white : Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
            if (!got) Txt(new Rect(r.xMax - 330, r.y, 310, 72), how.ToUpper(), 17, Muted, TextAnchor.MiddleRight, F.Semi, 0f);
            else
            {
                bool on = Prefs.GetInt(use, 1) == 1;
                if (Btn(new Rect(r.xMax - 150, r.y + 10, 136, 52), on ? "ON" : "OFF", on ? Primary : new Color(1, 1, 1, 0.12f), null, 22, true, 14))
                { Prefs.SetInt(use, on ? 0 : 1); Prefs.Save(); RefreshPlayerCar(car); }
            }
            y += 84;
        }

        // ---------- souvenir shelf ----------

        static readonly string[] SouvenirIcons = { "house", "float", "mill", "anchor", "cactus", "globe", "bolt", "shell", "sign" };
        static readonly Color[] SouvenirCols = { Pal.H("E57373"), Pal.H("4FC3F7"), Pal.H("D4B54A"), Pal.H("90A4AE"), Pal.H("66BB6A"), Pal.H("B3E5FC"), Pal.H("FF4FD8"), Pal.H("FFCC80"), Pal.H("B39DDB") };

        void ShelfUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.05f, 0.05f, 0.07f, 0.94f));
            Header("SOUVENIRS", () => screen = Screen2.Map);
            float y = TopInset + 130;
            Txt(new Rect(30, y, VW - 60, 40), Trip.SouvenirCount + " / " + Regions.Count + " COLLECTED  ·  ONE FROM EVERY PLACE ON THE ROAD TRIP", 21, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
            y += 56;
            float cellW = (VW - 48 - 24) / 3f, cellH = 300f;
            for (int i = 0; i < Regions.Count; i++)
            {
                int row = i / 3, col = i % 3;
                var c = new Rect(24 + col * (cellW + 12), y + row * (cellH + 40), cellW, cellH);
                // a wooden shelf under each row
                if (col == 0)
                {
                    RR(new Rect(16, c.yMax - 22, VW - 32, 30), Pal.H("6D4C2F"), 8);
                    RR(new Rect(16, c.yMax - 22, VW - 32, 8), Pal.H("8D6A45"), 4);
                }
                bool got = Trip.Souvenir(i);
                var disc = new Rect(c.center.x - 80, c.y + 20, 160, 160);
                RR(disc, got ? new Color(SouvenirCols[i].r, SouvenirCols[i].g, SouvenirCols[i].b, 0.22f) : new Color(1, 1, 1, 0.05f), 80);
                Icon(new Rect(disc.x + 30, disc.y + 30, 100, 100), got ? SouvenirIcons[i] : "lock", got ? SouvenirCols[i] : new Color(1, 1, 1, 0.25f));
                Txt(new Rect(c.x, c.y + 186, c.width, 34), got ? Trip.SouvenirNames[i].ToUpper() : "???", 21, got ? Color.white : Muted, TextAnchor.MiddleCenter, F.Bold, 0.3f);
                Txt(new Rect(c.x, c.y + 218, c.width, 30), Regions.Name((Region)i), 18, Muted, TextAnchor.MiddleCenter, F.Semi, 0f);
            }
        }
    }
}
