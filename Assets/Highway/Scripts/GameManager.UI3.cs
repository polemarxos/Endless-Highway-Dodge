using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>Leaderboards, the road trip map, and HUD overlays for 0.4 events and weather.</summary>
    public partial class GameManager
    {
        int ranksTab;
        bool mapCentre = true;
        bool friendsOnly;

        // ---------- leaderboards ----------

        void RanksUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.02f, 0.03f, 0.05f, 0.6f));
            Header("RANKS", () => screen = Screen2.Title);
            float y = TopInset + 130;
            ranksTab = Segmented(new Rect(24, y, VW - 48, 76), new[] { "TODAY", "WEEK", "ALL TIME" }, ranksTab);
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
            else
                Txt(new Rect(info.x + 24, info.y, info.width - 48, info.height), ranksTab == 1 ? "Best distance this week (normal runs). Resets every Monday." : "Best distance ever.", 22, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
            y = info.yMax + 16;

            // friends filter and list
            RR(new Rect(24, y, VW - 48, 64), new Color(1, 1, 1, 0.05f), 18);
            Icon(new Rect(40, y + 16, 32, 32), "star", Gold);
            Txt(new Rect(84, y, 260, 64), "FRIENDS ONLY", 22, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
            friendsOnly = Switch(new Rect(300, y + 10, 88, 44), friendsOnly);
            if (Btn(new Rect(VW - 264, y + 6, 230, 52), "FRIENDS (" + Friends.Codes.Count + ")", Slate, null, 20, true, 16)) { friendsBack = Screen2.Ranks; screen = Screen2.Friends; }
            y += 76;

            var list = Ranked(ranksTab);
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
                Txt(new Rect(r.x + 122, r.y + 38, r.width - 330, 30), Cars.All[e.car].name + (e.mine ? "  ·  you" : ""), 18, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
                Txt(new Rect(r.xMax - 210, r.y, 196, r.height), Score(e, ranksTab).ToString("N0") + " m", 28, Color.white, TextAnchor.MiddleRight, F.Bold, 0f);
            }
            EndScroll(inner, "ranks" + ranksTab, list.Count * rowH);
        }

        // ---------- road trip map ----------

        void MapUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.03f, 0.05f, 0.04f, 0.75f));
            Header("ROAD TRIP", () => screen = Screen2.Title);
            float km = RoadTrip.Km;
            int reached = RoadTrip.Reached;
            float y0 = TopInset + 130;
            Txt(new Rect(30, y0, VW - 60, 44), km.ToString("0.0") + " KM DRIVEN", 32, Color.white, TextAnchor.MiddleLeft, F.Title);
            if (reached < RoadTrip.Stops.Length - 1)
            {
                var nx = RoadTrip.Stops[reached + 1];
                Txt(new Rect(30, y0 + 44, VW - 60, 34), (nx.km - km).ToString("0.0") + " km to " + nx.name, 22, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
            }
            var area = new Rect(24, y0 + 96, VW - 48, VH - y0 - 116 - BotInset);
            Panel(area, 26);
            var inner = new Rect(area.x + 6, area.y + 6, area.width - 12, area.height - 12);
            int n = RoadTrip.Stops.Length;
            float step = 210f, H = n * step + 40f;
            float pos = 0f;
            for (int i = 0; i < n - 1; i++)
                if (km >= RoadTrip.Stops[i].km) pos = i + Mathf.Clamp01((km - RoadTrip.Stops[i].km) / (RoadTrip.Stops[i + 1].km - RoadTrip.Stops[i].km));
            if (mapCentre) { scrolls["map"] = H - 70f - pos * step - inner.height * 0.62f; mapCentre = false; } // open at "you are here"
            float oy = BeginScroll("map", inner, H);
            // the route winds bottom (home) to top (end of the road)
            Vector2 P(int i) => new Vector2(inner.width * 0.5f + Mathf.Sin(i * 1.3f) * inner.width * 0.22f, oy + H - 70f - i * step);
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 a = P(i), b = P(i + 1);
                float segK = Mathf.Clamp01((km - RoadTrip.Stops[i].km) / Mathf.Max(0.01f, RoadTrip.Stops[i + 1].km - RoadTrip.Stops[i].km));
                for (int d = 0; d <= 24; d++)
                {
                    float t = d / 24f;
                    Vector2 q = Vector2.Lerp(a, b, t) + new Vector2(Mathf.Sin(t * Mathf.PI) * 30f * (i % 2 == 0 ? 1 : -1), 0);
                    bool done = t <= segK;
                    RR(new Rect(q.x - 6, q.y - 6, 12, 12), done ? Primary : new Color(1, 1, 1, 0.18f), 6);
                }
            }
            for (int i = 0; i < n; i++)
            {
                var st = RoadTrip.Stops[i];
                Vector2 c = P(i);
                bool got = km >= st.km;
                var pin = new Rect(c.x - 34, c.y - 34, 68, 68);
                RR(pin, got ? Gold : new Color(1, 1, 1, 0.12f), 34);
                RRLine(pin, got ? Color.white : new Color(1, 1, 1, 0.25f), 34, 3f);
                Icon(new Rect(c.x - 18, c.y - 18, 36, 36), got ? (i == 0 ? "car" : "flag") : "lock", got ? Color.black : Muted);
                bool right = c.x < inner.width * 0.5f;
                var lab = new Rect(right ? c.x + 46 : c.x - 46 - 300, c.y - 46, 300, 96);
                var al = right ? TextAnchor.UpperLeft : TextAnchor.UpperRight;
                // a dark chip behind the label so the route never runs through the text
                string l2 = st.km + " km" + (st.coins > 0 ? "  ·  +" + st.coins + " coins" : "");
                float tw = Mathf.Max(St(26, al, F.Bold).CalcSize(new GUIContent(st.name.ToUpper())).x,
                           Mathf.Max(St(19, al, F.Semi).CalcSize(new GUIContent(l2)).x, St(18, al, F.Semi).CalcSize(new GUIContent(st.blurb)).x));
                tw = Mathf.Min(tw, lab.width) + 24f;
                RR(new Rect(right ? lab.x - 12f : lab.xMax - tw + 12f, lab.y - 6f, tw, lab.height + 2f), new Color(0.06f, 0.07f, 0.1f, 0.94f), 14);
                Txt(new Rect(lab.x, lab.y, lab.width, 36), st.name.ToUpper(), 26, got ? Color.white : Muted, al, F.Bold, 0.4f);
                Txt(new Rect(lab.x, lab.y + 32, lab.width, 30), st.km + " km" + (st.coins > 0 ? "  ·  +" + st.coins + " coins" : ""), 19, got ? Gold : Muted, al, F.Semi, 0f);
                Txt(new Rect(lab.x, lab.y + 58, lab.width, 30), st.blurb, 18, Muted, al, F.Semi, 0f);
            }
            // you are here
            int pi = Mathf.Min(Mathf.FloorToInt(pos), n - 2);
            float pt = pos - pi;
            Vector2 me = Vector2.Lerp(P(pi), P(pi + 1), pt) + new Vector2(Mathf.Sin(pt * Mathf.PI) * 30f * (pi % 2 == 0 ? 1 : -1), 0);
            float bob = Mathf.Sin(Time.time * 4f) * 4f;
            RR(new Rect(me.x - 26, me.y - 26 + bob, 52, 52), Primary, 26);
            Icon(new Rect(me.x - 16, me.y - 16 + bob, 32, 32), "car", Color.white);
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
                Bar(r, bustT / 3f, Red, new Color(0, 0, 0, 0.5f));
                Txt(new Rect(r.x, r.yMax + 2, r.width, 28), "GET AWAY FROM THE POLICE!", 20, Color.white, TextAnchor.MiddleCenter, F.Bold, 0.5f);
            }

            // sandstorm dust streaks and lightning flash
            if (Visuals.I.dustK > 0.05f && Event.current.type == EventType.Repaint)
            {
                float k = Visuals.I.dustK;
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
