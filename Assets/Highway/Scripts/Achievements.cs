using UnityEngine;

namespace Highway
{
    /// <summary>Medals for lifetime stats. Each pays coins once, the moment it is earned.</summary>
    public static class Achievements
    {
        public class A
        {
            public string id, name, desc, key, icon;
            public int target, reward;
            public A(string id, string name, string desc, string key, int target, int reward, string icon)
            { this.id = id; this.name = name; this.desc = desc; this.key = key; this.target = target; this.reward = reward; this.icon = icon; }
        }

        public static readonly A[] All =
        {
            new A("d1", "On the Road", "Drive 1,000 m in one run", "best", 1000, 100, "road"),
            new A("d3", "Long Haul", "Drive 3,000 m in one run", "best", 3000, 250, "road"),
            new A("d5", "Marathon", "Drive 5,000 m in one run", "best", 5000, 500, "road"),
            new A("d10", "Iron Driver", "Drive 10,000 m in one run", "best", 10000, 1500, "trophy"),
            new A("k10", "Commuter", "Drive 10 km in total", "km", 10000, 150, "car"),
            new A("k50", "Road Tripper", "Drive 50 km in total", "km", 50000, 500, "car"),
            new A("k200", "Highway Legend", "Drive 200 km in total", "km", 200000, 2000, "trophy"),
            new A("n10", "Close Shave", "10 near misses in one run", "near_run", 10, 150, "bolt"),
            new A("n30", "Daredevil", "30 near misses in one run", "near_run", 30, 600, "bolt"),
            new A("nt", "Thrill Seeker", "500 near misses in total", "near", 500, 800, "bolt"),
            new A("c1k", "Pocket Money", "Earn 1,000 coins", "coins", 1000, 100, "coin"),
            new A("c10k", "Rolling in It", "Earn 10,000 coins", "coins", 10000, 1000, "coin"),
            new A("f50", "Fuelled Up", "Pick up 50 fuel cans", "fuel", 50, 200, "fuel"),
            new A("f250", "Gas Guzzler", "Pick up 250 fuel cans", "fuel", 250, 700, "fuel"),
            new A("p25", "Powered", "Use 25 power-ups", "power", 25, 250, "star"),
            new A("sm10", "Bulldozer", "Smash 10 cars with Nitro", "smash", 10, 300, "bolt"),
            new A("sh5", "Saved by the Bubble", "Survive 5 crashes with the shield", "shieldsave", 5, 300, "shield"),
            new A("o500", "Overtaker", "Overtake 500 cars", "overtake", 500, 300, "car"),
            new A("o2k", "Traffic Slicer", "Overtake 2,000 cars", "overtake", 2000, 900, "car"),
            new A("cars3", "Collector", "Own 3 cars", "cars", 3, 300, "car"),
            new A("cars9", "Full Garage", "Own every car", "cars", 9, 5000, "trophy"),
            new A("up1", "Tuned", "Max out one upgrade", "maxed", 1, 300, "wrench"),
            new A("up6", "Fully Loaded", "Max out every upgrade", "maxed", 6, 2500, "wrench"),
            new A("m10", "Task Master", "Finish 10 missions", "missions", 10, 400, "flag"),
            new A("m50", "Mission Machine", "Finish 50 missions", "missions", 50, 1500, "flag"),
            new A("st7", "Regular", "Claim the daily reward 7 days in a row", "streak", 7, 500, "gift"),
            new A("ni", "Night Owl", "Drive 5 km at night", "night_m", 5000, 300, "eye"),
            new A("ra", "Singing in the Rain", "Drive 5 km in the rain", "rain_m", 5000, 300, "sound"),
            new A("bi", "Sightseer", "Visit all five places", "biomes", 5, 600, "road"),
            new A("tu", "Mole", "Drive through 15 tunnels", "tunnels", 15, 300, "road"),
            new A("gw", "Good Citizen", "Make way for 5 emergency vehicles", "gaveway", 5, 300, "shield"),
            new A("rw", "Cone Dodger", "Get through 10 roadworks", "roadworks", 10, 300, "wrench"),
            new A("ho", "Honk Honk", "Use the horn 50 times", "honks", 50, 150, "sound"),
            new A("lk", "Show-off", "Buy 5 looks for your cars", "looks", 5, 300, "paint"),
            new A("td", "Kicking the Tyres", "Take a test drive", "testdrive", 1, 100, "car"),
            new A("fp", "Behind the Wheel", "Drive 3 km in the driver's view", "cockpit_m", 3000, 200, "eye"),
            new A("gh1", "Ghostbuster", "Beat a ghost", "ghostwins", 1, 300, "trophy"),
            new A("gh5", "Ghost Hunter", "Beat 5 ghosts", "ghostwins", 5, 1000, "trophy"),
            new A("es3", "Getaway Driver", "Lose the police 3 times", "escapes", 3, 400, "shield"),
            new A("pit5", "Pit Crew", "Use 5 pit stops", "pits", 5, 250, "fuel"),
            new A("rival1", "Rivalry", "Beat a rival racer", "rivals", 1, 200, "flag"),
            new A("rival10", "Nemesis", "Beat 10 rival racers", "rivals", 10, 800, "trophy"),
            new A("toll10", "Fast Lane", "Get through 10 toll plazas", "tolls", 10, 400, "road"),
            new A("dy5", "Daily Driver", "Finish 5 daily challenges", "dailies", 5, 600, "flag"),
            new A("trip", "End of the Road", "Reach the last road trip stop", "trip", 1, 3000, "road"),
            new A("ms5", "Car Whisperer", "Get any car to mastery level 5", "mastery", 5, 800, "star"),
        };

        public static bool Done(A a) => Prefs.GetInt("ach_" + a.id, 0) == 1;
        public static int Count { get { int n = 0; foreach (var a in All) if (Done(a)) n++; return n; } }

        public static int Value(string key)
        {
            switch (key)
            {
                case "biomes": { int n = 0; for (int i = 0; i < World.BiomeCount; i++) if (Stats.Get("biome_" + i) > 0) n++; return n; }
                case "cars": return Save.OwnedCount;
                case "maxed": { int n = 0; for (int i = 0; i < 6; i++) if (Save.Level((Up)i) >= Upgrades.Max) n++; return n; }
                case "missions": return Missions.Done;
                case "streak": return Prefs.GetInt("daily_streak", 0);
                case "trip": return RoadTrip.Reached >= RoadTrip.Stops.Length - 1 ? 1 : 0;
                case "mastery": { int b = 0; for (int i = 0; i < Cars.All.Length; i++) b = Mathf.Max(b, Mastery.Level(i)); return b; }
                default: return Stats.Get(key);
            }
        }

        /// <summary>Checks every medal tied to a stat; pays and announces newly earned ones.</summary>
        public static void Check(string key)
        {
            if (key.StartsWith("biome_")) key = "biomes";
            foreach (var a in All)
            {
                if (a.key != key || Done(a)) continue;
                if (Value(a.key) < a.target) continue;
                Prefs.SetInt("ach_" + a.id, 1);
                Save.Coins += a.reward;
                Prefs.Save();
                GameManager.Instance?.Toast("Achievement: " + a.name + "  +" + a.reward);
            }
        }

        public static void CheckAll()
        {
            foreach (var k in new[] { "cars", "maxed", "missions", "streak", "biomes", "trip", "mastery" }) Check(k);
        }
    }
}
