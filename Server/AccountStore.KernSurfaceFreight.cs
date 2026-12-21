using EternalGalaxy;

namespace EternalGalaxy.Server;

internal sealed record KernSurfaceStock(string ItemId, string Name, string Unit, int Available);

internal sealed record KernSurfaceFreight(string ItemId, string Name, string Unit, int Quantity,
    string SourceWarehouse, string DestinationWarehouse, string HoldId, DateTimeOffset? LoadedAt = null,
    DateTimeOffset? LandedAt = null, DateTimeOffset? UnloadedAt = null, string? Error = null);

internal sealed partial class AccountStore
{
    private const int SurfaceHandlingSeconds = 6;
    private const int SurfaceLandingSeconds = 7;
    private const string FreightOwner = "CHARACTER";

    private static string SurfaceWarehouse(string terminal) => terminal == KernNetwork.Valley
        ? MeridianLogistics.PlanetWorkshopWarehouse : terminal;

    private KernSurfaceStock[] SurfaceStock(StoreData data, Guid character, string terminal)
    {
        string location = SurfaceWarehouse(terminal);
        string ownerId = ResourceLedgerState.Normalize(character.ToString("N"));
        return data.ResourceLedger.Balances.Values.Where(balance => balance.OwnerType == FreightOwner
            && balance.OwnerId == ownerId && balance.LocationId == location
            && typedCargoItems.TryGetValue(balance.ItemId, out var item) && SurfaceGoods(item)
            && balance.Unit == item.Unit && balance.Category == item.Category)
            .Select(balance => new KernSurfaceStock(balance.ItemId, EskinMarketCatalog.ItemName(balance.ItemId), balance.Unit,
                (int)Math.Min(int.MaxValue, Math.Min(balance.Quantity - balance.Reserved,
                    KernNetwork.GeneralHoldM3 / typedCargoItems[balance.ItemId].VolumeM3PerUnit))))
            .Where(item => item.Available > 0).OrderBy(item => item.Name, StringComparer.Ordinal).ToArray();
    }

    private static bool SurfaceGoods(MeridianCargoItem item) => item.Category is
        ResourceCategory.Material or ResourceCategory.Metal or ResourceCategory.Alloy
        or ResourceCategory.Component or ResourceCategory.Module;

    private string? ReserveSurfaceFreight(StoreData data, Guid character, MeridianShipRecord ship,
        KernTripRecord trip, KernDispatchRequest request, DateTimeOffset now)
    {
        if (ship.LocationKind != "SURFACE" || trip.Stops.Any(KernNetwork.IsOrbital))
            return "surface-freight-route";
        if (!typedCargoItems.TryGetValue(request.ItemId!, out var item) || !SurfaceGoods(item))
            return "typed-cargo-item-unconfigured";
        if (!FitsTypedVolume(request.Quantity, item.VolumeM3PerUnit, KernNetwork.GeneralHoldM3))
            return "cargo-hold-capacity";
        string source = SurfaceWarehouse(trip.Stops[0]);
        string destination = SurfaceWarehouse(trip.Stops[^1]);
        string owner = character.ToString("N");
        if (!data.ResourceLedger.Balances.TryGetValue(ResourceLedgerState.Key(item.ItemId, FreightOwner, owner, source),
                out var balance) || item.Category != balance.Category || item.Unit != balance.Unit)
            return "insufficient-resource";
        string? error = ResourceLedger.Reserve(data.ResourceLedger, SurfaceFreightOperation(trip, "RESERVE", item.ItemId),
            item.ItemId, FreightOwner, owner, source, request.Quantity, now);
        if (error is not null)
            return error;
        trip.Freight = new(item.ItemId, EskinMarketCatalog.ItemName(item.ItemId), item.Unit, request.Quantity,
            source, destination, Hold(ship.Id));
        SetSurfacePhase(trip, "LOADING", now, SurfaceHandlingSeconds);
        return null;
    }

    private static bool AdvanceSurfaceFreight(StoreData data, Guid character, KernServiceRecord service,
        KernTripRecord trip, DateTimeOffset now)
    {
        if (trip.Status is not ("LOADING" or "IN_TRANSIT" or "LANDING" or "UNLOADING"))
            return false;
        var ship = data.MeridianShips.Ships[trip.ShipId];
        while (now >= trip.LegEnd)
        {
            DateTimeOffset at = trip.LegEnd;
            var freight = trip.Freight!;
            ship.UpdatedAt = at;
            switch (trip.Status)
            {
                case "LOADING":
                    if (MoveSurfaceFreight(data, character, trip, freight.SourceWarehouse, freight.HoldId, "LOAD", at,
                            release: true) is { } loadError)
                        return BlockSurfaceFreight(trip, loadError);
                    trip.Freight = freight with { LoadedAt = at };
                    SetSurfacePhase(trip, "IN_TRANSIT", at, KernNetwork.LegSeconds(trip.Stops[0], trip.Stops[1]));
                    break;
                case "IN_TRANSIT":
                    if (trip.Leg + 2 == trip.Stops.Length)
                    {
                        SetSurfacePhase(trip, "LANDING", at, SurfaceLandingSeconds);
                        break;
                    }
                    trip.Leg++;
                    ship.LocationId = trip.Stops[trip.Leg];
                    SetSurfacePhase(trip, "IN_TRANSIT", at, KernNetwork.LegSeconds(trip.Stops[trip.Leg], trip.Stops[trip.Leg + 1]));
                    break;
                case "LANDING":
                    ship.LocationId = trip.Stops[^1];
                    trip.Freight = freight with { LandedAt = at };
                    SetSurfacePhase(trip, "UNLOADING", at, SurfaceHandlingSeconds);
                    break;
                case "UNLOADING":
                    if (MoveSurfaceFreight(data, character, trip, freight.HoldId,
                            freight.DestinationWarehouse, "UNLOAD", at) is { } unloadError)
                        return BlockSurfaceFreight(trip, unloadError);
                    trip.Freight = freight with { UnloadedAt = at };
                    ship.LocationKind = "SURFACE";
                    if (ship.ProductionOrderId != null && ship.LocationId == KernNetwork.Valley)
                        ship.LocationId = MeridianLogistics.PlanetMainSpaceport;
                    trip.Status = "ARRIVED";
                    service.Deliveries++;
                    return true;
            }
        }
        return true;
    }

    private static string? LoseSurfaceFreight(StoreData data, MeridianShipRecord ship, KernTripRecord trip,
        DateTimeOffset now)
    {
        if (trip.Status is "ARRIVED" or "LOST")
            return null;
        var freight = trip.Freight!;
        string? error = freight.LoadedAt == null
            ? ResourceLedger.Release(data.ResourceLedger, SurfaceFreightOperation(trip, "LOSS_RELEASE", freight.ItemId),
                freight.ItemId, FreightOwner, ship.OwnerCharacterId.ToString("N"), freight.SourceWarehouse, freight.Quantity, now)
            : MoveSurfaceFreight(data, ship.OwnerCharacterId, trip, freight.HoldId,
                SurfaceWarehouse(ship.LocationId), "RECOVER", now);
        if (error == null)
            trip.Status = "LOST";
        return error;
    }

    private static bool BlockSurfaceFreight(KernTripRecord trip, string error)
    {
        trip.Freight = trip.Freight! with { Error = error };
        trip.Status = "BLOCKED";
        return true;
    }

    private static string? MoveSurfaceFreight(StoreData data, Guid character, KernTripRecord trip,
        string source, string destination, string phase, DateTimeOffset now, bool release = false)
    {
        var freight = trip.Freight!;
        var ledger = ResourceLedger.Clone(data.ResourceLedger);
        string owner = character.ToString("N");
        if (release && ResourceLedger.Release(ledger, SurfaceFreightOperation(trip, "RELEASE", freight.ItemId),
            freight.ItemId, FreightOwner, owner, source, freight.Quantity, now) is { } releaseError)
            return releaseError;
        var error = ResourceLedger.Transfer(ledger, SurfaceFreightOperation(trip, phase, freight.ItemId),
            freight.ItemId, FreightOwner, owner, source, destination, freight.Quantity, now);
        if (error is null)
            data.ResourceLedger = ledger;
        return error;
    }

    private static Guid SurfaceFreightOperation(KernTripRecord trip, string phase, string itemId) =>
        ModuleLedgerRequest(trip.Id, $"KERN_SURFACE_{phase}", itemId);

    private static void SetSurfacePhase(KernTripRecord trip, string status, DateTimeOffset start, int seconds)
    {
        trip.Status = status;
        trip.LegStart = start;
        trip.LegEnd = start.AddSeconds(seconds);
    }
}
