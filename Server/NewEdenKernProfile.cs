using System.Text.Json;

namespace EternalGalaxy.Server;

internal sealed record NewEdenKernProfile(NewEdenIndustryOptions Industry, ProductionSiteOptions Site,
    MeridianTypedCargoOptions Cargo)
{
    internal static NewEdenKernProfile Load()
    {
        using var stream = typeof(NewEdenKernProfile).Assembly.GetManifestResourceStream(
            "EternalGalaxy.Server.Data.new_eden_kern_alpha_rc.json")
            ?? throw new InvalidOperationException("New Eden Kern industry profile is missing.");
        var profile = JsonSerializer.Deserialize<NewEdenKernProfile>(stream);
        return profile is { Industry.Deposits.Length: > 0, Site.SiteId: ShipProductionCatalog.NewEden }
            ? profile : throw new InvalidOperationException("New Eden Kern industry profile is incomplete.");
    }
}
