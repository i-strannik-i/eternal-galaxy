using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class ResourceLedgerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CreditIsIdempotent_AndConflictingRequestIdIsRejected()
    {
        var ledger = new ResourceLedgerState();
        Guid request = Guid.NewGuid();

        Assert.Null(ResourceLedger.Credit(ledger, request, "ORE_IRON", ResourceCategory.Ore,
            "CHARACTER", "pilot-1", "NEW_EDEN_CITIZEN_CARGO", 12m, "PU", Now));
        Assert.Null(ResourceLedger.Credit(ledger, request, "ORE_IRON", ResourceCategory.Ore,
            "CHARACTER", "pilot-1", "NEW_EDEN_CITIZEN_CARGO", 12m, "PU", Now.AddMinutes(1)));
        Assert.Equal(12m, ResourceLedger.Available(ledger, "ORE_IRON", "CHARACTER",
            "pilot-1", "NEW_EDEN_CITIZEN_CARGO"));

        Assert.Equal("idempotency-conflict", ResourceLedger.Credit(ledger, request, "ORE_NICKEL",
            ResourceCategory.Ore, "CHARACTER", "pilot-1", "NEW_EDEN_CITIZEN_CARGO", 12m, "PU", Now));
        Assert.Single(ledger.Transactions);
        Assert.Equal(1, ledger.Revision);
    }

    [Fact]
    public void ReserveConsumeAndRelease_RespectAvailableBalance()
    {
        var ledger = new ResourceLedgerState();
        Assert.Null(ResourceLedger.Credit(ledger, Guid.NewGuid(), "COMP_THRUSTER",
            ResourceCategory.Component, "CHARACTER", "pilot-1", "MERIDIAN_WAREHOUSE", 10m, "EA", Now));

        Assert.Null(ResourceLedger.Reserve(ledger, Guid.NewGuid(), "COMP_THRUSTER",
            "CHARACTER", "pilot-1", "MERIDIAN_WAREHOUSE", 6m, Now));
        Assert.Equal(4m, ResourceLedger.Available(ledger, "COMP_THRUSTER", "CHARACTER",
            "pilot-1", "MERIDIAN_WAREHOUSE"));
        Assert.Equal("insufficient-resource", ResourceLedger.Reserve(ledger, Guid.NewGuid(),
            "COMP_THRUSTER", "CHARACTER", "pilot-1", "MERIDIAN_WAREHOUSE", 5m, Now));

        Assert.Null(ResourceLedger.Consume(ledger, Guid.NewGuid(), "COMP_THRUSTER",
            "CHARACTER", "pilot-1", "MERIDIAN_WAREHOUSE", 2m, Now, consumeReserved: true));
        Assert.Null(ResourceLedger.Release(ledger, Guid.NewGuid(), "COMP_THRUSTER",
            "CHARACTER", "pilot-1", "MERIDIAN_WAREHOUSE", 4m, Now));

        Assert.Equal(8m, ResourceLedger.Available(ledger, "COMP_THRUSTER", "CHARACTER",
            "pilot-1", "MERIDIAN_WAREHOUSE"));
        Assert.Equal(0m, ledger.Balances.Values.Single().Reserved);
        Assert.Null(ResourceLedger.ValidateInvariants(ledger));
    }

    [Fact]
    public void TransferIsAtomicAndPreservesTotalQuantity()
    {
        var ledger = new ResourceLedgerState();
        Assert.Null(ResourceLedger.Credit(ledger, Guid.NewGuid(), "GAS_HELIUM",
            ResourceCategory.Gas, "ORGANIZATION", "org-1", "ASTEROID_A", 25m, "PU", Now));

        Assert.Equal("insufficient-resource", ResourceLedger.Transfer(ledger, Guid.NewGuid(),
            "GAS_HELIUM", "ORGANIZATION", "org-1", "ASTEROID_A", "MERIDIAN_WAREHOUSE", 26m, Now));
        Assert.Single(ledger.Balances);
        Assert.Equal(25m, ledger.Balances.Values.Sum(x => x.Quantity));

        Guid transfer = Guid.NewGuid();
        Assert.Null(ResourceLedger.Transfer(ledger, transfer, "GAS_HELIUM", "ORGANIZATION",
            "org-1", "ASTEROID_A", "MERIDIAN_WAREHOUSE", 10m, Now));
        Assert.Null(ResourceLedger.Transfer(ledger, transfer, "GAS_HELIUM", "ORGANIZATION",
            "org-1", "ASTEROID_A", "MERIDIAN_WAREHOUSE", 10m, Now.AddMinutes(1)));
        Assert.Equal(25m, ledger.Balances.Values.Sum(x => x.Quantity));
        Assert.Equal(15m, ResourceLedger.Available(ledger, "GAS_HELIUM", "ORGANIZATION", "org-1", "ASTEROID_A"));
        Assert.Equal(10m, ResourceLedger.Available(ledger, "GAS_HELIUM", "ORGANIZATION", "org-1", "MERIDIAN_WAREHOUSE"));
        Assert.Equal(2, ledger.Balances.Count);
    }

    [Fact]
    public void InvalidQuantitiesAndCorruptBalancesFailInvariantChecks()
    {
        var ledger = new ResourceLedgerState();
        Assert.Equal("invalid-resource-request", ResourceLedger.Credit(ledger, Guid.NewGuid(),
            "ORE_IRON", ResourceCategory.Ore, "CHARACTER", "pilot-1", "CARGO", 0m, "PU", Now));

        ledger.Balances.Add("broken", new ResourceBalance
        {
            ItemId = "ORE_IRON", Category = ResourceCategory.Ore, OwnerType = "CHARACTER",
            OwnerId = "pilot-1", LocationId = "CARGO", Quantity = 1m, Reserved = 2m, Unit = "PU"
        });
        Assert.Equal("resource-ledger-invariant-violation", ResourceLedger.ValidateInvariants(ledger));
    }

    [Fact]
    public void LedgerStateRoundTripsThroughJson()
    {
        var ledger = new ResourceLedgerState();
        Assert.Null(ResourceLedger.Credit(ledger, Guid.NewGuid(), "LEGACY_ORE_MIX",
            ResourceCategory.Legacy, "CHARACTER", "pilot-1", "NEW_EDEN_CITIZEN_CARGO", 7m, "PU", Now));

        string json = System.Text.Json.JsonSerializer.Serialize(ledger,
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        ResourceLedgerState? restored = System.Text.Json.JsonSerializer.Deserialize<ResourceLedgerState>(json,
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));

        Assert.NotNull(restored);
        Assert.Null(ResourceLedger.ValidateInvariants(restored));
        Assert.Equal(7m, ResourceLedger.Available(restored, "LEGACY_ORE_MIX", "CHARACTER",
            "pilot-1", "NEW_EDEN_CITIZEN_CARGO"));
    }
}
