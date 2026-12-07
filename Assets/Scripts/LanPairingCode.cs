using System;
using System.Globalization;
using System.Security.Cryptography;

namespace EternalGalaxy
{
    internal static class LanPairingCode
    {
        public const int NonceLength = 32;

        public static byte[] Hash(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return sha.ComputeHash(bytes);
        }

        public static string Calculate(byte[] clientNonce, byte[] serverNonce, byte[] fingerprint)
        {
            var input = new byte[NonceLength * 3];
            Buffer.BlockCopy(clientNonce, 0, input, 0, NonceLength);
            Buffer.BlockCopy(serverNonce, 0, input, NonceLength, NonceLength);
            Buffer.BlockCopy(fingerprint, 0, input, NonceLength * 2, NonceLength);
            byte[] digest = Hash(input);
            uint value = ((uint)digest[0] << 24) | ((uint)digest[1] << 16) | ((uint)digest[2] << 8) | digest[3];
            return (value % 10000).ToString("D4", CultureInfo.InvariantCulture);
        }
    }
}
