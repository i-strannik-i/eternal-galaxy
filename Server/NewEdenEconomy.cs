using System.Text.Json.Serialization;

namespace EternalGalaxy.Server;

internal sealed record EdenOrder(string? Site, string? Action, long Revision = -1, int Price = -1);

internal sealed class EdenCitizen
{
    public long Revision { get; set; }
    public long Credits { get; set; } = 20;
    public bool Permit { get; set; }
    public int Ore { get; set; }
    public int Alloy { get; set; }
    public int MiningDay { get; set; }
    public int MinedToday { get; set; }
}

internal sealed class EdenDistrict : IJsonOnDeserialized
{
    public int Quarry { get; set; } = NewEdenEconomy.QuarryCapacity;
    public int OreStock { get; set; } = 12;
    public int WorkshopInputOre { get; set; }
    public bool WorkshopInputInitialized { get; set; }
    public int AlloyStock { get; set; } = 6;
    public long QuarryTick { get; set; }
    public long MarketTick { get; set; }
    public long Treasury { get; set; } = 250;
    public bool TreasuryInitialized { get; set; }
    public long WorkshopTick { get; set; }
    public long WorkshopJobsCompleted { get; set; }
    public long WorkshopOreConsumed { get; set; }
    public int WorkshopWorkersAssigned { get; set; } = 1;
    public bool WorkshopWorkstationOperational { get; set; } = true;
    public string WorkshopTask { get; set; } = "alloy-smelting";
    private string? employeeNpcId, employeeName, legacyLeadNpcId, legacyLeadName;

    public string WorkshopEmployeeNpcId
    {
        get => employeeNpcId ?? legacyLeadNpcId ?? NewEdenEconomy.LevNpcId;
        set => employeeNpcId = value ?? "";
    }
    public string WorkshopEmployeeName
    {
        get => employeeName ?? legacyLeadName ?? "Лев";
        set => employeeName = value ?? "";
    }
    public string WorkshopLeadNpcId
    {
        get => WorkshopEmployeeNpcId;
        set => legacyLeadNpcId = value ?? "";
    }
    public string WorkshopLeadName
    {
        get => WorkshopEmployeeName;
        set => legacyLeadName = value ?? "";
    }

    // Existing saves used either pair of keys. Preserve both on write, with the employee record
    // authoritative if a save contains conflicting values in both formats.
    void IJsonOnDeserialized.OnDeserialized()
    {
        employeeNpcId = WorkshopEmployeeNpcId;
        employeeName = WorkshopEmployeeName;
        legacyLeadNpcId = legacyLeadName = null;
    }
    public string WorkshopEmployeeProfession { get; set; } = "Мастер";
    public int WorkshopEmployeeSkillLevel { get; set; } = 1;
    public bool WorkshopEmployeeActive { get; set; } = true;
}

internal sealed record EdenSnapshot(long Revision, long Credits, bool Permit, int Ore, int Alloy,
    int RemainingQuota, int Quarry, int OreStock, int AlloyStock, int BuyOre, int SellOre,
    int BuyAlloy, int SellAlloy, int PermitFee, int RefineryFee, int SalesLevy, long Treasury,
    long WorkshopJobsCompleted, long WorkshopOreConsumed, int WorkshopWorkersAssigned,
    bool WorkshopWorkstationOperational, string WorkshopTask, bool WorkshopShiftActive,
    string WorkshopEmployeeNpcId, string WorkshopEmployeeName, string WorkshopEmployeeProfession,
    int WorkshopEmployeeSkillLevel, bool WorkshopEmployeeActive,
    bool WorkshopOperational, string WorkshopLeadNpcId, string WorkshopLeadName, string WorkshopTaskStatus);

internal static class NewEdenEconomy
{
    internal const int QuarryCapacity = 18;
    internal const string LevNpcId = "NPC-NE-002";
    private const int DailyQuota = 4;
    private const int OreCapacity = 24;
    private const int AlloyCapacity = 16;
    private const int PermitFee = 8;
    private const int RefineryFee = 2;
    private const int SalesLevy = 1;
    private const int CargoLimit = 99;
    private const int MarketIntervalMinutes = 10;
    private const int WorkshopIntervalMinutes = 30;
    private const int WorkshopIntervalsPerDay = 24 * 60 / WorkshopIntervalMinutes;
    private const int MorningStart = 8 * 60 / WorkshopIntervalMinutes;
    private const int BreakStart = 12 * 60 / WorkshopIntervalMinutes;
    private const int AfternoonStart = 13 * 60 / WorkshopIntervalMinutes;
    private const int ShiftEnd = 17 * 60 / WorkshopIntervalMinutes;

    internal static bool Advance(EdenDistrict district, EdenCitizen citizen, DateTimeOffset now)
    {
        return AdvanceDistrict(district, now) | AdvanceCitizen(citizen, now);
    }

    internal static bool AdvanceCitizen(EdenCitizen citizen, DateTimeOffset now)
    {
        int day = DateOnly.FromDateTime(now.UtcDateTime).DayNumber;
        if (day <= citizen.MiningDay)
            return false;
        citizen.MiningDay = day;
        citizen.MinedToday = 0;
        return true;
    }

    internal static bool AdvanceDistrict(EdenDistrict district, DateTimeOffset now)
    {
        bool changed = false;
        if (!district.TreasuryInitialized)
        {
            if (district.Treasury <= 0)
                district.Treasury = 250;
            district.TreasuryInitialized = true;
            changed = true;
        }
        long minute = now.ToUnixTimeSeconds() / 60;
        long quarryTick = minute / 5;
        if (district.QuarryTick > 0 && quarryTick > district.QuarryTick)
            district.Quarry = (int)Math.Min(QuarryCapacity, district.Quarry + quarryTick - district.QuarryTick);
        if (district.QuarryTick != Math.Max(district.QuarryTick, quarryTick)) changed = true;
        district.QuarryTick = Math.Max(district.QuarryTick, quarryTick);

        long marketTick = minute / MarketIntervalMinutes;
        // A legacy save without a market cursor begins accounting from the current interval.
        if (district.MarketTick == 0)
            changed |= AdvanceMarket(district, marketTick);

        long workshopTick = minute / WorkshopIntervalMinutes;
        if (workshopTick > district.WorkshopTick)
        {
            if (district.WorkshopTick > 0 && CanStaffWorkshop(district) && CanRunWorkshop(district))
                RunWorkshopSlots(district, workshopTick, marketTick);
            district.WorkshopTick = workshopTick;
            changed = true;
        }

        return changed | AdvanceMarket(district, marketTick);
    }

    private static void RunWorkshopSlots(EdenDistrict district, long workshopTick, long marketTick)
    {
        for (long slot = NextWorkingSlot(district.WorkshopTick + 1);
            slot <= workshopTick && WorkshopOreAvailable(district) >= 2; slot = NextWorkingSlot(slot + 1))
        {
            // At a shared boundary market consumption occurs before the scheduled batch,
            // regardless of whether the worker ticks regularly or catches up after a restart.
            AdvanceMarket(district, Math.Min(marketTick, slot * (WorkshopIntervalMinutes / MarketIntervalMinutes)));
            if (WorkshopOreAvailable(district) < 2)
                break;
            if (district.AlloyStock >= AlloyCapacity)
            {
                if (district.MarketTick >= marketTick)
                    break;
                continue;
            }

            if (district.WorkshopInputInitialized)
                district.WorkshopInputOre -= 2;
            else
                district.OreStock -= 2;
            district.AlloyStock++;
            district.WorkshopJobsCompleted++;
            district.WorkshopOreConsumed += 2;
        }
    }

    private static int WorkshopOreAvailable(EdenDistrict district) =>
        district.WorkshopInputInitialized ? district.WorkshopInputOre : district.OreStock;

    private static long NextWorkingSlot(long tick)
    {
        int slot = (int)(tick % WorkshopIntervalsPerDay);
        if (slot < MorningStart)
            return tick + MorningStart - slot;
        if (slot >= BreakStart && slot < AfternoonStart)
            return tick + AfternoonStart - slot;
        if (slot >= ShiftEnd)
            return tick + WorkshopIntervalsPerDay - slot + MorningStart;
        return tick;
    }

    private static bool AdvanceMarket(EdenDistrict district, long marketTick)
    {
        if (marketTick <= district.MarketTick)
            return false;
        if (district.MarketTick > 0)
        {
            long elapsed = marketTick - district.MarketTick;
            district.OreStock = (int)Math.Max(0, district.OreStock - elapsed);
            district.AlloyStock = (int)Math.Max(0, district.AlloyStock - elapsed);
        }
        district.MarketTick = marketTick;
        return true;
    }

    private static bool IsWorkingSlot(int slot) =>
        (slot >= MorningStart && slot < BreakStart) ||
        (slot >= AfternoonStart && slot < ShiftEnd);

    private static bool CanStaffWorkshop(EdenDistrict district) =>
        district.WorkshopWorkersAssigned > 0 && district.WorkshopEmployeeActive &&
        district.WorkshopEmployeeSkillLevel > 0 && district.WorkshopEmployeeNpcId == LevNpcId;

    private static bool CanRunWorkshop(EdenDistrict district) =>
        district.WorkshopWorkstationOperational && district.WorkshopTask == "alloy-smelting";

    private static string WorkshopStatus(EdenDistrict district, int slot)
    {
        if (!CanStaffWorkshop(district))
            return "UNSTAFFED";
        if (!IsWorkingSlot(slot))
            return slot >= BreakStart && slot < AfternoonStart ? "BREAK" : "OFF_SHIFT";
        if (!CanRunWorkshop(district))
            return "WORKSTATION_UNAVAILABLE";
        if (WorkshopOreAvailable(district) < 2)
            return "WAITING_FOR_ORE";
        if (district.AlloyStock >= AlloyCapacity)
            return "OUTPUT_STORAGE_FULL";
        return "PRODUCING";
    }

    internal static EdenSnapshot Snapshot(EdenDistrict district, EdenCitizen citizen, DateTimeOffset now)
    {
        int slot = (now.UtcDateTime.Hour * 60 + now.UtcDateTime.Minute) / WorkshopIntervalMinutes;
        string workshopStatus = WorkshopStatus(district, slot);
        int saleOre = OreBid(district);
        int saleAlloy = AlloyBid(district);
        return new(citizen.Revision, citizen.Credits, citizen.Permit, citizen.Ore, citizen.Alloy,
            Math.Max(0, DailyQuota - citizen.MinedToday), district.Quarry, district.OreStock, district.AlloyStock,
            saleOre + 4, saleOre - SalesLevy, saleAlloy + 5, saleAlloy - SalesLevy,
            PermitFee, RefineryFee, SalesLevy, Math.Max(0, district.Treasury), district.WorkshopJobsCompleted, district.WorkshopOreConsumed,
            Math.Max(0, district.WorkshopWorkersAssigned), district.WorkshopWorkstationOperational,
            district.WorkshopTask ?? "unassigned", IsWorkingSlot(slot),
            district.WorkshopEmployeeNpcId ?? "unassigned", district.WorkshopEmployeeName ?? "Не назначен",
            district.WorkshopEmployeeProfession ?? "Не указана", Math.Max(0, district.WorkshopEmployeeSkillLevel),
            district.WorkshopEmployeeActive, workshopStatus == "PRODUCING",
            district.WorkshopLeadNpcId, district.WorkshopLeadName, workshopStatus);
    }

    internal static string? Apply(EdenDistrict district, EdenCitizen citizen, EdenOrder order)
    {
        return (order.Site, order.Action) switch
        {
            ("office", "permit") => IssuePermit(district, citizen),
            ("quarry", "extract") => Extract(district, citizen),
            ("reserve", "extract") => "protected-area",
            ("refinery", "refine") => Refine(district, citizen),
            ("market", "buy-ore") => Trade(district, citizen, order.Price, alloy: false, buying: true),
            ("market", "sell-ore") => Trade(district, citizen, order.Price, alloy: false, buying: false),
            ("market", "buy-alloy") => Trade(district, citizen, order.Price, alloy: true, buying: true),
            ("market", "sell-alloy") => Trade(district, citizen, order.Price, alloy: true, buying: false),
            _ => "invalid-action"
        };
    }

    private static string? IssuePermit(EdenDistrict district, EdenCitizen citizen)
    {
        if (citizen.Permit)
            return "permit-already-issued";
        if (citizen.Credits < PermitFee)
            return "insufficient-credits";
        citizen.Credits -= PermitFee;
        district.Treasury += PermitFee;
        citizen.Permit = true;
        return null;
    }

    private static string? Extract(EdenDistrict district, EdenCitizen citizen)
    {
        if (!citizen.Permit)
            return "permit-required";
        if (citizen.MinedToday >= DailyQuota)
            return "quota-exhausted";
        if (district.Quarry == 0)
            return "quarry-empty";
        if (citizen.Ore >= CargoLimit)
            return "cargo-full";
        district.Quarry--;
        citizen.Ore++;
        citizen.MinedToday++;
        return null;
    }

    private static string? Refine(EdenDistrict district, EdenCitizen citizen)
    {
        if (citizen.Ore < 2)
            return "insufficient-material";
        if (citizen.Credits < RefineryFee)
            return "insufficient-credits";
        if (citizen.Alloy >= CargoLimit)
            return "cargo-full";
        citizen.Ore -= 2;
        citizen.Alloy++;
        citizen.Credits -= RefineryFee;
        district.Treasury += RefineryFee;
        return null;
    }

    private static int OreBid(EdenDistrict district) => 11 - district.OreStock / 3;
    private static int AlloyBid(EdenDistrict district) => 24 - district.AlloyStock / 2;

    private static string? Trade(EdenDistrict district, EdenCitizen citizen, int quotedPrice, bool alloy, bool buying)
    {
        int bid = alloy ? AlloyBid(district) : OreBid(district);
        int price = buying ? bid + (alloy ? 5 : 4) : bid - SalesLevy;
        if (price != quotedPrice)
            return "quote-changed";

        int stock = alloy ? district.AlloyStock : district.OreStock;
        int cargo = alloy ? citizen.Alloy : citizen.Ore;
        if (buying)
        {
            if (stock <= 0)
                return "market-empty";
            if (citizen.Credits < price)
                return "insufficient-credits";
            if (cargo >= CargoLimit)
                return "cargo-full";
        }
        else
        {
            if (cargo == 0)
                return "insufficient-material";
            if (stock >= (alloy ? AlloyCapacity : OreCapacity))
                return "market-full";
            if (district.Treasury < price)
                return "treasury-insufficient";
        }

        int direction = buying ? 1 : -1;
        citizen.Credits -= price * direction;
        district.Treasury += buying ? price : -price;
        if (alloy)
        {
            citizen.Alloy += direction;
            district.AlloyStock -= direction;
        }
        else
        {
            citizen.Ore += direction;
            district.OreStock -= direction;
        }
        return null;
    }
}
