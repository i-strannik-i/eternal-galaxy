using System;
using System.Collections.Generic;

namespace EternalGalaxy
{
    internal static class KernNetwork
    {
        internal const string Valley = "NE-CITY-001";
        internal const string Meridian = "MERIDIAN_APPROACH";
        internal const string Selena = "SELENA_FREIGHT_ORBIT";
        internal const int CrateVolumeM3 = 12;
        internal const int GeneralHoldM3 = 100;
        internal const int OtherResidents = 60;
        internal const float SurfaceExitX = 4f;
        internal const float SurfaceBoardRange = 1.4f;

        internal static (float X, float Z) StepSurface(float x, float z, float requestedX, float requestedZ, float seconds)
        {
            float dx = Math.Clamp(requestedX, 3.1f, 4.7f) - x;
            float dz = Math.Clamp(requestedZ, -4.7f, 4.7f) - z;
            float length = MathF.Sqrt(dx * dx + dz * dz);
            float step = length <= .001f ? 0f : Math.Min(1f, 4f * Math.Clamp(seconds, 0f, .35f) / length);
            return (x + dx * step, z + dz * step);
        }

        private static readonly int[] CityPopulation = {100, 120, 90, 85, 100, 110, 90, 95};
        private static readonly int[] SettlementPopulation = {25, 30, 40, 35, 20};

        internal static int Residents(string id)
        {
            if (id == null || !int.TryParse(id.Substring(Math.Max(0, id.Length - 3)), out int number))
                return 0;
            int[] population = id.StartsWith("NE-CITY-", StringComparison.Ordinal) ? CityPopulation
                : id.StartsWith("NE-SET-", StringComparison.Ordinal) ? SettlementPopulation : Array.Empty<int>();
            return number >= 1 && number <= population.Length ? population[number - 1] : 0;
        }

        // Game-time pilot routes use actual settlement IDs. Local airports feed the starting spaceport.
        private static readonly (string A, string B, int Seconds)[] Routes =
        {
            (Valley, "NE-CITY-002", 18), (Valley, "NE-SET-001", 12), (Valley, "NE-SET-002", 13),
            ("NE-SET-001", "NE-SET-005", 9),
            ("NE-CITY-002", "NE-SET-003", 11), ("NE-CITY-002", "NE-SET-004", 9),
            ("NE-CITY-002", "NE-CITY-003", 26), ("NE-CITY-003", "NE-CITY-004", 16),
            ("NE-CITY-002", "NE-CITY-005", 23), ("NE-CITY-005", "NE-CITY-006", 16),
            ("NE-CITY-002", "NE-CITY-007", 24), ("NE-CITY-007", "NE-CITY-008", 13),
            (Valley, Meridian, 22), (Meridian, Selena, 19)
        };

        internal static int LegSeconds(string from, string to)
        {
            foreach (var route in Routes)
                if ((route.A == from && route.B == to) || (route.B == from && route.A == to))
                    return route.Seconds;
            return 0;
        }

        internal static string[] Plan(string origin, string destination)
        {
            if (origin == destination || string.IsNullOrEmpty(origin) || string.IsNullOrEmpty(destination))
                return Array.Empty<string>();
            var reached = new HashSet<string>(StringComparer.Ordinal) { origin };
            var queue = new Queue<string[]>();
            queue.Enqueue(new[] { origin });
            while (queue.Count != 0)
            {
                string[] path = queue.Dequeue();
                string terminal = path[path.Length - 1];
                foreach (var route in Routes)
                {
                    var next = route.A == terminal ? route.B : route.B == terminal ? route.A : null;
                    if (next == null || !reached.Add(next))
                        continue;
                    var extension = new string[path.Length + 1];
                    Array.Copy(path, extension, path.Length);
                    extension[path.Length] = next;
                    if (next == destination)
                        return extension;
                    queue.Enqueue(extension);
                }
            }
            return Array.Empty<string>();
        }

        internal static bool IsOrbital(string id) => id == Meridian || id == Selena;
    }
}
