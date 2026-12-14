using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EternalGalaxy.Server;

// Startup-owned configuration. Empty defaults deliberately create no berth slots and
// assign no warehouse capacity until the operator supplies approved values.
internal sealed class MeridianBootstrapOptions
{
    public List<MeridianBerthBootstrapOptions> Berths { get; set; } = [];
    public MeridianWarehouseBootstrapOptions Warehouse { get; set; } = new();
}

internal sealed class MeridianBerthBootstrapOptions
{
    public string Id { get; set; } = "";
    public string Zone { get; set; } = "";
    public List<string> AcceptedShipClasses { get; set; } = [];
    public bool Operational { get; set; } = true;
}

internal sealed class MeridianWarehouseBootstrapOptions
{
    public int? OreCapacity { get; set; }
}

internal sealed record MeridianBootstrapSnapshot(
    int SchemaVersion,
    int ConfiguredBerths,
    int AvailableBerths,
    int OutOfServiceBerths,
    int? OreWarehouseCapacity,
    string? ManifestFingerprint,
    DateTimeOffset? LastAppliedAt);

internal static class MeridianBootstrap
{
    internal const int CurrentSchemaVersion = 1;

    internal static string? Validate(MeridianBootstrapOptions options)
    {
        if (options.Berths is null || options.Warehouse is null)
            return "invalid-meridian-bootstrap";

        if (options.Warehouse.OreCapacity is <= 0)
            return "invalid-meridian-warehouse-capacity";

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (MeridianBerthBootstrapOptions berth in options.Berths)
        {
            if (berth is null || string.IsNullOrWhiteSpace(berth.Id)
                || berth.Id.Length > 96
                || berth.Id.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_')
                || string.IsNullOrWhiteSpace(berth.Zone))
                return "invalid-berth-definition";

            string id = berth.Id.Trim();
            if (!ids.Add(id))
                return "duplicate-berth-id";

            string zone = berth.Zone.Trim().ToUpperInvariant();
            if (zone is not ("SMALL_MEDIUM" or "LARGE" or "HEAVY" or "CARGO_INDUSTRIAL"))
                return "invalid-berth-zone";

            if (berth.AcceptedShipClasses is null || berth.AcceptedShipClasses.Count == 0)
                return "invalid-berth-classes";

            string[] classes = berth.AcceptedShipClasses
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim().ToUpperInvariant())
                .ToArray();
            if (classes.Length == 0 || classes.Distinct(StringComparer.Ordinal).Count() != classes.Length
                || classes.Any(x => !MeridianShipClassCatalog.TryGet(x, out _)))
                return "invalid-berth-classes";

            if (classes.Any(classId =>
                MeridianShipClassCatalog.GetRequired(classId).StationZone != zone))
                return "invalid-berth-zone";
        }

        return null;
    }

    internal static string Fingerprint(MeridianBootstrapOptions options)
    {
        var canonical = new
        {
            SchemaVersion = CurrentSchemaVersion,
            Berths = options.Berths
                .Select(x => new
                {
                    Id = x.Id.Trim(),
                    Zone = x.Zone.Trim().ToUpperInvariant(),
                    AcceptedShipClasses = x.AcceptedShipClasses
                        .Select(c => c.Trim().ToUpperInvariant())
                        .OrderBy(c => c, StringComparer.Ordinal).ToArray(),
                    x.Operational
                })
                .OrderBy(x => x.Id, StringComparer.Ordinal).ToArray(),
            OreCapacity = options.Warehouse.OreCapacity
        };
        return Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(JsonSerializer.Serialize(canonical))));
    }
}

internal sealed class MeridianBootstrapState
{
    public int SchemaVersion { get; set; }
    public string? ManifestFingerprint { get; set; }
    public int? ConfiguredOreWarehouseCapacity { get; set; }
    public DateTimeOffset? LastAppliedAt { get; set; }
}
