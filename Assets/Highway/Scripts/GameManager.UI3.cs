using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>Leaderboards, the road trip map, and HUD overlays for 0.4 events and weather.</summary>
    public partial class GameManager
    {
        int ranksTab;

        /// <summary>Profile badges after a name: prestige stars and a Legend crown.</summary>
        void Badges(Rect r, int prestige, bool legend)
        {
            float x = r.x;
            if (legend) { Icon(new Rect(x, r.y, r.height, r.height), "crown", Gold); x += r.height + 6; }
            if (prestige > 0)
            {
                Icon(new Rect(x, r.y + 1, r.height - 2, r.height - 2), "star", Gold);
                Txt(new Rect(x + r.height, r.y, 60, r.height), prestige.ToString(), 20, Gold, TextAnchor.MiddleLeft, F.Bold, 0f);
            }
        }
        bool mapCentre = true;
        Texture2D tBand;

        /// <summary>Sandstorm: thick, almost solid walls of dust drifting across the view. The gaps between them
        /// (and the bottom of the screen, around your car) stay clear enough to see where you are going.</summary>
        void DustBands(float k)
        {
            if (tBand == null)
            {
                tBand = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 64; y++) { float a = Mathf.Pow(Mathf.Sin(Mathf.PI * (y + 0.5f) / 64f), 0.7f); tBand.SetPixel(0, y, new Color(1, 1, 1, a)); }
                tBand.Apply();
            }
            float t = Time.time;
            for (int i = 0; i < 6; i++)
            {
                float h = 150f + (i % 3) * 70f;
                float cy = VH * (0.12f + 0.5f * Mathf.Repeat(i * 0.37f + t * (0.025f + 0.012f * (i % 3)), 1f));
                float a = (0.7f + 0.15f * Mathf.Sin(t * 0.7f + i * 2.1f)) * k;
                Color col = Color.Lerp(new Color(0.78f, 0.6f, 0.38f), new Color(0.62f, 0.45f, 0.27f), (i % 2) * 0.6f);
                // three overlapping puffs make the band lumpy and moving, not a flat stripe
                for (int p = 0; p < 3; p++)
                {
                    float ox = Mathf.Repeat(t * (40f + p * 25f) * (i % 2 == 0 ? 1 : -1) + p * 330f + i * 170f, VW * 1.6f) - VW * 0.8f;
                    float hh = h * (0.75f + 0.25f * p);
                    GUI.DrawTexture(new Rect(ox - VW * 0.4f, cy - hh * 0.5f, VW * 1.8f, hh), tBand, ScaleMode.StretchToFill, true, 0, new Color(col.r, col.g, col.b, a * (p == 0 ? 1f : 0.55f)), 0, 0);
                }
            }
        }
        bool friendsOnly;

        // ---------- leaderboards ----------

        void RanksUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.02f, 0.03f, 0.05f, 0.6f));
            Header("RANKS", () => screen = Screen2.Title);
            float y = TopInset + 130;
            ranksTab = Mathf.Min(ranksTab, 1);
            ranksTab = Segmented(new Rect(24, y, VW - 48, 76), new[] { "TODAY", "ALL TIME" }, ranksTab);
            y += 92;

            // what this board is
            var info = new Rect(24, y, VW - 48, ranksTab == 0 ? 150 : 84);
            Panel(info, 24);
            if (ranksTab == 0)
            {
                Txt(new Rect(info.x + 24, info.y + 10, info.width - 260, 40), "DAILY CHALLENGE: " + Daily.RuleNames[(int)Daily.TodayRule].ToUpper(), 24, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
                Txt(new Rect(info.x + 24, info.y + 46, info.width - 260, 60), Daily.RuleInfo[(int)Daily.TodayRule] + " Goal: " + Daily.GoalText(Daily.Target) + ". Car: " + Cars.All[Daily.Car].name + "." + (Daily.Done ? " Completed!" : ""), 20, Muted, TextAnchor.UpperLeft, F.Semi, 0f);
                Txt(new Rect(info.x + 24, info.y + 106, info.width - 260, 34), Daily.Played ? "Your best today: " + Daily.Best.ToString("N0") + " m" : "Not played yet today", 22, Gold, TextAnchor.MiddleLeft, F.Bold, 0f);
                if (Btn(new Rect(info.xMax - 220, info.y + 40, 196, 72), "PLAY", Primary, "play", 28, true, 20)) StartDaily();
            }
            else Txt(new Rect(info.x + 24, info.y, info.width - 48, info.height), "Best distance ever.", 22, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
            y = info.yMax + 16;

            // friends filter and list
            RR(new Rect(24, y, VW - 48, 64), new Color(1, 1, 1, 0.05f), 18);
            Icon(new Rect(40, y + 16, 32, 32), "star", Gold);
            Txt(new Rect(84, y, 260, 64), "FRIENDS ONLY", 22, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
            friendsOnly = Switch(new Rect(300, y + 10, 88, 44), friendsOnly);
            if (Btn(new Rect(VW - 264, y + 6, 230, 52), "FRIENDS (" + Friends.Codes.Count + ")", Slate, null, 20, true, 16)) { friendsBack = Screen2.Ranks; screen = Screen2.Friends; }
            y += 76;

            var list = Ranked(ranksTab == 0 ? 0 : 2);
            if (friendsOnly) list = list.FindAll(e => e.mine || Friends.Is(e.id));
            int myRank = list.FindIndex(e => e.mine) + 1;
            Txt(new Rect(30, y, VW - 60, 36), (myRank > 0 ? "YOU ARE #" + myRank + " OF " + list.Count : list.Count + " DRIVERS") + "  ·  " + NetStatus.ToUpper(), 20, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
            y += 42;
            var area = new Rect(24, y, VW - 48, VH - y - BotInset - 20);
            Panel(area, 24);
            var inner = new Rect(area.x + 6, area.y + 6, area.width - 12, area.height - 12);
            float rowH = 84;
            float oy = BeginScroll("ranks" + ranksTab, inner, Mathf.Max(1, list.Count) * rowH);
            if (list.Count == 0)
                Txt(new Rect(0, oy + 20, inner.width, 60), mq != null && mq.state == Mqtt.St.Failed ? "Can't reach the Agora server" : "No scores yet. Drive one!", 26, Muted, TextAnchor.MiddleCenter, F.Semi, 0f);
            for (int i = 0; i < list.Count && i < 100; i++)
            {
                var e = list[i];
                var r = new Rect(6, oy + i * rowH + 4, inner.width - 24, rowH - 10);
                if (r.yMax < 0 || r.y > inner.height) continue;
                RR(r, e.mine ? new Color(1f, 0.42f, 0.17f, 0.2f) : new Color(1, 1, 1, i % 2 == 0 ? 0.05f : 0.025f), 16);
                Color rc = i == 0 ? Gold : i == 1 ? Pal.H("CFD8DC") : i == 2 ? Pal.H("D7A47A") : Muted;
                Txt(new Rect(r.x + 8, r.y, 60, r.height), (i + 1).ToString(), 30, rc, TextAnchor.MiddleCenter, F.Title, 0f);
                var star = new Rect(r.x + 70, r.y + (r.height - 46) * 0.5f, 46, 46);
                if (e.mine) Icon(new Rect(star.x + 6, star.y + 6, 34, 34), "car", Muted);
                else
                {
                    bool fr = Friends.Is(e.id);
                    Icon(new Rect(star.x + 6, star.y + 6, 34, 34), "star", fr ? Gold : new Color(1, 1, 1, 0.22f));
                    if (GUI.Button(star, GUIContent.none, GUIStyle.none) && !dragged) { Friends.Toggle(e.id); Sfx.I.Play("click"); Toast(fr ? e.name + " removed from friends" : e.name + " added to friends"); }
                }
                Txt(new Rect(r.x + 122, r.y + 4, r.width - 330, 40), e.name, 26, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
                Badges(new Rect(r.x + 122 + Mathf.Min(r.width - 330, St(26, TextAnchor.MiddleLeft, F.Bold).CalcSize(new GUIContent(e.name)).x) + 10, r.y + 10, 160, 28), e.prestige, e.legend);
                Txt(new Rect(r.x + 122, r.y + 38, r.width - 330, 30), Cars.All[e.car].name + (e.mine ? "  ·  you" : ""), 18, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
                Txt(new Rect(r.xMax - 210, r.y, 196, r.height), Score(e, ranksTab).ToString("N0") + " m", 28, Color.white, TextAnchor.MiddleRight, F.Bold, 0f);
            }
            EndScroll(inner, "ranks" + ranksTab, list.Count * rowH);
        }

        // ---------- road trip map ----------

        void MapUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.03f, 0.05f, 0.04f, 0.78f));
            Header("ROAD TRIP", () => screen = Screen2.Title);
            int pos = Trip.Pos, dir = Trip.Dir, laps = Trip.Laps;
            float y = TopInset + 126;
            // lap and direction
            string lap = (dir == 0 ? "HOME TOWN  >  END OF THE ROAD" : "END OF THE ROAD  >  HOME TOWN") + (laps > 0 ? "  ·  PRESTIGE " + laps : "");
            Txt(new Rect(30, y, VW - 60, 34), lap, 20, Gold, TextAnchor.MiddleLeft, F.Bold, 0f);
            y += 40;

            // the next leg
            var card = new Rect(24, y, VW - 48, 176);
            Panel(card, 24);
            var nx = Trip.Next;
            if (nx.HasValue)
            {
                float len = Trip.LegLength, best = Mathf.Min(Trip.LegBest, len);
                Txt(new Rect(card.x + 24, card.y + 10, card.width - 260, 44), "NEXT: " + Regions.Name(nx.Value).ToUpper(), 30, Color.white, TextAnchor.MiddleLeft, F.Title, 0f);
                Txt(new Rect(card.x + 24, card.y + 54, card.width - 260, 34), "Drive " + (len / 1000f).ToString("0.#") + " km in one run from " + Regions.Name(Trip.Current), 21, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
                Bar(new Rect(card.x + 24, card.y + 104, card.width - 290, 16), best / len, Primary, new Color(1, 1, 1, 0.1f));
                Txt(new Rect(card.x + 24, card.y + 124, card.width - 260, 36), "Best try: " + (best / 1000f).ToString("0.0") + " km", 20, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
                if (Btn(new Rect(card.xMax - 220, card.y + 52, 196, 76), "DRIVE", Primary, "play", 30, true, 20)) StartRun();
            }
            y += 190;

            // souvenirs and the seasonal event
            var sv = new Rect(24, y, 300, 84);
            if (Btn(sv, "", Pal.H("6D4C2F"), null, 22, true, 20)) screen = Screen2.Shelf;
            Icon(new Rect(sv.x + 18, sv.y + 20, 44, 44), "gift", Gold);
            Txt(new Rect(sv.x + 72, sv.y + 6, 220, 40), "SOUVENIRS", 24, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
            Txt(new Rect(sv.x + 72, sv.y + 42, 220, 30), Trip.SouvenirCount + " / " + Regions.Count, 20, Gold, TextAnchor.MiddleLeft, F.Bold, 0f);
            EventButton(new Rect(sv.xMax + 12, y, VW - 48 - 312, 84));
            y += 100;

            // the route: Home Town at the bottom, the End of the Road at the top
            var area = new Rect(24, y, VW - 48, VH - y - 20 - BotInset);
            Panel(area, 26);
            var inner = new Rect(area.x + 6, area.y + 6, area.width - 12, area.height - 12);
            int n = Regions.Count;
            float step = 200f, H = n * step + 40f;
            int curPlace = Trip.PlaceAt(pos, dir);
            if (mapCentre) { scrolls["map"] = H - 70f - curPlace * step - inner.height * 0.55f; mapCentre = false; }
            float oy = BeginScroll("map", inner, H);
            Vector2 P(int i) => new Vector2(inner.width * 0.5f + Mathf.Sin(i * 1.3f) * inner.width * 0.22f, oy + H - 70f - i * step);
            bool Reached(int i) => laps > 0 || (dir == 0 ? i <= pos : i >= n - 1 - pos);
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 a = P(i), b = P(i + 1);
                bool done = Reached(i) && Reached(i + 1);
                for (int d = 0; d <= 24; d++)
                {
                    float t = d / 24f;
                    Vector2 q = Vector2.Lerp(a, b, t) + new Vector2(Mathf.Sin(t * Mathf.PI) * 30f * (i % 2 == 0 ? 1 : -1), 0);
                    RR(new Rect(q.x - 6, q.y - 6, 12, 12), done ? Primary : new Color(1, 1, 1, 0.18f), 6);
                }
                // leg length
                Vector2 mid = (a + b) * 0.5f + new Vector2((i % 2 == 0 ? 1 : -1) * 70f, 0);
                Txt(new Rect(mid.x - 60, mid.y - 16, 120, 32), (Trip.Legs[i] / 1000f).ToString("0.#") + " km", 18, Muted, TextAnchor.MiddleCenter, F.Bold, 0.4f);
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 c = P(i);
                bool got = Reached(i);
                var pin = new Rect(c.x - 34, c.y - 34, 68, 68);
                RR(pin, got ? Gold : new Color(1, 1, 1, 0.12f), 34);
                RRLine(pin, got ? Color.white : new Color(1, 1, 1, 0.25f), 34, 3f);
                Icon(new Rect(c.x - 18, c.y - 18, 36, 36), got ? "flag" : "lock", got ? Color.black : Muted);
                bool right = c.x < inner.width * 0.5f;
                var st = RoadTrip.Stops[i];
                var lab = new Rect(right ? c.x + 46 : c.x - 46 - 300, c.y - 46, 300, 96);
                var al = right ? TextAnchor.UpperLeft : TextAnchor.UpperRight;
                string l2 = st.coins > 0 ? "+" + st.coins + " coins" + (RoadTrip.Claimed(i) ? "  ·  claimed" : "") : "start";
                float tw = Mathf.Max(St(26, al, F.Bold).CalcSize(new GUIContent(st.name.ToUpper())).x,
                           Mathf.Max(St(19, al, F.Semi).CalcSize(new GUIContent(l2)).x, St(18, al, F.Semi).CalcSize(new GUIContent(st.blurb)).x));
                tw = Mathf.Min(tw, lab.width) + 24f;
                RR(new Rect(right ? lab.x - 12f : lab.xMax - tw + 12f, lab.y - 6f, tw, lab.height + 2f), new Color(0.06f, 0.07f, 0.1f, 0.94f), 14);
                Txt(new Rect(lab.x, lab.y, lab.width, 36), st.name.ToUpper(), 26, got ? Color.white : Muted, al, F.Bold, 0.4f);
                Txt(new Rect(lab.x, lab.y + 32, lab.width, 30), l2, 19, got ? Gold : Muted, al, F.Semi, 0f);
                Txt(new Rect(lab.x, lab.y + 58, lab.width, 30), st.blurb, 18, Muted, al, F.Semi, 0f);
            }
            // you are here
            Vector2 me = P(curPlace);
            float bob = Mathf.Sin(Time.time * 4f) * 4f;
            float side = me.x < inner.width * 0.5f ? -50f : 50f;   // on the side away from the place's label
            RR(new Rect(me.x - 26 + side, me.y - 26 + bob, 52, 52), Primary, 26);
            Icon(new Rect(me.x - 16 + side, me.y - 16 + bob, 32, 32), "car", Color.white);
            EndScroll(inner, "map", H);
        }

        /// <summary>A status pill centred on screen, its width fitted to the text.</summary>
        void TagPill(float y, Color bg, string icon, string text)
        {
            float tw = St(22, TextAnchor.MiddleCenter, F.Bold).CalcSize(new GUIContent(text)).x;
            float w = Mathf.Min(VW - 40f, tw + 96f), h = 52f;
            var r = new Rect(VW * 0.5f - w * 0.5f, y, w, h);
            RR(r, bg, h * 0.5f);
            RRLine(r, Line, h * 0.5f, 2f);
            Icon(new Rect(r.x + 16, r.y + 12, 28, 28), icon, Color.white);
            Txt(new Rect(r.x + 52, r.y, r.width - 72, h), text, 22, Color.white, TextAnchor.MiddleCenter, F.Bold, 0.3f);
        }

        // ---------- HUD for 0.4 events ----------

        void HudEvents(float top)
        {
            if (crashed) return;
            // route / two-way / chase status pill
            string tag = null; Color tc = Slate;
            if (chase)
            {
                tag = "POLICE CHASE  " + Mathf.CeilToInt(Mathf.Max(0f, 25f - chaseT)) + "s";
                tc = Mathf.Repeat(Time.time * 2.5f, 1f) < 0.5f ? new Color(0.85f, 0.12f, 0.12f, 0.9f) : new Color(0.15f, 0.35f, 1f, 0.9f);
            }
            else if (rival != null && !rivalDone && rival.t.gameObject.activeSelf)
            {
                float rz = rival.t.position.z;
                tag = (rz > 0f ? "RIVAL " + Mathf.RoundToInt(rz) + " M AHEAD" : "RIVAL " + Mathf.RoundToInt(-rz) + " M BEHIND") + "  ·  FINISH " + Mathf.Max(0, Mathf.RoundToInt(rivalFinishAbs - dist)) + " M";
                tc = rz > 0f ? new Color(0.43f, 0.16f, 0.85f, 0.92f) : new Color(0.1f, 0.55f, 0.3f, 0.92f);
            }
            else if (OnOncoming) { tag = "ONCOMING SIDE  ·  COINS x2"; tc = new Color(0.85f, 0.45f, 0.05f, 0.92f); }
            else if (route > 0) { tag = "RISKY ROUTE  ·  COINS x2"; tc = new Color(0.75f, 0.12f, 0.12f, 0.9f); }
            else if (route < 0) { tag = "SAFE ROUTE"; tc = new Color(0.1f, 0.5f, 0.25f, 0.9f); }
            else if (daily) { tag = dailyGoalHit ? "DAILY GOAL REACHED" : "DAILY  ·  " + Daily.GoalShort(DailyGoalValue); tc = dailyGoalHit ? new Color(0.13f, 0.55f, 0.25f, 0.92f) : new Color(0.06f, 0.46f, 0.43f, 0.9f); }
            if (tag != null && !testDrive && (raceGhost == null || daily))
                TagPill(raceGhost != null ? top + 312 : top + 246, tc, chase ? "shield" : daily ? "flag" : "road", tag); // under the ghost gap in a daily ghost race

            // bust meter
            if (chase && bustT > 0.05f)
            {
                var r = new Rect(VW * 0.5f - 150, top + 306, 300, 22);
                bool flashOn = Mathf.Repeat(Time.time * 4f, 1f) < 0.5f;
                RR(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), new Color(0, 0, 0, 0.55f), 14);
                Bar(r, bustT / 3f, bustT > 2f && flashOn ? Color.white : Red, new Color(0.3f, 0, 0, 0.6f));
                Txt(new Rect(r.x - 40, r.yMax + 4, r.width + 80, 30), "POLICE ON YOUR BUMPER!  BUSTED IN " + Mathf.Max(0f, 3f - bustT).ToString("0.0") + " S", 20, Color.white, TextAnchor.MiddleCenter, F.Bold, 0.6f);
            }

            // sandstorm dust streaks and lightning flash
            if (Visuals.I.dustK > 0.05f && Event.current.type == EventType.Repaint)
            {
                float k = Visuals.I.dustK;
                DustBands(k);
                for (int i = 0; i < 40; i++)
                {
                    float sp = 900f + (i * 137 % 500);
                    float x = Mathf.Repeat(i * 211f - Time.time * sp, VW + 300f) - 150f;
                    float yy = Mathf.Repeat(i * 97.3f + Mathf.Sin(Time.time + i) * 20f, VH);
                    GUI.DrawTexture(new Rect(x, yy, 60 + (i % 5) * 20, 2.5f), tWhite, ScaleMode.StretchToFill, true, 0, new Color(0.85f, 0.65f, 0.4f, 0.35f * k), 0, 1f);
                }
                Fill(new Rect(0, 0, VW, VH), new Color(0.75f, 0.55f, 0.3f, 0.12f * k));
            }
            if (flash > 0.02f) Fill(new Rect(0, 0, VW, VH), new Color(0.9f, 0.93f, 1f, flash * 0.22f)); // gentle: lightning shouldn't hurt the eyes
            if (iceT > 0f)
            {
                float a = Mathf.Clamp01(iceT);
                Fill(new Rect(0, 0, VW, 14), new Color(0.6f, 0.85f, 1f, 0.6f * a));
                Fill(new Rect(0, VH - 14, VW, 14), new Color(0.6f, 0.85f, 1f, 0.6f * a));
            }
        }
    }
}
