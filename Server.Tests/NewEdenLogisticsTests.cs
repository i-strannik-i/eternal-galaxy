using System.Text.Json;
using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class NewEdenLogisticsTests
{
    private static readonly DateTimeOffset Morning = new(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void RomanMinesIntoQuarryBuffer_WithoutFeedingWorkshopOrMarket()
    {
        var district = new EdenDistrict { Quarry = 10, OreStock = 12 };
        var logistics = new EdenLogisticsState();

        Assert.True(NewEdenLogistics.Advance(district, logistics, Morning));
        Assert.True(NewEdenLogistics.Advance(district, logistics, Morning.AddMinutes(30)));

        Assert.Equal(9, district.Quarry);
        Assert.Equal(1, logistics.QuarryBufferOre);
        Assert.Equal(12, district.OreStock);
        Assert.Equal(0, district.WorkshopJobsCompleted);
        Assert.Equal(1, logistics.RomanUnitsMined);
        var snapshot = NewEdenLogistics.Snapshot(district, logistics, Morning.AddMinutes(30));
        Assert.Equal(NewEdenLogistics.RomanNpcId, snapshot.QuarryOperatorNpcId);
        Assert.Equal("MINING", snapshot.QuarryTaskStatus);
    }

    [Fact]
    public void RomanRespectsShiftBreak_AndDoesNotMineOutsideShift()
    {
        var district = new EdenDistrict { Quarry = 10 };
        var logistics = new EdenLogisticsState();
        NewEdenLogistics.Advance(district, logistics, Morning);
        NewEdenLogistics.Advance(district, logistics, Morning.AddHours(4));

        Assert.Equal(7, logistics.QuarryBufferOre);
        Assert.Equal(3, district.Quarry);
        Assert.Equal("BREAK", NewEdenLogistics.Snapshot(district, logistics,
            new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero)).QuarryTaskStatus);
        NewEdenLogistics.Advance(district, logistics,
            new DateTimeOffset(2026, 1, 1, 13, 30, 0, TimeSpan.Zero));
        Assert.Equal(9, logistics.QuarryBufferOre);
        Assert.Equal(1, district.Quarry);
    }

    [Fact]
    public void RomanStopsWhenBufferIsFullOrDepositIsEmpty()
    {
        var fullDistrict = new EdenDistrict { Quarry = 10 };
        var full = new EdenLogisticsState { QuarryBufferOre = EdenLogisticsState.QuarryBufferCapacity };
        NewEdenLogistics.Advance(fullDistrict, full, Morning);
        NewEdenLogistics.Advance(fullDistrict, full, Morning.AddMinutes(30));
        Assert.Equal(10, fullDistrict.Quarry);
        Assert.Equal(EdenLogisticsState.QuarryBufferCapacity, full.QuarryBufferOre);
        Assert.Equal("BUFFER_FULL", NewEdenLogistics.Snapshot(fullDistrict, full,
            Morning.AddMinutes(30)).QuarryTaskStatus);

        var emptyDistrict = new EdenDistrict { Quarry = 0 };
        var empty = new EdenLogisticsState();
        NewEdenLogistics.Advance(emptyDistrict, empty, Morning);
        NewEdenLogistics.Advance(emptyDistrict, empty, Morning.AddMinutes(30));
        Assert.Equal(0, empty.QuarryBufferOre);
        Assert.Equal("QUARRY_EMPTY", NewEdenLogistics.Snapshot(emptyDistrict, empty,
            Morning.AddMinutes(30)).QuarryTaskStatus);
    }

    [Fact]
    public void LogisticsStatePersistsAcrossAccountStoreRestart()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-logistics-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid account = Guid.NewGuid();
            var character = store.Create(account, new CharacterDraft("LogisticsPilot", false, 0, 0, 0)).Result!;
            store.AdvanceWorld(Morning);
            store.AdvanceWorld(Morning.AddMinutes(30));

            var restarted = new AccountStore(path, null);
            var snapshot = restarted.EdenLogistics(account, character.Id, Morning.AddMinutes(30));
            Assert.Null(snapshot.Error);
            Assert.Equal(1, snapshot.State!.QuarryBufferOre);
            Assert.Equal(1, snapshot.State.QuarryUnitsMined);
            Assert.Equal(NewEdenLogistics.RomanNpcId, snapshot.State.QuarryOperatorNpcId);

            restarted.AdvanceWorld(Morning.AddMinutes(30));
            var afterSameTick = restarted.EdenLogistics(account, character.Id, Morning.AddMinutes(30));
            Assert.Equal(1, afterSameTick.State!.QuarryBufferOre);
            Assert.Equal(1, afterSameTick.State.QuarryUnitsMined);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void CargoReservationMovesOreExactlyOnce_AndIsIdempotent()
    {
        var logistics = new EdenLogisticsState { QuarryBufferOre = 8 };
        Guid character = Guid.NewGuid();
        Guid requestId = Guid.NewGuid();
        var request = new EdenCargoLoadRequest(requestId, 3);

        var first = NewEdenLogistics.ReserveCargo(logistics, character, request, Morning);
        var retry = NewEdenLogistics.ReserveCargo(logistics, character, request, Morning.AddMinutes(1));

        Assert.Null(first.Error);
        Assert.Null(retry.Error);
        Assert.Equal(first.Batch!.Id, retry.Batch!.Id);
        Assert.Equal(5, logistics.QuarryBufferOre);
        Assert.Single(logistics.CargoBatches);
        Assert.Equal(3, retry.Batch.Quantity);
        Assert.Equal("READY_FOR_PICKUP", retry.Batch.Status);
    }

    [Fact]
    public void CargoReservationRejectsInsufficientOreAndInvalidQuantity()
    {
        var logistics = new EdenLogisticsState { QuarryBufferOre = 2 };
        Guid character = Guid.NewGuid();

        var insufficient = NewEdenLogistics.ReserveCargo(logistics, character,
            new EdenCargoLoadRequest(Guid.NewGuid(), 3), Morning);
        var tooLarge = NewEdenLogistics.ReserveCargo(logistics, character,
            new EdenCargoLoadRequest(Guid.NewGuid(), EdenLogisticsState.MaxCargoBatchUnits + 1), Morning);
        var zero = NewEdenLogistics.ReserveCargo(logistics, character,
            new EdenCargoLoadRequest(Guid.NewGuid(), 0), Morning);

        Assert.Equal("insufficient-quarry-buffer", insufficient.Error);
        Assert.Equal("invalid-cargo-request", tooLarge.Error);
        Assert.Equal("invalid-cargo-request", zero.Error);
        Assert.Equal(2, logistics.QuarryBufferOre);
        Assert.Empty(logistics.CargoBatches);
    }

    [Fact]
    public void ReusingRequestIdWithDifferentPayloadIsRejected()
    {
        var logistics = new EdenLogisticsState { QuarryBufferOre = 8 };
        Guid character = Guid.NewGuid();
        Guid requestId = Guid.NewGuid();

        var first = NewEdenLogistics.ReserveCargo(logistics, character,
            new EdenCargoLoadRequest(requestId, 2), Morning);
        var changedQuantity = NewEdenLogistics.ReserveCargo(logistics, character,
            new EdenCargoLoadRequest(requestId, 3), Morning);
        var changedOwner = NewEdenLogistics.ReserveCargo(logistics, Guid.NewGuid(),
            new EdenCargoLoadRequest(requestId, 2), Morning);

        Assert.Null(first.Error);
        Assert.Equal("idempotency-conflict", changedQuantity.Error);
        Assert.Equal("idempotency-conflict", changedOwner.Error);
        Assert.Equal(6, logistics.QuarryBufferOre);
        Assert.Single(logistics.CargoBatches);
    }

    [Fact]
    public void CargoReservationPersistsAndDoesNotDuplicateAfterRestart()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-cargo-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid account = Guid.NewGuid();
            var character = store.Create(account, new CharacterDraft("CargoPilot", false, 0, 0, 0)).Result!;
            store.AdvanceWorld(Morning);
            store.AdvanceWorld(Morning);

            // Set up a known buffer through the persisted JSON using the same store schema.
            var json = File.ReadAllText(path);
            json = json.Replace("\"quarryBufferOre\":0", "\"quarryBufferOre\":4");
            File.WriteAllText(path, json);

            Guid requestId = Guid.NewGuid();
            var first = store.ReserveEdenCargo(account, character.Id,
                new EdenCargoLoadRequest(requestId, 2), Morning.AddHours(1));
            var restarted = new AccountStore(path, null);
            var retry = restarted.ReserveEdenCargo(account, character.Id,
                new EdenCargoLoadRequest(requestId, 2), Morning.AddHours(1).AddMinutes(1));
            var snapshot = restarted.EdenLogistics(account, character.Id, Morning.AddHours(1));

            Assert.Null(first.Error);
            Assert.Null(retry.Error);
            Assert.Equal(first.Batch!.Id, retry.Batch!.Id);
            Assert.Equal(2, snapshot.State!.QuarryBufferOre);
            Assert.Single(snapshot.State.CargoBatches);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void LegacySaveWithoutLogisticsSection_UsesEmptyState()
    {
        var data = JsonSerializer.Deserialize<AccountStore.StoreData>(
            """{"edenDistrict":{"quarry":5}}""",
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(data);
        Assert.NotNull(data.EdenLogistics);
        Assert.Equal(0, data.EdenLogistics.QuarryBufferOre);
        Assert.Equal(0, data.EdenLogistics.RomanUnitsMined);
    }

    [Fact]
    public void MiraDispatchesCargoToBackgroundCarrier_AndRetryIsIdempotent()
    {
        var logistics = new EdenLogisticsState { QuarryBufferOre = 4 };
        Guid character = Guid.NewGuid();
        var reserved = NewEdenLogistics.ReserveCargo(logistics, character,
            new EdenCargoLoadRequest(Guid.NewGuid(), 3), Morning);
        Assert.Null(reserved.Error);

        Guid dispatchRequestId = Guid.NewGuid();
        var request = new EdenCargoDispatchRequest(dispatchRequestId, reserved.Batch!.Id);
        var first = NewEdenLogistics.DispatchCargo(logistics, request, Morning.AddMinutes(1));
        var retry = NewEdenLogistics.DispatchCargo(logistics, request, Morning.AddMinutes(2));

        Assert.Null(first.Error);
        Assert.Null(retry.Error);
        Assert.Equal(first.Batch!.Id, retry.Batch!.Id);
        Assert.Equal("ASSIGNED_TO_CARRIER", first.Batch.Status);
        Assert.Equal(NewEdenNpcRegistry.MiraId, first.Batch.DispatcherNpcId);
        Assert.Equal(NewEdenNpcRegistry.BackgroundCarrierId, first.Batch.CarrierNpcId);
        Assert.Equal(1, logistics.QuarryBufferOre);
    }

    [Fact]
    public void BackgroundCarrierCannotReceiveTwoActiveAssignments()
    {
        var logistics = new EdenLogisticsState { QuarryBufferOre = 8 };
        Guid character = Guid.NewGuid();
        var firstCargo = NewEdenLogistics.ReserveCargo(logistics, character,
            new EdenCargoLoadRequest(Guid.NewGuid(), 2), Morning).Batch!;
        var secondCargo = NewEdenLogistics.ReserveCargo(logistics, character,
            new EdenCargoLoadRequest(Guid.NewGuid(), 2), Morning).Batch!;

        var first = NewEdenLogistics.DispatchCargo(logistics,
            new EdenCargoDispatchRequest(Guid.NewGuid(), firstCargo.Id), Morning);
        var second = NewEdenLogistics.DispatchCargo(logistics,
            new EdenCargoDispatchRequest(Guid.NewGuid(), secondCargo.Id), Morning);

        Assert.Null(first.Error);
        Assert.Equal("carrier-busy", second.Error);
        Assert.Equal("READY_FOR_PICKUP", secondCargo.Status);
        Assert.Null(secondCargo.CarrierNpcId);
    }

    [Fact]
    public void DispatchRejectsUnknownCargoAndConflictingRequestId()
    {
        var logistics = new EdenLogisticsState { QuarryBufferOre = 4 };
        var cargo = NewEdenLogistics.ReserveCargo(logistics, Guid.NewGuid(),
            new EdenCargoLoadRequest(Guid.NewGuid(), 2), Morning).Batch!;

        var assigned = NewEdenLogistics.DispatchCargo(logistics,
            new EdenCargoDispatchRequest(Guid.NewGuid(), cargo.Id), Morning);
        var conflict = NewEdenLogistics.DispatchCargo(logistics,
            new EdenCargoDispatchRequest(Guid.NewGuid(), cargo.Id), Morning);
        var missing = NewEdenLogistics.DispatchCargo(logistics,
            new EdenCargoDispatchRequest(Guid.NewGuid(), Guid.NewGuid()), Morning);

        Assert.Null(assigned.Error);
        Assert.Equal("cargo-already-assigned", conflict.Error);
        Assert.Equal("cargo-not-found", missing.Error);
    }

    [Fact]
    public void DispatcherAssignmentPersistsAcrossAccountStoreRestart()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-dispatch-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid account = Guid.NewGuid();
            var character = store.Create(account, new CharacterDraft("DispatchPilot", false, 0, 0, 0)).Result!;
            store.AdvanceWorld(Morning);
            store.AdvanceWorld(Morning);

            var json = File.ReadAllText(path);
            json = json.Replace("\"quarryBufferOre\":0", "\"quarryBufferOre\":4");
            File.WriteAllText(path, json);

            Guid cargoRequestId = Guid.NewGuid();
            var reserved = store.ReserveEdenCargo(account, character.Id,
                new EdenCargoLoadRequest(cargoRequestId, 3), Morning.AddMinutes(1));
            Assert.Null(reserved.Error);

            Guid dispatchRequestId = Guid.NewGuid();
            var dispatched = store.DispatchEdenCargo(account, character.Id,
                new EdenCargoDispatchRequest(dispatchRequestId, reserved.Batch!.Id), Morning.AddMinutes(2));
            Assert.Null(dispatched.Error);

            var restarted = new AccountStore(path, null);
            var snapshot = restarted.EdenLogistics(account, character.Id, Morning.AddMinutes(3));
            var retry = restarted.DispatchEdenCargo(account, character.Id,
                new EdenCargoDispatchRequest(dispatchRequestId, reserved.Batch.Id), Morning.AddMinutes(3));

            Assert.Equal("LOADED", snapshot.State!.CargoBatches.Single().Status);
            Assert.Equal(NewEdenNpcRegistry.MiraId, snapshot.State.CargoBatches.Single().DispatcherNpcId);
            Assert.Equal(NewEdenNpcRegistry.BackgroundCarrierId, snapshot.State.CargoBatches.Single().CarrierNpcId);
            Assert.Equal(dispatched.Batch!.Id, retry.Batch!.Id);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void WorldTicker_AutonomouslyDispatchesReadyCargoThroughMira()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-auto-dispatch-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid account = Guid.NewGuid();
            var character = store.Create(account, new CharacterDraft("AutoDispatchPilot", false, 0, 0, 0)).Result!;
            store.AdvanceWorld(Morning);
            var json = File.ReadAllText(path);
            var lines = json.Replace("\"quarryBufferOre\":0", "\"quarryBufferOre\":4");
            File.WriteAllText(path, lines);

            var reserved = store.ReserveEdenCargo(account, character.Id,
                new EdenCargoLoadRequest(Guid.NewGuid(), 3), Morning.AddMinutes(1));
            Assert.Null(reserved.Error);

            store.AdvanceWorld(Morning.AddMinutes(2));
            var snapshot = store.EdenLogistics(account, character.Id, Morning.AddMinutes(2));

            Assert.Equal("ASSIGNED_TO_CARRIER", snapshot.State!.CargoBatches.Single().Status);
            Assert.Equal(NewEdenNpcRegistry.MiraId, snapshot.State.CargoBatches.Single().DispatcherNpcId);
            Assert.Equal(NewEdenNpcRegistry.BackgroundCarrierId, snapshot.State.CargoBatches.Single().CarrierNpcId);
            Assert.NotNull(snapshot.State.CargoBatches.Single().AssignedAt);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void WorldTicker_LoadsTransportsAndAcceptsCargoExactlyOnce()
    {
        var logistics = new EdenLogisticsState { QuarryBufferOre = 4 };
        var district = new EdenDistrict { WorkshopInputInitialized = true, WorkshopInputOre = 0 };
        var reserved = NewEdenLogistics.ReserveCargo(logistics, Guid.NewGuid(),
            new EdenCargoLoadRequest(Guid.NewGuid(), 3), Morning);
        Assert.Null(reserved.Error);
        var assigned = NewEdenLogistics.DispatchCargo(logistics,
            new EdenCargoDispatchRequest(Guid.NewGuid(), reserved.Batch!.Id), Morning);
        Assert.Null(assigned.Error);

        Assert.True(NewEdenLogistics.AdvanceTransport(logistics, district, Morning.AddMinutes(1)));
        Assert.Equal("LOADED", logistics.CargoBatches.Single().Status);
        Assert.True(NewEdenLogistics.AdvanceTransport(logistics, district, Morning.AddMinutes(2)));
        Assert.Equal("IN_TRANSIT", logistics.CargoBatches.Single().Status);
        Assert.True(NewEdenLogistics.AdvanceTransport(logistics, district, Morning.AddMinutes(12)));
        Assert.Equal("ACCEPTED", logistics.CargoBatches.Single().Status);
        Assert.Equal(3, logistics.WorkshopWarehouseOre);
        Assert.True(NewEdenLogistics.AdvanceTransport(logistics, district, Morning.AddMinutes(13)));
        Assert.Equal(3, district.WorkshopInputOre);
        Assert.Equal(0, logistics.WorkshopWarehouseOre);
        Assert.Equal(3, logistics.WorkshopInputTransferred);
        Assert.False(NewEdenLogistics.AdvanceTransport(logistics, district, Morning.AddMinutes(14)));
        Assert.Equal(3, district.WorkshopInputOre);
    }

    [Fact]
    public void WarehouseCapacityPreventsPartialOrDuplicateAcceptance()
    {
        var logistics = new EdenLogisticsState { WorkshopWarehouseOre = 22 };
        var district = new EdenDistrict { WorkshopInputOre = EdenLogisticsState.WorkshopInputCapacity, WorkshopInputInitialized = true };
        var batch = new EdenCargoBatch
        {
            Id = Guid.NewGuid(), RequestId = Guid.NewGuid(), CreatedByCharacterId = Guid.NewGuid(),
            Quantity = 3, Status = "DELIVERED", CreatedAt = Morning, Resource = "ORE"
        };
        logistics.CargoBatches.Add(batch);

        Assert.False(NewEdenLogistics.AdvanceTransport(logistics, district, Morning.AddMinutes(1)));
        Assert.Equal("DELIVERED", batch.Status);
        Assert.Equal(22, logistics.WorkshopWarehouseOre);
        Assert.Equal(EdenLogisticsState.WorkshopInputCapacity, district.WorkshopInputOre);
    }

    [Fact]
    public void WorkshopConsumesDedicatedInputInsteadOfMarketStockAfterLogisticsActivation()
    {
        var district = new EdenDistrict
        {
            OreStock = 12, AlloyStock = 0, WorkshopInputOre = 2, WorkshopInputInitialized = true,
            MarketTick = Morning.AddMinutes(30).ToUnixTimeSeconds() / 60 / 10,
            WorkshopTick = Morning.ToUnixTimeSeconds() / 60 / 30
        };
        NewEdenEconomy.AdvanceDistrict(district, Morning.AddMinutes(30));

        Assert.Equal(12, district.OreStock);
        Assert.Equal(0, district.WorkshopInputOre);
        Assert.Equal(1, district.AlloyStock);
        Assert.Equal(1, district.WorkshopJobsCompleted);
    }

    [Fact]
    public void PreviouslyTransferredBatchCannotTransferAgainWhenNewWarehouseOreArrives()
    {
        var logistics = new EdenLogisticsState { WorkshopWarehouseOre = 3 };
        var district = new EdenDistrict { WorkshopInputOre = 0, WorkshopInputInitialized = true };
        var oldBatch = new EdenCargoBatch
        {
            Id = Guid.NewGuid(), RequestId = Guid.NewGuid(), CreatedByCharacterId = Guid.NewGuid(),
            Quantity = 3, TransferredToWorkshop = 3, Status = "ACCEPTED",
            CreatedAt = Morning, AcceptedAt = Morning
        };
        var newBatch = new EdenCargoBatch
        {
            Id = Guid.NewGuid(), RequestId = Guid.NewGuid(), CreatedByCharacterId = Guid.NewGuid(),
            Quantity = 2, Status = "ACCEPTED",
            CreatedAt = Morning.AddMinutes(2), AcceptedAt = Morning.AddMinutes(2)
        };
        logistics.CargoBatches.Add(oldBatch);
        logistics.CargoBatches.Add(newBatch);

        Assert.True(NewEdenLogistics.AdvanceTransport(logistics, district, Morning.AddMinutes(4)));
        Assert.Equal(2, district.WorkshopInputOre);
        Assert.Equal(1, logistics.WorkshopWarehouseOre);
        Assert.Equal(3, oldBatch.TransferredToWorkshop);
        Assert.Equal(2, newBatch.TransferredToWorkshop);
    }

    [Fact]
    public void TransportStatePersistsAcrossAccountStoreRestart()
    {
        string path = Path.Combine(Path.GetTempPath(), $"eternal-galaxy-transport-{Guid.NewGuid():N}.json");
        try
        {
            var store = new AccountStore(path, null);
            Guid account = Guid.NewGuid();
            var character = store.Create(account, new CharacterDraft("TransportPilot", false, 0, 0, 0)).Result!;
            store.AdvanceWorld(Morning);
            var json = File.ReadAllText(path).Replace("\"quarryBufferOre\":0", "\"quarryBufferOre\":4");
            File.WriteAllText(path, json);
            var reserved = store.ReserveEdenCargo(account, character.Id,
                new EdenCargoLoadRequest(Guid.NewGuid(), 3), Morning.AddMinutes(1));
            Assert.Null(reserved.Error);
            store.DispatchEdenCargo(account, character.Id,
                new EdenCargoDispatchRequest(Guid.NewGuid(), reserved.Batch!.Id), Morning.AddMinutes(2));
            store.AdvanceWorld(Morning.AddMinutes(3));
            var restarted = new AccountStore(path, null);
            var loaded = restarted.EdenLogistics(account, character.Id, Morning.AddMinutes(3)).State!.CargoBatches.Single();
            Assert.Equal("LOADED", loaded.Status);
            restarted.AdvanceWorld(Morning.AddMinutes(4));
            var transit = restarted.EdenLogistics(account, character.Id, Morning.AddMinutes(4)).State!.CargoBatches.Single();
            Assert.Equal("IN_TRANSIT", transit.Status);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

}
