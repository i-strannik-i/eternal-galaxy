namespace EternalGalaxy.Server;

internal sealed record NewEdenQuestProgressRequest(int Progress);
internal sealed record NewEdenFirstContract(Guid ContractId, int RewardCredits, Guid? ReceiptId = null);
internal sealed record NewEdenQuestProgressSnapshot(int Progress, NewEdenFirstContract? Contract = null,
    bool FirstVoyageReturned = false, Guid? ProducedKernId = null)
{
    public bool PilotQualified => Progress >= 13 * 8 + 7;
    public bool CadetReturned => Progress >= 14 * 8 + 7;
    public int FirstContractReward => AccountStore.FirstContractReward;
}

internal sealed partial class AccountStore
{
    internal const int FirstContractReward = 96;
    private const int FirstVoyageReward = 24;
    private const string WorkshopPacket = "NE_WORKSHOP_SERVICE_PACKET";
    private const string SettlementFund = "NEW_EDEN_SETTLEMENT";

    internal (NewEdenQuestProgressSnapshot? State, string? Error) ReadNewEdenQuestProgress(
        Guid account, Guid characterId)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(x => x.Account == account && x.Character.Id == characterId))
                return (null, "character-not-found");
            return (CampaignSnapshot(data, characterId), null);
        }
    }

    internal (NewEdenQuestProgressSnapshot? State, string? Error) SaveNewEdenQuestProgress(
        Guid account, Guid characterId, int progress)
    {
        if (!IsValidQuestProgress(progress))
            return (null, "invalid-progress");

        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(x => x.Account == account && x.Character.Id == characterId))
                return (null, "character-not-found");

            int current = data.NewEdenQuestProgress.GetValueOrDefault(characterId);
            if (progress == current)
                return (CampaignSnapshot(data, characterId), null);
            if (!CanAdvanceQuestProgress(current, progress))
                return (null, "progress-conflict");

            data.NewEdenQuestProgress[characterId] = progress;
            Write(data);
            return (CampaignSnapshot(data, characterId), null);
        }
    }

    internal (NewEdenQuestProgressSnapshot? State, string? Error) ExecuteFirstContract(Guid account,
        Guid character, bool deliver, bool present, DateTimeOffset now)
    {
        lock (gate)
        {
            var data = Read();
            if (!OwnsCharacter(data, account, character))
                return (null, "character-not-found");
            var campaign = CampaignSnapshot(data, character);
            if (!campaign.CadetReturned)
                return (null, "academy-incomplete");

            var contract = campaign.Contract;
            if (contract?.ReceiptId != null || !deliver && contract != null)
                return (campaign, null);
            if (deliver && contract == null)
                return (null, "contract-not-accepted");
            if (!present)
                return (null, "contract-terminal-out-of-range");

            string courier = character.ToString("N");
            if (!deliver)
            {
                contract = new NewEdenFirstContract(Guid.NewGuid(), FirstContractReward);
                string? issue = ResourceLedger.Credit(data.ResourceLedger, contract.ContractId, WorkshopPacket,
                    ResourceCategory.Commodity, "COURIER", courier, "HAND_CARRY", 1, "EA", now, "CONTRACT_PICKUP");
                if (issue != null)
                    return (null, issue);
            }
            else
            {
                var buyer = ProductionCitizen(data, character, now);
                NewEdenEconomy.AdvanceDistrict(data.EdenDistrict, now);
                int reward = contract!.RewardCredits;
                if (buyer.Credits > long.MaxValue - reward)
                    return (null, "contract-payment-unavailable");
                // The introductory campaign guarantees this one-time reward. Ordinary sellers
                // still settle against the district's operating balance.
                bool useCampaignFunding = data.EdenDistrict.Treasury < reward;

                var transfer = ResourceLedger.Transfer(data.ResourceLedger, Guid.NewGuid(), WorkshopPacket,
                    "COURIER", courier, "HAND_CARRY", MeridianLogistics.PlanetWorkshopWarehouse, 1, now);
                if (transfer != null)
                    return (null, transfer);
                Guid receipt = Guid.NewGuid();
                if (ResourceLedger.RecordCreditSettlement(data.ResourceLedger, receipt,
                    useCampaignFunding ? "NEW_EDEN_CAMPAIGN_FUND" : SettlementFund, character, reward, now) is { } settleError)
                    return (null, settleError);
                if (!useCampaignFunding)
                    data.EdenDistrict.Treasury -= reward;
                buyer.Credits += reward;
                buyer.Revision++;
                contract = contract with { ReceiptId = receipt };
            }

            data.NewEdenFirstContracts[character] = contract;
            Write(data);
            return (CampaignSnapshot(data, character), null);
        }
    }

    private static NewEdenQuestProgressSnapshot CampaignSnapshot(StoreData data, Guid character) =>
        new(data.NewEdenQuestProgress.GetValueOrDefault(character), data.NewEdenFirstContracts.GetValueOrDefault(character),
            data.MeridianCargo.Shipments.Any(batch => batch.CharacterId == character && batch.VoyageReturned),
            data.MeridianShips.Ships.Values.FirstOrDefault(ship => ship.OwnerCharacterId == character
                && ship.VariantId == "INDUSTRIAL_KERN" && ship.ProductionOrderId != null
                && ship.OperationalStatus != "DESTROYED")?.Id);

    private static bool AdvanceFirstVoyages(StoreData data, DateTimeOffset now)
    {
        bool changed = false;
        foreach (var voyage in data.MeridianCargo.Shipments.Where(item =>
                     item.FirstVoyage && item.Status == "DELIVERED" && !item.VoyageReturned))
        {
            if (voyage.VoyageReceiptId == null)
            {
                var citizen = ProductionCitizen(data, voyage.CharacterId, now);
                if (data.EdenDistrict.Treasury < FirstVoyageReward || citizen.Credits > long.MaxValue - FirstVoyageReward)
                    continue;
                Guid receipt = ModuleLedgerRequest(voyage.Id, "FIRST_VOYAGE_PAYMENT", voyage.Resource);
                if (ResourceLedger.RecordCreditSettlement(data.ResourceLedger, receipt, SettlementFund,
                    voyage.CharacterId, FirstVoyageReward, now) is { } error)
                    throw new InvalidDataException($"First voyage payment could not be recorded: {error}.");
                data.EdenDistrict.Treasury -= FirstVoyageReward;
                citizen.Credits += FirstVoyageReward;
                citizen.Revision++;
                voyage.VoyageReceiptId = receipt;
                changed = true;
            }

            if (voyage.ShipId is { } id && data.MeridianShips.Ships.TryGetValue(id, out var ship)
                && IsKernAtCargoSpaceport(ship))
            {
                voyage.VoyageReturned = true;
                changed = true;
            }
        }
        return changed;
    }

    private static bool IsValidQuestProgress(int progress)
    {
        if (progress < 0 || progress > 14 * 8 + 7)
            return false;
        int stage = progress / 8;
        int samples = progress % 8;
        return stage switch
        {
            0 or 1 or 2 or 3 => samples == 0,
            4 => samples is >= 0 and <= 6,
            >= 5 and <= 14 => samples == 7,
            _ => false
        };
    }

    private static bool CanAdvanceQuestProgress(int current, int next)
    {
        if (!IsValidQuestProgress(current) || !IsValidQuestProgress(next))
            return false;
        int currentStage = current / 8;
        int nextStage = next / 8;
        int currentSamples = current % 8;
        int nextSamples = next % 8;
        if (nextStage == currentStage)
            return currentStage == 4 && (nextSamples | currentSamples) == nextSamples
                && nextSamples != currentSamples;
        if (nextStage != currentStage + 1)
            return false;
        return currentStage != 4 || CountSampleBits(currentSamples) == 2 && nextSamples == 7;
    }

    private static int CountSampleBits(int value)
    {
        int count = 0;
        for (; value != 0; value &= value - 1)
            count++;
        return count;
    }
}
