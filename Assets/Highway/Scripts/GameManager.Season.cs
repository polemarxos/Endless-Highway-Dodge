using UnityEngine;

namespace Highway
{
    /// <summary>Seasonal event screens: the title banner, the event track (25 items per event) and SEASONAL ITEMS in LOOKS.</summary>
    public partial class GameManager
    {
        Screen2 eventBack = Screen2.Title;
        int eventTab = -1;   // which event the track screen shows (0..5)

        static readonly string[] FestDates = { "15 Dec – 8 Jan", "the week around Orthodox Easter", "7 – 15 February", "24 October – 1 November", "around Chinese New Year", "21 June – 31 August" };

        static string ShortName(Cosmetics.Item it)
        {
            string n = it.name;
            foreach (var suf in new[] { " Paint", " Rims", " Underglow", " Trail", " Livery", " Horn", " Theme", " Plate" })
                if (n.EndsWith(suf)) return n.Substring(0, n.Length - suf.Length);
            return n;
        }

        void OpenEvents(Screen2 back) { eventBack = back; eventTab = -1; screen = Screen2.Event; }

        /// <summary>The seasonal event banner on the title screen (tap: the event track).</summary>
        void FestivalPill(Rect r)
        {
            var f = Festival.Current;
            if (f == Fest.None) return;
            Color c = Festival.ColorOf(f);
            RR(r, new Color(c.r * 0.35f, c.g * 0.35f, c.b * 0.35f, 0.92f), r.height * 0.5f);
            RRLine(r, c, r.height * 0.5f, 2f);
            Icon(new Rect(r.x + 14, r.y + 9, r.height - 18, r.height - 18), Festival.IconOf(f), c);
            int n = Cosmetics.OwnedCount(f);
            string t = Festival.Name(f).ToUpper() + " EVENT  ·  " + n + " / " + Cosmetics.PerEvent + " ITEMS" +
                       (n < Cosmetics.PerEvent ? "  ·  NEXT IN " + NextIn(f) : "  ·  COMPLETE!");
            Txt(new Rect(r.x + r.height + 6, r.y, r.width - r.height - 60, r.height), t, 19, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
            Icon(new Rect(r.xMax - 44, r.y + r.height * 0.5f - 14, 28, 28), "play", c);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { Sfx.I.Play("click"); OpenEvents(Screen2.Title); }
        }

        static string NextIn(Fest f)
        {
            int d = Festival.Driven(f), next = (d / Cosmetics.StepMetres + 1) * Cosmetics.StepMetres;
            return ((next - d) / 1000f).ToString("0.0") + " KM";
        }

        /// <summary>The road trip map's event button.</summary>
        void EventButton(Rect r)
        {
            var f = Festival.Current;
            Color c = f != Fest.None ? Festival.ColorOf(f) : Pal.H("1E5AA8");
            if (Btn(r, "", new Color(c.r * 0.6f, c.g * 0.6f, c.b * 0.6f), null, 22, true, 20)) OpenEvents(Screen2.Map);
            Icon(new Rect(r.x + 18, r.y + 20, 44, 44), f != Fest.None ? Festival.IconOf(f) : "gift", Color.white);
            Txt(new Rect(r.x + 74, r.y + 6, r.width - 90, 40), f != Fest.None ? Festival.Name(f).ToUpper() + " TRACK" : "SEASONAL EVENTS", 22, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
            Txt(new Rect(r.x + 74, r.y + 42, r.width - 90, 30), f != Fest.None ? Cosmetics.OwnedCount(f) + " / 25 items  ·  next in " + NextIn(f).ToLower() : "25 items to earn in every event", 17, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleLeft, F.Semi, 0f);
        }

        // ---------- the event track ----------

        void EventUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.04f, 0.04f, 0.06f, 0.95f));
            Header("SEASONAL EVENTS", () => screen = eventBack);
            var now = Festival.Current;
            if (eventTab < 0) eventTab = now != Fest.None ? (int)now - 1 : 0;
            var f = (Fest)(eventTab + 1);
            Color fc = Festival.ColorOf(f);
            float y = TopInset + 126;

            // the six events
            float cw = (VW - 48 - 5 * 10) / 6f;
            for (int e = 0; e < Cosmetics.Events; e++)
            {
                var ef = (Fest)(e + 1);
                var r = new Rect(24 + e * (cw + 10), y, cw, 96);
                Color ec = Festival.ColorOf(ef);
                bool sel = e == eventTab;
                RR(r, sel ? new Color(ec.r * 0.45f, ec.g * 0.45f, ec.b * 0.45f, 1f) : new Color(1, 1, 1, 0.06f), 18);
                RRLine(r, sel ? ec : new Color(1, 1, 1, 0.12f), 18, sel ? 3f : 1.5f);
                Icon(new Rect(r.center.x - 22, r.y + 12, 44, 44), Festival.IconOf(ef), ec);
                Txt(new Rect(r.x, r.y + 60, r.width, 28), Cosmetics.OwnedCount(ef) + "/25", 18, sel ? Color.white : Muted, TextAnchor.MiddleCenter, F.Bold, 0f);
                if (ef == now) RR(new Rect(r.xMax - 18, r.y + 8, 10, 10), Pal.H("39FF6A"), 5);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && !dragged) { eventTab = e; Sfx.I.Play("click"); }
            }
            y += 110;

            // this event
            var card = new Rect(24, y, VW - 48, 150);
            Panel(card, 22);
            bool on = f == now;
            int owned = Cosmetics.OwnedCount(f);
            Txt(new Rect(card.x + 24, card.y + 10, card.width - 48, 44), Festival.Name(f).ToUpper() + (on ? "  ·  ON NOW" : ""), 30, on ? fc : Color.white, TextAnchor.MiddleLeft, F.Title, 0f);
            if (on)
            {
                float km = Festival.Driven(f) / 1000f;
                Txt(new Rect(card.x + 24, card.y + 54, card.width - 48, 32), "Driven " + km.ToString("0.0") + " km  ·  one item every 2 km  ·  " + (owned < 25 ? "next in " + NextIn(f).ToLower() : "all 25 earned!"), 20, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
                Bar(new Rect(card.x + 24, card.y + 100, card.width - 48, 18), Mathf.Clamp01(Festival.Driven(f) / (float)(Cosmetics.PerEvent * Cosmetics.StepMetres)), fc, new Color(1, 1, 1, 0.1f));
            }
            else
            {
                Txt(new Rect(card.x + 24, card.y + 54, card.width - 48, 32), "Comes back " + FestDates[eventTab] + ".", 20, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
                Txt(new Rect(card.x + 24, card.y + 90, card.width - 48, 40), owned + " of 25 items earned. Drive during the event to earn the rest.", 20, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
            }
            y += 166;
            Txt(new Rect(30, y, VW - 60, 34), "TAP AN ITEM YOU OWN TO PUT IT ON YOUR " + Cars.All[Save.Car].name.ToUpper(), 18, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
            y += 40;

            // the track: 5 x 5
            var area = new Rect(24, y, VW - 48, VH - y - BotInset - 16);
            float gw = (area.width - 4 * 10) / 5f, gh = 200f;
            float H = 5 * (gh + 10);
            float oy = BeginScroll("event", area, H);
            int car = Save.Car;
            for (int s = 0; s < Cosmetics.PerEvent; s++)
            {
                var it = Cosmetics.Get(f, s);
                var r = new Rect(area.x + (s % 5) * (gw + 10) - area.x, oy + (s / 5) * (gh + 10), gw, gh);
                bool got = Cosmetics.Owned(f, s), eq = got && Cosmetics.Equipped(car, it);
                RR(r, got ? new Color(1, 1, 1, 0.08f) : new Color(1, 1, 1, 0.03f), 18);
                RRLine(r, eq ? Color.white : got ? new Color(fc.r, fc.g, fc.b, 0.6f) : new Color(1, 1, 1, 0.1f), 18, eq ? 4f : 1.5f);
                Txt(new Rect(r.x + 10, r.y + 6, r.width - 20, 24), ((s + 1) * 2) + " KM", 15, got ? fc : Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
                ItemSwatch(new Rect(r.center.x - 34, r.y + 34, 68, 68), it, got);
                Txt(new Rect(r.x + 6, r.y + 108, r.width - 12, 22), Cosmetics.KindLabel(it.kind), 14, got ? fc : Muted, TextAnchor.MiddleCenter, F.Bold, 0f);
                Txt(new Rect(r.x + 6, r.y + 130, r.width - 12, 60), ShortName(it), 17, got ? Color.white : Muted, TextAnchor.UpperCenter, F.Bold, 0f);
                if (eq) Icon(new Rect(r.xMax - 34, r.y + 6, 26, 26), "check", Color.white);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && !dragged)
                {
                    if (!got) { Toast(on ? "Drive " + ((s + 1) * 2) + " km during " + Festival.Name(f) + " to earn it" : "Comes back " + FestDates[eventTab]); continue; }
                    Cosmetics.Toggle(car, it);
                    RefreshPlayerCar(car);
                    if (it.kind == Cosmetics.Kind.Horn && Cosmetics.Equipped(car, it)) Sfx.I.Horn(Cosmetics.HornClip);
                    else Sfx.I.Play("click");
                    if (it.kind == Cosmetics.Kind.Theme) { Festival.SetWorld(true); world.ResetRoad(Random.Range(1, 100000), Trip.Mine); }
                    Toast((Cosmetics.Equipped(car, it) ? "On: " : "Off: ") + it.name);
                }
            }
            EndScroll(area, "event", H);
        }

        /// <summary>A picture for an item: its colour, or an icon for toppers, horns and themes.</summary>
        void ItemSwatch(Rect r, Cosmetics.Item it, bool got)
        {
            float a = got ? 1f : 0.35f;
            Color A = new Color(it.a.r, it.a.g, it.a.b, a), B = new Color(it.b.r, it.b.g, it.b.b, a), C = new Color(it.c.r, it.c.g, it.c.b, a);
            switch (it.kind)
            {
                case Cosmetics.Kind.Paint:
                    RR(r, A, r.width * 0.5f);
                    GUI.DrawTexture(r, tGrad, ScaleMode.StretchToFill, true, 0, new Color(1, 1, 1, a), 0, r.width * 0.5f);
                    break;
                case Cosmetics.Kind.Rim:
                    RR(r, A, r.width * 0.5f);
                    RR(new Rect(r.x + 14, r.y + 14, r.width - 28, r.height - 28), new Color(0.1f, 0.1f, 0.12f, a), r.width * 0.5f - 14);
                    RR(new Rect(r.center.x - 8, r.center.y - 8, 16, 16), A, 8);
                    break;
                case Cosmetics.Kind.Glow:
                case Cosmetics.Kind.Trail:
                    RR(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), new Color(it.a.r, it.a.g, it.a.b, 0.18f * a), r.width * 0.5f + 6);
                    RR(new Rect(r.x + 10, r.y + 10, r.width - 20, r.height - 20), A, r.width * 0.5f - 10);
                    Icon(new Rect(r.center.x - 16, r.center.y - 16, 32, 32), Cosmetics.KindIcon(it.kind), new Color(0, 0, 0, 0.6f * a));
                    break;
                case Cosmetics.Kind.Plate:
                    var p = new Rect(r.x - 10, r.center.y - 18, r.width + 20, 36);
                    RR(p, C, 6);
                    RR(new Rect(p.x + 4, p.y + 4, p.width - 8, p.height - 8), A, 4);
                    Txt(p, "HWY 777", 18, B, TextAnchor.MiddleCenter, F.Bold, 0f);
                    break;
                case Cosmetics.Kind.Livery:
                    RR(r, new Color(0.55f, 0.58f, 0.62f, a), 14);
                    RR(new Rect(r.x + r.width * 0.3f, r.y, r.width * 0.14f, r.height), A, 2);
                    RR(new Rect(r.x + r.width * 0.56f, r.y, r.width * 0.14f, r.height), it.b == it.a ? A : B, 2);
                    break;
                default:
                    RR(r, new Color(it.a.r * 0.4f, it.a.g * 0.4f, it.a.b * 0.4f, a), r.width * 0.5f);
                    Icon(new Rect(r.x + 14, r.y + 14, r.width - 28, r.height - 28), it.kind == Cosmetics.Kind.Topper ? Festival.IconOf(it.fest) : Cosmetics.KindIcon(it.kind), new Color(1, 1, 1, a));
                    break;
            }
            if (!got) Icon(new Rect(r.center.x - 13, r.center.y - 13, 26, 26), "lock", new Color(1, 1, 1, 0.8f));
        }

        // ---------- SEASONAL ITEMS in LOOKS ----------

        float SeasonalHeight()
        {
            int n = 0;
            foreach (var it in Cosmetics.All) if (Cosmetics.Owned(it.fest, it.slot)) n++;
            return 48 + 90 + (n == 0 ? 70 : Mathf.CeilToInt(n / 2f) * 74);
        }

        void SeasonalLooks(ref float y, float x, float w, int car)
        {
            Section(ref y, x, w, "gift", "SEASONAL ITEMS");
            if (Btn(new Rect(x, y, w, 72), "EVENT TRACKS", Slate, "gift", 24, true, 18) && !dragged) OpenEvents(Screen2.Garage);
            y += 90;
            int n = 0;
            float cw = (w - 12) / 2f;
            foreach (var it in Cosmetics.All)
            {
                if (!Cosmetics.Owned(it.fest, it.slot)) continue;
                var r = new Rect(x + (n % 2) * (cw + 12), y + (n / 2) * 74, cw, 62);
                bool eq = Cosmetics.Equipped(car, it);
                RR(r, eq ? new Color(1, 1, 1, 0.14f) : new Color(1, 1, 1, 0.05f), 16);
                RRLine(r, eq ? Color.white : new Color(1, 1, 1, 0.12f), 16, eq ? 3f : 1.5f);
                ItemSwatch(new Rect(r.x + 10, r.y + 9, 44, 44), it, true);
                Txt(new Rect(r.x + 64, r.y + 2, r.width - 110, 30), ShortName(it), 18, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
                Txt(new Rect(r.x + 64, r.y + 30, r.width - 110, 26), Cosmetics.KindLabel(it.kind) + " · " + Festival.Name(it.fest), 14, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
                if (eq) Icon(new Rect(r.xMax - 40, r.y + 17, 28, 28), "check", Color.white);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && !dragged)
                {
                    Cosmetics.Toggle(car, it);
                    RefreshPlayerCar(car);
                    if (it.kind == Cosmetics.Kind.Horn && Cosmetics.Equipped(car, it)) Sfx.I.Horn(Cosmetics.HornClip); else Sfx.I.Play("click");
                }
                n++;
            }
            if (n == 0) { Txt(new Rect(x, y, w, 60), "Drive during seasonal events to earn paints, liveries, rims, underglow, trails, roof toppers, plates, horns and title themes.", 19, Muted, TextAnchor.UpperLeft, F.Semi, 0f); n = 2; }
            y += Mathf.CeilToInt(n / 2f) * 74 + 10;
        }
    }
}
