using System.Collections.Generic;
using UnityEngine;

namespace Highway
{
    /// <summary>0.5: tuning, the season pass, friends and cloud save.</summary>
    public partial class GameManager
    {
        // ---------- season XP ----------

        void SeasonXp(int xp)
        {
            foreach (int t in Season.AddXp(xp))
                Toast("Season tier " + t + ": " + Season.RewardText(t));
        }

        // ---------- cloud save ----------

        const string SaveTopic = "bg/highway/save/";
        float cloudT = 3f;
        // restore: 0 idle, 1 searching, 2 found, 3 not found
        int restoreState; string restoreCode = "", restoreData, restoreTopic; float restoreT; bool restoreSub;
        string cloudEdit = "";

        void CloudUpdate()
        {
            if (shots) return;
            if (mq == null && Time.realtimeSinceStartup > 3f && screen == Screen2.Title) EnsureNet(); // online from the start: leaderboards, daily ghost, top-10 reward
            if (restoreState == 1)
            {
                EnsureNet();
                restoreT += Time.unscaledDeltaTime;
                if (mq != null && mq.Connected && !restoreSub) { mq.Subscribe(restoreTopic); restoreSub = true; restoreT = Mathf.Min(restoreT, 2f); }
                if (restoreT > 10f) { restoreState = 3; if (restoreSub) mq?.Unsubscribe(restoreTopic); restoreSub = false; }
            }
            if (screen == Screen2.Run || screen == Screen2.Pause) return;
            cloudT -= Time.unscaledDeltaTime;
            if (cloudT > 0f) return;
            cloudT = 8f;
            if (!Prefs.Dirty) return;
            if (mq == null || mq.state == Mqtt.St.Failed || mq.state == Mqtt.St.Idle) { EnsureNet(); cloudT = 20f; return; }
            CloudUploadNow();
        }

        /// <summary>Posts the whole save, retained, under this phone's private code.</summary>
        void CloudUploadNow()
        {
            if (mq == null || !mq.Connected || !Prefs.Dirty) return;
            Prefs.Save();
            mq.Publish(SaveTopic + CloudCode.Code, Prefs.Export(), true);
            Prefs.Dirty = false;
            CloudCode.LastUpload = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        /// <summary>Network inbox: the save being looked up for a restore.</summary>
        bool CloudMessage(string topic, string text)
        {
            if (!topic.StartsWith(SaveTopic)) return false;
            if (restoreState == 1 && topic == restoreTopic)
            {
                restoreData = text;
                restoreState = Prefs.Valid(text) ? 2 : 3;
                mq.Unsubscribe(restoreTopic); restoreSub = false;
            }
            return true;
        }

        void StartRestore(string code)
        {
            restoreCode = code;
            restoreTopic = SaveTopic + code;
            restoreData = null; restoreT = 0f; restoreSub = false;
            restoreState = 1;
            EnsureNet();
        }

        void ApplyRestore()
        {
            Prefs.Import(restoreData);
            Cosmetics.Invalidate();
            CloudCode.Code = restoreCode;
            CloudCode.LastUpload = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            restoreState = 0; restoreData = null; cloudEdit = "";
            // start over with the restored progress
            mq?.Close(); mq = null;
            ghosts.Clear(); board.Clear();
            nameEdit = null;
            previewCar = -1;
            RefreshPlayerCar(Save.Car);
            Sfx.I.ApplySettings();
            EnsureNet();
            screen = Screen2.Title;
            Sfx.I.Play("mission");
            Toast("Progress restored");
        }

        static string Ago(long unix)
        {
            if (unix <= 0) return "not yet";
            long s = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() - unix;
            if (s < 60) return "just now";
            if (s < 3600) return (s / 60) + " min ago";
            if (s < 86400) return (s / 3600) + " h ago";
            return (s / 86400) + " days ago";
        }

        void CloudUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.02f, 0.03f, 0.05f, 0.6f));
            Header("CLOUD SAVE", () => { restoreState = 0; screen = Screen2.Settings; });
            float y = TopInset + 140;

            // this phone's code
            var me = new Rect(24, y, VW - 48, 330);
            Panel(me, 28);
            Txt(new Rect(me.x + 24, me.y + 14, me.width - 48, 40), "YOUR SAVE CODE", 24, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
            Txt(new Rect(me.x + 24, me.y + 54, me.width - 48, 80), CloudCode.Pretty(CloudCode.Code), 60, Color.white, TextAnchor.MiddleLeft, F.Title, 0f);
            bool online = mq != null && mq.Connected;
            string st = Prefs.Dirty ? (online ? "Saving..." : "Waiting for the Agora server") : "Saved " + Ago(CloudCode.LastUpload);
            Txt(new Rect(me.x + 24, me.y + 134, me.width - 48, 36), st, 24, Prefs.Dirty ? Pal.H("FBBF24") : Green, TextAnchor.MiddleLeft, F.Bold, 0f);
            Txt(new Rect(me.x + 24, me.y + 172, me.width - 48, 80), "Your coins, cars, tuning, looks, awards and progress are backed up on the Agora server automatically. Keep this code private: anyone with it can copy your progress.", 21, Muted, TextAnchor.UpperLeft, F.Semi, 0f);
            if (Btn(new Rect(me.x + 24, me.yMax - 78, (me.width - 60) * 0.5f, 60), "COPY CODE", Slate, null, 24, true, 18))
            { GUIUtility.systemCopyBuffer = CloudCode.Pretty(CloudCode.Code); Toast("Code copied"); }
            if (Btn(new Rect(me.center.x + 6, me.yMax - 78, (me.width - 60) * 0.5f, 60), "SAVE NOW", Green, null, 24, online, 18))
            { Prefs.Dirty = true; CloudUploadNow(); Toast("Saved"); }
            y += 350;

            // restore
            var rr = new Rect(24, y, VW - 48, 420);
            Panel(rr, 28);
            Txt(new Rect(rr.x + 24, rr.y + 14, rr.width - 48, 40), "RESTORE FROM ANOTHER PHONE", 24, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
            Txt(new Rect(rr.x + 24, rr.y + 52, rr.width - 48, 60), "Type the save code from your old phone. This replaces everything on this phone.", 21, Muted, TextAnchor.UpperLeft, F.Semi, 0f);
            var ci = new Rect(rr.x + 24, rr.y + 118, rr.width - 260, 70);
            RR(ci, new Color(1, 1, 1, 0.08f), 14);
            var cs = new GUIStyle(St(32, TextAnchor.MiddleLeft, F.Bold)) { padding = new RectOffset(16, 16, 0, 0) };
            cs.normal.textColor = Color.white; cs.focused.textColor = Color.white;
            cloudEdit = GUI.TextField(ci, cloudEdit, 11, cs).ToUpper();
            if (cloudEdit.Length == 0) Txt(new Rect(ci.x + 16, ci.y, ci.width, ci.height), "XXXXX-XXXXX", 30, new Color(1, 1, 1, 0.3f), TextAnchor.MiddleLeft, F.Semi, 0f);
            string code = CloudCode.Clean(cloudEdit);
            bool ok = code.Length == 10 && code != CloudCode.Code && restoreState != 1;
            if (Btn(new Rect(rr.xMax - 220, rr.y + 118, 196, 70), restoreState == 1 ? "..." : "FIND", Primary, null, 28, ok, 18)) StartRestore(code);

            var res = new Rect(rr.x + 24, rr.y + 206, rr.width - 48, 190);
            if (restoreState == 1) Txt(res, "Looking for that save...", 26, Muted, TextAnchor.MiddleCenter, F.Semi, 0f);
            else if (restoreState == 3) Txt(res, mq != null && mq.state == Mqtt.St.Failed ? "Can't reach the Agora server." : "No save found with that code.", 26, Red, TextAnchor.MiddleCenter, F.Bold, 0f);
            else if (restoreState == 2)
            {
                RR(res, new Color(1, 1, 1, 0.05f), 18);
                int coins = Prefs.PeekInt(restoreData, "coins"), best = Prefs.PeekInt(restoreData, "best"), km = Prefs.PeekInt(restoreData, "total_m") / 1000;
                Txt(new Rect(res.x + 20, res.y + 10, res.width - 40, 40), "SAVE FOUND", 26, Green, TextAnchor.MiddleLeft, F.Bold, 0f);
                Txt(new Rect(res.x + 20, res.y + 50, res.width - 40, 40), coins.ToString("N0") + " coins  ·  best " + best.ToString("N0") + " m  ·  " + km + " km", 24, Color.white, TextAnchor.MiddleLeft, F.Semi, 0f);
                if (Btn(new Rect(res.x + 20, res.yMax - 82, res.width * 0.5f - 30, 66), "CANCEL", Slate, null, 24, true, 18)) restoreState = 0;
                if (Btn(new Rect(res.center.x + 10, res.yMax - 82, res.width * 0.5f - 30, 66), "REPLACE", Red, null, 24, true, 18)) ApplyRestore();
            }
            Txt(new Rect(40, rr.yMax + 14, VW - 80, 70), "After a restore both phones share the same save. Play on one of them at a time.", 21, Muted, TextAnchor.UpperCenter, F.Semi, 0f);
        }

        // ---------- season ----------

        void SeasonUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.03f, 0.02f, 0.06f, 0.65f));
            Header("SEASON", () => screen = Screen2.Title);
            float y = TopInset + 130;
            var hd = new Rect(24, y, VW - 48, 220);
            Panel(hd, 28);
            int tier = Season.Tier;
            Txt(new Rect(hd.x + 24, hd.y + 12, hd.width - 48, 56), Season.Name + " SEASON", 40, Color.white, TextAnchor.MiddleLeft, F.Title, 0f);
            Txt(new Rect(hd.x + 24, hd.y + 66, hd.width - 48, 34), Season.DaysLeft + " days left  ·  free for everyone", 22, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
            Txt(new Rect(hd.x + 24, hd.y + 104, 300, 50), "TIER " + tier + " / " + Season.Tiers, 34, Gold, TextAnchor.MiddleLeft, F.Title, 0f);
            Pill(new Rect(hd.xMax - 270, hd.y + 106, 246, 48), new Color(1, 1, 1, 0.08f), "wrench", Cyan, Vouchers.Count + " VOUCHERS", 20, Color.white);
            Bar(new Rect(hd.x + 24, hd.y + 166, hd.width - 48, 18), Season.TierProgress, Gold, new Color(1, 1, 1, 0.1f));
            Txt(new Rect(hd.x + 24, hd.y + 184, hd.width - 48, 30), tier >= Season.Tiers ? "Season complete!" : (Season.Xp - tier * Season.XpPerTier) + " / " + Season.XpPerTier + " XP to the next tier", 19, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
            y += 236;
            Txt(new Rect(30, y, VW - 60, 56), "XP: 100 per km driven, 50 per mission, 100 for the daily challenge. Rewards are paid as you reach each tier; vouchers buy one free tuning level.", 20, Muted, TextAnchor.UpperLeft, F.Semi, 0f);
            y += 66;

            var area = new Rect(24, y, VW - 48, VH - y - BotInset - 20);
            Panel(area, 24);
            var inner = new Rect(area.x + 6, area.y + 6, area.width - 12, area.height - 12);
            float rowH = 92;
            float oy = BeginScroll("season", inner, Season.Tiers * rowH);
            for (int i = 0; i < Season.Tiers; i++)
            {
                int t = i + 1;
                var r = new Rect(6, oy + i * rowH + 4, inner.width - 24, rowH - 10);
                if (r.yMax < 0 || r.y > inner.height) continue;
                bool got = t <= tier, next = t == tier + 1;
                bool big = Season.RewardVouchers(t) > 0;
                RR(r, got ? new Color(1f, 0.77f, 0.19f, 0.12f) : next ? new Color(1f, 0.42f, 0.17f, 0.14f) : new Color(1, 1, 1, 0.04f), 16);
                var ic = new Rect(r.x + 12, r.y + (r.height - 56) * 0.5f, 56, 56);
                RR(ic, got ? Gold : new Color(1, 1, 1, 0.08f), 28);
                Txt(ic, t.ToString(), 24, got ? Color.black : Color.white, TextAnchor.MiddleCenter, F.Title, 0f);
                Icon(new Rect(r.x + 86, r.y + (r.height - 34) * 0.5f, 34, 34), big ? "wrench" : "coin", big ? Cyan : Gold);
                Txt(new Rect(r.x + 132, r.y, r.width - 280, r.height), Season.RewardText(t), 24, got ? Muted : Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
                if (got) Icon(new Rect(r.xMax - 60, r.y + (r.height - 36) * 0.5f, 36, 36), "check", Green);
                else Txt(new Rect(r.xMax - 160, r.y, 146, r.height), (t * Season.XpPerTier).ToString("N0") + " XP", 20, Muted, TextAnchor.MiddleRight, F.Semi, 0f);
            }
            EndScroll(inner, "season", Season.Tiers * rowH);
        }

        // ---------- friends ----------

        Screen2 friendsBack = Screen2.Ranks;
        string friendEdit = "";

        string FriendName(string code, out int best, out Ghost ghost)
        {
            best = 0; ghost = null;
            string name = null;
            foreach (var e in board.Values) if (e.id.StartsWith(code)) { name = e.name; best = e.best; }
            foreach (var g in ghosts.Values) if (g.id.StartsWith(code)) { ghost = g; if (name == null) name = g.name; if (best == 0) best = g.dist; }
            return name;
        }

        void FriendsUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.02f, 0.03f, 0.05f, 0.6f));
            Header("FRIENDS", () => screen = friendsBack);
            float y = TopInset + 140;

            var me = new Rect(24, y, VW - 48, 250);
            Panel(me, 28);
            Txt(new Rect(me.x + 24, me.y + 14, 400, 40), "YOUR FRIEND CODE", 24, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
            Txt(new Rect(me.x + 24, me.y + 50, 300, 70), ShareCode, 54, Color.white, TextAnchor.MiddleLeft, F.Title, 0f);
            if (Btn(new Rect(me.xMax - 220, me.y + 56, 196, 60), "COPY", Slate, null, 24, true, 18)) { GUIUtility.systemCopyBuffer = ShareCode; Toast("Code copied"); }
            var ci = new Rect(me.x + 24, me.y + 150, me.width - 260, 70);
            RR(ci, new Color(1, 1, 1, 0.08f), 14);
            var cs = new GUIStyle(St(30, TextAnchor.MiddleLeft, F.Bold)) { padding = new RectOffset(16, 16, 0, 0) };
            cs.normal.textColor = Color.white; cs.focused.textColor = Color.white;
            friendEdit = GUI.TextField(ci, friendEdit, 8, cs).ToUpper();
            if (friendEdit.Length == 0) Txt(new Rect(ci.x + 16, ci.y, ci.width, ci.height), "Friend's code", 28, new Color(1, 1, 1, 0.35f), TextAnchor.MiddleLeft, F.Semi, 0f);
            if (Btn(new Rect(me.xMax - 220, me.y + 150, 196, 70), "ADD", Primary, null, 28, friendEdit.Trim().Length >= 6, 18))
            {
                if (Friends.Add(friendEdit)) { Toast("Friend added"); friendEdit = ""; }
                else Toast(friendEdit.Trim().ToLower() == Friends.CodeOf(Save.DriverId) ? "That's your own code" : "Already a friend");
            }
            y += 270;

            var list = Friends.Codes;
            Txt(new Rect(30, y, VW - 60, 40), list.Count + " FRIENDS  ·  " + NetStatus.ToUpper(), 22, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
            y += 46;
            var area = new Rect(24, y, VW - 48, VH - y - BotInset - 20);
            Panel(area, 24);
            var inner = new Rect(area.x + 6, area.y + 6, area.width - 12, area.height - 12);
            float rowH = 104;
            float oy = BeginScroll("friends", inner, Mathf.Max(1, list.Count) * rowH);
            if (list.Count == 0)
                Txt(new Rect(20, oy + 20, inner.width - 40, 120), "Swap codes with a friend, or tap the star next to a driver in Ranks.", 24, Muted, TextAnchor.UpperCenter, F.Semi, 0f);
            for (int i = 0; i < list.Count; i++)
            {
                string code = list[i];
                var r = new Rect(6, oy + i * rowH + 4, inner.width - 24, rowH - 10);
                if (r.yMax < 0 || r.y > inner.height) continue;
                RR(r, new Color(1, 1, 1, 0.05f), 16);
                string name = FriendName(code, out int best, out var ghost);
                Icon(new Rect(r.x + 18, r.y + (r.height - 34) * 0.5f, 34, 34), "star", Gold);
                Txt(new Rect(r.x + 66, r.y + 8, r.width - 420, 40), name ?? "Driver " + code.ToUpper(), 26, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
                Txt(new Rect(r.x + 66, r.y + 46, r.width - 420, 32), code.ToUpper() + (best > 0 ? "  ·  best " + best.ToString("N0") + " m" : name == null ? "  ·  not online yet" : ""), 19, Muted, TextAnchor.MiddleLeft, F.Semi, 0f);
                if (Btn(new Rect(r.xMax - 340, r.y + 14, 160, r.height - 28), "RACE", Primary, null, 22, ghost != null, 16)) StartRun(false, ghost);
                if (Btn(new Rect(r.xMax - 168, r.y + 14, 156, r.height - 28), "REMOVE", Slate, null, 20, true, 16)) { Friends.Remove(code); Toast("Removed"); }
            }
            EndScroll(inner, "friends", list.Count * rowH);
        }

        // ---------- tuning (garage tab) ----------

        void TuningTab(Rect p)
        {
            int car = Save.Car;
            float y = p.y + 14;
            Txt(new Rect(p.x + 24, y, p.width - 300, 44), "TUNING: " + Cars.All[car].name.ToUpper(), 26, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
            Pill(new Rect(p.xMax - 260, y + 2, 236, 44), new Color(1, 1, 1, 0.08f), "wrench", Cyan, Vouchers.Count + " VOUCHERS", 19, Color.white);
            y += 56;
            float rowH = Mathf.Min(150, (p.height - 150) / Tuning.Parts);
            Color[] cols = { Pal.H("F97316"), Pal.H("A3A3A3"), Pal.H("22C55E") };
            for (int i = 0; i < Tuning.Parts; i++)
            {
                int lvl = Tuning.Level(car, i);
                var r = new Rect(p.x + 14, y + i * rowH, p.width - 28, rowH - 12);
                RR(r, new Color(1, 1, 1, 0.04f), 18);
                var ic = new Rect(r.x + 12, r.y + (r.height - 64) * 0.5f, 64, 64);
                RR(ic, new Color(cols[i].r, cols[i].g, cols[i].b, 0.18f), 16);
                Icon(new Rect(ic.x + 12, ic.y + 12, 40, 40), Tuning.Icons[i], cols[i]);
                Txt(new Rect(r.x + 92, r.y + 8, r.width - 300, 40), Tuning.Names[i].ToUpper(), 30, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
                Txt(new Rect(r.x + 92, r.y + 46, r.width - 300, 56), Tuning.Info[i], 21, Muted, TextAnchor.UpperLeft, F.Semi, 0f);
                for (int k = 0; k < Tuning.Max; k++)
                    RR(new Rect(r.x + 92 + k * 46, r.yMax - 24, 38, 10), k < lvl ? cols[i] : new Color(1, 1, 1, 0.12f), 5);
                var b = new Rect(r.xMax - 196, r.y + (r.height - 72) * 0.5f, 184, 72);
                if (lvl >= Tuning.Max) { RR(b, new Color(1, 1, 1, 0.06f), 20); Txt(b, "MAXED", 28, Gold, TextAnchor.MiddleCenter, F.Bold, 0f); }
                else if (Vouchers.Count > 0)
                {
                    if (Btn(b, "VOUCHER", Cyan * 0.85f, "wrench", 24, true, 20))
                    { Vouchers.Count--; Tuning.SetLevel(car, i, lvl + 1); Sfx.I.Play("buy"); Toast(Tuning.Names[i] + " level " + (lvl + 1)); }
                }
                else
                {
                    int cost = Tuning.Cost(car, lvl);
                    if (Btn(b, cost.ToString("N0"), Green, "coin", 28, Save.Coins >= cost, 20))
                    { Save.Coins -= cost; Tuning.SetLevel(car, i, lvl + 1); Sfx.I.Play("buy"); }
                }
            }
            Txt(new Rect(p.x + 24, y + Tuning.Parts * rowH + 4, p.width - 48, 60), "Tuning belongs to this car. Pick another car in CARS to tune it.", 20, Muted, TextAnchor.UpperLeft, F.Semi, 0f);
        }
    }
}
