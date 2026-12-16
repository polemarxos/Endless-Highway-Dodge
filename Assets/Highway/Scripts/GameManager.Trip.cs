using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// The road trip in play (0.8): reach the next place in one run to unlock it, the trip back, prestige rewards,
    /// the souvenir shelf and the weekly route.
    /// </summary>
    public partial class GameManager
    {
        Route runRoute;
        bool tripRun;          // a normal run: it can move you along the road trip
        public bool weekly;    // this week's route
        int lastRouteIndex;
        Route shotRoute;       // screenshots: drive a chosen route

        /// <summary>Picks the route for a run and where it starts.</summary>
        void SetupRoute(Ghost race, bool test)
        {
            int sm = 0;
            Route rt;
            if (shotRoute != null) { rt = shotRoute; sm = Mathf.Max(0, shotStartM); }
            else if (daily) { rt = Trip.From(Daily.Place, 0); sm = 300; }
            else if (weekly) rt = Trip.Weekly();
            else if (race != null) rt = Route.FromCode(race.route);
            else rt = Trip.Mine;
            runRoute = rt; runStartM = sm;
            tripRun = !test && race == null && !daily && !weekly && shotRoute == null;
            lastRouteIndex = rt.IndexAt(sm);
            world.ResetRoad(runSeed, rt, sm);
        }

        /// <summary>Called when the car crosses into a new place.</summary>
        void OnPlaceReached(Region rg)
        {
            int idx = runRoute.IndexAt(runStartM + dist);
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
                return at - runRoute.Start[runRoute.IndexAt(at)];
            }
        }

        // ---------- prestige looks on the player's car ----------

        GameObject goldPlate, trail;

        void PrestigeLooks(int car, int body, CarArt.Spec spec)
        {
            bool gold = Prefs.GetInt("prest_plate", 0) == 1 && Prefs.GetInt("use_gold_plate", 1) == 1;
            if (goldPlate == null)
            {
                goldPlate = new GameObject("GoldPlate");
                goldPlate.transform.SetParent(player.transform, false);
                goldPlate.layer = PlayerLayer;
                var mb = new MB();
                mb.Mat(0.85f, 1f);
                Kit.Box(mb, Matrix4x4.identity, new Vector3(0.56f, 0.15f, 0.012f), Pal.H("D4AF37"));
                goldPlate.AddComponent<MeshFilter>().sharedMesh = mb.Build("goldplate");
                goldPlate.AddComponent<MeshRenderer>().sharedMaterial = player.GetComponent<MeshRenderer>().sharedMaterial;
            }
            goldPlate.SetActive(gold);
            goldPlate.transform.localPosition = new Vector3(0, spec.clear + 0.3f, -spec.L * 0.5f - 0.018f);

            bool tr = Prefs.GetInt("prest_trail", 0) == 1 && Prefs.GetInt("use_trail", 1) == 1;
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
            trail.SetActive(tr);
            if (tr)
            {
                // two light ribbons streaming from the tail lights, fading away behind the car
                var hs = CarArt.HalfSize(body);
                float hw = hs.y - 0.3f, back = -hs.x - 0.1f, y = CarArt.TailY(body);
                Color c = Looks.Glow(car).a > 0f ? Looks.Glow(car) : Pal.H("FF3355");
                Color c0 = new Color(c.r, c.g, c.b, 0.55f), c1 = new Color(c.r, c.g, c.b, 0f);
                var mb = new MB();
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a0 = new Vector3(s * hw - 0.07f, y, back), a1 = new Vector3(s * hw + 0.07f, y, back);
                    Vector3 b0 = new Vector3(s * hw - 0.02f, y - 0.05f, back - 9f), b1 = new Vector3(s * hw + 0.02f, y - 0.05f, back - 9f);
                    mb.TriC(a0, a1, b1, c0, c0, c1); mb.TriC(a0, b1, b0, c0, c1, c1);
                    Vector3 v0 = new Vector3(s * hw, y - 0.06f, back), v1 = new Vector3(s * hw, y + 0.06f, back);
                    Vector3 w0 = new Vector3(s * hw, y - 0.07f, back - 9f), w1 = new Vector3(s * hw, y - 0.03f, back - 9f);
                    mb.TriC(v0, v1, w1, c0, c0, c1); mb.TriC(v0, w1, w0, c0, c1, c1);
                }
                trail.GetComponent<MeshFilter>().sharedMesh = mb.Build("trail");
            }
        }

        /// <summary>The trail only shows while driving.</summary>
        void TrailTick() { if (trail != null && trail.activeSelf != (screen == Screen2.Run && Prefs.GetInt("prest_trail", 0) == 1 && Prefs.GetInt("use_trail", 1) == 1)) trail.SetActive(!trail.activeSelf); }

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

        /// <summary>The seasonal event banner on the title screen.</summary>
        void FestivalPill(Rect r)
        {
            var f = Festival.Current;
            if (f == Fest.None) return;
            Color c = Festival.ColorOf(f);
            RR(r, new Color(c.r * 0.35f, c.g * 0.35f, c.b * 0.35f, 0.92f), r.height * 0.5f);
            RRLine(r, c, r.height * 0.5f, 2f);
            Icon(new Rect(r.x + 14, r.y + 9, r.height - 18, r.height - 18), Festival.IconOf(f), c);
            int got = Mathf.Min(Festival.Driven(f), Festival.RewardMetres);
            string t = Festival.Name(f).ToUpper() + " EVENT  ·  " + (Save.PaintOwned(Festival.Paint(f)) ? "PAINT EARNED" : "DRIVE 10 KM FOR ITS PAINT: " + (got / 1000f).ToString("0.0") + " / 10");
            Txt(new Rect(r.x + r.height + 6, r.y, r.width - r.height - 20, r.height), t, 19, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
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

        // ---------- weekly route ----------

        public void StartWeekly() => StartRun(false, null, false, true);

        string WeeklyRouteText
        {
            get
            {
                var r = Trip.Weekly();
                var names = new List<string>();
                foreach (var p in r.Places) names.Add(Regions.Name(p));
                return string.Join(" > ", names);
            }
        }
    }
}
