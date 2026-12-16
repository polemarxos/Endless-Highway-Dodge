using System;
using UnityEngine;

namespace Highway
{
    public enum Fest { None, Christmas, Easter, Valentine, Halloween, LunarNewYear, Summer }

    /// <summary>
    /// Seasonal events (0.8): Orthodox Christmas, Orthodox Easter, Valentine's Day, Halloween, Chinese New Year and summer.
    /// While one is on, the roadside is decorated and driving 10 km earns its paint.
    /// </summary>
    public static class Festival
    {
        public static Fest? Force;   // screenshots: a chosen event, or none

        static readonly DateTime[] LunarNewYear =
        {
            new DateTime(2026, 2, 17), new DateTime(2027, 2, 6), new DateTime(2028, 1, 26), new DateTime(2029, 2, 13), new DateTime(2030, 2, 3),
            new DateTime(2031, 1, 23), new DateTime(2032, 2, 11), new DateTime(2033, 1, 31), new DateTime(2034, 2, 19), new DateTime(2035, 2, 8),
        };

        /// <summary>Orthodox Easter Sunday (Meeus' Julian algorithm, moved to the Gregorian calendar).</summary>
        public static DateTime OrthodoxEaster(int y)
        {
            int a = y % 4, b = y % 7, c = y % 19;
            int d = (19 * c + 15) % 30, e = (2 * a + 4 * b - d + 34) % 7;
            int month = (d + e + 114) / 31, day = (d + e + 114) % 31 + 1;
            return new DateTime(y, month, day).AddDays(13);
        }

        public static Fest On(DateTime t)
        {
            var d = t.Date;
            int y = d.Year;
            // Christmas: 15 Dec to 8 Jan (covers 25 Dec and Orthodox Christmas on 7 Jan)
            if ((d.Month == 12 && d.Day >= 15) || (d.Month == 1 && d.Day <= 8)) return Fest.Christmas;
            var e = OrthodoxEaster(y);
            if (d >= e.AddDays(-7) && d <= e.AddDays(7)) return Fest.Easter;
            if (d.Month == 2 && d.Day >= 7 && d.Day <= 15) return Fest.Valentine;
            if ((d.Month == 10 && d.Day >= 24) || (d.Month == 11 && d.Day == 1)) return Fest.Halloween;
            foreach (var n in LunarNewYear)
                if (d >= n.AddDays(-2) && d <= n.AddDays(12)) return Fest.LunarNewYear;
            if ((d.Month == 6 && d.Day >= 21) || d.Month == 7 || d.Month == 8) return Fest.Summer;
            return Fest.None;
        }

        public static Fest Current => Force ?? On(DateTime.Now);

        /// <summary>What the road is decorated for: the event on now, or on the title screen your chosen title theme.</summary>
        public static Fest World = Fest.None;
        public static void SetWorld(bool title) => World = title && Cosmetics.Theme > 0 && Force == null ? (Fest)Cosmetics.Theme : Current;

        public static string Name(Fest f) => f switch
        {
            Fest.Christmas => "Christmas",
            Fest.Easter => "Easter",
            Fest.Valentine => "Valentine's Day",
            Fest.Halloween => "Halloween",
            Fest.LunarNewYear => "Chinese New Year",
            Fest.Summer => "Summer",
            _ => "",
        };

        public static string IconOf(Fest f) => f switch
        {
            Fest.Christmas => "tree", Fest.Easter => "egg", Fest.Valentine => "heart", Fest.Halloween => "pumpkin",
            Fest.LunarNewYear => "lantern", Fest.Summer => "sun", _ => "star",
        };

        public static Color ColorOf(Fest f) => f switch
        {
            Fest.Christmas => Pal.H("E53935"), Fest.Easter => Pal.H("D81B1B"), Fest.Valentine => Pal.H("FF5AA5"),
            Fest.Halloween => Pal.H("FF7A1A"), Fest.LunarNewYear => Pal.H("E0B000"), Fest.Summer => Pal.H("00B4D8"), _ => Color.white,
        };


        /// <summary>This year's event key, so the 10 km starts again next year.</summary>
        static string Key(Fest f) => "fest_" + (int)f + "_" + (f == Fest.Christmas && DateTime.Now.Month == 1 ? DateTime.Now.Year - 1 : DateTime.Now.Year);

        public static int Driven(Fest f) => Prefs.GetInt(Key(f), 0);
        public static void SetDriven(Fest f, int m) { Prefs.SetInt(Key(f), m); Prefs.Save(); }   // screenshots

        /// <summary>Adds a run's distance to the event track. Returns the items just earned.</summary>
        public static System.Collections.Generic.List<string> AddRun(int metres)
        {
            var f = Current;
            if (f == Fest.None || Force.HasValue || metres <= 0) return new System.Collections.Generic.List<string>();
            Prefs.SetInt(Key(f), Driven(f) + metres);
            Prefs.Save();
            return Cosmetics.Sync(f);
        }

        /// <summary>A little light tint over the scene while the event is on.</summary>
        public static Color Tint(Fest f) => f switch
        {
            Fest.Christmas => new Color(1f, 0.97f, 0.95f), Fest.Valentine => new Color(1f, 0.95f, 0.97f),
            Fest.Halloween => new Color(1f, 0.93f, 0.85f), Fest.LunarNewYear => new Color(1f, 0.95f, 0.9f),
            Fest.Summer => new Color(1f, 0.99f, 0.93f), _ => Color.white,
        };
    }

    public partial class World
    {
        static float Rnd(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        /// <summary>Seasonal roadside decorations for one road piece.</summary>
        static void Decorate(MB mb, MB gb, System.Random r, float roadW, float L, Fest f, Region rg, int v)
        {
            if (f == Fest.None) return;
            float half = L * 0.5f, x0 = roadW * 0.5f + 2.6f;
            // Harbour City has the quay on the left: keep decorations to the right there
            bool leftOk = rg != Region.HarbourCity && rg != Region.GoldCoast;
            switch (f)
            {
                case Fest.Christmas:
                    // decorated trees and strings of lights on poles
                    for (int k = 0; k < 2; k++)
                    {
                        int sd = k == 0 || !leftOk ? 1 : -1;
                        float z = -half + 8f + k * 20f + Rnd(r, -2f, 2f), x = sd * (x0 + 3f + Rnd(r, 0f, 2f));
                        float s = Rnd(r, 1.1f, 1.4f);
                        Kit.PineTree(mb, Matrix4x4.TRS(new Vector3(x, 0, z), Quaternion.identity, Vector3.one * s), v * 7 + k);
                        Color[] bulbs = { new Color(1f, 0.2f, 0.2f, 0.25f), new Color(1f, 0.8f, 0.2f, 0.25f), new Color(0.3f, 0.6f, 1f, 0.25f), new Color(1f, 1f, 1f, 0.25f) };
                        for (int b = 0; b < 12; b++)
                        {
                            float h = Rnd(r, 1.4f, 5.4f) * s, a = Rnd(r, 0f, Mathf.PI * 2f), rad = (1f - (h / s - 1f) / 5.2f) * 1.6f * s + 0.15f;
                            Kit.Ball(mb, Matrix4x4.TRS(new Vector3(x + Mathf.Cos(a) * rad, h, z + Mathf.Sin(a) * rad), Quaternion.identity, Vector3.one * 0.22f), 6, bulbs[b % 4]);
                        }
                        Kit.Ball(mb, Matrix4x4.TRS(new Vector3(x, 7.6f * s, z), Quaternion.identity, Vector3.one * 0.34f), 6, new Color(1f, 0.85f, 0.2f, 0.2f)); // star
                    }
                    LightString(mb, gb, x0 - 1.2f, L, new[] { Pal.H("FF3030"), Pal.H("30D050"), Pal.H("FFC830"), Pal.H("4090FF") }, leftOk);
                    break;
                case Fest.Easter:
                    // red-dyed eggs and flowers in the grass
                    for (int k = 0; k < 7; k++)
                    {
                        int sd = (k % 2 == 0 || !leftOk) ? 1 : -1;
                        float z = Rnd(r, -half + 2f, half - 2f), x = sd * (x0 + Rnd(r, 0.5f, 6f));
                        mb.Mat(0.75f);
                        Kit.Ball(mb, Matrix4x4.TRS(new Vector3(x, 0.44f, z), Quaternion.Euler(0, 0, Rnd(r, -20f, 20f)), new Vector3(0.34f, 0.46f, 0.34f)), 10, k % 3 == 2 ? Pal.H("F3C623") : Pal.H("C8102E"));
                        mb.Mat(0.1f);
                        for (int fl = 0; fl < 4; fl++) Kit.Flower(mb, new Vector3(x + Rnd(r, -1.5f, 1.5f), 0, z + Rnd(r, -1.5f, 1.5f)), v * 31 + k * 5 + fl);
                    }
                    break;
                case Fest.Valentine:
                    // hearts on posts and pink balloons
                    for (int k = 0; k < 3; k++)
                    {
                        int sd = (k != 1 || !leftOk) ? 1 : -1;
                        float z = -half + 6f + k * 13f, x = sd * (x0 + 1.5f);
                        mb.Mat(0.3f, 0.6f);
                        Kit.Tube(mb, Matrix4x4.Translate(new Vector3(x, 0, z)), 6, 0.07f, 0.07f, 2.6f, Pal.H("D0D0D0"));
                        mb.Mat(0.6f);
                        Heart(mb, new Vector3(x, 3.3f, z), 0.9f, new Color(0.95f, 0.12f, 0.35f, 0.35f));
                        for (int b = 0; b < 3; b++)
                        {
                            var bp = new Vector3(x + sd * (1.6f + b * 0.7f), 3.4f + b * 0.5f, z + Rnd(r, -1f, 1f));
                            mb.Mat(0.05f);
                            Kit.Box(mb, Matrix4x4.Translate(new Vector3(bp.x, bp.y * 0.5f - 0.3f, bp.z)), new Vector3(0.02f, bp.y - 0.6f, 0.02f), Color.white);
                            mb.Mat(0.85f);
                            Kit.Ball(mb, Matrix4x4.TRS(bp, Quaternion.identity, new Vector3(0.38f, 0.46f, 0.38f)), 10, b % 2 == 0 ? Pal.H("FF5AA5") : Pal.H("FF2D55"));
                        }
                    }
                    break;
                case Fest.Halloween:
                    // glowing pumpkins along the verge, in twos and threes
                    for (int k = 0; k < 5; k++)
                    {
                        int sd = (k % 2 == 0 || !leftOk) ? 1 : -1;
                        float z = Rnd(r, -half + 3f, half - 3f), x = sd * (x0 + Rnd(r, 0.2f, 3f));
                        int n = 2 + r.Next(2);
                        for (int p = 0; p < n; p++)
                        {
                            var c = new Vector3(x + p * 0.9f * sd, 0, z + Rnd(r, -0.6f, 0.6f));
                            float s = Rnd(r, 0.7f, 1.1f);
                            Pumpkin(mb, gb, c, s, sd);
                        }
                    }
                    break;
                case Fest.LunarNewYear:
                    // strings of red lanterns
                    for (int k = 0; k < 3; k++)
                    {
                        foreach (int sd in leftOk ? new[] { -1, 1 } : new[] { 1 })
                        {
                            float z = -half + 4f + k * 13f + (sd < 0 ? 6f : 0f), x = sd * (x0 + 0.8f);
                            mb.Mat(0.4f);
                            Kit.Tube(mb, Matrix4x4.Translate(new Vector3(x, 0, z)), 6, 0.09f, 0.09f, 4.6f, Pal.H("7A1A10"));
                            Kit.Box(mb, Matrix4x4.Translate(new Vector3(x - sd * 0.5f, 4.55f, z)), new Vector3(1.2f, 0.1f, 0.1f), Pal.H("7A1A10"));
                            Lantern(mb, gb, new Vector3(x - sd * 0.9f, 3.7f, z), 0.85f);
                            Lantern(mb, gb, new Vector3(x - sd * 0.9f, 2.6f, z), 0.65f);
                        }
                    }
                    break;
                case Fest.Summer:
                    // sunflowers and beach balls
                    for (int k = 0; k < 6; k++)
                    {
                        int sd = (k % 2 == 0 || !leftOk) ? 1 : -1;
                        float z = Rnd(r, -half + 2f, half - 2f), x = sd * (x0 + Rnd(r, 1f, 6f));
                        if (k % 3 == 2)
                        {
                            mb.Mat(0.85f);
                            Kit.Ball(mb, Matrix4x4.TRS(new Vector3(x, 0.45f, z), Quaternion.identity, Vector3.one * 0.45f), 10, Pal.H("FF3B30"));
                            Kit.Tube(mb, Matrix4x4.Translate(new Vector3(x, 0.32f, z)), 12, 0.455f, 0.455f, 0.26f, Color.white, false);
                            Kit.Ball(mb, Matrix4x4.TRS(new Vector3(x, 0.89f, z), Quaternion.identity, Vector3.one * 0.09f), 6, Pal.H("2F80ED"));
                            continue;
                        }
                        for (int fl = 0; fl < 3; fl++) Sunflower(mb, new Vector3(x + fl * 0.8f, 0, z + Rnd(r, -0.5f, 0.5f)), Rnd(r, 1.6f, 2.4f), sd);
                    }
                    break;
            }
            mb.Mat(0.1f);
        }

        /// <summary>Bulbs strung between short poles along the verge.</summary>
        static void LightString(MB mb, MB gb, float x0, float L, Color[] cols, bool left)
        {
            float half = L * 0.5f;
            foreach (int sd in left ? new[] { -1, 1 } : new[] { 1 })
            {
                float x = sd * x0;
                mb.Mat(0.3f, 0.5f);
                for (int p = 0; p < 2; p++) Kit.Tube(mb, Matrix4x4.Translate(new Vector3(x, 0, -half + p * L * 0.5f + (sd < 0 ? L * 0.25f : 0f))), 6, 0.06f, 0.05f, 2.4f, Pal.H("3A3A3A"));
                mb.Mat(0.2f);
                float z0 = -half + (sd < 0 ? L * 0.25f : 0f);
                for (int seg = 0; seg < 2; seg++)
                    for (int b = 0; b < 9; b++)
                    {
                        float t = (b + 0.5f) / 9f, z = z0 + seg * L * 0.5f + t * L * 0.5f;
                        float y = 2.35f - Mathf.Sin(t * Mathf.PI) * 0.55f;
                        var c = cols[(b + seg) % cols.Length];
                        Kit.Ball(mb, Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.identity, Vector3.one * 0.11f), 5, new Color(c.r, c.g, c.b, 0.2f));
                        // a soft halo at night
                        var h = new Vector3(x, y, z);
                        Color hc = new Color(c.r, c.g, c.b, 0.35f), h0 = new Color(c.r, c.g, c.b, 0f);
                        for (int q = 0; q < 6; q++)
                        {
                            float a0 = q * Mathf.PI / 3f, a1 = (q + 1) * Mathf.PI / 3f;
                            gb.TriC(h, h + new Vector3(0, Mathf.Cos(a0) * 0.35f, Mathf.Sin(a0) * 0.35f), h + new Vector3(0, Mathf.Cos(a1) * 0.35f, Mathf.Sin(a1) * 0.35f), hc, h0, h0);
                        }
                    }
            }
            mb.Mat(0.1f);
        }

        static void Heart(MB mb, Vector3 c, float s, Color col)
        {
            // two lobes and a point, facing the road (flat in x)
            Kit.Ball(mb, Matrix4x4.TRS(c + new Vector3(0, 0.15f * s, -0.27f * s), Quaternion.identity, new Vector3(0.14f, 0.32f, 0.32f) * s), 10, col);
            Kit.Ball(mb, Matrix4x4.TRS(c + new Vector3(0, 0.15f * s, 0.27f * s), Quaternion.identity, new Vector3(0.14f, 0.32f, 0.32f) * s), 10, col);
            Kit.Box(mb, Matrix4x4.TRS(c + new Vector3(0, -0.22f * s, 0), Quaternion.Euler(45f, 0, 0), new Vector3(0.26f, 0.44f, 0.44f) * s), Vector3.one, col);
        }

        static void Pumpkin(MB mb, MB gb, Vector3 c, float s, int sd)
        {
            mb.Mat(0.35f);
            for (int l = 0; l < 6; l++)
            {
                float a = l * Mathf.PI / 3f;
                Kit.Ball(mb, Matrix4x4.TRS(c + new Vector3(Mathf.Cos(a) * 0.15f * s, 0.32f * s, Mathf.Sin(a) * 0.15f * s), Quaternion.identity, new Vector3(0.24f, 0.32f, 0.24f) * s), 8, Pal.H("E8701A"));
            }
            Kit.Tube(mb, Matrix4x4.Translate(c + new Vector3(0, 0.6f * s, 0)), 5, 0.06f * s, 0.04f * s, 0.22f * s, Pal.H("4E5B21"));
            // a glowing carved face toward the road
            Color face = new Color(1f, 0.75f, 0.2f, 0.12f);
            float fx = c.x - sd * 0.39f * s;
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(fx, 0.5f * s, c.z - 0.13f * s)), new Vector3(0.04f, 0.1f * s, 0.1f * s), face);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(fx, 0.5f * s, c.z + 0.13f * s)), new Vector3(0.04f, 0.1f * s, 0.1f * s), face);
            Kit.Box(mb, Matrix4x4.Translate(new Vector3(fx, 0.3f * s, c.z)), new Vector3(0.04f, 0.07f * s, 0.32f * s), face);
            var h = new Vector3(fx - sd * 0.05f, 0.4f * s, c.z);
            Color hc = new Color(1f, 0.6f, 0.15f, 0.3f), h0 = new Color(1f, 0.6f, 0.15f, 0f);
            for (int q = 0; q < 8; q++)
            {
                float a0 = q * Mathf.PI / 4f, a1 = (q + 1) * Mathf.PI / 4f;
                gb.TriC(h, h + new Vector3(0, Mathf.Cos(a0) * 0.8f * s, Mathf.Sin(a0) * 0.8f * s), h + new Vector3(0, Mathf.Cos(a1) * 0.8f * s, Mathf.Sin(a1) * 0.8f * s), hc, h0, h0);
            }
            mb.Mat(0.1f);
        }

        static void Lantern(MB mb, MB gb, Vector3 c, float s)
        {
            mb.Mat(0.5f);
            Kit.Ball(mb, Matrix4x4.TRS(c, Quaternion.identity, new Vector3(0.38f, 0.31f, 0.38f) * s), 10, new Color(0.9f, 0.08f, 0.06f, 0.3f));
            mb.Mat(0.6f, 0.8f);
            Kit.Tube(mb, Matrix4x4.Translate(c + new Vector3(0, 0.26f * s, 0)), 8, 0.2f * s, 0.2f * s, 0.08f * s, Pal.H("E0B000"));
            Kit.Tube(mb, Matrix4x4.Translate(c + new Vector3(0, -0.34f * s, 0)), 8, 0.2f * s, 0.2f * s, 0.08f * s, Pal.H("E0B000"));
            Kit.Box(mb, Matrix4x4.Translate(c + new Vector3(0, -0.52f * s, 0)), new Vector3(0.04f, 0.3f * s, 0.04f), Pal.H("E0B000"));
            Kit.Box(mb, Matrix4x4.Translate(c + new Vector3(0, 0.45f * s, 0)), new Vector3(0.02f, 0.3f * s, 0.02f), Pal.H("5A1A10"));
            Color hc = new Color(1f, 0.3f, 0.15f, 0.3f), h0 = new Color(1f, 0.3f, 0.15f, 0f);
            for (int q = 0; q < 8; q++)
            {
                float a0 = q * Mathf.PI / 4f, a1 = (q + 1) * Mathf.PI / 4f;
                gb.TriC(c, c + new Vector3(0, Mathf.Cos(a0) * 0.9f * s, Mathf.Sin(a0) * 0.9f * s), c + new Vector3(0, Mathf.Cos(a1) * 0.9f * s, Mathf.Sin(a1) * 0.9f * s), hc, h0, h0);
            }
            mb.Mat(0.1f);
        }

        static void Sunflower(MB mb, Vector3 p, float h, int sd)
        {
            mb.Mat(0.15f);
            Kit.Tube(mb, Matrix4x4.Translate(p), 5, 0.05f, 0.04f, h, Pal.H("4C8A2A"));
            Kit.Box(mb, Matrix4x4.TRS(p + new Vector3(0, h * 0.5f, 0.15f), Quaternion.Euler(30f, 0, 0), Vector3.one), new Vector3(0.05f, 0.25f, 0.4f), Pal.H("4C8A2A"));
            var head = p + new Vector3(-sd * 0.08f, h, 0);
            var rot = Quaternion.Euler(0, 0, sd * 90f);
            Kit.Cone(mb, Matrix4x4.TRS(head, rot, Vector3.one), 12, 0.42f, 0.42f, 0.05f, Pal.H("FFC21A"), 0.15f, 3);
            Kit.Cone(mb, Matrix4x4.TRS(head - new Vector3(sd * 0.04f, 0, 0), rot, Vector3.one), 10, 0.2f, 0.2f, 0.06f, Pal.H("5A3A14"), 0.1f, 5);
            mb.Mat(0.1f);
        }
    }
}
