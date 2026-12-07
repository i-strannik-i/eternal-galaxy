using System;
using System.Collections;
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
#endif
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace EternalGalaxy
{
    internal static class ArrivalServer
    {
        private static string endpoint;
        private static string serverIdentity;
        private static string token;
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
        private static string localCertificateHash;
        private const string LanCodePreference = "alpha-lan-server-code";
        private const string LanIdentityPreference = "alpha-lan-server-identity";
        public static string LanCode => PlayerPrefs.GetString(LanCodePreference, "");
        public static string LanIdentity => PlayerPrefs.GetString(LanIdentityPreference,
            TryParseLanCode(LanCode, out _, out string pin) ? pin : "");
        internal static UnityWebRequest ClientUpdateRequest(string suffix = "") => Request("GET", "/client/update" + suffix, null);
#endif
        public static string Nickname { get; private set; }
        public static string LastNickname => Configured ? PlayerPrefs.GetString(NicknamePreference, "") : "";
        private static string NicknamePreference => "alpha-nickname-" + AlphaDevice.StorageId(serverIdentity);
        public static bool SignedIn => !string.IsNullOrEmpty(token);

        public static bool Configured
        {
            get
            {
                if (endpoint == null)
                {
                    string configured = Resources.Load<TextAsset>("Arrival/ServerEndpoint")?.text.Trim();
                    endpoint = Uri.TryCreate(configured, UriKind.Absolute, out Uri uri) &&
                        IsAllowedEndpoint(uri) && uri.UserInfo.Length == 0 &&
                        uri.Query.Length == 0 && uri.Fragment.Length == 0 ? uri.AbsoluteUri.TrimEnd('/') : "";
                    serverIdentity = endpoint;
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
                    if (endpoint.Length > 0 && IsLocalAndroidHost(uri))
                        localCertificateHash = Resources.Load<TextAsset>("Arrival/LocalServerCertificateSha256")?.text.Trim();
                    if (TryParseLanCode(LanCode, out string lanEndpoint, out string lanHash))
                    {
                        endpoint = lanEndpoint;
                        serverIdentity = "lan:" + LanIdentity;
                        localCertificateHash = lanHash;
                    }
#endif
                }
                return endpoint.Length > 0;
            }
        }

        private static bool IsAllowedEndpoint(Uri uri)
        {
#if UNITY_EDITOR
            if (uri.IsLoopback && uri.Scheme == Uri.UriSchemeHttp)
                return true;
#endif
            return uri.Scheme == Uri.UriSchemeHttps;
        }

        [Serializable]
        private sealed class Login
        {
            public string state;
            public string pollSecret;
            public string authorizationUrl;
        }

        [Serializable]
        private sealed class Session
        {
            public string token;
            public string nickname;
        }

        [Serializable]
        internal sealed class Character
        {
            public string id;
            public string name;
            public bool female;
            public int complexion;
            public int uniform;
            public int background;
            public string spawnPoint;
        }

        [Serializable]
        private sealed class Roster
        {
            public Character[] characters;
        }

        [Serializable]
        internal sealed class EdenState
        {
            public long revision;
            public long credits;
            public bool permit;
            public int ore;
            public int alloy;
            public int remainingQuota;
            public int quarry;
            public int oreStock;
            public int alloyStock;
            public int buyOre;
            public int sellOre;
            public int buyAlloy;
            public int sellAlloy;
            public int permitFee;
            public int refineryFee;
            public int salesLevy;
        }

        [Serializable]
        private sealed class EdenReply
        {
            public EdenState state;
            public string error;
        }

        [Serializable]
        internal sealed class EdenOrder
        {
            public string site;
            public string action;
            public long revision;
            public int price;
        }

        [Serializable]
        private sealed class ErrorReply
        {
            public string error;
        }

        [Serializable]
        private sealed class Health
        {
            public string authMode;
        }

        [Serializable]
        private sealed class AlphaRegistration
        {
            public string nickname;
            public string deviceKey;
        }

        public static IEnumerator EntryMode(Action<string> complete, Action<string> failure, int timeout = 15)
        {
            using var request = Request("GET", "/health", null);
            request.timeout = timeout;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                failure("Сервер входа недоступен.");
                yield break;
            }
            string mode = null;
            try { mode = JsonUtility.FromJson<Health>(request.downloadHandler.text)?.authMode; }
            catch (ArgumentException) { }
            if (mode == "nickname" || mode == "yandex")
                complete(mode);
            else
                failure("Сервер вернул неизвестный способ входа.");
        }

        public static IEnumerator RegisterByNickname(string nickname, Action success, Action<string> failure)
        {
            string deviceKey;
            try
            {
                deviceKey = AlphaDevice.Key(serverIdentity);
            }
            catch (Exception error) when (error is System.IO.IOException || error is UnauthorizedAccessException
                || error is AndroidJavaException)
            {
                failure("Не удалось сохранить ключ устройства.");
                yield break;
            }
            string payload = JsonUtility.ToJson(new AlphaRegistration { nickname = nickname, deviceKey = deviceKey });
            using var request = Request("POST", "/auth/alpha/register", payload);
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                failure(Explain(request));
                yield break;
            }
            var session = JsonUtility.FromJson<Session>(request.downloadHandler.text);
            if (string.IsNullOrEmpty(session?.token) || string.IsNullOrEmpty(session.nickname))
            {
                failure("Сервер не выдал игровую сессию.");
                yield break;
            }
            token = session.token;
            Nickname = session.nickname;
            PlayerPrefs.SetString(NicknamePreference, Nickname);
            PlayerPrefs.Save();
            success();
        }

        public static IEnumerator SignIn(Action success, Action<string> status)
        {
            status("Подключаемся к серверу…");
            using var start = Request("POST", "/auth/yandex/start", "{}");
            yield return start.SendWebRequest();
            if (start.result != UnityWebRequest.Result.Success)
            {
                status(start.responseCode == 503 ? "Яндекс ID ещё не настроен на сервере." : "Сервер входа недоступен.");
                yield break;
            }

            var login = JsonUtility.FromJson<Login>(start.downloadHandler.text);
            if (login == null || string.IsNullOrEmpty(login.state) || string.IsNullOrEmpty(login.pollSecret) ||
                !Uri.TryCreate(login.authorizationUrl, UriKind.Absolute, out Uri url) ||
                url.Scheme != Uri.UriSchemeHttps || url.Host != "oauth.yandex.ru")
            {
                status("Сервер вернул неверный адрес входа.");
                yield break;
            }
            Application.OpenURL(url.AbsoluteUri);
            status("Завершите вход в браузере и вернитесь в игру.");
            string payload = JsonUtility.ToJson(login);
            var until = DateTime.UtcNow.AddMinutes(5);
            while (DateTime.UtcNow < until)
            {
                yield return new WaitForSecondsRealtime(2f);
                using var finish = Request("POST", "/auth/yandex/finish", payload);
                yield return finish.SendWebRequest();
                if (finish.responseCode == 202)
                    continue;
                if (finish.result != UnityWebRequest.Result.Success)
                {
                    status("Вход не завершён. Попробуйте ещё раз.");
                    yield break;
                }
                token = JsonUtility.FromJson<Session>(finish.downloadHandler.text)?.token;
                Nickname = null;
                if (SignedIn)
                    success();
                else
                    status("Сервер не выдал игровую сессию.");
                yield break;
            }
            status("Время для входа истекло.");
        }

        public static IEnumerator List(Action<Character[]> complete, Action<string> failure)
        {
            using var request = Request("GET", "/characters", null);
            yield return request.SendWebRequest();
            if (request.result == UnityWebRequest.Result.Success)
                complete(JsonUtility.FromJson<Roster>(request.downloadHandler.text)?.characters ?? Array.Empty<Character>());
            else
                failure(Explain(request));
        }

        public static IEnumerator Save(Character draft, Action<Character> complete, Action<string> failure)
        {
            using var request = Request("POST", "/characters", JsonUtility.ToJson(draft));
            yield return request.SendWebRequest();
            if (request.result == UnityWebRequest.Result.Success)
                complete(JsonUtility.FromJson<Character>(request.downloadHandler.text));
            else
                failure(Explain(request));
        }

        public static IEnumerator Eden(string characterId, EdenOrder order, Action<EdenState, string> complete)
        {
            string path = "/characters/" + characterId + "/new-eden";
            using var request = Request(order == null ? "GET" : "POST", path,
                order == null ? null : JsonUtility.ToJson(order));
            yield return request.SendWebRequest();
            string text = request.downloadHandler.text;
            EdenReply reply = !string.IsNullOrWhiteSpace(text) && text.TrimStart().StartsWith("{", StringComparison.Ordinal)
                ? JsonUtility.FromJson<EdenReply>(text) : null;
            if (reply?.state != null)
                complete(reply.state, reply.error);
            else
                complete(null, Explain(request));
        }

        [Serializable] internal sealed class ChatMessage
        {
            public long id;
            public string channel;
            public string author;
            public string text;
        }

        [Serializable] internal sealed class ChatFeed
        {
            public string stream;
            public ChatMessage[] messages;
        }

        [Serializable] internal sealed class ChatDraft
        {
            public string channel;
            public string text;
            public string clientId;
        }

        internal static IEnumerator ReadChat(string character, string stream, long after, Action<ChatFeed> complete)
        {
            using var request = Request("GET", $"/characters/{character}/chat?after={after}" +
                (Guid.TryParse(stream, out Guid cursor) ? "&stream=" + cursor.ToString("D") : ""), null);
            request.timeout = 5;
            yield return request.SendWebRequest();
            ChatFeed feed = null;
            if (request.result == UnityWebRequest.Result.Success)
                try { feed = JsonUtility.FromJson<ChatFeed>(request.downloadHandler.text); }
                catch (ArgumentException) { }
            complete(feed);
        }

        internal static IEnumerator SendChat(string character, ChatDraft draft, Action<string> complete)
        {
            using var request = Request("POST", $"/characters/{character}/chat", JsonUtility.ToJson(draft));
            request.timeout = 6;
            yield return request.SendWebRequest();
            complete(request.result == UnityWebRequest.Result.Success ? null : request.responseCode switch
            {
                429 => "Подождите перед отправкой.",
                401 => "Войдите на сервер снова.",
                400 => "Проверьте текст сообщения.",
                _ => "Сообщение не отправлено. Повторите попытку."
            });
        }

        private static string Explain(UnityWebRequest request)
        {
            if (request.responseCode == 401)
            {
                token = null;
                return "Сессия истекла. Вернитесь на главный экран.";
            }
            string text = request.downloadHandler.text;
            string error = !string.IsNullOrWhiteSpace(text) && text.TrimStart().StartsWith("{", StringComparison.Ordinal)
                ? JsonUtility.FromJson<ErrorReply>(text)?.error : null;
            return error switch
            {
                "reserved-name" => "Это имя закреплено за другим аккаунтом.",
                "name-taken" => "Это имя уже занято.",
                "nickname-in-use" => "Этот ник уже зарегистрирован на другом устройстве.",
                "invalid-name" => "Используйте одно или два слова и цифры в конце.",
                _ => "Запрос не выполнен. Попробуйте ещё раз."
            };
        }

        private static UnityWebRequest Request(string method, string path, string json)
        {
            var request = new UnityWebRequest(endpoint + path, method)
            {
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = 15,
                redirectLimit = 0
            };
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (!string.IsNullOrEmpty(localCertificateHash))
                request.certificateHandler = new LocalCertificate(localCertificateHash);
#endif
            if (json != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.SetRequestHeader("Content-Type", "application/json");
            }
            if (SignedIn)
                request.SetRequestHeader("Authorization", "Bearer " + token);
            return request;
        }

#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
        [Serializable] private sealed class PairStart { public string commitment; }
        [Serializable] private sealed class PairChallenge { public string id; public string serverNonce; }
        [Serializable] private sealed class PairFinish { public string id; public string clientNonce; }

        public static IEnumerator PairWithServer(string server, Action<string, string> complete)
        {
            if (!TryParseLanCode(server, out string address, out string hash))
            {
                complete(null, "Адрес найденного сервера недействителен.");
                yield break;
            }
            var clientNonce = new byte[LanPairingCode.NonceLength];
            using (var random = RandomNumberGenerator.Create())
                random.GetBytes(clientNonce);

            var startBody = new PairStart { commitment = Convert.ToBase64String(LanPairingCode.Hash(clientNonce)) };
            using var start = PairRequest(address, hash, "/start", JsonUtility.ToJson(startBody));
            yield return start.SendWebRequest();
            if (start.result != UnityWebRequest.Result.Success || start.downloadHandler.data.Length > 512)
            {
                complete(null, LanFailure(start, address, true));
                yield break;
            }
            PairChallenge challenge = null;
            try { challenge = JsonUtility.FromJson<PairChallenge>(start.downloadHandler.text); }
            catch (ArgumentException) { }
            var serverNonce = new byte[LanPairingCode.NonceLength];
            if (challenge?.id == null || !Guid.TryParseExact(challenge.id, "N", out _) ||
                challenge.serverNonce == null || !Convert.TryFromBase64String(challenge.serverNonce, serverNonce, out int size) ||
                size != serverNonce.Length)
            {
                complete(null, "Сервер прислал неверный ответ подключения.");
                yield break;
            }
            var finishBody = new PairFinish { id = challenge.id, clientNonce = Convert.ToBase64String(clientNonce) };
            using var finish = PairRequest(address, hash, "/finish", JsonUtility.ToJson(finishBody));
            yield return finish.SendWebRequest();
            if (finish.result == UnityWebRequest.Result.Success && finish.responseCode == 204)
                complete(LanPairingCode.Calculate(clientNonce, serverNonce, Convert.FromBase64String(hash)), null);
            else
                complete(null, LanFailure(finish, address, true));
        }

        public static IEnumerator VerifyTrustedLanServer(string server, Action<bool, string> complete)
        {
            if (!TryParseLanCode(server, out string address, out string hash))
            {
                complete(false, "Недействительный адрес сервера.");
                yield break;
            }
            using var request = UnityWebRequest.Get(address + "/health");
            request.certificateHandler = new LocalCertificate(hash);
            request.redirectLimit = 0;
            request.timeout = 3;
            yield return request.SendWebRequest();
            bool reachable = request.result == UnityWebRequest.Result.Success && request.responseCode == 200;
            complete(reachable, reachable ? null : LanFailure(request, address, false));
        }

        private static string LanFailure(UnityWebRequest request, string address, bool pairing)
        {
            string authority = new Uri(address).Authority;
            if (request.certificateHandler is LocalCertificate certificate && certificate.Failure != null)
                return authority + " · " + certificate.Failure;
            if (pairing && request.responseCode == 404)
                return "Обновите сервер на ПК и запросите код снова.";
            if (request.responseCode == 429)
                return "Подождите минуту и запросите код снова.";
            if (request.error?.IndexOf("SSL", StringComparison.OrdinalIgnoreCase) >= 0 ||
                request.error?.IndexOf("certificate", StringComparison.OrdinalIgnoreCase) >= 0)
                return authority + " · Android не завершил защищённое соединение.";
            if (request.result == UnityWebRequest.Result.ConnectionError)
                return "Нет связи с " + authority + ". Проверьте Wi-Fi.";
            return "Сервер отклонил запрос. Запросите новый код.";
        }

        private static UnityWebRequest PairRequest(string address, string hash, string suffix, string body)
        {
            var request = new UnityWebRequest(address + "/client/pair" + suffix, "POST")
            {
                downloadHandler = new DownloadHandlerBuffer(),
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)),
                certificateHandler = new LocalCertificate(hash),
                timeout = 5,
                redirectLimit = 0
            };
            request.SetRequestHeader("Content-Type", "application/json");
            return request;
        }

        public static bool UseLanCode(string code, string trustedIdentity = null)
        {
            code = code.Trim();
            if (!TryParseLanCode(code, out _, out string fingerprint))
                return false;
            if (trustedIdentity == null && TryParseLanCode(LanCode, out _, out string previousFingerprint) &&
                fingerprint == previousFingerprint)
                trustedIdentity = LanIdentity;
            trustedIdentity ??= fingerprint;
            if (string.Equals(code, LanCode, StringComparison.Ordinal) &&
                string.Equals(trustedIdentity, LanIdentity, StringComparison.Ordinal))
                return true;

            PlayerPrefs.SetString(LanCodePreference, code);
            PlayerPrefs.SetString(LanIdentityPreference, trustedIdentity);
            PlayerPrefs.Save();
            endpoint = null;
            localCertificateHash = null;
            token = null;
            Nickname = null;
            return true;
        }

        internal static bool TryParseLanCode(string code, out string address, out string hash)
        {
            address = null;
            hash = null;
            int divider = code?.IndexOf('#') ?? -1;
            if (divider <= 0 || !Uri.TryCreate("https://" + code.Substring(0, divider), UriKind.Absolute, out Uri uri) ||
                uri.HostNameType != UriHostNameType.IPv4 || !IsLocalAndroidHost(uri) || uri.IsLoopback ||
                uri.UserInfo.Length != 0 || uri.AbsolutePath != "/" || uri.Query.Length != 0 || uri.Fragment.Length != 0)
                return false;

            string fingerprint = code.Substring(divider + 1);
            if (fingerprint.Length != 44)
                return false;

            var bytes = new byte[32];
            if (!Convert.TryFromBase64String(fingerprint, bytes, out int size) || size != bytes.Length)
                return false;

            address = uri.GetLeftPart(UriPartial.Authority);
            hash = Convert.ToBase64String(bytes);
            return true;
        }

        private static bool IsLocalAndroidHost(Uri uri)
        {
            if (uri.IsLoopback)
                return true;
            if (uri.HostNameType != UriHostNameType.IPv4 || !IPAddress.TryParse(uri.Host, out IPAddress address))
                return false;

            byte[] octets = address.GetAddressBytes();
            return octets[0] == 10 || (octets[0] == 172 && octets[1] >= 16 && octets[1] <= 31) ||
                (octets[0] == 192 && octets[1] == 168);
        }

        private sealed class LocalCertificate : CertificateHandler
        {
            private readonly string expectedHash;
            public string Failure { get; private set; }

            public LocalCertificate(string expectedHash) => this.expectedHash = expectedHash;

            protected override bool ValidateCertificate(byte[] certificateData)
            {
                try
                {
                    using var certificate = new X509Certificate2(certificateData);
                    using var sha256 = SHA256.Create();
                    string actualHash = Convert.ToBase64String(sha256.ComputeHash(certificate.RawData));
                    DateTime now = DateTime.UtcNow;
                    Failure = null;
                    if (!string.Equals(actualHash, expectedHash, StringComparison.Ordinal))
                        Failure = "Отпечаток сертификата изменился.";
                    else if (now < certificate.NotBefore.ToUniversalTime() || now > certificate.NotAfter.ToUniversalTime())
                        Failure = "Дата телефона вне срока действия сертификата.";
                    return Failure == null;
                }
                catch (CryptographicException)
                {
                    Failure = "Android не смог прочитать сертификат.";
                    return false;
                }
            }
        }
#endif
    }
}
