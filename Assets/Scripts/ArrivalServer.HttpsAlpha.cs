#if ETERNAL_GALAXY_HTTPS_ALPHA
using System;
using System.Collections;
using UnityEngine;

namespace EternalGalaxy
{
    internal static partial class ArrivalServer
    {
        private const string HttpsServerPreference = "alpha-https-server";
        internal static string HttpsServerAddress => PlayerPrefs.GetString(HttpsServerPreference, "");

        internal static bool TryParseHttpsServer(string input, out string endpoint)
        {
            endpoint = null;
            string address = input?.Trim();
            if (string.IsNullOrEmpty(address) || address.Length > 253 || address.Contains("\\")
                || !Uri.TryCreate(address, UriKind.Absolute, out Uri uri) || uri.Scheme != Uri.UriSchemeHttps
                || uri.IsLoopback || uri.HostNameType != UriHostNameType.Dns || !uri.IdnHost.Contains(".")
                || uri.UserInfo.Length != 0 || uri.AbsolutePath != "/" || uri.Query.Length != 0 || uri.Fragment.Length != 0)
                return false;
            endpoint = uri.GetLeftPart(UriPartial.Authority);
            return true;
        }

        internal static IEnumerator ConnectHttpsServer(string input, Action<string> complete)
        {
            if (!TryParseHttpsServer(input, out string address))
            {
                complete("Введите HTTPS-адрес сервера, например https://game.example.org.");
                yield break;
            }

            using var request = new ArrivalRequest(address + "/health", "GET", null, null, null, 8);
            yield return request.Send();
            if (!request.Success)
            {
                complete("Сервер недоступен. Проверьте адрес и состояние туннеля.");
                yield break;
            }

            Health health = null;
            try { health = JsonUtility.FromJson<Health>(request.Text); }
            catch (ArgumentException) { }
            if (health?.status != "ok" || health.authStage != "alpha" || health.authMode != "nickname")
            {
                complete("По этому адресу нет сервера Eternal Galaxy Alpha.");
                yield break;
            }

            if (HttpsServerAddress != address || endpoint != address)
            {
                PlayerPrefs.SetString(HttpsServerPreference, address);
                PlayerPrefs.Save();
                endpoint = address;
                serverIdentity = address;
                token = null;
                Nickname = null;
            }
            complete(null);
        }
    }
}
#endif
