using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>Title, garage (upgrades, cars with stats and test drive, looks), ghost races, awards and HUD extras.</summary>
    public partial class GameManager
    {
        // ---------- drag scrolling for lists (IMGUI gets touches as mouse events) ----------
        bool dragged; float dragDist;
        readonly Dictionary<string, float> scrolls = new Dictionary<string, float>();

        /// <summary>Starts a clipped, drag-scrolled area. Returns the y offset to add to content.</summary>
        float BeginScroll(string id, Rect area, float contentH)
        {
            scrolls.TryGetValue(id, out float y);
            var e = Event.current;
            if (e.type == EventType.MouseDown && area.Contains(e.mousePosition)) { dragDist = 0f; dragged = false; }
            if (e.type == EventType.MouseDrag && area.Contains(e.mousePosition))
            {
                y -= e.delta.y;
                dragDist += Mathf.Abs(e.delta.y);
                if (dragDist > 14f) dragged = true;
                e.Use();
            }
            if (e.type == EventType.MouseUp) { if (!dragged) dragDist = 0f; }
            y = Mathf.Clamp(y, 0f, Mathf.Max(0f, contentH - area.height));
            scrolls[id] = y;
            GUI.BeginGroup(area);
            return -y;
        }

        void EndScroll(Rect area, string id, float contentH)
        {
            GUI.EndGroup();
            if (contentH > area.height)
            {
                scrolls.TryGetValue(id, out float y);
                float h = area.height * area.height / contentH;
                float t = y / (contentH - area.height);
                RR(new Rect(area.xMax - 8, area.y + t * (area.height - h), 5, h), new Color(1, 1, 1, 0.25f), 3);
            }
            if (Event.current.type == EventType.MouseUp) dragged = false;
        }

        // ---------- title ----------

        void TitleUI()
        {
            float top = TopInset + 18;
            GUI.DrawTexture(new Rect(0, 0, VW, top + 380), tShade, ScaleMode.StretchToFill, true, 0, new Color(1, 1, 1, 0.5f), 0, 0);
            if (Btn(new Rect(20, top, 84, 84), "", Slate, "gear", 30, true, 24)) screen = Screen2.Settings;
            if (Save.Best > 0) Pill(new Rect(118, top + 10, 230, 64), Ink, "trophy", Gold, Save.Best.ToString("N0") + " m", 30, Color.white);
            CoinPill(new Rect(VW - 250, top + 10, 230, 64), Save.Coins);
            FestivalPill(new Rect(20, top + 96, VW - 40, 54));

            // compact logo at the top, so the car shows in the middle of the screen
            float ly = top + (Festival.Current != Fest.None ? 150 : 100);
            float slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(screenT * 2.5f));
            Txt(new Rect(0, ly, VW, 60), "ENDLESS", 46, new Color(Primary.r, Primary.g, Primary.b, slide), TextAnchor.MiddleCenter, F.Title, 0.6f);
            Txt(new Rect(0, ly + 46, VW, 90), "HIGHWAY DODGE", 64, new Color(1, 1, 1, slide), TextAnchor.MiddleCenter, F.Title, 0.6f);
            RR(new Rect(VW * 0.5f - 80 * slide, ly + 136, 160 * slide, 6), Primary, 3);

            float bh = 536;
            var card = new Rect(20, VH - BotInset - bh - 16, VW - 40, bh);
            Panel(card, 30);
            var def = Cars.All[Save.Car];
            Icon(new Rect(card.x + 26, card.y + 18, 38, 38), "car", Save.PaintColor(Save.Car));
            Txt(new Rect(card.x + 74, card.y + 10, 240, 50), def.name.ToUpper(), 30, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
            Pill(new Rect(card.x + 250, card.y + 16, 110, 38), new Color(1, 1, 1, 0.08f), null, Color.white, "LV " + Mastery.Level(Save.Car), 20, Gold);
            Txt(new Rect(card.x + 370, card.y + 10, card.width - 394, 50), def.perkText, 18, Muted, TextAnchor.MiddleRight, F.Semi, 0f);
            if (Btn(new Rect(card.x + 18, card.y + 66, card.width - 36, 100), "DRIVE", Primary, "play", 48)) StartRun();

            // daily challenge
            var dr = new Rect(card.x + 18, card.y + 180, card.width - 36, 72);
            string rule = Daily.RuleNames[(int)Daily.TodayRule].ToUpper();
            bool done = Daily.Done;
            // played today: a grey "completed" card with a tick and the time until tomorrow's challenge
            // (tap it to try to beat today's best)
            if (Btn(dr, "", done ? Pal.H("374151") : Pal.H("0F766E"), null, 26, true, 22)) StartDaily();
            if (done)
            {
                var tick = new Rect(dr.x + 14, dr.y + 12, 48, 48);
                RR(tick, Green, 24);
                Icon(new Rect(tick.x + 8, tick.y + 8, 32, 32), "check", Color.white);
                var left = System.DateTime.UtcNow.Date.AddDays(1) - System.DateTime.UtcNow;
                Txt(new Rect(dr.x + 74, dr.y + 4, dr.width - 290, 36), "DAILY COMPLETED", 26, Pal.H("86EFAC"), TextAnchor.MiddleLeft, F.Bold, 0.3f);
                Txt(new Rect(dr.x + 74, dr.y + 36, dr.width - 290, 30), "New challenge in " + (int)left.TotalHours + "h " + left.Minutes + "m", 19, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft, F.Semi, 0f);
                Pill(new Rect(dr.xMax - 210, dr.y + 16, 194, 40), new Color(0, 0, 0, 0.3f), "trophy", Gold, Daily.Best.ToString("N0") + " m", 22, Color.white);
            }
            else
            {
                Icon(new Rect(dr.x + 18, dr.y + 16, 40, 40), "flag", Color.white);
                Txt(new Rect(dr.x + 70, dr.y + 4, dr.width - 260, 36), "DAILY CHALLENGE", 26, Color.white, TextAnchor.MiddleLeft, F.Bold, 0.3f);
                string sub = rule + "  ·  " + Daily.GoalText(Daily.Target).ToUpper() + (Daily.Played ? "  ·  BEST " + Daily.GoalShort(Daily.GoalBest) : "");
                Txt(new Rect(dr.x + 70, dr.y + 36, dr.width - 260, 30), sub, 18, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleLeft, F.Semi, 0f);
                Pill(new Rect(dr.xMax - 160, dr.y + 16, 144, 40), Gold, "coin", Color.black, "+" + Daily.Reward, 22, Color.black);
            }

            // season pass strip
            var sr = new Rect(card.x + 18, card.y + 264, card.width - 36, 54);
            if (Btn(sr, "", Pal.H("4C1D95"), null, 20, true, 18)) screen = Screen2.Season;
            Icon(new Rect(sr.x + 16, sr.y + 12, 30, 30), "star", Gold);
            Txt(new Rect(sr.x + 56, sr.y, 330, sr.height), Season.Name + " SEASON  ·  TIER " + Season.Tier + "/" + Season.Tiers, 21, Color.white, TextAnchor.MiddleLeft, F.Bold, 0.3f);
            Bar(new Rect(sr.x + 400, sr.y + 21, sr.width - 420, 12), Season.TierProgress, Gold, new Color(1, 1, 1, 0.15f));

            // tiles
            string[] names = { "GARAGE", "MISSIONS", "GHOSTS", "RANKS", "MAP", "AWARDS" };
            string[] icons = { "car", "flag", "eye", "trophy", "road", "star" };
            Color[] cols = { Blue, Purple, Pal.H("0EA5A4"), Pal.H("D97706"), Pal.H("16A34A"), Pal.H("B45309") };
            float tw = (card.width - 36 - 2 * 12) / 3f, th = 92;
            for (int i = 0; i < 6; i++)
            {
                var r = new Rect(card.x + 18 + (i % 3) * (tw + 12), card.y + 332 + (i / 3) * (th + 12), tw, th);
                if (Btn(r, "", cols[i], null, 20, true, 20))
                {
                    switch (i)
                    {
                        case 0: screen = Screen2.Garage; garageTab = 0; previewCar = Save.Car; break;
                        case 1: screen = Screen2.Missions; break;
                        case 2: screen = Screen2.Ghosts; EnsureNet(); break;
                        case 3: screen = Screen2.Ranks; EnsureNet(); break;
                        case 4: screen = Screen2.Map; mapCentre = true; break;
                        case 5: screen = Screen2.Awards; break;
                    }
                }
                Icon(new Rect(r.center.x - 18, r.y + 12, 36, 36), icons[i], Color.white);
                Txt(new Rect(r.x, r.y + 50, r.width, 34), i == 5 ? "AWARDS " + Achievements.Count + "/" + Achievements.All.Length : names[i], 20, Color.white, TextAnchor.MiddleCenter, F.Bold, 0.3f);
                if (i == 1 && Missions.Claimable > 0)
                {
                    float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.06f;
                    var bdg = new Rect(r.xMax - 30 * pulse, r.y - 12 * pulse, 42 * pulse, 42 * pulse);
                    RR(bdg, Red, bdg.width * 0.5f);
                    RRLine(bdg, Color.white, bdg.width * 0.5f, 3f);
                    Txt(bdg, Missions.Claimable.ToString(), 24, Color.white, TextAnchor.MiddleCenter, F.Bold, 0f);
                }
            }

            if (dailyDay > 0) DailyPopup();
        }

        // ---------- garage ----------

        void GarageUI()
        {
            Header("GARAGE", BackFromGarage);
            int shown = previewCar >= 0 ? previewCar : Save.Car;
            float y0 = VH * 0.42f;
            var def = Cars.All[shown];
            Txt(new Rect(30, y0 - 128, VW - 60, 64), def.name.ToUpper(), 50, Color.white, TextAnchor.MiddleLeft, F.Title, 0.7f);
            Txt(new Rect(30, y0 - 72, VW - 60, 40), def.perkText, 26, new Color(1, 1, 1, 0.92f), TextAnchor.MiddleLeft, F.Semi, 0.7f);

            int[] order = { 0, 3, 1, 2 };
            int shownTab = System.Array.IndexOf(order, garageTab);
            int tab = order[Segmented(new Rect(24, y0 - 20, VW - 48, 76), new[] { "UPGRADES", "TUNING", "CARS", "LOOKS" }, Mathf.Max(0, shownTab))];
            if (tab != garageTab)
            {
                garageTab = tab;
                if (tab != 1 && previewCar != Save.Car) { previewCar = Save.Car; RefreshPlayerCar(Save.Car); }
            }
            var panel = new Rect(24, y0 + 72, VW - 48, VH - y0 - 92 - BotInset);
            Panel(panel, 28);
            if (garageTab == 0) UpgradesTab(panel);
            else if (garageTab == 1) CarsTab(panel);
            else if (garageTab == 3) TuningTab(panel);
            else LooksTab(panel);
        }

        static readonly string[] StatNames = { "HANDLING", "ECONOMY", "TOUGHNESS", "BONUS" };

        void CarsTab(Rect p)
        {
            int n = Cars.All.Length;
            float rowH = 168f;
            var area = new Rect(p.x + 8, p.y + 8, p.width - 16, p.height - 16);
            float oy = BeginScroll("cars", area, n * rowH + 10);
            for (int i = 0; i < n; i++)
            {
                var def = Cars.All[i];
                var r = new Rect(6, oy + 6 + i * rowH, area.width - 18, rowH - 12);
                if (r.yMax < 0 || r.y > area.height) continue;
                bool sel = previewCar == i;
                RR(r, sel ? new Color(1f, 0.42f, 0.17f, 0.16f) : new Color(1, 1, 1, 0.04f), 18);
                if (sel) RRLine(r, new Color(1f, 0.42f, 0.17f, 0.7f), 18, 2f);
                if (GUI.Button(new Rect(r.x, r.y, r.width - 210, r.height), GUIContent.none, GUIStyle.none) && !dragged)
                {
                    previewCar = i; PreviewCar(i); Sfx.I.Play("click");
                }
                var ic = new Rect(r.x + 12, r.y + 14, 64, 64);
                RR(ic, new Color(0, 0, 0, 0.3f), 16);
                Icon(new Rect(ic.x + 8, ic.y + 8, 48, 48), Save.Owned(i) ? "car" : "lock", Save.Owned(i) ? Save.PaintColor(i) : Muted);
                Txt(new Rect(r.x + 92, r.y + 8, 220, 40), def.name.ToUpper(), 32, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
                int lv = Mastery.Level(i);
                Txt(new Rect(r.x + 300, r.y + 8, 80, 40), "LV " + lv, 22, Gold, TextAnchor.MiddleLeft, F.Bold, 0f);
                Bar(new Rect(r.x + 372, r.y + 22, r.width - 600, 12), Mastery.Progress(i), Gold, new Color(1, 1, 1, 0.1f));
                Txt(new Rect(r.x + 92, r.y + 44, r.width - 310, 50), def.perkText, 21, Muted, TextAnchor.UpperLeft, F.Semi, 0f);
                // stat bars
                var st = def.Stats;
                float bwid = (r.width - 236) / 4f;
                for (int k = 0; k < 4; k++)
                {
                    float bx = r.x + 12 + k * (bwid + 4);
                    Txt(new Rect(bx, r.yMax - 58, bwid, 24), StatNames[k], 17, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
                    for (int q = 0; q < 5; q++)
                        RR(new Rect(bx + q * (bwid / 5f), r.yMax - 30, bwid / 5f - 4, 10), q < st[k] ? UpCols[k * 1 % UpCols.Length] : new Color(1, 1, 1, 0.12f), 5);
                }
                var b = new Rect(r.xMax - 196, r.y + 16, 184, 66);
                if (Save.Car == i) { RR(b, new Color(1, 1, 1, 0.06f), 20); Txt(b, "IN USE", 26, Gold, TextAnchor.MiddleCenter, F.Bold, 0f); }
                else if (Save.Owned(i)) { if (Btn(b, "SELECT", Blue, null, 28, true, 20)) { Save.Car = i; previewCar = i; RefreshPlayerCar(i); } }
                else if (def.price < 0) { RR(b, new Color(1, 1, 1, 0.06f), 20); Txt(new Rect(b.x + 6, b.y, b.width - 12, b.height), "FINISH THE ROAD TRIP", 17, Gold, TextAnchor.MiddleCenter, F.Bold, 0f); }
                else if (Btn(b, def.price.ToString("N0"), Green, "coin", 28, Save.Coins >= def.price, 20))
                {
                    Save.Coins -= def.price; Save.Own(i); Save.Car = i; previewCar = i; RefreshPlayerCar(i); Sfx.I.Play("buy");
                    Toast(def.name + " is yours!");
                    Achievements.Check("cars");
                }
                if (Btn(new Rect(r.xMax - 196, r.y + 90, 184, 56), "TEST DRIVE", Slate, "play", 22, true, 18)) { previewCar = i; StartRun(true); }
            }
            EndScroll(area, "cars", n * rowH + 10);
        }

        void PreviewCar(int i) => RefreshPlayerCar(i);

        // ---------- looks ----------

        string plateEdit;

        void LooksTab(Rect p)
        {
            int car = Save.Car;
            var area = new Rect(p.x + 8, p.y + 8, p.width - 16, p.height - 16);
            float H = 2020f + SeasonalHeight();
            float oy = BeginScroll("looks", area, H);
            float w = area.width - 24, x = 12, y = oy + 10;

            // paint
            Section(ref y, x, w, "paint", "PAINT");
            int cols = 7;
            float cs = (w - (cols - 1) * 10) / cols;
            int total = Cars.FirstEventPaint + 2;   // seasonal paints are under SEASONAL ITEMS
            for (int i = 0; i < total; i++)
            {
                int paint = i == 0 ? -1 : i == 1 ? -2 : i - 2; // factory, signature, then paints
                var r = new Rect(x + (i % cols) * (cs + 10), y + (i / cols) * (cs + 10), cs, cs);
                Color col = paint == -1 ? Cars.All[car].defaultPaint : paint == -2 ? Cars.Signature[car] : Cars.Paints[paint];
                bool sel = Save.Paint(car) == paint;
                bool owned = paint == -1 || (paint == -2 ? Mastery.SignatureUnlocked(car) : Save.PaintOwned(paint));
                RR(r, col, cs * 0.5f);
                GUI.DrawTexture(r, tGrad, ScaleMode.StretchToFill, true, 0, Color.white, 0, cs * 0.5f);
                RRLine(r, sel ? Color.white : new Color(1, 1, 1, 0.15f), cs * 0.5f, sel ? 5f : 2f);
                Color tc = col.grayscale > 0.6f ? new Color(0, 0, 0, 0.85f) : Color.white;
                if (sel) Icon(new Rect(r.center.x - 16, r.center.y - 16, 32, 32), "check", tc);
                else if (!owned) Icon(new Rect(r.center.x - 13, r.center.y - 13, 26, 26), "lock", tc);
                if (paint == -2 && !sel) Icon(new Rect(r.x + 4, r.y + 4, 22, 22), "star", Gold);
                if (paint >= 0 && Cars.IsMapPaint(paint) && !owned) Icon(new Rect(r.x + 4, r.y + 4, 22, 22), "road", Gold);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && !dragged)
                {
                    if (owned) { Save.SetPaint(car, paint); RefreshPlayerCar(car); Sfx.I.Play("click"); }
                    else if (paint == -2) Toast("Signature paint: reach mastery level 5 with this car");
                    else if (Cars.IsMapPaint(paint)) Toast(Cars.SpecialPaintHint(paint));
                    else if (Buy(Cars.PaintPrice)) { Save.OwnPaint(paint); Save.SetPaint(car, paint); RefreshPlayerCar(car); }
                }
            }
            int rows = (total + cols - 1) / cols;
            y += rows * (cs + 10) + 6;
            Txt(new Rect(x, y, w, 52), "Paints cost " + Cars.PaintPrice + ". Star: signature paint (mastery 5). Road: road trip rewards.", 19, Muted, TextAnchor.UpperLeft, F.Semi, 0f);
            y += 60;

            // rims
            Section(ref y, x, w, "gear", "RIMS");
            y = Options(car, "rim", Looks.RimNames, Looks.RimPrice, x, y, w);
            Swatches(car, "rimc", CarArt.Custom.Base, x, y, w, Looks.RimColorNames);
            y += 70;

            // spoiler
            Section(ref y, x, w, "car", "SPOILER");
            y = Options(car, "spoiler", Looks.SpoilerNames, Looks.SpoilerPrice, x, y, w) + 6;

            // livery
            Section(ref y, x, w, "flag", "LIVERY");
            y = Options(car, "livery", Looks.LiveryNames, Looks.LiveryPrice, x, y, w);
            Txt(new Rect(x, y, 200, 56), "DECAL COLOUR", 20, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
            Swatches(car, "second", Looks.Second, x + 180, y, w - 180, null);
            y += 70;
            if (Looks.Get(car, "livery") == 5)
            {
                int num = Looks.Get(car, "num");
                Txt(new Rect(x, y, 200, 64), "RACE NUMBER", 20, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
                if (Btn(new Rect(x + 200, y, 70, 64), "-", Slate, null, 34, true, 16)) { Looks.Set(car, "num", (num + 98) % 100); RefreshPlayerCar(car); }
                Txt(new Rect(x + 280, y, 100, 64), num.ToString(), 40, Color.white, TextAnchor.MiddleCenter, F.Title, 0f);
                if (Btn(new Rect(x + 390, y, 70, 64), "+", Slate, null, 34, true, 16)) { Looks.Set(car, "num", (num + 1) % 100); RefreshPlayerCar(car); }
                y += 80;
            }

            // underglow
            Section(ref y, x, w, "star", "NEON UNDERGLOW");
            if (!Looks.GlowOwned)
            {
                if (Btn(new Rect(x, y, w, 72), "UNLOCK  " + Looks.GlowPrice, Green, "coin", 28, Save.Coins >= Looks.GlowPrice, 20) && !dragged && Buy(Looks.GlowPrice)) Looks.OwnGlow();
                y += 90;
            }
            else
            {
                int g = Looks.Get(car, "glow");
                float gw = (w - 5 * 10) / 6f;
                for (int i = 0; i < 6; i++)
                {
                    var r = new Rect(x + i * (gw + 10), y, gw, 60);
                    Color c = i == 0 ? new Color(1, 1, 1, 0.08f) : Looks.GlowColors[i];
                    RR(r, c, 16);
                    RRLine(r, g == i ? Color.white : new Color(1, 1, 1, 0.15f), 16, g == i ? 4f : 2f);
                    Txt(r, Looks.GlowNames[i].ToUpper(), 18, i == 0 ? Muted : Color.black, TextAnchor.MiddleCenter, F.Bold, 0f);
                    if (GUI.Button(r, GUIContent.none, GUIStyle.none) && !dragged) { Looks.Set(car, "glow", i); RefreshPlayerCar(car); Sfx.I.Play("click"); }
                }
                y += 80;
            }

            // plate
            Section(ref y, x, w, "road", "NUMBER PLATE");
            if (plateEdit == null) plateEdit = Looks.Plate;
            var pr = new Rect(x, y, w - 200, 72);
            RR(pr, Pal.H("F2F2F2"), 12);
            RRLine(pr, Pal.H("1E3A8A"), 12, 4f);
            var ts = new GUIStyle(St(40, TextAnchor.MiddleCenter, F.Bold));
            ts.normal.textColor = Pal.H("111111"); ts.focused.textColor = Pal.H("111111");
            plateEdit = GUI.TextField(pr, plateEdit, 8, ts).ToUpper();
            if (Btn(new Rect(x + w - 184, y, 184, 72), "SAVE", Blue, "check", 26, plateEdit != Looks.Plate, 20))
            {
                Looks.Plate = plateEdit.Trim().Length == 0 ? "HWY 777" : plateEdit.Trim();
                plateEdit = Looks.Plate;
                RefreshPlayerCar(car);
            }
            y += 100;

            SeasonalLooks(ref y, x, w, car);

            // prestige looks (earned by finishing the road trip)
            Section(ref y, x, w, "crown", "PRESTIGE LOOKS");
            PrestigeToggle(ref y, x, w, "GOLD NUMBER PLATE", "prest_plate", "use_gold_plate", "Finish the road trip", car);
            PrestigeToggle(ref y, x, w, "LIGHT TRAILS", "prest_trail", "use_trail", "Finish the road trip 3 times", car);
            EndScroll(area, "looks", H);
        }

        void Section(ref float y, float x, float w, string icon, string title)
        {
            Icon(new Rect(x, y + 4, 30, 30), icon, Primary);
            Txt(new Rect(x + 40, y, w - 40, 38), title, 26, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
            y += 48;
        }

        bool Buy(int price)
        {
            if (Save.Coins < price) { Toast("Not enough coins"); return false; }
            Save.Coins -= price;
            Sfx.I.Play("buy");
            Stats.Add("looks");
            return true;
        }

        /// <summary>A row of named options with prices; locked ones are bought on tap. Returns the new y.</summary>
        float Options(int car, string kind, string[] names, int[] prices, float x, float y, float w)
        {
            int cur = Looks.Get(car, kind);
            int n = names.Length;
            int perRow = n > 4 ? 3 : n;
            float bw = (w - (perRow - 1) * 10) / perRow;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x + (i % perRow) * (bw + 10), y + (i / perRow) * 82, bw, 72);
                bool owned = prices[i] == 0 || Looks.Owned(kind, i);
                bool sel = cur == i;
                RR(r, sel ? new Color(1f, 0.42f, 0.17f, 0.3f) : new Color(1, 1, 1, 0.06f), 16);
                RRLine(r, sel ? Primary : new Color(1, 1, 1, 0.12f), 16, sel ? 3f : 2f);
                Txt(new Rect(r.x, r.y + 4, r.width, owned ? r.height - 8 : 36), names[i].ToUpper(), 21, Color.white, TextAnchor.MiddleCenter, F.Bold, 0f);
                if (!owned)
                {
                    Icon(new Rect(r.center.x - 40, r.y + 42, 20, 20), "coin", Gold);
                    Txt(new Rect(r.center.x - 16, r.y + 36, 80, 32), prices[i].ToString(), 20, Gold, TextAnchor.MiddleLeft, F.Bold, 0f);
                }
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && !dragged)
                {
                    if (owned) { Looks.Set(car, kind, i); RefreshPlayerCar(car); Sfx.I.Play("click"); }
                    else if (Buy(prices[i])) { Looks.Own(kind, i); Looks.Set(car, kind, i); RefreshPlayerCar(car); }
                }
            }
            return y + ((n + perRow - 1) / perRow) * 82 + 4;
        }

        void Swatches(int car, string kind, Color[] colors, float x, float y, float w, string[] names)
        {
            int cur = Looks.Get(car, kind);
            float s = 56;
            for (int i = 0; i < colors.Length; i++)
            {
                var r = new Rect(x + i * (s + 12), y, s, s);
                RR(r, colors[i], s * 0.5f);
                RRLine(r, cur == i ? Color.white : new Color(1, 1, 1, 0.2f), s * 0.5f, cur == i ? 4f : 2f);
                bool locked = kind == "rimc" && i == 4 && !Mastery.ChromeRims(car);
                if (locked) Icon(new Rect(r.center.x - 12, r.center.y - 12, 24, 24), "lock", Pal.H("455A64"));
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && !dragged)
                {
                    if (locked) { Toast("Chrome rims: reach mastery level 10 with this car"); continue; }
                    Looks.Set(car, kind, i); RefreshPlayerCar(car); Sfx.I.Play("click");
                }
            }
            if (names != null && cur < names.Length) Txt(new Rect(x + colors.Length * (s + 12) + 6, y, 200, s), names[cur].ToUpper(), 22, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
        }

        // ---------- ghost race ----------

        string codeEdit = "", nameEdit;

        void GhostsUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.02f, 0.03f, 0.05f, 0.6f));
            Header("GHOST RACE", () => screen = Screen2.Title);
            float y = TopInset + 140;

            // your ghost + name
            var me = new Rect(24, y, VW - 48, 250);
            Panel(me, 28);
            var mine = MyGhost;
            Txt(new Rect(me.x + 24, me.y + 16, 300, 40), "YOUR GHOST", 26, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
            Txt(new Rect(me.x + 24, me.y + 52, me.width - 48, 50), mine != null ? mine.dist.ToString("N0") + " m  ·  " + Cars.All[mine.car].name : "Drive a run to make one", 34, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
            Pill(new Rect(me.xMax - 250, me.y + 18, 226, 56), new Color(0.05f, 0.65f, 0.64f, 0.25f), null, Color.white, "CODE  " + ShareCode, 26, Pal.H("5EEAD4"));
            if (nameEdit == null) nameEdit = Save.DriverName;
            var nr = new Rect(me.x + 24, me.y + 120, me.width - 260, 64);
            RR(nr, new Color(1, 1, 1, 0.08f), 14);
            var ts = new GUIStyle(St(30, TextAnchor.MiddleLeft, F.Bold)) { padding = new RectOffset(16, 16, 0, 0) };
            ts.normal.textColor = Color.white; ts.focused.textColor = Color.white;
            nameEdit = GUI.TextField(nr, nameEdit, 14, ts);
            if (nameEdit.Length == 0) Txt(new Rect(nr.x + 16, nr.y, nr.width, nr.height), "Your driver name", 28, new Color(1, 1, 1, 0.35f), TextAnchor.MiddleLeft, F.Semi, 0f);
            if (Btn(new Rect(me.xMax - 222, me.y + 120, 198, 64), "SAVE NAME", Slate, null, 24, nameEdit.Trim() != Save.DriverName, 18)) { Save.DriverName = nameEdit.Trim(); RepublishGhost(); Toast("Name saved"); }
            if (mine != null && Btn(new Rect(me.x + 24, me.y + 196 - 4, me.width - 48, 50), "RACE YOUR OWN GHOST", Slate, "play", 22, true, 16)) StartRun(false, mine);
            y += 270;

            // by code
            var cr = new Rect(24, y, VW - 48, 96);
            Panel(cr, 24);
            var ci = new Rect(cr.x + 20, cr.y + 16, cr.width - 240, 64);
            RR(ci, new Color(1, 1, 1, 0.08f), 14);
            var cs = new GUIStyle(St(30, TextAnchor.MiddleLeft, F.Bold)) { padding = new RectOffset(16, 16, 0, 0) };
            cs.normal.textColor = Color.white; cs.focused.textColor = Color.white;
            codeEdit = GUI.TextField(ci, codeEdit, 8, cs).ToUpper();
            if (codeEdit.Length == 0) Txt(new Rect(ci.x + 16, ci.y, ci.width, ci.height), "Friend's code", 28, new Color(1, 1, 1, 0.35f), TextAnchor.MiddleLeft, F.Semi, 0f);
            var found = FindByCode(codeEdit);
            if (Btn(new Rect(cr.xMax - 204, cr.y + 16, 184, 64), "RACE", Primary, "play", 28, found != null, 18)) StartRun(false, found);
            y += 116;

            // online list
            Txt(new Rect(30, y, VW - 60, 40), "TOP GHOSTS  ·  " + NetStatus.ToUpper(), 22, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
            y += 46;
            var list = new List<Ghost>(ghosts.Values);
            list.Sort((a, b) => { int fa = Friends.Is(a.id) ? 1 : 0, fb = Friends.Is(b.id) ? 1 : 0; return fa != fb ? fb.CompareTo(fa) : b.dist.CompareTo(a.dist); });
            var area = new Rect(24, y, VW - 48, VH - y - BotInset - 20);
            Panel(area, 24);
            float rowH = 92;
            float oy = BeginScroll("ghosts", new Rect(area.x + 6, area.y + 6, area.width - 12, area.height - 12), Mathf.Max(1, list.Count) * rowH);
            if (list.Count == 0)
                Txt(new Rect(0, oy + 20, area.width - 12, 60), mq != null && mq.state == Mqtt.St.Failed ? "Can't reach the Agora server" : "No ghosts yet. Be the first!", 26, Muted, TextAnchor.MiddleCenter, F.Semi, 0f);
            for (int i = 0; i < list.Count && i < 50; i++)
            {
                var g = list[i];
                var r = new Rect(6, oy + i * rowH + 4, area.width - 30, rowH - 10);
                if (r.yMax < 0 || r.y > area.height) continue;
                RR(r, g.mine ? new Color(0.05f, 0.65f, 0.64f, 0.18f) : new Color(1, 1, 1, 0.04f), 16);
                Txt(new Rect(r.x + 14, r.y, 50, r.height), (i + 1).ToString(), 30, i < 3 ? Gold : Muted, TextAnchor.MiddleCenter, F.Title, 0f);
                Txt(new Rect(r.x + 74, r.y + 6, r.width - 300, 40), g.name, 28, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
                Badges(new Rect(r.x + 74 + Mathf.Min(r.width - 300, St(28, TextAnchor.MiddleLeft, F.Bold).CalcSize(new GUIContent(g.name)).x) + 10, r.y + 12, 140, 28), g.mine ? Trip.Laps : g.prestige, false);
                Txt(new Rect(r.x + 74, r.y + 42, r.width - 300, 32), Cars.All[g.car].name + (g.mine ? "  ·  you" : Friends.Is(g.id) ? "  ·  friend" : ""), 20, Friends.Is(g.id) && !g.mine ? Gold : Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
                Txt(new Rect(r.xMax - 330, r.y, 150, r.height), g.dist.ToString("N0") + " m", 26, Color.white, TextAnchor.MiddleRight, F.Bold, 0f);
                if (Btn(new Rect(r.xMax - 164, r.y + 12, 150, r.height - 24), "RACE", Primary, null, 24, true, 16)) StartRun(false, g);
            }
            EndScroll(new Rect(area.x + 6, area.y + 6, area.width - 12, area.height - 12), "ghosts", list.Count * rowH);
        }

        // ---------- awards ----------

        void AwardsUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.02f, 0.03f, 0.05f, 0.6f));
            Header("AWARDS", () => screen = Screen2.Title);
            float y = TopInset + 130;
            Txt(new Rect(30, y, VW - 60, 44), Achievements.Count + " OF " + Achievements.All.Length + " EARNED", 28, Color.white, TextAnchor.MiddleLeft, F.Bold);
            Bar(new Rect(30, y + 50, VW - 60, 14), Achievements.Count / (float)Achievements.All.Length, Gold, new Color(1, 1, 1, 0.1f));
            y += 84;
            var area = new Rect(24, y, VW - 48, VH - y - BotInset - 20);
            Panel(area, 24);
            var inner = new Rect(area.x + 6, area.y + 6, area.width - 12, area.height - 12);
            float rowH = 116;
            var all = Achievements.All;
            float oy = BeginScroll("awards", inner, all.Length * rowH);
            for (int i = 0; i < all.Length; i++)
            {
                var a = all[i];
                var r = new Rect(6, oy + i * rowH + 4, inner.width - 24, rowH - 10);
                if (r.yMax < 0 || r.y > inner.height) continue;
                bool done = Achievements.Done(a);
                RR(r, done ? new Color(1f, 0.77f, 0.19f, 0.12f) : new Color(1, 1, 1, 0.04f), 16);
                var ic = new Rect(r.x + 12, r.y + (r.height - 64) * 0.5f, 64, 64);
                RR(ic, done ? Gold : new Color(1, 1, 1, 0.08f), 32);
                Icon(new Rect(ic.x + 14, ic.y + 14, 36, 36), done ? a.icon : "lock", done ? Color.black : Muted);
                Txt(new Rect(r.x + 92, r.y + 6, r.width - 240, 38), a.name.ToUpper(), 26, done ? Gold : Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
                Txt(new Rect(r.x + 92, r.y + 40, r.width - 240, 30), a.desc, 21, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
                if (!done)
                {
                    int v = Mathf.Min(Achievements.Value(a.key), a.target);
                    Bar(new Rect(r.x + 92, r.y + 78, r.width - 250, 12), v / (float)a.target, Primary, new Color(1, 1, 1, 0.1f));
                }
                Pill(new Rect(r.xMax - 140, r.y + (r.height - 50) * 0.5f, 128, 50), new Color(0, 0, 0, 0.3f), done ? "check" : "coin", done ? Green : Gold, a.reward.ToString(), 24, done ? Muted : Gold);
            }
            EndScroll(inner, "awards", all.Length * rowH);
        }

        // ---------- HUD extras ----------

        Rect HornRect => new Rect(Save.LeftHanded ? VW - 150 : 20, VH - BotInset - 150, 130, 130);
        Texture2D tCrack;

        void HudExtras(float top)
        {
            HudEvents(top);
            // horn
            if (screen == Screen2.Run && !crashed)
            {
                var hr = HornRect;
                float k = hornT > 0f ? 1f - hornT / HornCooldown : 1f;
                RR(hr, new Color(0.04f, 0.05f, 0.08f, 0.72f), hr.width * 0.5f);
                if (k < 1f) RR(new Rect(hr.x, hr.yMax - hr.height * k, hr.width, hr.height * k), new Color(1, 1, 1, 0.08f), hr.width * 0.5f);
                RRLine(hr, CurCar.siren ? new Color(0.3f, 0.5f, 1f, 0.8f) : new Color(1, 1, 1, 0.15f), hr.width * 0.5f, 3f);
                Icon(new Rect(hr.center.x - 30, hr.center.y - 38, 60, 60), "sound", k >= 1f ? Color.white : Muted);
                Txt(new Rect(hr.x, hr.y + 82, hr.width, 30), CurCar.siren ? "SIREN" : "HORN", 20, k >= 1f ? Color.white : Muted, TextAnchor.MiddleCenter, F.Bold, 0f);
                if (GUI.Button(hr, GUIContent.none, GUIStyle.none)) Honk();
            }

            // event banner
            if (eventT > 0f && !crashed)
            {
                float a = Mathf.Clamp01(Mathf.Min(eventT * 3f, (3.5f - eventT) * 6f + 1f));
                var st = St(28, TextAnchor.MiddleCenter, F.Bold);
                float w = Mathf.Min(VW - 40, st.CalcSize(new GUIContent(eventMsg)).x + 90);
                var r = new Rect(VW * 0.5f - w * 0.5f, top + 312, w, 64);
                bool warn = eventMsg.Contains("BEHIND") || eventMsg.Contains("ROADWORKS") || eventMsg.Contains("BLOCKED");
                Color c = warn ? Pal.H("F59E0B") : Pal.H("0EA5A4");
                RR(r, new Color(c.r, c.g, c.b, 0.92f * a), 32);
                Txt(r, eventMsg, 28, new Color(1, 1, 1, a), TextAnchor.MiddleCenter, F.Bold, 0.3f);
            }

            // emergency vehicle warning: flashing lights at the bottom, over its lane
            if (emergencyWarn > 0f || (emergencyCar != null && emergencyCar.t.position.z < -2f))
            {
                int lane = emergencyCar != null ? (emergencyCar.Changing ? emergencyCar.laneTo : emergencyCar.lane) : emergencyLane;
                float lx = Mathf.Clamp(VW * 0.5f + (World.LaneX(lane) - px) / World.Lane * VW * 0.3f, 100f, VW - 100f);
                bool f = Mathf.Repeat(Time.time * 4f, 1f) < 0.5f;
                var r = new Rect(lx - 80, VH - BotInset - 330, 160, 60);
                RR(r, f ? new Color(0.9f, 0.1f, 0.1f, 0.85f) : new Color(0.1f, 0.3f, 1f, 0.85f), 30);
                Txt(r, "MAKE WAY", 24, Color.white, TextAnchor.MiddleCenter, F.Bold, 0.3f);
                GUI.DrawTexture(new Rect(lx - 20, r.yMax + 6, 40, 40), Icons.Get("back"), ScaleMode.ScaleToFit, true, 0, Color.white, 0, 0);
            }

            // rear-view mirror (flipped left-right like a real mirror)
            if (mirrorK > 0f && mirrorRT != null)
            {
                float mw = 420f, mh = 140f;
                var mr = new Rect(VW * 0.5f - mw * 0.5f, top + 380 - (1f - mirrorK) * 40f, mw, mh);
                bool f = Mathf.Repeat(Time.time * 2.5f, 1f) < 0.5f;
                RR(new Rect(mr.x - 8, mr.y - 8, mr.width + 16, mr.height + 16), f ? new Color(0.9f, 0.1f, 0.1f, 0.9f * mirrorK) : new Color(0.15f, 0.35f, 1f, 0.9f * mirrorK), 26);
                GUI.DrawTextureWithTexCoords(mr, mirrorRT, new Rect(1f, 0f, -1f, 1f), false);
                Txt(new Rect(mr.x, mr.yMax + 10, mr.width, 30), "REAR VIEW", 18, new Color(1, 1, 1, 0.8f * mirrorK), TextAnchor.MiddleCenter, F.Bold, 0.5f);
            }

            // ghost gap
            if (raceGhost != null && !crashed)
            {
                float lead = GhostLead;
                bool ahead = lead > 0f;
                string t = "GHOST " + (ahead ? "+" : "") + Mathf.RoundToInt(lead) + " m";
                Pill(new Rect(VW * 0.5f - 130, top + 246, 260, 54), ahead ? new Color(0.94f, 0.27f, 0.27f, 0.85f) : new Color(0.13f, 0.77f, 0.37f, 0.85f), "eye", Color.white, t, 26, Color.white);
            }
            if (testDrive)
                Pill(new Rect(VW * 0.5f - 150, top + 246, 300, 54), new Color(0.18f, 0.5f, 0.93f, 0.85f), "car", Color.white, "TEST DRIVE  " + Mathf.CeilToInt(Mathf.Max(0f, 40f - runTime)) + "s", 26, Color.white);

            // cracked glass in the driver's view after hits
            if (FirstPerson && damage > 0 && !crashed)
            {
                if (tCrack == null) tCrack = MakeCrack();
                float s = VW * 0.9f;
                GUI.DrawTexture(new Rect(VW * 0.5f - s * 0.2f, VH * 0.18f, s, s), tCrack, ScaleMode.ScaleToFit, true, 0, new Color(1, 1, 1, Mathf.Min(1f, 0.35f + damage * 0.2f)), 0, 0);
            }
        }

        /// <summary>A star-shaped crack for the windscreen, drawn once.</summary>
        static Texture2D MakeCrack()
        {
            const int S = 256;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S];
            var r = new System.Random(4);
            void Line(float x0, float y0, float x1, float y1, float a)
            {
                int n = (int)(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) * 1.5f) + 1;
                for (int i = 0; i <= n; i++)
                {
                    float k = i / (float)n;
                    int x = (int)Mathf.Lerp(x0, x1, k), y = (int)Mathf.Lerp(y0, y1, k);
                    for (int dx = 0; dx <= 1; dx++)
                    {
                        int xx = x + dx;
                        if (xx < 0 || y < 0 || xx >= S || y >= S) continue;
                        byte v = (byte)Mathf.Max(px[y * S + xx].a, a * 255 * (1f - k * 0.6f));
                        px[y * S + xx] = new Color32(235, 240, 245, v);
                    }
                }
            }
            float cx = S * 0.3f, cy = S * 0.6f;
            for (int k = 0; k < 11; k++)
            {
                float ang = k * Mathf.PI * 2f / 11f + (float)r.NextDouble() * 0.4f;
                float x = cx, y = cy, len = 40f + (float)r.NextDouble() * 110f;
                for (int seg = 0; seg < 4; seg++)
                {
                    float a2 = ang + ((float)r.NextDouble() - 0.5f) * 0.6f;
                    float nx = x + Mathf.Cos(a2) * len / 4f, ny = y + Mathf.Sin(a2) * len / 4f;
                    Line(x, y, nx, ny, 0.9f);
                    if (r.NextDouble() < 0.35)
                    {
                        float b = a2 + (r.NextDouble() < 0.5 ? 0.8f : -0.8f);
                        Line(nx, ny, nx + Mathf.Cos(b) * 20f, ny + Mathf.Sin(b) * 20f, 0.6f);
                    }
                    x = nx; y = ny;
                }
            }
            for (int ring = 1; ring <= 2; ring++)
            {
                float rad = ring * 16f;
                for (int k = 0; k < 18; k++)
                {
                    float a0 = k * Mathf.PI / 9f, a1 = (k + 1) * Mathf.PI / 9f;
                    Line(cx + Mathf.Cos(a0) * rad, cy + Mathf.Sin(a0) * rad, cx + Mathf.Cos(a1) * rad * 1.1f, cy + Mathf.Sin(a1) * rad * 1.1f, 0.5f);
                }
            }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }
    }
}
