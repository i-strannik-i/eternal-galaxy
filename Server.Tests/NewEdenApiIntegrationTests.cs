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
using Xunit.Abstractions;
using System.Text.Json;

namespace EternalGalaxy.Server.Tests;

public sealed class NewEdenApiIntegrationTests(ITestOutputHelper evidence)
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

    [Fact]
    public async Task ArrivalWorldReplicatesMovementAndShipActionsWithIsolationAndReconnect()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eg-world-http-{Guid.NewGuid():N}.json");
        try
        {
            var now = DateTimeOffset.UtcNow;
            var clock = new TestClock(now);
            using var factory = StartTicker(path, clock);
            using var a = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
            using var b = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
            using var anonymous = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
            Guid alice = await Register(a, "Alice Pilot");
            Guid bob = await Register(b, "Bob Pilot");
            Guid streamA = Guid.NewGuid(), streamB = Guid.NewGuid();
            var initial = new WorldReplication.Input(streamA, 1, 29, 34, 180, true);
            await Status(anonymous, alice, initial, HttpStatusCode.Unauthorized);
            await Status(b, alice, initial, HttpStatusCode.NotFound);
            await Status(b, bob, new
            {
                stream = streamB, sequence = 1, x = 0, z = -13, yaw = 180, visible = true, entityId = alice
            }, HttpStatusCode.BadRequest);

            var joinedA = await Exchange(a, alice, initial);
            Assert.Equal((0f, -13f), (joinedA.Self.X, joinedA.Self.Z));
            var joinedB = await Exchange(b, bob, new(streamB, 1, 0, -13, 180, true));
            Assert.Equal(alice, Assert.Single(joinedB.Players).Id);
            clock.SetUtcNow(now.AddMilliseconds(500));
            var walkingA = await Exchange(a, alice, new(streamA, 2, 20, -13, 90, true));
            Assert.InRange(walkingA.Self.X, 2.69f, 2.71f);
            Assert.Equal(90, walkingA.Self.Yaw);
            Assert.Equal(bob, Assert.Single(walkingA.Players).Id);
            var duplicate = await Exchange(a, alice, new(streamA, 2, -20, -13, 270, true));
            Assert.Equal(walkingA.Self, duplicate.Self);
            var older = await Exchange(a, alice, new(streamA, 1, -20, -13, 270, true));
            Assert.Equal(walkingA.Self, older.Self);

            using var claim = await a.PostAsJsonAsync($"/characters/{alice}/kern/claim", new { });
            claim.EnsureSuccessStatusCode();
            var issued = await claim.Content.ReadFromJsonAsync<KernApiResponse>();
            using var dispatch = await a.PostAsJsonAsync($"/characters/{alice}/kern/dispatch",
                new KernDispatchRequest(Guid.NewGuid(), "MERIDIAN_APPROACH", false));
            dispatch.EnsureSuccessStatusCode();
            using var foreignDispatch = await b.PostAsJsonAsync($"/characters/{alice}/kern/dispatch",
                new KernDispatchRequest(Guid.NewGuid(), "MERIDIAN_APPROACH", false));
            Assert.Equal(HttpStatusCode.BadRequest, foreignDispatch.StatusCode);
            clock.SetUtcNow(now.AddSeconds(1));
            var together = await Task.WhenAll(
                Exchange(a, alice, new(streamA, 3, 5, -13, 90, false)),
                Exchange(b, bob, new(streamB, 2, 0, -13, 180, true)));
            Assert.Equal(3, together[0].Sequence);
            Assert.Equal(2, together[1].Sequence);
            var seesShip = await Exchange(b, bob, new(streamB, 3, 0, -13, 180, true));
            var ship = Assert.Single(seesShip.Ships);
            Assert.Equal(issued!.State.ShipId, ship.Id);
            Assert.Equal(alice, ship.OwnerId);
            Assert.Equal("TRANSIT", ship.LocationKind);
            Assert.Empty(seesShip.Players);

            var competing = Guid.NewGuid();
            await Status(a, alice, new WorldReplication.Input(competing, 1, 0, -13, 0, true), HttpStatusCode.Conflict);

            WorldReplication.Frame outside = seesShip;
            for (int step = 1; step <= 11; step++)
            {
                clock.SetUtcNow(now.AddSeconds(1 + step * 0.5));
                await Exchange(a, alice, new(streamA, 3 + step, 2.7f, -13, 90, true));
                outside = await Exchange(b, bob, new(streamB, 3 + step, -29, -13, 270, true));
            }
            Assert.Empty(outside.Ships);
            Assert.Empty(outside.Players);

            // Polling stops for Bob. Alice remains active and observes the replacement stream after reconnect.
            clock.SetUtcNow(now.AddSeconds(10));
            await Exchange(a, alice, new(streamA, 15, 2.7f, -13, 90, true));
            clock.SetUtcNow(now.AddSeconds(14.5));
            var beforeReconnect = await Exchange(a, alice, new(streamA, 16, 2.7f, -13, 90, true));
            Assert.Empty(beforeReconnect.Players);
            Guid reconnect = Guid.NewGuid();
            var rejoined = await Exchange(b, bob, new(reconnect, 1, -29, 34, 0, true));
            Assert.Equal(bob, rejoined.Self.Id);
            Assert.Equal((0f, -13f), (rejoined.Self.X, rejoined.Self.Z));
            Assert.Equal(alice, Assert.Single(rejoined.Players).Id);
            Assert.Equal(ship.Id, Assert.Single(rejoined.Ships).Id);

            using var logout = await a.PostAsync("/auth/logout", null);
            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
            await Status(a, alice, initial, HttpStatusCode.Unauthorized);
            var afterLogout = await Exchange(b, bob, new(reconnect, 2, 0, -13, 0, true));
            Assert.Empty(afterLogout.Players);
            Assert.Empty(afterLogout.Ships);
            evidence.WriteLine("RC62_WORLD " + JsonSerializer.Serialize(new
            {
                joined = joinedB, walking = walkingA, visibleShip = seesShip, outside, rejoined, afterLogout
            }, new JsonSerializerOptions(JsonSerializerDefaults.Web)));

        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }

        static async Task<Guid> Register(HttpClient client, string name)
        {
            using var login = await client.PostAsJsonAsync("/auth/alpha/register",
                new AlphaRegistration(name, Tokens.Create()));
            Assert.True(login.IsSuccessStatusCode, await login.Content.ReadAsStringAsync());
            var session = await login.Content.ReadFromJsonAsync<AlphaSession>();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session!.Token);
            using var response = await client.PostAsJsonAsync("/characters", new CharacterDraft(name, false, 0, 0, 0));
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<Character>())!.Id;
        }

        static async Task Status(HttpClient client, Guid character, object input, HttpStatusCode expected)
        {
            using var result = await client.PostAsJsonAsync($"/characters/{character}/world/arrival", input);
            Assert.Equal(expected, result.StatusCode);
        }

        static async Task<WorldReplication.Frame> Exchange(HttpClient client, Guid character, WorldReplication.Input input)
        {
            using var result = await client.PostAsJsonAsync($"/characters/{character}/world/arrival", input);
            result.EnsureSuccessStatusCode();
            return (await result.Content.ReadFromJsonAsync<WorldReplication.Frame>())!;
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
            var assembly = typeof(Program).Assembly;
            string buildId = assembly.ManifestModule.ModuleVersionId.ToString("N")[..12];
            Assert.Equal($"{assembly.GetName().Version!.ToString(3)}+{buildId}", status?["serverVersion"]?.GetValue<string>());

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

    [Fact]
    public async Task NewEdenCampaignProgress_IsAuthenticatedMonotonicAndSurvivesRestart()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eg-new-eden-campaign-{Guid.NewGuid():N}.json");
        var clock = new TestClock(DateTimeOffset.UtcNow);
        try
        {
            Guid character;
            string deviceKey = Tokens.Create();
            using (var factory = StartTicker(path, clock))
            using (var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") }))
            {
                using var anonymous = await client.GetAsync($"/characters/{Guid.NewGuid()}/campaign/new-eden");
                Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

                using var registration = await client.PostAsJsonAsync("/auth/alpha/register",
                    new AlphaRegistration("CampaignPilot", deviceKey));
                registration.EnsureSuccessStatusCode();
                var session = await registration.Content.ReadFromJsonAsync<AlphaSession>();
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session!.Token);
                using var created = await client.PostAsJsonAsync("/characters",
                    new CharacterDraft("CampaignPilot", false, 0, 0, 0));
                created.EnsureSuccessStatusCode();
                character = (await created.Content.ReadFromJsonAsync<Character>())!.Id;
                string route = $"/characters/{character}/campaign/new-eden";
                var initial = await client.GetFromJsonAsync<JsonObject>(route);
                Assert.Equal(0, initial!["state"]!["progress"]!.GetValue<int>());

                async Task Save(int progress, HttpStatusCode expected)
                {
                    using var response = await client.PostAsJsonAsync(route, new NewEdenQuestProgressRequest(progress));
                    Assert.Equal(expected, response.StatusCode);
                }

                await Save(8, HttpStatusCode.OK);   // First Signal handed off to Lev.
                await Save(24, HttpStatusCode.Conflict); // Cannot skip the second mission.
                await Save(16, HttpStatusCode.OK);
                await Save(24, HttpStatusCode.OK);
                await Save(32, HttpStatusCode.OK);  // Start collecting samples.
                await Save(33, HttpStatusCode.OK);
                await Save(35, HttpStatusCode.OK);
                await Save(47, HttpStatusCode.OK);  // Third sample and report stage.
                await Save(55, HttpStatusCode.OK);  // Lev directs the player to the Academy.
                await Save(71, HttpStatusCode.Conflict); // No lesson credit before enrollment.
                await Save(63, HttpStatusCode.OK);  // Enrolled through Taya.
                await Save(55, HttpStatusCode.Conflict); // Progress cannot be rolled back.
                await Save(64, HttpStatusCode.BadRequest); // Invalid stage encoding.
                await Save(79, HttpStatusCode.Conflict); // Cannot skip the first lesson.
                foreach (int lesson in new[] { 71, 79, 87, 95, 103 })
                    await Save(lesson, HttpStatusCode.OK);
                var preDebrief = await client.GetFromJsonAsync<JsonObject>(route);
                Assert.False(preDebrief!["state"]!["pilotQualified"]!.GetValue<bool>());
                await Save(119, HttpStatusCode.Conflict); // Cannot return the Cadet before the debrief.
                await Save(111, HttpStatusCode.OK); // Debrief grants the qualification.
                await Save(111, HttpStatusCode.OK); // Retrying keeps the same qualification.
                await Save(119, HttpStatusCode.OK);
                using var outOfRange = await client.PostAsync(route + "/contract/accept", null);
                Assert.Equal(HttpStatusCode.Conflict, outOfRange.StatusCode);
                await WalkToTerminal(client, character, clock, 12.8f, -16.7f);
                using var accepted = await client.PostAsync(route + "/contract/accept", null);
                accepted.EnsureSuccessStatusCode();
                var acceptedState = await accepted.Content.ReadFromJsonAsync<JsonObject>();
                Assert.NotNull(acceptedState!["state"]!["contract"]!["contractId"]);
                Assert.Null(acceptedState["state"]!["contract"]!["receiptId"]);
            }

            using (var restarted = StartTicker(path, clock))
            using (var client = restarted.CreateClient(new() { BaseAddress = new Uri("https://localhost") }))
            {
                using var login = await client.PostAsJsonAsync("/auth/alpha/register",
                    new AlphaRegistration("CampaignPilot", deviceKey));
                login.EnsureSuccessStatusCode();
                var session = await login.Content.ReadFromJsonAsync<AlphaSession>();
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session!.Token);
                var restored = await client.GetFromJsonAsync<JsonObject>($"/characters/{character}/campaign/new-eden");
                Assert.Equal(119, restored!["state"]!["progress"]!.GetValue<int>());
                Assert.True(restored["state"]!["pilotQualified"]!.GetValue<bool>());
                Assert.True(restored["state"]!["cadetReturned"]!.GetValue<bool>());
                Assert.NotNull(restored["state"]!["contract"]!["contractId"]);
                Assert.Null(restored["state"]!["contract"]!["receiptId"]);

                await WalkToTerminal(client, character, clock, 11.9f, 0.44f);
                string route = $"/characters/{character}/campaign/new-eden/contract/deliver";
                var before = (await client.GetFromJsonAsync<EdenEnvelope>($"/characters/{character}/new-eden"))!.State;
                using var paid = await client.PostAsync(route, null);
                paid.EnsureSuccessStatusCode();
                var settled = (await paid.Content.ReadFromJsonAsync<JsonObject>())!["state"]!["contract"]!;
                using var retry = await client.PostAsync(route, null);
                retry.EnsureSuccessStatusCode();
                var repeated = (await retry.Content.ReadFromJsonAsync<JsonObject>())!["state"]!["contract"]!;
                Assert.Equal(settled["receiptId"]!.GetValue<Guid>(), repeated["receiptId"]!.GetValue<Guid>());
                var after = (await client.GetFromJsonAsync<EdenEnvelope>($"/characters/{character}/new-eden"))!.State;
                int reward = settled["rewardCredits"]!.GetValue<int>();
                Assert.Equal(before.Credits + reward, after.Credits);
                Assert.Equal(before.Treasury - reward, after.Treasury);
            }
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    private static async Task WalkToTerminal(HttpClient client, Guid character, TestClock clock, float x, float z)
    {
        Guid stream = Guid.NewGuid();
        for (int sequence = 1; sequence <= 10; sequence++)
        {
            clock.SetUtcNow(clock.GetUtcNow().AddMilliseconds(500));
            using var response = await client.PostAsJsonAsync($"/characters/{character}/world/arrival",
                new WorldReplication.Input(stream, sequence, x, z, 0, true));
            response.EnsureSuccessStatusCode();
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
