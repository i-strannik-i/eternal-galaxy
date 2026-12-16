using System;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace EternalGalaxy
{
    internal static class LanServerProof
    {
        internal const string LanHeader = "EG-LAN/2 ";
        internal const string EmulatorHeader = "EG-EMU/2 ";
        // A Base64-encoded RSA certificate and its signature can exceed a single Ethernet frame.
        internal const int MaximumReplyBytes = 2048;

        internal static string Create(string challenge, string addressAndPin, X509Certificate2 identity)
        {
            string message = challenge + " " + addressAndPin;
            using var key = identity.GetRSAPrivateKey() ?? throw new CryptographicException("Missing server identity key.");
            return message + " " + Convert.ToBase64String(identity.RawData) + " "
                + Convert.ToBase64String(key.SignData(Encoding.ASCII.GetBytes(message), HashAlgorithmName.SHA256,
                    RSASignaturePadding.Pkcs1));
        }

        internal static bool Verify(string response, string challenge, string expectedIdentity, out string addressAndPin)
        {
            addressAndPin = string.Empty;
            if (response.Length > MaximumReplyBytes || !response.StartsWith(challenge + " ", StringComparison.Ordinal))
                return false;
            int certificateStart = response.IndexOf(' ', challenge.Length + 1);
            if (certificateStart < 0)
                return false;
            int signatureStart = response.IndexOf(' ', certificateStart + 1);
            if (signatureStart < 0)
                return false;
            try
            {
                byte[] certificate = Convert.FromBase64String(response.Substring(certificateStart + 1,
                    signatureStart - certificateStart - 1));
                using var sha256 = SHA256.Create();
                if (!string.Equals(Convert.ToBase64String(sha256.ComputeHash(certificate)), expectedIdentity,
                        StringComparison.Ordinal))
                    return false;
                byte[] signature = Convert.FromBase64String(response.Substring(signatureStart + 1));
#if NET10_0_OR_GREATER
                using var identity = X509CertificateLoader.LoadCertificate(certificate);
#else
                using var identity = new X509Certificate2(certificate);
#endif
                using var key = identity.GetRSAPublicKey();
                if (key == null || !key.VerifyData(Encoding.ASCII.GetBytes(response.Substring(0, certificateStart)),
                        signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                    return false;
                addressAndPin = response.Substring(challenge.Length + 1, certificateStart - challenge.Length - 1);
                return true;
            }
            catch (Exception error) when (error is CryptographicException or FormatException)
            {
                return false;
            }
        }
    }
}
