package com.polemarxos.highwaydodge;

import android.app.Activity;
import android.content.ContentProvider;
import android.content.ContentValues;
import android.content.Intent;
import android.database.Cursor;
import android.net.Uri;
import android.os.Build;
import android.os.ParcelFileDescriptor;
import android.provider.Settings;
import java.io.File;
import java.io.FileNotFoundException;

/**
 * In-game updates: serves the downloaded update APK (only update.apk in the app's cache folder)
 * to Android's package installer, and opens the installer.
 */
public class ApkProvider extends ContentProvider {
    static final String AUTH = "com.polemarxos.highwaydodge.apk";

    @Override public boolean onCreate() { return true; }

    File apk() { return new File(getContext().getCacheDir(), "update.apk"); }

    @Override public ParcelFileDescriptor openFile(Uri uri, String mode) throws FileNotFoundException {
        return ParcelFileDescriptor.open(apk(), ParcelFileDescriptor.MODE_READ_ONLY);
    }
    @Override public String getType(Uri uri) { return "application/vnd.android.package-archive"; }
    @Override public Cursor query(Uri u, String[] p, String s, String[] a, String o) { return null; }
    @Override public Uri insert(Uri u, ContentValues v) { return null; }
    @Override public int delete(Uri u, String s, String[] a) { return 0; }
    @Override public int update(Uri u, ContentValues v, String s, String[] a) { return 0; }

    /** 1 = installer opened, 0 = the player must first allow installs from this app (settings opened), -1 = failed. */
    public static int install(Activity act) {
        try {
            if (Build.VERSION.SDK_INT >= 26 && !act.getPackageManager().canRequestPackageInstalls()) {
                Intent s = new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES, Uri.parse("package:" + act.getPackageName()));
                act.startActivity(s);
                return 0;
            }
            Intent i = new Intent(Intent.ACTION_VIEW);
            i.setDataAndType(Uri.parse("content://" + AUTH + "/update.apk"), "application/vnd.android.package-archive");
            i.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION | Intent.FLAG_ACTIVITY_NEW_TASK);
            act.startActivity(i);
            return 1;
        } catch (Exception e) {
            return -1;
        }
    }

    /** Where the update must be saved (the folder this provider serves). */
    public static String apkPath(Activity act) { return new File(act.getCacheDir(), "update.apk").getAbsolutePath(); }

    /** The installed versionCode (to compare with the update feed). */
    public static int versionCode(Activity act) {
        try { return act.getPackageManager().getPackageInfo(act.getPackageName(), 0).versionCode; }
        catch (Exception e) { return 0; }
    }
}
