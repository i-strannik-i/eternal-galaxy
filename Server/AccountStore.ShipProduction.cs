using System.Security.Cryptography;
using System.Text;

namespace EternalGalaxy.Server;

internal sealed partial class AccountStore
{
    internal ShipProductionResult RequestShipBuild(Guid account, Guid character, BuildOrderRequest request,
        DateTimeOffset now) => RunShipCommand(account, character, request.RequestId, "REQUEST_BUILD", request, now, data =>
    {
        var state = data.ShipProduction;
        if (!state.Blueprints.TryGetValue(request.BlueprintInstanceId, out var blueprint)
            || !CanUseBlueprint(data, account, character, blueprint))
            return new("blueprint-not-found");
        if (blueprint.State != "AVAILABLE")
            return new("blueprint-unavailable");
        if (request.EskinKernTaskId is { } taskId)
        {
            if (CheckEskinKernStep(data, character, taskId) is { } taskError)
                return new(taskError);
            if (blueprint.BlueprintId != EskinKernBlueprint || blueprint.OwnerKind != "CHARACTER"
                || !ShipProductionCatalog.IsCurrent(blueprint.BlueprintId, blueprint.Version))
                return new("eskin-task-invalid-step");
        }

        var bom = ShipProductionCatalog.Find(blueprint.BlueprintId, blueprint.Version);
        if (bom is null)
            return new("blueprint-version-not-found");
        if (request.SiteId != bom.SiteId)
            return new("wrong-production-site");
        if (!productionSites.TryGetValue(bom.SiteId, out var site))
            return new("production-site-unconfigured");
        if (SiteIssue(site, now) is { } problem)
            return new(problem);

        Guid? organization = blueprint.OwnerKind == "ORGANIZATION" ? blueprint.OwnerId : null;
        var order = new BuildOrder(Guid.NewGuid(), request.RequestId, account, character, organization,
            blueprint.BlueprintInstanceId, blueprint.BlueprintId, blueprint.Version, bom.VariantId, bom.ClassId, bom.SiteId,
            site.InputLocationId, site.ShipOutputLocation, bom.Inputs, site.WorkTicks, site.TickSeconds,
            now, now, "REQUESTED", [new("REQUESTED", now)]);
        order = order.Move("VALIDATING", now);
        var shortfalls = FindShortfalls(data.ResourceLedger, order);
        if (shortfalls.Length > 0)
            return new("production-inputs-missing", Shortfalls: shortfalls);
        if (ApplyBuildInputs(data, order, "RESERVE", now) is { } error)
            return new(error);

        ChangeBlueprintState(state, blueprint, "RESERVED_FOR_BUILD");
        state.Orders.Add(order.BuildOrderId, order = order.Move("MATERIALS_RESERVED", now));
        RecordEskinKernStep(data, character, request.EskinKernTaskId,
            new(request.RequestId, "SHIP_ORDER", order.BuildOrderId, now));
        return new(Order: order);
    });

    internal ShipProductionResult PreviewShipBuild(Guid account, Guid character, Guid blueprintId,
        string siteId, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            if (!OwnsCharacter(data, account, character))
                return new("character-not-found");
            if (!data.ShipProduction.Blueprints.TryGetValue(blueprintId, out var blueprint)
                || !CanUseBlueprint(data, account, character, blueprint))
                return new("blueprint-not-found");
            if (ShipProductionCatalog.Find(blueprint.BlueprintId, blueprint.Version) is not { } bom)
                return new("blueprint-version-not-found");
            if (siteId != bom.SiteId)
                return new("wrong-production-site");
            if (!productionSites.TryGetValue(siteId, out var site))
                return new("production-site-unconfigured");

            return new(SiteIssue(site, now), Blueprint: blueprint,
                Shortfalls: FindShortfalls(data.ResourceLedger, bom.Inputs, blueprint.OwnerKind,
                    blueprint.OwnerId, site.InputLocationId));
        }
    }

    internal ShipProductionResult CancelShipBuild(Guid account, Guid character, Guid orderId, Guid requestId,
        DateTimeOffset now) => RunShipCommand(account, character, requestId, "CANCEL_BUILD", orderId, now, data =>
    {
        var state = data.ShipProduction;
        if (!state.Orders.TryGetValue(orderId, out var order) || !CanManageOrder(data, account, character, order))
            return new("build-order-not-found");
        if (order.State == "CANCELLED")
            return new(Order: order);
        if (order.StartedAt.HasValue)
            return new("build-already-started");
        if (ReservedBlueprint(state, order) is not { } blueprint)
            return new("build-blueprint-reservation-invalid");
        if (ApplyBuildInputs(data, order, "RELEASE", now) is { } error)
            return new(error);

        ChangeBlueprintState(state, blueprint, "AVAILABLE");
        state.Orders[orderId] = order = order.Move("CANCELLED", now) with { SuspendedState = null };
        return new(Order: order);
    });

    internal ShipProductionResult RetryFailedBuildFromTrustedSystem(Guid account, Guid character, Guid orderId,
        Guid requestId, DateTimeOffset now) =>
        RunShipCommand(account, character, requestId, "TRUSTED_RETRY_BUILD", orderId, now, data =>
    {
        if (!data.ShipProduction.Orders.TryGetValue(orderId, out var order)
            || order.AccountId != account || order.CharacterId != character)
            return new("build-order-not-found");
        if (order.State != "FAILED" || order.SuspendedState is not { } resume)
            return new("build-not-failed");
        order = order.Move(resume, now) with { SuspendedState = null };
        data.ShipProduction.Orders[orderId] = order;
        return new(Order: order);
    });

    internal ShipProductionResult RegisterBuildFromTrustedSystem(Guid account, Guid character, Guid orderId,
        Guid requestId, DateTimeOffset now) =>
        RunShipCommand(account, character, requestId, "TRUSTED_REGISTER_BUILD", orderId, now, data =>
    {
        if (!data.ShipProduction.Orders.TryGetValue(orderId, out var order)
            || order.AccountId != account || order.CharacterId != character)
            return new("build-order-not-found");
        if (order.State == "REGISTERED")
            return new(Order: order);
        if (order.State != "READY")
            return new("build-not-ready");
        order = RegisterCompletedBuild(data, order, now);
        data.ShipProduction.Orders[orderId] = order;
        return new(Order: order);
    });

    internal BuildOrder? GetShipBuild(Guid account, Guid character, Guid orderId)
    {
        lock (gate)
        {
            var data = Read();
            return OwnsCharacter(data, account, character)
                && data.ShipProduction.Orders.TryGetValue(orderId, out var order)
                && CanManageOrder(data, account, character, order) ? order : null;
        }
    }

    internal BuildOrder[]? GetShipBuilds(Guid account, Guid character)
    {
        lock (gate)
        {
            var data = Read();
            return !OwnsCharacter(data, account, character) ? null : data.ShipProduction.Orders.Values
                .Where(x => CanManageOrder(data, account, character, x))
                .OrderBy(x => x.CreatedAt).ThenBy(x => x.BuildOrderId).ToArray();
        }
    }

    internal ShipyardView[] GetShipProductionSites(DateTimeOffset now) =>
        new[] { ShipProductionCatalog.NewEden, ShipProductionCatalog.Meridian }.Select(siteId =>
        {
            if (!productionSites.TryGetValue(siteId, out var site))
                return new ShipyardView(siteId, null, false, "production-site-unconfigured");
            string? problem = SiteIssue(site, now);
            return new ShipyardView(siteId, site.InputLocationId, problem is null, problem);
        }).ToArray();

    internal void AdvanceShipProduction(DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            var state = data.ShipProduction;
            bool changed = AdvanceGoodsListings(data, now);
            foreach (var listing in state.Listings.Values.Where(x => x.State == "ACTIVE" && x.ExpiresAt <= now).ToArray())
                changed |= CloseListing(state, listing, "EXPIRED", now).Error is null;

            var active = state.Orders.Values.Where(RequiresProductionSlot)
                .GroupBy(x => x.SiteId).ToDictionary(x => x.Key, x => x.Count(), StringComparer.Ordinal);
            foreach (var group in data.ModuleProduction.Orders.Values.Where(x => x.State == "IN_PROGRESS")
                .GroupBy(x => x.SiteId))
                active[group.Key] = active.GetValueOrDefault(group.Key) + group.Count();
            var orders = state.Orders.Values
                .Where(x => x.State is not ("REGISTERED" or "CANCELLED" or "FAILED"))
                .OrderBy(x => x.CreatedAt).ThenBy(x => x.BuildOrderId).ToArray();
            foreach (var order in orders)
            {
                var next = AdvanceBuild(data, order, active.GetValueOrDefault(order.SiteId), now);
                if (ReferenceEquals(next, order))
                    continue;

                state.Orders[order.BuildOrderId] = next;
                int change = (RequiresProductionSlot(next) ? 1 : 0) - (RequiresProductionSlot(order) ? 1 : 0);
                if (change != 0)
                    active[order.SiteId] = active.GetValueOrDefault(order.SiteId) + change;
                changed = true;
            }
            if (changed)
                Write(data);
        }
    }

    private BuildOrder AdvanceBuild(StoreData data, BuildOrder order, int active, DateTimeOffset now)
    {
        if (now < order.UpdatedAt)
            return order;
        if (order.State == "READY")
            return RegisterCompletedBuild(data, order, now);
        if (order.State == "MATERIALS_RESERVED")
            return order.Move("QUEUED", now);

        string? blocked = BuildSiteIssue(order, now);
        string phase = order.SuspendedState ?? order.State;
        if (phase == "QUEUED" && blocked is null)
        {
            if (!OwnsCharacter(data, order.AccountId, order.CharacterId)
                || !CanUseOrganization(data, order.AccountId, order.OrganizationId))
                blocked = "build-owner-authorization-lost";
            else if (active >= productionSites[order.SiteId].ConcurrentOrders)
                return order;
        }
        if (blocked is not null)
        {
            if (order.State == "BLOCKED" && blocked == order.Reason)
                return order;
            return order.Move("BLOCKED", now, blocked) with { SuspendedState = phase, NextWorkAt = null };
        }

        if (order.State == "BLOCKED")
            return order.Move(phase, now) with
            {
                SuspendedState = null,
                NextWorkAt = phase == "IN_PROGRESS" ? now.AddSeconds(order.TickSeconds) : null
            };

        if (order.State == "QUEUED")
            return StartBuild(data, order, now);
        if (order.State != "IN_PROGRESS" || order.NextWorkAt is not { } due || now < due)
            return order;

        if (!productionSites[order.SiteId].CoversWorkTick(due.AddSeconds(-order.TickSeconds), now))
            return order with { NextWorkAt = now.AddSeconds(order.TickSeconds), UpdatedAt = now };

        var advanced = order with { CompletedTicks = order.CompletedTicks + 1, UpdatedAt = now,
            NextWorkAt = now.AddSeconds(order.TickSeconds) };
        return advanced.CompletedTicks == advanced.WorkTicks
            ? advanced.Move("READY", now) with { NextWorkAt = null }
            : advanced;
    }

    private string? BuildSiteIssue(BuildOrder order, DateTimeOffset now)
    {
        if (!productionSites.TryGetValue(order.SiteId, out var site))
            return "production-site-unconfigured";
        if (site.InputLocationId != order.InputLocationId || site.ShipOutputLocation != order.DeliveryLocationId)
            return "production-site-location-changed";
        return SiteIssue(site, now);
    }

    private static string? SiteIssue(ProductionSiteOptions site, DateTimeOffset now) =>
        string.IsNullOrEmpty(site.InputLocationId) || string.IsNullOrEmpty(site.DeliveryLocationId)
            || site.ConcurrentOrders == 0 || site.TickSeconds == 0 || site.WorkTicks == 0
            ? "production-site-unconfigured"
        : !site.EquipmentOperational ? "production-equipment-unavailable"
        : !site.IsStaffed(now) ? "production-shift-unavailable" : null;

    private static bool RequiresProductionSlot(BuildOrder order) =>
        order.State == "IN_PROGRESS" || (order.State == "BLOCKED" && order.SuspendedState == "IN_PROGRESS");

    private static bool CanManageOrder(StoreData data, Guid account, Guid character, BuildOrder order) =>
        order.OrganizationId is { } organization ? CanUseOrganization(data, account, organization)
        : order.AccountId == account && order.CharacterId == character;

    private static BlueprintInstance? ReservedBlueprint(ShipProductionState state, BuildOrder order) =>
        state.Blueprints.TryGetValue(order.BlueprintInstanceId, out var blueprint)
        && blueprint.State == "RESERVED_FOR_BUILD"
        && blueprint.BlueprintId == order.BlueprintId && blueprint.Version == order.Version
        && blueprint.OwnerKind == (order.OrganizationId.HasValue ? "ORGANIZATION" : "CHARACTER")
        && blueprint.OwnerId == (order.OrganizationId ?? order.CharacterId) ? blueprint : null;

    private static BuildOrder StartBuild(StoreData data, BuildOrder order, DateTimeOffset now)
    {
        if (ReservedBlueprint(data.ShipProduction, order) is not { } blueprint)
            return FailBuild(order, now, "build-blueprint-reservation-invalid");
        if (ApplyBuildInputs(data, order, "CONSUME", now) is { } error)
            return FailBuild(order, now, error);

        ChangeBlueprintState(data.ShipProduction, blueprint, "CONSUMED");
        return order.Move("IN_PROGRESS", now) with { StartedAt = now, NextWorkAt = now.AddSeconds(order.TickSeconds) };
    }

    private static BuildOrder RegisterCompletedBuild(StoreData data, BuildOrder order, DateTimeOffset now)
    {
        if (order.StartedAt is null || order.CompletedTicks != order.WorkTicks || order.ShipId.HasValue
            || !data.ShipProduction.Blueprints.TryGetValue(order.BlueprintInstanceId, out var blueprint)
            || blueprint.State != "CONSUMED" || blueprint.BlueprintId != order.BlueprintId || blueprint.Version != order.Version)
            return FailBuild(order, now, "build-completion-evidence-invalid");

        Guid shipId = Guid.NewGuid();
        string locationKind = order.SiteId == ShipProductionCatalog.NewEden ? "SURFACE" : "SPACE";
        var (ship, error) = RegisterPlayerShip(data, order.AccountId, order.CharacterId, shipId,
            order.ClassId, order.DeliveryLocationId, locationKind, now);
        if (ship is null)
            return FailBuild(order, now, error!);
        ship.VariantId = order.VariantId;
        ship.ProductionOrderId = order.BuildOrderId;
        return order.Move("REGISTERED", now) with { ShipId = shipId };
    }

    private static BuildOrder FailBuild(BuildOrder order, DateTimeOffset now, string reason) =>
        order.Move("FAILED", now, reason) with { SuspendedState = order.State };

    private static ProductionShortfall[] FindShortfalls(ResourceLedgerState ledger, BuildOrder order) =>
        FindShortfalls(ledger, order.Inputs, LedgerOwnerKind(order), order.OrganizationId ?? order.CharacterId,
            order.InputLocationId);

    private static ProductionShortfall[] FindShortfalls(ResourceLedgerState ledger,
        IReadOnlyList<ProductionInput> inputs, string ownerKind, Guid ownerId, string location) =>
        inputs.Select(input =>
        {
            var balance = ledger.Balances.GetValueOrDefault(ResourceLedgerState.Key(input.ItemId, ownerKind,
                ownerId.ToString("N"), location));
            return new ProductionShortfall(input, balance is null ? 0m : balance.Quantity - balance.Reserved,
                balance is not null && (balance.Unit != input.Unit || balance.Category != input.Category));
        }).Where(x => x.Available < x.Input.Quantity || x.DefinitionConflict).ToArray();

    private static string LedgerOwnerKind(BuildOrder order) =>
        order.OrganizationId.HasValue ? "ORGANIZATION" : "CHARACTER";

    private static string? ApplyBuildInputs(StoreData data, BuildOrder order, string operation, DateTimeOffset now)
    {
        var candidate = ResourceLedger.Clone(data.ResourceLedger);
        string ownerKind = LedgerOwnerKind(order);
        string owner = (order.OrganizationId ?? order.CharacterId).ToString("N");
        string location = order.InputLocationId;
        foreach (var input in order.Inputs)
        {
            string key = ResourceLedgerState.Key(input.ItemId, ownerKind, owner, location);
            if (!candidate.Balances.TryGetValue(key, out var balance) || balance.Unit != input.Unit
                || balance.Category != input.Category)
                return "build-ledger-definition-conflict";
            Guid request = BuildLedgerRequest(order.BuildOrderId, operation, input.ItemId);
            string? error = operation switch
            {
                "RESERVE" => ResourceLedger.Reserve(candidate, request, input.ItemId, ownerKind, owner, location, input.Quantity, now),
                "RELEASE" => ResourceLedger.Release(candidate, request, input.ItemId, ownerKind, owner, location, input.Quantity, now),
                "CONSUME" => ResourceLedger.Consume(candidate, request, input.ItemId, ownerKind, owner, location, input.Quantity, now,
                    consumeReserved: true),
                _ => throw new InvalidOperationException($"Unknown build ledger operation {operation}.")
            };
            if (error is not null)
                return error;
        }
        if (ResourceLedger.ValidateInvariants(candidate) is { } invariant)
            return invariant;
        data.ResourceLedger = candidate;
        return null;
    }

    private static Guid BuildLedgerRequest(Guid orderId, string operation, string itemId)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes($"SHIP_PRODUCTION:{orderId:N}:{operation}:{itemId}"));
        return new Guid(hash.AsSpan(0, 16));
    }
}
