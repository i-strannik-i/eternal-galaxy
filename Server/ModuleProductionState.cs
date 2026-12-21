namespace EternalGalaxy.Server;

internal sealed record ModuleBuildRequest(Guid RequestId, Guid BlueprintInstanceId, string? SiteId,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    [property: System.Text.Json.Serialization.JsonConverter(typeof(EskinKernTaskIdConverter))]
    Guid? EskinKernTaskId = null);

internal sealed record ModuleProductionOrder(
    Guid OrderId, Guid RequestId, Guid AccountId, Guid CharacterId, Guid? OrganizationId,
    Guid BlueprintInstanceId, string BlueprintId, string Version,
    string ProductItemId, ResourceCategory ProductCategory, string ProductUnit, int ProductQuantity,
    string SiteId, string InputLocationId, string DeliveryLocationId,
    IReadOnlyList<ProductionInput> Inputs, int WorkTicks, int TickSeconds,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, string State,
    IReadOnlyList<BuildTransition> History, int CompletedTicks = 0,
    DateTimeOffset? StartedAt = null, DateTimeOffset? NextWorkAt = null,
    string? SuspendedState = null, string? Reason = null)
{
    internal ModuleProductionOrder Move(string state, DateTimeOffset now, string? reason = null) =>
        this with { State = state, UpdatedAt = now, Reason = reason, History = [.. History, new(state, now, reason)] };
}

internal sealed class ModuleProductionState
{
    public Dictionary<Guid, ModuleProductionOrder> Orders { get; set; } = [];
}
