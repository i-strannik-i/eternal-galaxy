package com.eternalgalaxy.updates;

import android.app.Activity;
import android.content.ContentProvider;
import android.content.ContentValues;
import android.content.Intent;
import android.content.pm.PackageInfo;
import android.content.pm.PackageManager;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;
import android.os.Build;
import android.os.ParcelFileDescriptor;
import android.provider.OpenableColumns;

import java.io.File;
import java.io.FileNotFoundException;
import java.util.Arrays;

public final class UpdateFile extends ContentProvider {
    private static final String APK = "eternal-galaxy-update.apk";
    private static final String MIME = "application/vnd.android.package-archive";

    public static String path(Activity activity) {
        return new File(activity.getCacheDir(), APK).getAbsolutePath();
    }

    public static long installedVersion(Activity activity) throws PackageManager.NameNotFoundException {
        return version(activity.getPackageManager().getPackageInfo(activity.getPackageName(), 0));
    }

    @SuppressWarnings("deprecation")
    public static boolean matches(Activity activity, long expectedVersion) throws PackageManager.NameNotFoundException {
        PackageManager manager = activity.getPackageManager();
        PackageInfo installed = manager.getPackageInfo(activity.getPackageName(), PackageManager.GET_SIGNATURES);
        PackageInfo candidate = manager.getPackageArchiveInfo(path(activity), PackageManager.GET_SIGNATURES);
        return candidate != null && installed.packageName.equals(candidate.packageName)
            && expectedVersion == version(candidate) && version(candidate) > version(installed)
            && installed.signatures != null && Arrays.equals(installed.signatures, candidate.signatures);
    }

    public static void install(Activity activity) {
        Uri uri = Uri.parse("content://" + activity.getPackageName() + ".updates/" + APK);
        activity.startActivity(new Intent(Intent.ACTION_VIEW).setDataAndType(uri, MIME)
            .addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION));
    }

    @SuppressWarnings("deprecation")
    private static long version(PackageInfo info) {
        return Build.VERSION.SDK_INT >= 28 ? info.getLongVersionCode() : info.versionCode;
    }

    @Override public boolean onCreate() { return true; }
    @Override public String getType(Uri uri) { return MIME; }

    @Override public ParcelFileDescriptor openFile(Uri uri, String mode) throws FileNotFoundException {
        if (!("/" + APK).equals(uri.getPath()) || !"r".equals(mode))
            throw new FileNotFoundException();
        return ParcelFileDescriptor.open(new File(getContext().getCacheDir(), APK), ParcelFileDescriptor.MODE_READ_ONLY);
    }

    @Override public Cursor query(Uri uri, String[] projection, String selection, String[] args, String order) {
        if (!("/" + APK).equals(uri.getPath()))
            return null;
        File file = new File(getContext().getCacheDir(), APK);
        String[] columns = projection != null ? projection : new String[] {
            OpenableColumns.DISPLAY_NAME, OpenableColumns.SIZE
        };
        MatrixCursor cursor = new MatrixCursor(columns, 1);
        MatrixCursor.RowBuilder row = cursor.newRow();
        for (String column : columns) {
            switch (column) {
                case OpenableColumns.DISPLAY_NAME: row.add(APK); break;
                case OpenableColumns.SIZE: row.add(file.length()); break;
                default: row.add(null);
            }
        }
        return cursor;
    }

    @Override public Uri insert(Uri uri, ContentValues values) { throw new UnsupportedOperationException(); }
    @Override public int update(Uri uri, ContentValues values, String selection, String[] args) { throw new UnsupportedOperationException(); }
    @Override public int delete(Uri uri, String selection, String[] args) { throw new UnsupportedOperationException(); }
}
