using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EternalGalaxy.Server;

internal enum ResourceCategory
{
    Ore,
    Metal,
    Gas,
    Material,
    Alloy,
    Component,
    Module,
    Commodity,
    Blueprint,
    Legacy
}

internal sealed class ResourceBalance
{
    public string ItemId { get; set; } = "";
    public ResourceCategory Category { get; set; }
    public string OwnerType { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public string LocationId { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal Reserved { get; set; }
    public string Unit { get; set; } = "EA";
    public long Revision { get; set; }
}

internal sealed class ResourceLedgerTransaction
{
    public Guid RequestId { get; set; }
    public string PayloadHash { get; set; } = "";
    public string Operation { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string Result { get; set; } = "APPLIED";
}

internal sealed class ResourceLedgerState
{
    public const int CurrentSchemaVersion = 1;
    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public Dictionary<string, ResourceBalance> Balances { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<Guid, ResourceLedgerTransaction> Transactions { get; set; } = [];
    public long Revision { get; set; }

    internal static string Key(string itemId, string ownerType, string ownerId, string locationId) =>
        string.Join("|", Normalize(itemId), Normalize(ownerType), Normalize(ownerId), Normalize(locationId));

    internal static string Normalize(string value) => (value ?? "").Trim().ToUpperInvariant();
}

internal static class ResourceLedger
{
    internal static string? RecordCreditSettlement(ResourceLedgerState ledger, Guid receiptId, string payer,
        Guid payee, long credits, DateTimeOffset now)
    {
        const string operation = "CREDIT_SETTLEMENT";
        string hash = Hash(operation, payer, payee, credits);
        string? retry = CheckRetry(ledger, receiptId, hash);
        if (retry is null)
            Record(ledger, receiptId, hash, operation, now);
        return retry is null or "APPLIED" ? null : retry;
    }

    internal static decimal Available(ResourceLedgerState ledger, string itemId,
        string ownerType, string ownerId, string locationId)
    {
        if (!ledger.Balances.TryGetValue(ResourceLedgerState.Key(itemId, ownerType, ownerId, locationId),
            out ResourceBalance? balance))
            return 0m;
        return balance.Quantity - balance.Reserved;
    }

    internal static string? Credit(ResourceLedgerState ledger, Guid requestId, string itemId,
        ResourceCategory category, string ownerType, string ownerId, string locationId,
        decimal quantity, string unit, DateTimeOffset now, string operation = "CREDIT")
    {
        string? validation = Validate(requestId, itemId, ownerType, ownerId, locationId, quantity, unit);
        if (validation is not null) return validation;
        string hash = Hash(operation, itemId, category, ownerType, ownerId, locationId, quantity, unit);
        string? retry = CheckRetry(ledger, requestId, hash);
        if (retry is not null) return retry == "APPLIED" ? null : retry;

        string key = ResourceLedgerState.Key(itemId, ownerType, ownerId, locationId);
        if (!ledger.Balances.TryGetValue(key, out ResourceBalance? balance))
        {
            balance = new ResourceBalance
            {
                ItemId = ResourceLedgerState.Normalize(itemId),
                Category = category,
                OwnerType = ResourceLedgerState.Normalize(ownerType),
                OwnerId = ResourceLedgerState.Normalize(ownerId),
                LocationId = ResourceLedgerState.Normalize(locationId),
                Unit = ResourceLedgerState.Normalize(unit)
            };
            ledger.Balances.Add(key, balance);
        }
        else if (balance.Category != category || balance.Unit != ResourceLedgerState.Normalize(unit))
            return "resource-definition-conflict";

        decimal credited;
        try
        {
            credited = balance.Quantity + quantity;
        }
        catch (OverflowException)
        {
            return "resource-quantity-out-of-range";
        }
        if (credited - balance.Quantity != quantity)
            return "resource-quantity-out-of-range";
        balance.Quantity = credited;
        balance.Revision++;
        Record(ledger, requestId, hash, operation, now);
        return null;
    }

    internal static string? Reserve(ResourceLedgerState ledger, Guid requestId, string itemId,
        string ownerType, string ownerId, string locationId, decimal quantity, DateTimeOffset now)
    {
        string? validation = Validate(requestId, itemId, ownerType, ownerId, locationId, quantity, "EA");
        if (validation is not null) return validation;
        string hash = Hash("RESERVE", itemId, ownerType, ownerId, locationId, quantity);
        string? retry = CheckRetry(ledger, requestId, hash);
        if (retry is not null) return retry == "APPLIED" ? null : retry;
        string key = ResourceLedgerState.Key(itemId, ownerType, ownerId, locationId);
        if (!ledger.Balances.TryGetValue(key, out ResourceBalance? balance)
            || balance.Quantity - balance.Reserved < quantity)
            return "insufficient-resource";
        balance.Reserved += quantity;
        balance.Revision++;
        Record(ledger, requestId, hash, "RESERVE", now);
        return null;
    }

    internal static string? Release(ResourceLedgerState ledger, Guid requestId, string itemId,
        string ownerType, string ownerId, string locationId, decimal quantity, DateTimeOffset now)
    {
        string? validation = Validate(requestId, itemId, ownerType, ownerId, locationId, quantity, "EA");
        if (validation is not null) return validation;
        string hash = Hash("RELEASE", itemId, ownerType, ownerId, locationId, quantity);
        string? retry = CheckRetry(ledger, requestId, hash);
        if (retry is not null) return retry == "APPLIED" ? null : retry;
        string key = ResourceLedgerState.Key(itemId, ownerType, ownerId, locationId);
        if (!ledger.Balances.TryGetValue(key, out ResourceBalance? balance)
            || balance.Reserved < quantity)
            return "reservation-not-found";
        balance.Reserved -= quantity;
        balance.Revision++;
        Record(ledger, requestId, hash, "RELEASE", now);
        return null;
    }

    internal static string? Consume(ResourceLedgerState ledger, Guid requestId, string itemId,
        string ownerType, string ownerId, string locationId, decimal quantity, DateTimeOffset now,
        bool consumeReserved = false)
    {
        string? validation = Validate(requestId, itemId, ownerType, ownerId, locationId, quantity, "EA");
        if (validation is not null) return validation;
        string operation = consumeReserved ? "CONSUME_RESERVED" : "CONSUME";
        string hash = Hash(operation, itemId, ownerType, ownerId, locationId, quantity);
        string? retry = CheckRetry(ledger, requestId, hash);
        if (retry is not null) return retry == "APPLIED" ? null : retry;
        string key = ResourceLedgerState.Key(itemId, ownerType, ownerId, locationId);
        if (!ledger.Balances.TryGetValue(key, out ResourceBalance? balance))
            return "insufficient-resource";
        if (consumeReserved)
        {
            if (balance.Reserved < quantity) return "reservation-not-found";
            balance.Reserved -= quantity;
        }
        else if (balance.Quantity - balance.Reserved < quantity)
            return "insufficient-resource";
        balance.Quantity -= quantity;
        balance.Revision++;
        Record(ledger, requestId, hash, operation, now);
        return null;
    }

    internal static string? Transfer(ResourceLedgerState ledger, Guid requestId, string itemId,
        string ownerType, string ownerId, string sourceLocationId, string destinationLocationId,
        decimal quantity, DateTimeOffset now)
    {
        string? validation = Validate(requestId, itemId, ownerType, ownerId, sourceLocationId, quantity, "EA");
        if (validation is not null || string.IsNullOrWhiteSpace(destinationLocationId))
            return validation ?? "invalid-resource-location";
        string hash = Hash("TRANSFER", itemId, ownerType, ownerId, sourceLocationId,
            destinationLocationId, quantity);
        string? retry = CheckRetry(ledger, requestId, hash);
        if (retry is not null) return retry == "APPLIED" ? null : retry;
        string sourceKey = ResourceLedgerState.Key(itemId, ownerType, ownerId, sourceLocationId);
        if (!ledger.Balances.TryGetValue(sourceKey, out ResourceBalance? source)
            || source.Quantity - source.Reserved < quantity)
            return "insufficient-resource";
        string destinationKey = ResourceLedgerState.Key(itemId, ownerType, ownerId, destinationLocationId);
        if (!ledger.Balances.TryGetValue(destinationKey, out ResourceBalance? destination))
        {
            destination = new ResourceBalance
            {
                ItemId = source.ItemId,
                Category = source.Category,
                OwnerType = source.OwnerType,
                OwnerId = source.OwnerId,
                LocationId = ResourceLedgerState.Normalize(destinationLocationId),
                Unit = source.Unit
            };
            ledger.Balances.Add(destinationKey, destination);
        }
        else if (destination.Category != source.Category || destination.Unit != source.Unit)
            return "resource-definition-conflict";

        source.Quantity -= quantity;
        source.Revision++;
        destination.Quantity += quantity;
        destination.Revision++;
        Record(ledger, requestId, hash, "TRANSFER", now);
        return null;
    }

    internal static string? ValidateInvariants(ResourceLedgerState ledger)
    {
        if (ledger.SchemaVersion != ResourceLedgerState.CurrentSchemaVersion)
            return "unsupported-ledger-schema";
        foreach (var pair in ledger.Balances)
        {
            ResourceBalance balance = pair.Value;
            if (pair.Key != ResourceLedgerState.Key(balance.ItemId, balance.OwnerType, balance.OwnerId, balance.LocationId)
                || string.IsNullOrWhiteSpace(balance.ItemId) || string.IsNullOrWhiteSpace(balance.OwnerId)
                || string.IsNullOrWhiteSpace(balance.LocationId) || balance.Quantity < 0m
                || balance.Reserved < 0m || balance.Reserved > balance.Quantity
                || balance.Unit is not ("EA" or "PU" or "GU"))
                return "resource-ledger-invariant-violation";
        }
        foreach (var transaction in ledger.Transactions.Values)
            if (transaction.RequestId == Guid.Empty || transaction.PayloadHash.Length != 64)
                return "resource-ledger-transaction-invalid";
        return null;
    }

    internal static ResourceLedgerState Clone(ResourceLedgerState source) =>
        new()
        {
            SchemaVersion = source.SchemaVersion,
            Revision = source.Revision,
            Balances = source.Balances.ToDictionary(x => x.Key, x => new ResourceBalance
            {
                ItemId = x.Value.ItemId,
                Category = x.Value.Category,
                OwnerType = x.Value.OwnerType,
                OwnerId = x.Value.OwnerId,
                LocationId = x.Value.LocationId,
                Quantity = x.Value.Quantity,
                Reserved = x.Value.Reserved,
                Unit = x.Value.Unit,
                Revision = x.Value.Revision
            }, StringComparer.Ordinal),
            Transactions = source.Transactions.ToDictionary(x => x.Key, x => new ResourceLedgerTransaction
            {
                RequestId = x.Value.RequestId,
                PayloadHash = x.Value.PayloadHash,
                Operation = x.Value.Operation,
                CreatedAt = x.Value.CreatedAt,
                Result = x.Value.Result
            })
        };

    private static string? Validate(Guid requestId, string itemId, string ownerType,
        string ownerId, string locationId, decimal quantity, string unit) =>
        requestId == Guid.Empty || string.IsNullOrWhiteSpace(itemId) || string.IsNullOrWhiteSpace(ownerType)
        || string.IsNullOrWhiteSpace(ownerId) || string.IsNullOrWhiteSpace(locationId)
        || quantity <= 0m || unit is not ("EA" or "PU" or "GU") ? "invalid-resource-request" : null;

    // Returns null for a new request, APPLIED for an exact retry, or an error for a conflicting retry.
    private static string? CheckRetry(ResourceLedgerState ledger, Guid requestId, string hash)
    {
        if (!ledger.Transactions.TryGetValue(requestId, out ResourceLedgerTransaction? prior))
            return null;
        return prior.PayloadHash == hash ? "APPLIED" : "idempotency-conflict";
    }

    private static void Record(ResourceLedgerState ledger, Guid requestId, string hash,
        string operation, DateTimeOffset now)
    {
        ledger.Transactions.Add(requestId, new ResourceLedgerTransaction
        {
            RequestId = requestId,
            PayloadHash = hash,
            Operation = operation,
            CreatedAt = now
        });
        ledger.Revision++;
    }

    private static string Hash(params object[] values)
    {
        string payload = string.Join("\n", values.Select(value =>
            value switch
            {
                DateTimeOffset date => date.ToUniversalTime().ToString("O"),
                decimal number => number.ToString(System.Globalization.CultureInfo.InvariantCulture),
                _ => value?.ToString() ?? ""
            }));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
    }
}
