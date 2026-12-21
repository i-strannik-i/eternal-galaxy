using System.Security.Cryptography;
using System.Text.Json;

namespace EternalGalaxy.Server;

internal sealed partial class AccountStore
{
    private Dictionary<string, ProductionSiteOptions> productionSites = new(StringComparer.Ordinal);
    private Dictionary<string, BlueprintOfferOptions> blueprintOffers = new(StringComparer.Ordinal);

    internal void InitializeShipProduction(ShipProductionOptions options, DateTimeOffset now)
    {
        var sites = options.Sites.ToDictionary(x => x.SiteId, StringComparer.Ordinal);
        foreach (var site in sites.Values)
        {
            if (site.SiteId is not (ShipProductionCatalog.NewEden or ShipProductionCatalog.Meridian)
                || (!string.IsNullOrEmpty(site.InputLocationId) && !ProductionKey(site.InputLocationId))
                || (!string.IsNullOrEmpty(site.DeliveryLocationId) && !ProductionKey(site.DeliveryLocationId))
                || (site.ShipDeliveryLocationId is { } shipLocation && !ProductionKey(shipLocation))
                || site.ConcurrentOrders <= 0 || site.TickSeconds <= 0 || site.WorkTicks <= 0
                || site.StaffedShiftsUtc.Any(x => x.StartMinute < 0 || x.EndMinute > 1440 || x.EndMinute <= x.StartMinute))
                throw new InvalidOperationException($"Invalid production site configuration: {site.SiteId}.");
        }

        var offers = options.Offers.ToDictionary(x => x.OfferId, StringComparer.Ordinal);
        foreach (var offer in offers.Values)
        {
            bool replenishes = offer.RestockSeconds.HasValue || offer.RestockAmount.HasValue || offer.MaximumStock.HasValue;
            if (!ProductionKey(offer.OfferId) || !ProductionBlueprintCatalog.IsKnown(offer.BlueprintId, offer.Version)
                || offer.PriceCredits <= 0 || offer.InitialStock is null or < 0
                || (replenishes && (offer.RestockSeconds is null or <= 0 || offer.RestockAmount is null or <= 0
                    || offer.MaximumStock is null or <= 0 || offer.MaximumStock < offer.InitialStock)))
                throw new InvalidOperationException($"Invalid blueprint offer configuration: {offer.OfferId}.");
        }

        lock (gate)
        {
            if (offers.Count > 0)
            {
                var data = Read();
                bool changed = false;
                foreach (var offer in offers.Values)
                {
                    if (data.ShipProduction.Offers.TryGetValue(offer.OfferId, out var saved))
                    {
                        if (saved.BlueprintId != offer.BlueprintId || saved.Version != offer.Version
                            || saved.PriceCredits != offer.PriceCredits || saved.RemainingStock > offer.MaximumStock)
                            throw new InvalidOperationException($"Blueprint offer conflicts with persisted offer: {offer.OfferId}.");
                        continue;
                    }
                    data.ShipProduction.Offers.Add(offer.OfferId, new BlueprintOffer(offer.OfferId,
                        offer.BlueprintId, offer.Version, offer.PriceCredits, offer.InitialStock!.Value, now));
                    changed = true;
                }
                if (changed)
                    Write(data);
            }
            productionSites = sites;
            blueprintOffers = offers;
        }
    }

    internal ShipProductionResult PurchaseNpcBlueprint(Guid account, Guid character, BlueprintPurchaseRequest request,
        DateTimeOffset now) => RunShipCommand(account, character, request.RequestId, "BUY_NPC", request, now, data =>
    {
        if (request.OfferId is null || !blueprintOffers.TryGetValue(request.OfferId, out var configured)
            || !data.ShipProduction.Offers.TryGetValue(request.OfferId, out var offer))
            return new("blueprint-offer-not-found");
        if (!CanUseOrganization(data, account, request.OrganizationId))
            return new("organization-forbidden");

        if (request.EskinKernTaskId is { } taskId
            && CheckEskinKernBlueprintPurchase(data, character, taskId, offer.BlueprintId, offer.Version,
                request.OrganizationId, request.MaxPriceCredits) is { } taskError)
            return new(taskError);

        offer = Restock(offer, configured, now);
        if (offer.RemainingStock <= 0)
            return new("blueprint-offer-out-of-stock");
        if (request.MaxPriceCredits > 0 && offer.PriceCredits > request.MaxPriceCredits)
            return new("blueprint-quote-changed");
        var buyer = ProductionCitizen(data, character, now);
        if (buyer.Credits < offer.PriceCredits)
            return new("insufficient-credits");

        var blueprint = CreateBlueprint(data.ShipProduction, character, request.OrganizationId,
            offer.BlueprintId, offer.Version, new("NPC_OFFER", offer.OfferId, request.RequestId.ToString("N")), now);
        buyer.Credits -= offer.PriceCredits;
        buyer.Revision++;
        data.ShipProduction.Offers[offer.OfferId] = offer with { RemainingStock = offer.RemainingStock - 1 };
        RecordEskinKernStep(data, character, request.EskinKernTaskId,
            new(request.RequestId, "BLUEPRINT_PURCHASE", blueprint.BlueprintInstanceId, now, offer.PriceCredits));
        return new(Blueprint: blueprint,
            Trade: new(blueprint.BlueprintInstanceId, offer.PriceCredits, buyer.Credits));
    });

    internal ShipProductionResult GrantBlueprintFromTrustedSystem(Guid account, Guid character,
        BlueprintGrantRequest request, DateTimeOffset now) =>
        RunShipCommand(account, character, request.RequestId, "TRUSTED_GRANT", request, now, data =>
    {
        var source = request.Source;
        if (source is null || source.Kind is not ("RESEARCH" or "CONTRACT" or "MISSION" or "EXPEDITION")
            || !ProductionKey(source.SourceId) || !ProductionKey(source.EventId))
            return new("invalid-blueprint-provenance");
        if (!ProductionBlueprintCatalog.IsKnown(request.BlueprintId, request.Version))
            return new("blueprint-version-not-found");
        if (!CanUseOrganization(data, account, request.OrganizationId))
            return new("organization-forbidden");

        string eventKey = JsonSerializer.Serialize(new[] { source.Kind, source.SourceId, source.EventId });
        if (data.ShipProduction.GrantEvents.ContainsKey(eventKey))
            return new("blueprint-event-already-granted");

        var blueprint = CreateBlueprint(data.ShipProduction, character, request.OrganizationId,
            request.BlueprintId, request.Version, source, now);
        data.ShipProduction.GrantEvents.Add(eventKey, blueprint.BlueprintInstanceId);
        return new(Blueprint: blueprint);
    });

    internal ShipProductionResult ListBlueprintForSale(Guid account, Guid character, BlueprintListRequest request,
        DateTimeOffset now) => RunShipCommand(account, character, request.RequestId, "LIST", request, now, data =>
    {
        if (request.PriceCredits <= 0 || request.ExpiresAt <= now)
            return new("invalid-blueprint-listing");
        var state = data.ShipProduction;
        if (!state.Blueprints.TryGetValue(request.BlueprintInstanceId, out var blueprint)
            || !CanUseBlueprint(data, account, character, blueprint))
            return new("blueprint-not-found");
        if (blueprint.State != "AVAILABLE")
            return new("blueprint-unavailable");

        var listing = new BlueprintListing(Guid.NewGuid(), blueprint.BlueprintInstanceId, blueprint.BlueprintId, blueprint.Version, account, character,
            request.PriceCredits, now, request.ExpiresAt.ToUniversalTime(), "ACTIVE");
        state.Listings.Add(listing.ListingId, listing);
        blueprint = ChangeBlueprintState(state, blueprint, "LISTED_ESCROW");
        return new(Blueprint: blueprint, Listing: listing);
    });

    internal ShipProductionResult CancelBlueprintListing(Guid account, Guid character, Guid listingId,
        Guid requestId, DateTimeOffset now) =>
        RunShipCommand(account, character, requestId, "CANCEL_LISTING", listingId, now, data =>
    {
        if (!data.ShipProduction.Listings.TryGetValue(listingId, out var listing)
            || listing.SellerAccountId != account || listing.SellerCharacterId != character)
            return new("blueprint-listing-not-found");
        return CloseListing(data.ShipProduction, listing, "CANCELLED", now);
    });

    internal ShipProductionResult BuyBlueprintListing(Guid account, Guid character, Guid listingId,
        BlueprintBuyRequest request, DateTimeOffset now) =>
        RunShipCommand(account, character, request.RequestId, "BUY_LISTING", new { listingId, request }, now, data =>
    {
        if (!CanUseOrganization(data, account, request.OrganizationId))
            return new("organization-forbidden");
        var state = data.ShipProduction;
        if (!state.Listings.TryGetValue(listingId, out var listing) || listing.State != "ACTIVE"
            || listing.ExpiresAt <= now)
            return new("blueprint-listing-unavailable");
        if (listing.SellerAccountId == account)
            return new("blueprint-self-purchase");
        if (!state.Blueprints.TryGetValue(listing.BlueprintInstanceId, out var blueprint)
            || blueprint.State != "LISTED_ESCROW"
            || !CanUseBlueprint(data, listing.SellerAccountId, listing.SellerCharacterId, blueprint))
            return new("blueprint-escrow-unavailable");

        if (request.EskinKernTaskId is { } taskId
            && CheckEskinKernBlueprintPurchase(data, character, taskId, listing.BlueprintId, listing.Version,
                request.OrganizationId, request.MaxPriceCredits) is { } taskError)
            return new(taskError);

        var buyer = ProductionCitizen(data, character, now);
        var seller = ProductionCitizen(data, listing.SellerCharacterId, now);
        if (buyer.Credits < listing.PriceCredits)
            return new("insufficient-credits");
        if (seller.Credits > long.MaxValue - listing.PriceCredits)
            return new("credits-overflow");

        if (request.MaxPriceCredits > 0 && listing.PriceCredits > request.MaxPriceCredits)
            return new("blueprint-quote-changed");
        buyer.Credits -= listing.PriceCredits;
        buyer.Revision++;
        seller.Credits += listing.PriceCredits;
        seller.Revision++;
        blueprint = ChangeBlueprintState(state, blueprint with
        {
            OwnerKind = request.OrganizationId.HasValue ? "ORGANIZATION" : "CHARACTER",
            OwnerId = request.OrganizationId ?? character,
            AcquiredAt = now
        }, "AVAILABLE");
        listing = listing with { State = "SOLD", ClosedAt = now, BuyerCharacterId = character };
        state.Listings[listingId] = listing;
        RecordEskinKernStep(data, character, request.EskinKernTaskId,
            new(request.RequestId, "BLUEPRINT_PURCHASE", blueprint.BlueprintInstanceId, now, listing.PriceCredits));
        return new(Blueprint: blueprint, Listing: listing,
            Trade: new(blueprint.BlueprintInstanceId, listing.PriceCredits, buyer.Credits));
    });

    internal BlueprintInstance[]? GetBlueprints(Guid account, Guid character, Guid? organizationId)
    {
        lock (gate)
        {
            var data = Read();
            if (!OwnsCharacter(data, account, character) || !CanUseOrganization(data, account, organizationId))
                return null;
            return data.ShipProduction.Blueprints.Values.Where(x => x.OwnerId == (organizationId ?? character)
                && x.OwnerKind == (organizationId.HasValue ? "ORGANIZATION" : "CHARACTER") && x.State != "CONSUMED")
                .OrderBy(x => x.AcquiredAt).ThenBy(x => x.BlueprintInstanceId).ToArray();
        }
    }

    internal BlueprintOffer[]? GetBlueprintOffers(Guid account, Guid character, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            return !OwnsCharacter(data, account, character) ? null : data.ShipProduction.Offers.Values
                .Where(x => blueprintOffers.ContainsKey(x.OfferId))
                .Select(x => Restock(x, blueprintOffers[x.OfferId], now))
                .OrderBy(x => x.OfferId, StringComparer.Ordinal).ToArray();
        }
    }

    internal BlueprintListing[]? GetBlueprintListings(Guid account, Guid character, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            return !OwnsCharacter(data, account, character) ? null : data.ShipProduction.Listings.Values
                .Where(x => x.State == "ACTIVE" && x.ExpiresAt > now)
                .OrderBy(x => x.CreatedAt).ThenBy(x => x.ListingId).ToArray();
        }
    }

    private ShipProductionResult RunShipCommand<T>(Guid account, Guid character, Guid requestId,
        string operation, T payload, DateTimeOffset now, Func<StoreData, ShipProductionResult> apply)
    {
        if (requestId == Guid.Empty)
            return new("invalid-request-id");

        string fingerprint = Convert.ToHexString(SHA256.HashData(
            JsonSerializer.SerializeToUtf8Bytes(new { operation, account, character, payload })));
        lock (gate)
        {
            var data = Read();
            if (!OwnsCharacter(data, account, character))
                return new("character-not-found");
            if (data.ShipProduction.Receipts.TryGetValue(requestId, out var prior))
                return prior.Fingerprint == fingerprint ? prior.Result : new("request-id-conflict");

            var result = apply(data);
            if (result.Error is not null)
                data = Read(); // Discard tentative changes, including lazy wallet initialization.
            data.ShipProduction.Receipts.Add(requestId, new(fingerprint, result, now));
            Write(data);
            return result;
        }
    }

    private static BlueprintInstance CreateBlueprint(ShipProductionState state, Guid character, Guid? organization,
        string blueprintId, string version, BlueprintProvenance provenance, DateTimeOffset now)
    {
        var blueprint = new BlueprintInstance(Guid.NewGuid(), blueprintId, version,
            organization.HasValue ? "ORGANIZATION" : "CHARACTER", organization ?? character,
            provenance, now, 1, "AVAILABLE");
        state.Blueprints.Add(blueprint.BlueprintInstanceId, blueprint);
        return blueprint;
    }

    private static BlueprintInstance ChangeBlueprintState(ShipProductionState state, BlueprintInstance blueprint,
        string next)
    {
        blueprint = blueprint with { State = next, Revision = checked(blueprint.Revision + 1) };
        state.Blueprints[blueprint.BlueprintInstanceId] = blueprint;
        return blueprint;
    }

    private static ShipProductionResult CloseListing(ShipProductionState state, BlueprintListing listing,
        string status, DateTimeOffset now)
    {
        if (listing.State != "ACTIVE" || !state.Blueprints.TryGetValue(listing.BlueprintInstanceId, out var blueprint)
            || blueprint.State != "LISTED_ESCROW")
            return new("blueprint-escrow-unavailable");
        state.Listings[listing.ListingId] = listing with { State = status, ClosedAt = now };
        return new(Blueprint: ChangeBlueprintState(state, blueprint, "AVAILABLE"),
            Listing: state.Listings[listing.ListingId]);
    }

    private static BlueprintOffer Restock(BlueprintOffer offer, BlueprintOfferOptions configured, DateTimeOffset now)
    {
        if (configured.RestockSeconds is not int seconds || now <= offer.RestockedAt)
            return offer;
        long periods = (now - offer.RestockedAt).Ticks / TimeSpan.FromSeconds(seconds).Ticks;
        if (periods == 0)
            return offer;
        int maximum = configured.MaximumStock!.Value;
        int amount = configured.RestockAmount!.Value;
        long neededPeriods = (maximum - (long)offer.RemainingStock + amount - 1) / amount;
        int stock = periods >= neededPeriods ? maximum : (int)(offer.RemainingStock + periods * amount);
        return offer with
        {
            RemainingStock = stock,
            RestockedAt = offer.RestockedAt.AddTicks(periods * TimeSpan.FromSeconds(seconds).Ticks)
        };
    }

    private static EdenCitizen ProductionCitizen(StoreData data, Guid character, DateTimeOffset now)
    {
        if (!data.EdenCitizens.TryGetValue(character, out var citizen))
            data.EdenCitizens.Add(character, citizen = new());
        NewEdenEconomy.AdvanceCitizen(citizen, now);
        return citizen;
    }

    private static bool OwnsCharacter(StoreData data, Guid account, Guid character) =>
        data.Characters.Any(x => x.Account == account && x.Character.Id == character);

    private static bool CanUseBlueprint(StoreData data, Guid account, Guid character, BlueprintInstance blueprint) =>
        blueprint.OwnerKind switch
        {
            "CHARACTER" => blueprint.OwnerId == character,
            "ORGANIZATION" => CanUseOrganization(data, account, blueprint.OwnerId),
            _ => false
        };

    private static bool CanUseOrganization(StoreData data, Guid account, Guid? organization) =>
        organization is null || data.Organizations.Any(x => x.Id == organization
            && x.Members.Any(member => member.AccountId == account && member.Role == "owner"));

    private static bool ProductionKey(string value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= 128 && value == value.Trim() && !value.Contains('|');
}
