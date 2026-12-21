using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace Highway
{
    /// <summary>
    /// Auto update (0.8.6): at start the game reads the release feed; a newer version downloads by itself in the
    /// background, then the title screen offers INSTALL, which opens Android's installer (ApkProvider.java).
    /// </summary>
    public partial class GameManager
    {
        const string FeedUrl = "https://raw.githubusercontent.com/polemarxos/Endless-Highway-Dodge/main/hub/feed.json";
        enum Upd { None, Downloading, Ready, Failed }
        Upd upd;
        string updName = "";
        int updCode;
        float updProgress;

        static string updPath;
        // the app's internal cache folder: the one ApkProvider hands to the installer (temporaryCachePath can be on external storage)
        static string UpdPath
        {
            get
            {
                if (updPath == null)
                {
                    try { using (var p = new AndroidJavaClass("com.polemarxos.highwaydodge.ApkProvider")) updPath = p.CallStatic<string>("apkPath", Activity()); }
                    catch { updPath = Path.Combine(Application.temporaryCachePath, "update.apk"); }
                }
                return updPath;
            }
        }

        static AndroidJavaObject Activity()
        {
            using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) return up.GetStatic<AndroidJavaObject>("currentActivity");
        }

        static int InstalledCode()
        {
            if (Application.platform != RuntimePlatform.Android) return 0;
            try { using (var p = new AndroidJavaClass("com.polemarxos.highwaydodge.ApkProvider")) return p.CallStatic<int>("versionCode", Activity()); }
            catch { return 0; }
        }

        IEnumerator UpdateCheck()
        {
            if (Application.platform != RuntimePlatform.Android) yield break;
            int cur = InstalledCode();
            if (cur <= 0) yield break;
            // an update file left over from an install that already happened
            if (File.Exists(UpdPath) && Prefs.GetInt("upd_code", 0) <= cur) { try { File.Delete(UpdPath); } catch { } }
            yield return new WaitForSecondsRealtime(4f);
            while (true)
            {
                using (var rq = UnityWebRequest.Get(FeedUrl + "?t=" + System.DateTime.UtcNow.Ticks / 600000000L))
                {
                    rq.timeout = 15;
                    yield return rq.SendWebRequest();
                    if (rq.result == UnityWebRequest.Result.Success)
                    {
                        string j = rq.downloadHandler.text;
                        var mc = Regex.Match(j, "\"versionCode\"\\s*:\\s*(\\d+)");
                        var mn = Regex.Match(j, "\"versionName\"\\s*:\\s*\"([^\"]*)\"");
                        var ma = Regex.Match(j, "\"apk\"\\s*:\\s*\"([^\"]*)\"");
                        if (mc.Success && ma.Success && int.Parse(mc.Groups[1].Value) > cur)
                        {
                            updCode = int.Parse(mc.Groups[1].Value);
                            updName = mn.Success ? mn.Groups[1].Value : "";
                            yield return DownloadUpdate(ma.Groups[1].Value);
                            yield break;
                        }
                        yield break;   // up to date
                    }
                }
                yield return new WaitForSecondsRealtime(120f);   // offline: try again later
            }
        }

        IEnumerator DownloadUpdate(string url)
        {
            if (File.Exists(UpdPath) && Prefs.GetInt("upd_code", 0) == updCode) { upd = Upd.Ready; yield break; }
            upd = Upd.Downloading; updProgress = 0f;
            string tmp = UpdPath + ".part";
            using (var rq = new UnityWebRequest(url, UnityWebRequest.kHttpVerbGET))
            {
                rq.downloadHandler = new DownloadHandlerFile(tmp) { removeFileOnAbort = true };
                var op = rq.SendWebRequest();
                while (!op.isDone) { updProgress = rq.downloadProgress; yield return null; }
                if (rq.result != UnityWebRequest.Result.Success || new FileInfo(tmp).Length < 1_000_000)
                {
                    upd = Upd.Failed;
                    try { File.Delete(tmp); } catch { }
                    yield break;
                }
            }
            try { if (File.Exists(UpdPath)) File.Delete(UpdPath); File.Move(tmp, UpdPath); }
            catch { upd = Upd.Failed; yield break; }
            Prefs.SetInt("upd_code", updCode); Prefs.Save();
            upd = Upd.Ready;
            Toast("Update " + updName + " is ready: tap INSTALL on the title screen");
        }

        void InstallUpdate()
        {
            int r = -1;
            try { using (var p = new AndroidJavaClass("com.polemarxos.highwaydodge.ApkProvider")) r = p.CallStatic<int>("install", Activity()); }
            catch { r = -1; }
            if (r == 0) Toast("Allow installs from Highway Dodge, then tap INSTALL again");
            else if (r < 0) Toast("Couldn't open the installer. Update from Agora instead.");
        }

        /// <summary>The update bar on the title screen.</summary>
        void UpdateBanner(Rect r)
        {
            if (upd == Upd.None || upd == Upd.Failed) return;
            bool ready = upd == Upd.Ready;
            Color c = ready ? Green : new Color(0.15f, 0.4f, 0.85f);
            RR(r, new Color(c.r * 0.45f, c.g * 0.45f, c.b * 0.45f, 0.95f), r.height * 0.5f);
            RRLine(r, c, r.height * 0.5f, 2f);
            if (!ready) RR(new Rect(r.x + 4, r.y + 4, (r.width - 8) * Mathf.Clamp01(updProgress), r.height - 8), new Color(c.r, c.g, c.b, 0.45f), r.height * 0.5f - 4);
            Icon(new Rect(r.x + 16, r.y + 12, r.height - 24, r.height - 24), ready ? "check" : "play", Color.white);
            string t = ready ? "UPDATE " + updName + " READY  ·  TAP TO INSTALL" : "DOWNLOADING UPDATE " + updName + "  ·  " + Mathf.RoundToInt(updProgress * 100f) + "%";
            Txt(new Rect(r.x + r.height, r.y, r.width - r.height - 16, r.height), t, 20, Color.white, TextAnchor.MiddleLeft, F.Bold, 0f);
            if (ready && GUI.Button(r, GUIContent.none, GUIStyle.none)) { Sfx.I.Play("click"); InstallUpdate(); }
        }
    }
}
