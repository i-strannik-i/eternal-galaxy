using System.Net;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using EternalGalaxy;

namespace EternalGalaxy.Server;

internal sealed class LanTestServer(IPAddress address, int port, int codePagePort, int emulatorPort, int discoveryPort,
    X509Certificate2 certificate, X509Certificate2 identity, string dataPath)
    : IDisposable
{
    private const int DefaultDiscoveryPort = 47777;
    private const string DiscoveryHeader = "ETERNAL-GALAXY/1 ";
    private const string EmulatorDiscoveryHeader = "ETERNAL-GALAXY/EMU/1 ";
    private static readonly IPAddress EmulatorHost = IPAddress.Parse("10.0.2.2");
    private byte[] Fingerprint => certificate.GetCertHash(HashAlgorithmName.SHA256);
    public string StorePath => Path.Combine(dataPath, "players.json");
    public string CodePageUrl => $"http://127.0.0.1:{codePagePort}/client/pair/desktop";
    public void MapPairing(WebApplication app) => new LanPairing(Fingerprint).Map(app);

    public static LanTestServer? Configure(WebApplicationBuilder builder)
    {
        string? configured = builder.Configuration["Lan:Listen"];
        if (configured is null)
            return null;
        if (configured == "auto")
            configured = SelectInterface();
        if (!IPAddress.TryParse(configured, out var address) || !IsPrivateIpv4(address))
            throw new InvalidOperationException("Lan:Listen must be a private IPv4 address on this computer.");

        int port = builder.Configuration.GetValue("Lan:Port", 7187);
        int codePagePort = builder.Configuration.GetValue("Lan:CodePagePort", 8767);
        int emulatorPort = builder.Configuration.GetValue("Lan:EmulatorPort", 7189);
        int discoveryPort = builder.Configuration.GetValue("Lan:DiscoveryPort", DefaultDiscoveryPort);
        if (discoveryPort is < 1 or > 65535)
            throw new InvalidOperationException("Lan:DiscoveryPort must be a UDP port from 1 to 65535.");
        string dataPath = builder.Configuration["Lan:DataPath"] ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EternalGalaxy", "LanTestServer");
        Directory.CreateDirectory(dataPath);
        string certificatePath = Path.Combine(dataPath, "server.pfx");
        string identityPath = Path.Combine(dataPath, "server-identity.pfx");
        if (!File.Exists(identityPath) && File.Exists(certificatePath))
            File.Copy(certificatePath, identityPath);
        X509Certificate2 certificate = LoadCertificate(certificatePath, address);
        if (!File.Exists(identityPath))
            File.Copy(certificatePath, identityPath);
        X509Certificate2 identity = X509CertificateLoader.LoadPkcs12FromFile(identityPath, null, X509KeyStorageFlags.UserKeySet);
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Listen(address, port, listener => listener.UseHttps(certificate));
            options.Listen(IPAddress.Loopback, emulatorPort, listener => listener.UseHttps(certificate));
            options.Listen(IPAddress.Loopback, codePagePort);
        });
        return new LanTestServer(address, port, codePagePort, emulatorPort, discoveryPort, certificate, identity, dataPath);
    }

    public void PrintConnectionCode()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine($"\nСервер Eternal Galaxy · {address}:{port}");
        Console.WriteLine("Знакомый клиент подключится автоматически. Для первого сопряжения новый клиент может запросить код.");
        Console.WriteLine(CodePageUrl + "\n");
    }

    public async Task DiscoverAsync(ILogger logger, CancellationToken stopping)
    {
        try
        {
            var subnet = NetworkInterface.GetAllNetworkInterfaces().SelectMany(adapter => adapter.GetIPProperties().UnicastAddresses)
                .FirstOrDefault(entry => entry.Address.Equals(address))?.IPv4Mask;
            if (subnet is null)
                return;

            using var socket = new System.Net.Sockets.UdpClient(new IPEndPoint(IPAddress.Any, discoveryPort));
            byte[] fingerprint = Fingerprint;
            while (!stopping.IsCancellationRequested)
            {
                var request = await socket.ReceiveAsync(stopping);
                if (request.Buffer.Length > EmulatorDiscoveryHeader.Length + 32)
                    continue;

                string message = Encoding.ASCII.GetString(request.Buffer);
                bool emulator = IPAddress.IsLoopback(request.RemoteEndPoint.Address);
                string proofHeader = emulator ? LanServerProof.EmulatorHeader : LanServerProof.LanHeader;
                bool signed = message.StartsWith(proofHeader, StringComparison.Ordinal);
                string header = signed ? proofHeader : emulator ? EmulatorDiscoveryHeader : DiscoveryHeader;
                if (message.Length != header.Length + 32 || !message.StartsWith(header, StringComparison.Ordinal) ||
                    message.AsSpan(header.Length).ContainsAnyExcept("0123456789abcdef") ||
                    !emulator && !OnSubnet(request.RemoteEndPoint.Address, address, subnet))
                    continue;

                string authority = emulator ? $"{EmulatorHost}:{emulatorPort}" : $"{address}:{port}";
                logger.LogDebug("Wi-Fi discovery reply to {Peer} for {Authority}", request.RemoteEndPoint.Address, authority);
                string code = $"{authority}#{Convert.ToBase64String(fingerprint)}";
                byte[] response = Encoding.ASCII.GetBytes(signed ? LanServerProof.Create(message, code, identity) : $"{message} {code}");
                await socket.SendAsync(response, request.RemoteEndPoint, stopping);
            }
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested) { }
        catch (System.Net.Sockets.SocketException error)
        {
            logger.LogWarning("Wi-Fi discovery unavailable: {Message}. Use the connection code.", error.Message);
        }
    }

    private static bool OnSubnet(IPAddress peer, IPAddress local, IPAddress subnet)
    {
        byte[] remote = peer.GetAddressBytes();
        byte[] addressBytes = local.GetAddressBytes();
        byte[] mask = subnet.GetAddressBytes();
        return remote.Length == 4 && Enumerable.Range(0, 4).All(i => (remote[i] & mask[i]) == (addressBytes[i] & mask[i]));
    }

    public void Dispose()
    {
        certificate.Dispose();
        identity.Dispose();
    }

    private static string SelectInterface()
    {
        var choices = NetworkInterface.GetAllNetworkInterfaces()
            .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up &&
                adapter.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211)
            .SelectMany(adapter => adapter.GetIPProperties().UnicastAddresses
                .Where(entry => IsPrivateIpv4(entry.Address))
                .Select(entry => (adapter.Name, Address: entry.Address)))
            .ToArray();
        if (choices.Length == 0)
            throw new InvalidOperationException("Connect this computer to a local network and start the server again.");
        if (choices.Length == 1)
            return choices[0].Address.ToString();

        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine("Выберите сеть, к которой подключён телефон.");
        for (int i = 0; i < choices.Length; i++)
            Console.WriteLine($"{i + 1}. {choices[i].Name} · {choices[i].Address}");
        Console.Write("Номер сети: ");
        if (!int.TryParse(Console.ReadLine(), out int choice) || choice < 1 || choice > choices.Length)
            throw new InvalidOperationException("Start the server again and choose a network from the list.");
        return choices[choice - 1].Address.ToString();
    }

    private static bool IsPrivateIpv4(IPAddress address)
    {
        var octets = address.GetAddressBytes();
        return octets.Length == 4 && (octets[0] == 10 ||
            (octets[0] == 172 && octets[1] >= 16 && octets[1] <= 31) || (octets[0] == 192 && octets[1] == 168));
    }

    private static X509Certificate2 LoadCertificate(string path, IPAddress address)
    {
        if (File.Exists(path))
        {
            var saved = X509CertificateLoader.LoadPkcs12FromFile(path, null, X509KeyStorageFlags.UserKeySet);
            if (saved.HasPrivateKey && saved.NotBefore <= DateTime.Now &&
                saved.NotAfter > DateTime.Now.AddDays(1) &&
                saved.MatchesHostname(address.ToString(), allowCommonName: false) &&
                saved.MatchesHostname(EmulatorHost.ToString(), allowCommonName: false))
                return saved;
            saved.Dispose();
        }

        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=Eternal Galaxy LAN", key, HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { new("1.3.6.1.5.5.7.3.1") }, true));
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName("eternal-galaxy.test");
        names.AddIpAddress(address);
        names.AddIpAddress(EmulatorHost);
        request.CertificateExtensions.Add(names.Build());
        using var created = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddYears(1));
        byte[] bytes = created.Export(X509ContentType.Pfx);
        File.WriteAllBytes(path, bytes);
        return X509CertificateLoader.LoadPkcs12(bytes, null, X509KeyStorageFlags.UserKeySet);
    }
}
