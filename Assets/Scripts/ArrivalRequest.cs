using System;
using System.Collections;
using System.Text;
using UnityEngine.Networking;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
#endif

namespace EternalGalaxy
{
    internal sealed class ArrivalRequest : IDisposable
    {
        private readonly UnityWebRequest web;
        public int Timeout { get; set; }
        public long ResponseCode { get; private set; }
        public string Error { get; private set; }
        public string Text { get; private set; }
        public int BodyBytes { get; private set; }
        public bool Success { get; private set; }
        public bool ConnectionFailed { get; private set; }

#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
        private readonly string address;
        private readonly string method;
        private readonly string json;
        private readonly string token;
        private readonly string pin;
        private CancellationTokenSource cancellation;
        private volatile string certificateFailure;
        public string CertificateFailure => certificateFailure;
#endif

        public ArrivalRequest(string address, string method, string json, string token, string pin, int timeout)
        {
            Timeout = timeout;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
            if (!string.IsNullOrEmpty(pin))
            {
                this.address = address;
                this.method = method;
                this.json = json;
                this.token = token;
                this.pin = pin;
                return;
            }
#endif
            web = new UnityWebRequest(address, method) { redirectLimit = 0 };
            if (json != null)
            {
                web.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                web.SetRequestHeader("Content-Type", "application/json");
            }
            if (!string.IsNullOrEmpty(token))
                web.SetRequestHeader("Authorization", "Bearer " + token);
        }

        public IEnumerator Send()
        {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
            if (web == null)
            {
                cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(Timeout));
                Task operation = SendLan(cancellation.Token);
                while (!operation.IsCompleted)
                    yield return null;
                if (operation.IsFaulted)
                {
                    Error = operation.Exception?.GetBaseException().Message;
                    ConnectionFailed = true;
                }
                else if (operation.IsCanceled)
                {
                    Error = "Время ожидания соединения истекло.";
                    ConnectionFailed = true;
                }
                yield break;
            }
#endif
            web.timeout = Timeout;
            web.downloadHandler = new DownloadHandlerBuffer();
            yield return web.SendWebRequest();
            ResponseCode = web.responseCode;
            Error = web.error;
            Success = web.result == UnityWebRequest.Result.Success;
            ConnectionFailed = web.result == UnityWebRequest.Result.ConnectionError;
            Text = web.downloadHandler.text;
            BodyBytes = (int)web.downloadedBytes;
        }

#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
        private async Task SendLan(CancellationToken stopping)
        {
            using var handler = new HttpClientHandler
            {
                UseProxy = false,
                AllowAutoRedirect = false,
                UseCookies = false,
                ServerCertificateCustomValidationCallback = (_, certificate, _, errors) =>
                {
                    if (certificate == null)
                        certificateFailure = "Сервер не представил сертификат.";
                    else if ((errors & SslPolicyErrors.RemoteCertificateNameMismatch) != 0)
                        certificateFailure = "Адрес не совпадает с сертификатом.";
                    else if (DateTime.UtcNow < certificate.NotBefore.ToUniversalTime() ||
                        DateTime.UtcNow > certificate.NotAfter.ToUniversalTime())
                        certificateFailure = "Дата устройства вне срока действия сертификата.";
                    else
                    {
                        using var sha256 = SHA256.Create();
                        if (!string.Equals(Convert.ToBase64String(sha256.ComputeHash(certificate.RawData)), pin, StringComparison.Ordinal))
                            certificateFailure = "Отпечаток сертификата изменился.";
                    }
                    return certificateFailure == null;
                }
            };
            using var client = new HttpClient(handler) { Timeout = System.Threading.Timeout.InfiniteTimeSpan };
            using var request = new HttpRequestMessage(new HttpMethod(method), address);
            if (json != null)
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            if (!string.IsNullOrEmpty(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await client.SendAsync(request, stopping).ConfigureAwait(false);
            ResponseCode = (int)response.StatusCode;
            byte[] body = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            Text = Encoding.UTF8.GetString(body);
            BodyBytes = body.Length;
            Success = response.IsSuccessStatusCode;
        }
#endif

        public void Dispose()
        {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
            cancellation?.Cancel();
            cancellation?.Dispose();
#endif
            web?.Dispose();
        }
    }
}
