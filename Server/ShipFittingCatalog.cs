namespace EternalGalaxy.Server;

internal sealed record ShipFittingProfile(
    string ClassId,
    int WeaponSlots, string WeaponMax,
    int MediumSlots, string MediumMax,
    int SmallSlots, string SmallMax,
    int EngineeringRigSlots, string EngineeringRigMax,
    int CombatRigSlots, string CombatRigMax,
    int PwrBudget, int CpuBudget, int HeatBudget,
    int DroneHangarHcu, int FighterHangarHcu, int DroneControl, int FighterCommand);

internal sealed record ShipFittingSlotDefinition(string SlotId, string SlotGroup, string MaximumSize);
internal sealed record InstalledShipModule(string SlotId, string ItemId, DateTimeOffset InstalledAt);
internal sealed record ShipHangarUnit(string ItemId, int Quantity, DateTimeOffset StoredAt);
internal sealed record ShipHangarUnitSnapshot(string ItemId, string DisplayName, string HangarType,
    int Quantity, int HcuEach, int TotalHcu);

internal sealed class ShipFittingRecord
{
    public Guid ShipId { get; set; }
    public Guid OwnerCharacterId { get; set; }
    public string ClassId { get; set; } = "";
    public List<InstalledShipModule> InstalledModules { get; set; } = [];
    public List<ShipHangarUnit> HangarUnits { get; set; } = [];
    public long Revision { get; set; }
}

internal sealed class ShipFittingState
{
    public Dictionary<Guid, ShipFittingRecord> Ships { get; set; } = [];
    public Dictionary<Guid, ShipFittingReceipt> Receipts { get; set; } = [];
}

internal sealed record ShipFittingSnapshot(
    Guid ShipId, string ClassId, IReadOnlyList<ShipFittingSlotSnapshot> Slots,
    int PwrUsed, int PwrBudget, int CpuUsed, int CpuBudget, int HeatUsed, int HeatBudget,
    int DroneHangarHcu, int FighterHangarHcu, int DroneControl, int FighterCommand,
    IReadOnlyList<ShipHangarUnitSnapshot> HangarUnits, int DroneHangarHcuUsed,
    int FighterHangarHcuUsed, long Revision);

internal sealed record ShipFittingSlotSnapshot(
    string SlotId, string SlotGroup, string MaximumSize, string? ItemId, string? ModuleName);

internal sealed record ShipFittingResult(string? Error = null, ShipFittingSnapshot? Fitting = null);
internal sealed record ShipModuleInstallRequest(Guid RequestId, string SlotId, string ModuleItemId);
internal sealed record ShipModuleRemoveRequest(Guid RequestId, string SlotId);
internal sealed record ShipHangarRequest(Guid RequestId, string ItemId, int Quantity);
internal sealed record ShipFittingReceipt(string Fingerprint, ShipFittingResult Result, DateTimeOffset CreatedAt);

internal static class ShipFittingCatalog
{
    private static readonly ShipFittingProfile[] Profiles =
    [
        P("SHUTTLE", 0,"-", 1,"S", 2,"S", 1,"S", 0,"-", 30,30,30, 0,0,0,0),
        P("FIGHTER", 3,"S", 1,"S", 2,"S", 0,"-", 2,"S", 35,35,35, 0,0,0,0),
        P("INTERCEPTOR", 3,"S", 2,"S", 2,"S", 0,"-", 2,"S", 40,45,40, 0,0,0,0),
        P("CORVETTE", 3,"S", 2,"S", 3,"S", 1,"S", 1,"S", 55,55,55, 20,0,4,0),
        P("FRIGATE", 4,"S", 3,"S", 3,"S", 1,"S", 1,"S", 75,80,75, 20,0,6,0),
        P("DESTROYER", 5,"M", 3,"M", 3,"M", 2,"M", 2,"M", 120,125,120, 60,0,12,0),
        P("CRUISER", 6,"M", 4,"M", 4,"M", 2,"M", 2,"M", 180,190,180, 60,0,18,0),
        P("HEAVY_CRUISER", 7,"M", 4,"M", 4,"M", 2,"M", 3,"M", 230,240,230, 60,0,24,0),
        P("BATTLESHIP", 8,"L", 5,"L", 5,"L", 3,"L", 3,"L", 320,300,320, 120,0,32,0),
        P("TRANSPORTER", 1,"M", 3,"M", 5,"M", 4,"M", 0,"-", 110,100,110, 20,0,6,0),
        P("MINER", 2,"S", 3,"S", 4,"S", 4,"S", 0,"-", 85,110,100, 60,0,12,0),
        P("EXPLORER", 2,"S", 4,"S", 3,"S", 3,"S", 0,"-", 75,130,85, 60,0,12,0),
        P("SCIENCE", 2,"M", 4,"M", 4,"M", 3,"M", 1,"S", 110,180,120, 120,0,18,0),
        P("ENGINEERING", 2,"M", 4,"M", 5,"M", 4,"M", 1,"S", 130,150,150, 120,0,18,0),
        P("INDUSTRIAL", 3,"M", 4,"M", 5,"M", 5,"M", 1,"S", 180,160,210, 60,0,12,0),
        P("KBT", 6,"L", 5,"L", 5,"L", 5,"L", 3,"L", 420,390,420, 120,20,32,4),
        P("CARRIER", 4,"L", 6,"L", 5,"L", 4,"L", 5,"L", 480,520,500, 120,120,48,12),
        P("DREADNOUGHT", 10,"L", 6,"L", 6,"L", 4,"L", 5,"L", 600,480,650, 120,60,36,8)
    ];

    private static readonly IReadOnlyDictionary<string, ShipFittingProfile> ByClass =
        Profiles.ToDictionary(x => x.ClassId, StringComparer.Ordinal);

    internal static IReadOnlyList<ShipFittingProfile> AllProfiles => Array.AsReadOnly(Profiles);
    internal static ShipFittingProfile? FindProfile(string? classId) =>
        !string.IsNullOrWhiteSpace(classId) ? ByClass.GetValueOrDefault(classId.Trim().ToUpperInvariant()) : null;

    internal static IReadOnlyList<ShipFittingSlotDefinition> Slots(ShipFittingProfile profile)
    {
        var result = new List<ShipFittingSlotDefinition>();
        Add(result, "WEAPON", profile.WeaponSlots, profile.WeaponMax);
        Add(result, "MEDIUM", profile.MediumSlots, profile.MediumMax);
        Add(result, "SMALL", profile.SmallSlots, profile.SmallMax);
        Add(result, "ENGINEERING_RIG", profile.EngineeringRigSlots, profile.EngineeringRigMax);
        Add(result, "COMBAT_RIG", profile.CombatRigSlots, profile.CombatRigMax);
        return Array.AsReadOnly(result.ToArray());
    }

    internal static int SizeRank(string size) => size switch { "S" => 1, "M" => 2, "L" => 3, _ => 0 };

    private static void Add(List<ShipFittingSlotDefinition> slots, string group, int count, string maximum)
    {
        for (int i = 1; i <= count; i++)
            slots.Add(new($"{group}-{i:00}", group, maximum));
    }

    private static ShipFittingProfile P(string id,
        int weapon, string weaponMax, int medium, string mediumMax, int small, string smallMax,
        int engineeringRig, string engineeringRigMax, int combatRig, string combatRigMax,
        int pwr, int cpu, int heat, int droneHcu, int fighterHcu, int dc, int fc) =>
        new(id, weapon, weaponMax, medium, mediumMax, small, smallMax,
            engineeringRig, engineeringRigMax, combatRig, combatRigMax,
            pwr, cpu, heat, droneHcu, fighterHcu, dc, fc);
}
