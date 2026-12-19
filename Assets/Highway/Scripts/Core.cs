using UnityEngine;

namespace Highway
{
    public static class GameInfo
    {
        public const string Name = "Endless Highway Dodge";
        public const string Tagline = "Swipe. Dodge. Don't run dry.";
    }

    /// <summary>Starts the game automatically in any scene: no scene setup or prefabs needed.</summary>
    public static class Boot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (GameManager.Instance != null) return;
            new GameObject(GameInfo.Name).AddComponent<GameManager>();
        }
    }

    public static class Pal
    {
        public static Color H(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }
    }

    public enum Engine { Four, V8, Electric, Diesel, Sports }

    public class CarDef
    {
        public string name, perkText;
        public int price;
        public int body; // CarArt body style
        public Color defaultPaint;
        public Engine engine = Engine.Four;
        // perks as numbers
        public float handling = 1f, fuelUse = 1f, coinMul = 1f, nearMul = 1f, nitroMul = 1f, tankMul = 1f;
        public int saves;          // crashes survived per run
        public bool siren;         // horn clears the lane with no cooldown
        /// <summary>Stat bars 0..5: handling, economy, toughness, bonus.</summary>
        public int[] Stats => new[]
        {
            Mathf.Clamp(Mathf.RoundToInt((handling - 0.85f) * 10f), 1, 5),
            Mathf.Clamp(Mathf.RoundToInt((1.4f - fuelUse) * 5f + (tankMul - 1f) * 8f), 1, 5),
            Mathf.Clamp(1 + saves * 2 + (body == CarArt.Suv ? 1 : 0), 1, 5),
            Mathf.Clamp(Mathf.RoundToInt((coinMul - 1f) * 6f + (nearMul - 1f) * 2f + (nitroMul - 1f) * 3f) + 1, 1, 5),
        };
    }

    public static class Cars
    {
        public static readonly CarDef[] All =
        {
            new CarDef { name = "Rookie", price = 0, body = 0, defaultPaint = Pal.H("E53935"), perkText = "A trusty hatchback. No tricks." },
            new CarDef { name = "Cabbie", price = 4500, body = 1, defaultPaint = Pal.H("FDD835"), coinMul = 1.25f, perkText = "+25% coins from everything." },
            new CarDef { name = "Hauler", price = 9000, body = 2, defaultPaint = Pal.H("1E88E5"), saves = 1, engine = Engine.Diesel, handling = 0.92f, perkText = "Survives the first crash of every run." },
            new CarDef { name = "Viper", price = 18000, body = 3, defaultPaint = Pal.H("FF6D00"), handling = 1.25f, nearMul = 2f, engine = Engine.Sports, perkText = "Quicker lane changes, double near-miss coins." },
            new CarDef { name = "Volt", price = 30000, body = 4, defaultPaint = Pal.H("26C6DA"), fuelUse = 0.7f, engine = Engine.Electric, perkText = "Electric: uses 30% less fuel." },
            new CarDef { name = "Brute", price = 45000, body = CarArt.Muscle, defaultPaint = Pal.H("212121"), nitroMul = 1.6f, coinMul = 1.1f, engine = Engine.V8, perkText = "V8 muscle: Nitro lasts 60% longer, +10% coins." },
            new CarDef { name = "Ranger", price = 60000, body = CarArt.Suv, defaultPaint = Pal.H("2E7D32"), tankMul = 1.35f, saves = 1, handling = 0.95f, engine = Engine.Diesel, perkText = "Big SUV: 35% bigger tank, survives one crash." },
            new CarDef { name = "Interceptor", price = 90000, body = CarArt.Interceptor, defaultPaint = Pal.H("F5F5F5"), siren = true, handling = 1.1f, coinMul = 1.15f, engine = Engine.V8, perkText = "Siren: traffic ahead moves over. +15% coins." },
            new CarDef { name = "Apex", price = 135000, body = CarArt.Super, defaultPaint = Pal.H("FDD835"), handling = 1.35f, nearMul = 2f, coinMul = 1.3f, engine = Engine.Sports, perkText = "Supercar: fastest steering, 2x near misses, +30% coins." },
            // the legendary car: never for sale, yours when you finish the road trip
            new CarDef { name = "Legend", price = -1, body = CarArt.Super, defaultPaint = Pal.H("B8860B"), handling = 1.4f, nearMul = 2f, coinMul = 1.4f, nitroMul = 1.5f, tankMul = 1.25f, saves = 1, engine = Engine.V8, perkText = "Road trip legend: +40% coins, 2x near misses, survives one crash." },
        };
        /// <summary>Cars in the normal rotation (the daily challenge never picks the Legend).</summary>
        public const int Regular = 9;
        public const int LegendCar = 9;

        static Color[] Concat(Color[] a, Color[] b) { var r = new Color[a.Length + b.Length]; a.CopyTo(r, 0); b.CopyTo(r, a.Length); return r; }
        static readonly Color[] BasePaints =
        {
            Pal.H("E53935"), Pal.H("FDD835"), Pal.H("1E88E5"), Pal.H("FF6D00"), Pal.H("26C6DA"),
            Pal.H("43A047"), Pal.H("8E24AA"), Pal.H("F5F5F5"), Pal.H("212121"), Pal.H("EC407A"),
            Pal.H("8D6E63"), Pal.H("607D8B"),
            // road trip exclusives (indices 12..18): earned on the map, not bought
            Pal.H("1B5E20"), Pal.H("F8F4EC"), Pal.H("E8542E"), Pal.H("7FD3F7"), Pal.H("FF2D95"), Pal.H("D4AF37"), Pal.H("3A3F4B"),
            // prestige (19, 20): finished road trips
            Pal.H("C9A227"), Pal.H("1B2233"),
            // seasonal events (21..26): Christmas, Easter, Valentine's, Halloween, Chinese New Year, summer
            Pal.H("B3121F"), Pal.H("D81B1B"), Pal.H("FF5AA5"), Pal.H("FF7A1A"), Pal.H("E0B000"), Pal.H("00B4D8"),
            // 27..44: three more paints per event (Cosmetics.ExtraPaints)
        };
        // (declared after BasePaints: static fields initialise in order)
        public static readonly Color[] Paints = Concat(BasePaints, Cosmetics.ExtraPaints());
        public const int FirstPrestigePaint = 19, FirstEventPaint = 21;
        public static string SpecialPaintHint(int p) => p >= FirstEventPaint ? "Seasonal event reward" : p >= FirstPrestigePaint ? "Prestige: finish more road trips" : "Earned on the road trip map";
        public const int PaintPrice = 150;
        public const int FirstMapPaint = 12;
        public static bool IsMapPaint(int p) => p >= FirstMapPaint;

        /// <summary>Signature paint per car, unlocked at mastery level 5.</summary>
        public static readonly Color[] Signature =
        {
            Pal.H("C62828"), Pal.H("FFB300"), Pal.H("0D47A1"), Pal.H("FF3D00"), Pal.H("00BFA5"),
            Pal.H("4A148C"), Pal.H("33691E"), Pal.H("263238"), Pal.H("FFEA00"), Pal.H("E8C547"),
        };
    }

    /// <summary>Shop items for the look of a car. Unlocks are shared by every car; each car keeps its own choice.</summary>
    /// <summary>Trying a look on before buying or earning it: shown on the car, never saved.</summary>
    public static class TryOn
    {
        public static int Car = -1; public static string Kind; public static int Value;
        public static bool Active => Car >= 0;
        public static bool Is(int car, string kind) => Car == car && Kind == kind;
        public static bool IsGlobal(string kind) => Car >= 0 && Kind == kind;
        public static void Set(int car, string kind, int value) { Car = car; Kind = kind; Value = value; }
        public static void Clear() { Car = -1; Kind = null; }
    }

    public static class Looks
    {
        public static readonly string[] RimNames = { "Classic 5", "Mesh", "Turbine", "Deep Dish" };
        public static readonly int[] RimPrice = { 0, 400, 600, 800 };
        public static readonly string[] RimColorNames = { "Silver", "Black", "Gold", "Bronze", "Chrome" };
        public static readonly string[] SpoilerNames = { "None", "Lip", "Wing", "GT Wing" };
        public static readonly int[] SpoilerPrice = { 0, 300, 600, 1000 };
        public static readonly string[] LiveryNames = { "Plain", "Racing stripes", "Side stripe", "Flames", "Two-tone roof", "Race number" };
        public static readonly int[] LiveryPrice = { 0, 500, 400, 800, 400, 500 };
        public static readonly string[] GlowNames = { "Off", "Cyan", "Pink", "Green", "Orange", "Purple" };
        public static readonly Color[] GlowColors = Join(new[] { Color.clear, Pal.H("00E5FF"), Pal.H("FF4FD8"), Pal.H("39FF6A"), Pal.H("FF9100"), Pal.H("9D5CFF") }, Cosmetics.ExtraGlows()); // 6+ = seasonal
        static Color[] Join(Color[] a, Color[] b) { var r = new Color[a.Length + b.Length]; a.CopyTo(r, 0); b.CopyTo(r, a.Length); return r; }
        public const int GlowPrice = 700;
        public static readonly Color[] Second = { Pal.H("FAFAFA"), Pal.H("212121"), Pal.H("FDD835"), Pal.H("E53935"), Pal.H("1E88E5") };

        static int I(string k, int d = 0) => Prefs.GetInt(k, d);
        static void S(string k, int v) { Prefs.SetInt(k, v); Prefs.Save(); }

        public static bool Owned(string kind, int i) => i == 0 || I("own_" + kind + i) == 1;
        public static void Own(string kind, int i) => S("own_" + kind + i, 1);
        public static int Get(int car, string kind) => TryOn.Is(car, kind) ? TryOn.Value : I("look_" + car + "_" + kind, kind == "num" ? 7 : 0);
        public static int Saved(int car, string kind) => I("look_" + car + "_" + kind, kind == "num" ? 7 : 0);
        public static void Set(int car, string kind, int v) => S("look_" + car + "_" + kind, v);
        public static bool GlowOwned => I("own_glow") == 1;
        public static void OwnGlow() => S("own_glow", 1);
        public static string Plate { get => Prefs.GetString("plate", "HWY 777"); set { Prefs.SetString("plate", value); Prefs.Save(); } }

        public static CarArt.Custom Custom(int car)
        {
            var cu = new CarArt.Custom
            {
                rim = Get(car, "rim"), rimColor = Get(car, "rimc"), spoiler = Get(car, "spoiler"),
                topper = Get(car, "topper") > 0,
                livery = Get(car, "livery"), number = Get(car, "num"), second = Second[Mathf.Clamp(Get(car, "second"), 0, Second.Length - 1)],
            };
            // seasonal liveries: a pattern with its own colours
            if (Cosmetics.Livery(cu.livery, out int pat, out Color a, out Color b, out Color c))
            {
                cu.livery = pat; cu.second = a;
                if (pat == 3) cu.flame = new[] { a, b, c };
            }
            else if (cu.livery >= LiveryNames.Length) cu.livery = 0;
            return cu;
        }
        public static Color Glow(int car) => GlowColors[Mathf.Clamp(Get(car, "glow"), 0, GlowColors.Length - 1)];
    }

    /// <summary>Lifetime counters (used by achievements and the stats page).</summary>
    public static class Stats
    {
        public static int Get(string k) => Prefs.GetInt("st_" + k, 0);
        public static void Add(string k, int n = 1) { if (n == 0) return; Prefs.SetInt("st_" + k, Get(k) + n); Achievements.Check(k); }
        public static void Max(string k, int v) { if (v > Get(k)) { Prefs.SetInt("st_" + k, v); Achievements.Check(k); } }
    }

    public enum Up { Tank = 0, Handling = 1, Shield = 2, Magnet = 3, Nitro = 4, FuelFinder = 5 }

    public static class Upgrades
    {
        public const int Max = 5;
        public static readonly string[] Names = { "Fuel Tank", "Handling", "Shield", "Magnet", "Nitro", "Fuel Finder" };
        public static readonly string[] Info =
        {
            "+15% tank size per level.",
            "Faster lane changes.",
            "Shield lasts longer.",
            "Lasts longer, pulls from farther.",
            "Nitro lasts longer.",
            "Fuel cans show up more often.",
        };
        public static int Cost(Up u, int level) => Mathf.RoundToInt(120f * Mathf.Pow(level + 1, 1.6f) / 10f) * 10;

        public static float TankSize => 100f * (1f + 0.15f * Save.Level(Up.Tank)) * Cars.All[GameManager.RunCar].tankMul;
        /// <summary>Lane-change spring rate (rad/s): higher = snappier.</summary>
        public static float SteerRate => 9.5f + 1.1f * Save.Level(Up.Handling);
        public static float ShieldTime => 8f + 2f * Save.Level(Up.Shield);
        public static float MagnetTime => 8f + 2f * Save.Level(Up.Magnet);
        public static float MagnetRange => 4.5f + 0.6f * Save.Level(Up.Magnet);
        public static float NitroTime => (3.5f + 0.7f * Save.Level(Up.Nitro)) * Cars.All[GameManager.RunCar].nitroMul;
        public static float FuelGap => 260f * (1f - 0.08f * Save.Level(Up.FuelFinder));
    }

    public static class Save
    {
        static bool B(string k, bool def) => Prefs.GetInt(k, def ? 1 : 0) == 1;
        static void SB(string k, bool v) { Prefs.SetInt(k, v ? 1 : 0); Prefs.Save(); }

        public static bool Sound { get => B("snd", true); set => SB("snd", value); }
        public static bool Music { get => B("eng", true); set => SB("eng", value); }
        public static bool Vibrate { get => B("vib", true); set => SB("vib", value); }
        public static bool HighGraphics { get => B("gfx_high", true); set => SB("gfx_high", value); }
        /// <summary>0 chase camera, 1 driver's view.</summary>
        public static int CamMode { get => Prefs.GetInt("cam", 0); set { Prefs.SetInt("cam", value); Prefs.Save(); } }
        public static bool Tutorial { get => B("tut", false); set => SB("tut", value); }

        public static int Coins { get => Prefs.GetInt("coins", 0); set { Prefs.SetInt("coins", Mathf.Max(0, value)); Prefs.Save(); } }
        public static int Best { get => Prefs.GetInt("best", 0); set { Prefs.SetInt("best", value); Prefs.Save(); } }
        public static int Runs { get => Prefs.GetInt("runs", 0); set { Prefs.SetInt("runs", value); Prefs.Save(); } }
        public static int TotalMeters { get => Prefs.GetInt("total_m", 0); set { Prefs.SetInt("total_m", value); Prefs.Save(); } }

        public static int Level(Up u) => Prefs.GetInt("up_" + (int)u, 0);
        public static void SetLevel(Up u, int l) { Prefs.SetInt("up_" + (int)u, l); Prefs.Save(); }

        public static bool Owned(int car) => car == 0 || Prefs.GetInt("car_" + car, 0) == 1;
        public static void Own(int car) { Prefs.SetInt("car_" + car, 1); Prefs.Save(); }
        public static int Car { get => Mathf.Clamp(Prefs.GetInt("car", 0), 0, Cars.All.Length - 1); set { Prefs.SetInt("car", value); Prefs.Save(); } }
        public static int OwnedCount { get { int n = 0; for (int i = 0; i < Cars.All.Length; i++) if (Owned(i)) n++; return n; } }
        public static string DriverName { get => Prefs.GetString("driver", ""); set { Prefs.SetString("driver", value); Prefs.Save(); } }
        public static string DriverId
        {
            get
            {
                string id = Prefs.GetString("driver_id", "");
                if (id == "") { id = System.Guid.NewGuid().ToString("N").Substring(0, 12); Prefs.SetString("driver_id", id); Prefs.Save(); }
                return id;
            }
        }

        public static bool PaintOwned(int p) => Prefs.GetInt("paint_" + p, 0) == 1;
        public static void OwnPaint(int p) { Prefs.SetInt("paint_" + p, 1); Prefs.Save(); }
        /// <summary>Paint for a car: -1 = its factory colour.</summary>
        public static int Paint(int car) => TryOn.Is(car, "paint") ? TryOn.Value : Prefs.GetInt("paintsel_" + car, -1);
        public static void SetPaint(int car, int p) { Prefs.SetInt("paintsel_" + car, p); Prefs.Save(); }
        /// <summary>Paint for a car: -1 factory colour, -2 signature paint (mastery 5), else a paint index.</summary>
        public static Color PaintColor(int car)
        {
            int p = Paint(car);
            if (p == -2) return Cars.Signature[Mathf.Clamp(car, 0, Cars.Signature.Length - 1)];
            return p < 0 || p >= Cars.Paints.Length ? Cars.All[car].defaultPaint : Cars.Paints[p];
        }

        // ---------- settings added in 0.4 ----------
        /// <summary>0 swipe, 1 tap left/right, 2 tilt.</summary>
        public static int Steer { get => Prefs.GetInt("steer", 0); set { Prefs.SetInt("steer", value); Prefs.Save(); } }
        public static bool LeftHanded { get => B("lefty", false); set => SB("lefty", value); }

        /// <summary>Daily reward: returns the streak day (1..) if a reward is due today, else 0.</summary>
        public static int ClaimDaily(out int coins)
        {
            coins = 0;
            var today = System.DateTime.Now.Date;
            string last = Prefs.GetString("daily_last", "");
            if (last == today.ToString("yyyyMMdd")) return 0;
            int streak = last == today.AddDays(-1).ToString("yyyyMMdd") ? Prefs.GetInt("daily_streak", 0) + 1 : 1;
            Prefs.SetString("daily_last", today.ToString("yyyyMMdd"));
            Prefs.SetInt("daily_streak", streak);
            int d = (streak - 1) % 7 + 1;
            coins = 50 + 25 * (d - 1) + (d == 7 ? 250 : 0);
            Coins += coins;
            Prefs.Save();
            return streak;
        }
    }

    /// <summary>Each car levels up with the metres driven in it.</summary>
    public static class Mastery
    {
        public const int MaxLevel = 10;
        public static int Metres(int car) => Prefs.GetInt("mast_" + car, 0);
        /// <summary>Metres needed to reach a level (L2 2 km, L3 6 km, L4 12 km ... L10 90 km).</summary>
        public static int Need(int level) => 1000 * level * (level - 1);
        public static int Level(int car)
        {
            int m = Metres(car), l = 1;
            while (l < MaxLevel && m >= Need(l + 1)) l++;
            return l;
        }
        public static float Progress(int car)
        {
            int l = Level(car);
            if (l >= MaxLevel) return 1f;
            return Mathf.InverseLerp(Need(l), Need(l + 1), Metres(car));
        }
        /// <summary>Adds metres; returns the new level if it went up, else 0.</summary>
        public static int Add(int car, int metres)
        {
            int before = Level(car);
            Prefs.SetInt("mast_" + car, Metres(car) + metres);
            int after = Level(car);
            if (after > before && after >= MaxLevel) Save.Coins += 1000;
            return after > before ? after : 0;
        }
        public static float CoinBonus(int car) => 1f + 0.02f * (Level(car) - 1);
        public static bool SignatureUnlocked(int car) => Level(car) >= 5;
        public static bool ChromeRims(int car) => Level(car) >= MaxLevel;
    }

    /// <summary>The road trip: destinations unlocked by total distance driven.</summary>
    public static class RoadTrip
    {
        public class Stop { public string name, blurb; public int km, coins, paint; }
        public static readonly Stop[] Stops =
        {
            new Stop { name = "Home Town", km = 0, blurb = "Where it all starts." },
            new Stop { name = "Lakeside", km = 5, coins = 300, paint = -1, blurb = "A quiet road along the water." },
            new Stop { name = "Old Mill", km = 12, coins = 400, paint = 12, blurb = "Racing Green paint." },
            new Stop { name = "Harbour City", km = 25, coins = 600, paint = 13, blurb = "Pearl White paint." },
            new Stop { name = "Red Canyon", km = 45, coins = 1000, paint = 14, blurb = "Canyon Orange paint." },
            new Stop { name = "Frost Peak", km = 70, coins = 1500, paint = 15, blurb = "Glacier Blue paint." },
            new Stop { name = "Neon Bay", km = 100, coins = 2500, paint = 16, blurb = "Neon Pink paint." },
            new Stop { name = "Gold Coast", km = 150, coins = 4000, paint = 17, blurb = "Solid Gold paint." },
            new Stop { name = "End of the Road", km = 250, coins = 8000, paint = 18, blurb = "Gunmetal paint. You made it." },
        };
        public static float Km => Save.TotalMeters / 1000f;
        public static int Reached { get { int n = 0; for (int i = 0; i < Stops.Length; i++) if (Km >= Stops[i].km) n = i; return n; } }
        public static bool Claimed(int i) => i == 0 || Prefs.GetInt("trip_" + i, 0) == 1;

        /// <summary>Pays every newly reached stop; returns their names.</summary>
        public static System.Collections.Generic.List<string> ClaimNew()
        {
            var got = new System.Collections.Generic.List<string>();
            for (int i = 1; i < Stops.Length; i++)
            {
                if (Claimed(i) || Km < Stops[i].km) continue;
                Prefs.SetInt("trip_" + i, 1);
                Save.Coins += Stops[i].coins;
                if (Stops[i].paint >= 0) Save.OwnPaint(Stops[i].paint);
                got.Add(Stops[i].name);
            }
            Prefs.Save();
            return got;
        }
    }

    /// <summary>One shared challenge per day: same road, car and rule for everyone.</summary>
    /// <summary>
    /// The daily challenge: one road, car and rule for everyone, plus a goal. It only counts as completed
    /// when the goal is reached in a single run (retry as often as you like). Ranked by best distance.
    /// </summary>
    public static class Daily
    {
        public enum Rule { RushHour, NightDrive, NitroRush, Thrifty, WildWeather, PoliceDay, RivalDay, TollRun, OncomingRush, NoFuel }
        public enum Goal { Distance, Coins, NearMisses, Rivals, Escapes }
        public static readonly string[] RuleNames = { "Rush hour", "Night drive", "Nitro rush", "Thrifty", "Wild weather", "Police day", "Rival day", "Toll run", "Oncoming rush", "No fuel" };
        public static readonly string[] RuleInfo =
        {
            "Much heavier traffic.",
            "It is night the whole way.",
            "Nitro every 300 m, no shields or magnets.",
            "Fuel cans are rare.",
            "Heavy fog, storms, sandstorms and ice, one after another.",
            "Speed cameras everywhere: expect the police.",
            "Rival racers keep challenging you.",
            "Toll plaza after toll plaza.",
            "Coins x3 on the oncoming side, and the coin trails are all there.",
            "No fuel cans and no pit stops: one tank, how far can you go?",
        };
        // goal per rule: (type, target)
        static readonly Goal[] GoalOf = { Goal.NearMisses, Goal.NearMisses, Goal.Distance, Goal.Distance, Goal.Distance, Goal.Escapes, Goal.Rivals, Goal.Coins, Goal.Coins, Goal.Distance };
        public const int Reward = 200;   // coins for reaching the daily goal
        static readonly int[] TargetOf = { 25, 15, 2500, 1800, 1500, 2, 2, 150, 250, 700 };

        public static string Key => System.DateTime.UtcNow.ToString("yyyyMMdd");
        public static string YesterdayKey => System.DateTime.UtcNow.AddDays(-1).ToString("yyyyMMdd");
        static int DayNo => (int)(System.DateTime.UtcNow.Date - new System.DateTime(2026, 1, 1)).TotalDays;
        public static int Seed => 7919 * DayNo + 104729;
        public static Rule TodayRule => (Rule)(DayNo % 10);
        public static Goal TodayGoal => GoalOf[(int)TodayRule];
        public static int Target => TargetOf[(int)TodayRule];
        public static int Car => (DayNo * 7 + 3) % Cars.Regular;
        /// <summary>The place the daily starts in (a different one each day).</summary>
        public static int Place => DayNo % Regions.Count;
        /// <summary>Where on the road trip the daily is driven (a different place each day, the same for everyone).</summary>

        public static string GoalText(int target)
        {
            switch (TodayGoal)
            {
                case Goal.Distance: return "Drive " + target.ToString("N0") + " m";
                case Goal.Coins: return "Earn " + target + " coins in one run";
                case Goal.NearMisses: return target + " near misses in one run";
                case Goal.Rivals: return "Beat " + target + " rivals in one run";
                default: return "Escape the police " + target + " times in one run";
            }
        }
        public static string GoalShort(int v) => TodayGoal == Goal.Distance ? v.ToString("N0") + " / " + Target.ToString("N0") + " M"
            : v + " / " + Target + (TodayGoal == Goal.Coins ? " COINS" : TodayGoal == Goal.NearMisses ? " NEAR MISSES" : TodayGoal == Goal.Rivals ? " RIVALS" : " ESCAPES");

        static bool Today(string k) => Prefs.GetString(k, "") == Key;
        public static int Best => Today("daily_key") ? Prefs.GetInt("daily_best", 0) : 0;
        public static bool Played => Today("daily_key");
        public static bool Done => Today("daily_done");
        /// <summary>Best goal progress in a single run today.</summary>
        public static int GoalBest => Today("daily_gkey") ? Prefs.GetInt("daily_gbest", 0) : 0;

        /// <summary>Records a run's distance (leaderboard) and goal progress.</summary>
        public static void Submit(int metres, int goalValue)
        {
            if (!Played)
            {
                // keep yesterday's result: the top-10 reward is worked out from it
                string old = Prefs.GetString("daily_key", "");
                if (old != "") { Prefs.SetString("daily_prev_key", old); Prefs.SetInt("daily_prev_best", Prefs.GetInt("daily_best", 0)); }
                Prefs.SetString("daily_key", Key); Prefs.SetInt("daily_best", 0);
            }
            if (metres > Prefs.GetInt("daily_best", 0)) Prefs.SetInt("daily_best", metres);
            if (!Today("daily_gkey")) { Prefs.SetString("daily_gkey", Key); Prefs.SetInt("daily_gbest", 0); }
            if (goalValue > Prefs.GetInt("daily_gbest", 0)) Prefs.SetInt("daily_gbest", goalValue);
            Prefs.Save();
        }

        /// <summary>Marks today's goal as reached. True the first time (pays the bonus).</summary>
        public static bool Complete()
        {
            if (Done) return false;
            Prefs.SetString("daily_done", Key);
            Prefs.Save();
            return true;
        }

        /// <summary>My distance in yesterday's daily, or 0.</summary>
        public static int YesterdayBest
        {
            get
            {
                string y = YesterdayKey;
                if (Prefs.GetString("daily_key", "") == y) return Prefs.GetInt("daily_best", 0);
                if (Prefs.GetString("daily_prev_key", "") == y) return Prefs.GetInt("daily_prev_best", 0);
                return 0;
            }
        }
        public static int PrevBest => Prefs.GetInt("daily_prev_best", 0);
        public static string PrevKey => Prefs.GetString("daily_prev_key", "");
    }

    public static class Week
    {
        public static string Key
        {
            get
            {
                var d = System.DateTime.UtcNow;
                int w = System.Globalization.CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(d, System.Globalization.CalendarWeekRule.FirstFourDayWeek, System.DayOfWeek.Monday);
                return d.Year + "W" + w;
            }
        }
        public static int Best => Prefs.GetString("week_key", "") == Key ? Prefs.GetInt("week_best", 0) : 0;
        public static void Submit(int metres)
        {
            if (Prefs.GetString("week_key", "") != Key) { Prefs.SetString("week_key", Key); Prefs.SetInt("week_best", 0); }
            if (metres > Prefs.GetInt("week_best", 0)) Prefs.SetInt("week_best", metres);
        }
    }
}
