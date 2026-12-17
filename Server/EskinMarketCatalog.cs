namespace EternalGalaxy.Server;

internal sealed record EskinMarketItem(string Key, string Name, string Kind, string Category,
    string Subcategory, string Unit, string? Version = null, string? Note = null);

internal static class EskinMarketCatalog
{
    private static readonly IReadOnlyDictionary<string, string> MaterialNames = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["IRON"] = "Железо", ["NICKEL"] = "Никель", ["COPPER"] = "Медь", ["ALUMINUM"] = "Алюминий",
        ["TITANIUM"] = "Титан", ["TUNGSTEN"] = "Вольфрам", ["PLATINUM"] = "Платина",
        ["COBALT"] = "Кобальт", ["CHROMIUM"] = "Хром", ["VANADIUM"] = "Ванадий", ["MAGNESIUM"] = "Магний",
        ["SILICON"] = "Кремний", ["CARBON"] = "Углерод", ["RARE_EARTH"] = "Редкоземельные металлы",
        ["URANIUM"] = "Уран", ["URANIUM_CONCENTRATE"] = "Урановый концентрат",
        ["MINERAL_TAILINGS"] = "Хвосты переработки", ["STRUCTURAL_STEEL"] = "Конструкционная сталь",
        ["HIGH_STRENGTH_STEEL"] = "Высокопрочная сталь", ["NICKEL_SUPER"] = "Никелевый суперсплав",
        ["TITANIUM_AERO"] = "Авиационный титановый сплав", ["ALUMINUM_LIGHT"] = "Лёгкий алюминиевый сплав",
        ["HULL_FRAME"] = "Каркас корпуса", ["ARMOR_PANEL"] = "Панель брони", ["THRUSTER"] = "Двигательный блок",
        ["POWER_CORE"] = "Энергетическое ядро", ["AVIONICS"] = "Авионика", ["CARGO_BAY"] = "Грузовой отсек",
        ["ORE_HOLD"] = "Рудный отсек", ["PRESSURE_TANK"] = "Герметичный резервуар",
        ["GAS_PROCESSOR"] = "Газоперерабатывающий блок", ["DRILL_RIG"] = "Буровая установка",
        ["MINING_HEAD"] = "Добывающая головка", ["SENSOR_ARRAY"] = "Антенная решётка датчиков",
        ["LAB_MODULE"] = "Лабораторный блок", ["SERVICE_TOOLING"] = "Комплект сервисного оборудования",
        ["COMMS_ARRAY"] = "Антенна связи", ["CARGO_HANDLING"] = "Грузовое оборудование",
        ["WEAPON_ASSEMBLY"] = "Оружейный узел", ["SHIELD_EMITTER"] = "Излучатель щита",
        ["REPAIR_ASSEMBLY"] = "Ремонтный узел"
    };

    internal static readonly IReadOnlyDictionary<string, ProductionInput> Goods = NewEdenIndustryCatalog.Recipes
        .SelectMany(x => x.Inputs.Concat(x.Outputs))
        .Concat(ShipModuleCatalog.Blueprints.SelectMany(x => x.Inputs.Append(
            new(x.ProductItemId, x.ProductCategory, x.ProductUnit, x.ProductQuantity))))
        .DistinctBy(x => x.ItemId).ToDictionary(x => x.ItemId, StringComparer.Ordinal);

    internal static readonly EskinMarketItem[] Items = Goods.Values.Select(ToGoodsItem)
        .Concat(ShipProductionCatalog.All.Select(ToHullBlueprint))
        .Concat(ShipModuleCatalog.Blueprints.Select(ToPartBlueprint))
        .OrderBy(x => x.Kind).ThenBy(x => x.Category).ThenBy(x => x.Subcategory)
        .ThenBy(x => x.Name).ThenBy(x => x.Key, StringComparer.Ordinal).ToArray();

    internal static string BlueprintKey(string id, string version) => $"{id}@{version}";

    internal static string ItemName(string key) => Items.FirstOrDefault(item => item.Key == key)?.Name ?? key;

    internal static EskinMarketItem? LegacyHullItem(string blueprintId, string version)
    {
        if (ShipProductionCatalog.IsCurrent(blueprintId, version)
            || ShipProductionCatalog.Find(blueprintId, version) is not { } current)
            return null;

        var item = ToHullBlueprint(current);
        string name = blueprintId == "BP_TRANSPORTER_ORE" ? "Транспортер · прежний рудный чертёж"
            : "Транспортер · прежний газовый чертёж";
        return item with { Key = BlueprintKey(blueprintId, version), Name = name, Version = version,
            Note = "Выпускает универсальный корпус." };
    }

    private static EskinMarketItem ToGoodsItem(ProductionInput goods)
    {
        if (ShipModuleCatalog.Find(goods.ItemId) is { } module)
        {
            var (group, subgroup) = EquipmentGroup(goods.ItemId);
            return new(goods.ItemId, module.DisplayName, "equipment", group, subgroup, goods.Unit);
        }

        string title = MaterialName(goods.ItemId);
        string subcategory = goods.Category switch
        {
            ResourceCategory.Ore => "Руды",
            ResourceCategory.Metal => "Металлы",
            ResourceCategory.Alloy => "Сплавы",
            ResourceCategory.Component => "Комплектующие",
            _ => "Продукты переработки"
        };
        return new(goods.ItemId, goods.Category == ResourceCategory.Ore ? $"Руда · {title}" : title,
            "materials", "Производственные материалы", subcategory, goods.Unit);
    }

    private static EskinMarketItem ToHullBlueprint(ProductionBlueprint blueprint)
    {
        string hull = HullName(blueprint.VariantId);
        string group = MeridianShipClassCatalog.TryGet(blueprint.ClassId, out var profile)
            ? profile.DisplayName : blueprint.ClassId;
        return new(BlueprintKey(blueprint.BlueprintId, blueprint.Version), hull, "blueprints",
            "Корабли", group, "EA", blueprint.Version);
    }

    private static EskinMarketItem ToPartBlueprint(ModuleProductionBlueprint blueprint)
    {
        string key = BlueprintKey(blueprint.BlueprintId, blueprint.Version);
        if (ShipModuleCatalog.Find(blueprint.ProductItemId) is not { } module)
            return new(key, MaterialName(blueprint.ProductItemId), "blueprints", "Компоненты",
                "Производственные детали", "EA", blueprint.Version);
        var (category, subgroup) = EquipmentGroup(module.ItemId);
        string section = category is "Дроны и истребители" ? category : "Модули и такелаж";
        return new(key, module.DisplayName, "blueprints", section,
            section == category ? subgroup : category, "EA", blueprint.Version);
    }

    private static (string Category, string Subcategory) EquipmentGroup(string itemId)
    {
        string kind = itemId["MODULE_".Length..];
        if (kind.StartsWith("ENGINE_", StringComparison.Ordinal)) return ("Двигатели", "Маневровые и главные");
        if (kind.StartsWith("WEAPON_", StringComparison.Ordinal)) return ("Вооружение", "Корабельные орудия");
        if (kind.StartsWith("SHIELD_", StringComparison.Ordinal)) return ("Защита", "Щиты");
        if (kind.StartsWith("ARMOR_", StringComparison.Ordinal)) return ("Защита", "Броня");
        if (kind.StartsWith("REPAIR_", StringComparison.Ordinal)) return ("Защита", "Ремонт");
        if (kind.StartsWith("MINING_LASER_", StringComparison.Ordinal)) return ("Добыча", "Буровые лазеры");
        if (kind.StartsWith("GAS_EXTRACTOR_", StringComparison.Ordinal)) return ("Добыча", "Газовые экстракторы");
        if (kind.StartsWith("CARGO_", StringComparison.Ordinal)) return ("Грузовые отсеки", "Грузовые секции");
        if (kind.StartsWith("COMBAT_RIG_", StringComparison.Ordinal)) return ("Боевой такелаж", "Боевые усилители");
        if (kind.StartsWith("MINING_RIG_", StringComparison.Ordinal)) return ("Инженерный такелаж", "Промышленный");
        if (kind.StartsWith("POWER_CORE_", StringComparison.Ordinal)) return ("Инженерный такелаж", "Энергетика");
        if (kind.StartsWith("FIGHTER_", StringComparison.Ordinal)) return ("Дроны и истребители", "Истребители");
        if (kind.Contains("_DRONE_", StringComparison.Ordinal)) return ("Дроны и истребители", "Дроны");
        if (kind.StartsWith("SCANNER_", StringComparison.Ordinal)) return ("Разведка", "Сканеры");
        return ("Прочее оборудование", "Модули");
    }

    private static string MaterialName(string itemId)
    {
        string suffix = itemId[(itemId.IndexOf('_') + 1)..];
        return MaterialNames.GetValueOrDefault(suffix, itemId);
    }

    private static string HullName(string id) => id switch
    {
        "INDUSTRIAL_KERN" => "Керн",
        "TRANSPORTER_GENERAL" => "Транспортер · универсальный корпус",
        "INDUSTRIAL_HEAVY_CARGO" => "Тяжёлый промышленный грузовоз",
        "KBT_BULK_CARRIER" => "Балкер КБТ",
        "FRIGATE_PROSPECTOR" => "Фрегат-старатель",
        "MINER_STANDARD" => "Стандартный добывающий корабль",
        "INDUSTRIAL_MINING_BARGE" => "Промышленная добывающая баржа",
        "INDUSTRIAL_GAS_EXTRACTOR" => "Промышленный газодобытчик",
        "EXPLORER_GEOLOGIST" => "Геологический исследователь",
        "ENGINEERING_SERVICE" => "Инженерный корабль обслуживания",
        "KBT_FLEET_SUPPORT" => "КБТ поддержки флота",
        _ => id
    };
}
