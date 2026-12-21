#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace Highway.EditorTools
{
    /// <summary>
    /// In-game updates need two manifest entries: permission to open the package installer, and the
    /// small provider (ApkProvider.java) that hands the downloaded APK to it. Added to the generated Gradle project.
    /// </summary>
    public class UpdaterManifest : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 10;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string mf = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(mf)) { Debug.LogWarning("[Highway] updater: no manifest at " + mf); return; }
            string s = File.ReadAllText(mf);
            if (!s.Contains("REQUEST_INSTALL_PACKAGES"))
            {
                int app = s.IndexOf("<application");
                s = s.Insert(app, "<uses-permission android:name=\"android.permission.REQUEST_INSTALL_PACKAGES\" />\n  ");
            }
            if (!s.Contains("ApkProvider"))
            {
                string provider = "\n    <provider android:name=\"com.polemarxos.highwaydodge.ApkProvider\" android:authorities=\"com.polemarxos.highwaydodge.apk\" android:exported=\"false\" android:grantUriPermissions=\"true\" />\n  ";
                int end = s.LastIndexOf("</application>");
                if (end > 0) s = s.Insert(end, provider);
                else
                {
                    // <application ... /> (self-closing): open it up
                    int app = s.IndexOf("<application");
                    int close = s.IndexOf("/>", app);
                    s = s.Substring(0, close) + ">" + provider + "</application>" + s.Substring(close + 2);
                }
            }
            File.WriteAllText(mf, s);
            Debug.Log("[Highway] updater: manifest patched");
        }
    }
}
#endif
