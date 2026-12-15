using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using EternalGalaxy.Server;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class NewEdenApiIntegrationTests
{
    [Fact]
    public async Task KernRoutesAuthenticateAndExposeTheServerCargoReceipt()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eg-kern-http-{Guid.NewGuid():N}.json");
        try
        {
            var now = DateTimeOffset.UtcNow;
            var clock = new TestClock(now);
            var store = new AccountStore(path, null);
            var session = store.SignIn("kern-http-pilot", now);
            Guid account = store.Authenticate(session.Token, now)!.Value;
            Guid character = store.Create(account, new("KernHttpPilot", false, 0, 0, 0)).Result!.Id;
            using var factory = StartTicker(path, clock);
            using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
            string route = $"/characters/{character}/kern";
            using var rejected = await client.PostAsJsonAsync(route + "/claim", new { });
            Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
            using var claim = await client.PostAsJsonAsync(route + "/claim", new { });
            claim.EnsureSuccessStatusCode();
            var issued = await claim.Content.ReadFromJsonAsync<KernApiResponse>();
            Assert.NotNull(issued!.State.ShipId);
            using var dispatch = await client.PostAsJsonAsync(route + "/dispatch",
                new KernDispatchRequest(Guid.NewGuid(), "MERIDIAN_APPROACH", true));
            dispatch.EnsureSuccessStatusCode();
            var loading = await dispatch.Content.ReadFromJsonAsync<KernApiResponse>();
            Assert.Equal("ONBOARD", loading!.State.CargoLocation);

            clock.SetUtcNow(now.AddMinutes(2));
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(7));
            KernApiResponse? transit;
            do
            {
                transit = await client.GetFromJsonAsync<KernApiResponse>(route, timeout.Token);
                if (transit!.State.Trip!.Status == "ARRIVED")
                    break;
                await Task.Delay(25, timeout.Token);
            } while (true);
            Assert.Equal("MERIDIAN_APPROACH", transit.State.CargoLocation);
            Assert.Equal(1, transit.State.Deliveries);
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    private sealed record KernApiResponse(KernServiceSnapshot State);

    [Fact]
    public async Task FreshHostServesHeliosAndResumesMeridianDockingAcrossRestarts()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eg-helios-meridian-{Guid.NewGuid():N}.json");
        try
        {
            DateTimeOffset now = DateTimeOffset.UtcNow;
            var clock = new TestClock(now);
            var store = new AccountStore(path, null);
            var session = store.SignIn("helios-flight-test", now);
            Guid account = store.Authenticate(session.Token, now)!.Value;
            var (pilot, error) = store.Create(account, new("Helios Pilot", false, 0, 0, 0));
            Assert.Null(error);
            Guid character = pilot!.Id;
            Guid ship = Guid.NewGuid();
            Assert.Null(store.RegisterMeridianShipFromTrustedSystem(
                account, character, ship, "FIGHTER", "NEW_EDEN_ORBIT", "SPACE", now).Error);
            string shipPath = $"/characters/{character}/ships/{ship}";
            var ephemeris = HeliosSystemEphemeris.LoadDefault();

            using (var factory = StartTicker(path, clock))
            using (var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") }))
            {
                using var unauthorized = await client.GetAsync("/system/helios");
                Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
                using var readAtEpoch = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                while (true)
                {
                    var snapshot = await client.GetFromJsonAsync<HeliosResponse>("/system/helios", readAtEpoch.Token);
                    if (Math.Abs(snapshot!.System.JulianYearsFromEpoch
                        - (now - ephemeris.EpochUtc).TotalDays / HeliosSystemEphemeris.JulianYearDays) < 1e-10)
                    {
                        Assert.Equal(10, snapshot.System.MassiveBodies.Count);
                        Assert.Equal(0, Assert.Single(snapshot.System.Stations).MassSolar);
                        break;
                    }
                    await Task.Delay(20, readAtEpoch.Token);
                }

                var reserved = await Post(client, $"{shipPath}/docking", new { requestId = Guid.NewGuid() });
                Assert.Equal("RESERVED", reserved.Status);
                string cancelPath = $"{shipPath}/docking/{reserved.Id}/cancel";
                Assert.Equal("CANCELLED", (await Post(client, cancelPath, new { })).Status);
                Assert.Empty(store.MeridianDockingState().Berths);
                var next = await Post(client, $"{shipPath}/docking", new { requestId = Guid.NewGuid() });
                Assert.Equal("CANCELLED", (await Post(client, cancelPath, new { })).Status);
                Assert.Equal(next.Id, store.GetMeridianShip(account, character, ship)!.ActiveDockingOrderId);
            }

            await RestartAndObserve(15, "APPROACHING");
            await RestartAndObserve(30, "DOCKED", async client =>
            {
                Assert.Equal("MERIDIAN", store.GetMeridianShip(account, character, ship)!.LocationId);
                var departure = await Post(client, $"{shipPath}/undocking", new { });
                Assert.Equal("DEPARTING", departure.Status);
            });
            await RestartAndObserve(45, "NONE");
            Assert.Equal("NEW_EDEN_ORBIT", store.GetMeridianShip(account, character, ship)!.LocationId);
            Assert.Empty(store.MeridianDockingState().Berths);

            async Task RestartAndObserve(int seconds, string state, Func<HttpClient, Task>? action = null)
            {
                clock.SetUtcNow(now.AddSeconds(seconds));
                using var factory = StartTicker(path, clock);
                using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
                using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                while (store.GetMeridianShip(account, character, ship)!.StationPresence != state)
                    await Task.Delay(20, deadline.Token);
                var snapshot = await client.GetFromJsonAsync<HeliosResponse>("/system/helios", deadline.Token);
                Assert.Equal((now.AddSeconds(seconds) - ephemeris.EpochUtc).TotalDays
                    / HeliosSystemEphemeris.JulianYearDays, snapshot!.System.JulianYearsFromEpoch, 10);
                if (action is not null)
                    await action(client);
            }
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }

        static async Task<MeridianDockingOrderSnapshot> Post(HttpClient client, string path, object payload)
        {
            using var response = await client.PostAsJsonAsync(path, payload);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<DockingResponse>())!.Order;
        }
    }

    [Fact]
    public async Task HeliosPresenceCountsAccountsWithRecentOwnedChatPolls()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eg-presence-{Guid.NewGuid():N}.json");
        try
        {
            DateTimeOffset now = DateTimeOffset.UtcNow;
            var clock = new TestClock(now);
            var store = new AccountStore(path, null);
            var first = store.SignIn("first-presence-test", now);
            var second = store.SignIn("second-presence-test", now);
            Guid owner = store.Authenticate(first.Token, now)!.Value;
            Guid other = store.Authenticate(second.Token, now)!.Value;
            var pilot = store.Create(owner, new("Pilot Alpha", false, 0, 0, 0)).Result!;
            var alternate = store.Create(owner, new("Pilot Beta", false, 0, 0, 0)).Result!;
            var visitor = store.Create(other, new("Pilot Gamma", false, 0, 0, 0)).Result!;

            using var factory = StartTicker(path, clock);
            using var a = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
            using var b = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
            a.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", first.Token);
            b.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", second.Token);

            Assert.Equal(1, await Count(a, pilot.Id));
            Assert.Equal(1, await Count(a, alternate.Id));
            using var denied = await b.GetAsync($"/characters/{pilot.Id}/chat");
            Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
            Assert.Equal(1, await Count(a, pilot.Id));
            Assert.Equal(2, await Count(b, visitor.Id));
            clock.SetUtcNow(now.AddSeconds(29));
            Assert.Equal(2, await Count(a, pilot.Id));
            clock.SetUtcNow(now.AddSeconds(30));
            Assert.Equal(1, await Count(a, alternate.Id));
            Assert.Equal(2, await Count(b, visitor.Id));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }

        static async Task<int> Count(HttpClient client, Guid character)
        {
            var reply = await client.GetFromJsonAsync<JsonNode>($"/characters/{character}/chat");
            Assert.NotNull(reply!["messages"]);
            var presence = reply["presence"]!;
            Assert.Equal("HELIOS", presence["systemId"]!.GetValue<string>());
            return presence["players"]!.GetValue<int>();
        }
    }

    private sealed record HeliosResponse(HeliosSystemSnapshot System);
    private sealed record DockingResponse(MeridianDockingOrderSnapshot Order);

    [Fact]
    public async Task AlphaStage_ExposesNicknameOnlyAndRejectsYandexOAuthEndpoints()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-alpha-auth-{Guid.NewGuid():N}.json");
        try
        {
            using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting("Storage:Path", path);
                builder.UseSetting("Auth:Stage", "alpha");
            });
            using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost")
            });

            using var health = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);
            var status = await health.Content.ReadFromJsonAsync<JsonObject>();
            Assert.Equal("alpha", status?["authStage"]?.GetValue<string>());
            Assert.Equal("nickname", status?["authMode"]?.GetValue<string>());
            Assert.False(status?["yandexConfigured"]?.GetValue<bool>() ?? true);

            using var yandexStart = await client.PostAsJsonAsync("/auth/yandex/start", new { });
            Assert.Equal(HttpStatusCode.NotFound, yandexStart.StatusCode);
            using var yandexCallback = await client.GetAsync("/auth/yandex/callback?state=invalid&code=invalid");
            Assert.Equal(HttpStatusCode.NotFound, yandexCallback.StatusCode);
            using var yandexFinish = await client.PostAsJsonAsync("/auth/yandex/finish",
                new { state = "invalid", pollSecret = "invalid" });
            Assert.Equal(HttpStatusCode.NotFound, yandexFinish.StatusCode);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task HttpApi_CompletesPermitMiningRefiningAndMarketCycle()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-api-{Guid.NewGuid():N}.json");
        try
        {
            var clock = new TestClock(DateTimeOffset.UtcNow);
            using var factory = StartTicker(path, clock);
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
            Assert.Equal("NPC-NE-002", state.State.WorkshopEmployeeNpcId);
            Assert.Equal(state.State.WorkshopEmployeeNpcId, state.State.WorkshopLeadNpcId);
            Assert.Contains(state.State.WorkshopTaskStatus, new[]
            {
                "PRODUCING", "WAITING_FOR_ORE", "OUTPUT_STORAGE_FULL", "OFF_SHIFT", "BREAK"
            });

            long priorRevision = state.State.Revision;
            state = await PostOrder(client, character.Id, priorRevision, "office", "permit");
            Assert.True(state.State.Permit);
            Assert.Equal(12, state.State.Credits);
            await AssertOrderConflict(client, character.Id,
                new EdenOrder("quarry", "extract", priorRevision), "state-changed", state.State);

            state = await PostOrder(client, character.Id, state.State.Revision, "quarry", "extract");
            state = await PostOrder(client, character.Id, state.State.Revision, "quarry", "extract");
            Assert.Equal(2, state.State.Ore);

            state = await PostOrder(client, character.Id, state.State.Revision, "refinery", "refine");
            Assert.Equal(0, state.State.Ore);
            Assert.Equal(1, state.State.Alloy);
            Assert.Equal(10, state.State.Credits);

            int salePrice = state.State.SellAlloy;
            await AssertOrderConflict(client, character.Id,
                new EdenOrder("market", "sell-alloy", state.State.Revision, salePrice + 1),
                "quote-changed", state.State);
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

    [Fact]
    public async Task HostedTicker_PersistsProductionBeforeAnyHttpRequestAndDoesNotRepeatOnRestart()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-hosted-tick-{Guid.NewGuid():N}.json");
        var now = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
        long seconds = now.ToUnixTimeSeconds();
        var clock = new TestClock(now.AddMinutes(-1));
        var original = new JsonObject
        {
            ["edenDistrict"] = new JsonObject
            {
                ["oreStock"] = 5,
                ["alloyStock"] = 0,
                ["marketTick"] = seconds / 600 - 1,
                ["workshopTick"] = seconds / 1800 - 1,
                ["workshopLeadNpcId"] = "NPC-NE-002",
                ["workshopLeadName"] = "Лев"
            }
        };
        File.WriteAllText(path, original.ToJsonString());

        try
        {
            using (var factory = StartTicker(path, clock))
            using (var client = factory.CreateClient())
            {
                await WaitForWorkshopTick(path, seconds / 1800 - 1, (seconds - 60) / 300);
                clock.SetUtcNow(now);
                // The next real 15-second interval runs without any HTTP request.
                var saved = await WaitForWorkshopTick(path, seconds / 1800);
                Assert.Equal(1, saved["workshopJobsCompleted"]!.GetValue<long>());
                Assert.Equal(2, saved["workshopOreConsumed"]!.GetValue<long>());
                Assert.Equal(2, saved["oreStock"]!.GetValue<int>());
                Assert.Equal(1, saved["alloyStock"]!.GetValue<int>());
                Assert.Equal("NPC-NE-002", saved["workshopEmployeeNpcId"]!.GetValue<string>());
            }

            // Start the rebuilt world at the same tick without touching any player endpoint.
            // A quarry cursor one interval behind gives us an observable signal of the second startup tick.
            var reloaded = JsonNode.Parse(File.ReadAllText(path))!;
            reloaded["edenDistrict"]!["quarryTick"] = seconds / 300 - 1;
            File.WriteAllText(path, reloaded.ToJsonString());
            using (var factory = StartTicker(path, clock))
            using (var client = factory.CreateClient())
            {
                var saved = await WaitForWorkshopTick(path, seconds / 1800, seconds / 300);
                Assert.Equal(1, saved["workshopJobsCompleted"]!.GetValue<long>());
                Assert.Equal(2, saved["oreStock"]!.GetValue<int>());
                Assert.Equal(1, saved["alloyStock"]!.GetValue<int>());
            }
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task CorporateRegistry_CreatesUniqueOrganizationAndRestrictsReadsToMembers()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-corporate-{Guid.NewGuid():N}.json");
        try
        {
            using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting("Storage:Path", path);
                builder.UseSetting("Auth:Mode", "nickname");
            });
            using var owner = factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost")
            });

            using var unauthenticated = await owner.GetAsync("/organizations");
            Assert.Equal(HttpStatusCode.Unauthorized, unauthenticated.StatusCode);

            using var registration = await owner.PostAsJsonAsync("/auth/alpha/register", new
            {
                nickname = "CorporateFounder",
                deviceKey = new string('B', 43)
            });
            Assert.Equal(HttpStatusCode.OK, registration.StatusCode);
            var session = await registration.Content.ReadFromJsonAsync<AlphaSession>();
            Assert.NotNull(session);
            owner.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);

            using var created = await owner.PostAsJsonAsync("/organizations",
                new OrganizationDraft("Asterion Industries", "industrial", "New Eden / Asterion"));
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var payload = await created.Content.ReadFromJsonAsync<JsonObject>();
            var organization = payload?["organization"] as JsonObject;
            Assert.NotNull(organization);
            Guid organizationId = organization["id"]!.GetValue<Guid>();
            Assert.Equal("Asterion Industries", organization["name"]!.GetValue<string>());
            Assert.Equal("industrial", organization["specialization"]!.GetValue<string>());
            Assert.Equal(1L, organization["revision"]!.GetValue<long>());
            var members = organization["members"]!.AsArray();
            Assert.Single(members);
            Assert.Equal("owner", members[0]!["role"]!.GetValue<string>());

            using var duplicate = await owner.PostAsJsonAsync("/organizations",
                new OrganizationDraft("ASTERION INDUSTRIES", "industrial", "New Eden / Asterion"));
            Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

            var listed = await owner.GetFromJsonAsync<JsonObject>("/organizations");
            Assert.Single(listed!["organizations"]!.AsArray());

            using var other = factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost")
            });
            using var otherRegistration = await other.PostAsJsonAsync("/auth/alpha/register", new
            {
                nickname = "OtherPilot",
                deviceKey = new string('C', 43)
            });
            Assert.Equal(HttpStatusCode.OK, otherRegistration.StatusCode);
            var otherSession = await otherRegistration.Content.ReadFromJsonAsync<AlphaSession>();
            Assert.NotNull(otherSession);
            other.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", otherSession.Token);
            using var hidden = await other.GetAsync($"/organizations/{organizationId}");
            Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    private static WebApplicationFactory<Program> StartTicker(string path, TestClock clock) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Storage:Path", path);
            builder.UseSetting("Auth:Mode", "nickname");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);
            });
        });

    private static async Task<JsonNode> WaitForWorkshopTick(string path, long workshopTick, long? quarryTick = null)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(24));
        while (true)
        {
            // AccountStore replaces the file atomically. Allow replacement while opening the current snapshot.
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                var district = JsonNode.Parse(stream)!["edenDistrict"]!;
                long? savedWorkshopTick = district["workshopTick"]?.GetValue<long>();
                long? savedQuarryTick = district["quarryTick"]?.GetValue<long>();
                if (savedWorkshopTick == workshopTick &&
                    (quarryTick is null || savedQuarryTick == quarryTick))
                    return district;
            }
            await Task.Delay(20, timeout.Token);
        }
    }

    private sealed class TestClock(DateTimeOffset initial) : TimeProvider
    {
        private long ticks = initial.UtcTicks;

        public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref ticks), TimeSpan.Zero);

        public void SetUtcNow(DateTimeOffset now) => Interlocked.Exchange(ref ticks, now.UtcTicks);
    }

    private static async Task<EdenEnvelope> PostOrder(HttpClient client, Guid characterId, long revision,
        string site, string action, int price = -1)
    {
        using var response = await client.PostAsJsonAsync($"/characters/{characterId}/new-eden",
            new EdenOrder(site, action, revision, price));
        if (response.StatusCode != HttpStatusCode.OK)
            Assert.Fail($"{site}/{action} (submitted revision {revision}): expected HTTP 200, "
                + $"received {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");

        var result = await response.Content.ReadFromJsonAsync<EdenEnvelope>();
        Assert.NotNull(result);
        Assert.Equal(revision + 1, result.State.Revision);
        return result;
    }

    private static async Task AssertOrderConflict(HttpClient client, Guid characterId, EdenOrder order,
        string expectedError, EdenSnapshot expectedState)
    {
        using var response = await client.PostAsJsonAsync($"/characters/{characterId}/new-eden", order);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var rejected = await response.Content.ReadFromJsonAsync<EdenEnvelope>();
        Assert.NotNull(rejected);
        Assert.Equal(expectedError, rejected.Error);
        Assert.Equal(expectedState, rejected.State);
    }

    private sealed record EdenEnvelope(EdenSnapshot State, string? Error = null);
}
