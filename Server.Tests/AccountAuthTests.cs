using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class AccountAuthTests
{
    [Fact]
    public async Task PasswordRegistrationLoginAndRememberMeRefreshAreSecureAndRotating()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-auth-{Guid.NewGuid():N}.json");
        try
        {
            using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting("Storage:Path", path);
                builder.UseSetting("Auth:Mode", "nickname");
            });
            using var client = factory.CreateClient();

            using var registration = await client.PostAsJsonAsync("/auth/register", new
            {
                login = "Pilot_01",
                password = "CorrectHorse9Battery",
                rememberMe = true
            });
            Assert.Equal(HttpStatusCode.OK, registration.StatusCode);
            using JsonDocument first = JsonDocument.Parse(await registration.Content.ReadAsStringAsync());
            string access = first.RootElement.GetProperty("accessToken").GetString()!;
            string refresh = first.RootElement.GetProperty("refreshToken").GetString()!;
            Assert.Equal("Pilot_01", first.RootElement.GetProperty("login").GetString());
            Assert.NotEqual("CorrectHorse9Battery", access);
            Assert.NotEqual("CorrectHorse9Battery", refresh);

            string persisted = await File.ReadAllTextAsync(path);
            Assert.DoesNotContain("CorrectHorse9Battery", persisted);
            Assert.DoesNotContain(refresh, persisted);
            Assert.Contains("passwordAccounts", persisted);

            using var duplicate = await client.PostAsJsonAsync("/auth/register", new
            {
                login = "pilot_01",
                password = "AnotherPassword9",
                rememberMe = false
            });
            Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

            using var badLogin = await client.PostAsJsonAsync("/auth/login", new
            {
                login = "PILOT_01",
                password = "WrongPassword9",
                rememberMe = true
            });
            Assert.Equal(HttpStatusCode.Unauthorized, badLogin.StatusCode);

            using var login = await client.PostAsJsonAsync("/auth/login", new
            {
                login = "pilot_01",
                password = "CorrectHorse9Battery",
                rememberMe = true
            });
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);

            using var refreshResponse = await client.PostAsJsonAsync("/auth/refresh",
                new { refreshToken = refresh });
            Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
            using JsonDocument rotated = JsonDocument.Parse(await refreshResponse.Content.ReadAsStringAsync());
            string newRefresh = rotated.RootElement.GetProperty("refreshToken").GetString()!;
            Assert.NotEqual(refresh, newRefresh);

            using var replay = await client.PostAsJsonAsync("/auth/refresh",
                new { refreshToken = refresh });
            Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", access);
            using var revoke = await client.PostAsync("/auth/logout-all", null);
            Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);

            using var revokedRefresh = await client.PostAsJsonAsync("/auth/refresh",
                new { refreshToken = newRefresh });
            Assert.Equal(HttpStatusCode.Unauthorized, revokedRefresh.StatusCode);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Theory]
    [InlineData("ab", "short")]
    [InlineData("ab", "NoDigitsInThisPassword")]
    [InlineData("ab", "NoLetters123456")]
    public async Task RegistrationRejectsInvalidLoginOrPassword(string login, string password)
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-auth-invalid-{Guid.NewGuid():N}.json");
        try
        {
            using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting("Storage:Path", path);
                builder.UseSetting("Auth:Mode", "nickname");
            });
            using var client = factory.CreateClient();
            using var response = await client.PostAsJsonAsync("/auth/register",
                new { login, password, rememberMe = false });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
