using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// Daily challenge, 0.7: a goal per day (reach it in one run to complete), stronger and new rules,
    /// the day's leader's ghost to race, and bonus coins for yesterday's top 10.
    /// </summary>
    public partial class GameManager
    {
        bool dailyGoalHit;
        const string DGhostTopic = "bg/highway/dghost/"; // best daily run per driver, tagged with the day
        readonly Dictionary<string, Ghost> dailyGhosts = new Dictionary<string, Ghost>();
        bool dghostSub;
        string pendingDailyGhost;
        float lbSubT;

        bool DailyRule(Daily.Rule r) => daily && Daily.TodayRule == r;

        int DailyGoalValue
        {
            get
            {
                switch (Daily.TodayGoal)
                {
                    case Daily.Goal.Distance: return (int)dist;
                    case Daily.Goal.Coins: return Mathf.Max(0, Mathf.FloorToInt(coinsRun));
                    case Daily.Goal.NearMisses: return nearMisses;
                    case Daily.Goal.Rivals: return runRivals;
                    default: return runEscapes;
                }
            }
        }

        /// <summary>Completes the daily the moment the goal is reached (and pays out then).</summary>
        void DailyTick()
        {
            if (!daily || dailyGoalHit || crashed) return;
            if (DailyGoalValue < Daily.Target) return;
            dailyGoalHit = true;
            if (Daily.Complete())
            {
                Save.Coins += Daily.Reward;
                Stats.Add("dailies");
                SeasonXp(100);
                Sfx.I.Play("mission");
                ShowEvent("DAILY GOAL REACHED!  +" + Daily.Reward, 3f);
            }
            else ShowEvent("DAILY GOAL REACHED AGAIN", 2f);
        }

        /// <summary>Today's best daily ghost from another driver (null if none yet).</summary>
        public Ghost DailyLeader
        {
            get
            {
                Ghost best = null;
                foreach (var g in dailyGhosts.Values)
                    if (!g.mine && g.dayKey == Daily.Key && (best == null || g.dist > best.dist)) best = g;
                return best;
            }
        }

        public void StartDaily() => StartRun(false, DailyLeader, true);

        /// <summary>Posts my daily run as a ghost when it beats my best today.</summary>
        void DailyGhostEnd()
        {
            if (!daily || rec.Count < 10 || (int)dist <= Daily.Best) return;
            var g = new Ghost { id = Save.DriverId, name = DriverLabel, dist = (int)dist, seed = runSeed, car = RunCar, paint = Save.Paint(RunCar), samples = new List<Vector2>(rec), mine = true, dayKey = Daily.Key, route = runRoute?.Code, prestige = Trip.Laps };
            dailyGhosts[g.id] = g;
            pendingDailyGhost = g.ToJson();
            EnsureNet();
        }

        /// <summary>Called from the network loop while connected.</summary>
        void DailyNetTick()
        {
            if (!dghostSub) { mq.Subscribe(DGhostTopic + "+"); dghostSub = true; }
            if (pendingDailyGhost != null) { mq.Publish(DGhostTopic + Save.DriverId, pendingDailyGhost, true); pendingDailyGhost = null; }
            if (lbSub) lbSubT += Time.unscaledDeltaTime;
            if (lbSubT > 6f) DailyRewardCheck();
        }

        bool DailyGhostMessage(string topic, string text)
        {
            if (!topic.StartsWith(DGhostTopic)) return false;
            string id = topic.Substring(DGhostTopic.Length);
            if (string.IsNullOrEmpty(text)) { dailyGhosts.Remove(id); return true; }
            var g = Ghost.FromJson(id, text);
            if (g == null) return true;
            g.mine = id == Save.DriverId;
            dailyGhosts[id] = g;
            return true;
        }

        /// <summary>
        /// Once a day: if I drove yesterday's daily and finished in the top 10 by distance, pay a bonus.
        /// Other drivers' yesterday results come from their leaderboard message (today's or "previous day").
        /// </summary>
        void DailyRewardCheck()
        {
            string y = Daily.YesterdayKey;
            if (Prefs.GetString("daily_rew_key", "") == y) return;
            int mine = Daily.YesterdayBest;
            Prefs.SetString("daily_rew_key", y); Prefs.Save();
            if (mine <= 0) return;
            int rank = 1;
            foreach (var e in board.Values)
            {
                if (e.mine) continue;
                int s = e.dayKey == y ? e.day : e.prevKey == y ? e.prev : 0;
                if (s > mine) rank++;
            }
            if (rank > 10) return;
            int reward = rank == 1 ? 500 : rank == 2 ? 400 : rank == 3 ? 300 : 150;
            Save.Coins += reward;
            Sfx.I.Play("mission");
            Toast("Yesterday's daily: you finished #" + rank + "!  +" + reward + " coins");
        }
    }
}
