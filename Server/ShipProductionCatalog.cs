namespace EternalGalaxy.Server;

internal sealed record ProductionInput(string ItemId, ResourceCategory Category, string Unit, int Quantity);
internal sealed record ProductionBlueprint(string BlueprintId, string Version, string VariantId,
    string ClassId, string SiteId, IReadOnlyList<ProductionInput> Inputs,
    int? GeneralCargoM3 = null, int? IndustrialCargoM3 = null);

internal static class ShipProductionCatalog
{
    internal const string NewEden = "NEW_EDEN";
    internal const string Meridian = "MERIDIAN";

    private static readonly string[] HullComponents =
        ["HULL_FRAME", "THRUSTER", "POWER_CORE", "AVIONICS", "ARMOR_PANEL"];

    private static readonly Dictionary<string, int[]> Hulls = new(StringComparer.Ordinal)
    {
        ["FRIGATE"] = [8, 4, 2, 1, 4],
        ["MINER"] = [12, 5, 3, 2, 6],
        ["TRANSPORTER"] = [16, 6, 3, 2, 8],
        ["INDUSTRIAL"] = [30, 8, 5, 2, 16],
        ["KBT"] = [60, 12, 8, 4, 32],
        ["EXPLORER"] = [12, 5, 3, 3, 6],
        ["ENGINEERING"] = [18, 6, 4, 2, 10]
    };

    // BOM 0.2. Each recipe produces one finished component.
    private static readonly Dictionary<string, ProductionInput[]> Recipes = new(StringComparer.Ordinal)
    {
        ["COMP_HULL_FRAME"] = [Material("ALLOY_STRUCTURAL_STEEL", 8), Material("ALLOY_HIGH_STRENGTH_STEEL", 2)],
        ["COMP_ARMOR_PANEL"] = [Material("ALLOY_TITANIUM_AERO", 6), Material("ALLOY_HIGH_STRENGTH_STEEL", 2)],
        ["COMP_THRUSTER"] = [Material("ALLOY_NICKEL_SUPER", 4), Material("METAL_COPPER", 2), Material("ALLOY_STRUCTURAL_STEEL", 1)],
        ["COMP_POWER_CORE"] = [Material("METAL_COPPER", 4), Material("METAL_RARE_EARTH", 2), Material("ALLOY_NICKEL_SUPER", 2)],
        ["COMP_AVIONICS"] = [Material("MAT_SILICON", 3), Material("METAL_COPPER", 2), Material("METAL_RARE_EARTH", 1)],
        ["COMP_CARGO_BAY"] = [Material("ALLOY_ALUMINUM_LIGHT", 5), Material("ALLOY_STRUCTURAL_STEEL", 3)],
        ["COMP_ORE_HOLD"] = [Material("ALLOY_STRUCTURAL_STEEL", 6), Material("ALLOY_HIGH_STRENGTH_STEEL", 2)],
        ["COMP_PRESSURE_TANK"] = [Material("ALLOY_NICKEL_SUPER", 5), Material("ALLOY_TITANIUM_AERO", 3)],
        ["COMP_GAS_PROCESSOR"] = [Material("ALLOY_NICKEL_SUPER", 4), Material("METAL_COPPER", 2), Material("METAL_PLATINUM", 2)],
        ["COMP_DRILL_RIG"] = [Material("ALLOY_HIGH_STRENGTH_STEEL", 5), Material("METAL_TUNGSTEN", 3), Material("METAL_COBALT", 1)],
        ["COMP_MINING_HEAD"] = [Material("METAL_TUNGSTEN", 4), Material("MAT_CARBON", 2), Material("METAL_COBALT", 1)],
        ["COMP_SENSOR_ARRAY"] = [Material("MAT_SILICON", 3), Material("METAL_RARE_EARTH", 2), Material("METAL_COPPER", 1)],
        ["COMP_LAB_MODULE"] = [Material("ALLOY_ALUMINUM_LIGHT", 4), Component("AVIONICS", 3), Component("SENSOR_ARRAY", 1)],
        ["COMP_SERVICE_TOOLING"] = [Material("ALLOY_STRUCTURAL_STEEL", 5), Material("METAL_TUNGSTEN", 2), Component("AVIONICS", 2)],
        ["COMP_COMMS_ARRAY"] = [Material("MAT_SILICON", 2), Material("METAL_RARE_EARTH", 2), Material("METAL_COPPER", 2)],
        ["COMP_CARGO_HANDLING"] = [Material("ALLOY_STRUCTURAL_STEEL", 4), Material("ALLOY_ALUMINUM_LIGHT", 3), Component("AVIONICS", 1)]
    };

    internal static IReadOnlyList<ProductionBlueprint> All { get; } = Array.AsReadOnly<ProductionBlueprint>(
    [
        // One universal transporter hull. Goods/ore/gas specialisation is supplied by
        // replaceable cargo modules, not by separate hull blueprints.
        Build("TRANSPORTER_GENERAL", "TRANSPORTER", ("CARGO_BAY", 4), ("CARGO_HANDLING", 2)),
        Build("INDUSTRIAL_HEAVY_CARGO", "INDUSTRIAL", ("CARGO_BAY", 8), ("CARGO_HANDLING", 4), ("ARMOR_PANEL", 4)),
        Build("KBT_BULK_CARRIER", "KBT", ("CARGO_BAY", 20), ("CARGO_HANDLING", 10), ("ARMOR_PANEL", 8)),
        Build("FRIGATE_PROSPECTOR", "FRIGATE", ("SENSOR_ARRAY", 2), ("DRILL_RIG", 1), ("MINING_HEAD", 1), ("LAB_MODULE", 1)),
        Build("MINER_STANDARD", "MINER", ("DRILL_RIG", 2), ("MINING_HEAD", 2), ("ORE_HOLD", 2), ("CARGO_HANDLING", 1)),
        Build("INDUSTRIAL_MINING_BARGE", "INDUSTRIAL", ("DRILL_RIG", 6), ("MINING_HEAD", 6), ("ORE_HOLD", 8), ("CARGO_HANDLING", 4)),
        Build("INDUSTRIAL_GAS_EXTRACTOR", "INDUSTRIAL", ("PRESSURE_TANK", 6), ("GAS_PROCESSOR", 4), ("SENSOR_ARRAY", 2), ("CARGO_HANDLING", 2)),
        Build("EXPLORER_GEOLOGIST", "EXPLORER", ("SENSOR_ARRAY", 4), ("LAB_MODULE", 2), ("COMMS_ARRAY", 1)),
        Build("ENGINEERING_SERVICE", "ENGINEERING", ("SERVICE_TOOLING", 4), ("LAB_MODULE", 1), ("CARGO_BAY", 2), ("CARGO_HANDLING", 1)),
        Build("KBT_FLEET_SUPPORT", "KBT", ("COMMS_ARRAY", 4), ("CARGO_BAY", 8), ("CARGO_HANDLING", 4), ("SENSOR_ARRAY", 2)),
        Build("INDUSTRIAL_KERN", "INDUSTRIAL", ("CARGO_BAY", 1), ("ORE_HOLD", 1), ("PRESSURE_TANK", 2),
            ("GAS_PROCESSOR", 1), ("DRILL_RIG", 1), ("MINING_HEAD", 1), ("SENSOR_ARRAY", 2), ("LAB_MODULE", 1),
            ("SERVICE_TOOLING", 2), ("COMMS_ARRAY", 1), ("CARGO_HANDLING", 2))
    ]);

    private static readonly Dictionary<(string, string), ProductionBlueprint> ByVersion =
        All.ToDictionary(x => (x.BlueprintId, x.Version));

    // Resolve deprecated specialised transporter blueprint IDs only for already-persisted
    // instances. They now build the canonical universal transporter; they are not current
    // catalogue entries and cannot be newly granted or offered.
    private static readonly Dictionary<(string, string), ProductionBlueprint> LegacyTransporterAliases = new()
    {
        [("BP_TRANSPORTER_ORE", "0.2")] = ByVersion[("BP_TRANSPORTER_GENERAL", "0.2")],
        [("BP_TRANSPORTER_GAS", "0.2")] = ByVersion[("BP_TRANSPORTER_GENERAL", "0.2")]
    };

    internal static ProductionBlueprint? Find(string? blueprintId, string? version)
    {
        var key = (blueprintId ?? "", version ?? "");
        return ByVersion.GetValueOrDefault(key) ?? LegacyTransporterAliases.GetValueOrDefault(key);
    }

    internal static bool IsCurrent(string? blueprintId, string? version) =>
        ByVersion.ContainsKey((blueprintId ?? "", version ?? ""));

    internal static IReadOnlyList<string> ComponentIds => Recipes.Keys.OrderBy(x => x, StringComparer.Ordinal).ToArray();

    internal static IReadOnlyList<string> MaterialIds => Recipes.Values.SelectMany(x => x)
        .Where(x => x.Category is ResourceCategory.Alloy or ResourceCategory.Metal or ResourceCategory.Material)
        .Select(x => x.ItemId).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();

    internal static ProductionInput[]? FindComponentRecipe(string componentId) =>
        Recipes.TryGetValue(componentId, out ProductionInput[]? recipe) ? recipe.ToArray() : null;

    // Upstream planning only. The shipyard always reserves the finished EA inputs.
    internal static ProductionInput[] ExpandComponentInputs(ProductionBlueprint blueprint) =>
        Combine(blueprint.Inputs.SelectMany(Expand));

    private static IEnumerable<ProductionInput> Expand(ProductionInput input)
    {
        if (input.Category != ResourceCategory.Component)
            return [input];
        return Recipes[input.ItemId].SelectMany(child =>
            Expand(child with { Quantity = checked(child.Quantity * input.Quantity) }));
    }

    private static ProductionBlueprint Build(string variant, string classId, params (string Id, int Quantity)[] extras)
    {
        MeridianShipClassCatalog.GetRequired(classId);
        bool kern = variant == "INDUSTRIAL_KERN";
        var inputs = Combine(HullComponents.Zip(Hulls[classId], Component)
            .Concat(extras.Select(x => Component(x.Id, x.Quantity))));
        return new($"BP_{variant}", kern ? "1" : "0.2", variant, classId, kern ? NewEden : Meridian,
            Array.AsReadOnly(inputs), kern ? 100 : null, kern ? 4000 : null);
    }

    private static ProductionInput[] Combine(IEnumerable<ProductionInput> inputs) =>
        inputs.GroupBy(x => (x.ItemId, x.Category, x.Unit))
            .OrderBy(x => x.Key.ItemId, StringComparer.Ordinal)
            .Select(g => new ProductionInput(g.Key.ItemId, g.Key.Category, g.Key.Unit, g.Sum(x => x.Quantity)))
            .ToArray();

    private static ProductionInput Component(string id, int quantity) =>
        new($"COMP_{id}", ResourceCategory.Component, "EA", quantity);

    private static ProductionInput Material(string id, int quantity) => new(id, id.Split('_', 2)[0] switch
    {
        "ALLOY" => ResourceCategory.Alloy,
        "METAL" => ResourceCategory.Metal,
        "MAT" => ResourceCategory.Material,
        _ => throw new InvalidDataException($"Unsupported component recipe input {id}.")
    }, "PU", quantity);
}
