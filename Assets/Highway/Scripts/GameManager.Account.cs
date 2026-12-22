using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Highway
{
    /// <summary>
    /// Cloud save account: a player name + password, like the other Agora games.
    /// The phone turns name + password into a secret key; the save is sealed (AES + HMAC) before it leaves the phone,
    /// and it is kept under a topic only that key can find. The server never sees the password or the progress.
    /// A small "name claim" makes each name unique.
    /// </summary>
    public static class CloudAcct
    {
        const string NameTopic = "bg/highway/name/", AcctTopic = "bg/highway/acct/";

        public static string Name { get => Prefs.GetString("cloud_acct_name", ""); private set { Prefs.SetString("cloud_acct_name", value); Prefs.Save(); } }
        static string KeyB64 { get => Prefs.GetString("cloud_acct_key", ""); set { Prefs.SetString("cloud_acct_key", value); Prefs.Save(); } }
        public static bool SignedIn => Name.Length > 0 && KeyB64.Length > 0;
        public static byte[] Key => SignedIn ? Convert.FromBase64String(KeyB64) : null;

        public static string Clean(string s) => (s ?? "").Trim();
        public static bool NameOk(string n) { n = Clean(n); if (n.Length < 3 || n.Length > 20) return false; foreach (char c in n) if (!char.IsLetterOrDigit(c) && c != '_' && c != '-' && c != ' ' && c != '.') return false; return true; }

        static string Hex(byte[] b, int n) { var sb = new StringBuilder(); for (int i = 0; i < n; i++) sb.Append(b[i].ToString("x2")); return sb.ToString(); }
        static byte[] Sha(string s) { using (var h = SHA256.Create()) return h.ComputeHash(Encoding.UTF8.GetBytes(s)); }
        static byte[] Hmac(byte[] key, byte[] data) { using (var h = new HMACSHA256(key)) return h.ComputeHash(data); }
        static byte[] Hmac(byte[] key, string s) => Hmac(key, Encoding.UTF8.GetBytes(s));

        public static string NameTopicOf(string name) => NameTopic + Hex(Sha("hwd-name|" + Clean(name).ToLowerInvariant()), 16);
        public static string AcctTopicOf(byte[] key) => AcctTopic + Hex(Hmac(key, "id"), 16);
        public static string MyTopic => SignedIn ? AcctTopicOf(Key) : null;

        /// <summary>Slow on purpose (guessing passwords costs time). About 0.1-0.3 s on a phone.</summary>
        public static byte[] Derive(string name, string password)
        {
            var salt = Encoding.UTF8.GetBytes("hwd-acct|" + Clean(name).ToLowerInvariant());
            using (var k = new Rfc2898DeriveBytes(Encoding.UTF8.GetBytes(password ?? ""), salt, 12000)) return k.GetBytes(32);
        }

        public static void SignIn(string name, byte[] key) { KeyB64 = Convert.ToBase64String(key); Name = Clean(name); }
        public static void SignOut() { Prefs.DeleteKey("cloud_acct_key"); Prefs.DeleteKey("cloud_acct_name"); Prefs.DeleteKey("cloud_last"); Prefs.Save(); }

        public static string NameClaim() => "HWNAME1";

        public static string Seal(byte[] key, string text)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = Hmac(key, "enc"); aes.GenerateIV();
                byte[] plain = Encoding.UTF8.GetBytes(text), ct;
                using (var e = aes.CreateEncryptor()) ct = e.TransformFinalBlock(plain, 0, plain.Length);
                var body = new byte[16 + ct.Length];
                Buffer.BlockCopy(aes.IV, 0, body, 0, 16); Buffer.BlockCopy(ct, 0, body, 16, ct.Length);
                var tag = Hmac(Hmac(key, "mac"), body);
                return "HWACC1:" + Convert.ToBase64String(body) + ":" + Convert.ToBase64String(tag);
            }
        }

        /// <summary>The save inside, or null when the password is wrong or the text isn't ours.</summary>
        public static string Open(byte[] key, string sealedText)
        {
            try
            {
                if (sealedText == null || !sealedText.StartsWith("HWACC1:", StringComparison.Ordinal)) return null;
                var p = sealedText.Split(':');
                if (p.Length != 3) return null;
                var body = Convert.FromBase64String(p[1]); var tag = Convert.FromBase64String(p[2]);
                var want = Hmac(Hmac(key, "mac"), body);
                if (tag.Length != want.Length) return null;
                int diff = 0; for (int i = 0; i < tag.Length; i++) diff |= tag[i] ^ want[i];
                if (diff != 0 || body.Length < 32) return null;
                using (var aes = Aes.Create())
                {
                    aes.Key = Hmac(key, "enc");
                    var iv = new byte[16]; Buffer.BlockCopy(body, 0, iv, 0, 16); aes.IV = iv;
                    using (var d = aes.CreateDecryptor())
                    {
                        var plain = d.TransformFinalBlock(body, 16, body.Length - 16);
                        string s = Encoding.UTF8.GetString(plain);
                        return Prefs.Valid(s) ? s : null;
                    }
                }
            }
            catch { return null; }
        }
    }

    public partial class GameManager
    {
        // account screen: 0 choose, 1 create, 2 sign in
        int acctTab;
        string acctName = "", acctPass = "", acctPass2 = "";
        // lookup: 0 idle, 1 working, then the answer
        enum AcctLook { Idle, Working, Taken, Created, NoAccount, WrongPassword, Found, Offline }
        AcctLook acctLook;
        bool acctCreating, acctSubbed, acctNameSeen, acctConfirmDelete, acctConfirmOut;
        float acctT;
        string acctNameTopic, acctSaveTopic, acctFound;
        byte[] acctKey;

        void AcctStart(bool create)
        {
            acctCreating = create;
            acctKey = CloudAcct.Derive(acctName, acctPass);
            acctNameTopic = CloudAcct.NameTopicOf(acctName);
            acctSaveTopic = CloudAcct.AcctTopicOf(acctKey);
            acctNameSeen = false; acctFound = null; acctSubbed = false; acctT = 0f;
            acctLook = AcctLook.Working;
            EnsureNet();
        }

        void AcctUpdate()
        {
            if (acctLook != AcctLook.Working) return;
            EnsureNet();
            acctT += Time.unscaledDeltaTime;
            if (mq != null && mq.Connected && !acctSubbed)
            {
                mq.Subscribe(acctNameTopic); mq.Subscribe(acctSaveTopic);
                acctSubbed = true; acctT = 0f;
            }
            if (!acctSubbed)
            {
                if (acctT > 12f || (mq != null && mq.state == Mqtt.St.Failed)) acctLook = AcctLook.Offline;
                return;
            }
            // retained messages arrive right after subscribing; give them a few seconds
            bool done = acctFound != null || (acctCreating && acctNameSeen) || acctT > 5f;
            if (!done) return;
            mq.Unsubscribe(acctNameTopic); mq.Unsubscribe(acctSaveTopic); acctSubbed = false;
            if (acctCreating)
            {
                if (acctNameSeen || acctFound != null) { acctLook = AcctLook.Taken; return; }
                mq.Publish(acctNameTopic, CloudAcct.NameClaim(), true);
                CloudAcct.SignIn(acctName, acctKey);
                Prefs.Dirty = true; CloudUploadNow();
                acctLook = AcctLook.Created; acctPass = acctPass2 = "";
                Sfx.I.Play("mission"); Toast("Account created - your progress is saved");
            }
            else
            {
                if (acctFound != null) { acctLook = AcctLook.Found; return; }
                acctLook = acctNameSeen ? AcctLook.WrongPassword : AcctLook.NoAccount;
            }
        }

        /// <summary>Network inbox for the account lookups.</summary>
        bool AcctMessage(string topic, string text)
        {
            if (!topic.StartsWith("bg/highway/name/") && !topic.StartsWith("bg/highway/acct/")) return false;
            if (acctLook != AcctLook.Working) return true;
            if (topic == acctNameTopic && !string.IsNullOrEmpty(text)) acctNameSeen = true;
            else if (topic == acctSaveTopic && !string.IsNullOrEmpty(text))
            {
                var s = CloudAcct.Open(acctKey, text);
                if (s != null) acctFound = s;
            }
            return true;
        }

        /// <summary>Signed in on this phone: use the account's save (replaces this phone's progress).</summary>
        void AcctUseCloud()
        {
            CloudAcct.SignIn(acctName, acctKey);
            restoreData = acctFound;
            restoreCode = CloudCode.Code;
            acctFound = null; acctLook = AcctLook.Idle; acctPass = acctPass2 = ""; acctTab = 0;
            ApplyRestore();
            Toast("Signed in as " + CloudAcct.Name);
        }

        /// <summary>Signed in on this phone, keeping this phone's progress (it replaces the account's save).</summary>
        void AcctKeepPhone()
        {
            CloudAcct.SignIn(acctName, acctKey);
            acctFound = null; acctLook = AcctLook.Idle; acctPass = acctPass2 = ""; acctTab = 0;
            Prefs.Dirty = true; CloudUploadNow();
            Toast("Signed in as " + CloudAcct.Name);
        }

        void AcctDelete()
        {
            if (mq == null || !mq.Connected) { Toast("Can't reach the Agora server"); return; }
            mq.Publish(CloudAcct.MyTopic, "", true);
            mq.Publish(CloudAcct.NameTopicOf(CloudAcct.Name), "", true);
            CloudAcct.SignOut();
            acctConfirmDelete = false;
            Toast("Account deleted. Your progress stays on this phone.");
        }

        string Field(Rect r, string val, string hint, bool password, int max)
        {
            RR(r, new Color(1, 1, 1, 0.08f), 14);
            var cs = new GUIStyle(St(30, TextAnchor.MiddleLeft, F.Bold)) { padding = new RectOffset(18, 18, 0, 0) };
            cs.normal.textColor = Color.white; cs.focused.textColor = Color.white;
            val = password ? GUI.PasswordField(r, val, '•', max, cs) : GUI.TextField(r, val, max, cs);
            if (val.Length == 0) Txt(new Rect(r.x + 18, r.y, r.width - 36, r.height), hint, 26, new Color(1, 1, 1, 0.3f), TextAnchor.MiddleLeft, F.Semi, 0f);
            return val;
        }

        void CloudUI()
        {
            Fill(new Rect(0, 0, VW, VH), new Color(0.02f, 0.03f, 0.05f, 0.6f));
            Header("CLOUD SAVE", () => { restoreState = 0; acctLook = AcctLook.Idle; acctConfirmDelete = acctConfirmOut = false; screen = Screen2.Settings; });
            float y = TopInset + 140;
            bool online = mq != null && mq.Connected;

            if (CloudAcct.SignedIn)
            {
                var me = new Rect(24, y, VW - 48, 380);
                Panel(me, 28);
                Txt(new Rect(me.x + 24, me.y + 14, me.width - 48, 40), "SIGNED IN AS", 24, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
                Txt(new Rect(me.x + 24, me.y + 54, me.width - 48, 76), CloudAcct.Name, 52, Color.white, TextAnchor.MiddleLeft, F.Title, 0f);
                string st = Prefs.Dirty ? (online ? "Saving..." : "Waiting for the Agora server") : "Saved " + Ago(CloudCode.LastUpload);
                Txt(new Rect(me.x + 24, me.y + 132, me.width - 48, 36), st, 24, Prefs.Dirty ? Pal.H("FBBF24") : Green, TextAnchor.MiddleLeft, F.Bold, 0f);
                Txt(new Rect(me.x + 24, me.y + 172, me.width - 48, 110), "Coins, cars, tuning, looks, awards and progress are saved to your account automatically. On a new phone, choose SIGN IN with the same name and password.", 21, Muted, TextAnchor.UpperLeft, F.Semi, 0f);
                if (Btn(new Rect(me.x + 24, me.yMax - 78, (me.width - 60) * 0.5f, 60), "SAVE NOW", Green, null, 24, online, 18))
                { Prefs.Dirty = true; CloudUploadNow(); Toast("Saved"); }
                if (Btn(new Rect(me.center.x + 6, me.yMax - 78, (me.width - 60) * 0.5f, 60), "SIGN OUT", Slate, null, 24, true, 18)) acctConfirmOut = true;
                y += 400;

                if (acctConfirmOut || acctConfirmDelete)
                {
                    var c = new Rect(24, y, VW - 48, 230);
                    Panel(c, 28);
                    Txt(new Rect(c.x + 24, c.y + 16, c.width - 48, 110), acctConfirmOut
                        ? "Sign out? Your progress stays on this phone but stops saving to the cloud until you sign in again."
                        : "Delete your account? The cloud copy is erased and the name becomes free. Your progress stays on this phone.", 23, Color.white, TextAnchor.UpperLeft, F.Semi, 0f);
                    if (Btn(new Rect(c.x + 24, c.yMax - 84, (c.width - 60) * 0.5f, 64), "CANCEL", Slate, null, 24, true, 18)) acctConfirmOut = acctConfirmDelete = false;
                    if (Btn(new Rect(c.center.x + 6, c.yMax - 84, (c.width - 60) * 0.5f, 64), acctConfirmOut ? "SIGN OUT" : "DELETE", Red, null, 24, acctConfirmOut || online, 18))
                    {
                        if (acctConfirmOut) { CloudAcct.SignOut(); acctConfirmOut = false; Toast("Signed out"); }
                        else AcctDelete();
                    }
                }
                else if (Btn(new Rect(VW * 0.5f - 170, y, 340, 60), "DELETE ACCOUNT", new Color(1, 1, 1, 0.06f), null, 22, true, 18)) acctConfirmDelete = true;
                return;
            }

            // not signed in: create an account or sign in
            var tabs = new Rect(24, y, VW - 48, 76);
            if (acctTab == 0) acctTab = 1;
            int t = Segmented(tabs, new[] { "CREATE ACCOUNT", "SIGN IN" }, acctTab - 1) + 1;
            if (t != acctTab && acctLook != AcctLook.Working) { acctTab = t; acctLook = AcctLook.Idle; acctPass = acctPass2 = ""; }
            y += 96;
            bool create = acctTab == 1;

            var p = new Rect(24, y, VW - 48, create ? 560 : 470);
            Panel(p, 28);
            Txt(new Rect(p.x + 24, p.y + 14, p.width - 48, 70), create
                ? "Save your progress to the cloud and get it back on any phone."
                : "Use the name and password you made on your other phone.", 22, Muted, TextAnchor.UpperLeft, F.Semi, 0f);
            float fy = p.y + 92;
            bool busy = acctLook == AcctLook.Working;
            GUI.enabled = !busy;
            acctName = Field(new Rect(p.x + 24, fy, p.width - 48, 76), acctName, "Account name", false, 20); fy += 92;
            acctPass = Field(new Rect(p.x + 24, fy, p.width - 48, 76), acctPass, "Password", true, 40); fy += 92;
            if (create) { acctPass2 = Field(new Rect(p.x + 24, fy, p.width - 48, 76), acctPass2, "Repeat password", true, 40); fy += 92; }
            GUI.enabled = true;

            string hint = null;
            if (acctName.Length > 0 && !CloudAcct.NameOk(acctName)) hint = "Name: 3-20 letters, digits, spaces, . _ -";
            else if (create && acctPass.Length > 0 && acctPass.Length < 6) hint = "Password: at least 6 characters";
            else if (create && acctPass2.Length > 0 && acctPass2 != acctPass) hint = "The passwords don't match";
            bool ok = CloudAcct.NameOk(acctName) && acctPass.Length >= (create ? 6 : 1) && (!create || acctPass2 == acctPass) && !busy;

            string msg = hint; Color mc = Pal.H("FBBF24");
            switch (acctLook)
            {
                case AcctLook.Working: msg = create ? "Creating your account..." : "Signing in..."; mc = Muted; break;
                case AcctLook.Taken: msg = "That name is taken. Try another one."; mc = Red; break;
                case AcctLook.NoAccount: msg = "No account with that name."; mc = Red; break;
                case AcctLook.WrongPassword: msg = "Wrong password."; mc = Red; break;
                case AcctLook.Offline: msg = "Can't reach the Agora server. Check your internet."; mc = Red; break;
            }
            if (msg != null) Txt(new Rect(p.x + 24, fy - 6, p.width - 48, 40), msg, 22, mc, TextAnchor.MiddleLeft, F.Bold, 0f);
            if (Btn(new Rect(p.x + 24, p.yMax - 96, p.width - 48, 76), busy ? "..." : create ? "CREATE ACCOUNT" : "SIGN IN", Primary, null, 30, ok, 20))
                AcctStart(create);
            y = p.yMax + 20;

            if (acctLook == AcctLook.Found && acctFound != null)
            {
                // the account has a save: which progress wins?
                Fill(new Rect(0, 0, VW, VH), new Color(0, 0, 0, 0.6f));
                var d = new Rect(24, VH * 0.5f - 300, VW - 48, 600);
                Panel(d, 28);
                Txt(new Rect(d.x + 24, d.y + 18, d.width - 48, 50), "WELCOME BACK, " + CloudAcct.Clean(acctName).ToUpperInvariant(), 32, Green, TextAnchor.MiddleLeft, F.Title, 0f);
                int coins = Prefs.PeekInt(acctFound, "coins"), best = Prefs.PeekInt(acctFound, "best"), km = Prefs.PeekInt(acctFound, "total_m") / 1000;
                Txt(new Rect(d.x + 24, d.y + 80, d.width - 48, 36), "Cloud save", 22, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
                Txt(new Rect(d.x + 24, d.y + 114, d.width - 48, 40), coins.ToString("N0") + " coins  ·  best " + best.ToString("N0") + " m  ·  " + km + " km", 26, Color.white, TextAnchor.MiddleLeft, F.Semi, 0f);
                Txt(new Rect(d.x + 24, d.y + 168, d.width - 48, 36), "This phone", 22, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
                Txt(new Rect(d.x + 24, d.y + 202, d.width - 48, 40), Save.Coins.ToString("N0") + " coins  ·  best " + Save.Best.ToString("N0") + " m  ·  " + (Prefs.GetInt("total_m") / 1000) + " km", 26, Color.white, TextAnchor.MiddleLeft, F.Semi, 0f);
                Txt(new Rect(d.x + 24, d.y + 256, d.width - 48, 80), "Which progress do you want to keep? The other one is replaced.", 22, Muted, TextAnchor.UpperLeft, F.Semi, 0f);
                if (Btn(new Rect(d.x + 24, d.y + 340, d.width - 48, 76), "USE CLOUD SAVE", Green, null, 28, true, 20)) AcctUseCloud();
                else if (Btn(new Rect(d.x + 24, d.y + 428, d.width - 48, 70), "KEEP THIS PHONE'S", Slate, null, 26, true, 20)) AcctKeepPhone();
                else if (Btn(new Rect(d.x + 24, d.y + 510, d.width - 48, 64), "CANCEL", new Color(1, 1, 1, 0.06f), null, 24, true, 18)) { acctLook = AcctLook.Idle; acctFound = null; }
                return;
            }

            // old save codes (before accounts) can still be brought over once
            OldCodeRestore(y);
        }

        void OldCodeRestore(float y)
        {
            var rr = new Rect(24, y, VW - 48, restoreState == 2 ? 400 : 250);
            if (rr.yMax > VH - BotInset) return;
            Panel(rr, 28);
            Txt(new Rect(rr.x + 24, rr.y + 12, rr.width - 48, 40), "HAVE AN OLD SAVE CODE?", 22, Muted, TextAnchor.MiddleLeft, F.Bold, 0f);
            var ci = new Rect(rr.x + 24, rr.y + 60, rr.width - 260, 70);
            cloudEdit = Field(ci, cloudEdit, "XXXXX-XXXXX", false, 11).ToUpper();
            string code = CloudCode.Clean(cloudEdit);
            bool ok = code.Length == 10 && restoreState != 1;
            if (Btn(new Rect(rr.xMax - 220, rr.y + 60, 196, 70), restoreState == 1 ? "..." : "FIND", Slate, null, 28, ok, 18)) StartRestore(code);
            var res = new Rect(rr.x + 24, rr.y + 146, rr.width - 48, rr.height - 160);
            if (restoreState == 1) Txt(res, "Looking for that save...", 24, Muted, TextAnchor.UpperCenter, F.Semi, 0f);
            else if (restoreState == 3) Txt(res, mq != null && mq.state == Mqtt.St.Failed ? "Can't reach the Agora server." : "No save found with that code.", 24, Red, TextAnchor.UpperCenter, F.Bold, 0f);
            else if (restoreState == 2)
            {
                int coins = Prefs.PeekInt(restoreData, "coins"), best = Prefs.PeekInt(restoreData, "best"), km = Prefs.PeekInt(restoreData, "total_m") / 1000;
                Txt(new Rect(res.x, res.y, res.width, 40), "SAVE FOUND", 24, Green, TextAnchor.MiddleLeft, F.Bold, 0f);
                Txt(new Rect(res.x, res.y + 40, res.width, 40), coins.ToString("N0") + " coins  ·  best " + best.ToString("N0") + " m  ·  " + km + " km", 24, Color.white, TextAnchor.MiddleLeft, F.Semi, 0f);
                if (Btn(new Rect(res.x, res.yMax - 76, res.width * 0.5f - 10, 66), "CANCEL", Slate, null, 24, true, 18)) restoreState = 0;
                if (Btn(new Rect(res.center.x + 10, res.yMax - 76, res.width * 0.5f - 10, 66), "REPLACE", Red, null, 24, true, 18)) ApplyRestore();
            }
            else Txt(res, "Bring progress over from a phone that had the old save code, then create an account to keep it safe.", 20, Muted, TextAnchor.UpperLeft, F.Semi, 0f);
        }
    }
}
