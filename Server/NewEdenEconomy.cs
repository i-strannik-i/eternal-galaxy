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

internal sealed class EdenDistrict
{
    public int Quarry { get; set; } = NewEdenEconomy.QuarryCapacity;
    public int OreStock { get; set; } = 12;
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
    public string WorkshopEmployeeNpcId { get; set; } = "NPC-NE-002";
    public string WorkshopEmployeeName { get; set; } = "Лев";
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
    int WorkshopEmployeeSkillLevel, bool WorkshopEmployeeActive);

internal static class NewEdenEconomy
{
    internal const int QuarryCapacity = 18;
    private const int DailyQuota = 4;
    private const int OreCapacity = 24;
    private const int AlloyCapacity = 16;
    private const int PermitFee = 8;
    private const int RefineryFee = 2;
    private const int SalesLevy = 1;
    private const int CargoLimit = 99;
    private const int WorkshopIntervalMinutes = 30;
    private const int WorkshopShiftStartMinute = 8 * 60;
    private const int WorkshopShiftEndMinute = 16 * 60;
    private const int WorkshopIntervalsPerDay = 24 * 60 / WorkshopIntervalMinutes;

    internal static bool Advance(EdenDistrict district, EdenCitizen citizen, DateTimeOffset now)
    {
        bool changed = false;
        if (!district.TreasuryInitialized)
        {
            if (district.Treasury <= 0)
                district.Treasury = 250;
            district.TreasuryInitialized = true;
            changed = true;
        }
        int day = DateOnly.FromDateTime(now.UtcDateTime).DayNumber;
        if (day > citizen.MiningDay)
        {
            citizen.MiningDay = day;
            citizen.MinedToday = 0;
            changed = true;
        }

        long minute = now.ToUnixTimeSeconds() / 60;
        long quarryTick = minute / 5;
        if (district.QuarryTick > 0 && quarryTick > district.QuarryTick)
            district.Quarry = (int)Math.Min(QuarryCapacity, district.Quarry + quarryTick - district.QuarryTick);
        if (district.QuarryTick != Math.Max(district.QuarryTick, quarryTick)) changed = true;
        district.QuarryTick = Math.Max(district.QuarryTick, quarryTick);

        long marketTick = minute / 10;
        if (district.MarketTick > 0 && marketTick > district.MarketTick)
        {
            long elapsed = marketTick - district.MarketTick;
            district.OreStock = (int)Math.Max(0, district.OreStock - elapsed);
            district.AlloyStock = (int)Math.Max(0, district.AlloyStock - elapsed);
        }
        if (district.MarketTick != Math.Max(district.MarketTick, marketTick)) changed = true;
        district.MarketTick = Math.Max(district.MarketTick, marketTick);

        // A staffed, operational workstation runs alloy smelting during the
        // district's 08:00-16:00 UTC shift. Each eligible 30-minute slot is one job.
        long workshopTick = minute / WorkshopIntervalMinutes;
        if (district.WorkshopTick == 0)
        {
            district.WorkshopTick = workshopTick;
            changed = true;
        }
        else if (workshopTick > district.WorkshopTick)
        {
            long elapsedShiftSlots = CountShiftSlotsThrough(workshopTick) -
                CountShiftSlotsThrough(district.WorkshopTick);
            bool canRun = district.WorkshopWorkersAssigned > 0 &&
                district.WorkshopEmployeeActive &&
                string.Equals(district.WorkshopEmployeeNpcId, "NPC-NE-002", StringComparison.Ordinal) &&
                district.WorkshopEmployeeSkillLevel > 0 &&
                district.WorkshopWorkstationOperational &&
                string.Equals(district.WorkshopTask, "alloy-smelting", StringComparison.Ordinal);
            long scheduledJobs = canRun ? elapsedShiftSlots : 0;
            long outputSpace = Math.Max(0, AlloyCapacity - district.AlloyStock);
            long possible = Math.Min(scheduledJobs, Math.Min(district.OreStock / 2, outputSpace));
            if (possible > 0)
            {
                int batches = (int)possible;
                district.OreStock -= batches * 2;
                district.AlloyStock += batches;
                district.WorkshopJobsCompleted += batches;
                district.WorkshopOreConsumed += batches * 2L;
                changed = true;
            }
            district.WorkshopTick = workshopTick;
            changed = true;
        }
        return changed;
    }

    private static long CountShiftSlotsThrough(long tick)
    {
        // Tick N represents the half-hour slot beginning at N * 30 minutes.
        // Count eligible tick indices in [1, tick] without iterating long downtime.
        if (tick <= 0) return 0;
        long fullDays = tick / WorkshopIntervalsPerDay;
        int remainder = (int)(tick % WorkshopIntervalsPerDay);
        int partialDaySlots = Math.Clamp(remainder - (WorkshopShiftStartMinute / WorkshopIntervalMinutes) + 1,
            0, (WorkshopShiftEndMinute - WorkshopShiftStartMinute) / WorkshopIntervalMinutes);
        return fullDays * ((WorkshopShiftEndMinute - WorkshopShiftStartMinute) / WorkshopIntervalMinutes)
            + partialDaySlots;
    }

    private static bool IsWorkshopShiftActive(DateTimeOffset now)
    {
        int minuteOfDay = now.UtcDateTime.Hour * 60 + now.UtcDateTime.Minute;
        return minuteOfDay >= WorkshopShiftStartMinute && minuteOfDay < WorkshopShiftEndMinute;
    }

    internal static EdenSnapshot Snapshot(EdenDistrict district, EdenCitizen citizen, DateTimeOffset now)
    {
        int saleOre = OreBid(district);
        int saleAlloy = AlloyBid(district);
        return new(citizen.Revision, citizen.Credits, citizen.Permit, citizen.Ore, citizen.Alloy,
            Math.Max(0, DailyQuota - citizen.MinedToday), district.Quarry, district.OreStock, district.AlloyStock,
            saleOre + 4, saleOre - SalesLevy, saleAlloy + 5, saleAlloy - SalesLevy,
            PermitFee, RefineryFee, SalesLevy, Math.Max(0, district.Treasury), district.WorkshopJobsCompleted, district.WorkshopOreConsumed,
            Math.Max(0, district.WorkshopWorkersAssigned), district.WorkshopWorkstationOperational,
            district.WorkshopTask ?? "unassigned", IsWorkshopShiftActive(now),
            district.WorkshopEmployeeNpcId ?? "unassigned", district.WorkshopEmployeeName ?? "Не назначен",
            district.WorkshopEmployeeProfession ?? "Не указана", Math.Max(0, district.WorkshopEmployeeSkillLevel),
            district.WorkshopEmployeeActive);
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
