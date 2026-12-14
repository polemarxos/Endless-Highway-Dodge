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

    public enum Perk { None, Coins, Tough, Agile, Frugal }

    public class CarDef
    {
        public string name, perkText;
        public int price;
        public Perk perk;
        public int body; // CarArt body style
        public Color defaultPaint;
    }

    public static class Cars
    {
        public static readonly CarDef[] All =
        {
            new CarDef { name = "Rookie",  price = 0,     perk = Perk.None,   body = 0, defaultPaint = Pal.H("E53935"), perkText = "A trusty hatchback. No tricks." },
            new CarDef { name = "Cabbie",  price = 1500,  perk = Perk.Coins,  body = 1, defaultPaint = Pal.H("FDD835"), perkText = "+25% coins from everything." },
            new CarDef { name = "Hauler",  price = 3000,  perk = Perk.Tough,  body = 2, defaultPaint = Pal.H("1E88E5"), perkText = "Survives the first crash of every run." },
            new CarDef { name = "Viper",   price = 6000,  perk = Perk.Agile,  body = 3, defaultPaint = Pal.H("FF6D00"), perkText = "Quicker lane changes, double near-miss coins." },
            new CarDef { name = "Volt",    price = 10000, perk = Perk.Frugal, body = 4, defaultPaint = Pal.H("26C6DA"), perkText = "Electric: uses 30% less fuel." },
        };

        public static readonly Color[] Paints =
        {
            Pal.H("E53935"), Pal.H("FDD835"), Pal.H("1E88E5"), Pal.H("FF6D00"), Pal.H("26C6DA"),
            Pal.H("43A047"), Pal.H("8E24AA"), Pal.H("F5F5F5"), Pal.H("212121"), Pal.H("EC407A"),
        };
        public const int PaintPrice = 150;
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
            "Magnet lasts longer and reaches farther.",
            "Nitro lasts longer.",
            "Fuel cans show up more often.",
        };
        public static int Cost(Up u, int level) => Mathf.RoundToInt(120f * Mathf.Pow(level + 1, 1.6f) / 10f) * 10;

        public static float TankSize => 100f * (1f + 0.15f * Save.Level(Up.Tank));
        public static float LaneSpeed => 9f + 1.6f * Save.Level(Up.Handling);
        public static float ShieldTime => 8f + 2f * Save.Level(Up.Shield);
        public static float MagnetTime => 8f + 2f * Save.Level(Up.Magnet);
        public static float MagnetRange => 4.5f + 0.6f * Save.Level(Up.Magnet);
        public static float NitroTime => 3.5f + 0.7f * Save.Level(Up.Nitro);
        public static float FuelGap => 260f * (1f - 0.08f * Save.Level(Up.FuelFinder));
    }

    public static class Save
    {
        static bool B(string k, bool def) => PlayerPrefs.GetInt(k, def ? 1 : 0) == 1;
        static void SB(string k, bool v) { PlayerPrefs.SetInt(k, v ? 1 : 0); PlayerPrefs.Save(); }

        public static bool Sound { get => B("snd", true); set => SB("snd", value); }
        public static bool Music { get => B("eng", true); set => SB("eng", value); }
        public static bool Vibrate { get => B("vib", true); set => SB("vib", value); }
        public static bool HighGraphics { get => B("gfx_high", true); set => SB("gfx_high", value); }
        /// <summary>0 chase camera, 1 driver's view.</summary>
        public static int CamMode { get => PlayerPrefs.GetInt("cam", 0); set { PlayerPrefs.SetInt("cam", value); PlayerPrefs.Save(); } }
        public static bool Tutorial { get => B("tut", false); set => SB("tut", value); }

        public static int Coins { get => PlayerPrefs.GetInt("coins", 0); set { PlayerPrefs.SetInt("coins", Mathf.Max(0, value)); PlayerPrefs.Save(); } }
        public static int Best { get => PlayerPrefs.GetInt("best", 0); set { PlayerPrefs.SetInt("best", value); PlayerPrefs.Save(); } }
        public static int Runs { get => PlayerPrefs.GetInt("runs", 0); set { PlayerPrefs.SetInt("runs", value); PlayerPrefs.Save(); } }
        public static int TotalMeters { get => PlayerPrefs.GetInt("total_m", 0); set { PlayerPrefs.SetInt("total_m", value); PlayerPrefs.Save(); } }

        public static int Level(Up u) => PlayerPrefs.GetInt("up_" + (int)u, 0);
        public static void SetLevel(Up u, int l) { PlayerPrefs.SetInt("up_" + (int)u, l); PlayerPrefs.Save(); }

        public static bool Owned(int car) => car == 0 || PlayerPrefs.GetInt("car_" + car, 0) == 1;
        public static void Own(int car) { PlayerPrefs.SetInt("car_" + car, 1); PlayerPrefs.Save(); }
        public static int Car { get => PlayerPrefs.GetInt("car", 0); set { PlayerPrefs.SetInt("car", value); PlayerPrefs.Save(); } }

        public static bool PaintOwned(int p) => PlayerPrefs.GetInt("paint_" + p, 0) == 1;
        public static void OwnPaint(int p) { PlayerPrefs.SetInt("paint_" + p, 1); PlayerPrefs.Save(); }
        /// <summary>Paint for a car: -1 = its factory colour.</summary>
        public static int Paint(int car) => PlayerPrefs.GetInt("paintsel_" + car, -1);
        public static void SetPaint(int car, int p) { PlayerPrefs.SetInt("paintsel_" + car, p); PlayerPrefs.Save(); }
        public static Color PaintColor(int car) { int p = Paint(car); return p < 0 ? Cars.All[car].defaultPaint : Cars.Paints[p]; }

        /// <summary>Daily reward: returns the streak day (1..) if a reward is due today, else 0.</summary>
        public static int ClaimDaily(out int coins)
        {
            coins = 0;
            var today = System.DateTime.Now.Date;
            string last = PlayerPrefs.GetString("daily_last", "");
            if (last == today.ToString("yyyyMMdd")) return 0;
            int streak = last == today.AddDays(-1).ToString("yyyyMMdd") ? PlayerPrefs.GetInt("daily_streak", 0) + 1 : 1;
            PlayerPrefs.SetString("daily_last", today.ToString("yyyyMMdd"));
            PlayerPrefs.SetInt("daily_streak", streak);
            int d = (streak - 1) % 7 + 1;
            coins = 50 + 25 * (d - 1) + (d == 7 ? 250 : 0);
            Coins += coins;
            PlayerPrefs.Save();
            return streak;
        }
    }
}
