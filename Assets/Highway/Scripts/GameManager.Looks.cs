using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// LOOKS (0.8.2): five sections (PAINT, WHEELS, BODY, LIGHTS, EXTRAS). Seasonal items sit in their own category.
    /// Tapping anything you don't own puts it on the car to try; a bar at the bottom says how to buy or earn it.
    /// </summary>
    public partial class GameManager
    {
        int looksTab;
        readonly float[] looksH = new float[5];
        string tryName, tryHow;
        int tryPrice;           // > 0: can be bought now
        System.Action tryBuy;   // what buying does

        static readonly string[] LooksTabs = { "PAINT", "WHEELS", "BODY", "LIGHTS", "EXTRAS" };

        void ClearTry(bool refresh = true)
        {
            if (!TryOn.Active) return;
            bool theme = TryOn.Kind == "theme";
            int car = TryOn.Car;
            TryOn.Clear(); tryBuy = null;
            if (theme) { Festival.SetWorld(true); world.ResetRoad(Random.Range(1, 100000), Trip.Mine); }
            if (refresh) RefreshPlayerCar(car);
        }

        /// <summary>Puts a look on the car to try it (or off again if it was already being tried).</summary>
        void Try(int car, string kind, int value, string name, string how, int price, System.Action buy)
        {
            if (TryOn.Active && TryOn.Kind == kind && TryOn.Value == value && TryOn.Car == car) { ClearTry(); return; }
            ClearTry(false);
            TryOn.Set(car, kind, value);
            tryName = name; tryHow = how; tryPrice = price; tryBuy = buy;
            if (kind == "theme") { Festival.SetWorld(true); world.ResetRoad(Random.Range(1, 100000), Trip.Mine); }
            RefreshPlayerCar(car);
            Sfx.I.Play("click");
        }

        void Equipped(int car) { ClearTry(false); RefreshPlayerCar(car); Sfx.I.Play("click"); }

        static string EarnText(Cosmetics.Item it) => "Earn it on the " + Festival.Name(it.fest) + " event track: drive " + ((it.slot + 1) * 2) + " km during the event.";

        void LooksTab(Rect p)
        {
            int car = Save.Car;
            int t = Segmented(new Rect(p.x + 10, p.y + 10, p.width - 20, 60), LooksTabs, looksTab);
            if (t != looksTab) { looksTab = t; ClearTry(); }
            float barH = TryOn.Active ? 118f : 0f;
            var area = new Rect(p.x + 8, p.y + 80, p.width - 16, p.height - 88 - barH);
            float oy = BeginScroll("looks" + looksTab, area, looksH[looksTab]);
            float w = area.width - 24, x = 12, y = oy + 8;
            switch (looksTab)
            {
                case 0: PaintSection(ref y, x, w, car); break;
                case 1: WheelsSection(ref y, x, w, car); break;
                case 2: BodySection(ref y, x, w, car); break;
                case 3: LightsSection(ref y, x, w, car); break;
                default: ExtrasSection(ref y, x, w, car); break;
            }
            looksH[looksTab] = y - oy + 16;
            EndScroll(area, "looks" + looksTab, looksH[looksTab]);
            if (TryOn.Active) TryBar(new Rect(p.x + 10, p.yMax - barH - 6, p.width - 20, barH), car);
        }

        /// <summary>The bar under the list while something is being tried on.</summary>
        void TryBar(Rect r, int car)
        {
            RR(r, new Color(0.1f, 0.12f, 0.17f, 0.98f), 20);
            RRLine(r, Primary, 20, 2f);
            Txt(new Rect(r.x + 18, r.y + 8, r.width - 250, 40), "TRYING: " + tryName.ToUpper(), 22, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
            Txt(new Rect(r.x + 18, r.y + 46, r.width - 250, 64), tryPrice > 0 ? "Not yours yet. Buy it to keep it." : tryHow, 18, Muted, TextAnchor.UpperLeft, F.Semi, 0f);
            float bx = r.xMax - 222;
            if (tryPrice > 0)
            {
                if (Btn(new Rect(bx, r.y + 10, 208, 56), tryPrice.ToString("N0"), Green, "coin", 24, Save.Coins >= tryPrice, 18) && Buy(tryPrice))
                {
                    var b = tryBuy; ClearTry(false); b?.Invoke(); RefreshPlayerCar(car); Toast("Bought: " + tryName);
                }
                if (Btn(new Rect(bx, r.y + 72, 208, 38), "TAKE IT OFF", Slate, null, 17, true, 14)) ClearTry();
            }
            else if (Btn(new Rect(bx, r.y + 24, 208, 66), "TAKE IT OFF", Slate, null, 20, true, 18)) ClearTry();
        }

        void SubHead(ref float y, float x, float w, string text)
        {
            Txt(new Rect(x, y, w, 30), text, 17, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
            y += 34;
        }

        /// <summary>A round swatch: selected ring, tried ring, lock or a small badge icon.</summary>
        bool Dot(Rect r, Color col, bool sel, bool tried, bool owned, string badge = null, Color? badgeCol = null)
        {
            RR(r, col, r.width * 0.5f);
            GUI.DrawTexture(r, tGrad, ScaleMode.StretchToFill, true, 0, Color.white, 0, r.width * 0.5f);
            RRLine(r, sel ? Color.white : tried ? Primary : new Color(1, 1, 1, 0.15f), r.width * 0.5f, sel || tried ? 4f : 2f);
            Color tc = col.grayscale > 0.6f ? new Color(0, 0, 0, 0.8f) : Color.white;
            if (sel) Icon(new Rect(r.center.x - 15, r.center.y - 15, 30, 30), "check", tc);
            else if (!owned) Icon(new Rect(r.center.x - 12, r.center.y - 12, 24, 24), "lock", new Color(tc.r, tc.g, tc.b, 0.75f));
            if (badge != null) { RR(new Rect(r.x - 2, r.y - 2, 26, 26), new Color(0.08f, 0.09f, 0.12f, 0.95f), 13); Icon(new Rect(r.x + 2, r.y + 2, 18, 18), badge, badgeCol ?? Gold); }
            return GUI.Button(r, GUIContent.none, GUIStyle.none) && !dragged;
        }

        /// <summary>A labelled tile for named looks (rims, spoilers, liveries, toppers, plates, horns...).</summary>
        bool Tile(Rect r, string label, string sub, bool sel, bool tried, bool owned, System.Action<Rect> pic = null, string badge = null, Color? badgeCol = null)
        {
            RR(r, sel ? new Color(1f, 0.42f, 0.17f, 0.22f) : new Color(1, 1, 1, 0.05f), 16);
            RRLine(r, sel ? Primary : tried ? Color.white : new Color(1, 1, 1, 0.1f), 16, sel || tried ? 3f : 1.5f);
            float tx = r.x + 10;
            if (pic != null) { pic(new Rect(r.x + 10, r.center.y - 21, 42, 42)); tx = r.x + 60; }
            Txt(new Rect(tx, r.y + 6, r.xMax - tx - 8, sub != null ? 30 : r.height - 12), label, 17, owned ? Color.white : new Color(1, 1, 1, 0.7f), sub != null ? TextAnchor.MiddleLeft : (pic != null ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter), F.Bold, 0f);
            if (sub != null) Txt(new Rect(tx, r.y + 34, r.xMax - tx - 8, 24), sub, 14, owned ? Muted : Gold, TextAnchor.MiddleLeft, F.Semi, 0f);
            if (sel) Icon(new Rect(r.xMax - 28, r.y + 6, 22, 22), "check", Color.white);
            else if (!owned) Icon(new Rect(r.xMax - 26, r.y + 6, 20, 20), "lock", Muted);
            if (badge != null) Icon(new Rect(r.xMax - 26, r.yMax - 26, 20, 20), badge, badgeCol ?? Gold);
            return GUI.Button(r, GUIContent.none, GUIStyle.none) && !dragged;
        }

        Rect Grid(float x, float y, float w, int cols, int i, float h, float gap = 10f)
        {
            float cw = (w - (cols - 1) * gap) / cols;
            return new Rect(x + (i % cols) * (cw + gap), y + (i / cols) * (h + gap), cw, h);
        }
        static float GridH(int n, int cols, float h, float gap = 10f) => ((n + cols - 1) / cols) * (h + gap);

        IEnumerable<Cosmetics.Item> Seasonal(Cosmetics.Kind k) { foreach (var it in Cosmetics.All) if (it.kind == k) yield return it; }

        /// <summary>The seasonal items of one kind as tiles: tap to put on (owned) or try on (not yet earned).</summary>
        void SeasonalTiles(ref float y, float x, float w, int car, Cosmetics.Kind kind, string tryKind, System.Func<Cosmetics.Item, int> value, System.Func<int> current, System.Action<int> set)
        {
            SubHead(ref y, x, w, "SEASONAL");
            int i = 0;
            foreach (var it in Seasonal(kind))
            {
                var r = Grid(x, y, w, 2, i++, 64);
                bool own = Cosmetics.Owned(it.fest, it.slot);
                int v = value(it);
                bool sel = own && current() == v && !(TryOn.Active && TryOn.Kind == tryKind);
                bool tried = TryOn.Active && TryOn.Kind == tryKind && TryOn.Value == v;
                var item = it;
                if (Tile(r, ShortName(it), Festival.Name(it.fest), sel, tried, own, rr => ItemSwatch(rr, item, true), Festival.IconOf(it.fest), Festival.ColorOf(it.fest)))
                {
                    if (kind == Cosmetics.Kind.Horn) Sfx.I.Horn("horn_e" + v);
                    if (own) { set(current() == v ? 0 : v); Equipped(car); }
                    else if (kind != Cosmetics.Kind.Horn) Try(car, tryKind, v, it.name, EarnText(it), 0, null);
                    else Toast(EarnText(it));
                }
            }
            y += GridH(i, 2, 64) + 8;
        }

        // ---------- PAINT ----------

        void PaintSection(ref float y, float x, float w, int car)
        {
            int cols = 7;
            float cs = (w - (cols - 1) * 10) / cols;
            int saved = Prefs.GetInt("paintsel_" + car, -1);
            float gy = 0f;
            void PaintDot(int i, int paint, string badge, Color? bc)
            {
                var r = new Rect(x + (i % cols) * (cs + 10), gy + (i / cols) * (cs + 10), cs, cs);
                Color col = paint == -1 ? Cars.All[car].defaultPaint : paint == -2 ? Cars.Signature[car] : Cars.Paints[paint];
                bool owned = paint == -1 || (paint == -2 ? Mastery.SignatureUnlocked(car) : Save.PaintOwned(paint));
                bool tried = TryOn.Is(car, "paint") && TryOn.Value == paint;
                if (Dot(r, col, saved == paint && !TryOn.Is(car, "paint"), tried, owned, badge, bc))
                {
                    if (owned) { Save.SetPaint(car, paint); Equipped(car); return; }
                    string how = paint == -2 ? "Signature paint: reach mastery level 5 with this car."
                               : paint >= Cars.FirstEventPaint ? "Seasonal paint." : paint >= Cars.FirstPrestigePaint ? "Prestige paint: finish the road trip more times."
                               : Cars.IsMapPaint(paint) ? "Road trip paint: reach its place on the map." : "";
                    int price = paint >= 0 && !Cars.IsMapPaint(paint) ? Cars.PaintPrice : 0;
                    Try(car, "paint", paint, paint == -2 ? "Signature paint" : "Paint", how, price, () => { Save.OwnPaint(paint); Save.SetPaint(car, paint); });
                }
            }
            SubHead(ref y, x, w, "CLASSIC  ·  " + Cars.PaintPrice + " COINS EACH");
            int n = 0;
            gy = y;
            PaintDot(n++, -1, null, null);
            PaintDot(n++, -2, "star", Gold);
            for (int p = 0; p < Cars.FirstMapPaint; p++) PaintDot(n++, p, null, null);
            y += GridH(n, cols, cs) + 6;

            SubHead(ref y, x, w, "ROAD TRIP AND PRESTIGE");
            n = 0;
            gy = y;
            for (int p = Cars.FirstMapPaint; p < Cars.FirstEventPaint; p++) PaintDot(n++, p, p >= Cars.FirstPrestigePaint ? "crown" : "road", Gold);
            y += GridH(n, cols, cs) + 6;

            SubHead(ref y, x, w, "SEASONAL");
            n = 0;
            foreach (var it in Seasonal(Cosmetics.Kind.Paint))
            {
                int paint = Cosmetics.PaintIndex((int)it.fest - 1, it.k);
                var r = new Rect(x + (n % cols) * (cs + 10), y + (n / cols) * (cs + 10), cs, cs);
                n++;
                bool owned = Save.PaintOwned(paint) || Cosmetics.Owned(it.fest, it.slot);
                bool tried = TryOn.Is(car, "paint") && TryOn.Value == paint;
                if (Dot(r, Cars.Paints[paint], saved == paint && !TryOn.Is(car, "paint"), tried, owned, Festival.IconOf(it.fest), Festival.ColorOf(it.fest)))
                {
                    if (owned) { Save.SetPaint(car, saved == paint ? -1 : paint); Equipped(car); }
                    else Try(car, "paint", paint, it.name, EarnText(it), 0, null);
                }
            }
            y += GridH(n, cols, cs) + 6;
        }

        // ---------- WHEELS ----------

        void WheelsSection(ref float y, float x, float w, int car)
        {
            SubHead(ref y, x, w, "RIM STYLE");
            int cur = Looks.Saved(car, "rim");
            for (int i = 0; i < Looks.RimNames.Length; i++)
            {
                var r = Grid(x, y, w, 2, i, 64);
                bool own = Looks.RimPrice[i] == 0 || Looks.Owned("rim", i);
                bool tried = TryOn.Is(car, "rim") && TryOn.Value == i;
                int idx = i;
                if (Tile(r, Looks.RimNames[i], own ? null : Looks.RimPrice[i] + " coins", cur == i && !TryOn.Is(car, "rim"), tried, own))
                {
                    if (own) { Looks.Set(car, "rim", i); Equipped(car); }
                    else Try(car, "rim", i, Looks.RimNames[i] + " rims", "", Looks.RimPrice[i], () => { Looks.Own("rim", idx); Looks.Set(car, "rim", idx); });
                }
            }
            y += GridH(Looks.RimNames.Length, 2, 64) + 8;

            SubHead(ref y, x, w, "RIM COLOUR");
            int rc = Looks.Saved(car, "rimc");
            float s = 64;
            for (int i = 0; i < CarArt.Custom.Base.Length; i++)
            {
                var r = new Rect(x + i * (s + 14), y, s, s);
                bool locked = i == 4 && !Mastery.ChromeRims(car);
                bool tried = TryOn.Is(car, "rimc") && TryOn.Value == i;
                if (Dot(r, CarArt.Custom.Base[i], rc == i && !TryOn.Is(car, "rimc"), tried, !locked))
                {
                    if (!locked) { Looks.Set(car, "rimc", i); Equipped(car); }
                    else Try(car, "rimc", i, "Chrome rims", "Reach mastery level 10 with this car.", 0, null);
                }
            }
            if (rc < Looks.RimColorNames.Length) Txt(new Rect(x + 5 * (s + 14), y, 200, s), Looks.RimColorNames[rc].ToUpper(), 20, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
            y += s + 16;
            SeasonalTiles(ref y, x, w, car, Cosmetics.Kind.Rim, "rimc", it => Cosmetics.RimValue(it.fest, it.k), () => Looks.Saved(car, "rimc"), v => Looks.Set(car, "rimc", v));
        }

        // ---------- BODY ----------

        void BodySection(ref float y, float x, float w, int car)
        {
            SubHead(ref y, x, w, "SPOILER");
            NamedOptions(ref y, x, w, car, "spoiler", Looks.SpoilerNames, Looks.SpoilerPrice, " spoiler");

            SubHead(ref y, x, w, "LIVERY");
            NamedOptions(ref y, x, w, car, "livery", Looks.LiveryNames, Looks.LiveryPrice, " livery");
            int lv = Looks.Saved(car, "livery");
            if (lv > 0 && lv < Looks.LiveryNames.Length)
            {
                Txt(new Rect(x, y, 200, 56), "DECAL COLOUR", 18, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
                int sc = Looks.Saved(car, "second");
                for (int i = 0; i < Looks.Second.Length; i++)
                    if (Dot(new Rect(x + 180 + i * 66, y, 54, 54), Looks.Second[i], sc == i, false, true)) { Looks.Set(car, "second", i); Equipped(car); }
                y += 68;
            }
            if (lv == 5)
            {
                int num = Looks.Get(car, "num");
                Txt(new Rect(x, y, 200, 64), "RACE NUMBER", 18, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
                if (Btn(new Rect(x + 200, y, 70, 60), "-", Slate, null, 34, true, 16)) { Looks.Set(car, "num", (num + 99) % 100); RefreshPlayerCar(car); }
                Txt(new Rect(x + 280, y, 100, 60), num.ToString(), 40, Color.white, TextAnchor.MiddleCenter, F.Title, 0f);
                if (Btn(new Rect(x + 390, y, 70, 60), "+", Slate, null, 34, true, 16)) { Looks.Set(car, "num", (num + 1) % 100); RefreshPlayerCar(car); }
                y += 76;
            }
            SeasonalTiles(ref y, x, w, car, Cosmetics.Kind.Livery, "livery", it => Cosmetics.LiveryValue(it.fest, it.k), () => Looks.Saved(car, "livery"), v => Looks.Set(car, "livery", v));

            Txt(new Rect(x, y, w, 38), "ROOF TOPPER", 24, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
            y += 44;
            int tp = Looks.Saved(car, "topper");
            if (Tile(new Rect(x, y, w, 52), "NO TOPPER", null, tp == 0 && !TryOn.Is(car, "topper"), false, true)) { Looks.Set(car, "topper", 0); Equipped(car); }
            y += 62;
            SeasonalTiles(ref y, x, w, car, Cosmetics.Kind.Topper, "topper", it => Cosmetics.TopperValue(it.fest, it.k), () => Looks.Saved(car, "topper"), v => Looks.Set(car, "topper", v));
        }

        void NamedOptions(ref float y, float x, float w, int car, string kind, string[] names, int[] prices, string suffix)
        {
            int cur = Looks.Saved(car, kind);
            for (int i = 0; i < names.Length; i++)
            {
                var r = Grid(x, y, w, 3, i, 64);
                bool own = prices[i] == 0 || Looks.Owned(kind, i);
                bool tried = TryOn.Is(car, kind) && TryOn.Value == i;
                int idx = i;
                if (Tile(r, names[i], own ? null : prices[i] + " coins", cur == i && !TryOn.Is(car, kind), tried, own))
                {
                    if (own) { Looks.Set(car, kind, i); Equipped(car); }
                    else Try(car, kind, i, names[i] + suffix, "", prices[i], () => { Looks.Own(kind, idx); Looks.Set(car, kind, idx); });
                }
            }
            y += GridH(names.Length, 3, 64) + 8;
        }

        // ---------- LIGHTS ----------

        void LightsSection(ref float y, float x, float w, int car)
        {
            SubHead(ref y, x, w, Looks.GlowOwned ? "NEON UNDERGLOW" : "NEON UNDERGLOW  ·  " + Looks.GlowPrice + " COINS UNLOCKS ALL COLOURS");
            int g = Looks.Saved(car, "glow");
            for (int i = 0; i < Looks.GlowNames.Length; i++)
            {
                var r = Grid(x, y, w, 3, i, 56);
                bool own = i == 0 || Looks.GlowOwned;
                bool tried = TryOn.Is(car, "glow") && TryOn.Value == i;
                Color c = i == 0 ? new Color(1, 1, 1, 0.08f) : Looks.GlowColors[i];
                bool sel = g == i && !TryOn.Is(car, "glow");
                RR(r, c, 16);
                RRLine(r, sel ? Color.white : tried ? Primary : new Color(1, 1, 1, 0.15f), 16, sel || tried ? 4f : 2f);
                Txt(r, Looks.GlowNames[i].ToUpper(), 18, i == 0 ? Muted : Color.black, TextAnchor.MiddleCenter, F.Bold, 0f);
                if (!own) Icon(new Rect(r.xMax - 26, r.y + 6, 20, 20), "lock", new Color(0, 0, 0, 0.6f));
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && !dragged)
                {
                    int idx = i;
                    if (own) { Looks.Set(car, "glow", i); Equipped(car); }
                    else Try(car, "glow", i, Looks.GlowNames[i] + " underglow", "", Looks.GlowPrice, () => { Looks.OwnGlow(); Looks.Set(car, "glow", idx); });
                }
            }
            y += GridH(Looks.GlowNames.Length, 3, 56) + 8;
            SeasonalTiles(ref y, x, w, car, Cosmetics.Kind.Glow, "glow", it => Cosmetics.GlowValue(it.fest, it.k), () => Looks.Saved(car, "glow"), v => Looks.Set(car, "glow", v));

            Txt(new Rect(x, y, w, 38), "LIGHT TRAILS", 24, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
            y += 44;
            int tv = Looks.Saved(car, "trail");
            bool prest = Prefs.GetInt("prest_trail", 0) == 1, usePrest = Prefs.GetInt("use_trail", 1) == 1;
            bool noneSel = tv == 0 && !(prest && usePrest) && !TryOn.Is(car, "trail");
            if (Tile(Grid(x, y, w, 2, 0, 56), "NO TRAIL", null, noneSel, false, true)) { Looks.Set(car, "trail", 0); Prefs.SetInt("use_trail", 0); Prefs.Save(); Equipped(car); }
            bool pSel = tv == 0 && prest && usePrest && !TryOn.Is(car, "trail");
            if (Tile(Grid(x, y, w, 2, 1, 56), "PRESTIGE TRAIL", prest ? null : "finish 3 road trips", pSel, TryOn.Is(car, "trail") && TryOn.Value == -1, prest, null, "crown", Gold))
            {
                if (prest) { Looks.Set(car, "trail", 0); Prefs.SetInt("use_trail", 1); Prefs.Save(); Equipped(car); }
                else Try(car, "trail", -1, "Prestige trail", "Finish the road trip 3 times.", 0, null);
            }
            y += GridH(2, 2, 56) + 8;
            SeasonalTiles(ref y, x, w, car, Cosmetics.Kind.Trail, "trail", it => Cosmetics.TrailValue(it.fest, it.k), () => Looks.Saved(car, "trail"), v => Looks.Set(car, "trail", v));
        }

        // ---------- EXTRAS: plate, horn, title theme ----------

        void ExtrasSection(ref float y, float x, float w, int car)
        {
            SubHead(ref y, x, w, "NUMBER PLATE TEXT");
            if (plateEdit == null) plateEdit = Looks.Plate;
            var pr = new Rect(x, y, w - 200, 68);
            RR(pr, Pal.H("F2F2F2"), 12);
            RRLine(pr, Pal.H("1E3A8A"), 12, 4f);
            var ts = new GUIStyle(St(38, TextAnchor.MiddleCenter, F.Bold));
            ts.normal.textColor = Pal.H("111111"); ts.focused.textColor = Pal.H("111111");
            plateEdit = GUI.TextField(pr, plateEdit, 8, ts).ToUpper();
            if (Btn(new Rect(x + w - 184, y, 184, 68), "SAVE", Blue, "check", 24, plateEdit != Looks.Plate, 18))
            {
                Looks.Plate = plateEdit.Trim().Length == 0 ? "HWY 777" : plateEdit.Trim();
                plateEdit = Looks.Plate;
                RefreshPlayerCar(car);
            }
            y += 84;

            SubHead(ref y, x, w, "PLATE STYLE");
            int ps = Prefs.GetInt("plate_style", 0);
            bool goldEarned = Prefs.GetInt("prest_plate", 0) == 1, goldOn = goldEarned && Prefs.GetInt("use_gold_plate", 1) == 1;
            bool trying = TryOn.IsGlobal("plate_style");
            if (Tile(Grid(x, y, w, 2, 0, 56), "STANDARD", null, ps == 0 && !goldOn && !trying, false, true)) { Cosmetics.PlateStyle = 0; Prefs.SetInt("use_gold_plate", 0); Prefs.Save(); Equipped(car); }
            if (Tile(Grid(x, y, w, 2, 1, 56), "GOLD PLATE", goldEarned ? null : "finish the road trip", ps == 0 && goldOn && !trying, trying && TryOn.Value == -1, goldEarned, null, "crown", Gold))
            {
                if (goldEarned) { Cosmetics.PlateStyle = 0; Prefs.SetInt("use_gold_plate", 1); Prefs.Save(); Equipped(car); }
                else Try(car, "plate_style", -1, "Gold plate", "Finish the road trip once.", 0, null);
            }
            y += GridH(2, 2, 56) + 8;
            SeasonalTiles(ref y, x, w, car, Cosmetics.Kind.Plate, "plate_style", it => Cosmetics.PlateValue(it.fest, it.k), () => Prefs.GetInt("plate_style", 0), v => Cosmetics.PlateStyle = v);

            Txt(new Rect(x, y, w, 38), "HORN", 24, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
            y += 44;
            Txt(new Rect(x, y, w, 26), "Tap any horn to hear it.", 16, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
            y += 32;
            if (Tile(new Rect(x, y, w, 52), "STANDARD HORN", null, Cosmetics.HornStyle == 0, false, true)) { Cosmetics.HornStyle = 0; Sfx.I.Horn("horn"); }
            y += 62;
            SeasonalTiles(ref y, x, w, car, Cosmetics.Kind.Horn, "horn", it => Cosmetics.HornValue(it.fest, it.k), () => Cosmetics.HornStyle, v => Cosmetics.HornStyle = v);

            Txt(new Rect(x, y, w, 38), "TITLE SCREEN THEME", 24, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
            y += 44;
            int th = Prefs.GetInt("title_theme", 0);
            if (Tile(new Rect(x, y, w, 52), "THE EVENT THAT'S ON", null, th == 0 && !TryOn.IsGlobal("theme"), false, true)) { Cosmetics.Theme = 0; ClearTry(false); Festival.SetWorld(true); world.ResetRoad(Random.Range(1, 100000), Trip.Mine); }
            y += 62;
            SeasonalTiles(ref y, x, w, car, Cosmetics.Kind.Theme, "theme", it => (int)it.fest, () => Prefs.GetInt("title_theme", 0), v => { Cosmetics.Theme = v; Festival.SetWorld(true); world.ResetRoad(Random.Range(1, 100000), Trip.Mine); });

            if (Btn(new Rect(x, y, w, 72), "SEASONAL EVENT TRACKS", Slate, "gift", 22, true, 18)) { ClearTry(); OpenEvents(Screen2.Garage); }
            y += 88;
        }
    }
}
