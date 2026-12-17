namespace EternalGalaxy.Server;

internal sealed partial class AccountStore
{
    private Dictionary<string, NewEdenDepositOptions> industryDeposits = new(StringComparer.Ordinal);
    private int dailyExtractionLimitPu;

    internal void InitializeNewEdenIndustry(NewEdenIndustryOptions options)
    {
        if (options.Deposits.Length > 0 && options.DailyExtractionLimitPu <= 0)
            throw new InvalidOperationException("New Eden industry requires a positive extraction limit.");

        var definitions = new Dictionary<string, NewEdenDepositOptions>(StringComparer.Ordinal);
        foreach (var deposit in options.Deposits)
        {
            if (!ProductionKey(deposit.DepositId) || !ProductionKey(deposit.RegionId)
                || !NewEdenIndustryCatalog.IsOre(deposit.OreItemId) || deposit.InitialReservePu <= 0
                || !double.IsFinite(deposit.Latitude) || deposit.Latitude is < -90 or > 90
                || !double.IsFinite(deposit.Longitude) || deposit.Longitude is < -180 or > 180
                || !definitions.TryAdd(deposit.DepositId, deposit))
                throw new InvalidOperationException($"Invalid New Eden deposit configuration: {deposit.DepositId}.");
        }

        lock (gate)
        {
            if (definitions.Count > 0)
            {
                var data = Read();
                bool added = false;
                foreach (var definition in definitions.Values)
                {
                    var deposit = new NewEdenDeposit(definition.DepositId, definition.OreItemId,
                        definition.RegionId, definition.Latitude, definition.Longitude,
                        definition.InitialReservePu, definition.InitialReservePu);
                    if (data.NewEdenIndustry.Deposits.TryGetValue(deposit.DepositId, out var saved))
                    {
                        if (saved.RemainingPu < 0 || saved.RemainingPu > saved.InitialReservePu
                            || saved with { RemainingPu = saved.InitialReservePu } != deposit)
                            throw new InvalidOperationException($"New Eden deposit conflicts with its save: {deposit.DepositId}.");
                        continue;
                    }
                    data.NewEdenIndustry.Deposits.Add(deposit.DepositId, deposit);
                    added = true;
                }
                if (added)
                    Write(data);
            }
            industryDeposits = definitions;
            dailyExtractionLimitPu = options.DailyExtractionLimitPu;
        }
    }

    internal DepositView[]? GetNewEdenDeposits(Guid account, Guid character)
    {
        lock (gate)
        {
            var data = Read();
            if (!OwnsCharacter(data, account, character))
                return null;
            return industryDeposits.Values.OrderBy(x => x.DepositId, StringComparer.Ordinal)
                .Select(x => new DepositView(data.NewEdenIndustry.Deposits[x.DepositId], x.Accessible)).ToArray();
        }
    }

    internal ShipProductionResult ExtractNewEdenOre(Guid account, Guid character,
        NewEdenExtractRequest request, DateTimeOffset now) =>
        RunShipCommand(account, character, request.RequestId, "NEW_EDEN_EXTRACT", request, now,
            data => ApplyNewEdenExtraction(data, character, request, now));

    private ShipProductionResult ApplyNewEdenExtraction(StoreData data, Guid character,
        NewEdenExtractRequest request, DateTimeOffset now)
    {
        if (string.IsNullOrEmpty(request.DepositId) || request.QuantityPu <= 0)
            return new("invalid-industry-quantity");
        if (!industryDeposits.TryGetValue(request.DepositId, out var configured)
            || !data.NewEdenIndustry.Deposits.TryGetValue(request.DepositId, out var deposit))
            return new("deposit-not-found");
        if (!configured.Accessible)
            return new("deposit-inaccessible");
        if (!data.EdenCitizens.TryGetValue(character, out var citizen) || !citizen.Permit)
            return new("permit-required");
        if (deposit.RemainingPu < request.QuantityPu)
            return new("deposit-exhausted");
        if (!productionSites.TryGetValue(ShipProductionCatalog.NewEden, out var site)
            || string.IsNullOrEmpty(site.InputLocationId))
            return new("production-site-unconfigured");

        int day = DateOnly.FromDateTime(now.UtcDateTime).DayNumber;
        var quota = data.NewEdenIndustry.ExtractionQuotas.GetValueOrDefault(character);
        if (quota is not null && day < quota.UtcDay)
            return new("industry-clock-regressed");
        int extracted = quota?.UtcDay == day ? quota.ExtractedPu : 0;
        if (request.QuantityPu > dailyExtractionLimitPu - extracted)
            return new("quota-exhausted");

        ProductionInput[] outputs = [new(deposit.OreItemId, ResourceCategory.Ore, "PU", request.QuantityPu)];
        if (ApplyNewEdenIndustry(data, character, request.RequestId, site.InputLocationId,
            [], outputs, now) is { } error)
            return new(error);

        deposit = deposit with { RemainingPu = deposit.RemainingPu - request.QuantityPu };
        data.NewEdenIndustry.Deposits[deposit.DepositId] = deposit;
        data.NewEdenIndustry.ExtractionQuotas[character] = new(day, extracted + request.QuantityPu);
        return new(Industry: new(site.InputLocationId, outputs, deposit));
    }

    internal ShipProductionResult ProcessNewEdenMaterials(Guid account, Guid character,
        NewEdenProcessRequest request, DateTimeOffset now) =>
        RunShipCommand(account, character, request.RequestId, "NEW_EDEN_PROCESS", request, now, data =>
        {
            if (request.Batches is <= 0 or > int.MaxValue / 100)
                return new("invalid-industry-quantity");
            var recipe = NewEdenIndustryCatalog.Recipes.FirstOrDefault(x =>
                x.Id == request.RecipeId && x.Version == request.Version);
            if (recipe is null)
                return new("industry-recipe-not-found");
            if (!productionSites.TryGetValue(ShipProductionCatalog.NewEden, out var site)
                || !site.EnableMaterialProcessing)
                return new("production-site-unconfigured");
            if (SiteIssue(site, now) is { } issue)
                return new(issue);

            ProductionInput[] inputs = Scale(recipe.Inputs, request.Batches);
            ProductionInput[] outputs = Scale(recipe.Outputs, request.Batches);
            if (ApplyNewEdenIndustry(data, character, request.RequestId, site.InputLocationId,
                inputs, outputs, now) is { } error)
                return new(error);
            return new(Industry: new(site.InputLocationId, outputs));
        });

    private static ProductionInput[] Scale(IReadOnlyList<ProductionInput> items, int batches) =>
        items.Select(item => item with { Quantity = checked(item.Quantity * batches) }).ToArray();

    private static string? ApplyNewEdenIndustry(StoreData data, Guid character, Guid request,
        string location, IReadOnlyList<ProductionInput> inputs, IReadOnlyList<ProductionInput> outputs, DateTimeOffset now)
    {
        var candidate = ResourceLedger.Clone(data.ResourceLedger);
        const string ownerType = "CHARACTER";
        string ownerId = character.ToString("N");
        foreach (var input in inputs)
        {
            var key = ResourceLedgerState.Key(input.ItemId, ownerType, ownerId, location);
            if (!candidate.Balances.TryGetValue(key, out var balance))
                return "insufficient-resource";
            if (balance.Category != input.Category || balance.Unit != input.Unit
                || balance.Quantity != decimal.Truncate(balance.Quantity)
                || balance.Reserved != decimal.Truncate(balance.Reserved))
                return "resource-definition-conflict";
            var id = ModuleLedgerRequest(request, "NEW_EDEN_INDUSTRY_CONSUME", input.ItemId);
            if (ResourceLedger.Consume(candidate, id, input.ItemId, ownerType, ownerId,
                location, input.Quantity, now) is { } error)
                return error;
        }

        foreach (var output in outputs)
        {
            var key = ResourceLedgerState.Key(output.ItemId, ownerType, ownerId, location);
            if (candidate.Balances.TryGetValue(key, out var balance)
                && (balance.Quantity != decimal.Truncate(balance.Quantity)
                    || balance.Reserved != decimal.Truncate(balance.Reserved)))
                return "resource-definition-conflict";
            var id = ModuleLedgerRequest(request, "NEW_EDEN_INDUSTRY_OUTPUT", output.ItemId);
            if (ResourceLedger.Credit(candidate, id, output.ItemId, output.Category, ownerType, ownerId,
                location, output.Quantity, output.Unit, now, "NEW_EDEN_INDUSTRY_OUTPUT") is { } error)
                return error;
        }

        if (ResourceLedger.ValidateInvariants(candidate) is { } invalid)
            return invalid;
        data.ResourceLedger = candidate;
        return null;
    }
}
