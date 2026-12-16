namespace EternalGalaxy.Server;

internal sealed record ShipModuleSpec(
    string ItemId, string DisplayName, string SlotGroup, string Size,
    int PwrDraw, int CpuLoad, int HeatLoad, int PeakPwrDraw,
    int PowerBonus = 0, bool SupportsSubsize = true);

internal sealed record ModuleProductionBlueprint(
    string BlueprintId, string Version, string ProductItemId,
    ResourceCategory ProductCategory, string ProductUnit, int ProductQuantity,
    string SiteId, IReadOnlyList<ProductionInput> Inputs);

internal static class ShipModuleCatalog
{
    internal const string Meridian = ShipProductionCatalog.Meridian;

    private static readonly ShipModuleSpec[] Modules =
    [
        new("MODULE_ENGINE_S", "Маневровый двигатель S", "SMALL", "S", 8, 3, 5, 12),
        new("MODULE_ENGINE_M", "Маневровый двигатель M", "SMALL", "M", 14, 5, 9, 18),
        new("MODULE_ENGINE_L", "Главный двигатель L", "SMALL", "L", 24, 8, 15, 30),
        new("MODULE_WEAPON_S", "Универсальное орудие S", "WEAPON", "S", 10, 4, 8, 14),
        new("MODULE_WEAPON_M", "Универсальное орудие M", "WEAPON", "M", 18, 7, 14, 25),
        new("MODULE_WEAPON_L", "Тяжёлое орудие L", "WEAPON", "L", 30, 11, 23, 42),
        new("MODULE_SHIELD_S", "Генератор щита S", "MEDIUM", "S", 8, 3, 6, 12),
        new("MODULE_SHIELD_M", "Генератор щита M", "MEDIUM", "M", 16, 6, 12, 24),
        new("MODULE_ARMOR_S", "Усиленная бронеплита S", "MEDIUM", "S", 1, 1, 1, 1),
        new("MODULE_ARMOR_M", "Усиленная бронеплита M", "MEDIUM", "M", 2, 2, 1, 2),
        new("MODULE_REPAIR_S", "Ремонтный комплекс S", "MEDIUM", "S", 6, 4, 5, 10),
        new("MODULE_REPAIR_M", "Ремонтный комплекс M", "MEDIUM", "M", 12, 7, 10, 20),
        new("MODULE_SCANNER_S", "Поисковый сканер S", "MEDIUM", "S", 4, 5, 3, 8),
        new("MODULE_SCANNER_M", "Поисковый сканер M", "MEDIUM", "M", 8, 9, 5, 14),
        new("MODULE_MINING_LASER_S", "Буровой лазер S", "WEAPON", "S", 9, 4, 7, 13),
        new("MODULE_MINING_LASER_M", "Буровой лазер M", "WEAPON", "M", 15, 6, 12, 22),
        new("MODULE_GAS_EXTRACTOR_S", "Газовый экстрактор S", "WEAPON", "S", 7, 4, 6, 10),
        new("MODULE_GAS_EXTRACTOR_M", "Газовый экстрактор M", "WEAPON", "M", 13, 7, 11, 20),
        new("MODULE_CARGO_S", "Грузовая секция S", "SMALL", "S", 1, 2, 1, 1),
        new("MODULE_CARGO_M", "Грузовая секция M", "MEDIUM", "M", 2, 3, 2, 2),
        new("MODULE_CARGO_L", "Грузовая секция L", "MEDIUM", "L", 3, 4, 3, 3),
        new("MODULE_CARGO_GOODS_M", "Товарная секция M", "MEDIUM", "M", 2, 3, 2, 2),
        new("MODULE_CARGO_ORE_M", "Рудный контейнер M", "MEDIUM", "M", 1, 2, 1, 1),
        new("MODULE_CARGO_GAS_M", "Газовый резервуар M", "MEDIUM", "M", 2, 3, 3, 4),
        new("MODULE_POWER_CORE_S", "Вспомогательное энергоядро S", "ENGINEERING_RIG", "S", 0, 2, 3, 0, 10),
        new("MODULE_POWER_CORE_M", "Вспомогательное энергоядро M", "ENGINEERING_RIG", "M", 0, 5, 6, 0, 20),
        new("MODULE_MINING_RIG_S", "Инженерный буровой такелаж S", "ENGINEERING_RIG", "S", 2, 3, 4, 4),
        new("MODULE_MINING_RIG_M", "Инженерный буровой такелаж M", "ENGINEERING_RIG", "M", 3, 5, 8, 6),
        new("MODULE_COMBAT_RIG_S", "Боевой такелаж S", "COMBAT_RIG", "S", 2, 3, 4, 4),
        new("MODULE_COMBAT_RIG_M", "Боевой такелаж M", "COMBAT_RIG", "M", 4, 6, 9, 8),
        new("MODULE_MINING_DRONE_S", "Добывающий дрон S", "DRONE_HANGAR", "S", 2, 2, 2, 2),
        new("MODULE_COMBAT_DRONE_S", "Боевой дрон S", "DRONE_HANGAR", "S", 3, 3, 3, 4),
        new("MODULE_FIGHTER_LIGHT", "Истребитель лёгкого звена", "FIGHTER_HANGAR", "S", 0, 0, 0, 0),
        new("MODULE_FIGHTER_HEAVY", "Истребитель тяжёлого звена", "FIGHTER_HANGAR", "M", 0, 0, 0, 0)
    ];

    private static readonly IReadOnlyDictionary<string, ShipModuleSpec> ByItem =
        Modules.ToDictionary(x => x.ItemId, StringComparer.Ordinal);

    internal static IReadOnlyList<ShipModuleSpec> All => Array.AsReadOnly(Modules);
    internal static ShipModuleSpec? Find(string? itemId) =>
        !string.IsNullOrWhiteSpace(itemId) ? ByItem.GetValueOrDefault(itemId.Trim().ToUpperInvariant()) : null;

    internal static bool IsClassCompatible(ShipModuleSpec module, string classId)
    {
        string[]? allowed = module.ItemId switch
        {
            "MODULE_MINING_LASER_S" => ["FRIGATE", "TRANSPORTER", "MINER", "EXPLORER", "SCIENCE", "ENGINEERING", "INDUSTRIAL", "KBT"],
            "MODULE_MINING_LASER_M" or "MODULE_MINING_RIG_M" =>
                ["INDUSTRIAL", "KBT"],
            "MODULE_GAS_EXTRACTOR_M" =>
                ["TRANSPORTER", "SCIENCE", "ENGINEERING", "INDUSTRIAL", "KBT"],
            "MODULE_MINING_RIG_S" =>
                ["FRIGATE", "TRANSPORTER", "MINER", "EXPLORER", "SCIENCE", "ENGINEERING", "INDUSTRIAL", "KBT"],
            "MODULE_GAS_EXTRACTOR_S" =>
                ["FRIGATE", "TRANSPORTER", "MINER", "EXPLORER", "SCIENCE", "ENGINEERING", "INDUSTRIAL", "KBT"],
            "MODULE_CARGO_S" or "MODULE_CARGO_M" or "MODULE_CARGO_L"
                or "MODULE_CARGO_GOODS_M" or "MODULE_CARGO_ORE_M" or "MODULE_CARGO_GAS_M" =>
                ["TRANSPORTER", "ENGINEERING", "INDUSTRIAL", "KBT", "CARRIER"],
            _ => null
        };
        if (module.SlotGroup == "DRONE_HANGAR")
            return ShipFittingCatalog.FindProfile(classId)?.DroneHangarHcu > 0;
        if (module.SlotGroup == "FIGHTER_HANGAR")
            return ShipFittingCatalog.FindProfile(classId)?.FighterHangarHcu > 0;
        return allowed is null || allowed.Contains(classId, StringComparer.Ordinal);
    }

    internal static (string HangarType, int Hcu)? HangarUse(string itemId) => itemId switch
    {
        "MODULE_MINING_DRONE_S" or "MODULE_COMBAT_DRONE_S" => ("DRONE", 1),
        "MODULE_FIGHTER_LIGHT" => ("FIGHTER", 10),
        "MODULE_FIGHTER_HEAVY" => ("FIGHTER", 20),
        _ => null
    };

    internal static IReadOnlyList<ModuleProductionBlueprint> Blueprints { get; } = BuildBlueprints();

    internal static ModuleProductionBlueprint? FindBlueprint(string? blueprintId, string? version) =>
        Blueprints.FirstOrDefault(x => x.BlueprintId == blueprintId && x.Version == version);

    private static IReadOnlyList<ModuleProductionBlueprint> BuildBlueprints()
    {
        var result = new List<ModuleProductionBlueprint>();
        foreach (string componentId in ShipProductionCatalog.ComponentIds)
        {
            ProductionInput[]? recipe = ShipProductionCatalog.FindComponentRecipe(componentId);
            if (recipe is null)
                throw new InvalidDataException($"Missing canonical component recipe: {componentId}.");
            result.Add(new($"BP_{componentId}", "0.1", componentId, ResourceCategory.Component, "EA", 1,
                Meridian, Array.AsReadOnly(recipe)));
        }

        AddComponentRecipe(result, "COMP_WEAPON_ASSEMBLY",
            Material("ALLOY_HIGH_STRENGTH_STEEL", 4), Material("METAL_TUNGSTEN", 2), Material("METAL_COPPER", 1));
        AddComponentRecipe(result, "COMP_SHIELD_EMITTER",
            Material("METAL_COPPER", 3), Material("METAL_RARE_EARTH", 2), Material("ALLOY_NICKEL_SUPER", 1));
        AddComponentRecipe(result, "COMP_REPAIR_ASSEMBLY",
            Material("ALLOY_ALUMINUM_LIGHT", 4), Material("ALLOY_STRUCTURAL_STEEL", 2), Component("AVIONICS", 1));

        AddModule(result, "MODULE_ENGINE_S", Component("THRUSTER", 1), Component("POWER_CORE", 1), Component("AVIONICS", 1));
        AddModule(result, "MODULE_ENGINE_M", Component("THRUSTER", 2), Component("POWER_CORE", 2), Component("AVIONICS", 1));
        AddModule(result, "MODULE_ENGINE_L", Component("THRUSTER", 4), Component("POWER_CORE", 3), Component("AVIONICS", 2));
        AddModule(result, "MODULE_WEAPON_S", Component("WEAPON_ASSEMBLY", 1), Component("POWER_CORE", 1), Component("AVIONICS", 1));
        AddModule(result, "MODULE_WEAPON_M", Component("WEAPON_ASSEMBLY", 2), Component("POWER_CORE", 2), Component("AVIONICS", 1));
        AddModule(result, "MODULE_WEAPON_L", Component("WEAPON_ASSEMBLY", 4), Component("POWER_CORE", 3), Component("AVIONICS", 2));
        AddModule(result, "MODULE_SHIELD_S", Component("SHIELD_EMITTER", 1), Component("POWER_CORE", 1), Component("ARMOR_PANEL", 1));
        AddModule(result, "MODULE_SHIELD_M", Component("SHIELD_EMITTER", 2), Component("POWER_CORE", 1), Component("ARMOR_PANEL", 1));
        AddModule(result, "MODULE_ARMOR_S", Component("ARMOR_PANEL", 2), Component("HULL_FRAME", 1));
        AddModule(result, "MODULE_ARMOR_M", Component("ARMOR_PANEL", 4), Component("HULL_FRAME", 1));
        AddModule(result, "MODULE_REPAIR_S", Component("REPAIR_ASSEMBLY", 1), Component("POWER_CORE", 1), Component("AVIONICS", 1));
        AddModule(result, "MODULE_REPAIR_M", Component("REPAIR_ASSEMBLY", 2), Component("POWER_CORE", 1), Component("AVIONICS", 1));
        AddModule(result, "MODULE_SCANNER_S", Component("SENSOR_ARRAY", 1), Component("AVIONICS", 1), Component("COMMS_ARRAY", 1));
        AddModule(result, "MODULE_SCANNER_M", Component("SENSOR_ARRAY", 2), Component("AVIONICS", 1), Component("COMMS_ARRAY", 1));
        AddModule(result, "MODULE_MINING_LASER_S", Component("DRILL_RIG", 1), Component("MINING_HEAD", 1), Component("POWER_CORE", 1));
        AddModule(result, "MODULE_MINING_LASER_M", Component("DRILL_RIG", 2), Component("MINING_HEAD", 2), Component("POWER_CORE", 1));
        AddModule(result, "MODULE_GAS_EXTRACTOR_S", Component("GAS_PROCESSOR", 1), Component("PRESSURE_TANK", 1), Component("SENSOR_ARRAY", 1));
        AddModule(result, "MODULE_GAS_EXTRACTOR_M", Component("GAS_PROCESSOR", 2), Component("PRESSURE_TANK", 2), Component("SENSOR_ARRAY", 2));
        AddModule(result, "MODULE_CARGO_S", Component("CARGO_BAY", 1), Component("CARGO_HANDLING", 1));
        AddModule(result, "MODULE_CARGO_M", Component("CARGO_BAY", 2), Component("CARGO_HANDLING", 1));
        AddModule(result, "MODULE_CARGO_L", Component("CARGO_BAY", 4), Component("CARGO_HANDLING", 2));
        AddModule(result, "MODULE_CARGO_GOODS_M", Component("CARGO_BAY", 2), Component("CARGO_HANDLING", 1));
        AddModule(result, "MODULE_CARGO_ORE_M", Component("ORE_HOLD", 2), Component("CARGO_HANDLING", 1));
        AddModule(result, "MODULE_CARGO_GAS_M", Component("PRESSURE_TANK", 2), Component("GAS_PROCESSOR", 1), Component("CARGO_HANDLING", 1));
        AddModule(result, "MODULE_POWER_CORE_S", Component("POWER_CORE", 1), Component("AVIONICS", 1));
        AddModule(result, "MODULE_POWER_CORE_M", Component("POWER_CORE", 2), Component("AVIONICS", 1));
        AddModule(result, "MODULE_MINING_RIG_S", Component("DRILL_RIG", 1), Component("MINING_HEAD", 1));
        AddModule(result, "MODULE_MINING_RIG_M", Component("DRILL_RIG", 2), Component("MINING_HEAD", 1));
        AddModule(result, "MODULE_COMBAT_RIG_S", Component("WEAPON_ASSEMBLY", 1), Component("AVIONICS", 1));
        AddModule(result, "MODULE_COMBAT_RIG_M", Component("WEAPON_ASSEMBLY", 1), Component("ARMOR_PANEL", 1), Component("AVIONICS", 1));
        AddModule(result, "MODULE_MINING_DRONE_S", Component("SENSOR_ARRAY", 1), Component("MINING_HEAD", 1), Component("AVIONICS", 1));
        AddModule(result, "MODULE_COMBAT_DRONE_S", Component("WEAPON_ASSEMBLY", 1), Component("AVIONICS", 1), Component("POWER_CORE", 1));
        AddModule(result, "MODULE_FIGHTER_LIGHT", Component("WEAPON_ASSEMBLY", 1), Component("THRUSTER", 1), Component("AVIONICS", 1));
        AddModule(result, "MODULE_FIGHTER_HEAVY", Component("WEAPON_ASSEMBLY", 2), Component("THRUSTER", 2), Component("AVIONICS", 1), Component("ARMOR_PANEL", 1));

        var knownComponents = ShipProductionCatalog.ComponentIds
            .Concat(["COMP_WEAPON_ASSEMBLY", "COMP_SHIELD_EMITTER", "COMP_REPAIR_ASSEMBLY"])
            .ToHashSet(StringComparer.Ordinal);
        var knownMaterials = ShipProductionCatalog.MaterialIds.ToHashSet(StringComparer.Ordinal);
        foreach (var blueprint in result)
        foreach (var input in blueprint.Inputs)
        {
            bool known = input.Category == ResourceCategory.Component
                ? knownComponents.Contains(input.ItemId)
                : knownMaterials.Contains(input.ItemId);
            if (!known)
                throw new InvalidDataException($"Unknown typed manufacturing input: {input.ItemId}.");
        }
        if (result.Select(x => (x.BlueprintId, x.Version)).Distinct().Count() != result.Count)
            throw new InvalidDataException("Duplicate module/component blueprint definition.");
        if (result.Select(x => x.ProductItemId).Distinct(StringComparer.Ordinal).Count() != result.Count)
            throw new InvalidDataException("Duplicate manufactured item definition.");
        return Array.AsReadOnly(result.ToArray());
    }

    private static void AddComponentRecipe(List<ModuleProductionBlueprint> target, string itemId,
        params ProductionInput[] inputs) =>
        target.Add(new($"BP_{itemId}", "0.1", itemId, ResourceCategory.Component, "EA", 1,
            Meridian, Array.AsReadOnly(inputs)));

    private static void AddModule(List<ModuleProductionBlueprint> target, string itemId,
        params ProductionInput[] inputs) =>
        target.Add(new($"BP_{itemId}", "0.1", itemId, ResourceCategory.Module, "EA", 1,
            Meridian, Array.AsReadOnly(inputs)));

    private static ProductionInput Component(string suffix, int quantity) =>
        new($"COMP_{suffix}", ResourceCategory.Component, "EA", quantity);

    private static ProductionInput Material(string itemId, int quantity) => new(itemId,
        itemId.StartsWith("ALLOY_", StringComparison.Ordinal) ? ResourceCategory.Alloy :
        itemId.StartsWith("METAL_", StringComparison.Ordinal) ? ResourceCategory.Metal :
        itemId.StartsWith("MAT_", StringComparison.Ordinal) ? ResourceCategory.Material :
        throw new InvalidDataException($"Unsupported typed material: {itemId}."), "PU", quantity);
}

internal static class ProductionBlueprintCatalog
{
    // Deprecated transporter aliases are build-compatibility only. Do not allow new
    // grants or NPC offers to create more specialised transporter blueprint instances.
    internal static bool IsKnown(string? blueprintId, string? version) =>
        ShipProductionCatalog.IsCurrent(blueprintId, version)
        || ShipModuleCatalog.FindBlueprint(blueprintId, version) is not null;
}
