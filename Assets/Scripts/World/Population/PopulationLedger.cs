using System;
using UnityEngine;

namespace EternalGalaxy.World.Population
{
    [Serializable]
    public struct PopulationSnapshot
    {
        [Min(0)] public int children;
        [Min(0)] public int workingAge;
        [Min(0)] public int seniors;

        public int Total => children + workingAge + seniors;

        public bool IsValid()
        {
            return children >= 0 && workingAge >= 0 && seniors >= 0;
        }
    }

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
        public PopulationSnapshot current;
        public long lastAppliedPeriod;

        public int TotalResidents => current.Total;

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(settlementId)
                && current.IsValid()
                && lastAppliedPeriod >= 0;
        }

        // Applies an explicitly supplied flow. No demographic rates are guessed here.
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

            long nextTotal = (long)current.Total + flow.births - flow.deaths
                + flow.arrivals - flow.departures;

            if (nextTotal < 0 || nextTotal > int.MaxValue)
            {
                error = "Population flow would produce an invalid resident total.";
                return false;
            }

            // The first ledger version tracks aggregate changes only.
            // Cohort reclassification is a separate demographic-system responsibility.
            int delta = (int)(nextTotal - current.Total);
            if (delta >= 0)
            {
                current.workingAge += delta;
            }
            else
            {
                int remainingLoss = -delta;
                int fromWorkingAge = Math.Min(current.workingAge, remainingLoss);
                current.workingAge -= fromWorkingAge;
                remainingLoss -= fromWorkingAge;

                int fromChildren = Math.Min(current.children, remainingLoss);
                current.children -= fromChildren;
                remainingLoss -= fromChildren;

                int fromSeniors = Math.Min(current.seniors, remainingLoss);
                current.seniors -= fromSeniors;
                remainingLoss -= fromSeniors;

                if (remainingLoss > 0)
                {
                    error = "Population loss exceeds the available cohort counts.";
                    return false;
                }
            }

            lastAppliedPeriod = period;
            return true;
        }
    }
}
