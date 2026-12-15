namespace EternalGalaxy.World.Population
{
    public static class PopulationAccounting
    {
        public static bool TryCalculateNextTotal(
            int currentTotal,
            PopulationFlow flow,
            out int nextTotal,
            out string error)
        {
            nextTotal = 0;
            error = null;

            if (currentTotal < 0)
            {
                error = "Current population cannot be negative.";
                return false;
            }

            if (!flow.IsValid())
            {
                error = "Population flow contains negative values.";
                return false;
            }

            long result = (long)currentTotal + flow.births - flow.deaths
                + flow.arrivals - flow.departures;

            if (result < 0 || result > int.MaxValue)
            {
                error = "Population flow produces an out-of-range total.";
                return false;
            }

            nextTotal = (int)result;
            return true;
        }
    }
}
