namespace EternalGalaxy.Server;

public sealed class MeridianTypedCargoOptions
{
    public decimal StationWarehouseVolumeM3 { get; set; }
    public decimal PlanetWarehouseVolumeM3 { get; set; }
    public MeridianCargoItemOptions[] Items { get; set; } = [];
}

public sealed class MeridianCargoItemOptions
{
    public string ItemId { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal VolumeM3PerUnit { get; set; }
}

internal sealed record MeridianCargoItem(string ItemId, ResourceCategory Category, string Unit,
    decimal VolumeM3PerUnit);

internal sealed partial class AccountStore
{
    private Dictionary<string, MeridianCargoItem> typedCargoItems = new(StringComparer.Ordinal);
    private decimal stationWarehouseVolumeM3;
    private decimal planetWarehouseVolumeM3;

    internal void InitializeMeridianTypedCargo(MeridianTypedCargoOptions options)
    {
        var known = NewEdenIndustryCatalog.Recipes.SelectMany(x => x.Inputs.Concat(x.Outputs))
            .Concat(ShipModuleCatalog.Blueprints.Select(x =>
                new ProductionInput(x.ProductItemId, x.ProductCategory, x.ProductUnit, x.ProductQuantity)))
            .Concat(new[] { "HYDROGEN", "HELIUM", "METHANE", "OXYGEN", "NITROGEN", "ARGON", "NEON" }
                .Select(gas => new ProductionInput($"GAS_{gas}", ResourceCategory.Gas, "GU", 1)))
            .DistinctBy(x => x.ItemId).ToDictionary(x => x.ItemId, StringComparer.Ordinal);
        var items = new Dictionary<string, MeridianCargoItem>(StringComparer.Ordinal);
        foreach (var item in options.Items)
        {
            if (string.IsNullOrEmpty(item.ItemId) || item.VolumeM3PerUnit <= 0
                || !known.TryGetValue(item.ItemId, out var definition) || item.Unit != definition.Unit
                || !items.TryAdd(item.ItemId, new(item.ItemId, definition.Category, item.Unit, item.VolumeM3PerUnit)))
                throw new InvalidOperationException($"Invalid typed cargo configuration: {item.ItemId}.");
        }
        if (items.Count > 0 && (options.StationWarehouseVolumeM3 <= 0 || options.PlanetWarehouseVolumeM3 <= 0))
            throw new InvalidOperationException("Typed cargo requires explicit receiving warehouse volumes.");

        lock (gate)
        {
            typedCargoItems = items;
            stationWarehouseVolumeM3 = options.StationWarehouseVolumeM3;
            planetWarehouseVolumeM3 = options.PlanetWarehouseVolumeM3;
        }
    }

    private MeridianCargoStock[] ReadMeridianCargoStock(ResourceLedgerState ledger, Guid character)
    {
        string ownerId = ResourceLedgerState.Normalize(character.ToString("N"));
        return ledger.Balances.Values
            .Where(balance => balance.OwnerType == "CHARACTER" && balance.OwnerId == ownerId
                && balance.LocationId is MeridianLogistics.PlanetWorkshopWarehouse or MeridianLogistics.StationCargoTerminal
                && typedCargoItems.TryGetValue(balance.ItemId, out var item) && item.Unit == balance.Unit
                && item.Category is ResourceCategory.Material or ResourceCategory.Metal or ResourceCategory.Alloy
                    or ResourceCategory.Component or ResourceCategory.Module
                && balance.Quantity - balance.Reserved >= 1)
            .OrderBy(balance => balance.ItemId, StringComparer.Ordinal)
            .Select(balance => new MeridianCargoStock(balance.ItemId, balance.LocationId, balance.Unit,
                (int)Math.Min(int.MaxValue, balance.Quantity - balance.Reserved)))
            .ToArray();
    }

    private (MeridianCargoShipmentSnapshot? Shipment, string? Error) ReserveTypedMeridianCargo(
        StoreData data, Guid account, Guid character, MeridianCargoRequest request, bool outbound, DateTimeOffset now)
    {
        string direction = outbound ? "PLANET_TO_STATION" : "STATION_TO_PLANET";
        var existing = data.MeridianCargo.Shipments.FirstOrDefault(x => x.RequestId == request.RequestId);
        if (existing is not null)
            return MeridianLogistics.Reserve(data.MeridianCargo, data.EdenLogistics,
                character, request, direction, now, existing.TypedItem);

        if (!typedCargoItems.TryGetValue(request.ItemId!, out var item))
            return (null, "typed-cargo-item-unconfigured");
        if (request.FirstVoyage && (!outbound || request.ShipId is null))
            return (null, "invalid-first-voyage-route");
        if (request.ShipId.HasValue || request.HoldId is not null)
        {
            if (request.ShipId is not { } shipId || request.HoldId != Hold(shipId))
                return (null, "invalid-meridian-cargo-request");
            if (!data.MeridianShips.Ships.TryGetValue(shipId, out var ship) || ship.OwnerKind != "PLAYER"
                || ship.OwnerAccountId != account || ship.OwnerCharacterId != character)
                return (null, "ship-not-owned");
            if (outbound ? !IsKernAtCargoSpaceport(ship) : !IsKernAtMeridian(ship))
                return (null, outbound ? "ship-not-at-cargo-spaceport" : "ship-not-docked");
            if (request.FirstVoyage && (ship.ProductionOrderId is null
                || data.NewEdenFirstContracts.GetValueOrDefault(character)?.ReceiptId is null
                || data.MeridianCargo.Shipments.Any(candidate => candidate.CharacterId == character
                    && candidate.FirstVoyage && candidate.Status != "CANCELLED")))
                return (null, "first-voyage-unavailable");
            if (item.Category is not (ResourceCategory.Material or ResourceCategory.Metal or ResourceCategory.Alloy
                or ResourceCategory.Component or ResourceCategory.Module))
                return (null, "cargo-hold-category");
            decimal remaining = EternalGalaxy.KernNetwork.GeneralHoldM3;
            foreach (var active in ActiveShipCargo(data, shipId))
                remaining -= active.Quantity * active.TypedItem!.VolumeM3PerUnit;
            if (!FitsTypedVolume(request.Quantity, item.VolumeM3PerUnit, remaining))
                return (null, "cargo-hold-capacity");
        }
        var result = MeridianLogistics.Reserve(data.MeridianCargo, data.EdenLogistics,
            character, request, direction, now, item);
        if (result.Shipment is not { } shipment)
            return result;
        string origin = MeridianLogistics.CargoRoute(direction)[0];
        var ledger = ResourceLedger.Clone(data.ResourceLedger);
        string? error = HandOffTypedCargo(ledger, shipment.Id, "RESERVE", item, shipment.Quantity,
            "CHARACTER", character, "SHIPMENT", shipment.Id, origin, now);
        if (error is not null)
            return (null, error);
        if (ResourceLedger.ValidateInvariants(ledger) is { } invalid)
            return (null, invalid);
        data.ResourceLedger = ledger;
        Write(data);
        return result;
    }

    private bool CanReceiveTypedCargo(ResourceLedgerState ledger, MeridianCargoShipment shipment)
    {
        var item = shipment.TypedItem!;
        if (!typedCargoItems.TryGetValue(item.ItemId, out var configured) || configured != item)
            return false;
        bool outbound = shipment.Direction == "PLANET_TO_STATION";
        decimal remaining = outbound ? stationWarehouseVolumeM3 : planetWarehouseVolumeM3;
        string terminal = MeridianLogistics.CargoRoute(shipment.Direction)[^1];
        foreach (var balance in ledger.Balances.Values)
        {
            if (balance.LocationId != terminal || balance.OwnerType != "CHARACTER" || balance.Quantity == 0)
                continue;
            if (!typedCargoItems.TryGetValue(balance.ItemId, out var definition)
                || definition.Category != balance.Category || definition.Unit != balance.Unit
                || balance.Quantity < 0 || balance.Quantity != decimal.Truncate(balance.Quantity)
                || !FitsTypedVolume(balance.Quantity, definition.VolumeM3PerUnit, remaining))
                return false;
            remaining -= balance.Quantity * definition.VolumeM3PerUnit;
        }

        string ownerId = ResourceLedgerState.Normalize(shipment.CharacterId.ToString("N"));
        if (ledger.Balances.TryGetValue(ResourceLedgerState.Key(item.ItemId, "CHARACTER", ownerId, terminal),
            out var receiving) && (receiving.Category != item.Category || receiving.Unit != item.Unit
                || receiving.Quantity != decimal.Truncate(receiving.Quantity)))
            return false;
        return FitsTypedVolume(shipment.Quantity, item.VolumeM3PerUnit, remaining);
    }

    private static bool FitsTypedVolume(decimal quantity, decimal volumePerUnit, decimal remaining)
    {
        try
        {
            return quantity * volumePerUnit <= remaining;
        }
        catch (OverflowException)
        {
            return false;
        }
    }

    private static void MoveTypedCargo(ResourceLedgerState ledger, MeridianCargoShipment shipment, int fromLeg,
        DateTimeOffset now)
    {
        if (shipment.LoadedOnShip)
            return;
        var route = MeridianLogistics.CargoRoute(shipment.Direction);
        var item = shipment.TypedItem!;
        string? error = ResourceLedger.Transfer(ledger,
            ModuleLedgerRequest(shipment.Id, $"MERIDIAN_TYPED_LEG_{fromLeg}", item.ItemId),
            item.ItemId, "SHIPMENT", shipment.Id.ToString("N"), route[fromLeg], route[fromLeg + 1],
            shipment.Quantity, now);
        if (error is not null)
            throw new InvalidDataException($"Typed Meridian cargo could not advance: {error}.");
    }

    private static void ReceiveTypedCargo(ResourceLedgerState ledger, MeridianCargoShipment shipment, DateTimeOffset now)
    {
        var item = shipment.TypedItem!;
        string terminal = MeridianLogistics.CargoRoute(shipment.Direction)[^1];
        string? error = HandOffTypedCargo(ledger, shipment.Id, "DELIVER", item, shipment.Quantity,
            "SHIPMENT", shipment.Id, "CHARACTER", shipment.CharacterId, terminal, now,
            shipment.LoadedOnShip ? shipment.HoldId : null);
        if (error is not null)
            throw new InvalidDataException($"Typed Meridian cargo could not be received: {error}.");
    }

    private static string? HandOffTypedCargo(ResourceLedgerState ledger, Guid shipment, string operation,
        MeridianCargoItem item, int quantity, string sourceType, Guid sourceId,
        string destinationType, Guid destinationId, string terminal, DateTimeOffset now, string? sourceLocation = null)
    {
        string source = sourceId.ToString("N");
        string location = sourceLocation ?? terminal;
        string key = ResourceLedgerState.Key(item.ItemId, sourceType, source, location);
        if (!ledger.Balances.TryGetValue(key, out var balance))
            return "insufficient-resource";
        if (balance.Category != item.Category || balance.Unit != item.Unit
            || balance.Quantity != decimal.Truncate(balance.Quantity)
            || balance.Reserved != decimal.Truncate(balance.Reserved))
            return "resource-definition-conflict";
        return ResourceLedger.Consume(ledger,
            ModuleLedgerRequest(shipment, $"MERIDIAN_TYPED_{operation}_DEBIT", item.ItemId), item.ItemId,
            sourceType, source, location, quantity, now)
            ?? ResourceLedger.Credit(ledger,
                ModuleLedgerRequest(shipment, $"MERIDIAN_TYPED_{operation}_CREDIT", item.ItemId), item.ItemId,
                item.Category, destinationType, destinationId.ToString("N"), terminal, quantity, item.Unit,
                now, $"MERIDIAN_TYPED_{operation}");
    }
}
