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
    public long Treasury { get; set; }
    public long WorkshopTick { get; set; }
    // Backward-compatible default for existing district JSON saves.
    public int WorkshopWorkersAssigned { get; set; } = 1;
    // Canonical key-NPC assignment from STARTING_ROSTER.md (NPC-NE-002).
    public string WorkshopLeadNpcId { get; set; } = "NPC-NE-002";
    public string WorkshopLeadName { get; set; } = "Лев";
    public long WorkshopJobsCompleted { get; set; }
    public long WorkshopOreConsumed { get; set; }
}

internal sealed record EdenSnapshot(long Revision, long Credits, bool Permit, int Ore, int Alloy,
    int RemainingQuota, int Quarry, int OreStock, int AlloyStock, int BuyOre, int SellOre,
    int BuyAlloy, int SellAlloy, int PermitFee, int RefineryFee, int SalesLevy,
    long WorkshopJobsCompleted, long WorkshopOreConsumed,
    int WorkshopWorkersAssigned, bool WorkshopOperational,
    string WorkshopLeadNpcId, string WorkshopLeadName, string WorkshopTaskStatus);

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

    internal static bool Advance(EdenDistrict district, EdenCitizen citizen, DateTimeOffset now)
    {
        bool changed = false;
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

        // The NPC workshop runs one scheduled batch per 30-minute world interval.
        // Catch-up is bounded by real input stock and available output capacity.
        long workshopTick = minute / 30;
        if (district.WorkshopTick == 0)
        {
            district.WorkshopTick = workshopTick;
            changed = true;
        }
        else if (workshopTick > district.WorkshopTick)
        {
            long eligibleSlots = CountWorkingWorkshopSlots(district.WorkshopTick, workshopTick);
            long availableOutputSpace = Math.Max(0, AlloyCapacity - district.AlloyStock);
            bool levAssigned = district.WorkshopLeadNpcId == "NPC-NE-002";
            long possible = levAssigned && district.WorkshopWorkersAssigned > 0
                ? Math.Min(eligibleSlots, Math.Min(district.OreStock / 2, availableOutputSpace))
                : 0;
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

    internal static EdenSnapshot Snapshot(EdenDistrict district, EdenCitizen citizen)
    {
        int saleOre = OreBid(district);
        int saleAlloy = AlloyBid(district);
        return new(citizen.Revision, citizen.Credits, citizen.Permit, citizen.Ore, citizen.Alloy,
            Math.Max(0, DailyQuota - citizen.MinedToday), district.Quarry, district.OreStock, district.AlloyStock,
            saleOre + 4, saleOre - SalesLevy, saleAlloy + 5, saleAlloy - SalesLevy,
            PermitFee, RefineryFee, SalesLevy, district.WorkshopJobsCompleted, district.WorkshopOreConsumed,
            Math.Max(0, district.WorkshopWorkersAssigned), district.WorkshopLeadNpcId == "NPC-NE-002"
                && district.WorkshopWorkersAssigned > 0
                && IsWorkshopOnShift(DateTimeOffset.UtcNow)
                && district.OreStock >= 2 && district.AlloyStock < AlloyCapacity,
            district.WorkshopLeadNpcId, district.WorkshopLeadName, WorkshopStatus(district));
    }

    // Lev's fixed UTC shift: 08:00-12:00 and 13:00-17:00.
    // Production is eligible on each 30-minute boundary inside those windows.
    private static long CountWorkingWorkshopSlots(long previousTick, long currentTick)
    {
        long count = currentTick - previousTick;
        if (count <= 0) return 0;

        long fullDays = count / 48;
        int remainder = (int)(count % 48);
        long total = fullDays * 16;
        long first = previousTick + 1;
        for (int i = 0; i < remainder; i++)
        {
            int slotInDay = (int)((first + i) % 48);
            if ((slotInDay >= 16 && slotInDay < 24) ||
                (slotInDay >= 26 && slotInDay < 34))
                total++;
        }
        return total;
    }

    private static bool IsWorkshopOnShift(DateTimeOffset now)
    {
        int minuteOfDay = now.Hour * 60 + now.Minute;
        return (minuteOfDay >= 8 * 60 && minuteOfDay < 12 * 60) ||
               (minuteOfDay >= 13 * 60 && minuteOfDay < 17 * 60);
    }

    private static string WorkshopStatus(EdenDistrict district)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        int minuteOfDay = now.Hour * 60 + now.Minute;
        bool onShift = (minuteOfDay >= 8 * 60 && minuteOfDay < 12 * 60) ||
                       (minuteOfDay >= 13 * 60 && minuteOfDay < 17 * 60);
        bool onBreak = minuteOfDay >= 12 * 60 && minuteOfDay < 13 * 60;

        if (district.WorkshopLeadNpcId != "NPC-NE-002" || district.WorkshopWorkersAssigned <= 0)
            return "UNSTAFFED";
        if (onBreak) return "BREAK";
        if (!onShift) return "OFF_SHIFT";
        if (district.OreStock < 2) return "WAITING_FOR_ORE";
        if (district.AlloyStock >= AlloyCapacity) return "OUTPUT_STORAGE_FULL";
        return "PRODUCING";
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
            district.Treasury += SalesLevy;
        }

        int direction = buying ? 1 : -1;
        citizen.Credits -= price * direction;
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
