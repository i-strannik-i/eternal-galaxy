using System;
using UnityEngine;

namespace EternalGalaxy.World.Population
{
    [Serializable]
    public struct PopulationFlow
    {
        [Min(0)] public int births;
        [Min(0)] public int deaths;
        [Min(0)] public int arrivals;
        [Min(0)] public int departures;

        public bool IsValid()
        {
            return births >= 0 && deaths >= 0 && arrivals >= 0 && departures >= 0;
        }
    }

    [Serializable]
    public sealed class PopulationLedger
    {
        public string settlementId;
        [Min(0)] public int currentResidents;
        public long lastAppliedPeriod;

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(settlementId)
                && currentResidents >= 0
                && lastAppliedPeriod >= 0;
        }

        // Applies explicitly supplied flows. Demographic rates and age-cohort
        // transitions are intentionally outside this aggregate accounting layer.
        public bool TryApply(PopulationFlow flow, long period, out string error)
        {
            error = null;

            if (!IsValid())
            {
                error = "Population ledger is invalid.";
                return false;
            }

            if (!flow.IsValid())
            {
                error = "Population flow contains negative values.";
                return false;
            }

            if (period <= lastAppliedPeriod)
            {
                error = "Population period must advance monotonically.";
                return false;
            }

            long nextTotal = (long)currentResidents + flow.births - flow.deaths
                + flow.arrivals - flow.departures;

            if (nextTotal < 0 || nextTotal > int.MaxValue)
            {
                error = "Population flow would produce an invalid resident total.";
                return false;
            }

            currentResidents = (int)nextTotal;
            lastAppliedPeriod = period;
            return true;
        }
    }
}
