using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// Seasonal cosmetics: 25 per event, earned on the event track (one every 2 km driven while the event is on)
    /// and kept for good. Per event: 4 paints, 3 liveries, 3 rim colours, 3 underglows, 3 light trails,
    /// 4 roof toppers, 2 number plates, 2 horns and a title-screen theme.
    /// </summary>
    public static class Cosmetics
    {
        public enum Kind { Paint, Livery, Rim, Glow, Trail, Topper, Plate, Horn, Theme }
        public const int PerEvent = 25, Events = 6, StepMetres = 2000;
        public const int FirstNewPaint = 27;                // 3 more paints per event after the 6 original event paints
        public const int FirstRim = 5, FirstGlow = 6;       // after the regular rim colours / glow colours

        public struct Item
        {
            public Fest fest; public int slot; public Kind kind; public int k; // k = n-th item of this kind in the event
            public string name; public Color a, b, c;
        }

        // the order of the track: varied from the first reward, the theme last
        static readonly Kind[] Track =
        {
            Kind.Paint, Kind.Rim, Kind.Topper, Kind.Glow, Kind.Plate, Kind.Livery, Kind.Paint, Kind.Horn, Kind.Trail, Kind.Topper,
            Kind.Rim, Kind.Livery, Kind.Paint, Kind.Glow, Kind.Trail, Kind.Topper, Kind.Plate, Kind.Rim, Kind.Horn, Kind.Livery,
            Kind.Glow, Kind.Paint, Kind.Trail, Kind.Topper, Kind.Theme,
        };

        static Color H(string h) => Pal.H(h);

        // ---------- the catalogue (index 0..5 = Christmas, Easter, Valentine's, Halloween, Chinese New Year, Summer) ----------

        static readonly string[][] PaintNames =
        {
            new[] { "Holly Red", "Pine Green", "Snow White", "Tinsel Gold" },
            new[] { "Easter Red", "Spring Lilac", "Daffodil", "Olive Branch" },
            new[] { "Valentine Pink", "Rose Red", "Blush", "Chocolate" },
            new[] { "Pumpkin", "Witch Purple", "Midnight Black", "Slime Green" },
            new[] { "Lucky Gold", "Lantern Red", "Jade", "Peony Pink" },
            new[] { "Lagoon", "Coral", "Sunshine", "Seafoam" },
        };
        static readonly string[][] NewPaints =
        {
            new[] { "1E6B3A", "F4F7FA", "D9B23C" },
            new[] { "B39DDB", "F7D046", "7A8B3A" },
            new[] { "C2185B", "F8BBD0", "5D3A2E" },
            new[] { "5E2B7E", "151318", "7CC242" },
            new[] { "C8102E", "00A36C", "E85D8C" },
            new[] { "FF6F61", "FFD23F", "7FE0C4" },
        };
        static readonly string[][] RimNames =
        {
            new[] { "Candy Red", "Frost Silver", "Pine" }, new[] { "Egg Red", "Pastel Lilac", "Spring Green" },
            new[] { "Rose Gold", "Ruby", "Pearl" }, new[] { "Bone", "Pumpkin", "Toxic" },
            new[] { "Gold Coin", "Red Lacquer", "Jade" }, new[] { "Seashell", "Surf Blue", "Sunset Orange" },
        };
        static readonly string[][] RimCols =
        {
            new[] { "D11F2E", "DCE6EE", "1F5E3A" }, new[] { "C8102E", "C5B3E6", "8BC34A" },
            new[] { "E0A899", "B0103A", "F2E6EA" }, new[] { "EDE3C8", "FF7A1A", "8CFF3F" },
            new[] { "E0B000", "B71C1C", "00A36C" }, new[] { "F4E2C8", "1E9BD7", "FF8C42" },
        };
        static readonly string[][] GlowNames =
        {
            new[] { "Ice Blue", "Holly Red", "Fairy Gold" }, new[] { "Candle Gold", "Lilac", "Spring Green" },
            new[] { "Hot Pink", "Rose", "Love Red" }, new[] { "Ghost Green", "Pumpkin Glow", "Witch Purple" },
            new[] { "Lantern Red", "Gold Glow", "Jade Glow" }, new[] { "Lagoon Glow", "Sunset Glow", "Palm Glow" },
        };
        static readonly string[][] GlowCols =
        {
            new[] { "8FD8FF", "FF2840", "FFD25A" }, new[] { "FFC94A", "CBA6FF", "7CFF7A" },
            new[] { "FF2E93", "FF6F91", "FF1744" }, new[] { "7DFF4A", "FF7A1A", "A64DFF" },
            new[] { "FF2A1A", "FFC21A", "1AFFB0" }, new[] { "00E5FF", "FF8C42", "4CFF6A" },
        };
        static readonly string[][] TrailNames =
        {
            new[] { "Northern Lights", "Candy Cane", "Starlight" }, new[] { "Candlelight", "Blossom", "Meadow" },
            new[] { "Cupid", "Ruby Trail", "Lilac Love" }, new[] { "Ectoplasm", "Ember", "Spell" },
            new[] { "Dragon Fire", "Gold Dust", "Jade Mist" }, new[] { "Wave", "Sunset Trail", "Sunbeam" },
        };
        static readonly string[][] TrailCols =
        {
            new[] { "39FFB0", "FF3355", "FFF2B0" }, new[] { "FFD27A", "FFB3D1", "9BFF8A" },
            new[] { "FF7AB8", "FF2D55", "D59BFF" }, new[] { "80FF6A", "FF6A1A", "C070FF" },
            new[] { "FF4A1A", "FFD54A", "3AFFC0" }, new[] { "3AD7FF", "FF7A4A", "FFE14A" },
        };
        public static readonly string[][] TopperNames =
        {
            new[] { "Santa Hat", "Reindeer Antlers", "Christmas Tree", "Gift Box" },
            new[] { "Bunny Ears", "Red Egg", "Flower Pot", "Chick" },
            new[] { "Big Heart", "Cupid's Arrow", "Red Rose", "Heart Balloons" },
            new[] { "Jack-o'-Lantern", "Witch Hat", "Little Ghost", "Bat Wings" },
            new[] { "Red Lantern", "Dragon Horns", "Gold Ingot", "Firecrackers" },
            new[] { "Surfboard", "Beach Umbrella", "Beach Ball", "Swim Ring" },
        };
        // plate: background, text, frame
        static readonly string[][] PlateNames = { new[] { "Snowflake Plate", "North Pole Plate" }, new[] { "Red Egg Plate", "Spring Plate" }, new[] { "Sweetheart Plate", "Love Letter Plate" }, new[] { "Haunted Plate", "Graveyard Plate" }, new[] { "Fortune Plate", "Jade Plate" }, new[] { "Beach Plate", "Tropical Plate" } };
        static readonly string[][][] PlateCols =
        {
            new[] { new[] { "F4F7FA", "C62828", "1E6B3A" }, new[] { "C62828", "FFFFFF", "D9B23C" } },
            new[] { new[] { "C8102E", "FFFFFF", "D9B23C" }, new[] { "FFF6C9", "33691E", "8BC34A" } },
            new[] { new[] { "FFE4EE", "C2185B", "FF5AA5" }, new[] { "C2185B", "FFFFFF", "F8BBD0" } },
            new[] { new[] { "1B1424", "FF7A1A", "5E2B7E" }, new[] { "6B6B6B", "EDE3C8", "2A2A2A" } },
            new[] { new[] { "C8102E", "E0B000", "E0B000" }, new[] { "0B6E4F", "FFFFFF", "E0B000" } },
            new[] { new[] { "FFE9B0", "1E6FA8", "00B4D8" }, new[] { "00B4D8", "FFFFFF", "FF6F61" } },
        };
        // livery: pattern (1 stripes, 2 side stripe, 3 flames, 4 two-tone roof, 6 dots) and colours
        static readonly string[][] LiveryNames = { new[] { "Candy Cane", "Snowfall", "Holly Roof" }, new[] { "Red Egg Stripe", "Spring Dots", "Lily Stripes" }, new[] { "Sweetheart Dots", "Cupid Stripe", "Rose Flames" }, new[] { "Ghost Flames", "Pumpkin Stripes", "Bat Night" }, new[] { "Dragon Flames", "Lucky Stripes", "Firecracker Dots" }, new[] { "Surf Stripe", "Sunset Flames", "Beach Dots" } };
        static readonly int[][] LiveryPattern = { new[] { 1, 6, 4 }, new[] { 2, 6, 1 }, new[] { 6, 2, 3 }, new[] { 3, 1, 4 }, new[] { 3, 1, 6 }, new[] { 2, 3, 6 } };
        static readonly string[][][] LiveryCols =
        {
            new[] { new[] { "E02030" }, new[] { "FFFFFF" }, new[] { "1E6B3A" } },
            new[] { new[] { "C8102E" }, new[] { "CBB6F0" }, new[] { "FFFFFF" } },
            new[] { new[] { "FF5AA5" }, new[] { "FF8FC0" }, new[] { "C2185B", "FF5AA5", "F8BBD0" } },
            new[] { new[] { "2E7D32", "7CFF4A", "D6FFB0" }, new[] { "FF7A1A" }, new[] { "151318" } },
            new[] { new[] { "B71C1C", "E0B000", "FFE58A" }, new[] { "E0B000" }, new[] { "E02020" } },
            new[] { new[] { "00B4D8" }, new[] { "FF5A3C", "FF8C42", "FFD23F" }, new[] { "FFD23F" } },
        };
        static readonly string[][] HornNames = { new[] { "Jingle Bells Horn", "Sleigh Bells Horn" }, new[] { "Church Bells Horn", "Cuckoo Horn" }, new[] { "Kiss Chime Horn", "Love Song Horn" }, new[] { "Spooky Organ Horn", "Ghost Wail Horn" }, new[] { "Gong Horn", "Firecracker Horn" }, new[] { "Ice Cream Van Horn", "Ship Horn" } };
        static readonly string[] ThemeNames = { "Winter Wonderland Theme", "Spring Morning Theme", "Love Lane Theme", "Haunted Highway Theme", "Lantern Festival Theme", "Endless Summer Theme" };

        // ---------- derived tables ----------

        /// <summary>Event paint colours, in paint-index order from FirstNewPaint.</summary>
        public static Color[] ExtraPaints()
        {
            var l = new List<Color>();
            for (int e = 0; e < Events; e++) foreach (var h in NewPaints[e]) l.Add(H(h));
            return l.ToArray();
        }
        public static Color[] ExtraRims() { var l = new List<Color>(); for (int e = 0; e < Events; e++) foreach (var h in RimCols[e]) l.Add(H(h)); return l.ToArray(); }
        public static Color[] ExtraGlows() { var l = new List<Color>(); for (int e = 0; e < Events; e++) foreach (var h in GlowCols[e]) l.Add(H(h)); return l.ToArray(); }

        public static int PaintIndex(int e, int k) => k == 0 ? Cars.FirstEventPaint + e : FirstNewPaint + e * 3 + k - 1;
        public static bool IsEventPaint(int p) => p >= Cars.FirstEventPaint;

        static Item[] all;
        public static Item[] All
        {
            get
            {
                if (all != null) return all;
                var l = new List<Item>();
                for (int e = 0; e < Events; e++)
                {
                    var count = new Dictionary<Kind, int>();
                    for (int s = 0; s < PerEvent; s++)
                    {
                        var kind = Track[s];
                        count.TryGetValue(kind, out int k);
                        count[kind] = k + 1;
                        var it = new Item { fest = (Fest)(e + 1), slot = s, kind = kind, k = k };
                        switch (kind)
                        {
                            case Kind.Paint: it.name = PaintNames[e][k] + " Paint"; it.a = Cars.Paints[PaintIndex(e, k)]; break;
                            case Kind.Rim: it.name = RimNames[e][k] + " Rims"; it.a = H(RimCols[e][k]); break;
                            case Kind.Glow: it.name = GlowNames[e][k] + " Underglow"; it.a = H(GlowCols[e][k]); break;
                            case Kind.Trail: it.name = TrailNames[e][k] + " Trail"; it.a = H(TrailCols[e][k]); break;
                            case Kind.Topper: it.name = TopperNames[e][k]; it.a = Festival.ColorOf((Fest)(e + 1)); break;
                            case Kind.Plate: it.name = PlateNames[e][k]; it.a = H(PlateCols[e][k][0]); it.b = H(PlateCols[e][k][1]); it.c = H(PlateCols[e][k][2]); break;
                            case Kind.Livery:
                                it.name = LiveryNames[e][k] + " Livery";
                                var lc = LiveryCols[e][k];
                                it.a = H(lc[0]); it.b = lc.Length > 1 ? H(lc[1]) : it.a; it.c = lc.Length > 2 ? H(lc[2]) : it.a;
                                break;
                            case Kind.Horn: it.name = HornNames[e][k]; it.a = Festival.ColorOf((Fest)(e + 1)); break;
                            case Kind.Theme: it.name = ThemeNames[e]; it.a = Festival.ColorOf((Fest)(e + 1)); break;
                        }
                        l.Add(it);
                    }
                }
                return all = l.ToArray();
            }
        }

        public static Item Get(Fest f, int slot) => All[((int)f - 1) * PerEvent + slot];

        // ---------- the track ----------

        // ownership is read every frame by the screens: cache it (Invalidate after changing the prefs directly)
        static bool[] owned;
        public static void Invalidate() => owned = null;
        public static bool Owned(Fest f, int slot)
        {
            if (f == Fest.None) return false;
            if (owned == null)
            {
                owned = new bool[Events * PerEvent];
                for (int i = 0; i < owned.Length; i++) owned[i] = Prefs.GetInt("evi_" + (i / PerEvent + 1) + "_" + (i % PerEvent), 0) == 1;
            }
            return owned[((int)f - 1) * PerEvent + slot];
        }
        public static int OwnedCount(Fest f) { int n = 0; for (int s = 0; s < PerEvent; s++) if (Owned(f, s)) n++; return n; }
        public static int Earned(Fest f) => Mathf.Min(PerEvent, Festival.Driven(f) / StepMetres);

        /// <summary>Gives every item the event distance has reached. Returns the names of new ones.</summary>
        public static List<string> Sync(Fest f)
        {
            var got = new List<string>();
            if (f == Fest.None) return got;
            int n = Earned(f);
            for (int s = 0; s < n; s++)
            {
                if (Owned(f, s)) continue;
                Prefs.SetInt("evi_" + (int)f + "_" + s, 1);
                owned = null;
                var it = Get(f, s);
                if (it.kind == Kind.Paint) Save.OwnPaint(PaintIndex((int)f - 1, it.k));
                got.Add(it.name);
            }
            if (got.Count > 0) Prefs.Save();
            return got;
        }

        // ---------- equipping ----------

        public static int LiveryValue(Fest f, int k) => 100 + (int)f * 10 + k;
        public static int RimValue(Fest f, int k) => FirstRim + ((int)f - 1) * 3 + k;
        public static int GlowValue(Fest f, int k) => FirstGlow + ((int)f - 1) * 3 + k;
        public static int TrailValue(Fest f, int k) => 1 + ((int)f - 1) * 3 + k;
        public static int TopperValue(Fest f, int k) => 1 + ((int)f - 1) * 4 + k;
        public static int PlateValue(Fest f, int k) => 1 + ((int)f - 1) * 2 + k;
        public static int HornValue(Fest f, int k) => 1 + ((int)f - 1) * 2 + k;

        public static int HornStyle { get => Prefs.GetInt("horn_style", 0); set { Prefs.SetInt("horn_style", value); Prefs.Save(); } }
        public static int PlateStyle { get => Prefs.GetInt("plate_style", 0); set { Prefs.SetInt("plate_style", value); Prefs.Save(); } }
        public static int Theme { get => Prefs.GetInt("title_theme", 0); set { Prefs.SetInt("title_theme", value); Prefs.Save(); } }
        public static string HornClip => HornStyle > 0 ? "horn_e" + HornStyle : "horn";

        public static bool Equipped(int car, Item it)
        {
            int e = (int)it.fest - 1;
            switch (it.kind)
            {
                case Kind.Paint: return Save.Paint(car) == PaintIndex(e, it.k);
                case Kind.Livery: return Looks.Get(car, "livery") == LiveryValue(it.fest, it.k);
                case Kind.Rim: return Looks.Get(car, "rimc") == RimValue(it.fest, it.k);
                case Kind.Glow: return Looks.Get(car, "glow") == GlowValue(it.fest, it.k);
                case Kind.Trail: return Looks.Get(car, "trail") == TrailValue(it.fest, it.k);
                case Kind.Topper: return Looks.Get(car, "topper") == TopperValue(it.fest, it.k);
                case Kind.Plate: return PlateStyle == PlateValue(it.fest, it.k);
                case Kind.Horn: return HornStyle == HornValue(it.fest, it.k);
                default: return Theme == (int)it.fest;
            }
        }

        /// <summary>Puts an item on (or takes it off if it is already on).</summary>
        public static void Toggle(int car, Item it)
        {
            bool on = Equipped(car, it);
            int e = (int)it.fest - 1;
            switch (it.kind)
            {
                case Kind.Paint: Save.SetPaint(car, on ? -1 : PaintIndex(e, it.k)); break;
                case Kind.Livery: Looks.Set(car, "livery", on ? 0 : LiveryValue(it.fest, it.k)); break;
                case Kind.Rim: Looks.Set(car, "rimc", on ? 0 : RimValue(it.fest, it.k)); break;
                case Kind.Glow: Looks.Set(car, "glow", on ? 0 : GlowValue(it.fest, it.k)); break;
                case Kind.Trail: Looks.Set(car, "trail", on ? 0 : TrailValue(it.fest, it.k)); break;
                case Kind.Topper: Looks.Set(car, "topper", on ? 0 : TopperValue(it.fest, it.k)); break;
                case Kind.Plate: PlateStyle = on ? 0 : PlateValue(it.fest, it.k); break;
                case Kind.Horn: HornStyle = on ? 0 : HornValue(it.fest, it.k); break;
                case Kind.Theme: Theme = on ? 0 : (int)it.fest; break;
            }
        }

        /// <summary>An event livery as pattern + colours (or null for a regular livery).</summary>
        public static bool Livery(int value, out int pattern, out Color a, out Color b, out Color c)
        {
            pattern = 0; a = b = c = Color.white;
            if (value < 100) return false;
            int f = (value - 100) / 10, k = (value - 100) % 10;
            if (f < 1 || f > Events || k > 2) return false;
            pattern = LiveryPattern[f - 1][k];
            var lc = LiveryCols[f - 1][k];
            a = H(lc[0]); b = lc.Length > 1 ? H(lc[1]) : a; c = lc.Length > 2 ? H(lc[2]) : a;
            return true;
        }

        public static Color TrailColor(int value)
        {
            if (value <= 0) return Color.clear;
            int i = value - 1, e = i / 3, k = i % 3;
            return e < Events ? H(TrailCols[e][k]) : Color.clear;
        }

        public static bool Plate(out Color bg, out Color text, out Color frame)
        {
            bg = text = frame = Color.white;
            int v = PlateStyle;
            if (v <= 0) return false;
            int i = v - 1, e = i / 2, k = i % 2;
            if (e >= Events) return false;
            bg = H(PlateCols[e][k][0]); text = H(PlateCols[e][k][1]); frame = H(PlateCols[e][k][2]);
            return true;
        }

        public static string KindLabel(Kind k) => k switch
        {
            Kind.Paint => "PAINT", Kind.Livery => "LIVERY", Kind.Rim => "RIMS", Kind.Glow => "UNDERGLOW", Kind.Trail => "TRAIL",
            Kind.Topper => "ROOF", Kind.Plate => "PLATE", Kind.Horn => "HORN", _ => "THEME",
        };
        public static string KindIcon(Kind k) => k switch
        {
            Kind.Paint => "paint", Kind.Livery => "flag", Kind.Rim => "gear", Kind.Glow => "star", Kind.Trail => "bolt",
            Kind.Topper => "gift", Kind.Plate => "road", Kind.Horn => "sound", _ => "eye",
        };

        // ---------- roof toppers ----------

        /// <summary>Builds roof topper <paramref name="value"/> (1..24) around the origin (the roof's centre, y up, +z forward).</summary>
        public static void BuildTopper(MB mb, int value)
        {
            int i = value - 1, e = i / 4, k = i % 4;
            var I = Matrix4x4.identity;
            Matrix4x4 T(float x, float y, float z) => Matrix4x4.Translate(new Vector3(x, y, z));
            Matrix4x4 TRS(Vector3 p, Vector3 eul, Vector3 s) => Matrix4x4.TRS(p, Quaternion.Euler(eul), s);
            Color red = H("D32F2F"), white = H("F4F4F4"), gold = H("E0B000"), green = H("2E7D32"), brown = H("6D4C2F"), black = H("1A1A1A");
            mb.Mat(0.35f);
            switch (e * 4 + k)
            {
                case 0: // Santa hat
                    Kit.Tube(mb, I, 16, 0.42f, 0.42f, 0.12f, white);
                    Kit.Cone(mb, TRS(new Vector3(0, 0.1f, 0), new Vector3(-14, 0, 0), Vector3.one), 14, 0.38f, 0.05f, 0.62f, red, 0.05f, 2);
                    Kit.Ball(mb, Matrix4x4.TRS(new Vector3(0, 0.68f, -0.16f), Quaternion.identity, Vector3.one * 0.1f), 8, white);
                    break;
                case 1: // reindeer antlers
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        Kit.Tube(mb, TRS(new Vector3(sd * 0.3f, 0, 0), new Vector3(0, 0, -sd * 18), Vector3.one), 6, 0.04f, 0.03f, 0.55f, brown);
                        Kit.Tube(mb, TRS(new Vector3(sd * 0.36f, 0.26f, 0), new Vector3(0, 0, -sd * 60), Vector3.one), 6, 0.03f, 0.02f, 0.25f, brown);
                        Kit.Tube(mb, TRS(new Vector3(sd * 0.44f, 0.42f, 0), new Vector3(0, 0, -sd * 55), Vector3.one), 6, 0.025f, 0.02f, 0.2f, brown);
                    }
                    Kit.Ball(mb, Matrix4x4.TRS(new Vector3(0, 0.02f, 0.7f), Quaternion.identity, Vector3.one * 0.12f), 8, new Color(1f, 0.1f, 0.1f, 0.3f)); // a red nose up front
                    break;
                case 2: // Christmas tree with baubles and a star
                    Kit.Tube(mb, I, 6, 0.06f, 0.06f, 0.12f, brown);
                    for (int t = 0; t < 3; t++) Kit.Cone(mb, T(0, 0.1f + t * 0.2f, 0), 10, 0.42f - t * 0.11f, 0.05f, 0.34f, green, 0.08f, 3 + t);
                    for (int b = 0; b < 8; b++)
                    {
                        float a = b * 2.4f, hh = 0.16f + (b % 4) * 0.13f, rr = 0.36f - (b % 4) * 0.08f;
                        Kit.Ball(mb, Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * rr, hh, Mathf.Sin(a) * rr), Quaternion.identity, Vector3.one * 0.05f), 6, b % 2 == 0 ? new Color(1f, 0.2f, 0.2f, 0.3f) : new Color(1f, 0.85f, 0.2f, 0.3f));
                    }
                    Kit.Ball(mb, Matrix4x4.TRS(new Vector3(0, 0.82f, 0), Quaternion.identity, Vector3.one * 0.08f), 6, new Color(1f, 0.9f, 0.3f, 0.2f));
                    break;
                case 3: // gift box with a ribbon
                    Kit.Box(mb, T(0, 0.22f, 0), new Vector3(0.62f, 0.44f, 0.62f), red);
                    Kit.Box(mb, T(0, 0.225f, 0), new Vector3(0.64f, 0.45f, 0.12f), gold);
                    Kit.Box(mb, T(0, 0.225f, 0), new Vector3(0.12f, 0.45f, 0.64f), gold);
                    for (int sd = -1; sd <= 1; sd += 2) Kit.Ball(mb, Matrix4x4.TRS(new Vector3(sd * 0.1f, 0.5f, 0), Quaternion.Euler(0, 0, sd * 30), new Vector3(0.12f, 0.07f, 0.06f)), 8, gold);
                    break;
                case 4: // bunny ears
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        var m = TRS(new Vector3(sd * 0.16f, 0.34f, 0), new Vector3(0, 0, -sd * 10), new Vector3(0.1f, 0.36f, 0.04f));
                        Kit.Ball(mb, m, 10, white);
                        Kit.Ball(mb, TRS(new Vector3(sd * 0.16f, 0.34f, 0.025f), new Vector3(0, 0, -sd * 10), new Vector3(0.06f, 0.28f, 0.02f)), 10, H("F8BBD0"));
                    }
                    Kit.Tube(mb, I, 12, 0.24f, 0.24f, 0.05f, H("F8BBD0"));
                    break;
                case 5: // a giant red egg in a little stand
                    Kit.Tube(mb, I, 12, 0.2f, 0.24f, 0.1f, gold);
                    Kit.Ball(mb, Matrix4x4.TRS(new Vector3(0, 0.38f, 0), Quaternion.identity, new Vector3(0.26f, 0.36f, 0.26f)), 12, H("C8102E"));
                    Kit.Tube(mb, T(0, 0.36f, 0), 12, 0.262f, 0.262f, 0.04f, gold, false);
                    break;
                case 6: // flower pot
                    Kit.Tube(mb, I, 10, 0.2f, 0.26f, 0.26f, H("B5652F"));
                    Kit.Tube(mb, T(0, 0.25f, 0), 10, 0.25f, 0.25f, 0.02f, brown);
                    for (int fl = 0; fl < 5; fl++)
                    {
                        float a = fl * 1.26f, rr = fl == 0 ? 0f : 0.14f;
                        var p = new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr);
                        Kit.Tube(mb, T(p.x, 0.26f, p.z), 5, 0.012f, 0.012f, 0.24f, green);
                        Color pc = fl % 3 == 0 ? H("F7D046") : fl % 3 == 1 ? H("E57399") : H("B39DDB");
                        Kit.Ball(mb, Matrix4x4.TRS(new Vector3(p.x, 0.52f, p.z), Quaternion.identity, new Vector3(0.08f, 0.05f, 0.08f)), 8, pc);
                    }
                    break;
                case 7: // chick
                    Kit.Ball(mb, Matrix4x4.TRS(new Vector3(0, 0.2f, 0), Quaternion.identity, new Vector3(0.22f, 0.2f, 0.24f)), 12, H("FFD740"));
                    Kit.Ball(mb, Matrix4x4.TRS(new Vector3(0, 0.44f, -0.08f), Quaternion.identity, Vector3.one * 0.14f), 10, H("FFD740"));
                    Kit.Cone(mb, TRS(new Vector3(0, 0.44f, -0.21f), new Vector3(-90, 0, 0), Vector3.one), 6, 0.04f, 0f, 0.08f, H("FF8F00"), 0f, 1, false);
                    for (int sd = -1; sd <= 1; sd += 2) Kit.Ball(mb, Matrix4x4.TRS(new Vector3(sd * 0.06f, 0.48f, -0.19f), Quaternion.identity, Vector3.one * 0.022f), 6, black);
                    break;
                case 8: // big heart
                    Heart(mb, new Vector3(0, 0.36f, 0), 0.38f, H("E91E63"));
                    Kit.Tube(mb, I, 8, 0.03f, 0.03f, 0.14f, H("C0C0C0"));
                    break;
                case 9: // heart with Cupid's arrow through it
                    Heart(mb, new Vector3(0, 0.34f, 0), 0.32f, H("D50000"));
                    Kit.Tube(mb, TRS(new Vector3(-0.42f, 0.24f, 0), new Vector3(0, 0, -72), Vector3.one), 6, 0.018f, 0.018f, 0.9f, gold);
                    Kit.Cone(mb, TRS(new Vector3(0.44f, 0.52f, 0), new Vector3(0, 0, -72), Vector3.one), 6, 0.05f, 0f, 0.12f, gold, 0f, 1);
                    Kit.Box(mb, TRS(new Vector3(-0.4f, 0.24f, 0), new Vector3(0, 0, 18), Vector3.one), new Vector3(0.14f, 0.02f, 0.1f), white);
                    break;
                case 10: // red rose
                    Kit.Tube(mb, I, 6, 0.02f, 0.02f, 0.4f, green);
                    for (int sd = -1; sd <= 1; sd += 2) Kit.Ball(mb, TRS(new Vector3(sd * 0.07f, 0.18f, 0), new Vector3(0, 0, sd * 40), new Vector3(0.09f, 0.03f, 0.05f)), 8, green);
                    for (int l = 0; l < 6; l++)
                    {
                        float a = l * 1.05f;
                        Kit.Ball(mb, TRS(new Vector3(Mathf.Cos(a) * 0.07f, 0.47f, Mathf.Sin(a) * 0.07f), new Vector3(0, -a * Mathf.Rad2Deg, 25), new Vector3(0.09f, 0.1f, 0.05f)), 8, H("C2185B"));
                    }
                    Kit.Ball(mb, Matrix4x4.TRS(new Vector3(0, 0.5f, 0), Quaternion.identity, new Vector3(0.08f, 0.09f, 0.08f)), 8, H("AD1457"));
                    break;
                case 11: // heart balloons on strings
                    for (int b = 0; b < 3; b++)
                    {
                        var p = new Vector3((b - 1) * 0.22f, 0.62f + (b == 1 ? 0.14f : 0f), (b - 1) * 0.05f);
                        Kit.Box(mb, Matrix4x4.Translate(new Vector3(p.x * 0.5f, p.y * 0.5f - 0.1f, p.z * 0.5f)), new Vector3(0.012f, p.y - 0.15f, 0.012f), white);
                        Heart(mb, p, 0.16f, b == 1 ? H("FF2D55") : H("FF5AA5"));
                    }
                    break;
                case 12: // jack-o'-lantern
                    for (int l = 0; l < 6; l++)
                    {
                        float a = l * Mathf.PI / 3f;
                        Kit.Ball(mb, Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * 0.1f, 0.24f, Mathf.Sin(a) * 0.1f), Quaternion.identity, new Vector3(0.2f, 0.24f, 0.2f)), 10, H("E8701A"));
                    }
                    Kit.Tube(mb, T(0, 0.44f, 0), 5, 0.04f, 0.03f, 0.12f, H("4E5B21"));
                    Color face = new Color(1f, 0.8f, 0.25f, 0.1f);
                    Kit.Box(mb, T(-0.09f, 0.3f, -0.3f), new Vector3(0.08f, 0.07f, 0.02f), face);
                    Kit.Box(mb, T(0.09f, 0.3f, -0.3f), new Vector3(0.08f, 0.07f, 0.02f), face);
                    Kit.Box(mb, T(0, 0.17f, -0.3f), new Vector3(0.24f, 0.05f, 0.02f), face);
                    break;
                case 13: // witch hat
                    Kit.Tube(mb, I, 18, 0.48f, 0.48f, 0.03f, H("2A1A3A"));
                    Kit.Tube(mb, T(0, 0.03f, 0), 14, 0.24f, 0.24f, 0.07f, H("7E57C2"));
                    Kit.Cone(mb, TRS(new Vector3(0, 0.05f, 0), new Vector3(10, 0, 8), Vector3.one), 14, 0.24f, 0.02f, 0.72f, H("2A1A3A"), 0.04f, 2);
                    break;
                case 14: // little ghost
                    Kit.Ball(mb, Matrix4x4.TRS(new Vector3(0, 0.42f, 0), Quaternion.identity, Vector3.one * 0.2f), 12, white);
                    Kit.Cone(mb, T(0, 0.05f, 0), 12, 0.25f, 0.2f, 0.38f, white, 0.02f, 1, false);
                    for (int sd = -1; sd <= 1; sd += 2) Kit.Ball(mb, Matrix4x4.TRS(new Vector3(sd * 0.07f, 0.46f, -0.18f), Quaternion.identity, new Vector3(0.035f, 0.05f, 0.02f)), 6, black);
                    Kit.Ball(mb, Matrix4x4.TRS(new Vector3(0, 0.36f, -0.19f), Quaternion.identity, new Vector3(0.04f, 0.04f, 0.02f)), 6, black);
                    break;
                case 15: // bat wings
                    for (int sd = -1; sd <= 1; sd += 2)
                        for (int s = 0; s < 3; s++)
                        {
                            var m = TRS(new Vector3(sd * (0.18f + s * 0.17f), 0.2f + s * 0.06f, 0), new Vector3(0, 0, sd * (20 - s * 12)), Vector3.one);
                            Kit.Box(mb, m, new Vector3(0.2f, 0.03f, 0.3f - s * 0.06f), H("241B2F"));
                        }
                    Kit.Ball(mb, Matrix4x4.TRS(new Vector3(0, 0.16f, 0), Quaternion.identity, new Vector3(0.13f, 0.11f, 0.15f)), 10, H("241B2F"));
                    break;
                case 16: // red lantern
                    Kit.Box(mb, T(0, 0.3f, 0), new Vector3(0.03f, 0.6f, 0.03f), black);
                    Kit.Ball(mb, Matrix4x4.TRS(new Vector3(0, 0.4f, 0), Quaternion.identity, new Vector3(0.24f, 0.2f, 0.24f)), 12, new Color(0.9f, 0.08f, 0.06f, 0.3f));
                    Kit.Tube(mb, T(0, 0.57f, 0), 10, 0.12f, 0.12f, 0.04f, gold);
                    Kit.Tube(mb, T(0, 0.19f, 0), 10, 0.12f, 0.12f, 0.04f, gold);
                    Kit.Box(mb, T(0, 0.12f, 0), new Vector3(0.03f, 0.12f, 0.03f), gold);
                    break;
                case 17: // dragon horns
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        Kit.Cone(mb, TRS(new Vector3(sd * 0.22f, 0, 0), new Vector3(-30, 0, -sd * 22), Vector3.one), 8, 0.08f, 0.015f, 0.55f, gold, 0.05f, 2);
                        Kit.Ball(mb, Matrix4x4.TRS(new Vector3(sd * 0.22f, 0.02f, 0), Quaternion.identity, Vector3.one * 0.1f), 8, H("B71C1C"));
                    }
                    break;
                case 18: // gold ingot
                    mb.Mat(0.85f, 1f);
                    Kit.Cone(mb, Matrix4x4.TRS(new Vector3(0, 0, 0), Quaternion.identity, new Vector3(1.3f, 1f, 0.8f)), 4, 0.36f, 0.24f, 0.26f, gold, 0.03f, 1);
                    Kit.Ball(mb, Matrix4x4.TRS(new Vector3(0, 0.27f, 0), Quaternion.identity, new Vector3(0.24f, 0.12f, 0.16f)), 10, gold);
                    break;
                case 19: // firecracker bundle
                    for (int f = 0; f < 7; f++)
                    {
                        float a = f * 0.9f, rr = f == 0 ? 0f : 0.11f;
                        Kit.Tube(mb, T(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr), 8, 0.05f, 0.05f, 0.34f + (f % 3) * 0.06f, H("D32F2F"));
                        Kit.Tube(mb, T(Mathf.Cos(a) * rr, 0.34f + (f % 3) * 0.06f, Mathf.Sin(a) * rr), 8, 0.052f, 0.052f, 0.02f, gold);
                    }
                    Kit.Tube(mb, T(0, 0.5f, 0), 4, 0.008f, 0.008f, 0.12f, H("8D6E63"));
                    break;
                case 20: // surfboard, lengthwise on roof bars
                    Kit.Box(mb, T(0, 0.03f, 0.3f), new Vector3(1.1f, 0.04f, 0.04f), black);
                    Kit.Box(mb, T(0, 0.03f, -0.3f), new Vector3(1.1f, 0.04f, 0.04f), black);
                    Kit.Ball(mb, Matrix4x4.TRS(new Vector3(0, 0.09f, 0), Quaternion.identity, new Vector3(0.26f, 0.035f, 1.05f)), 14, H("00B4D8"));
                    Kit.Box(mb, T(0, 0.125f, 0), new Vector3(0.05f, 0.005f, 1.6f), white);
                    break;
                case 21: // beach umbrella
                    Kit.Tube(mb, I, 6, 0.025f, 0.025f, 0.8f, white);
                    for (int s = 0; s < 8; s++)
                    {
                        float a0 = s * Mathf.PI / 4f, a1 = (s + 1) * Mathf.PI / 4f;
                        Vector3 top = new Vector3(0, 0.86f, 0), p0 = new Vector3(Mathf.Cos(a0) * 0.55f, 0.66f, Mathf.Sin(a0) * 0.55f), p1 = new Vector3(Mathf.Cos(a1) * 0.55f, 0.66f, Mathf.Sin(a1) * 0.55f);
                        Color c = s % 2 == 0 ? H("FF6F61") : white;
                        mb.Tri(I, top, p1, p0, c, Vector3.up); mb.Tri(I, top, p0, p1, c, Vector3.down);
                    }
                    break;
                case 22: // beach ball
                    Kit.Ball(mb, Matrix4x4.TRS(new Vector3(0, 0.3f, 0), Quaternion.identity, Vector3.one * 0.3f), 14, H("FF3B30"));
                    Kit.Tube(mb, T(0, 0.2f, 0), 16, 0.303f, 0.303f, 0.2f, white, false);
                    Kit.Ball(mb, Matrix4x4.TRS(new Vector3(0, 0.6f, 0), Quaternion.identity, Vector3.one * 0.06f), 8, H("2F80ED"));
                    break;
                default: // swim ring
                    for (int s = 0; s < 16; s++)
                    {
                        float a = s * Mathf.PI / 8f;
                        Kit.Ball(mb, Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * 0.3f, 0.12f, Mathf.Sin(a) * 0.3f), Quaternion.identity, Vector3.one * 0.12f), 8, (s / 2) % 2 == 0 ? H("FF6F61") : white);
                    }
                    break;
            }
            mb.Mat(0.3f);
        }

        static void Heart(MB mb, Vector3 c, float s, Color col)
        {
            // facing backwards (toward the chase camera), flat in z
            Kit.Ball(mb, Matrix4x4.TRS(c + new Vector3(-0.3f * s, 0.15f * s, 0), Quaternion.identity, new Vector3(0.36f, 0.36f, 0.16f) * s), 10, col);
            Kit.Ball(mb, Matrix4x4.TRS(c + new Vector3(0.3f * s, 0.15f * s, 0), Quaternion.identity, new Vector3(0.36f, 0.36f, 0.16f) * s), 10, col);
            Kit.Box(mb, Matrix4x4.TRS(c + new Vector3(0, -0.22f * s, 0), Quaternion.Euler(0, 0, 45f), Vector3.one * s), new Vector3(0.5f, 0.5f, 0.3f), col);
        }
    }
}
