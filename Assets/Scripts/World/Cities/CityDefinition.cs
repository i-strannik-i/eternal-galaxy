using System;
using UnityEngine;

namespace EternalGalaxy.World.Cities
{
    public enum SettlementKind
    {
        City = 0,
        RegionalSettlement = 1,
        ResearchOutpost = 2
    }

    [Serializable]
    public sealed class CityDefinition
    {
        public string id;
        public string displayName;
        public string continent;
        public string specialization;
        public SettlementKind kind;

        // Regional map anchor only. Not a surveyed construction coordinate.
        public double longitude;
        public double latitude;
        public bool isProvisionalAnchor = true;

        // Long-term planning envelope, not live population.
        public int plannedPopulationMin;
        public int plannedPopulationMax;

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(id)
                && !string.IsNullOrWhiteSpace(displayName)
                && !string.IsNullOrWhiteSpace(continent)
                && !string.IsNullOrWhiteSpace(specialization)
                && latitude >= -90.0 && latitude <= 90.0
                && longitude >= -180.0 && longitude <= 180.0
                && plannedPopulationMin >= 0
                && plannedPopulationMax >= plannedPopulationMin;
        }
    }

    [Serializable]
    public sealed class CityDefinitionCollection
    {
        public CityDefinition[] cities = Array.Empty<CityDefinition>();
    }
}
