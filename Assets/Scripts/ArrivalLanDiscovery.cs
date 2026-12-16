#if UNITY_EDITOR || UNITY_STANDALONE_WIN || (UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA)
using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace EternalGalaxy
{
    internal static class ArrivalLanDiscovery
    {
        private const int DefaultPort = 47777;
        private static int DiscoveryPort
        {
            get
            {
#if UNITY_EDITOR
                if (int.TryParse(Environment.GetEnvironmentVariable("EG_ARRIVAL_TEST_DISCOVERY_PORT"), out int port) &&
                    port > 0 && port <= 65535)
                    return port;
#endif
                return DefaultPort;
            }
        }
        private static readonly IPAddress EmulatorHost = IPAddress.Parse("10.0.2.2");

        public static IEnumerator Find(string trustedIdentity, IEnumerable<string> knownCodes,
            Action<List<string>> complete)
        {
            var verified = new List<string>();
            string nonce = Guid.NewGuid().ToString("N");

            string proofQuery = LanServerProof.LanHeader + nonce;
            string emulatorProofQuery = LanServerProof.EmulatorHeader + nonce;

            byte[] proofPacket = Encoding.ASCII.GetBytes(proofQuery);
            byte[] emulatorProofPacket = Encoding.ASCII.GetBytes(emulatorProofQuery);
            var knownHosts = new HashSet<IPAddress>();
            List<IPAddress> broadcasts = GetBroadcastAddresses(knownHosts);
            foreach (string code in knownCodes)
                if (ArrivalServer.TryParseLanCode(code, out string address, out _) &&
                    IPAddress.TryParse(new Uri(address).Host, out IPAddress host) && !host.Equals(EmulatorHost))
                    knownHosts.Add(host);
            using var socket = OpenSocket();
            if (socket == null)
            {
                complete(verified);
                yield break;
            }
            float start = Time.realtimeSinceStartup;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                foreach (IPAddress host in knownHosts)
                {
                    try
                    {
                        var destination = new IPEndPoint(host, DiscoveryPort);
                        socket.Send(proofPacket, proofPacket.Length, destination);

                    }
                    catch (SocketException) { }
                }
                foreach (IPAddress broadcast in broadcasts)
                {
                    try
                    {
                        var destination = new IPEndPoint(broadcast, DiscoveryPort);
                        socket.Send(proofPacket, proofPacket.Length, destination);

                    }
                    catch (SocketException) { }
                }
                try
                {
                    var destination = new IPEndPoint(EmulatorHost, DiscoveryPort);
                    socket.Send(emulatorProofPacket, emulatorProofPacket.Length, destination);

                }
                catch (SocketException) { }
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
                        if (reply.Length > LanServerProof.MaximumReplyBytes || sender.Port != DiscoveryPort)
                            continue;
                        string response = Encoding.ASCII.GetString(reply);
                        string challenge = sender.Address.Equals(EmulatorHost) ? emulatorProofQuery : proofQuery;
                        if (LanServerProof.Verify(response, challenge, trustedIdentity, out string signedCode)
                            && ArrivalServer.TryParseLanCode(signedCode, out string address, out _)
                            && new Uri(address).Host == sender.Address.ToString() && !verified.Contains(signedCode))
                            verified.Add(signedCode);
                    }
                    yield return null;
                }
            }
            complete(verified);
        }

        private static UdpClient OpenSocket()
        {
            UdpClient socket = null;
            try
            {
                socket = new UdpClient(AddressFamily.InterNetwork);
                socket.EnableBroadcast = true;
                return socket;
            }
            catch (SocketException)
            {
                socket?.Dispose();
                return null;
            }
        }

        private static List<IPAddress> GetBroadcastAddresses(HashSet<IPAddress> localHosts)
        {
            var targets = new List<IPAddress> { IPAddress.Broadcast };
            try
            {
                foreach (NetworkInterface network in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (network.OperationalStatus != OperationalStatus.Up || network.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                        continue;
                    foreach (UnicastIPAddressInformation local in network.GetIPProperties().UnicastAddresses)
                    {
                        if (local.Address.AddressFamily != AddressFamily.InterNetwork || local.IPv4Mask == null)
                            continue;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
                        // A server on this Windows PC can answer a unicast probe even when broadcast is filtered.
                        if (ArrivalServer.IsPrivateLanAddress(local.Address))
                            localHosts.Add(local.Address);
#endif
                        byte[] address = local.Address.GetAddressBytes();
                        byte[] mask = local.IPv4Mask.GetAddressBytes();
                        for (int i = 0; i < address.Length; i++)
                            address[i] = (byte)(address[i] | ~mask[i]);
                        var broadcast = new IPAddress(address);
                        if (!targets.Contains(broadcast))
                            targets.Add(broadcast);
                    }
                }
            }
            catch (Exception error) when (error is NetworkInformationException or NotSupportedException or NotImplementedException) { }
            return targets;
        }
    }
}
#endif
