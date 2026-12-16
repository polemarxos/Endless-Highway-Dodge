using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// PlayerPrefs with a memory of which keys exist, so the whole save can be exported to the cloud
    /// and restored on another phone. Every game file goes through this instead of PlayerPrefs.
    /// </summary>
    public static class Prefs
    {
        const string KeyList = "__keys";
        static HashSet<string> keys;
        static bool listDirty;

        /// <summary>True when something worth backing up changed since the last cloud upload.</summary>
        public static bool Dirty;

        /// <summary>Keys that stay on this phone (device settings and the cloud bookkeeping).</summary>
        static bool Local(string k) => k == KeyList || k.StartsWith("cloud_", StringComparison.Ordinal) || k == "gfx_high";

        static void Load()
        {
            if (keys != null) return;
            keys = new HashSet<string>();
            foreach (var k in PlayerPrefs.GetString(KeyList, "").Split('|')) if (k.Length > 0) keys.Add(k);
        }

        static void Track(string k, bool changed)
        {
            if (Local(k)) return;
            Load();
            if (keys.Add(k)) listDirty = true;
            if (changed) Dirty = true;
        }

        public static bool HasKey(string k) => PlayerPrefs.HasKey(k);
        public static int GetInt(string k, int d = 0) { if (PlayerPrefs.HasKey(k)) Track(k, false); return PlayerPrefs.GetInt(k, d); }
        public static float GetFloat(string k, float d = 0f) { if (PlayerPrefs.HasKey(k)) Track(k, false); return PlayerPrefs.GetFloat(k, d); }
        public static string GetString(string k, string d = "") { if (PlayerPrefs.HasKey(k)) Track(k, false); return PlayerPrefs.GetString(k, d); }

        public static void SetInt(string k, int v) { bool ch = !PlayerPrefs.HasKey(k) || PlayerPrefs.GetInt(k) != v; PlayerPrefs.SetInt(k, v); Track(k, ch); }
        public static void SetFloat(string k, float v) { PlayerPrefs.SetFloat(k, v); Track(k, true); }
        public static void SetString(string k, string v) { bool ch = PlayerPrefs.GetString(k, null) != v; PlayerPrefs.SetString(k, v); Track(k, ch); }
        public static void DeleteKey(string k) { PlayerPrefs.DeleteKey(k); Load(); if (keys.Remove(k)) { listDirty = true; Dirty = true; } }

        public static void Save()
        {
            if (listDirty) { PlayerPrefs.SetString(KeyList, string.Join("|", keys)); listDirty = false; }
            PlayerPrefs.Save();
        }

        /// <summary>Registers keys written by versions before 0.5 (they were never tracked).</summary>
        public static void Scan()
        {
            if (PlayerPrefs.GetInt("cloud_scanned", 0) == 1) return;
            var c = new List<string>
            {
                "snd", "eng", "vib", "cam", "tut", "coins", "best", "runs", "total_m", "car", "driver", "driver_id", "plate",
                "own_glow", "steer", "lefty", "daily_last", "daily_streak", "daily_key", "daily_best", "daily_done", "daily_gkey", "daily_gbest", "daily_prev_key", "daily_prev_best", "daily_rew_key", "week_key", "week_best",
                "ghost_mine", "m_init", "m_done",
            };
            for (int i = 0; i < 40; i++)
            {
                c.Add("up_" + i); c.Add("car_" + i); c.Add("paint_" + i); c.Add("paintsel_" + i); c.Add("mast_" + i); c.Add("trip_" + i);
                c.Add("m_kind_" + i); c.Add("m_tier_" + i); c.Add("m_prog_" + i);
                foreach (var kind in new[] { "rim", "rimc", "spoiler", "livery", "num", "sec", "glow", "decal" })
                {
                    c.Add("look_" + i + "_" + kind); c.Add("own_" + kind + i);
                }
            }
            foreach (var s in new[] { "cockpit_m", "coins", "dailies", "escapes", "fuel", "gaveway", "ghostwins", "honks", "km", "looks", "near",
                                      "night_m", "overtake", "pits", "power", "rain_m", "roadworks", "shieldsave", "smash", "testdrive", "tunnels",
                                      "twoway", "best", "near_run" })
                c.Add("st_" + s);
            for (int b = 0; b < 8; b++) c.Add("st_biome_" + b);
            foreach (var a in Achievements.All) { c.Add("ach_" + a.id); c.Add("st_" + a.key); }
            foreach (var k in c) if (PlayerPrefs.HasKey(k)) Track(k, false);
            PlayerPrefs.SetInt("cloud_scanned", 1);
            Dirty = true;
            Save();
        }

        // ---------- export / import ----------

        static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s ?? ""));
        static string UnB64(string s) { try { return Encoding.UTF8.GetString(Convert.FromBase64String(s)); } catch { return ""; } }

        /// <summary>The whole save as text: one line per key ("i" int, "f" float, "s" string in base64).</summary>
        public static string Export()
        {
            Load();
            var sb = new StringBuilder("HWSAVE1\n");
            foreach (var k in keys)
            {
                if (!PlayerPrefs.HasKey(k) || k.IndexOf('\t') >= 0 || k.IndexOf('\n') >= 0) continue;
                // PlayerPrefs can't tell us the type: an int, float or string key returns its default for the others
                const int Probe = int.MinValue + 7;
                int iv = PlayerPrefs.GetInt(k, Probe);
                if (iv != Probe) { sb.Append("i\t").Append(k).Append('\t').Append(iv).Append('\n'); continue; }
                float fv = PlayerPrefs.GetFloat(k, float.NaN);
                if (!float.IsNaN(fv)) { sb.Append("f\t").Append(k).Append('\t').Append(fv.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append('\n'); continue; }
                sb.Append("s\t").Append(k).Append('\t').Append(B64(PlayerPrefs.GetString(k, ""))).Append('\n');
            }
            return sb.ToString();
        }

        /// <summary>Reads a few headline numbers from an exported save (for the restore dialog).</summary>
        public static int PeekInt(string data, string key)
        {
            foreach (var line in data.Split('\n'))
            {
                var p = line.Split('\t');
                if (p.Length == 3 && p[0] == "i" && p[1] == key && int.TryParse(p[2], out int v)) return v;
            }
            return 0;
        }

        public static bool Valid(string data) => data != null && data.StartsWith("HWSAVE1\n", StringComparison.Ordinal);

        /// <summary>Replaces this phone's progress with an exported save.</summary>
        public static void Import(string data)
        {
            if (!Valid(data)) return;
            Load();
            foreach (var k in new List<string>(keys)) PlayerPrefs.DeleteKey(k);
            keys.Clear();
            foreach (var line in data.Split('\n'))
            {
                var p = line.Split('\t');
                if (p.Length != 3 || Local(p[1])) continue;
                if (p[0] == "i" && int.TryParse(p[2], out int iv)) PlayerPrefs.SetInt(p[1], iv);
                else if (p[0] == "f" && float.TryParse(p[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float fv)) PlayerPrefs.SetFloat(p[1], fv);
                else if (p[0] == "s") PlayerPrefs.SetString(p[1], UnB64(p[2]));
                else continue;
                keys.Add(p[1]);
            }
            listDirty = true;
            Dirty = false;
            PlayerPrefs.SetInt("cloud_scanned", 1);
            Save();
        }
    }
}
