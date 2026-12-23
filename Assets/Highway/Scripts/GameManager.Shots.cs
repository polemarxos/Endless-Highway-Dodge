using System.Collections;
using System.IO;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// Store screenshots, taken automatically by the build server: the desktop build is started with
    /// "-shots &lt;folder&gt;", drives itself for a while and saves the title, a run, the garage, the
    /// driver's view and the road trip map as JPGs, then quits. Nothing is posted online in this mode.
    /// </summary>
    public partial class GameManager
    {
        bool shots;

        static string ShotsDir()
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-shots") return a[i + 1];
            return null;
        }

        void Start()
        {
            // items earned on the event track (also catches up older saves)
            var got = Cosmetics.Sync(Festival.Current);
            if (got.Count > 0) Toast(Festival.Name(Festival.Current) + " track: " + got.Count + " items unlocked!");
            // the title screen shows where you are on the road trip
            Festival.SetWorld(true);
            world.ResetRoad(Random.Range(1, 100000), Trip.Mine);
            Visuals.I.SnapRegion(world.RegionAt(0f));
            if (VideoStart()) return;   // "-video <folder>": trailer footage (GameManager.Video.cs)
            string dir = ShotsDir();
            if (dir == null) { StartCoroutine(UpdateCheck()); return; }
            shots = true;
            StartCoroutine(ShotsRun(dir));
        }

        IEnumerator Capture(string dir, string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            tex.Apply();
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name), tex.EncodeToJPG(88));
            Destroy(tex);
            Debug.Log("[Highway] Screenshot " + name + " " + Screen.width + "x" + Screen.height);
        }

        IEnumerator Frames(int n, bool drive = false)
        {
            for (int i = 0; i < n; i++)
            {
                dailyDay = 0;
                if (drive && screen == Screen2.Run) { fuel = tank; Autopilot(); }
                yield return null;
            }
        }

        /// <summary>Keeps to a lane with no car close ahead.</summary>
        void Autopilot()
        {
            float Danger(int lane)
            {
                float x = World.LaneX(lane), near = 999f;
                foreach (var c in cars)
                {
                    if (c.decor || c.flying) continue;
                    var p = c.t.position;
                    if (Mathf.Abs(p.x - x) > 2.4f || p.z < -7f) continue;
                    near = Mathf.Min(near, p.z);
                }
                return near;
            }
            if (Danger(targetLane) > 60f) return;
            int best = targetLane; float bd = Danger(targetLane);
            for (int d = -1; d <= 1; d += 2)
            {
                int l = targetLane + d;
                if (l < 3 || l > 5) continue;
                float v = Danger(l);
                if (v > bd + 4f) { best = l; bd = v; }
            }
            if (best != targetLane) Steer(best > targetLane ? 1 : -1);
        }

        /// <summary>Waits (up to 15 s) for a tidy moment: the car settled in its lane, nothing beside it, nothing flying.</summary>
        IEnumerator CleanFrame()
        {
            for (int f = 0; f < 300; f++)
            {
                bool ok = Mathf.Abs(px - World.LaneX(targetLane)) < 0.06f && !crashed;
                bool ahead = false;
                foreach (var c in cars)
                {
                    if (c.decor) continue;
                    var p = c.t.position;
                    if (c.flying && p.z < 60f) ok = false;
                    if (Mathf.Abs(p.x - px) < 3.4f && p.z > -10f && p.z < 16f) ok = false;
                    if (p.z > 20f && p.z < 90f) ahead = true;
                }
                if (ok && ahead) yield break;
                dailyDay = 0; fuel = tank; Autopilot();
                yield return null;
            }
        }

        IEnumerator ShotsRun(string dir)
        {
            Time.captureFramerate = 20; // fixed steps, however slow the software renderer is
            // a showroom profile: the Viper with racing stripes
            Save.Own(3); Save.Car = 3;
            Looks.Set(3, "livery", 1);
            Save.Coins = Mathf.Max(Save.Coins, 4250);
            Save.Tutorial = true;
            Save.CamMode = 0;
            Festival.Force = Fest.None;   // store pictures without seasonal decorations
            // a profile partway along the road trip, with a few souvenirs
            Prefs.SetInt("trip_v2", 1); Prefs.SetInt("trip_pos", 3); Prefs.SetInt("trip_dir", 0);
            for (int i = 0; i <= 3; i++) { Prefs.SetInt("souv_" + i, 1); Prefs.SetInt("trip_" + i, 1); }
            Festival.SetWorld(true);
            world.ResetRoad(Random.Range(1, 100000), Trip.Mine);
            RefreshPlayerCar(Save.Car);

            yield return Frames(100);
            yield return Capture(dir, "1.jpg");                 // title

            StartRun();
            yield return Frames(360, true);
            yield return CleanFrame();
            yield return Capture(dir, "2.jpg");                 // driving
            combo = 6; comboT = 4f; missTxt = "CLOSE! x6  +3"; missT = 1.2f;   // the near-miss tag
            yield return Frames(2, true);
            yield return Capture(dir, "combo.jpg");
            shotMirror = true;   // the rear-view mirror's new place
            yield return Frames(20, true);
            yield return Capture(dir, "mirror.jpg");
            shotMirror = false;
            combo = 0; missT = 0f;
            Save.CamMode = 1;
            yield return Frames(60, true);
            yield return CleanFrame();
            yield return Capture(dir, "4.jpg");                 // driver's view
            Save.CamMode = 0;

            GoTitle();
            screen = Screen2.Garage; garageTab = 1; previewCar = Save.Car;
            RefreshPlayerCar(Save.Car);
            yield return Frames(60);
            yield return Capture(dir, "3.jpg");                 // garage showroom
            screen = Screen2.Map; mapCentre = true;
            yield return Frames(30);
            yield return Capture(dir, "5.jpg");                 // road trip map

            // a tunnel seen from outside: start a little before a border between two places
            shotRoute = Trip.From(1, 0); shotStartM = (int)shotRoute.Start[1] - 330;
            StartRun();
            for (int f = 0; f < 900 && world.TunnelK(70f) < 0.5f; f++) { fuel = tank; dailyDay = 0; Autopilot(); yield return null; }
            yield return Frames(4, true);
            yield return Capture(dir, "tunnel.jpg");
            GoTitle();

            // every place on the road trip
            for (int rg = 0; rg < Regions.Count; rg++)
            {
                shotRoute = Trip.From(rg, 0); shotStartM = 400;
                StartRun();
                yield return Frames(150, true);
                yield return CleanFrame();
                yield return Capture(dir, "place" + rg + ".jpg");
                GoTitle();
            }
            shotStartM = -1; shotRoute = null;

            // the souvenir shelf and the Legend car
            screen = Screen2.Shelf;
            yield return Frames(20);
            yield return Capture(dir, "shelf.jpg");
            screen = Screen2.Garage; garageTab = 1; previewCar = Cars.LegendCar;
            RefreshPlayerCar(Cars.LegendCar);
            yield return Frames(40);
            yield return Capture(dir, "legend.jpg");
            Prefs.SetInt("mast_3", 23500);   // the Viper partway to LV 6
            levelCard = 3;
            yield return Frames(10);
            yield return Capture(dir, "levels.jpg");
            levelCard = -1;
            previewCar = -1; RefreshPlayerCar(Save.Car); screen = Screen2.Title;

            // every seasonal event, each in a fitting place
            Region[] at = { Region.HomeTown, Region.FrostPeak, Region.HomeTown, Region.Lakeside, Region.OldMill, Region.HarbourCity, Region.GoldCoast };
            for (int f = 1; f <= 6; f++)
            {
                Festival.Force = (Fest)f;
                shotRoute = Trip.From((int)at[f], 0); shotStartM = 400;
                StartRun();
                yield return Frames(150, true);
                yield return CleanFrame();
                yield return Capture(dir, "fest" + f + ".jpg");
                GoTitle();
            }
            yield return Frames(20);
            yield return Capture(dir, "festtitle.jpg");          // the event banner on the title screen
            shotStartM = -1; shotRoute = null;

            // 0.8.1: the Christmas track partway done, and a car wearing seasonal items
            Festival.Force = Fest.Christmas;
            Festival.SetDriven(Fest.Christmas, 31400);
            for (int s = 0; s < 15; s++) Prefs.SetInt("evi_1_" + s, 1);
            Cosmetics.Invalidate();
            screen = Screen2.Event; eventTab = 0; eventBack = Screen2.Title;
            yield return Frames(20);
            yield return Capture(dir, "event.jpg");
            int c0 = Save.Car;
            foreach (int slot in new[] { 2, 3, 4, 5, 8 }) { var it = Cosmetics.Get(Fest.Christmas, slot); if (!Cosmetics.Equipped(c0, it)) Cosmetics.Toggle(c0, it); }
            Save.SetPaint(c0, Cosmetics.PaintIndex(0, 1));
            screen = Screen2.Garage; garageTab = 2; previewCar = c0;
            RefreshPlayerCar(c0);
            yield return Frames(40);
            yield return Capture(dir, "seasonal_car.jpg");
            // 0.8.2: the five LOOKS sections and trying something on
            for (int t = 0; t < 5; t++)
            {
                looksTab = t;
                yield return Frames(6);
                yield return Capture(dir, "looks" + t + ".jpg");
            }
            looksTab = 1;
            Try(c0, "rim", 2, "Turbine rims", "", Looks.RimPrice[2], null);
            yield return Frames(10);
            yield return Capture(dir, "tryon.jpg");
            ClearTry();
            looksTab = 2;
            Try(c0, "topper", Cosmetics.TopperValue(Fest.Halloween, 1), "Witch Hat", "Earn it on the Halloween event track: drive 20 km during the event.", 0, null);
            yield return Frames(10);
            yield return Capture(dir, "tryon2.jpg");
            ClearTry();
            screen = Screen2.Title; previewCar = -1;
            StartRun();
            yield return Frames(150, true);
            yield return CleanFrame();
            yield return Capture(dir, "seasonal_drive.jpg");
            GoTitle();
            screen = Screen2.Ranks;
            yield return Frames(20);
            yield return Capture(dir, "ranks.jpg");
            // a title theme from another event (Halloween) while Christmas is on
            screen = Screen2.Title; Festival.Force = null; Cosmetics.Theme = (int)Fest.Halloween;
            GoTitle();
            yield return Frames(40);
            yield return Capture(dir, "theme.jpg");
            Cosmetics.Theme = 0; Festival.Force = Fest.None;
            // weather: thick fog and a sandstorm, driving
            foreach (var w in new[] { Wx.Fog, Wx.Sandstorm })
            {
                shotWeather = w;
                shotRoute = Trip.From(w == Wx.Sandstorm ? (int)Region.RedCanyon : (int)Region.Lakeside, 0); shotStartM = 400;
                StartRun();
                yield return Frames(150, true);
                yield return CleanFrame();
                yield return Capture(dir, w == Wx.Fog ? "fog.jpg" : "dust.jpg");
                GoTitle();
            }
            shotWeather = Wx.None; shotRoute = null; shotStartM = -1;
            screen = Screen2.Settings;   // settings with the engine volume row
            yield return Frames(10);
            yield return Capture(dir, "settings.jpg");
            // cloud save: create an account, then the signed-in card
            screen = Screen2.Cloud; acctTab = 1; acctName = "RoadKing"; acctPass = acctPass2 = "secret12";
            yield return Frames(10);
            yield return Capture(dir, "acct_create.jpg");
            acctTab = 2; acctPass = "secret12"; acctLook = AcctLook.WrongPassword;
            yield return Frames(10);
            yield return Capture(dir, "acct_signin.jpg");
            acctLook = AcctLook.Idle; acctFound = Prefs.Export(); acctLook = AcctLook.Found;
            yield return Frames(10);
            yield return Capture(dir, "acct_found.jpg");
            acctLook = AcctLook.Idle; acctFound = null;
            CloudAcct.SignIn("RoadKing", CloudAcct.Derive("RoadKing", "secret12"));
            yield return Frames(10);
            yield return Capture(dir, "acct_in.jpg");
            CloudAcct.SignOut(); acctPass = acctPass2 = "";
            // the auto-update bar on the title screen
            GoTitle(); upd = Upd.Ready; updName = "0.9.0";
            yield return Frames(20);
            yield return Capture(dir, "update.jpg");
            upd = Upd.None;

            Debug.Log("[Highway] Screenshots done");
            Application.Quit();
        }
    }
}
