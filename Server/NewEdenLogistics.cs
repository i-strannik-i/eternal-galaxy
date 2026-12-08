namespace EternalGalaxy.Server;

// Server-owned quarry buffer. It is intentionally separate from the district market stock.
internal sealed class EdenLogisticsState
{
    public const int QuarryBufferCapacity = 12;
    public int QuarryBufferOre { get; set; }
    public long RomanMiningTick { get; set; }
    public long RomanUnitsMined { get; set; }
}

internal sealed record EdenLogisticsSnapshot(
    string QuarryOperatorNpcId,
    string QuarryOperatorName,
    int QuarryResourceRemaining,
    int QuarryBufferOre,
    int QuarryBufferCapacity,
    long QuarryUnitsMined,
    string QuarryTaskStatus,
    string NextLogisticsStep);

internal static class NewEdenLogistics
{
    internal const string RomanNpcId = "NPC-NE-005";
    private const int IntervalMinutes = 30;
    private const int MorningStart = 8 * 60;
    private const int BreakStart = 12 * 60;
    private const int AfternoonStart = 13 * 60;
    private const int ShiftEnd = 17 * 60;

    // Roman's autonomous extraction fills only the quarry buffer. It never feeds the
    // workshop or market directly; transport and receiving are separate later stages.
    internal static bool Advance(EdenDistrict district, EdenLogisticsState logistics, DateTimeOffset now)
    {
        long currentTick = now.ToUnixTimeSeconds() / 60 / IntervalMinutes;
        if (logistics.RomanMiningTick == 0)
        {
            logistics.RomanMiningTick = currentTick;
            return true;
        }

        if (currentTick <= logistics.RomanMiningTick)
            return false;

        for (long tick = logistics.RomanMiningTick + 1; tick <= currentTick; tick++)
        {
            int minuteOfDay = (int)(tick % (24 * 60 / IntervalMinutes)) * IntervalMinutes;
            bool onShift = minuteOfDay >= MorningStart && minuteOfDay < BreakStart
                || minuteOfDay >= AfternoonStart && minuteOfDay < ShiftEnd;
            if (!onShift || logistics.QuarryBufferOre >= EdenLogisticsState.QuarryBufferCapacity
                || district.Quarry <= 0)
                continue;

            district.Quarry--;
            logistics.QuarryBufferOre++;
            logistics.RomanUnitsMined++;
        }

        logistics.RomanMiningTick = currentTick;
        return true;
    }

    internal static EdenLogisticsSnapshot Snapshot(EdenDistrict district, EdenLogisticsState logistics,
        DateTimeOffset now)
    {
        int minute = now.UtcDateTime.Hour * 60 + now.UtcDateTime.Minute;
        string status = minute >= MorningStart && minute < BreakStart
            || minute >= AfternoonStart && minute < ShiftEnd
            ? logistics.QuarryBufferOre >= EdenLogisticsState.QuarryBufferCapacity
                ? "BUFFER_FULL"
                : district.Quarry > 0 ? "MINING" : "DEPOSIT_DEPLETED"
            : minute >= BreakStart && minute < AfternoonStart ? "BREAK" : "OFF_SHIFT";

        return new EdenLogisticsSnapshot(
            RomanNpcId, "Роман", Math.Max(0, district.Quarry),
            Math.Clamp(logistics.QuarryBufferOre, 0, EdenLogisticsState.QuarryBufferCapacity),
            EdenLogisticsState.QuarryBufferCapacity, Math.Max(0, logistics.RomanUnitsMined),
            status, "QUARRY_BUFFER_READY_FOR_LOADING");
    }
}
