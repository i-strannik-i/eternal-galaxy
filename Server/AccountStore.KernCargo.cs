using EternalGalaxy;

namespace EternalGalaxy.Server;

internal sealed partial class AccountStore
{
    private static IEnumerable<MeridianCargoShipment> ActiveShipCargo(StoreData data, Guid shipId) =>
        data.MeridianCargo.Shipments.Where(x => x.ShipId == shipId && x.Status is not ("DELIVERED" or "CANCELLED"));

    private static bool IsKernAtCargoSpaceport(MeridianShipRecord ship) =>
        ship is { VariantId: "INDUSTRIAL_KERN", ProductionOrderId: not null, OperationalStatus: "OPERATIONAL",
            StationPresence: "NONE", LocationKind: "SURFACE", LocationId: MeridianLogistics.PlanetMainSpaceport };

    private static bool IsKernAtMeridian(MeridianShipRecord ship) =>
        ship is { VariantId: "INDUSTRIAL_KERN", ProductionOrderId: not null, OperationalStatus: "OPERATIONAL",
            StationPresence: "DOCKED", LocationKind: "STATION", LocationId: "MERIDIAN" };

    private static readonly int KernOrbitalTravelTicks =
        (KernNetwork.LegSeconds(KernNetwork.Valley, KernNetwork.Meridian) + 14) / 15;

    private static MeridianNavigationLegRecord[] KernCargoNavigationLegs(bool outbound) =>
        outbound ?
    [
        new()
        {
            RouteId = "KERN_NEW_EDEN_ASCENT", FromLocationId = MeridianLogistics.PlanetMainSpaceport,
            ToLocationId = MeridianLogistics.PlanetOrbitalCargoTerminal, TravelTicks = 1
        },
        new()
        {
            RouteId = "KERN_MERIDIAN_APPROACH", FromLocationId = MeridianLogistics.PlanetOrbitalCargoTerminal,
            ToLocationId = KernNetwork.Meridian,
            TravelTicks = KernOrbitalTravelTicks
        }
    ] :
    [
        new()
        {
            RouteId = "KERN_NEW_EDEN_APPROACH", FromLocationId = KernNetwork.Meridian,
            ToLocationId = MeridianLogistics.PlanetOrbitalCargoTerminal, TravelTicks = KernOrbitalTravelTicks
        },
        new()
        {
            RouteId = "KERN_NEW_EDEN_DESCENT", FromLocationId = MeridianLogistics.PlanetOrbitalCargoTerminal,
            ToLocationId = MeridianLogistics.PlanetMainSpaceport, TravelTicks = 1, ArrivalLocationKind = "SURFACE"
        }
    ];

    private static bool IsShipReadyForCargoLeg(StoreData data, MeridianCargoShipment shipment)
    {
        if (!data.MeridianShips.Ships.TryGetValue(shipment.ShipId!.Value, out var ship)
            || ship.OwnerCharacterId != shipment.CharacterId || ship.OperationalStatus != "OPERATIONAL")
            return false;
        if (shipment.Direction == "PLANET_TO_STATION")
            return shipment.RouteLeg == MeridianLogistics.SpaceportLeg
                ? ship.LocationId is MeridianLogistics.PlanetOrbitalCargoTerminal or KernNetwork.Meridian
                    || IsKernAtMeridian(ship)
                : IsKernAtMeridian(ship);
        return shipment.RouteLeg == 0
            ? ship.LocationId == MeridianLogistics.PlanetOrbitalCargoTerminal || IsKernAtCargoSpaceport(ship)
            : IsKernAtCargoSpaceport(ship);
    }

    private bool LoadKernCargo(StoreData data, MeridianCargoShipment shipment, DateTimeOffset now)
    {
        var item = shipment.TypedItem!;
        bool outbound = shipment.Direction == "PLANET_TO_STATION";
        if (!data.MeridianShips.Ships.TryGetValue(shipment.ShipId!.Value, out var ship)
            || ship.OwnerCharacterId != shipment.CharacterId
            || (outbound ? !IsKernAtCargoSpaceport(ship) : !IsKernAtMeridian(ship))
            || !typedCargoItems.TryGetValue(item.ItemId, out var configured) || configured != item)
            return false;
        string? error = ResourceLedger.Transfer(data.ResourceLedger,
            ModuleLedgerRequest(shipment.Id, "MERIDIAN_KERN_LOAD", item.ItemId), item.ItemId, "SHIPMENT",
            shipment.Id.ToString("N"), outbound ? MeridianLogistics.PlanetMainSpaceport
                : MeridianLogistics.StationCargoTerminal, shipment.HoldId!, shipment.Quantity, now);
        if (error is not null)
            throw new InvalidDataException($"Kern cargo could not be loaded: {error}.");
        return true;
    }

    private static void UnloadKernAtSpaceport(ResourceLedgerState ledger, MeridianCargoShipment shipment, DateTimeOffset now)
    {
        string? error = ResourceLedger.Transfer(ledger,
            ModuleLedgerRequest(shipment.Id, "MERIDIAN_KERN_UNLOAD", shipment.Resource),
            shipment.Resource, "SHIPMENT", shipment.Id.ToString("N"), shipment.HoldId!,
            MeridianLogistics.PlanetMainSpaceport, shipment.Quantity, now);
        if (error is not null)
            throw new InvalidDataException($"Kern cargo could not be unloaded: {error}.");
    }

    internal (MeridianCargoShipmentSnapshot? Shipment, string? Error) CancelKernCargo(
        Guid account, Guid character, Guid shipmentId, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            if (!OwnsCharacter(data, account, character))
                return (null, "character-not-found");
            var shipment = data.MeridianCargo.Shipments.Find(x =>
                x.Id == shipmentId && x.CharacterId == character && x.ShipId.HasValue);
            if (shipment is null)
                return (null, "shipment-not-found");
            if (shipment.Status == "CANCELLED")
                return (MeridianLogistics.Snapshot(shipment), null);
            if (shipment.LoadedOnShip || shipment.Status == "DELIVERED"
                || (shipment.Direction == "STATION_TO_PLANET" && shipment.RouteLeg > 0))
                return (null, "ship-cargo-already-loaded");

            var route = MeridianLogistics.CargoRoute(shipment.Direction);
            string source = route[shipment.RouteLeg];
            var ledger = ResourceLedger.Clone(data.ResourceLedger);
            string? error = HandOffTypedCargo(ledger, shipment.Id, "CANCEL", shipment.TypedItem!,
                shipment.Quantity, "SHIPMENT", shipment.Id, "CHARACTER", character,
                route[0], now, source);
            if (error is not null)
                return (null, error);
            if (ResourceLedger.ValidateInvariants(ledger) is { } invalid)
                return (null, invalid);
            data.ResourceLedger = ledger;
            if (data.MeridianCargo.CargoWorkOrders.Find(x => x.Id == shipment.CargoWorkOrderId) is { } work)
            {
                work.Status = "CANCELLED";
                work.UpdatedAt = now;
            }
            shipment.CargoWorkOrderId = null;
            shipment.Status = "CANCELLED";
            shipment.UpdatedAt = now;
            Write(data);
            return (MeridianLogistics.Snapshot(shipment), null);
        }
    }
}
