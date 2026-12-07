#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace EternalGalaxy
{
    internal static class ArrivalLanDiscovery
    {
        private const int DiscoveryPort = 47777;

        public static IEnumerator Find(Action<List<string>> complete)
        {
            var matches = new List<string>();
            string query = "ETERNAL-GALAXY/1 " + Guid.NewGuid().ToString("N");
            byte[] packet = Encoding.ASCII.GetBytes(query);
            var broadcast = new IPEndPoint(IPAddress.Broadcast, DiscoveryPort);
            using var socket = new UdpClient(AddressFamily.InterNetwork);
            socket.EnableBroadcast = true;
            float start = Time.realtimeSinceStartup;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                try { socket.Send(packet, packet.Length, broadcast); }
                catch (SocketException) { break; }
                while (Time.realtimeSinceStartup - start < (attempt + 1) * 0.8f)
                {
                    for (int received = 0; received < 8; received++)
                    {
                        IPEndPoint sender = null;
                        byte[] reply;
                        try
                        {
                            if (socket.Available == 0)
                                break;
                            reply = socket.Receive(ref sender);
                        }
                        catch (SocketException) { break; }
                        if (reply.Length > 144 || sender.Port != DiscoveryPort)
                            continue;
                        string response = Encoding.ASCII.GetString(reply);
                        if (!response.StartsWith(query + " ", StringComparison.Ordinal))
                            continue;
                        string code = response.Substring(query.Length + 1);
                        if (ArrivalServer.TryParseLanCode(code, out string address, out _) &&
                            new Uri(address).Host == sender.Address.ToString() && !matches.Contains(code))
                            matches.Add(code);
                    }
                    yield return null;
                }
            }
            complete(matches);
        }
    }
}
#endif
