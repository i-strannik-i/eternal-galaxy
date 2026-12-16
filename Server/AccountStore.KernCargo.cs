using EternalGalaxy;

namespace EternalGalaxy.Server;

internal sealed partial class AccountStore
{
    private static IEnumerable<MeridianCargoShipment> ActiveShipCargo(StoreData data, Guid shipId) =>
        data.MeridianCargo.Shipments.Where(x => x.ShipId == shipId && x.Status is not ("DELIVERED" or "CANCELLED"));

    private static bool IsKernAtCargoSpaceport(MeridianShipRecord ship) =>
        ship is { VariantId: "INDUSTRIAL_KERN", ProductionOrderId: not null, OperationalStatus: "OPERATIONAL",
            StationPresence: "NONE", LocationKind: "SURFACE", LocationId: MeridianLogistics.PlanetMainSpaceport };

    private static MeridianNavigationLegRecord[] KernCargoNavigationLegs() =>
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
            TravelTicks = (KernNetwork.LegSeconds(KernNetwork.Valley, KernNetwork.Meridian) + 14) / 15
        }
    ];

    private static bool IsShipReadyForCargoLeg(StoreData data, MeridianCargoShipment shipment)
    {
        if (!data.MeridianShips.Ships.TryGetValue(shipment.ShipId!.Value, out var ship)
            || ship.OwnerCharacterId != shipment.CharacterId || ship.OperationalStatus != "OPERATIONAL")
            return false;
        return shipment.RouteLeg == MeridianLogistics.OutboundSpaceportLeg
            ? ship.LocationId is MeridianLogistics.PlanetOrbitalCargoTerminal or KernNetwork.Meridian
                || ship is { LocationId: "MERIDIAN", StationPresence: "DOCKED" }
            : ship is { LocationId: "MERIDIAN", StationPresence: "DOCKED" };
    }

    private bool LoadKernCargo(StoreData data, MeridianCargoShipment shipment, DateTimeOffset now)
    {
        var item = shipment.TypedItem!;
        if (!data.MeridianShips.Ships.TryGetValue(shipment.ShipId!.Value, out var ship)
            || ship.OwnerCharacterId != shipment.CharacterId || !IsKernAtCargoSpaceport(ship)
            || !typedCargoItems.TryGetValue(item.ItemId, out var configured) || configured != item)
            return false;
        string? error = ResourceLedger.Transfer(data.ResourceLedger,
            ModuleLedgerRequest(shipment.Id, "MERIDIAN_KERN_LOAD", item.ItemId), item.ItemId, "SHIPMENT",
            shipment.Id.ToString("N"), MeridianLogistics.PlanetMainSpaceport, shipment.HoldId!, shipment.Quantity, now);
        if (error is not null)
            throw new InvalidDataException($"Kern cargo could not be loaded: {error}.");
        return true;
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
            if (shipment.LoadedOnShip)
                return (null, "ship-cargo-already-loaded");

            string source = MeridianLogistics.CargoRoute(shipment.Direction)[shipment.RouteLeg];
            var ledger = ResourceLedger.Clone(data.ResourceLedger);
            string? error = HandOffTypedCargo(ledger, shipment.Id, "CANCEL", shipment.TypedItem!,
                shipment.Quantity, "SHIPMENT", shipment.Id, "CHARACTER", character,
                MeridianLogistics.PlanetWorkshopWarehouse, now, source);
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
