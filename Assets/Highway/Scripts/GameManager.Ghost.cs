using System;
using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// Ghost races. Every run is recorded (distance and lane position, 5 times a second). Your best run
    /// becomes your ghost: kept on the phone and posted on the Agora server as a retained message
    /// (bg/highway/ghost/&lt;id&gt;), so anyone can race it. A ghost race uses the ghost's road seed, so the
    /// road and traffic start out the same, and shows the ghost as a see-through car.
    /// </summary>
    public partial class GameManager
    {
        const string NetHost = "boardgamesagk.duckdns.org";
        const int NetPort = 1884;
        const string GhostTopic = "bg/highway/ghost2/"; // ghost2: six-lane road (0.6); older ghosts drove three lanes
        const float GhostStep = 0.2f;

        public class Ghost
        {
            public string id, name;
            public int dist, seed, car, paint, startM, prestige;
            public string route;
            public List<Vector2> samples = new List<Vector2>(); // (distance, x) every GhostStep seconds
            public bool mine;
            public string dayKey; // daily-challenge ghosts: the day they were driven

            public string ToJson()
            {
                var bytes = new byte[samples.Count * 6];
                for (int i = 0; i < samples.Count; i++)
                {
                    int d = Mathf.Clamp(Mathf.RoundToInt(samples[i].x * 4f), 0, int.MaxValue); // quarter metres
                    short x = (short)Mathf.RoundToInt(samples[i].y * 100f);
                    bytes[i * 6] = (byte)d; bytes[i * 6 + 1] = (byte)(d >> 8); bytes[i * 6 + 2] = (byte)(d >> 16); bytes[i * 6 + 3] = (byte)(d >> 24);
                    bytes[i * 6 + 4] = (byte)x; bytes[i * 6 + 5] = (byte)(x >> 8);
                }
                return "{\"n\":\"" + Esc(name) + "\",\"d\":" + dist + ",\"s\":" + seed + ",\"c\":" + car + ",\"p\":" + paint + ",\"v\":1,\"pr\":" + prestige + ",\"rc\":\"" + Esc(route) + "\",\"k\":\"" + Esc(dayKey) + "\",\"g\":\"" + Convert.ToBase64String(bytes) + "\"}";
            }

            static string Esc(string s) => (s ?? "").Replace("\\", "").Replace("\"", "'");

            public static Ghost FromJson(string id, string j)
            {
                try
                {
                    var g = new Ghost { id = id, name = Str(j, "n"), dist = Int(j, "d"), seed = Int(j, "s"), car = Int(j, "c"), paint = Int(j, "p"), dayKey = Str(j, "k"), route = Str(j, "rc"), prestige = Int(j, "pr") };
                    var b = Convert.FromBase64String(Str(j, "g"));
                    for (int i = 0; i + 5 < b.Length; i += 6)
                    {
                        int d = b[i] | (b[i + 1] << 8) | (b[i + 2] << 16) | (b[i + 3] << 24);
                        short x = (short)(b[i + 4] | (b[i + 5] << 8));
                        g.samples.Add(new Vector2(d / 4f, x / 100f));
                    }
                    if (g.samples.Count < 5 || g.car < 0 || g.car >= Cars.All.Length) return null;
                    return g;
                }
                catch { return null; }
            }

            static string Str(string j, string k)
            {
                int i = j.IndexOf("\"" + k + "\":\"", StringComparison.Ordinal);
                if (i < 0) return "";
                i += k.Length + 4;
                int e = j.IndexOf('"', i);
                return e < 0 ? "" : j.Substring(i, e - i);
            }

            static int Int(string j, string k)
            {
                int i = j.IndexOf("\"" + k + "\":", StringComparison.Ordinal);
                if (i < 0) return 0;
                i += k.Length + 3;
                int e = i;
                while (e < j.Length && (char.IsDigit(j[e]) || j[e] == '-')) e++;
                int.TryParse(j.Substring(i, e - i), out int v);
                return v;
            }
        }

        Mqtt mq;
        public readonly Dictionary<string, Ghost> ghosts = new Dictionary<string, Ghost>();
        bool ghostSub;
        string pendingPublish;

        // recording and racing
        readonly List<Vector2> rec = new List<Vector2>();
        float recT, runTime;
        int runSeed;
        public Ghost raceGhost;
        GameObject ghostCar;
        bool ghostBeaten;

        public string NetStatus => mq == null ? "Offline" : mq.state == Mqtt.St.Connecting ? "Connecting..." : mq.state == Mqtt.St.Failed ? "Can't reach the Agora server" : ghosts.Count + " ghosts online";

        public void EnsureNet()
        {
            if (shots) return; // store screenshots: stay offline
            if (mq != null && (mq.state == Mqtt.St.Connected || mq.state == Mqtt.St.Connecting)) return;
            mq?.Close();
            mq = new Mqtt();
            ghostSub = false; lbSub = false; dghostSub = false; lbSubT = 0f;
            mq.Connect(NetHost, NetPort, "hwd-" + Save.DriverId + "-" + UnityEngine.Random.Range(0, 9999), null);
        }

        void NetTick()
        {
            if (mq == null) return;
            mq.Tick();
            if (mq.Connected)
            {
                if (!ghostSub) { mq.Subscribe(GhostTopic + "+"); ghostSub = true; }
                if (pendingPublish != null) { mq.Publish(GhostTopic + Save.DriverId, pendingPublish, true); pendingPublish = null; }
                LbTick();
                DailyNetTick();
            }
            int n = 0;
            while (n++ < 40 && mq.TryGet(out var topic, out var text))
            {
                if (CloudMessage(topic, text)) continue;
                if (LbMessage(topic, text)) continue;
                if (DailyGhostMessage(topic, text)) continue;
                if (!topic.StartsWith(GhostTopic)) continue;
                string id = topic.Substring(GhostTopic.Length);
                if (string.IsNullOrEmpty(text)) { ghosts.Remove(id); continue; }
                var g = Ghost.FromJson(id, text);
                if (g == null) continue;
                g.mine = id == Save.DriverId;
                ghosts[id] = g;
            }
        }

        void OnApplicationQuit() => mq?.Close();

        public Ghost MyGhost
        {
            get
            {
                string j = Prefs.GetString("ghost_mine2", "");
                if (j == "") return null;
                var g = Ghost.FromJson(Save.DriverId, j);
                if (g != null) { g.mine = true; g.name = DriverLabel; }
                return g;
            }
        }

        public string DriverLabel => string.IsNullOrEmpty(Save.DriverName) ? "Driver " + Save.DriverId.Substring(0, 4).ToUpper() : Save.DriverName;

        /// <summary>The code friends type to find your ghost.</summary>
        public string ShareCode => Save.DriverId.Substring(0, 6).ToUpper();

        public Ghost FindByCode(string code)
        {
            code = (code ?? "").Trim().ToLower();
            if (code.Length < 4) return null;
            foreach (var g in ghosts.Values) if (g.id.StartsWith(code)) return g;
            return null;
        }

        // ---------- recording ----------

        void GhostStart(Ghost race)
        {
            rec.Clear(); recT = 0f; runTime = 0f; ghostBeaten = false;
            raceGhost = race;
            if (ghostCar != null) Destroy(ghostCar);
            if (race == null) return;
            ghostCar = new GameObject("Ghost");
            var mb = new MB();
            Color paint = race.paint >= 0 && race.paint < Cars.Paints.Length ? Cars.Paints[race.paint] : Cars.All[race.car].defaultPaint;
            CarArt.Build(mb, Cars.All[race.car].body, Color.Lerp(paint, new Color(0.5f, 0.85f, 1f), 0.5f), true);
            var mesh = mb.Build("ghost");
            var cols = mesh.colors;
            for (int i = 0; i < cols.Length; i++) cols[i] = new Color(cols[i].r * 0.6f, cols[i].g * 0.75f, cols[i].b, 0.32f);
            mesh.colors = cols;
            ghostCar.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = ghostCar.AddComponent<MeshRenderer>();
            mr.sharedMaterial = World.GlowMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void GhostUpdate(float dt)
        {
            runTime += dt;
            recT += dt;
            if (recT >= GhostStep) { recT -= GhostStep; rec.Add(new Vector2(dist, px)); }
            if (raceGhost == null || ghostCar == null) return;
            var gp = GhostAt(raceGhost, runTime);
            float z = gp.x - dist;
            ghostCar.SetActive(Mathf.Abs(z) < 220f && !FirstPerson || Mathf.Abs(z) < 220f && z > 3f);
            ghostCar.transform.position = new Vector3(gp.y, 0.02f, z);
            if (!ghostBeaten && dist > raceGhost.dist && !crashed)
            {
                ghostBeaten = true;
                ShowEvent("YOU BEAT " + raceGhost.name.ToUpper() + "'S GHOST!", 3f);
                Sfx.I.Play("mission");
            }
        }

        /// <summary>Ghost (distance, x) at a time into the run; after its end it stays where it stopped.</summary>
        static Vector2 GhostAt(Ghost g, float t)
        {
            float f = t / GhostStep;
            int i = Mathf.FloorToInt(f);
            if (i >= g.samples.Count - 1) return g.samples[g.samples.Count - 1];
            return Vector2.Lerp(g.samples[i], g.samples[i + 1], f - i);
        }

        /// <summary>Ghost lead in metres (positive = the ghost is ahead).</summary>
        public float GhostLead => raceGhost == null ? 0f : GhostAt(raceGhost, runTime).x - dist;

        void GhostEnd()
        {
            if (ghostCar != null) ghostCar.SetActive(false);
            if (testDrive) return;
            if (raceGhost != null && ghostBeaten && !raceGhost.mine) Stats.Add("ghostwins");
            DailyGhostEnd();
            var mine = MyGhost;
            if (rec.Count < 10 || (mine != null && mine.dist >= (int)dist)) return;
            rec.Add(new Vector2(dist, px));
            var g = new Ghost { id = Save.DriverId, name = DriverLabel, dist = (int)dist, seed = runSeed, car = RunCar, paint = Save.Paint(RunCar), samples = new List<Vector2>(rec), mine = true, route = runRoute?.Code, prestige = Trip.Laps };
            string j = g.ToJson();
            Prefs.SetString("ghost_mine2", j);
            Prefs.Save();
            ghosts[g.id] = g;
            pendingPublish = j;
            EnsureNet();
            Toast("New ghost saved: " + (int)dist + " m");
        }

        /// <summary>Re-posts your ghost (after a name change).</summary>
        public void RepublishGhost()
        {
            var g = MyGhost;
            if (g == null) return;
            g.name = DriverLabel;
            string j = g.ToJson();
            Prefs.SetString("ghost_mine2", j);
            pendingPublish = j;
            EnsureNet();
        }
    }
}
