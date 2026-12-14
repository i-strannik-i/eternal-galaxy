namespace EternalGalaxy.Server;

internal sealed class MeridianNpcFleetBootstrapOptions
{
    public List<MeridianNpcVesselBootstrapOptions> Vessels { get; set; } = [];
}

internal sealed class MeridianNpcVesselBootstrapOptions
{
    public Guid ShipId { get; set; }
    public string OwnerNpcId { get; set; } = "";
    public string ClassId { get; set; } = "";
    public string LocationId { get; set; } = "";
}

internal static class MeridianNpcFleetBootstrap
{
    internal static int Apply(MeridianNpcFleetBootstrapOptions options, AccountStore store, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(store);

        var entries = options.Vessels ?? [];
        var ids = new HashSet<Guid>();
        foreach (var entry in entries)
        {
            if (entry is null || entry.ShipId == Guid.Empty || !ids.Add(entry.ShipId))
                throw new InvalidOperationException("Meridian NPC fleet configuration contains an empty or duplicate ship ID.");
            if (string.IsNullOrWhiteSpace(entry.OwnerNpcId) || entry.OwnerNpcId.Length > 96)
                throw new InvalidOperationException($"Meridian NPC vessel {entry.ShipId} has an invalid NPC owner ID.");
            if (!MeridianShipClassCatalog.TryGet(entry.ClassId, out _))
                throw new InvalidOperationException($"Meridian NPC vessel {entry.ShipId} has an unsupported ship class.");
            if (string.IsNullOrWhiteSpace(entry.LocationId) || entry.LocationId.Length > 128)
                throw new InvalidOperationException($"Meridian NPC vessel {entry.ShipId} has an invalid initial location ID.");
        }

        int created = 0;
        foreach (var entry in entries.OrderBy(x => x.ShipId))
        {
            var existing = store.GetMeridianNpcVesselFromTrustedSystem(entry.ShipId);
            if (existing is not null)
            {
                if (!string.Equals(existing.OwnerNpcId, entry.OwnerNpcId.Trim(), StringComparison.Ordinal)
                    || !string.Equals(existing.ClassId, entry.ClassId.Trim().ToUpperInvariant(), StringComparison.Ordinal)
                    || !string.Equals(existing.MissionId, "ROUND_TRIP", StringComparison.Ordinal))
                    throw new InvalidOperationException(
                        $"Meridian NPC vessel {entry.ShipId} already exists with a conflicting owner, class or mission.");
                continue;
            }

            var result = store.ProvisionMeridianNpcVesselFromTrustedSystem(
                entry.OwnerNpcId, entry.ShipId, entry.ClassId, entry.LocationId, "ROUND_TRIP", now);
            if (result.Error is not null)
                throw new InvalidOperationException(
                    $"Could not provision Meridian NPC vessel {entry.ShipId}: {result.Error}.");
            created++;
        }
        return created;
    }
}
