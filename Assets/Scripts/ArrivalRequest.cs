using System;
using System.Collections;
using System.Text;
using UnityEngine.Networking;
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
using System.IO;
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
        public string FilePath { get; set; }
        public long MaxFileBytes { get; set; }
        public long ResponseCode { get; private set; }
        public string Error { get; private set; }
        public string Text { get; private set; }
        public int BodyBytes { get; private set; }
        public bool Success { get; private set; }
        public bool ConnectionFailed { get; private set; }

#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
        private readonly string address;
        private readonly string method;
        private readonly string json;
        private readonly string token;
        private readonly string pin;
        private CancellationTokenSource cancellation;
        private long downloadedBytes;
        private volatile string certificateFailure;
        public string CertificateFailure => certificateFailure;
#endif

        public ArrivalRequest(string address, string method, string json, string token, string pin, int timeout)
        {
            Timeout = timeout;
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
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

        public IEnumerator Send(Action<long> progress = null)
        {
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            if (web == null)
            {
                cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(Timeout));
                Task operation = SendLan(cancellation.Token);
                while (!operation.IsCompleted)
                {
                    progress?.Invoke(Interlocked.Read(ref downloadedBytes));
                    yield return null;
                }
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
            web.downloadHandler = FilePath == null ? new DownloadHandlerBuffer() :
                new DownloadHandlerFile(FilePath) { removeFileOnAbort = true };
            var sending = web.SendWebRequest();
            while (!sending.isDone)
            {
                if (FilePath != null && web.downloadedBytes > (ulong)MaxFileBytes)
                    web.Abort();
                progress?.Invoke((long)web.downloadedBytes);
                yield return null;
            }
            ResponseCode = web.responseCode;
            Error = web.error;
            Success = web.result == UnityWebRequest.Result.Success;
            ConnectionFailed = web.result == UnityWebRequest.Result.ConnectionError;
            if (FilePath == null)
            {
                Text = web.downloadHandler.text;
                BodyBytes = (int)web.downloadedBytes;
            }
        }

#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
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
                        certificateFailure = "Дата телефона вне срока действия сертификата.";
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
            using var response = await client.SendAsync(request, FilePath == null ? HttpCompletionOption.ResponseContentRead :
                HttpCompletionOption.ResponseHeadersRead, stopping).ConfigureAwait(false);
            ResponseCode = (int)response.StatusCode;
            if (FilePath == null)
            {
                byte[] body = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                Text = Encoding.UTF8.GetString(body);
                BodyBytes = body.Length;
            }
            else if (response.IsSuccessStatusCode)
            {
                if (response.Content.Headers.ContentLength > MaxFileBytes)
                    return;
                using var source = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
                using var target = new FileStream(FilePath, FileMode.CreateNew, FileAccess.Write, FileShare.Delete);
                var buffer = new byte[64 * 1024];
                int count;
                while ((count = await source.ReadAsync(buffer, 0, buffer.Length, stopping).ConfigureAwait(false)) > 0)
                {
                    if (downloadedBytes + count > MaxFileBytes)
                        return;
                    await target.WriteAsync(buffer, 0, count, stopping).ConfigureAwait(false);
                    Interlocked.Add(ref downloadedBytes, count);
                }
            }
            Success = response.IsSuccessStatusCode;
        }
#endif

        public void Dispose()
        {
#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
            cancellation?.Cancel();
            cancellation?.Dispose();
#endif
            web?.Dispose();
        }
    }
}
