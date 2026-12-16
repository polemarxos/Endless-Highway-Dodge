using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// A drive through some places in order. Place k starts at Start[k] metres into the route; the last place goes on forever.
    /// Routes: the road trip (forward from Home Town, or back from the End of the Road), the daily and the weekly route.
    /// </summary>
    public class Route
    {
        public Region[] Places;
        public float[] Start;
        public string Code;   // so a ghost can rebuild the same route

        public Region At(float m)
        {
            int k = 0;
            for (int i = 0; i < Places.Length; i++) if (m >= Start[i]) k = i;
            return Places[k];
        }
        public int IndexAt(float m)
        {
            int k = 0;
            for (int i = 0; i < Places.Length; i++) if (m >= Start[i]) k = i;
            return k;
        }
        /// <summary>Metres to the next place from m (or -1 in the last one).</summary>
        public float ToNext(float m) { int k = IndexAt(m); return k + 1 < Places.Length ? Start[k + 1] - m : -1f; }

        public static Route Make(string code, IList<Region> places, IList<float> legs)
        {
            var r = new Route { Places = new Region[places.Count], Start = new float[places.Count], Code = code };
            float s = 0f;
            for (int i = 0; i < places.Count; i++)
            {
                r.Places[i] = places[i];
                r.Start[i] = s;
                if (i < legs.Count) s += legs[i];
            }
            return r;
        }

        /// <summary>The route a ghost or code stands for: F3 / R5 (road trip from a place), W2026W51 (weekly).</summary>
        public static Route FromCode(string code)
        {
            if (!string.IsNullOrEmpty(code))
            {
                if (code[0] == 'W' && code.Length > 1) return Trip.Weekly(code.Substring(1));
                if ((code[0] == 'F' || code[0] == 'R') && int.TryParse(code.Substring(1), out int p))
                    return Trip.From(Mathf.Clamp(p, 0, Regions.Count - 1), code[0] == 'R' ? 1 : 0);
            }
            return Trip.From(0, 0);
        }
    }

    /// <summary>
    /// The road trip, 0.8: drive each leg to the next place in ONE run to unlock it. After the End of the Road the trip
    /// turns round and you drive back; every finished trip is a prestige lap.
    /// </summary>
    public static class Trip
    {
        /// <summary>Leg lengths in metres, place i to i+1 (forward order).</summary>
        public static readonly float[] Legs = { 2000f, 2500f, 3000f, 3500f, 4000f, 4500f, 5000f, 6000f };

        static void Migrate()
        {
            if (Prefs.GetInt("trip_v2", 0) == 1) return;
            // from total km (0.4–0.7) to legs: you keep the places you had reached
            int reached = 0;
            float km = Save.TotalMeters / 1000f;
            for (int i = 0; i < RoadTrip.Stops.Length; i++) if (km >= RoadTrip.Stops[i].km) reached = i;
            Prefs.SetInt("trip_pos", reached);
            Prefs.SetInt("trip_dir", 0);
            Prefs.SetInt("trip_laps", 0);
            for (int i = 1; i <= reached; i++) Prefs.SetInt("souv_" + i, 1);
            Prefs.SetInt("souv_0", 1);
            Prefs.SetInt("trip_v2", 1);
            Prefs.Save();
        }

        /// <summary>How many places along the current direction you have reached (0 = at the start).</summary>
        public static int Pos { get { Migrate(); return Mathf.Clamp(Prefs.GetInt("trip_pos", 0), 0, Regions.Count - 1); } }
        /// <summary>0 = forward (Home Town to the End of the Road), 1 = the way back.</summary>
        public static int Dir { get { Migrate(); return Prefs.GetInt("trip_dir", 0); } }
        /// <summary>Finished trips (each direction counts): your prestige.</summary>
        public static int Laps { get { Migrate(); return Prefs.GetInt("trip_laps", 0); } }

        public static int PlaceAt(int pos, int dir) => dir == 0 ? pos : Regions.Count - 1 - pos;
        public static Region Current => (Region)PlaceAt(Pos, Dir);
        public static Region? Next => Pos < Regions.Count - 1 ? (Region)PlaceAt(Pos + 1, Dir) : (Region?)null;
        /// <summary>Length of the leg you are on now (metres).</summary>
        public static float LegLength => LegBetween(PlaceAt(Pos, Dir), PlaceAt(Pos + 1, Dir));
        static float LegBetween(int a, int b) => Legs[Mathf.Clamp(Mathf.Min(a, b), 0, Legs.Length - 1)];

        /// <summary>Best distance on the current leg in one run (for the map).</summary>
        public static float LegBest => Prefs.GetString("trip_legkey", "") == Pos + "/" + Dir + "/" + Laps ? Prefs.GetFloat("trip_legbest", 0f) : 0f;
        public static void SubmitLeg(float m)
        {
            string k = Pos + "/" + Dir + "/" + Laps;
            if (Prefs.GetString("trip_legkey", "") != k) { Prefs.SetString("trip_legkey", k); Prefs.SetFloat("trip_legbest", 0f); }
            if (m > Prefs.GetFloat("trip_legbest", 0f)) Prefs.SetFloat("trip_legbest", m);
            Prefs.Save();
        }

        /// <summary>The route from a place in a direction, to the end of the trip.</summary>
        public static Route From(int place, int dir)
        {
            var pl = new List<Region>(); var legs = new List<float>();
            int pos = dir == 0 ? place : Regions.Count - 1 - place;
            for (int p = pos; p < Regions.Count; p++)
            {
                pl.Add((Region)PlaceAt(p, dir));
                if (p + 1 < Regions.Count) legs.Add(LegBetween(PlaceAt(p, dir), PlaceAt(p + 1, dir)));
            }
            return Route.Make((dir == 0 ? "F" : "R") + place, pl, legs);
        }
        /// <summary>Your road trip from where you are now.</summary>
        public static Route Mine => From(PlaceAt(Pos, Dir), Dir);

        /// <summary>
        /// You reached the next place in this run. Returns what it paid (for the banner) and moves you on;
        /// at the end of the trip, turns round and counts a lap.
        /// </summary>
        public static string Advance(out bool tripDone)
        {
            tripDone = false;
            int pos = Pos + 1, dir = Dir;
            int place = PlaceAt(pos, dir);
            string pay = "";
            // first visit ever: the stop's coins and paint; later visits: half the coins
            bool first = RoadTrip.Claimed(place) == false;
            int coins = RoadTrip.Stops[place].coins;
            if (first)
            {
                Prefs.SetInt("trip_" + place, 1);
                if (RoadTrip.Stops[place].paint >= 0) { Save.OwnPaint(RoadTrip.Stops[place].paint); pay += " + " + RoadTrip.Stops[place].blurb.TrimEnd('.'); }
            }
            else coins /= 2;
            Save.Coins += coins;
            pay = "+" + coins + " coins" + pay;
            if (Prefs.GetInt("souv_" + place, 0) == 0) { Prefs.SetInt("souv_" + place, 1); pay += " + souvenir"; }
            if (pos >= Regions.Count - 1)
            {
                // the end of the line: turn round
                tripDone = true;
                Prefs.SetInt("trip_laps", Laps + 1);
                Prefs.SetInt("trip_dir", 1 - dir);
                Prefs.SetInt("trip_pos", 0);
            }
            else Prefs.SetInt("trip_pos", pos);
            Prefs.Save();
            return pay;
        }

        public static bool Souvenir(int place) => Prefs.GetInt("souv_" + place, 0) == 1;
        public static int SouvenirCount { get { int n = 0; for (int i = 0; i < Regions.Count; i++) if (Souvenir(i)) n++; return n; } }
        public static readonly string[] SouvenirNames = { "House keyring", "Fishing float", "Little windmill", "Ship's anchor", "Desert cactus", "Snow globe", "Neon sign", "Sea shell", "Road sign" };

        // ---------- weekly route ----------

        /// <summary>This week's route: 5 places in a random order, 1.5 km each, the same for everyone.</summary>
        public static Route Weekly(string weekKey = null)
        {
            weekKey = weekKey ?? Week.Key;
            int seed = weekKey.GetHashCode() & 0x7fffffff;
            var r = new System.Random(seed);
            var all = new List<Region>();
            for (int i = 0; i < Regions.Count; i++) all.Add((Region)i);
            var pick = new List<Region>();
            for (int i = 0; i < 5; i++) { int k = r.Next(all.Count); pick.Add(all[k]); all.RemoveAt(k); }
            return Route.Make("W" + weekKey, pick, new[] { 1500f, 1500f, 1500f, 1500f });
        }
        public static int WeeklySeed => (Week.Key.GetHashCode() & 0x7fffff) + 17;
    }
}
