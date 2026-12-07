using System.Text.Json;

namespace EternalGalaxy.Server;

internal static class AndroidUpdates
{
    private const int MaxApkBytes = 300 * 1024 * 1024;
    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "updates");
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private sealed record Release(int VersionCode, string? Sha256, long Size);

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
                {
                    if (release is { Size: > 0 and <= MaxApkBytes } && ValidHash(release.Sha256) &&
                        File.Exists(PackagePath(release.Sha256!)) && new FileInfo(PackagePath(release.Sha256!)).Length == release.Size)
                        return Results.Ok(release);
                    return Results.Ok(new { release.VersionCode });
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { }
            return Results.NoContent();
        });
        app.MapGet("/client/update/{hash}", (string hash) => ValidHash(hash) && File.Exists(PackagePath(hash))
            ? Results.File(PackagePath(hash), "application/vnd.android.package-archive") : Results.NotFound());
    }

    private static string PackagePath(string hash) => Path.Combine(Folder, hash + ".apk");

    private static bool ValidHash(string? value) => value is { Length: 64 } &&
        !value.AsSpan().ContainsAnyExcept("0123456789abcdef");
}
