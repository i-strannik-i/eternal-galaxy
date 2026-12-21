namespace EternalGalaxy.Server;

internal sealed record EskinAgentCommand(Guid RequestId, string? Action, string? ShipId, string? ListingId,
    long MaxCredits, string? DepositId, int QuantityPu, string? ContractorId = null);
internal sealed record EskinMiningCrew(string Id, string Name, long CreditsPerPu);
internal sealed record EskinAgentShip(Guid ShipId, string DisplayName);
internal sealed record EskinAgentOffer(Guid ListingId, string ItemId, int Quantity, long PriceCredits)
{
    public string ItemName => EskinMarketCatalog.ItemName(ItemId);
}
internal sealed record EskinAgentDeposit(string DepositId, string OreItemId, int RemainingPu)
{
    public string OreName => EskinMarketCatalog.ItemName(OreItemId);
}
internal sealed record EskinAgentReceipt(string ItemId, int Quantity, string LocationId, long SpentCredits)
{
    public string ItemName => EskinMarketCatalog.ItemName(ItemId);
}
internal sealed record EskinAgentOrder(Guid AccountId, Guid CharacterId, EskinAgentCommand Command,
    DateTimeOffset CreatedAt, string State = "QUEUED", DateTimeOffset? CompletedAt = null,
    EskinAgentReceipt? Receipt = null, string? Error = null, EskinMiningCrew? MiningCrew = null);
internal sealed record EskinAgentSnapshot(long Credits, bool MiningPermit, EskinAgentShip[] Ships,
    EskinAgentOffer[] Offers, EskinAgentDeposit[] Deposits, EskinAgentOrder[] Orders, EskinMiningCrew? MiningCrew,
    bool MiningCrewBusy);

internal sealed record EskinAgentHistory(EskinAgentOrder[] Orders, Guid? NextBefore);

internal sealed partial class AccountStore
{
    private const string AgentTrade = "TRADE_BUY";
    private const string AgentMining = "MINE_SURFACE";
    private static readonly EskinMiningCrew QuarryCrew = new("NEW_EDEN_QUARRY_CREW", "Бригада Романа", 1);

    internal EskinAgentSnapshot? GetEskinAgents(Guid account, Guid character, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            if (!OwnsCharacter(data, account, character))
                return null;

            var citizen = data.EdenCitizens.GetValueOrDefault(character) ?? new EdenCitizen();
            var ships = data.MeridianShips.Ships.Values
                .Where(ship => ReadyTradeShip(ship, account, character))
                .OrderBy(ship => ship.Id)
                .Select(ship => new EskinAgentShip(ship.Id, MeridianShipClassCatalog.GetRequired(ship.ClassId).DisplayName))
                .ToArray();
            var offers = data.ShipProduction.GoodsListings.Values
                .Where(listing => AvailableAgentLot(listing, account, now))
                .OrderBy(listing => listing.PriceCredits).ThenBy(listing => listing.Id)
                .Select(listing => new EskinAgentOffer(listing.Id, listing.ItemId, listing.Quantity, listing.PriceCredits))
                .ToArray();
            var deposits = industryDeposits.Values.Where(deposit => deposit.Accessible)
                .Select(deposit => data.NewEdenIndustry.Deposits[deposit.DepositId])
                .Where(deposit => deposit.RemainingPu > 0)
                .OrderBy(deposit => deposit.DepositId, StringComparer.Ordinal)
                .Select(deposit => new EskinAgentDeposit(deposit.DepositId, deposit.OreItemId, deposit.RemainingPu))
                .ToArray();
            var orders = data.EskinAgentOrders.Values.Where(order => order.AccountId == account && order.CharacterId == character)
                .OrderBy(order => order.State != "QUEUED").ThenByDescending(order => order.CreatedAt).Take(20).ToArray();
            return new(citizen.Credits, citizen.Permit, ships, offers, deposits, orders,
                industryDeposits.Count == 0 ? null : QuarryCrew, MiningCrewBusy(data));
        }
    }

    internal (EskinAgentHistory? History, string? Error) GetEskinAgentHistory(Guid account, Guid character, Guid? before)
    {
        const int pageSize = 20;
        lock (gate)
        {
            var data = Read();
            if (!OwnsCharacter(data, account, character))
                return (null, "character-not-found");

            bool IsHistory(EskinAgentOrder order) => order.AccountId == account && order.CharacterId == character
                && order.State is "COMPLETED" or "FAILED" && order.CompletedAt.HasValue;

            var orders = data.EskinAgentOrders.Values.Where(IsHistory);
            if (before is { } cursor)
            {
                if (!data.EskinAgentOrders.TryGetValue(cursor, out var anchor) || !IsHistory(anchor))
                    return (null, "invalid-history-cursor");

                orders = orders.Where(order => order.CompletedAt < anchor.CompletedAt
                    || order.CompletedAt == anchor.CompletedAt && order.Command.RequestId.CompareTo(cursor) < 0);
            }

            var page = orders.OrderByDescending(order => order.CompletedAt)
                .ThenByDescending(order => order.Command.RequestId).Take(pageSize + 1).ToArray();
            Guid? next = page.Length > pageSize ? page[pageSize - 1].Command.RequestId : null;
            return (new EskinAgentHistory(page.Take(pageSize).ToArray(), next), null);
        }
    }

    internal (EskinAgentOrder? Order, string? Error) QueueEskinAgent(Guid account, Guid character,
        EskinAgentCommand command, DateTimeOffset now)
    {
        if (command.RequestId == Guid.Empty)
            return (null, "invalid-request-id");
        lock (gate)
        {
            var data = Read();
            if (!OwnsCharacter(data, account, character))
                return (null, "character-not-found");
            if (data.EskinAgentOrders.TryGetValue(command.RequestId, out var saved))
                return saved.AccountId == account && saved.CharacterId == character && saved.Command == command
                    ? (saved, null) : (null, "request-id-conflict");

            if (command.Action == AgentMining && command.ContractorId != QuarryCrew.Id)
                return (null, "mining-crew-required");
            var order = new EskinAgentOrder(account, character, command, now,
                MiningCrew: command.Action == AgentMining ? QuarryCrew : null);
            if (ValidateAgentOrder(data, order, now) is { } error)
                return (null, error);
            if (order.MiningCrew is not null && MiningCrewBusy(data))
                return (null, "mining-crew-busy");
            if (data.EskinAgentOrders.Values.Any(previous => previous.AccountId == account
                && previous.CharacterId == character && previous.State == "QUEUED"
                && previous.Command.Action == command.Action
                && (command.Action == AgentMining || Guid.Parse(previous.Command.ShipId!) == Guid.Parse(command.ShipId!))))
                return (null, "agent-busy");

            data.EskinAgentOrders.Add(command.RequestId, order);
            Write(data);
            return (order, null);
        }
    }

    private string? ValidateAgentOrder(StoreData data, EskinAgentOrder order, DateTimeOffset now)
    {
        var command = order.Command;
        if (command.Action == AgentTrade)
        {
            if (!Guid.TryParse(command.ShipId, out Guid shipId) || !Guid.TryParse(command.ListingId, out Guid listingId)
                || command.MaxCredits <= 0 || !string.IsNullOrEmpty(command.DepositId) || command.QuantityPu != 0
                || !string.IsNullOrEmpty(command.ContractorId))
                return "invalid-agent-command";
            if (!data.MeridianShips.Ships.TryGetValue(shipId, out var ship)
                || !ReadyTradeShip(ship, order.AccountId, order.CharacterId))
                return "agent-trade-ship-unavailable";
            if (!data.ShipProduction.GoodsListings.TryGetValue(listingId, out var listing)
                || !AvailableAgentLot(listing, order.AccountId, now))
                return "agent-station-lot-unavailable";
            if (listing.PriceCredits > command.MaxCredits)
                return "agent-price-limit";
            if ((data.EdenCitizens.GetValueOrDefault(order.CharacterId)?.Credits ?? new EdenCitizen().Credits) < listing.PriceCredits)
                return "insufficient-credits";
            return null;
        }
        if (command.Action != AgentMining || !string.IsNullOrEmpty(command.ShipId)
            || !string.IsNullOrEmpty(command.ListingId)
            || string.IsNullOrEmpty(command.DepositId) || command.DepositId.Length > 128 || command.QuantityPu <= 0)
            return "invalid-agent-command";
        var citizen = data.EdenCitizens.GetValueOrDefault(order.CharacterId);
        if (citizen?.Permit != true)
            return "permit-required";
        if (order.MiningCrew is { } crew)
        {
            long cost = crew.CreditsPerPu * command.QuantityPu;
            if (command.ContractorId != crew.Id || cost <= 0 || command.MaxCredits < cost)
                return "agent-price-limit";
            if (citizen.Credits < cost)
                return "insufficient-credits";
            if (data.EdenDistrict.Treasury > long.MaxValue - cost)
                return "mining-fee-unavailable";
        }
        if (!industryDeposits.TryGetValue(command.DepositId, out var config) || !config.Accessible)
            return "deposit-inaccessible";
        return data.NewEdenIndustry.Deposits[command.DepositId].RemainingPu < command.QuantityPu
            ? "deposit-exhausted" : null;
    }

    private bool AdvanceEskinAgents(StoreData data, DateTimeOffset now)
    {
        var queued = data.EskinAgentOrders.Values.Where(order => order.State == "QUEUED" && order.CreatedAt <= now)
            .OrderBy(order => order.CreatedAt).ThenBy(order => order.Command.RequestId).ToArray();
        foreach (var order in queued)
        {
            var command = order.Command;
            string? error = OwnsCharacter(data, order.AccountId, order.CharacterId)
                ? ValidateAgentOrder(data, order, now) : "character-not-found";
            EskinAgentReceipt? receipt = null;
            if (error is null && command.Action == AgentTrade)
            {
                var result = ApplyMarketGoodsPurchase(data, order.AccountId, order.CharacterId,
                    Guid.Parse(command.ListingId!), now);
                error = result.Error;
                if (result.GoodsListing is { } lot)
                    receipt = new(lot.ItemId, lot.Quantity, lot.LocationId, lot.PriceCredits);
            }
            else if (error is null)
            {
                var result = ApplyNewEdenExtraction(data, order.CharacterId,
                    new NewEdenExtractRequest(ModuleLedgerRequest(command.RequestId, "ESKIN_AGENT", AgentMining),
                        command.DepositId!, command.QuantityPu), now);
                error = result.Error;
                if (result.Industry is { } industry)
                {
                    var output = industry.Outputs.Single();
                    long fee = (order.MiningCrew?.CreditsPerPu ?? 0) * command.QuantityPu;
                    if (fee > 0)
                    {
                        var citizen = data.EdenCitizens[order.CharacterId];
                        citizen.Credits -= fee;
                        citizen.Revision++;
                        data.EdenDistrict.Treasury += fee;
                    }
                    receipt = new(output.ItemId, output.Quantity, industry.LocationId, fee);
                }
            }
            data.EskinAgentOrders[command.RequestId] = order with
            {
                State = receipt is null ? "FAILED" : "COMPLETED", CompletedAt = now, Receipt = receipt, Error = error
            };
        }
        return queued.Length != 0;
    }

    private static bool MiningCrewBusy(StoreData data) => data.EskinAgentOrders.Values.Any(order =>
        order.State == "QUEUED" && order.MiningCrew?.Id == QuarryCrew.Id);

    private static bool AvailableAgentLot(GoodsMarketListing listing, Guid account, DateTimeOffset now) =>
        listing.SellerAccountId != account && listing.State == "ACTIVE" && listing.ExpiresAt > now
        && listing.LocationId == MeridianLogistics.StationCargoTerminal;

    private static bool ReadyTradeShip(MeridianShipRecord ship, Guid account, Guid character) =>
        ship.OwnerKind == "PLAYER" && ship.OwnerAccountId == account && ship.OwnerCharacterId == character
        && ship.OperationalStatus == "OPERATIONAL" && ship.StationPresence == "DOCKED"
        && ship.LocationId == ShipProductionCatalog.Meridian
        && (ship.ClassId is "TRANSPORTER" or "KBT" || ship.VariantId == "INDUSTRIAL_HEAVY_CARGO");
}

internal static class EskinAgentEndpoints
{
    internal static void MapEskinAgents(this WebApplication app, Func<HttpContext, string?> bearer)
    {
        var routes = app.MapGroup("/characters/{id:guid}/eskin/agents");
        routes.MapGet("", (Guid id, HttpContext context, AccountStore store, TimeProvider time) =>
        {
            var now = time.GetUtcNow();
            return store.Authenticate(bearer(context), now) is not { } account ? Results.Unauthorized()
                : store.GetEskinAgents(account, id, now) is { } snapshot ? Results.Ok(snapshot) : Results.NotFound();
        });
        routes.MapGet("/history", (Guid id, Guid? before, HttpContext context, AccountStore store, TimeProvider time) =>
        {
            if (store.Authenticate(bearer(context), time.GetUtcNow()) is not { } account)
                return Results.Unauthorized();
            var result = store.GetEskinAgentHistory(account, id, before);
            if (result.History is { } history)
                return Results.Ok(history);
            return result.Error == "character-not-found" ? Results.NotFound() : Results.BadRequest(new { error = result.Error });
        });
        routes.MapPost("", (Guid id, EskinAgentCommand command, HttpContext context, AccountStore store, TimeProvider time) =>
        {
            var now = time.GetUtcNow();
            if (store.Authenticate(bearer(context), now) is not { } account)
                return Results.Unauthorized();
            var result = store.QueueEskinAgent(account, id, command, now);
            if (result.Order is { } order)
                return Results.Accepted(value: order);
            return result.Error == "character-not-found" ? Results.NotFound(new { error = result.Error })
                : Results.Conflict(new { error = result.Error });
        });
    }
}
