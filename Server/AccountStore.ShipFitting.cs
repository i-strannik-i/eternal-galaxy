using System.Security.Cryptography;
using System.Text;

namespace EternalGalaxy.Server;

internal sealed partial class AccountStore
{
    internal ShipFittingSnapshot? GetShipFitting(Guid account, Guid character, Guid shipId)
    {
        lock (gate)
        {
            var data = Read();
            if (!OwnsCharacter(data, account, character)
                || !data.MeridianShips.Ships.TryGetValue(shipId, out var ship)
                || ship.OwnerKind != "PLAYER" || ship.OwnerAccountId != account || ship.OwnerCharacterId != character)
                return null;
            return CreateFittingSnapshot(data, ship);
        }
    }

    internal ShipFittingResult InstallShipModule(Guid account, Guid character, Guid shipId,
        ShipModuleInstallRequest request, DateTimeOffset now)
    {
        if (request.RequestId == Guid.Empty || string.IsNullOrWhiteSpace(request.SlotId)
            || string.IsNullOrWhiteSpace(request.ModuleItemId))
            return new("invalid-fitting-request");

        string fingerprint = FittingFingerprint("INSTALL", account, character, shipId, request);
        lock (gate)
        {
            var data = Read();
            if (data.ShipFitting.Receipts.TryGetValue(request.RequestId, out var prior))
                return prior.Fingerprint == fingerprint ? prior.Result : new("request-id-conflict");
            ShipFittingResult result;
            if (!OwnsCharacter(data, account, character))
                result = new("character-not-found");
            else if (!data.MeridianShips.Ships.TryGetValue(shipId, out var ship)
                || ship.OwnerKind != "PLAYER" || ship.OwnerAccountId != account || ship.OwnerCharacterId != character)
                result = new("ship-not-owned");
            else if (!CanModifyFitting(ship))
                result = new("ship-must-be-docked-and-operational");
            else if (ShipFittingCatalog.FindProfile(ship.ClassId) is not { } profile)
                result = new("unsupported-ship-class");
            else if (ShipModuleCatalog.Find(request.ModuleItemId) is not { } module
                || module.SlotGroup is "DRONE_HANGAR" or "FIGHTER_HANGAR")
                result = new("module-not-installable");
            else if (ShipFittingCatalog.Slots(profile).FirstOrDefault(x => x.SlotId == request.SlotId) is not { } slot)
                result = new("fitting-slot-not-found");
            else if (module.SlotGroup != slot.SlotGroup)
                result = new("module-slot-group-mismatch");
            else if (ShipFittingCatalog.SizeRank(module.Size) > ShipFittingCatalog.SizeRank(slot.MaximumSize)
                || (!module.SupportsSubsize && module.Size != slot.MaximumSize))
                result = new("module-too-large-for-slot");
            else
                result = InstallValidated(data, ship, profile, slot, module, request, now);

            data.ShipFitting.Receipts.Add(request.RequestId, new(fingerprint, result, now));
            Write(data);
            return result;
        }
    }

    internal ShipFittingResult RemoveShipModule(Guid account, Guid character, Guid shipId,
        ShipModuleRemoveRequest request, DateTimeOffset now)
    {
        if (request.RequestId == Guid.Empty || string.IsNullOrWhiteSpace(request.SlotId))
            return new("invalid-fitting-request");

        string fingerprint = FittingFingerprint("REMOVE", account, character, shipId, request);
        lock (gate)
        {
            var data = Read();
            if (data.ShipFitting.Receipts.TryGetValue(request.RequestId, out var prior))
                return prior.Fingerprint == fingerprint ? prior.Result : new("request-id-conflict");
            ShipFittingResult result;
            if (!OwnsCharacter(data, account, character))
                result = new("character-not-found");
            else if (!data.MeridianShips.Ships.TryGetValue(shipId, out var ship)
                || ship.OwnerKind != "PLAYER" || ship.OwnerAccountId != account || ship.OwnerCharacterId != character)
                result = new("ship-not-owned");
            else if (!CanModifyFitting(ship))
                result = new("ship-must-be-docked-and-operational");
            else if (!data.ShipFitting.Ships.TryGetValue(shipId, out var fitting)
                || fitting.InstalledModules.FirstOrDefault(x => x.SlotId == request.SlotId) is not { } installed)
                result = new("fitting-slot-empty");
            else
            {
                var candidate = ResourceLedger.Clone(data.ResourceLedger);
                string? error = ResourceLedger.Credit(candidate,
                    FittingLedgerRequest(request.RequestId, "REMOVE", shipId, installed.ItemId),
                    installed.ItemId, ResourceCategory.Module, "CHARACTER", character.ToString("N"),
                    MeridianLogistics.StationCargoTerminal, 1, "EA", now, "SHIP_MODULE_UNINSTALL");
                if (error is not null)
                    result = new(error);
                else if (ResourceLedger.ValidateInvariants(candidate) is { } invalid)
                    result = new(invalid);
                else
                {
                    data.ResourceLedger = candidate;
                    fitting.InstalledModules.Remove(installed);
                    fitting.Revision++;
                    ship.UpdatedAt = now;
                    result = new(Fitting: CreateFittingSnapshot(data, ship));
                }
            }

            data.ShipFitting.Receipts.Add(request.RequestId, new(fingerprint, result, now));
            Write(data);
            return result;
        }
    }

    internal ShipFittingResult LoadShipHangarUnit(Guid account, Guid character, Guid shipId,
        ShipHangarRequest request, DateTimeOffset now) =>
        ChangeShipHangar(account, character, shipId, request, now, load: true);

    internal ShipFittingResult UnloadShipHangarUnit(Guid account, Guid character, Guid shipId,
        ShipHangarRequest request, DateTimeOffset now) =>
        ChangeShipHangar(account, character, shipId, request, now, load: false);

    private ShipFittingResult ChangeShipHangar(Guid account, Guid character, Guid shipId,
        ShipHangarRequest request, DateTimeOffset now, bool load)
    {
        if (request.RequestId == Guid.Empty || string.IsNullOrWhiteSpace(request.ItemId) || request.Quantity <= 0)
            return new("invalid-hangar-request");
        string operation = load ? "LOAD_HANGAR" : "UNLOAD_HANGAR";
        string fingerprint = FittingFingerprint(operation, account, character, shipId, request);
        lock (gate)
        {
            var data = Read();
            if (data.ShipFitting.Receipts.TryGetValue(request.RequestId, out var prior))
                return prior.Fingerprint == fingerprint ? prior.Result : new("request-id-conflict");
            ShipFittingResult result;
            if (!OwnsCharacter(data, account, character))
                result = new("character-not-found");
            else if (!data.MeridianShips.Ships.TryGetValue(shipId, out var ship)
                || ship.OwnerKind != "PLAYER" || ship.OwnerAccountId != account || ship.OwnerCharacterId != character)
                result = new("ship-not-owned");
            else if (!CanModifyFitting(ship))
                result = new("ship-must-be-docked-and-operational");
            else if (ShipFittingCatalog.FindProfile(ship.ClassId) is not { } profile)
                result = new("unsupported-ship-class");
            else if (ShipModuleCatalog.Find(request.ItemId) is not { } module
                || ShipModuleCatalog.HangarUse(module.ItemId) is not { } hangarUse
                || !ShipModuleCatalog.IsClassCompatible(module, ship.ClassId))
                result = new("hangar-item-incompatible");
            else
                result = ChangeValidatedHangar(data, ship, profile, module, hangarUse,
                    request, now, load);

            data.ShipFitting.Receipts.Add(request.RequestId, new(fingerprint, result, now));
            Write(data);
            return result;
        }
    }

    private static ShipFittingResult ChangeValidatedHangar(StoreData data, MeridianShipRecord ship,
        ShipFittingProfile profile, ShipModuleSpec module, (string HangarType, int Hcu) hangarUse,
        ShipHangarRequest request, DateTimeOffset now, bool load)
    {
        bool isNew = !data.ShipFitting.Ships.TryGetValue(ship.Id, out var fitting);
        fitting ??= new ShipFittingRecord
        {
            ShipId = ship.Id,
            OwnerCharacterId = ship.OwnerCharacterId,
            ClassId = ship.ClassId
        };
        int capacity = hangarUse.HangarType == "DRONE" ? profile.DroneHangarHcu : profile.FighterHangarHcu;
        long used = fitting.HangarUnits.Sum(x =>
        {
            var itemUse = ShipModuleCatalog.HangarUse(x.ItemId);
            return itemUse?.HangarType == hangarUse.HangarType ? (long)itemUse.Value.Hcu * x.Quantity : 0L;
        });
        string ownerId = ship.OwnerCharacterId.ToString("N");
        var existing = fitting.HangarUnits.FirstOrDefault(x => x.ItemId == module.ItemId);

        if (load)
        {
            if (capacity <= 0)
                return new("hangar-not-available", CreateFittingSnapshot(data, ship));
            long requestedHcu = (long)hangarUse.Hcu * request.Quantity;
            if (used + requestedHcu > capacity)
                return new("hangar-capacity-exceeded", CreateFittingSnapshot(data, ship));
            string key = ResourceLedgerState.Key(module.ItemId, "CHARACTER", ownerId, MeridianLogistics.StationCargoTerminal);
            if (!data.ResourceLedger.Balances.TryGetValue(key, out var balance)
                || balance.Category != ResourceCategory.Module || balance.Unit != "EA")
                return new("hangar-inventory-definition-conflict", CreateFittingSnapshot(data, ship));
            if (balance.Quantity - balance.Reserved < request.Quantity)
                return new("hangar-item-not-in-inventory", CreateFittingSnapshot(data, ship));

            var candidate = ResourceLedger.Clone(data.ResourceLedger);
            string? error = ResourceLedger.Consume(candidate,
                FittingLedgerRequest(request.RequestId, "LOAD", ship.Id, module.ItemId),
                module.ItemId, "CHARACTER", ownerId, MeridianLogistics.StationCargoTerminal, request.Quantity, now);
            if (error is not null)
                return new(error);
            if (ResourceLedger.ValidateInvariants(candidate) is { } invalid)
                return new(invalid);
            data.ResourceLedger = candidate;
            if (existing is null)
                fitting.HangarUnits.Add(new(module.ItemId, request.Quantity, now));
            else
                fitting.HangarUnits[fitting.HangarUnits.IndexOf(existing)] =
                    existing with { Quantity = checked(existing.Quantity + request.Quantity) };
        }
        else
        {
            if (existing is null || existing.Quantity < request.Quantity)
                return new("hangar-item-not-stored", CreateFittingSnapshot(data, ship));
            var candidate = ResourceLedger.Clone(data.ResourceLedger);
            string? error = ResourceLedger.Credit(candidate,
                FittingLedgerRequest(request.RequestId, "UNLOAD", ship.Id, module.ItemId),
                module.ItemId, ResourceCategory.Module, "CHARACTER", ownerId, MeridianLogistics.StationCargoTerminal,
                request.Quantity, "EA", now, "SHIP_HANGAR_UNLOAD");
            if (error is not null)
                return new(error);
            if (ResourceLedger.ValidateInvariants(candidate) is { } invalid)
                return new(invalid);
            data.ResourceLedger = candidate;
            int remaining = existing.Quantity - request.Quantity;
            if (remaining == 0)
                fitting.HangarUnits.Remove(existing);
            else
                fitting.HangarUnits[fitting.HangarUnits.IndexOf(existing)] = existing with { Quantity = remaining };
        }

        if (isNew)
            data.ShipFitting.Ships.Add(ship.Id, fitting);
        fitting.Revision++;
        ship.UpdatedAt = now;
        return new(Fitting: CreateFittingSnapshot(data, ship));
    }

    private static ShipFittingResult InstallValidated(StoreData data, MeridianShipRecord ship,
        ShipFittingProfile profile, ShipFittingSlotDefinition slot, ShipModuleSpec module,
        ShipModuleInstallRequest request, DateTimeOffset now)
    {
        bool isNew = !data.ShipFitting.Ships.TryGetValue(ship.Id, out var fitting);
        fitting ??= new ShipFittingRecord
        {
            ShipId = ship.Id,
            OwnerCharacterId = ship.OwnerCharacterId,
            ClassId = ship.ClassId
        };
        if (!ShipModuleCatalog.IsClassCompatible(module, ship.ClassId))
            return new("module-class-incompatible", CreateFittingSnapshot(data, ship));
        if (fitting.InstalledModules.Any(x => x.SlotId == slot.SlotId))
            return new("fitting-slot-occupied", CreateFittingSnapshot(data, ship));

        string ownerId = ship.OwnerCharacterId.ToString("N");
        string ledgerKey = ResourceLedgerState.Key(module.ItemId, "CHARACTER", ownerId, MeridianLogistics.StationCargoTerminal);
        if (!data.ResourceLedger.Balances.TryGetValue(ledgerKey, out var balance)
            || balance.Category != ResourceCategory.Module || balance.Unit != "EA")
            return new("module-inventory-definition-conflict", CreateFittingSnapshot(data, ship));
        if (balance.Quantity - balance.Reserved < 1m)
            return new("module-not-in-inventory", CreateFittingSnapshot(data, ship));

        var installed = fitting.InstalledModules
            .Select(x => ShipModuleCatalog.Find(x.ItemId))
            .Where(x => x is not null)
            .Cast<ShipModuleSpec>()
            .Append(module)
            .ToArray();
        int pwr = installed.Sum(x => x.PwrDraw);
        int pwrBonus = installed.Sum(x => x.PowerBonus);
        int peakPwr = installed.Sum(x => x.PeakPwrDraw);
        int cpu = installed.Sum(x => x.CpuLoad);
        int heat = installed.Sum(x => x.HeatLoad);
        if (pwr > profile.PwrBudget + pwrBonus)
            return new("power-grid-exceeded", CreateFittingSnapshot(data, ship));
        if (peakPwr > profile.PwrBudget + pwrBonus)
            return new("peak-power-exceeded", CreateFittingSnapshot(data, ship));
        if (cpu > profile.CpuBudget)
            return new("cpu-budget-exceeded", CreateFittingSnapshot(data, ship));
        if (heat > profile.HeatBudget)
            return new("heat-budget-exceeded", CreateFittingSnapshot(data, ship));

        var candidate = ResourceLedger.Clone(data.ResourceLedger);
        string? error = ResourceLedger.Consume(candidate,
            FittingLedgerRequest(request.RequestId, "INSTALL", ship.Id, module.ItemId),
            module.ItemId, "CHARACTER", ownerId, MeridianLogistics.StationCargoTerminal, 1, now);
        if (error is not null)
            return new(error);
        if (ResourceLedger.ValidateInvariants(candidate) is { } invalid)
            return new(invalid);

        data.ResourceLedger = candidate;
        if (isNew)
            data.ShipFitting.Ships.Add(ship.Id, fitting);
        fitting.InstalledModules.Add(new(slot.SlotId, module.ItemId, now));
        fitting.Revision++;
        ship.UpdatedAt = now;
        return new(Fitting: CreateFittingSnapshot(data, ship));
    }

    private static ShipFittingSnapshot CreateFittingSnapshot(StoreData data, MeridianShipRecord ship)
    {
        ShipFittingProfile profile = ShipFittingCatalog.FindProfile(ship.ClassId)
            ?? throw new InvalidDataException($"Missing fitting profile for {ship.ClassId}.");
        ShipFittingRecord? fitting = data.ShipFitting.Ships.GetValueOrDefault(ship.Id);
        var installedBySlot = fitting?.InstalledModules.ToDictionary(x => x.SlotId, StringComparer.Ordinal)
            ?? new Dictionary<string, InstalledShipModule>(StringComparer.Ordinal);
        var slots = ShipFittingCatalog.Slots(profile).Select(slot =>
        {
            InstalledShipModule? installed = installedBySlot.GetValueOrDefault(slot.SlotId);
            ShipModuleSpec? module = installed is null ? null : ShipModuleCatalog.Find(installed.ItemId);
            return new ShipFittingSlotSnapshot(slot.SlotId, slot.SlotGroup, slot.MaximumSize,
                installed?.ItemId, module?.DisplayName);
        }).ToArray();
        ShipModuleSpec[] modules = installedBySlot.Values.Select(x => ShipModuleCatalog.Find(x.ItemId))
            .Where(x => x is not null).Cast<ShipModuleSpec>().ToArray();
        var hangarUnits = fitting?.HangarUnits ?? [];
        var hangarSnapshots = hangarUnits.Select(unit =>
        {
            var use = ShipModuleCatalog.HangarUse(unit.ItemId);
            var spec = ShipModuleCatalog.Find(unit.ItemId);
            return new ShipHangarUnitSnapshot(unit.ItemId, spec?.DisplayName ?? unit.ItemId,
                use?.HangarType ?? "UNKNOWN", unit.Quantity, use?.Hcu ?? 0,
                (use?.Hcu ?? 0) * unit.Quantity);
        }).ToArray();
        int droneUsed = hangarSnapshots.Where(x => x.HangarType == "DRONE").Sum(x => x.TotalHcu);
        int fighterUsed = hangarSnapshots.Where(x => x.HangarType == "FIGHTER").Sum(x => x.TotalHcu);
        return new(ship.Id, ship.ClassId, Array.AsReadOnly(slots),
            modules.Sum(x => x.PwrDraw), profile.PwrBudget + modules.Sum(x => x.PowerBonus),
            modules.Sum(x => x.CpuLoad), profile.CpuBudget,
            modules.Sum(x => x.HeatLoad), profile.HeatBudget,
            profile.DroneHangarHcu, profile.FighterHangarHcu, profile.DroneControl,
            profile.FighterCommand, Array.AsReadOnly(hangarSnapshots), droneUsed, fighterUsed,
            fitting?.Revision ?? 0);
    }

    private static bool CanModifyFitting(MeridianShipRecord ship) =>
        ship.OperationalStatus == "OPERATIONAL" && ship.StationPresence == "DOCKED";

    private static string FittingFingerprint<T>(string operation, Guid account, Guid character,
        Guid shipId, T request) => Convert.ToHexString(SHA256.HashData(
            System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new { operation, account, character, shipId, request })));

    private static Guid FittingLedgerRequest(Guid requestId, string operation, Guid shipId, string itemId)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(
            $"SHIP_FITTING:{requestId:N}:{operation}:{shipId:N}:{itemId}"));
        return new Guid(hash.AsSpan(0, 16));
    }
}
