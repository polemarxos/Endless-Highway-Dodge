using System;
using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// Leaderboards and the daily challenge. Every driver keeps one retained message on the Agora server
    /// (bg/highway/lb/&lt;id&gt;) with their all-time best, today's daily-challenge best and this week's best;
    /// everyone reads them all and ranks them locally. Works offline: the boards are just empty.
    /// </summary>
    public partial class GameManager
    {
        const string LbTopic = "bg/highway/lb/";

        public class LbEntry
        {
            public string id, name, dayKey, weekKey, prevKey;
            public int car, best, day, week, prev, prestige;
            public bool legend;
            public bool mine;
        }

        public readonly Dictionary<string, LbEntry> board = new Dictionary<string, LbEntry>();
        bool lbSub;
        string pendingLb;
        public bool daily;

        static string J(string j, string k)
        {
            int i = j.IndexOf("\"" + k + "\":", StringComparison.Ordinal);
            if (i < 0) return "";
            i += k.Length + 3;
            if (i < j.Length && j[i] == '"')
            {
                int e = j.IndexOf('"', i + 1);
                return e < 0 ? "" : j.Substring(i + 1, e - i - 1);
            }
            int f = i;
            while (f < j.Length && (char.IsDigit(j[f]) || j[f] == '-')) f++;
            return j.Substring(i, f - i);
        }

        static int JI(string j, string k) { int.TryParse(J(j, k), out int v); return v; }

        void LbTick()
        {
            if (mq == null || !mq.Connected) return;
            if (!lbSub) { mq.Subscribe(LbTopic + "+"); lbSub = true; }
            if (pendingLb != null) { mq.Publish(LbTopic + Save.DriverId, pendingLb, true); pendingLb = null; }
        }

        /// <summary>Handles a leaderboard message (called from the network inbox).</summary>
        bool LbMessage(string topic, string text)
        {
            if (!topic.StartsWith(LbTopic)) return false;
            string id = topic.Substring(LbTopic.Length);
            if (string.IsNullOrEmpty(text)) { board.Remove(id); return true; }
            var e = new LbEntry
            {
                id = id, name = J(text, "n"), car = Mathf.Clamp(JI(text, "c"), 0, Cars.All.Length - 1), best = JI(text, "b"),
                dayKey = J(text, "dk"), day = JI(text, "ds"), weekKey = J(text, "wk"), week = JI(text, "ws"), prevKey = J(text, "pk"), prev = JI(text, "ps"), prestige = JI(text, "pr"), legend = JI(text, "lg") == 1, mine = id == Save.DriverId,
            };
            if (string.IsNullOrEmpty(e.name)) e.name = "Driver";
            board[id] = e;
            return true;
        }

        /// <summary>Posts my scores (retained) so every phone can rank them.</summary>
        public void PublishLb()
        {
            string name = DriverLabel.Replace("\"", "'").Replace("\\", "");
            pendingLb = "{\"n\":\"" + name + "\",\"c\":" + RunCar + ",\"b\":" + Save.Best +
                        ",\"dk\":\"" + (Daily.Played ? Daily.Key : "") + "\",\"ds\":" + Daily.Best +
                        ",\"wk\":\"" + Week.Key + "\",\"ws\":" + Week.Best +
                        ",\"pk\":\"" + Daily.PrevKey + "\",\"ps\":" + Daily.PrevBest +
                        ",\"pr\":" + Trip.Laps + ",\"lg\":" + (Save.Owned(Cars.LegendCar) ? 1 : 0) + "}";
            // show my own entry straight away
            board[Save.DriverId] = new LbEntry { id = Save.DriverId, name = DriverLabel, car = RunCar, best = Save.Best, dayKey = Daily.Played ? Daily.Key : "", day = Daily.Best, weekKey = Week.Key, week = Week.Best, mine = true, prestige = Trip.Laps, legend = Save.Owned(Cars.LegendCar) };
            EnsureNet();
        }

        /// <summary>Ranked entries for a board: 0 today (daily challenge), 1 this week, 2 all time.</summary>
        public List<LbEntry> Ranked(int tab)
        {
            var list = new List<LbEntry>();
            string dk = Daily.Key, wk = Week.Key;
            foreach (var e in board.Values)
            {
                if (tab == 0 && (e.dayKey != dk || e.day <= 0)) continue;
                if (tab == 1 && (e.weekKey != wk || e.week <= 0)) continue;
                if (tab == 2 && e.best <= 0) continue;
                list.Add(e);
            }
            list.Sort((a, b) => Score(b, tab).CompareTo(Score(a, tab)));
            return list;
        }

        public static int Score(LbEntry e, int tab) => tab == 0 ? e.day : tab == 1 ? e.week : e.best;

        // ---------- end of run: progression ----------

        /// <summary>Daily bonus, car mastery, road-trip legs and seasonal events. Returns extra coins earned.</summary>
        int Progression()
        {
            int extra = 0;
            int m = (int)dist;
            if (daily)
            {
                Daily.Submit(m, DailyGoalValue);
                if (!dailyGoalHit && !Daily.Done) Toast("Daily goal: " + Daily.GoalShort(DailyGoalValue) + ". Try again!");
            }

            int lvl = Mastery.Add(RunCar, m);
            if (lvl > 0)
            {
                string reward = lvl == 5 ? "  ·  signature paint unlocked" : lvl == Mastery.MaxLevel ? "  ·  chrome rims + 1000 coins" : "";
                Toast(Cars.All[RunCar].name + " mastery level " + lvl + reward);
            }
            if (tripRun)
            {
                // safety net: if the whole leg was driven but the crossing was somehow missed, move on now
                if (Trip.Next.HasValue && LegProgress >= Trip.LegLength)
                {
                    string pay = Trip.Advance(out bool done);
                    Toast("Reached " + Regions.Name(Trip.Current) + "!  " + pay);
                    if (done) PrestigeRewards();
                }
                else Trip.SubmitLeg(LegProgress);
            }
            if (!testDrive)
            {
                var got = Festival.AddRun(m);
                if (got.Count > 0) Toast(Festival.Name(Festival.Current) + " track: " + (got.Count == 1 ? got[0] : got.Count + " new items") + "! Find them in LOOKS.");
            }
            Stats.Add("escapes", runEscapes); Stats.Add("pits", runPits); Stats.Add("rivals", runRivals); Stats.Add("tolls", runTolls);
            SeasonXp(m / 10);
            PublishLb();
            return extra;
        }
    }
}
