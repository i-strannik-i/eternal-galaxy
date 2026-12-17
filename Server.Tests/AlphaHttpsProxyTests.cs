using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class AlphaHttpsProxyTests
{
    [Fact]
    public async Task ProductionAlphaUsesTheHttpsSchemeOnlyFromItsLoopbackProxy()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eg-proxy-test-{Guid.NewGuid():N}.json");
        try
        {
            using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Production");
                builder.UseSetting("Storage:Path", path);
                builder.UseSetting("Lan:Enabled", "false");
                builder.UseSetting("Auth:Stage", "alpha");
            });
            var publicPeer = IPAddress.Parse("203.0.113.8");

            using var spoofed = await Register(publicPeer, forwarded: true);
            Assert.Equal(HttpStatusCode.BadRequest, spoofed.StatusCode);

            using var plain = await Register(IPAddress.Loopback, forwarded: false);
            Assert.Equal(HttpStatusCode.BadRequest, plain.StatusCode);

            using var trusted = await Register(IPAddress.Loopback, forwarded: true);
            Assert.Equal(HttpStatusCode.OK, trusted.StatusCode);
            Assert.True(trusted.Headers.CacheControl?.NoStore == true);
            Assert.True(File.Exists(path));

            async Task<HttpResponseMessage> Register(IPAddress peer, bool forwarded)
            {
                using var client = new HttpClient(factory.Server.CreateHandler(context => context.Connection.RemoteIpAddress = peer));
                using var request = new HttpRequestMessage(HttpMethod.Post, "http://game.example.org/auth/alpha/register")
                {
                    Content = JsonContent.Create(new { nickname = "TunnelTestPilot", deviceKey = new string('A', 43) })
                };
                if (forwarded)
                {
                    request.Headers.Add("X-Forwarded-Proto", "https");
                    request.Headers.Add("X-Forwarded-For", publicPeer.ToString());
                }
                return await client.SendAsync(request);
            }
        }
        finally
        {
            File.Delete(path);
        }
    }
}
