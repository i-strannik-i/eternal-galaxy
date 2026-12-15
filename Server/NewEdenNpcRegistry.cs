namespace EternalGalaxy.Server;

internal sealed record EdenNpcDefinition(string Id, string Name, string Role);

internal static class NewEdenNpcRegistry
{
    internal const string MiraId = "NPC-NE-001";
    internal const string LevId = "NPC-NE-002";
    internal const string AdaId = "NPC-NE-003";
    internal const string NayaId = "NPC-NE-004";
    internal const string RomanId = "NPC-NE-005";
    internal const string BackgroundCarrierId = "NPC-NE-006";
    internal const string RegionalAirCarrierId = "NPC-NE-007";

    private static readonly IReadOnlyDictionary<string, EdenNpcDefinition> ById =
        new Dictionary<string, EdenNpcDefinition>(StringComparer.Ordinal)
        {
            [MiraId] = new(MiraId, "Мира", "DISPATCHER"),
            [LevId] = new(LevId, "Лев", "WORKSHOP_MASTER"),
            [AdaId] = new(AdaId, "Ада", "MEDIC"),
            [NayaId] = new(NayaId, "Ная", "LAND_BUREAU_INSPECTOR"),
            [RomanId] = new(RomanId, "Роман", "QUARRY_OPERATOR"),
            [BackgroundCarrierId] = new(BackgroundCarrierId, "Перевозчик колонии", "LOGISTICS_CARRIER"),
            [RegionalAirCarrierId] = new(RegionalAirCarrierId, "Региональный авиаперевозчик", "REGIONAL_AIR_LOGISTICS_CARRIER")
        };

    internal static IReadOnlyCollection<EdenNpcDefinition> All => ById.Values.ToArray();

    internal static bool TryGet(string? id, out EdenNpcDefinition definition)
    {
        if (id is not null && ById.TryGetValue(id, out EdenNpcDefinition? found))
        {
            definition = found;
            return true;
        }

        definition = null!;
        return false;
    }
}
