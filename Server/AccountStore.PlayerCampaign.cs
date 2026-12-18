namespace EternalGalaxy.Server;

internal sealed record NewEdenQuestProgressRequest(int Progress);
internal sealed record NewEdenQuestProgressSnapshot(int Progress);

internal sealed partial class AccountStore
{
    internal (NewEdenQuestProgressSnapshot? State, string? Error) ReadNewEdenQuestProgress(
        Guid account, Guid characterId)
    {
        lock (gate)
        {
            var data = Read();
            if (!data.Characters.Any(x => x.Account == account && x.Character.Id == characterId))
                return (null, "character-not-found");
            return (new NewEdenQuestProgressSnapshot(
                data.NewEdenQuestProgress.GetValueOrDefault(characterId)), null);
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
                return (new NewEdenQuestProgressSnapshot(current), null);
            if (!CanAdvanceQuestProgress(current, progress))
                return (null, "progress-conflict");

            data.NewEdenQuestProgress[characterId] = progress;
            Write(data);
            return (new NewEdenQuestProgressSnapshot(progress), null);
        }
    }

    private static bool IsValidQuestProgress(int progress)
    {
        if (progress < 0 || progress > 7 * 8 + 7)
            return false;
        int stage = progress / 8;
        int samples = progress % 8;
        return stage switch
        {
            0 or 1 or 2 or 3 => samples == 0,
            4 => samples is >= 0 and <= 6,
            5 or 6 or 7 => samples == 7,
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
