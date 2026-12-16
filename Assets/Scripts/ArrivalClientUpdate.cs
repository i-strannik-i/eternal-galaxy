#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
using System;
using System.Collections;
using UnityEngine;

namespace EternalGalaxy
{
    internal static class ArrivalClientUpdate
    {
        private const string SkippedVersion = "alpha-skipped-update";
        private const string ReleasesUrl = "https://github.com/i-strannik-i/eternal-galaxy/releases";

        [Serializable]
        private sealed class Release
        {
            public int versionCode;
        }

        public static IEnumerator Check(Action<int> complete)
        {
            long installedVersion = InstalledVersion();
            if (installedVersion <= 0)
            {
                complete(0);
                yield break;
            }

            using var request = ArrivalServer.ClientUpdateRequest();
            request.Timeout = 4;
            yield return request.Send();

            Release release = null;
            if (request.Success && request.ResponseCode == 200 && request.Text?.Length <= 1024)
            {
                try { release = JsonUtility.FromJson<Release>(request.Text); }
                catch (ArgumentException) { }
            }

            int version = release?.versionCode ?? 0;
            complete(version > installedVersion && version != PlayerPrefs.GetInt(SkippedVersion, 0) ? version : 0);
        }

        public static void OpenReleases() => Application.OpenURL(ReleasesUrl);

        public static void Skip(int version)
        {
            PlayerPrefs.SetInt(SkippedVersion, version);
            PlayerPrefs.Save();
        }

        private static long InstalledVersion()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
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
#else
            return 0;
#endif
        }
    }
}
#endif
