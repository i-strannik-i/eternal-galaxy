using System;
using UnityEngine;

namespace EternalGalaxy
{
    [Serializable]
    internal sealed class KernServiceState
    {
        public string locationId = KernNetwork.Valley;
        public string shipId;
        public string shipStatus;
        public string cargoLocation;
        public int deliveries;
        public bool starterClaimRequiresProduction;
        public bool canBindProducedKern;
        public KernJourney trip;
        public KernSurfaceStock[] surfaceStock;
        public KernSurfaceVisit surfaceVisit;
    }

    [Serializable]
    internal sealed class KernSurfaceVisit
    {
        public string tripId, site;
        public float x, z;
    }

    [Serializable]
    internal sealed class KernSurfaceStock
    {
        public string itemId, name, unit;
        public int available;
    }

    [Serializable]
    internal sealed class KernSurfaceFreight
    {
        public string itemId, name, unit, sourceWarehouse, destinationWarehouse, holdId, error;
        public string loadedAt, landedAt, unloadedAt;
        public int quantity;
    }

    [Serializable]
    internal sealed class KernJourney
    {
        public string id;
        public string status, origin, destination, legFrom, legTo;
        public long legStartUnix, legEndUnix;
        public bool cargo;
        public KernSurfaceFreight freight;
        [NonSerialized] public bool orbitalCargo;

        internal bool Active => status is "LOADING" or "IN_TRANSIT" or "LANDING" or "UNLOADING";
        internal bool HasTypedFreight => freight != null && !string.IsNullOrEmpty(freight.itemId) && freight.quantity > 0;

        internal float Progress(double unixNow) =>
            Mathf.Clamp01((float)(unixNow - legStartUnix) / Math.Max(1L, legEndUnix - legStartUnix));
    }

    internal sealed class KernOfflineService
    {
        private const string Key = "new-eden.offline.kern-service.v1";

        internal KernServiceState State { get; }

        internal KernOfflineService()
        {
            string saved = PlayerPrefs.GetString(Key, "");
            State = string.IsNullOrEmpty(saved) ? new KernServiceState()
                : JsonUtility.FromJson<KernServiceState>(saved) ?? new KernServiceState();
        }

        internal void Claim()
        {
            if (!string.IsNullOrEmpty(State.shipId) && State.shipStatus != "DESTROYED")
                return;
            State.shipId = Guid.NewGuid().ToString();
            State.shipStatus = "OPERATIONAL";
            State.locationId = KernNetwork.Valley;
            State.cargoLocation ??= KernNetwork.Valley;
            Save();
        }

        internal string Dispatch(string destination, bool cargo, long now)
        {
            if (State.surfaceVisit != null)
                return "return-to-ship-first";
            if (State.shipStatus != "OPERATIONAL" || State.trip?.status == "IN_TRANSIT")
                return "kern-busy";
            string[] route = KernNetwork.Plan(State.locationId, destination);
            if (route.Length < 2)
                return "kern-route-unavailable";
            if (cargo && State.cargoLocation != State.locationId)
                return "kern-cargo-unavailable";
            State.trip = new KernJourney
            {
                id = Guid.NewGuid().ToString(), status = "IN_TRANSIT", origin = route[0],
                destination = destination, legFrom = route[0], legTo = route[1], legStartUnix = now,
                legEndUnix = now + KernNetwork.LegSeconds(route[0], route[1]), cargo = cargo
            };
            if (cargo)
                State.cargoLocation = "ONBOARD";
            Save();
            return null;
        }

        internal string ChangeSurfaceMode(ArrivalServer.KernDispatch request)
        {
            if (State.trip is not { status: "ARRIVED" } trip || trip.id != request.tripId
                || KernNetwork.IsOrbital(State.locationId) || State.shipStatus != "OPERATIONAL")
                return "kern-not-landed";
            var visit = State.surfaceVisit;
            switch (request.action)
            {
                case "exit":
                    State.surfaceVisit ??= new KernSurfaceVisit
                        { tripId = trip.id, site = State.locationId, x = KernNetwork.SurfaceExitX };
                    break;
                case "board":
                    if (visit != null && Mathf.Abs(visit.z) > KernNetwork.SurfaceBoardRange)
                        return "ship-door-out-of-range";
                    State.surfaceVisit = null;
                    break;
                case "walk" when visit != null:
                    (visit.x, visit.z) = KernNetwork.StepSurface(visit.x, visit.z, request.x, request.z, .25f);
                    break;
                default:
                    return "invalid-surface-action";
            }
            Save();
            return null;
        }

        internal void Refresh(long now)
        {
            KernJourney trip = State.trip;
            if (trip?.status != "IN_TRANSIT" || now < trip.legEndUnix)
                return;
            while (trip.status == "IN_TRANSIT" && now >= trip.legEndUnix)
            {
                State.locationId = trip.legTo;
                if (State.locationId == trip.destination)
                {
                    trip.status = "ARRIVED";
                    if (trip.cargo)
                    {
                        State.cargoLocation = State.locationId;
                        State.deliveries++;
                    }
                }
                else
                {
                    string[] route = KernNetwork.Plan(State.locationId, trip.destination);
                    trip.legFrom = route[0];
                    trip.legTo = route[1];
                    trip.legStartUnix = trip.legEndUnix;
                    trip.legEndUnix += KernNetwork.LegSeconds(trip.legFrom, trip.legTo);
                }
            }
            Save();
        }

        internal void SimulateLoss()
        {
            if (State.shipStatus != "OPERATIONAL")
                return;
            State.shipStatus = "DESTROYED";
            if (State.trip?.status == "IN_TRANSIT")
            {
                if (State.trip.cargo)
                    State.cargoLocation = State.trip.legFrom;
                State.trip.status = "LOST";
            }
            Save();
        }

        private void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(State));
            PlayerPrefs.Save();
        }
    }
}
