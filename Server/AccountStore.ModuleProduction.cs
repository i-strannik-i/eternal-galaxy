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
        bool newEdenComponent = request.SiteId == ShipProductionCatalog.NewEden
            && bom.ProductCategory == ResourceCategory.Component;
        if (request.SiteId != bom.SiteId && !newEdenComponent)
            return new("wrong-production-site");
        if (!productionSites.TryGetValue(request.SiteId!, out var site)
            || (newEdenComponent && !site.EnableComponentProduction))
            return new("production-site-unconfigured");
        if (SiteIssue(site, now) is { } problem)
            return new(problem);

        Guid? organization = blueprint.OwnerKind == "ORGANIZATION" ? blueprint.OwnerId : null;
        if (request.EskinKernTaskId is { } taskId)
        {
            if (organization.HasValue)
                return new("eskin-task-invalid-step");
            var (needs, taskError) = CheckEskinKernMaterials(data, character, taskId, site.DeliveryLocationId);
            if (taskError is not null)
                return new(taskError);
            var missing = needs!.FirstOrDefault(row => row.Input.ItemId == bom.ProductItemId && !row.DefinitionConflict);
            if (missing is null)
                return new("eskin-supply-changed");
            long pending = data.ModuleProduction.Orders.Values.Where(candidate => candidate.CharacterId == character
                && candidate.OrganizationId is null && candidate.ProductItemId == bom.ProductItemId
                && candidate.DeliveryLocationId == site.DeliveryLocationId
                && candidate.State is "MATERIALS_RESERVED" or "QUEUED" or "IN_PROGRESS" or "BLOCKED" or "OUTPUT_PENDING")
                .Sum(candidate => (long)candidate.ProductQuantity);
            if (pending >= missing.Input.Quantity - missing.Available)
                return new("eskin-supply-changed");
        }

        var order = new ModuleProductionOrder(Guid.NewGuid(), request.RequestId, account, character, organization,
            blueprint.BlueprintInstanceId, bom.BlueprintId, bom.Version, bom.ProductItemId,
            bom.ProductCategory, bom.ProductUnit, bom.ProductQuantity, site.SiteId,
            site.InputLocationId, site.DeliveryLocationId, bom.Inputs, site.WorkTicks, site.TickSeconds,
            now, now, "REQUESTED", [new("REQUESTED", now)]);
        order = order.Move("VALIDATING", now);
        var shortfalls = FindShortfalls(data.ResourceLedger, order.Inputs, blueprint.OwnerKind,
            blueprint.OwnerId, order.InputLocationId);
        if (shortfalls.Length > 0)
            return new("production-inputs-missing", Shortfalls: shortfalls);
        if (ApplyModuleInputs(data, order, "RESERVE", now) is { } error)
            return new(error);

        ChangeBlueprintState(data.ShipProduction, blueprint, "RESERVED_FOR_BUILD");
        data.ModuleProduction.Orders.Add(order.OrderId, order = order.Move("MATERIALS_RESERVED", now));
        RecordEskinKernStep(data, character, request.EskinKernTaskId,
            new(request.RequestId, "COMPONENT_ORDER", order.OrderId, now,
                Items: [new(bom.ProductItemId, bom.ProductQuantity)]));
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
        if (ModuleOrderBlueprint(data, order, "RESERVED_FOR_BUILD") is not { } blueprint)
            return new("build-blueprint-reservation-invalid");
        if (ApplyModuleInputs(data, order, "RELEASE", now) is { } error)
            return new(error);
        ChangeBlueprintState(data.ShipProduction, blueprint, "AVAILABLE");
        data.ModuleProduction.Orders[orderId] = order = order.Move("CANCELLED", now) with
        {
            SuspendedState = null,
            NextWorkAt = null
        };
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
                .Where(x => x.State is not ("COMPLETED" or "CANCELLED")
                    && (x.State != "FAILED" || (x.StartedAt.HasValue && x.CompletedTicks == x.WorkTicks)))
                .OrderBy(x => x.CreatedAt).ThenBy(x => x.OrderId).ToArray();
            foreach (var saved in orders)
            {
                var order = saved;
                if (now < order.UpdatedAt)
                    continue;

                // Older snapshots represented unsuccessful output credits as FAILED.
                if (order.State == "FAILED" && ModuleOrderBlueprint(data, order, "CONSUMED") is null)
                    continue;
                if (order.State is "OUTPUT_PENDING" or "FAILED")
                {
                    var next = IssueModuleOutput(data, order, now);
                    data.ModuleProduction.Orders[order.OrderId] = next;
                    changed |= next != order;
                    continue;
                }

                productionSites.TryGetValue(order.SiteId, out var site);
                string? issue = site is null ? "production-site-unconfigured"
                    : site.InputLocationId != order.InputLocationId || site.DeliveryLocationId != order.DeliveryLocationId
                        ? "production-site-location-changed" : SiteIssue(site, now);
                string phase = order.State == "BLOCKED"
                    ? order.SuspendedState is "MATERIALS_RESERVED" or "QUEUED" or "IN_PROGRESS"
                        ? order.SuspendedState : order.StartedAt.HasValue ? "IN_PROGRESS" : "QUEUED"
                    : order.State;
                if (issue is null && (phase is "MATERIALS_RESERVED" or "QUEUED")
                    && (!OwnsCharacter(data, order.AccountId, order.CharacterId)
                        || !CanUseOrganization(data, order.AccountId, order.OrganizationId)))
                    issue = "build-owner-authorization-lost";

                if (issue is not null)
                {
                    if (order.State != "BLOCKED" || order.Reason != issue || order.SuspendedState != phase)
                    {
                        data.ModuleProduction.Orders[order.OrderId] = order.Move("BLOCKED", now, issue) with
                        {
                            SuspendedState = phase,
                            NextWorkAt = null
                        };
                        if (order.State == "IN_PROGRESS")
                            active[order.SiteId] = Math.Max(0, active.GetValueOrDefault(order.SiteId) - 1);
                        changed = true;
                    }
                    continue;
                }

                int capacity = site!.ConcurrentOrders;
                if (order.State == "BLOCKED")
                {
                    if (phase == "IN_PROGRESS" && active.GetValueOrDefault(order.SiteId) >= capacity)
                        continue;
                    order = order.Move(phase, now) with
                    {
                        SuspendedState = null,
                        NextWorkAt = phase == "IN_PROGRESS" ? now.AddSeconds(order.TickSeconds) : null
                    };
                    data.ModuleProduction.Orders[order.OrderId] = order;
                    changed = true;
                    if (phase == "IN_PROGRESS")
                    {
                        active[order.SiteId] = active.GetValueOrDefault(order.SiteId) + 1;
                        continue;
                    }
                }

                if (order.State is "MATERIALS_RESERVED" or "QUEUED")
                {
                    if (active.GetValueOrDefault(order.SiteId) >= capacity)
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
                        data.ModuleProduction.Orders[order.OrderId] = order.Move("FAILED", now, startError) with
                        {
                            SuspendedState = order.State
                        };
                        changed = true;
                        continue;
                    }
                    data.ModuleProduction.Orders[order.OrderId] = order.Move("IN_PROGRESS", now) with
                    {
                        StartedAt = now,
                        NextWorkAt = now.AddSeconds(order.TickSeconds)
                    };
                    active[order.SiteId] = active.GetValueOrDefault(order.SiteId) + 1;
                    changed = true;
                    continue;
                }

                if (order.State != "IN_PROGRESS" || order.NextWorkAt is not DateTimeOffset due || due > now)
                    continue;
                if (!site.CoversWorkTick(due.AddSeconds(-order.TickSeconds), now))
                {
                    data.ModuleProduction.Orders[order.OrderId] = order with
                    {
                        UpdatedAt = now,
                        NextWorkAt = now.AddSeconds(order.TickSeconds)
                    };
                    changed = true;
                    continue;
                }

                int completed = checked(order.CompletedTicks + 1);
                if (completed >= order.WorkTicks)
                {
                    data.ModuleProduction.Orders[order.OrderId] = IssueModuleOutput(data,
                        order with { CompletedTicks = completed }, now);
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
        if (ModuleOrderBlueprint(data, order, "RESERVED_FOR_BUILD") is not { } blueprint)
            return "build-blueprint-reservation-invalid";
        if (ApplyModuleInputs(data, order, "CONSUME", now) is { } error)
            return error;
        ChangeBlueprintState(data.ShipProduction, blueprint, "CONSUMED");
        return null;
    }

    private static BlueprintInstance? ModuleOrderBlueprint(StoreData data, ModuleProductionOrder order, string state) =>
        data.ShipProduction.Blueprints.TryGetValue(order.BlueprintInstanceId, out var blueprint)
        && blueprint.State == state && blueprint.BlueprintId == order.BlueprintId && blueprint.Version == order.Version
        && blueprint.OwnerKind == (order.OrganizationId.HasValue ? "ORGANIZATION" : "CHARACTER")
        && blueprint.OwnerId == (order.OrganizationId ?? order.CharacterId) ? blueprint : null;

    private static ModuleProductionOrder IssueModuleOutput(StoreData data, ModuleProductionOrder order, DateTimeOffset now)
    {
        string? error = CompleteModuleBuild(data, order, now);
        var next = error is null ? order.Move("COMPLETED", now)
            : order.State == "OUTPUT_PENDING" ? order with { UpdatedAt = now, Reason = error }
            : order.Move("OUTPUT_PENDING", now, error);
        return next with { NextWorkAt = null, SuspendedState = null };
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
