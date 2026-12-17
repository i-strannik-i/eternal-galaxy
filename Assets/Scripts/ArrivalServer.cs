using System;
using System.Collections;
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
using System.Net;
using System.Security.Cryptography;
#endif
using UnityEngine;

namespace EternalGalaxy
{
    internal static partial class ArrivalServer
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
        internal static ArrivalRequest ClientUpdateRequest() => Request("GET", "/client/update", null);
#endif
        public static string Nickname { get; private set; }
        public static string LastNickname => Configured ? PlayerPrefs.GetString(NicknamePreference, "") : "";
        private static string NicknamePreference => "alpha-nickname-" + AlphaDevice.StorageId(serverIdentity);
        public static bool OfflineMode { get; set; }
        public static bool SignedIn => !OfflineMode && !string.IsNullOrEmpty(token);

        public static bool Configured
        {
            get
            {
                if (OfflineMode)
                    return false;
                if (endpoint == null)
                {
#if ETERNAL_GALAXY_HTTPS_ALPHA
                    endpoint = TryParseHttpsServer(HttpsServerAddress, out string address) ? address : "";
#else
                    string configured = Resources.Load<TextAsset>("Arrival/ServerEndpoint")?.text.Trim();
                    endpoint = Uri.TryCreate(configured, UriKind.Absolute, out Uri uri) &&
                        IsAllowedEndpoint(uri) && uri.UserInfo.Length == 0 &&
                        uri.Query.Length == 0 && uri.Fragment.Length == 0 ? uri.AbsoluteUri.TrimEnd('/') : "";
#endif
                    serverIdentity = endpoint;
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR && !ETERNAL_GALAXY_HTTPS_ALPHA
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
            public long treasury;
            public long workshopJobsCompleted;
            public long workshopOreConsumed;
            public int workshopWorkersAssigned;
            public bool workshopWorkstationOperational;
            public string workshopTask;
            public bool workshopShiftActive;
            public string workshopEmployeeNpcId;
            public string workshopEmployeeName;
            public string workshopEmployeeProfession;
            public int workshopEmployeeSkillLevel;
            public bool workshopEmployeeActive;
            public bool workshopOperational;
            public string workshopLeadNpcId;
            public string workshopLeadName;
            public string workshopTaskStatus;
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
#if ETERNAL_GALAXY_HTTPS_ALPHA
            public string status, authStage;
#endif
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
            request.Timeout = timeout;
            yield return request.Send();
            if (!request.Success)
            {
                failure("Сервер входа недоступен.");
                yield break;
            }
            string mode = null;
            try { mode = JsonUtility.FromJson<Health>(request.Text)?.authMode; }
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
            yield return request.Send();
            if (!request.Success)
            {
                failure(Explain(request));
                yield break;
            }
            var session = JsonUtility.FromJson<Session>(request.Text);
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
            yield return start.Send();
            if (!start.Success)
            {
                status(start.ResponseCode == 503 ? "Яндекс ID ещё не настроен на сервере." : "Сервер входа недоступен.");
                yield break;
            }

            var login = JsonUtility.FromJson<Login>(start.Text);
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
                yield return finish.Send();
                if (finish.ResponseCode == 202)
                    continue;
                if (!finish.Success)
                {
                    status("Вход не завершён. Попробуйте ещё раз.");
                    yield break;
                }
                token = JsonUtility.FromJson<Session>(finish.Text)?.token;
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
            yield return request.Send();
            if (request.Success)
                complete(JsonUtility.FromJson<Roster>(request.Text)?.characters ?? Array.Empty<Character>());
            else
                failure(Explain(request));
        }

        public static IEnumerator Save(Character draft, Action<Character> complete, Action<string> failure)
        {
            using var request = Request("POST", "/characters", JsonUtility.ToJson(draft));
            yield return request.Send();
            if (request.Success)
                complete(JsonUtility.FromJson<Character>(request.Text));
            else
                failure(Explain(request));
        }

        public static IEnumerator Eden(string characterId, EdenOrder order, Action<EdenState, string> complete)
        {
            string path = "/characters/" + characterId + "/new-eden";
            using var request = Request(order == null ? "GET" : "POST", path,
                order == null ? null : JsonUtility.ToJson(order));
            yield return request.Send();
            string text = request.Text;
            EdenReply reply = !string.IsNullOrWhiteSpace(text) && text.TrimStart().StartsWith("{", StringComparison.Ordinal)
                ? JsonUtility.FromJson<EdenReply>(text) : null;
            if (reply?.state != null)
                complete(reply.state, reply.error);
            else
                complete(null, Explain(request));
        }

        [Serializable] internal sealed class HeliosVector
        {
            public double x;
            public double y;
            public double z;
        }

        [Serializable] internal sealed class HeliosObject
        {
            public string id;
            public string name;
            public double radiusKm;
            public HeliosVector positionAu;
            public HeliosVector velocityAuPerYear;
        }

        [Serializable] internal sealed class HeliosBelt
        {
            public string id;
            public string name;
            public string parent;
            public double minimumSemiMajorAxisAu;
            public double maximumSemiMajorAxisAu;
            public double meanInclinationDegrees;
            public double meanEccentricity;
            public string[] librationCenters;
            public double[] resonanceGapsAu;
        }

        [Serializable] internal sealed class HeliosOrbitGuide
        {
            public string id;
            public string parentId;
            public HeliosVector[] pointsAu;
        }

        [Serializable] internal sealed class HeliosSnapshot
        {
            public HeliosObject[] massiveBodies;
            public HeliosObject[] stations;
            public HeliosObject[] tracers;
            public HeliosObject[] referenceFrames;
            public HeliosBelt[] belts;
            public double julianYearsFromEpoch;
        }

        [Serializable] internal sealed class HeliosReply
        {
            public HeliosSnapshot system;
            public HeliosOrbitGuide[] orbitGuides;
        }

        internal static IEnumerator ReadHelios(Action<HeliosSnapshot> complete) =>
            ReadHelios(false, reply => complete(reply?.system));

        internal static IEnumerator ReadHelios(bool geometry, Action<HeliosReply> complete)
        {
            if (!SignedIn)
            {
                complete(null);
                yield break;
            }
            using var request = Request("GET", geometry ? "/system/helios?geometry=true" : "/system/helios", null);
            request.Timeout = 10;
            yield return request.Send();
            complete(request.Success ? JsonUtility.FromJson<HeliosReply>(request.Text) : null);
        }

        [Serializable] internal sealed class HeliosTrafficShip
        {
            public string shipId, orderId, variantId;
            public bool ownedByViewer;
            public HeliosVector positionAu, forward;
        }

        [Serializable] internal sealed class HeliosTrafficFrame
        {
            public double julianYearsFromEpoch;
            public HeliosTrafficShip[] ships;
        }

        internal static IEnumerator ReadHeliosTraffic(Action<HeliosTrafficFrame> complete)
        {
            using var request = Request("GET", "/system/helios/traffic", null);
            request.Timeout = 5;
            yield return request.Send();
            HeliosTrafficFrame frame = null;
            if (request.Success && !string.IsNullOrWhiteSpace(request.Text))
                try { frame = JsonUtility.FromJson<HeliosTrafficFrame>(request.Text); }
                catch (ArgumentException) { }
            complete(frame);
        }

        private static HeliosReply offlineHelios;

        internal static HeliosReply OfflineHelios()
        {
            if (offlineHelios == null)
            {
                TextAsset epoch = Resources.Load<TextAsset>("World/HeliosOfflineEpoch");
                if (epoch != null)
                    offlineHelios = JsonUtility.FromJson<HeliosReply>(epoch.text);
            }
            return offlineHelios;
        }

        [Serializable] private sealed class KernReply
        {
            public KernServiceState state;
            public string error;
        }

        [Serializable] internal sealed class KernDispatch
        {
            public string requestId;
            public string destination;
            public bool cargo;
            public string itemId;
            public int quantity;
        }

        internal static IEnumerator ExchangeKern(string characterId, string operation, KernDispatch dispatch,
            Action<KernServiceState, string> complete)
        {
            string suffix = operation == null ? "" : "/" + operation;
            string payload = operation == null ? null : dispatch == null ? "{}" : JsonUtility.ToJson(dispatch);
            using var request = Request(operation == null ? "GET" : "POST", $"/characters/{characterId}/kern{suffix}", payload);
            request.Timeout = 8;
            yield return request.Send();
            KernReply reply = !string.IsNullOrEmpty(request.Text) &&
                request.Text.TrimStart().StartsWith("{", StringComparison.Ordinal)
                ? JsonUtility.FromJson<KernReply>(request.Text) : null;
            complete(reply?.state, request.Success ? null : reply?.error ?? Explain(request));
        }

        [Serializable] internal sealed class MeridianShip
        {
            public string id;
            public string displayName;
            public string locationId;
            public string locationKind;
            public string operationalStatus;
            public string stationPresence;
            public string cargoHoldId, productionOrderId;
        }

        [Serializable] internal sealed class MeridianOrder
        {
            public string id;
            public string status;
            public string berthId;
            public int queuePosition;
        }

        [Serializable] internal sealed class MeridianShipStatus
        {
            public MeridianShip ship;
            public MeridianOrder dockingOrder;
            public CargoNavigation navigationOrder;

            // JsonUtility can materialize a null nested object as an instance with empty fields.
            internal MeridianOrder ActiveOrder => string.IsNullOrEmpty(dockingOrder?.id) ? null : dockingOrder;
        }

        [Serializable] private sealed class MeridianOverview
        {
            public MeridianShipStatus[] ships;
            public CargoLogistics logistics;
            public CargoStock[] cargoStock;
        }

        [Serializable] private sealed class MeridianOverviewReply
        {
            public MeridianOverview overview;
        }

        [Serializable] private sealed class MeridianOrderReply
        {
            public MeridianOrder order;
            public string error;
        }

        [Serializable] private sealed class MeridianOrderRequest
        {
            public string requestId;
        }

        internal static IEnumerator ReadMeridianShips(string characterId, Action<MeridianShipStatus[]> complete)
        {
            using var request = Request("GET", $"/characters/{characterId}/meridian/overview", null);
            request.Timeout = 10;
            yield return request.Send();

            MeridianShipStatus[] ships = null;
            if (request.Success && !string.IsNullOrWhiteSpace(request.Text))
            {
                try
                {
                    ships = JsonUtility.FromJson<MeridianOverviewReply>(request.Text)?.overview?.ships;
                }
                catch (ArgumentException)
                {
                    // Treat malformed payloads like an unavailable snapshot; the observer
                    // must not mistake a parse failure for an empty fleet.
                }
            }
            complete(ships);
        }

        internal static IEnumerator SendMeridianOrder(string characterId, string shipId, string requestId,
            bool departure, Action<MeridianOrder, string, bool> complete)
        {
            string operation = departure ? "undocking" : "docking";
            if (!departure && string.IsNullOrWhiteSpace(requestId))
            {
                complete(null, "invalid-request-id", false);
                yield break;
            }

            string payload = departure ? "{}" : JsonUtility.ToJson(new MeridianOrderRequest { requestId = requestId });
            using var request = Request("POST", $"/characters/{characterId}/ships/{shipId}/{operation}", payload);
            request.Timeout = 10;
            yield return request.Send();

            MeridianOrderReply reply = null;
            if (!string.IsNullOrWhiteSpace(request.Text) &&
                request.Text.TrimStart().StartsWith("{", StringComparison.Ordinal))
            {
                try
                {
                    reply = JsonUtility.FromJson<MeridianOrderReply>(request.Text);
                }
                catch (ArgumentException)
                {
                    // A successful HTTP status with an unreadable body is ambiguous:
                    // retain the same RequestId and reconcile through the next overview.
                }
            }

            MeridianOrder order = reply?.order;
            if (string.IsNullOrEmpty(order?.id))
                order = null;
            bool uncertain = request.ConnectionFailed || request.ResponseCode >= 500 ||
                (request.Success && order == null);
            string error = request.Success
                ? order == null ? "invalid-server-response" : null
                : reply?.error ?? Explain(request);
            complete(order, error, uncertain);
        }

        [Serializable] internal sealed class ChatMessage
        {
            public long id;
            public string channel;
            public string author;
            public string text;
        }

        [Serializable] internal sealed class SystemPresence
        {
            public string systemId;
            public int players;
        }

        [Serializable] internal sealed class ChatFeed
        {
            public string stream;
            public ChatMessage[] messages;
            public SystemPresence presence;
        }

        [Serializable] internal sealed class ChatDraft
        {
            public string channel;
            public string text;
            public string clientId;
        }

        [Serializable]
        internal sealed class WorldInput
        {
            public string stream;
            public long sequence;
            public float x, z, yaw;
            public bool visible;
        }

        [Serializable]
        internal sealed class WorldAvatar
        {
            public string id, name;
            public bool female;
            public int complexion, uniform;
            public float x, z, yaw;
        }

        [Serializable]
        internal sealed class WorldShip
        {
            public string id, ownerId, locationId, locationKind, operationalStatus, stationPresence, pilotName;
            public float x, z;
        }

        [Serializable]
        internal sealed class WorldFrame
        {
            public string epoch, area;
            public long tick, sequence;
            public WorldAvatar self;
            public WorldAvatar[] players;
            public WorldShip[] ships;
        }

        internal static IEnumerator ExchangeWorld(string character, WorldInput input, Action<WorldFrame> complete)
        {
            using var request = Request("POST", $"/characters/{character}/world/arrival", JsonUtility.ToJson(input));
            request.Timeout = 3;
            yield return request.Send();
            if (request.ResponseCode == 401)
                token = null;
            WorldFrame frame = null;
            if (request.Success)
                try { frame = JsonUtility.FromJson<WorldFrame>(request.Text); }
                catch (ArgumentException) { }
            complete(frame);
        }

        internal static IEnumerator ReadChat(string character, string stream, long after, Action<ChatFeed> complete)
        {
            using var request = Request("GET", $"/characters/{character}/chat?after={after}" +
                (Guid.TryParse(stream, out Guid cursor) ? "&stream=" + cursor.ToString("D") : ""), null);
            request.Timeout = 5;
            yield return request.Send();
            ChatFeed feed = null;
            if (request.Success)
                try { feed = JsonUtility.FromJson<ChatFeed>(request.Text); }
                catch (ArgumentException) { }
            complete(feed);
        }

        internal static IEnumerator SendChat(string character, ChatDraft draft, Action<string> complete)
        {
            using var request = Request("POST", $"/characters/{character}/chat", JsonUtility.ToJson(draft));
            request.Timeout = 6;
            yield return request.Send();
            complete(request.Success ? null : request.ResponseCode switch
            {
                429 => "Подождите перед отправкой.",
                401 => "Войдите на сервер снова.",
                400 => "Проверьте текст сообщения.",
                _ => "Сообщение не отправлено. Повторите попытку."
            });
        }

        private static string Explain(ArrivalRequest request)
        {
            if (request.ResponseCode == 401)
            {
                token = null;
                return "Сессия истекла. Вернитесь на главный экран.";
            }
            string text = request.Text;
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

        private static ArrivalRequest Request(string method, string path, string json)
        {
            string pin = null;
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            pin = localCertificateHash;
#endif
            return new ArrivalRequest(endpoint + path, method, json, token, pin, 15);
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
            yield return start.Send();
            if (!start.Success || start.BodyBytes > 512)
            {
                complete(null, LanFailure(start, address, true));
                yield break;
            }
            PairChallenge challenge = null;
            try { challenge = JsonUtility.FromJson<PairChallenge>(start.Text); }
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
            yield return finish.Send();
            if (finish.Success && finish.ResponseCode == 204)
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
            using var request = new ArrivalRequest(address + "/health", "GET", null, null, hash, 5);
            yield return request.Send();
            bool reachable = request.Success && request.ResponseCode == 200;
            complete(reachable, reachable ? null : LanFailure(request, address, false));
        }

        private static string LanFailure(ArrivalRequest request, string address, bool pairing)
        {
            string authority = new Uri(address).Authority;
            if (request.CertificateFailure != null)
                return authority + " · " + request.CertificateFailure;
            if (pairing && request.ResponseCode == 404)
                return "Обновите сервер на ПК и запросите код снова.";
            if (request.ResponseCode == 429)
                return "Подождите минуту и запросите код снова.";
            if (request.Error?.IndexOf("SSL", StringComparison.OrdinalIgnoreCase) >= 0 ||
                request.Error?.IndexOf("certificate", StringComparison.OrdinalIgnoreCase) >= 0)
                return authority + " · Android не завершил защищённое соединение.";
            if (request.ConnectionFailed)
                return "Нет связи с " + authority + ". Проверьте Wi-Fi.";
            return "Сервер отклонил запрос. Запросите новый код.";
        }

        private static ArrivalRequest PairRequest(string address, string hash, string suffix, string body) =>
            new ArrivalRequest(address + "/client/pair" + suffix, "POST", body, null, hash, 5);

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

#endif
    }
}
