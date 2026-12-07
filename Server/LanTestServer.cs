using System.Net;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace EternalGalaxy.Server;

internal sealed class LanTestServer(IPAddress address, int port, X509Certificate2 certificate, string dataPath)
    : IDisposable
{
    public string StorePath => Path.Combine(dataPath, "players.json");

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
        string dataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "EternalGalaxy", "LanTestServer");
        Directory.CreateDirectory(dataPath);
        X509Certificate2 certificate = LoadCertificate(Path.Combine(dataPath, "server.pfx"));
        builder.WebHost.ConfigureKestrel(options => options.Listen(address, port, listener => listener.UseHttps(certificate)));
        return new LanTestServer(address, port, certificate, dataPath);
    }

    public void PrintConnectionCode()
    {
        Console.OutputEncoding = Encoding.UTF8;
        string fingerprint = Convert.ToBase64String(certificate.GetCertHash(HashAlgorithmName.SHA256));
        Console.WriteLine($"\nКод для кнопки «Сервер по Wi-Fi» в Eternal Galaxy\n{address}:{port}#{fingerprint}\n");
    }

    public void Dispose() => certificate.Dispose();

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

    private static X509Certificate2 LoadCertificate(string path)
    {
        if (File.Exists(path))
        {
            var saved = X509CertificateLoader.LoadPkcs12FromFile(path, null, X509KeyStorageFlags.UserKeySet);
            if (saved.NotAfter > DateTime.Now.AddDays(1))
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
        request.CertificateExtensions.Add(names.Build());
        using var created = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddYears(1));
        byte[] bytes = created.Export(X509ContentType.Pfx);
        File.WriteAllBytes(path, bytes);
        return X509CertificateLoader.LoadPkcs12(bytes, null, X509KeyStorageFlags.UserKeySet);
    }
}
