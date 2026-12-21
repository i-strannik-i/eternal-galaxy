namespace EternalGalaxy.Server;

public sealed class ShipProductionOptions
{
    public BlueprintOfferOptions[] Offers { get; set; } = [];
    public ProductionSiteOptions[] Sites { get; set; } = [];
}

public sealed class BlueprintOfferOptions
{
    public string OfferId { get; set; } = "";
    public string BlueprintId { get; set; } = "";
    public string Version { get; set; } = "";
    public long PriceCredits { get; set; }
    public int? InitialStock { get; set; }
    public int? MaximumStock { get; set; }
    public int? RestockAmount { get; set; }
    public int? RestockSeconds { get; set; }
}

public sealed class ProductionSiteOptions
{
    public string SiteId { get; set; } = "";
    public string InputLocationId { get; set; } = "";
    public string DeliveryLocationId { get; set; } = "";
    public string? ShipDeliveryLocationId { get; set; }
    internal string ShipOutputLocation => ShipDeliveryLocationId ?? DeliveryLocationId;
    public bool EquipmentOperational { get; set; }
    public ProductionShiftOptions[] StaffedShiftsUtc { get; set; } = [];
    public int ConcurrentOrders { get; set; }
    public int TickSeconds { get; set; }
    public int WorkTicks { get; set; }
    public bool EnableMaterialProcessing { get; set; }
    public bool EnableComponentProduction { get; set; }

    internal bool IsStaffed(DateTimeOffset now)
    {
        TimeSpan time = now.UtcDateTime.TimeOfDay;
        return StaffedShiftsUtc.Any(shift =>
            time >= TimeSpan.FromMinutes(shift.StartMinute) && time < TimeSpan.FromMinutes(shift.EndMinute));
    }

    internal bool CoversWorkTick(DateTimeOffset start, DateTimeOffset now)
    {
        if (StaffedShiftsUtc.Any(x => x.StartMinute == 0 && x.EndMinute == 1440))
            return true;
        DateTime from = start.UtcDateTime;
        DateTime until = now.UtcDateTime;
        return from.Date == until.Date && StaffedShiftsUtc.Any(x =>
            from.TimeOfDay >= TimeSpan.FromMinutes(x.StartMinute)
            && until.TimeOfDay < TimeSpan.FromMinutes(x.EndMinute));
    }
}

public sealed class ProductionShiftOptions
{
    public int StartMinute { get; set; }
    public int EndMinute { get; set; }
}

internal sealed record BlueprintProvenance(string Kind, string SourceId, string EventId);
internal sealed record BlueprintInstance(Guid BlueprintInstanceId, string BlueprintId, string Version,
    string OwnerKind, Guid OwnerId, BlueprintProvenance Source, DateTimeOffset AcquiredAt,
    long Revision, string State);

internal sealed record BlueprintListing(Guid ListingId, Guid BlueprintInstanceId, string BlueprintId, string Version, Guid SellerAccountId,
    Guid SellerCharacterId, long PriceCredits, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt,
    string State, DateTimeOffset? ClosedAt = null, Guid? BuyerCharacterId = null);

internal sealed record BlueprintOffer(string OfferId, string BlueprintId, string Version,
    long PriceCredits, int RemainingStock, DateTimeOffset RestockedAt);

internal sealed record BlueprintTrade(Guid BlueprintInstanceId, long PriceCredits, long RemainingCredits);
internal sealed record BlueprintPurchaseRequest(Guid RequestId, string? OfferId, Guid? OrganizationId = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    long MaxPriceCredits = 0,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    [property: System.Text.Json.Serialization.JsonConverter(typeof(EskinKernTaskIdConverter))]
    Guid? EskinKernTaskId = null);
internal sealed record BlueprintListRequest(Guid RequestId, Guid BlueprintInstanceId, long PriceCredits,
    DateTimeOffset ExpiresAt);
internal sealed record BlueprintBuyRequest(Guid RequestId, Guid? OrganizationId = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    long MaxPriceCredits = 0,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    [property: System.Text.Json.Serialization.JsonConverter(typeof(EskinKernTaskIdConverter))]
    Guid? EskinKernTaskId = null);
internal sealed record ShipProductionRequestId(Guid RequestId);
internal sealed record BuildOrderRequest(Guid RequestId, Guid BlueprintInstanceId, string? SiteId,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    [property: System.Text.Json.Serialization.JsonConverter(typeof(EskinKernTaskIdConverter))]
    Guid? EskinKernTaskId = null);
internal sealed record BlueprintGrantRequest(Guid RequestId, string BlueprintId, string Version,
    Guid? OrganizationId, BlueprintProvenance Source);

internal sealed record BuildTransition(string State, DateTimeOffset At, string? Reason = null);
internal sealed record BuildOrder(Guid BuildOrderId, Guid RequestId, Guid AccountId, Guid CharacterId,
    Guid? OrganizationId, Guid BlueprintInstanceId, string BlueprintId, string Version, string VariantId,
    string ClassId, string SiteId, string InputLocationId, string DeliveryLocationId,
    IReadOnlyList<ProductionInput> Inputs, int WorkTicks, int TickSeconds, DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt, string State, IReadOnlyList<BuildTransition> History,
    int CompletedTicks = 0, Guid? ShipId = null, DateTimeOffset? StartedAt = null,
    DateTimeOffset? NextWorkAt = null, string? SuspendedState = null, string? Reason = null)
{
    internal BuildOrder Move(string state, DateTimeOffset now, string? reason = null) =>
        this with { State = state, UpdatedAt = now, Reason = reason, History = [.. History, new(state, now, reason)] };
}

internal sealed record ProductionShortfall(ProductionInput Input, decimal Available, bool DefinitionConflict);
internal sealed record ShipyardView(string SiteId, string? InputLocationId, bool Operational, string? Reason);
internal sealed record ShipProductionResult(string? Error = null, BlueprintInstance? Blueprint = null,
    BlueprintListing? Listing = null, BlueprintTrade? Trade = null, BuildOrder? Order = null,
    ProductionShortfall[]? Shortfalls = null, ModuleProductionOrder? ModuleOrder = null,
    NewEdenIndustryReceipt? Industry = null, GoodsMarketListing? GoodsListing = null);
internal sealed record ShipProductionReceipt(string Fingerprint, ShipProductionResult Result, DateTimeOffset CreatedAt);

internal sealed class ShipProductionState
{
    public Dictionary<Guid, BlueprintInstance> Blueprints { get; set; } = [];
    public Dictionary<Guid, BlueprintListing> Listings { get; set; } = [];
    public Dictionary<Guid, GoodsMarketListing> GoodsListings { get; set; } = [];
    public Dictionary<string, BlueprintOffer> Offers { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<Guid, BuildOrder> Orders { get; set; } = [];
    public Dictionary<Guid, ShipProductionReceipt> Receipts { get; set; } = [];
    public Dictionary<string, Guid> GrantEvents { get; set; } = new(StringComparer.Ordinal);
}
