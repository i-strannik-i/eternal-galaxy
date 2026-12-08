using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EternalGalaxy.Server;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class NewEdenApiIntegrationTests
{
    [Fact]
    public async Task HttpApi_CompletesPermitMiningRefiningAndMarketCycle()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-api-{Guid.NewGuid():N}.json");
        try
        {
            using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting("Storage:Path", path);
                builder.UseSetting("Auth:Mode", "nickname");
            });
            using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost")
            });

            using var registration = await client.PostAsJsonAsync("/auth/alpha/register", new
            {
                nickname = "ApiPilot",
                deviceKey = new string('A', 43)
            });
            Assert.Equal(HttpStatusCode.OK, registration.StatusCode);
            var session = await registration.Content.ReadFromJsonAsync<AlphaSession>();
            Assert.NotNull(session);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);

            using var create = await client.PostAsJsonAsync("/characters",
                new CharacterDraft("ApiPilot", false, 0, 0, 0));
            Assert.Equal(HttpStatusCode.Created, create.StatusCode);
            var character = await create.Content.ReadFromJsonAsync<Character>();
            Assert.NotNull(character);

            var state = await client.GetFromJsonAsync<EdenEnvelope>($"/characters/{character.Id}/new-eden");
            Assert.NotNull(state);
            Assert.Equal(20, state.State.Credits);

            state = await PostOrder(client, character.Id, state.State.Revision, "office", "permit");
            Assert.True(state.State.Permit);
            Assert.Equal(12, state.State.Credits);

            state = await PostOrder(client, character.Id, state.State.Revision, "quarry", "extract");
            state = await PostOrder(client, character.Id, state.State.Revision, "quarry", "extract");
            Assert.Equal(2, state.State.Ore);

            state = await PostOrder(client, character.Id, state.State.Revision, "refinery", "refine");
            Assert.Equal(0, state.State.Ore);
            Assert.Equal(1, state.State.Alloy);
            Assert.Equal(10, state.State.Credits);

            int salePrice = state.State.SellAlloy;
            state = await PostOrder(client, character.Id, state.State.Revision,
                "market", "sell-alloy", salePrice);
            Assert.Equal(0, state.State.Alloy);
            Assert.Equal(10 + salePrice, state.State.Credits);
            Assert.Equal(260 - salePrice, state.State.Treasury);

            var restored = await client.GetFromJsonAsync<EdenEnvelope>($"/characters/{character.Id}/new-eden");
            Assert.NotNull(restored);
            Assert.Equal(state.State.Revision, restored.State.Revision);
            Assert.Equal(state.State.Credits, restored.State.Credits);
            Assert.Equal(state.State.Treasury, restored.State.Treasury);
            Assert.Equal(state.State.AlloyStock, restored.State.AlloyStock);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    private static async Task<EdenEnvelope> PostOrder(HttpClient client, Guid characterId, long revision,
        string site, string action, int price = -1)
    {
        using var response = await client.PostAsJsonAsync($"/characters/{characterId}/new-eden",
            new EdenOrder(site, action, revision, price));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<EdenEnvelope>();
        Assert.NotNull(result);
        return result;
    }

    private sealed record EdenEnvelope(EdenSnapshot State);
}
