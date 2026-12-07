#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace EternalGalaxy
{
    internal static class ArrivalClientUpdate
    {
        [Serializable]
        internal sealed class Release
        {
            public int versionCode;
            public string sha256;
            public long size;
            public bool HasPackage => size > 0 && size <= 300L * 1024 * 1024 && sha256?.Length == 64 && sha256.All(Uri.IsHexDigit);
        }

        public static IEnumerator Check(Action<bool> complete) => Find(release => complete(release != null));

        public static IEnumerator Find(Action<Release> complete)
        {
            long installedVersion = InstalledVersion();
            if (installedVersion <= 0)
            {
                complete(null);
                yield break;
            }

            using var request = ArrivalServer.ClientUpdateRequest();
            request.timeout = 4;
            yield return request.SendWebRequest();
            Release release = request.result == UnityWebRequest.Result.Success && request.responseCode == 200
                ? ParseRelease(request.downloadHandler.text) : null;
            complete(release != null && release.versionCode > installedVersion ? release : null);
        }

        private static long InstalledVersion()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var manager = activity.Call<AndroidJavaObject>("getPackageManager");
                using var package = manager.Call<AndroidJavaObject>("getPackageInfo", activity.Call<string>("getPackageName"), 0);
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                return version.GetStatic<int>("SDK_INT") >= 28 ? package.Call<long>("getLongVersionCode") : package.Get<int>("versionCode");
            }
            catch (AndroidJavaException) { return 0; }
        }

        private static Release ParseRelease(string json)
        {
            if (json.Length > 1024)
                return null;
            try { return JsonUtility.FromJson<Release>(json); }
            catch (ArgumentException) { return null; }
        }

        public static bool CanSaveDownload()
        {
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            return version.GetStatic<int>("SDK_INT") >= 29;
        }

        public static IEnumerator Download(Release release, Action<float> progress, Action<bool> complete)
        {
            string path = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N") + ".apk");
            try
            {
                using var request = ArrivalServer.ClientUpdateRequest("/" + release.sha256.ToLowerInvariant());
                request.downloadHandler.Dispose();
                request.downloadHandler = new DownloadHandlerFile(path) { removeFileOnAbort = true };
                request.timeout = 180;
                UnityWebRequestAsyncOperation operation = request.SendWebRequest();
                while (!operation.isDone)
                {
                    if (request.downloadedBytes > (ulong)release.size)
                    {
                        request.Abort();
                        complete(false);
                        yield break;
                    }
                    progress((float)request.downloadedBytes / release.size);
                    yield return null;
                }
                if (request.result != UnityWebRequest.Result.Success)
                {
                    complete(false);
                    yield break;
                }

                progress(1f);
                Task<bool> verified = Task.Run(() => VerifyAndExport(path, release));
                while (!verified.IsCompleted)
                    yield return null;
                complete(verified.Status == TaskStatus.RanToCompletion && verified.Result);
            }
            finally
            {
                try { File.Delete(path); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private static bool VerifyAndExport(string path, Release release)
        {
            using (var file = File.OpenRead(path))
            {
                if (file.Length != release.size)
                    return false;
                using var sha256 = SHA256.Create();
                string hash = BitConverter.ToString(sha256.ComputeHash(file)).Replace("-", "");
                if (!string.Equals(release.sha256, hash, StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            AndroidJNI.AttachCurrentThread();
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var manager = activity.Call<AndroidJavaObject>("getPackageManager");
                string packageName = activity.Call<string>("getPackageName");
                const int getSignatures = 64;
                using var installed = manager.Call<AndroidJavaObject>("getPackageInfo", packageName, getSignatures);
                using var candidate = manager.Call<AndroidJavaObject>("getPackageArchiveInfo", path, getSignatures);
                if (candidate == null || candidate.Get<string>("packageName") != packageName ||
                    candidate.Call<long>("getLongVersionCode") != release.versionCode || !SameSigner(installed, candidate))
                    return false;

                using var resolver = activity.Call<AndroidJavaObject>("getContentResolver");
                using var downloads = new AndroidJavaClass("android.provider.MediaStore$Downloads");
                using var collection = downloads.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
                using var values = new AndroidJavaObject("android.content.ContentValues");
                string versionName = candidate.Get<string>("versionName");
                string downloadVersion = versionName?.Length == 5 && versionName[0] is >= '0' and <= '9' && versionName[1] == ','
                    && versionName.Skip(2).All(character => character is >= '0' and <= '9')
                    ? versionName : release.versionCode.ToString();
                values.Call("put", "_display_name", $"EternalGalaxy-Alpha-{downloadVersion}.apk");
                values.Call("put", "mime_type", "application/vnd.android.package-archive");
                using var pending = new AndroidJavaObject("java.lang.Integer", 1);
                values.Call("put", "is_pending", pending);
                using var uri = resolver.Call<AndroidJavaObject>("insert", collection, values);
                if (uri == null)
                    return false;

                bool saved = false;
                try
                {
                    using var output = resolver.Call<AndroidJavaObject>("openOutputStream", uri);
                    if (output == null)
                        return false;
                    try
                    {
                        using var input = File.OpenRead(path);
                        var buffer = new byte[64 * 1024];
                        for (int count; (count = input.Read(buffer, 0, buffer.Length)) > 0;)
                            output.Call("write", buffer, 0, count);
                    }
                    finally { output.Call("close"); }

                    using var complete = new AndroidJavaObject("java.lang.Integer", 0);
                    values.Call("clear");
                    values.Call("put", "is_pending", complete);
                    saved = resolver.Call<int>("update", uri, values, (string)null, (string[])null) == 1;
                    return saved;
                }
                finally
                {
                    if (!saved)
                        resolver.Call<int>("delete", uri, (string)null, (string[])null);
                }
            }
            catch (AndroidJavaException) { return false; }
            finally { AndroidJNI.DetachCurrentThread(); }
        }

        private static bool SameSigner(AndroidJavaObject installed, AndroidJavaObject candidate)
        {
            AndroidJavaObject[] current = installed.Get<AndroidJavaObject[]>("signatures");
            AndroidJavaObject[] update = candidate.Get<AndroidJavaObject[]>("signatures");
            try
            {
                return current?.Length == 1 && update?.Length == 1 &&
                    current[0].Call<byte[]>("toByteArray").SequenceEqual(update[0].Call<byte[]>("toByteArray"));
            }
            finally
            {
                if (current != null) foreach (var signature in current) signature.Dispose();
                if (update != null) foreach (var signature in update) signature.Dispose();
            }
        }

        public static bool OpenDownloads()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW_DOWNLOADS");
                activity.Call("startActivity", intent);
                return true;
            }
            catch (AndroidJavaException) { return false; }
        }
    }
}
#endif
