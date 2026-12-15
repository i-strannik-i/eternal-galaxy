namespace EternalGalaxy.Server;

public sealed class NewEdenIndustryOptions
{
    public NewEdenDepositOptions[] Deposits { get; set; } = [];
    public int DailyExtractionLimitPu { get; set; }
}

public sealed class NewEdenDepositOptions
{
    public string DepositId { get; set; } = "";
    public string OreItemId { get; set; } = "";
    public string RegionId { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int InitialReservePu { get; set; }
    public bool Accessible { get; set; }
}

internal sealed record NewEdenDeposit(string DepositId, string OreItemId, string RegionId,
    double Latitude, double Longitude, int InitialReservePu, int RemainingPu);
internal sealed record DepositView(NewEdenDeposit Deposit, bool Accessible);
internal sealed record NewEdenExtractionQuota(int UtcDay, int ExtractedPu);
internal sealed record NewEdenExtractRequest(Guid RequestId, string DepositId, int QuantityPu);
internal sealed record NewEdenProcessRequest(Guid RequestId, string RecipeId, string Version, int Batches);
internal sealed record NewEdenIndustryReceipt(string LocationId, IReadOnlyList<ProductionInput> Outputs,
    NewEdenDeposit? Deposit = null);
internal sealed record NewEdenProcessRecipe(string Id, string Version,
    IReadOnlyList<ProductionInput> Inputs, IReadOnlyList<ProductionInput> Outputs);

internal sealed class NewEdenIndustryState
{
    public Dictionary<string, NewEdenDeposit> Deposits { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<Guid, NewEdenExtractionQuota> ExtractionQuotas { get; set; } = [];
}

internal static class NewEdenIndustryCatalog
{
    private static readonly (string Ore, string Output, int Yield)[] Ores =
    [
        ("IRON", "METAL_IRON", 6),
        ("NICKEL", "METAL_NICKEL", 6),
        ("COPPER", "METAL_COPPER", 6),
        ("ALUMINUM", "METAL_ALUMINUM", 6),
        ("TITANIUM", "METAL_TITANIUM", 6),
        ("TUNGSTEN", "METAL_TUNGSTEN", 6),
        ("PLATINUM", "METAL_PLATINUM", 6),
        ("COBALT", "METAL_COBALT", 6),
        ("CHROMIUM", "METAL_CHROMIUM", 6),
        ("VANADIUM", "METAL_VANADIUM", 6),
        ("MAGNESIUM", "METAL_MAGNESIUM", 6),
        ("SILICON", "MAT_SILICON", 6),
        ("CARBON", "MAT_CARBON", 6),
        ("RARE_EARTH", "METAL_RARE_EARTH", 4),
        ("URANIUM", "MAT_URANIUM_CONCENTRATE", 5)
    ];

    internal static IReadOnlyList<NewEdenProcessRecipe> Recipes { get; } =
        Array.AsReadOnly<NewEdenProcessRecipe>(
        [
            .. Ores.Select(ore => new NewEdenProcessRecipe($"REFINE_ORE_{ore.Ore}", "1",
                [new($"ORE_{ore.Ore}", ResourceCategory.Ore, "PU", 10)],
                [Material(ore.Output, ore.Yield), Material("MAT_MINERAL_TAILINGS", 10 - ore.Yield)])),
            Alloy("STRUCTURAL_STEEL", Material("METAL_IRON", 98), Material("MAT_CARBON", 2)),
            Alloy("HIGH_STRENGTH_STEEL", Material("METAL_IRON", 90), Material("METAL_NICKEL", 5),
                Material("METAL_CHROMIUM", 3), Material("MAT_CARBON", 2)),
            Alloy("NICKEL_SUPER", Material("METAL_NICKEL", 65), Material("METAL_CHROMIUM", 20),
                Material("METAL_COBALT", 10), Material("METAL_TUNGSTEN", 5)),
            Alloy("TITANIUM_AERO", Material("METAL_TITANIUM", 90), Material("METAL_ALUMINUM", 6),
                Material("METAL_VANADIUM", 4)),
            Alloy("ALUMINUM_LIGHT", Material("METAL_ALUMINUM", 94), Material("METAL_MAGNESIUM", 4),
                Material("MAT_SILICON", 2))
        ]);

    internal static bool IsOre(string itemId) => Ores.Any(ore => itemId == $"ORE_{ore.Ore}");

    private static NewEdenProcessRecipe Alloy(string id, params ProductionInput[] inputs) =>
        new($"SMELT_ALLOY_{id}", "1", Array.AsReadOnly(inputs),
            [new($"ALLOY_{id}", ResourceCategory.Alloy, "PU", 100)]);

    private static ProductionInput Material(string itemId, int quantity) =>
        new(itemId, itemId.StartsWith("METAL_", StringComparison.Ordinal)
            ? ResourceCategory.Metal : ResourceCategory.Material, "PU", quantity);
}
