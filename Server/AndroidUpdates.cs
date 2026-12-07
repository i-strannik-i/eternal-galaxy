using System.Text.Json;

namespace EternalGalaxy.Server;

internal static class AndroidUpdates
{
    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "updates");
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private sealed record Release(int VersionCode);

    public static void Map(WebApplication app)
    {
        app.MapGet("/client/update", () =>
        {
            try
            {
                using var file = File.Open(Path.Combine(Folder, "android.json"), FileMode.Open, FileAccess.Read,
                    FileShare.Read | FileShare.Delete);
                if (file.Length > 1024)
                    return Results.NoContent();
                Release? release = JsonSerializer.Deserialize<Release>(file, Json);
                if (release is { VersionCode: >= 3 })
                    return Results.Ok(release);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { }
            return Results.NoContent();
        });
    }
}
