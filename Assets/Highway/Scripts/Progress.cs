using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>Tuning parts bought per car: engine, tyres and fuel system, 5 levels each.</summary>
    public static class Tuning
    {
        public const int Parts = 3, Max = 5;
        public static readonly string[] Names = { "Engine", "Tyres", "Fuel System" };
        public static readonly string[] Info =
        {
            "+5% nitro boost and quicker pick-up per level.",
            "+5% steering and more grip on ice and rain per level.",
            "-5% fuel use per level.",
        };
        public static readonly string[] Icons = { "bolt", "wrench", "fuel" };

        public static int Level(int car, int part) => Mathf.Clamp(Prefs.GetInt("tune_" + car + "_" + part, 0), 0, Max);
        public static void SetLevel(int car, int part, int l) { Prefs.SetInt("tune_" + car + "_" + part, Mathf.Clamp(l, 0, Max)); Prefs.Save(); }
        public static int Total(int car) { int n = 0; for (int p = 0; p < Parts; p++) n += Level(car, p); return n; }

        /// <summary>Price of the next level: dearer for dearer cars.</summary>
        public static int Cost(int car, int level)
        {
            float b = 200f + Cars.All[car].price * 0.02f; // car prices were tripled in 0.6.3; tuning costs stay as before
            return Mathf.RoundToInt(b * Mathf.Pow(level + 1, 1.35f) / 10f) * 10;
        }

        // effects for the car being driven
        static int L(int p) => Level(GameManager.RunCar, p);
        public static float NitroBoost => 1f + 0.05f * L(0);
        public static float Pickup => 1f + 0.12f * L(0);
        public static float Steer => 1f + 0.05f * L(1);
        /// <summary>0..1: how much of the ice/rain handling loss is taken back.</summary>
        public static float Grip => 0.09f * L(1);
        public static float FuelUse => 1f - 0.05f * L(2);
    }

    /// <summary>Free tuning levels (season pass rewards).</summary>
    public static class Vouchers
    {
        public static int Count { get => Prefs.GetInt("vouchers", 0); set { Prefs.SetInt("vouchers", Mathf.Max(0, value)); Prefs.Save(); } }
    }

    /// <summary>
    /// A free season pass that resets every calendar month (UTC): XP from driving (100 per km), missions (+50)
    /// and the daily challenge (+100) fills 30 tiers of coins and tuning vouchers.
    /// </summary>
    public static class Season
    {
        public const int Tiers = 30, XpPerTier = 250;
        public static string Key => System.DateTime.UtcNow.ToString("yyyyMM");
        public static string Name => System.DateTime.UtcNow.ToString("MMMM", System.Globalization.CultureInfo.InvariantCulture).ToUpper();
        public static int DaysLeft
        {
            get
            {
                var n = System.DateTime.UtcNow;
                var next = new System.DateTime(n.Year, n.Month, 1).AddMonths(1);
                return Mathf.Max(1, Mathf.CeilToInt((float)(next - n).TotalDays));
            }
        }

        static void Roll()
        {
            if (Prefs.GetString("season_key", "") == Key) return;
            Prefs.SetString("season_key", Key);
            Prefs.SetInt("season_xp", 0);
            Prefs.SetInt("season_tier", 0);
            Prefs.Save();
        }

        public static int Xp { get { Roll(); return Prefs.GetInt("season_xp", 0); } }
        public static int Tier { get { Roll(); return Mathf.Min(Tiers, Prefs.GetInt("season_tier", 0)); } }
        public static float TierProgress => Tier >= Tiers ? 1f : (Xp - Tier * XpPerTier) / (float)XpPerTier;

        public static int RewardCoins(int tier) => tier == Tiers ? 3000 : tier % 5 == 0 ? 0 : 100 + 20 * tier;
        public static int RewardVouchers(int tier) => tier == Tiers ? 1 : tier % 5 == 0 ? 1 : 0;
        public static string RewardText(int tier)
        {
            int c = RewardCoins(tier), v = RewardVouchers(tier);
            if (c > 0 && v > 0) return c.ToString("N0") + " coins + tuning voucher";
            return v > 0 ? "Tuning voucher (one free tuning level)" : c.ToString("N0") + " coins";
        }

        /// <summary>Adds XP and pays out every tier reached. Returns the tiers reached now.</summary>
        public static List<int> AddXp(int xp)
        {
            var got = new List<int>();
            if (xp <= 0) return got;
            Roll();
            int total = Xp + xp;
            Prefs.SetInt("season_xp", total);
            int tier = Tier;
            while (tier < Tiers && total >= (tier + 1) * XpPerTier)
            {
                tier++;
                Save.Coins += RewardCoins(tier);
                Vouchers.Count += RewardVouchers(tier);
                got.Add(tier);
            }
            Prefs.SetInt("season_tier", tier);
            Prefs.Save();
            return got;
        }
    }

    /// <summary>Friends, kept as their 6-letter driver codes.</summary>
    public static class Friends
    {
        public static List<string> Codes
        {
            get
            {
                var l = new List<string>();
                foreach (var c in Prefs.GetString("friends", "").Split(',')) if (c.Length >= 4) l.Add(c);
                return l;
            }
        }

        static void Store(List<string> l) { Prefs.SetString("friends", string.Join(",", l)); Prefs.Save(); }
        public static string CodeOf(string id) => (id ?? "").Length >= 6 ? id.Substring(0, 6).ToLower() : (id ?? "").ToLower();
        public static bool Is(string id) { if (string.IsNullOrEmpty(id)) return false; foreach (var c in Codes) if (id.StartsWith(c)) return true; return false; }
        public static bool Add(string code)
        {
            code = (code ?? "").Trim().ToLower();
            if (code.Length < 4 || code == CodeOf(Save.DriverId)) return false;
            var l = Codes;
            if (l.Contains(code)) return false;
            l.Add(code); Store(l);
            return true;
        }
        public static void Remove(string code) { var l = Codes; l.Remove((code ?? "").ToLower()); Store(l); }
        public static void Toggle(string id) { if (Is(id)) Remove(CodeOf(id)); else Add(CodeOf(id)); }
    }

    /// <summary>This phone's private cloud-save code (only someone with the code can restore the save).</summary>
    public static class CloudCode
    {
        const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        public static string Code
        {
            get
            {
                string c = Prefs.GetString("cloud_code", "");
                if (c.Length != 10)
                {
                    var r = new System.Random(System.Guid.NewGuid().GetHashCode());
                    var a = new char[10];
                    for (int i = 0; i < 10; i++) a[i] = Alphabet[r.Next(Alphabet.Length)];
                    c = new string(a);
                    Prefs.SetString("cloud_code", c); Prefs.Save();
                }
                return c;
            }
            set { Prefs.SetString("cloud_code", value); Prefs.Save(); }
        }
        public static string Pretty(string c) => c.Length == 10 ? c.Substring(0, 5) + "-" + c.Substring(5) : c;
        /// <summary>Normalises a typed code: letters and digits only, upper case.</summary>
        public static string Clean(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char ch in (s ?? "").ToUpper()) if (Alphabet.IndexOf(ch) >= 0) sb.Append(ch);
            return sb.ToString();
        }
        public static long LastUpload { get => long.TryParse(Prefs.GetString("cloud_last", "0"), out long v) ? v : 0; set { Prefs.SetString("cloud_last", value.ToString()); Prefs.Save(); } }
    }
}
