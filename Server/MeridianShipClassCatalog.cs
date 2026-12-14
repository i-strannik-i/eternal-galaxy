namespace EternalGalaxy.Server;

internal readonly record struct MeridianShipDimensions(int LengthM, int WidthM, int HeightM);

internal readonly record struct MeridianShipAperture(int WidthM, int HeightM);

internal sealed record MeridianShipClassProfile(
    string ClassId,
    string DisplayName,
    MeridianShipDimensions HullEnvelope,
    MeridianShipAperture EntranceApertureClear,
    MeridianShipDimensions BerthClear,
    MeridianShipDimensions ManeuveringReserve,
    string StationZone);

// Runtime mirror of docs/02_GAMEPLAY/SHIP_CLASS_DIMENSIONS_0_1.json.
// The JSON specification remains the documentation/interchange catalog; these immutable
// profiles are the server's authoritative class lookup used by docking validation.
internal static class MeridianShipClassCatalog
{
    private static readonly MeridianShipClassProfile[] Profiles = BuildProfiles();
    private static readonly IReadOnlyList<MeridianShipClassProfile> ReadOnlyProfiles =
        Array.AsReadOnly(Profiles);
    private static readonly IReadOnlyDictionary<string, MeridianShipClassProfile> ById =
        Profiles.ToDictionary(x => x.ClassId, StringComparer.Ordinal);

    internal static IReadOnlyList<MeridianShipClassProfile> All => ReadOnlyProfiles;
    internal static IEnumerable<string> ClassIds => Profiles.Select(x => x.ClassId);

    internal static bool TryGet(string? classId, out MeridianShipClassProfile profile)
    {
        if (!string.IsNullOrWhiteSpace(classId)
            && ById.TryGetValue(classId.Trim().ToUpperInvariant(), out MeridianShipClassProfile? found))
        {
            profile = found;
            return true;
        }

        profile = null!;
        return false;
    }

    internal static MeridianShipClassProfile GetRequired(string classId) =>
        TryGet(classId, out MeridianShipClassProfile profile)
            ? profile
            : throw new KeyNotFoundException($"Unknown Meridian ship class: {classId}");

    private static MeridianShipClassProfile[] BuildProfiles()
    {
        (string Id, string Name, int Length, int Width, int Height, string Zone)[] definitions =
        [
            ("SHUTTLE", "Шаттл", 18, 12, 6, "SMALL_MEDIUM"),
            ("FIGHTER", "Истребитель", 24, 18, 7, "SMALL_MEDIUM"),
            ("INTERCEPTOR", "Перехватчик", 28, 20, 8, "SMALL_MEDIUM"),
            ("CORVETTE", "Корвет", 65, 32, 16, "SMALL_MEDIUM"),
            ("FRIGATE", "Фрегат", 150, 70, 35, "SMALL_MEDIUM"),
            ("DESTROYER", "Эсминец", 240, 100, 48, "SMALL_MEDIUM"),
            ("CRUISER", "Крейсер", 380, 150, 72, "LARGE"),
            ("HEAVY_CRUISER", "Тяжёлый крейсер", 520, 200, 95, "LARGE"),
            ("BATTLESHIP", "Линкор", 700, 260, 125, "LARGE"),
            ("TRANSPORTER", "Транспортник", 180, 90, 45, "CARGO_INDUSTRIAL"),
            ("MINER", "Шахтёр", 110, 55, 28, "CARGO_INDUSTRIAL"),
            ("EXPLORER", "Исследовательский", 100, 45, 25, "SMALL_MEDIUM"),
            ("SCIENCE", "Научный", 140, 65, 32, "SMALL_MEDIUM"),
            ("ENGINEERING", "Инженерный", 170, 80, 42, "SMALL_MEDIUM"),
            ("INDUSTRIAL", "Промышленный", 360, 180, 90, "CARGO_INDUSTRIAL"),
            ("KBT", "Корабль большого тоннажа", 850, 340, 180, "HEAVY"),
            ("CARRIER", "Авианосец", 1050, 420, 230, "HEAVY"),
            ("DREADNOUGHT", "Дредноут / флагман", 1350, 500, 270, "HEAVY")
        ];

        return definitions.Select(definition =>
        {
            var hull = new MeridianShipDimensions(
                definition.Length, definition.Width, definition.Height);
            var entrance = new MeridianShipAperture(
                RoundUpToFive(definition.Width * 1.5),
                RoundUpToFive(definition.Height * 1.5));
            var berth = new MeridianShipDimensions(
                RoundUpToFive(definition.Length * 1.25),
                RoundUpToFive(definition.Width * 1.5),
                RoundUpToFive(definition.Height * 1.5));
            var maneuvering = new MeridianShipDimensions(
                checked(definition.Length * 2),
                checked(definition.Width * 2),
                checked(definition.Height * 2));

            return new MeridianShipClassProfile(
                definition.Id, definition.Name, hull, entrance, berth, maneuvering, definition.Zone);
        }).ToArray();
    }

    private static int RoundUpToFive(double value) =>
        checked((int)(Math.Ceiling(value / 5d) * 5d));
}
