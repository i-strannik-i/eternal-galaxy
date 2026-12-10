#if UNITY_ANDROID && ETERNAL_GALAXY_LAN_ALPHA && !UNITY_EDITOR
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
        private const int DiscoveryPort = 47777;
        private static readonly IPAddress EmulatorHost = IPAddress.Parse("10.0.2.2");

        public static IEnumerator Find(IEnumerable<string> trustedIdentities, IEnumerable<string> knownCodes,
            Action<List<string>, Dictionary<string, string>> complete)
        {
            var matches = new List<string>();
            var verified = new Dictionary<string, string>();
            string nonce = Guid.NewGuid().ToString("N");
            string query = "ETERNAL-GALAXY/1 " + nonce;
            string emulatorQuery = "ETERNAL-GALAXY/EMU/1 " + nonce;
            string proofQuery = LanServerProof.LanHeader + nonce;
            string emulatorProofQuery = LanServerProof.EmulatorHeader + nonce;
            byte[] packet = Encoding.ASCII.GetBytes(query);
            byte[] emulatorPacket = Encoding.ASCII.GetBytes(emulatorQuery);
            byte[] proofPacket = Encoding.ASCII.GetBytes(proofQuery);
            byte[] emulatorProofPacket = Encoding.ASCII.GetBytes(emulatorProofQuery);
            List<IPAddress> broadcasts = GetBroadcastAddresses();
            var knownHosts = new HashSet<IPAddress>();
            foreach (string code in knownCodes)
                if (ArrivalServer.TryParseLanCode(code, out string address, out _) &&
                    IPAddress.TryParse(new Uri(address).Host, out IPAddress host) && !host.Equals(EmulatorHost))
                    knownHosts.Add(host);
            using var socket = new UdpClient(AddressFamily.InterNetwork);
            socket.EnableBroadcast = true;
            float start = Time.realtimeSinceStartup;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                foreach (IPAddress host in knownHosts)
                {
                    try { socket.Send(proofPacket, proofPacket.Length, new IPEndPoint(host, DiscoveryPort)); }
                    catch (SocketException) { }
                }
                foreach (IPAddress broadcast in broadcasts)
                {
                    try
                    {
                        var destination = new IPEndPoint(broadcast, DiscoveryPort);
                        socket.Send(proofPacket, proofPacket.Length, destination);
                        socket.Send(packet, packet.Length, destination);
                    }
                    catch (SocketException) { }
                }
                try
                {
                    var destination = new IPEndPoint(EmulatorHost, DiscoveryPort);
                    socket.Send(emulatorProofPacket, emulatorProofPacket.Length, destination);
                    socket.Send(emulatorPacket, emulatorPacket.Length, destination);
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
                        if (response.StartsWith(challenge + " ", StringComparison.Ordinal))
                        {
                            foreach (string identity in trustedIdentities)
                            {
                                if (string.IsNullOrEmpty(identity) || !LanServerProof.Verify(response, challenge, identity, out string signedCode)
                                    || !ArrivalServer.TryParseLanCode(signedCode, out string signedAddress, out _)
                                    || new Uri(signedAddress).Host != sender.Address.ToString())
                                    continue;
                                verified[signedCode] = identity;
                                break;
                            }
                            continue;
                        }
                        if (reply.Length > 144)
                            continue;
                        string prefix = response.StartsWith(query + " ", StringComparison.Ordinal) ? query :
                            sender.Address.Equals(EmulatorHost) && response.StartsWith(emulatorQuery + " ", StringComparison.Ordinal) ? emulatorQuery : null;
                        if (prefix == null)
                            continue;
                        string code = response.Substring(prefix.Length + 1);
                        if (ArrivalServer.TryParseLanCode(code, out string address, out _) &&
                            new Uri(address).Host == sender.Address.ToString() && !matches.Contains(code))
                            matches.Add(code);
                    }
                    yield return null;
                }
            }
            complete(matches, verified);
        }

        private static List<IPAddress> GetBroadcastAddresses()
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
