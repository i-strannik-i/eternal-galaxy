#if UNITY_ANDROID && DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace EternalGalaxy
{
    internal static class ArrivalClientUpdate
    {
        private const long MaxApkBytes = 300 * 1024 * 1024;
        private const string Bridge = "com.eternalgalaxy.updates.UpdateFile";

        [Serializable]
        private sealed class Release
        {
            public int versionCode;
            public string sha256;
            public long size;
        }

        public static IEnumerator Check(Action<string> status, Action done, Action ready, Action failed)
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var installer = new AndroidJavaClass(Bridge);
            using var manifest = ArrivalServer.ClientUpdateRequest("");
            manifest.timeout = 4;
            yield return manifest.SendWebRequest();
            if (manifest.result != UnityWebRequest.Result.Success || manifest.responseCode == 204)
            {
                done();
                yield break;
            }

            Release release = Parse(manifest.downloadHandler.text);
            if (release == null || release.versionCode <= installer.CallStatic<long>("installedVersion", activity))
            {
                done();
                yield break;
            }

            string path = installer.CallStatic<string>("path", activity);
            string temporary = path + ".part";
            if (!Remove(temporary) || !Remove(path))
            {
                failed();
                yield break;
            }

            using var download = ArrivalServer.ClientUpdateRequest("/" + release.sha256);
            download.downloadHandler.Dispose();
            download.downloadHandler = new DownloadHandlerFile(temporary) { removeFileOnAbort = true };
            download.timeout = 180;
            UnityWebRequestAsyncOperation operation = download.SendWebRequest();
            while (!operation.isDone)
            {
                if (download.downloadedBytes > (ulong)release.size)
                {
                    download.Abort();
                    failed();
                    yield break;
                }
                int percent = (int)(Math.Min(download.downloadedBytes, (ulong)release.size) * 100 / (ulong)release.size);
                status($"Скачиваем обновление · {percent}%");
                yield return null;
            }
            if (download.result != UnityWebRequest.Result.Success)
            {
                Remove(temporary);
                failed();
                yield break;
            }

            status("Проверяем обновление…");
            Task<bool> validation = Task.Run(() => VerifyAndMove(temporary, path, release));
            while (!validation.IsCompleted)
                yield return null;
            bool matches = false;
            if (validation.Status == TaskStatus.RanToCompletion && validation.Result)
            {
                try { matches = installer.CallStatic<bool>("matches", activity, (long)release.versionCode); }
                catch (AndroidJavaException) { }
            }
            if (!matches)
            {
                Remove(temporary);
                Remove(path);
                failed();
                yield break;
            }
            ready();
        }

        public static bool Install()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var installer = new AndroidJavaClass(Bridge);
                installer.CallStatic("install", activity);
                return true;
            }
            catch (AndroidJavaException) { return false; }
        }

        private static Release Parse(string json)
        {
            if (json.Length > 1024)
                return null;
            try
            {
                Release release = JsonUtility.FromJson<Release>(json);
                if (release == null || release.versionCode < 1 || release.size < 1 || release.size > MaxApkBytes ||
                    release.sha256 == null || release.sha256.Length != 64)
                    return null;
                foreach (char character in release.sha256)
                    if (!Uri.IsHexDigit(character))
                        return null;
                release.sha256 = release.sha256.ToLowerInvariant();
                return release;
            }
            catch (ArgumentException) { return null; }
        }

        private static bool VerifyAndMove(string temporary, string target, Release release)
        {
            try
            {
                using (var file = File.OpenRead(temporary))
                {
                    if (file.Length != release.size)
                        return false;
                    using var sha256 = SHA256.Create();
                    string hash = BitConverter.ToString(sha256.ComputeHash(file)).Replace("-", "");
                    if (!string.Equals(hash, release.sha256, StringComparison.OrdinalIgnoreCase))
                        return false;
                }
                File.Move(temporary, target);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        private static bool Remove(string path)
        {
            try { File.Delete(path); return true; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }
}
#endif
