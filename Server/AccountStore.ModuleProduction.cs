using System.Security.Cryptography;
using System.Text;

namespace EternalGalaxy.Server;

internal sealed partial class AccountStore
{
    internal IReadOnlyList<ModuleProductionBlueprint> GetModuleProductionCatalog() => ShipModuleCatalog.Blueprints;

    internal ShipProductionResult RequestModuleProduction(Guid account, Guid character,
        ModuleBuildRequest request, DateTimeOffset now) =>
        RunShipCommand(account, character, request.RequestId, "REQUEST_MODULE_BUILD", request, now, data =>
    {
        if (!data.ShipProduction.Blueprints.TryGetValue(request.BlueprintInstanceId, out var blueprint)
            || !CanUseBlueprint(data, account, character, blueprint))
            return new("blueprint-not-found");
        if (blueprint.State != "AVAILABLE")
            return new("blueprint-unavailable");
        var bom = ShipModuleCatalog.FindBlueprint(blueprint.BlueprintId, blueprint.Version);
        if (bom is null)
            return new("blueprint-version-not-found");
        if (request.SiteId != bom.SiteId)
            return new("wrong-production-site");
        if (!productionSites.TryGetValue(bom.SiteId, out var site))
            return new("production-site-unconfigured");
        if (SiteIssue(site, now) is { } problem)
            return new(problem);

        Guid? organization = blueprint.OwnerKind == "ORGANIZATION" ? blueprint.OwnerId : null;
        var order = new ModuleProductionOrder(Guid.NewGuid(), request.RequestId, account, character, organization,
            blueprint.BlueprintInstanceId, bom.BlueprintId, bom.Version, bom.ProductItemId,
            bom.ProductCategory, bom.ProductUnit, bom.ProductQuantity, bom.SiteId,
            site.InputLocationId, site.DeliveryLocationId, bom.Inputs, site.WorkTicks, site.TickSeconds,
            now, now, "REQUESTED", [new("REQUESTED", now)]);
        order = order.Move("VALIDATING", now);
        var shortfalls = FindModuleShortfalls(data.ResourceLedger, order);
        if (shortfalls.Length > 0)
            return new("production-inputs-missing", Shortfalls: shortfalls);
        if (ApplyModuleInputs(data, order, "RESERVE", now) is { } error)
            return new(error);

        ChangeBlueprintState(data.ShipProduction, blueprint, "RESERVED_FOR_BUILD");
        data.ModuleProduction.Orders.Add(order.OrderId, order = order.Move("MATERIALS_RESERVED", now));
        return new(Blueprint: data.ShipProduction.Blueprints[blueprint.BlueprintInstanceId], ModuleOrder: order);
    });

    internal ShipProductionResult CancelModuleProduction(Guid account, Guid character,
        Guid orderId, Guid requestId, DateTimeOffset now) =>
        RunShipCommand(account, character, requestId, "CANCEL_MODULE_BUILD", orderId, now, data =>
    {
        if (!data.ModuleProduction.Orders.TryGetValue(orderId, out var order)
            || !CanManageModuleOrder(data, account, character, order))
            return new("module-order-not-found");
        if (order.State == "CANCELLED")
            return new(ModuleOrder: order);
        if (order.StartedAt.HasValue)
            return new("build-already-started");
        if (!data.ShipProduction.Blueprints.TryGetValue(order.BlueprintInstanceId, out var blueprint)
            || blueprint.State != "RESERVED_FOR_BUILD")
            return new("build-blueprint-reservation-invalid");
        if (ApplyModuleInputs(data, order, "RELEASE", now) is { } error)
            return new(error);
        ChangeBlueprintState(data.ShipProduction, blueprint, "AVAILABLE");
        data.ModuleProduction.Orders[orderId] = order = order.Move("CANCELLED", now);
        return new(Blueprint: data.ShipProduction.Blueprints[blueprint.BlueprintInstanceId], ModuleOrder: order);
    });

    internal ModuleProductionOrder? GetModuleProductionOrder(Guid account, Guid character, Guid orderId)
    {
        lock (gate)
        {
            var data = Read();
            return OwnsCharacter(data, account, character)
                && data.ModuleProduction.Orders.TryGetValue(orderId, out var order)
                && CanManageModuleOrder(data, account, character, order) ? order : null;
        }
    }

    internal ModuleProductionOrder[]? GetModuleProductionOrders(Guid account, Guid character)
    {
        lock (gate)
        {
            var data = Read();
            return !OwnsCharacter(data, account, character) ? null : data.ModuleProduction.Orders.Values
                .Where(x => CanManageModuleOrder(data, account, character, x))
                .OrderBy(x => x.CreatedAt).ThenBy(x => x.OrderId).ToArray();
        }
    }

    internal void AdvanceModuleProduction(DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            bool changed = false;
            var active = data.ShipProduction.Orders.Values.Where(RequiresProductionSlot)
                .GroupBy(x => x.SiteId).ToDictionary(x => x.Key, x => x.Count(), StringComparer.Ordinal);
            foreach (var group in data.ModuleProduction.Orders.Values.Where(x => x.State == "IN_PROGRESS")
                .GroupBy(x => x.SiteId))
                active[group.Key] = active.GetValueOrDefault(group.Key) + group.Count();

            var orders = data.ModuleProduction.Orders.Values
                .Where(x => x.State is not ("COMPLETED" or "CANCELLED" or "FAILED"))
                .OrderBy(x => x.CreatedAt).ThenBy(x => x.OrderId).ToArray();
            foreach (var order in orders)
            {
                if (now < order.UpdatedAt)
                    continue;

                // Inputs and blueprint have already been consumed. A failed output credit
                // must remain recoverable and must never restart or consume the build again.
                if (order.State == "OUTPUT_PENDING")
                {
                    if (CompleteModuleBuild(data, order, now) is { } retryError)
                    {
                        data.ModuleProduction.Orders[order.OrderId] = order with
                        {
                            UpdatedAt = now,
                            Reason = retryError,
                            CompletedTicks = order.WorkTicks,
                            NextWorkAt = null
                        };
                    }
                    else
                    {
                        data.ModuleProduction.Orders[order.OrderId] = order.Move("COMPLETED", now)
                            with { CompletedTicks = order.WorkTicks, NextWorkAt = null };
                    }
                    changed = true;
                    continue;
                }

                if (!productionSites.TryGetValue(order.SiteId, out var site))
                {
                    if (order.State != "BLOCKED" || order.Reason != "production-site-unconfigured")
                    {
                        data.ModuleProduction.Orders[order.OrderId] = order.Move("BLOCKED", now,
                            "production-site-unconfigured") with { SuspendedState = order.State };
                        if (order.State == "IN_PROGRESS")
                            active[order.SiteId] = Math.Max(0, active.GetValueOrDefault(order.SiteId) - 1);
                        changed = true;
                    }
                    continue;
                }

                string? issue = SiteIssue(site, now);
                if (order.State == "BLOCKED")
                {
                    if (issue is not null)
                        continue;
                    string resume = order.SuspendedState ?? "QUEUED";
                    if (resume == "IN_PROGRESS" && active.GetValueOrDefault(order.SiteId) >= site.ConcurrentOrders)
                        continue;
                    order = order.Move(resume, now) with { SuspendedState = null, Reason = null };
                    if (resume == "IN_PROGRESS")
                        active[order.SiteId] = active.GetValueOrDefault(order.SiteId) + 1;
                }
                else if (issue is not null)
                {
                    data.ModuleProduction.Orders[order.OrderId] = order.Move("BLOCKED", now, issue)
                        with { SuspendedState = order.State };
                    if (order.State == "IN_PROGRESS")
                        active[order.SiteId] = Math.Max(0, active.GetValueOrDefault(order.SiteId) - 1);
                    changed = true;
                    continue;
                }

                if (order.State is "MATERIALS_RESERVED" or "QUEUED")
                {
                    if (active.GetValueOrDefault(order.SiteId) >= site.ConcurrentOrders)
                    {
                        if (order.State != "QUEUED")
                        {
                            data.ModuleProduction.Orders[order.OrderId] = order.Move("QUEUED", now);
                            changed = true;
                        }
                        continue;
                    }
                    if (StartModuleBuild(data, order, now) is { } startError)
                    {
                        data.ModuleProduction.Orders[order.OrderId] = order.Move("FAILED", now, startError)
                            with { SuspendedState = order.State };
                        changed = true;
                        continue;
                    }
                    data.ModuleProduction.Orders[order.OrderId] = order = order.Move("IN_PROGRESS", now)
                        with { StartedAt = now, NextWorkAt = now.AddSeconds(order.TickSeconds) };
                    active[order.SiteId] = active.GetValueOrDefault(order.SiteId) + 1;
                    changed = true;
                    continue;
                }

                if (order.State != "IN_PROGRESS" || order.NextWorkAt is not DateTimeOffset due || due > now)
                    continue;
                if (order.StartedAt is not DateTimeOffset started || !site.CoversWorkTick(started, now))
                    continue;

                int completed = checked(order.CompletedTicks + 1);
                if (completed >= order.WorkTicks)
                {
                    if (CompleteModuleBuild(data, order, now) is { } outputError)
                    {
                        data.ModuleProduction.Orders[order.OrderId] = order.Move("OUTPUT_PENDING", now, outputError)
                            with { CompletedTicks = completed, NextWorkAt = null };
                    }
                    else
                    {
                        data.ModuleProduction.Orders[order.OrderId] = order.Move("COMPLETED", now)
                            with { CompletedTicks = completed, NextWorkAt = null };
                    }
                    active[order.SiteId] = Math.Max(0, active.GetValueOrDefault(order.SiteId) - 1);
                    changed = true;
                    continue;
                }

                data.ModuleProduction.Orders[order.OrderId] = order with
                {
                    CompletedTicks = completed,
                    UpdatedAt = now,
                    NextWorkAt = now.AddSeconds(order.TickSeconds)
                };
                changed = true;
            }

            if (changed)
                Write(data);
        }
    }

    private static string? StartModuleBuild(StoreData data, ModuleProductionOrder order, DateTimeOffset now)
    {
        if (!data.ShipProduction.Blueprints.TryGetValue(order.BlueprintInstanceId, out var blueprint)
            || blueprint.State != "RESERVED_FOR_BUILD")
            return "build-blueprint-reservation-invalid";
        if (ApplyModuleInputs(data, order, "CONSUME", now) is { } error)
            return error;
        ChangeBlueprintState(data.ShipProduction, blueprint, "CONSUMED");
        return null;
    }

    private static string? CompleteModuleBuild(StoreData data, ModuleProductionOrder order, DateTimeOffset now)
    {
        string ownerType = order.OrganizationId.HasValue ? "ORGANIZATION" : "CHARACTER";
        string ownerId = (order.OrganizationId ?? order.CharacterId).ToString("N");
        var candidate = ResourceLedger.Clone(data.ResourceLedger);
        string? error = ResourceLedger.Credit(candidate,
            ModuleLedgerRequest(order.OrderId, "OUTPUT", order.ProductItemId),
            order.ProductItemId, order.ProductCategory, ownerType, ownerId, order.DeliveryLocationId,
            order.ProductQuantity, order.ProductUnit, now, "MODULE_PRODUCTION_OUTPUT");
        if (error is not null)
            return error;
        if (ResourceLedger.ValidateInvariants(candidate) is { } invalid)
            return invalid;
        data.ResourceLedger = candidate;
        return null;
    }

    private static string? ApplyModuleInputs(StoreData data, ModuleProductionOrder order,
        string operation, DateTimeOffset now)
    {
        var candidate = ResourceLedger.Clone(data.ResourceLedger);
        string ownerType = order.OrganizationId.HasValue ? "ORGANIZATION" : "CHARACTER";
        string ownerId = (order.OrganizationId ?? order.CharacterId).ToString("N");
        foreach (var input in order.Inputs)
        {
            string key = ResourceLedgerState.Key(input.ItemId, ownerType, ownerId, order.InputLocationId);
            if (!candidate.Balances.TryGetValue(key, out var balance)
                || balance.Category != input.Category || balance.Unit != input.Unit)
                return "resource-definition-conflict";
            Guid request = ModuleLedgerRequest(order.OrderId, operation, input.ItemId);
            string? error = operation switch
            {
                "RESERVE" => ResourceLedger.Reserve(candidate, request, input.ItemId, ownerType, ownerId,
                    order.InputLocationId, input.Quantity, now),
                "RELEASE" => ResourceLedger.Release(candidate, request, input.ItemId, ownerType, ownerId,
                    order.InputLocationId, input.Quantity, now),
                "CONSUME" => ResourceLedger.Consume(candidate, request, input.ItemId, ownerType, ownerId,
                    order.InputLocationId, input.Quantity, now, consumeReserved: true),
                _ => "unknown-module-ledger-operation"
            };
            if (error is not null)
                return error;
        }
        if (ResourceLedger.ValidateInvariants(candidate) is { } invalid)
            return invalid;
        data.ResourceLedger = candidate;
        return null;
    }

    private static ProductionShortfall[] FindModuleShortfalls(ResourceLedgerState ledger,
        ModuleProductionOrder order)
    {
        string ownerType = order.OrganizationId.HasValue ? "ORGANIZATION" : "CHARACTER";
        string ownerId = (order.OrganizationId ?? order.CharacterId).ToString("N");
        return order.Inputs.Select(input =>
        {
            var balance = ledger.Balances.GetValueOrDefault(ResourceLedgerState.Key(input.ItemId,
                ownerType, ownerId, order.InputLocationId));
            return new ProductionShortfall(input,
                balance is null ? 0m : balance.Quantity - balance.Reserved,
                balance is not null && (balance.Category != input.Category || balance.Unit != input.Unit));
        }).Where(x => x.Available < x.Input.Quantity || x.DefinitionConflict).ToArray();
    }

    private static bool CanManageModuleOrder(StoreData data, Guid account, Guid character,
        ModuleProductionOrder order) =>
        order.AccountId == account && order.CharacterId == character
        && (order.OrganizationId is null || CanUseOrganization(data, account, order.OrganizationId));

    private static Guid ModuleLedgerRequest(Guid orderId, string operation, string itemId)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(
            $"MODULE_PRODUCTION:{orderId:N}:{operation}:{itemId}"));
        return new Guid(hash.AsSpan(0, 16));
    }
}
