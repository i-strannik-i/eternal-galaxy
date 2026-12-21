using System.Text.Json;
using System.Text.Json.Serialization;

namespace EternalGalaxy.Server;

internal sealed class EskinKernTaskIdConverter : JsonConverter<Guid?>
{
    public override Guid? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null || reader.TokenType == JsonTokenType.String && reader.GetString() == "")
            return null;
        return reader.TokenType == JsonTokenType.String && reader.TryGetGuid(out var taskId)
            ? taskId : throw new JsonException("Invalid Eskin task ID.");
    }

    public override void Write(Utf8JsonWriter writer, Guid? value, JsonSerializerOptions options)
    {
        if (value is { } taskId)
            writer.WriteStringValue(taskId);
        else
            writer.WriteNullValue();
    }
}

internal sealed record EskinKernPurchasedItem(string ItemId, int Quantity);
internal sealed record EskinKernStep(Guid RequestId, string Kind, Guid? ResultId, DateTimeOffset At,
    long SpentCredits = 0, EskinKernPurchasedItem[]? Items = null);
internal sealed record EskinKernTask(Guid Id, DateTimeOffset CreatedAt, EskinKernStep[] Steps);
internal sealed record EskinKernTaskView(Guid? TaskId, string State, string? Reason = null,
    Guid? BlueprintInstanceId = null, Guid? BuildOrderId = null, Guid? ShipId = null,
    int CompletedTicks = 0, int WorkTicks = 0, int MaterialsMissing = 0,
    EskinKernStep? LastStep = null, string? LastStepState = null);

internal sealed partial class AccountStore
{
    private const string EskinKernBlueprint = "BP_INDUSTRIAL_KERN";

    internal EskinKernTaskView? ReadEskinKernTask(Guid account, Guid character, DateTimeOffset now, bool start)
    {
        lock (gate)
        {
            var data = Read();
            if (!OwnsCharacter(data, account, character))
                return null;
            var task = data.EskinKernTasks.GetValueOrDefault(character);
            if (task is null)
            {
                if (!start)
                    return new(null, "NOT_STARTED");
                task = new(Guid.NewGuid(), now, []);
                data.EskinKernTasks.Add(character, task);
                Write(data);
            }

            var last = task.Steps.LastOrDefault();
            string? lastState = last is { Kind: "COMPONENT_ORDER", ResultId: { } moduleId }
                ? data.ModuleProduction.Orders.GetValueOrDefault(moduleId)?.State : null;
            var order = ExistingEskinKernOrder(data, character);
            if (order is not null)
            {
                string state = order.State switch
                {
                    "REGISTERED" => "COMPLETED",
                    "BLOCKED" => "BUILD_BLOCKED",
                    _ => "BUILDING"
                };
                return new(task.Id, state, order.Reason, order.BlueprintInstanceId, order.BuildOrderId, order.ShipId,
                    order.CompletedTicks, order.WorkTicks, LastStep: last, LastStepState: lastState);
            }

            var blueprint = AvailableEskinKernBlueprint(data, character);
            if (blueprint is null)
                return new(task.Id, "BLUEPRINT_NEEDED", LastStep: last, LastStepState: lastState);
            var bom = ShipProductionCatalog.Find(blueprint.BlueprintId, blueprint.Version)!;
            if (!productionSites.TryGetValue(bom.SiteId, out var site))
                return new(task.Id, "SHIPYARD_BLOCKED", "production-site-unconfigured", blueprint.BlueprintInstanceId,
                    LastStep: last, LastStepState: lastState);

            var shortfalls = FindShortfalls(data.ResourceLedger, bom.Inputs, "CHARACTER", character, site.InputLocationId);
            string? problem = SiteIssue(site, now);
            return new(task.Id, shortfalls.Length > 0 ? "MATERIALS_NEEDED" : problem is null ? "READY" : "SHIPYARD_BLOCKED",
                problem, blueprint.BlueprintInstanceId, MaterialsMissing: shortfalls.Length,
                LastStep: last, LastStepState: lastState);
        }
    }

    private static BlueprintInstance? AvailableEskinKernBlueprint(StoreData data, Guid character) =>
        data.ShipProduction.Blueprints.Values.Where(plan => plan.OwnerKind == "CHARACTER" && plan.OwnerId == character
            && plan.BlueprintId == EskinKernBlueprint && plan.State == "AVAILABLE"
            && ShipProductionCatalog.IsCurrent(plan.BlueprintId, plan.Version))
            .OrderBy(plan => plan.AcquiredAt).ThenBy(plan => plan.BlueprintInstanceId).FirstOrDefault();

    private static BuildOrder? ExistingEskinKernOrder(StoreData data, Guid character) =>
        data.ShipProduction.Orders.Values.Where(order => order.CharacterId == character
            && order.OrganizationId is null && order.BlueprintId == EskinKernBlueprint
            && order.State is not ("FAILED" or "CANCELLED"))
            .OrderByDescending(order => order.CreatedAt).ThenByDescending(order => order.BuildOrderId).FirstOrDefault();

    private static string? CheckEskinKernStep(StoreData data, Guid character, Guid taskId)
    {
        if (data.EskinKernTasks.GetValueOrDefault(character)?.Id != taskId)
            return "eskin-task-not-found";
        return ExistingEskinKernOrder(data, character) is null ? null : "eskin-kern-already-ordered";
    }

    private static string? CheckEskinKernBlueprintPurchase(StoreData data, Guid character, Guid taskId,
        string blueprintId, string version, Guid? organizationId, long maxCredits)
    {
        if (CheckEskinKernStep(data, character, taskId) is { } problem)
            return problem;
        if (blueprintId != EskinKernBlueprint || !ShipProductionCatalog.IsCurrent(blueprintId, version)
            || organizationId.HasValue || maxCredits <= 0)
            return "eskin-task-invalid-step";
        return AvailableEskinKernBlueprint(data, character) is null ? null : "eskin-kern-blueprint-owned";
    }

    private static void RecordEskinKernStep(StoreData data, Guid character, Guid? taskId, EskinKernStep step)
    {
        if (!taskId.HasValue)
            return;
        var task = data.EskinKernTasks[character];
        data.EskinKernTasks[character] = task with { Steps = [.. task.Steps, step] };
    }

    private (ProductionShortfall[]? Shortfalls, string? Error) CheckEskinKernMaterials(StoreData data,
        Guid character, Guid taskId, string location)
    {
        if (CheckEskinKernStep(data, character, taskId) is { } problem)
            return (null, problem);
        var plan = AvailableEskinKernBlueprint(data, character);
        var bom = plan is null ? null : ShipProductionCatalog.Find(plan.BlueprintId, plan.Version);
        if (bom is null || !productionSites.TryGetValue(bom.SiteId, out var site) || location != site.InputLocationId)
            return (null, "eskin-task-invalid-step");
        return (FindShortfalls(data.ResourceLedger, bom.Inputs, "CHARACTER", character, location), null);
    }
}

internal static class EskinKernTaskEndpoints
{
    internal static void MapEskinKernTasks(this WebApplication app, Func<HttpContext, string?> bearer)
    {
        const string path = "/characters/{id:guid}/eskin/kern-task";
        app.MapGet(path, (Guid id, HttpContext ctx, AccountStore store, TimeProvider time) => Read(id, ctx, store, time, false));
        app.MapPost(path, (Guid id, HttpContext ctx, AccountStore store, TimeProvider time) => Read(id, ctx, store, time, true));

        IResult Read(Guid id, HttpContext ctx, AccountStore store, TimeProvider time, bool start)
        {
            var now = time.GetUtcNow();
            if (store.Authenticate(bearer(ctx), now) is not { } account)
                return Results.Unauthorized();
            return store.ReadEskinKernTask(account, id, now, start) is { } task
                ? Results.Ok(task) : Results.NotFound(new { error = "character-not-found" });
        }
    }
}
