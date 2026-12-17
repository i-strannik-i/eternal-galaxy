using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace EternalGalaxy
{
    internal static class AlphaDevice
    {
        public static string StorageId(string endpoint)
        {
            using var hash = SHA256.Create();
            return Base64Url(hash.ComputeHash(Encoding.UTF8.GetBytes(endpoint)));
        }

        public static string Key(string endpoint)
        {
            string folder = Application.persistentDataPath;
#if UNITY_ANDROID && !UNITY_EDITOR
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var privateFolder = activity.Call<AndroidJavaObject>("getNoBackupFilesDir");
            folder = privateFolder.Call<string>("getAbsolutePath");
#endif
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, "alpha-device-" + StorageId(endpoint) + ".key");
            if (File.Exists(file))
                return Read(file);

            var bytes = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(bytes);
            string key = Base64Url(bytes);
            string pending = Path.Combine(folder, $".alpha-device-{Guid.NewGuid():N}.tmp");
            try
            {
                using (var stream = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    byte[] encoded = Encoding.ASCII.GetBytes(key);
                    stream.Write(encoded, 0, encoded.Length);
                    stream.Flush(true);
                }
                // A second process can only discover the final filename after the key is complete.
                File.Move(pending, file);
                return key;
            }
            catch (IOException) when (File.Exists(file))
            {
                return Read(file);
            }
            finally
            {
                File.Delete(pending);
            }
        }

        private static string Read(string path)
        {
            string key = File.ReadAllText(path);
            if (key.Length != 43)
                throw new IOException("Alpha device key is invalid.");
            return key;
        }

        private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=')
            .Replace('+', '-').Replace('/', '_');
    }
}
