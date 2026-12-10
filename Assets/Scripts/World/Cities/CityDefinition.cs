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
        public float longitude;
        public float latitude;
        public bool isProvisionalAnchor = true;

        // Legacy schema fields retained for compatibility; 0/0 means no approved per-settlement allocation.
        public int plannedPopulationMin;
        public int plannedPopulationMax;

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(id)
                && !string.IsNullOrWhiteSpace(displayName)
                && !string.IsNullOrWhiteSpace(continent)
                && !string.IsNullOrWhiteSpace(specialization)
                && latitude >= -90f && latitude <= 90f
                && longitude >= -180f && longitude <= 180f
                && plannedPopulationMin >= 0
                && plannedPopulationMax >= plannedPopulationMin;
        }
    }

    [Serializable]
    public sealed class CityRegistryAsset
    {
        public string version;
        public string status;
        public CityDefinition[] cities = Array.Empty<CityDefinition>();
    }
}
