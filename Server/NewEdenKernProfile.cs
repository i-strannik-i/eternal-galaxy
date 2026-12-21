using System.Text.Json;

namespace EternalGalaxy.Server;

internal sealed record NewEdenKernProfile(NewEdenIndustryOptions Industry, ProductionSiteOptions Site,
    MeridianTypedCargoOptions Cargo, BlueprintOfferOptions StarterBlueprint)
{
    internal IEnumerable<BlueprintOfferOptions> BlueprintOffers()
    {
        yield return StarterBlueprint;
        // The yard uses the canonical consumable component plans. Stock here consists only of plans.
        foreach (string componentId in ShipProductionCatalog.ComponentIds)
            yield return new BlueprintOfferOptions
            {
                OfferId = "NE_PLAN_" + componentId,
                BlueprintId = "BP_" + componentId,
                Version = "0.1",
                PriceCredits = 1,
                InitialStock = 100,
                MaximumStock = 100,
                RestockAmount = 20,
                RestockSeconds = 60
            };
    }

    internal static NewEdenKernProfile Load()
    {
        using var stream = typeof(NewEdenKernProfile).Assembly.GetManifestResourceStream(
            "EternalGalaxy.Server.Data.new_eden_kern_alpha_rc.json")
            ?? throw new InvalidOperationException("New Eden Kern industry profile is missing.");
        var profile = JsonSerializer.Deserialize<NewEdenKernProfile>(stream);
        return profile is { Industry.Deposits.Length: > 0, Site.SiteId: ShipProductionCatalog.NewEden,
            StarterBlueprint.OfferId.Length: > 0 }
            ? profile : throw new InvalidOperationException("New Eden Kern industry profile is incomplete.");
    }
}
