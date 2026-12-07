#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace EternalGalaxy
{
    internal static class ArrivalClientUpdate
    {
        [Serializable]
        private sealed class Release
        {
            public int versionCode;
        }

        public static IEnumerator Check(Action<bool> complete)
        {
            const string prefix = "0.1.0-alpha.";
            if (!Application.version.StartsWith(prefix, StringComparison.Ordinal) ||
                !int.TryParse(Application.version.Substring(prefix.Length), out int installedVersion))
            {
                complete(false);
                yield break;
            }

            using var request = ArrivalServer.ClientUpdateRequest();
            request.timeout = 4;
            yield return request.SendWebRequest();
            complete(request.result == UnityWebRequest.Result.Success && request.responseCode == 200 &&
                ParseVersion(request.downloadHandler.text) > installedVersion);
        }

        private static int ParseVersion(string json)
        {
            if (json.Length > 1024)
                return 0;
            try { return JsonUtility.FromJson<Release>(json)?.versionCode ?? 0; }
            catch (ArgumentException) { return 0; }
        }
    }
}
#endif
