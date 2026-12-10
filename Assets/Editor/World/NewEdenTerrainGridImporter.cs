using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using EternalGalaxy.World.Topology;
using UnityEditor;
using UnityEngine;

namespace EternalGalaxy.Editor.World
{
    public static class NewEdenTerrainGridImporter
    {
        private const string SourceRelativePath =
            "docs/03_WORLD/NEW_EDEN/NEW_EDEN_TERRAIN_HYDROLOGY_GRID_1DEG_0_1.csv";
        private const string AssetPath =
            "Assets/Resources/World/NewEdenTerrainGrid_1deg_0_1.asset";

        [MenuItem("Eternal Galaxy/World/Import New Eden 1° terrain grid")]
        public static void Import()
        {
            try
            {
                ImportFromRepository();
                EditorUtility.DisplayDialog(
                    "New Eden topology import",
                    "Импортировано 64 800 ячеек сетки 1°.\n\nРесурс: " + AssetPath,
                    "OK");
            }
            catch (Exception exception)
            {
                Debug.LogError("[New Eden topology] Import failed: " + exception);
                EditorUtility.DisplayDialog(
                    "New Eden topology import",
                    "Импорт не выполнен. Подробности находятся в Console.",
                    "OK");
            }
        }

        internal static void ImportFromRepository()
        {
            string repositoryRoot = Directory.GetParent(Application.dataPath).FullName;
            string sourcePath = Path.Combine(repositoryRoot, SourceRelativePath);
            if (!File.Exists(sourcePath))
                throw new FileNotFoundException("Source terrain grid was not found.", sourcePath);

            string[] lines = File.ReadAllLines(sourcePath);
            if (lines.Length < 2)
                throw new InvalidDataException("Terrain grid CSV is empty.");

            string[] headers = lines[0].Split(',');
            Dictionary<string, int> columns = BuildColumnMap(headers);
            string[] required =
            {
                "longitude_deg", "latitude_deg", "surface_type", "region",
                "surface_elevation_m", "bathymetry_depth_m", "flow_direction_d8",
                "flow_accumulation_cells", "river_channel_id", "drainage_basin_id"
            };

            for (int i = 0; i < required.Length; i++)
                if (!columns.ContainsKey(required[i]))
                    throw new InvalidDataException("Missing CSV column: " + required[i]);

            NewEdenTerrainCell[] cells =
                new NewEdenTerrainCell[NewEdenTerrainGridAsset.ExpectedCellCount];
            bool[] occupied = new bool[cells.Length];
            Dictionary<string, int> riverIds = new Dictionary<string, int>();
            Dictionary<string, int> basinIds = new Dictionary<string, int>();

            int landCount = 0, waterCount = 0, lakeCount = 0, oceanCount = 0;
            int riverCellCount = 0, parsedRows = 0;

            for (int lineIndex = 1; lineIndex < lines.Length; lineIndex++)
            {
                if (string.IsNullOrWhiteSpace(lines[lineIndex]))
                    continue;

                string[] fields = lines[lineIndex].Split(',');
                if (fields.Length != headers.Length)
                    throw new InvalidDataException(
                        "Unexpected column count at CSV line " + (lineIndex + 1));

                float longitude = ParseFloat(fields[columns["longitude_deg"]], lineIndex);
                float latitude = ParseFloat(fields[columns["latitude_deg"]], lineIndex);
                int longitudeIndex = Mathf.RoundToInt(longitude + 179.5f);
                int latitudeIndex = Mathf.RoundToInt(latitude + 89.5f);

                if (longitudeIndex < 0 || longitudeIndex >= NewEdenTerrainGridAsset.LongitudeCount
                    || latitudeIndex < 0 || latitudeIndex >= NewEdenTerrainGridAsset.LatitudeCount
                    || Mathf.Abs(NewEdenTerrainGridAsset.GetLongitudeCenter(longitudeIndex) - longitude) > 0.0001f
                    || Mathf.Abs(NewEdenTerrainGridAsset.GetLatitudeCenter(latitudeIndex) - latitude) > 0.0001f)
                    throw new InvalidDataException(
                        "Coordinate is not a valid 1-degree cell centre at CSV line " + (lineIndex + 1));

                int cellIndex = latitudeIndex * NewEdenTerrainGridAsset.LongitudeCount
                    + longitudeIndex;
                if (occupied[cellIndex])
                    throw new InvalidDataException("Duplicate grid cell at CSV line " + (lineIndex + 1));
                occupied[cellIndex] = true;

                NewEdenTerrainCell cell = new NewEdenTerrainCell();
                cell.surfaceType = ParseSurfaceType(fields[columns["surface_type"]], lineIndex);
                cell.region = ParseRegion(fields[columns["region"]], lineIndex);
                cell.surfaceElevationMeters = ParseFloat(fields[columns["surface_elevation_m"]], lineIndex);
                cell.bathymetryDepthMeters = ParseOptionalFloat(
                    fields[columns["bathymetry_depth_m"]], lineIndex);
                cell.flowDirection = ParseFlowDirection(fields[columns["flow_direction_d8"]], lineIndex);
                cell.flowAccumulationCells = ParseOptionalInt(
                    fields[columns["flow_accumulation_cells"]], lineIndex);
                cell.riverChannelIndex = GetOptionalIndex(
                    fields[columns["river_channel_id"]], riverIds, lineIndex);
                cell.drainageBasinIndex = GetOptionalIndex(
                    fields[columns["drainage_basin_id"]], basinIds, lineIndex);

                if (cell.surfaceType == NewEdenSurfaceType.Land)
                {
                    landCount++;
                    if (cell.flowDirection == NewEdenFlowDirection.None
                        || cell.drainageBasinIndex < 0)
                        throw new InvalidDataException(
                            "Land cell has no D8 direction or drainage basin at CSV line " + (lineIndex + 1));
                }
                else if (cell.surfaceType == NewEdenSurfaceType.Water) waterCount++;
                else if (cell.surfaceType == NewEdenSurfaceType.Lake) lakeCount++;
                else oceanCount++;

                if (cell.riverChannelIndex >= 0)
                    riverCellCount++;

                cells[cellIndex] = cell;
                parsedRows++;
            }

            if (parsedRows != NewEdenTerrainGridAsset.ExpectedCellCount)
                throw new InvalidDataException(
                    "Expected 64800 grid cells, parsed " + parsedRows + ".");

            for (int i = 0; i < occupied.Length; i++)
                if (!occupied[i])
                    throw new InvalidDataException("Grid contains a missing cell at index " + i + ".");

            if (landCount != 11801 || waterCount != 1162
                || lakeCount != 20 || oceanCount != 51817 || riverCellCount != 248)
                throw new InvalidDataException(
                    "Grid counts differ from source baseline. land=" + landCount
                    + ", water=" + waterCount + ", lakes=" + lakeCount
                    + ", ocean=" + oceanCount + ", riverCells=" + riverCellCount);

            string directory = Path.GetDirectoryName(AssetPath);
            if (!AssetDatabase.IsValidFolder(directory))
                CreateAssetFolders(directory);

            NewEdenTerrainGridAsset asset =
                AssetDatabase.LoadAssetAtPath<NewEdenTerrainGridAsset>(AssetPath);
            if (asset == null)
            {
                if (AssetDatabase.LoadMainAssetAtPath(AssetPath) != null || File.Exists(AssetPath))
                    throw new InvalidDataException("An incompatible asset already exists at " + AssetPath);
                asset = ScriptableObject.CreateInstance<NewEdenTerrainGridAsset>();
            }

            asset.sourceVersion = "1deg_0_1";
            asset.sourcePath = SourceRelativePath;
            asset.cellSizeDegrees = 1f;
            asset.cells = cells;
            asset.riverChannelNames = ToArray(riverIds);
            asset.drainageBasinNames = ToArray(basinIds);
            asset.landCellCount = landCount;
            asset.waterCellCount = waterCount;
            asset.lakeCellCount = lakeCount;
            asset.oceanCellCount = oceanCount;
            asset.riverChannelCellCount = riverCellCount;

            if (!AssetDatabase.Contains(asset))
                AssetDatabase.CreateAsset(asset, AssetPath);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                "[New Eden topology] Imported " + parsedRows + " cells. "
                + "Land=" + landCount + ", inland water=" + waterCount
                + ", lakes=" + lakeCount + ", ocean=" + oceanCount
                + ", river-channel cells=" + riverCellCount
                + ". This is macro-scale 1-degree data, not local terrain.");

        }

        private static Dictionary<string, int> BuildColumnMap(string[] headers)
        {
            Dictionary<string, int> map = new Dictionary<string, int>();
            for (int i = 0; i < headers.Length; i++)
            {
                string header = headers[i].Trim();
                if (!map.TryAdd(header, i))
                    throw new InvalidDataException("Duplicate CSV column: " + header);
            }
            return map;
        }

        private static float ParseFloat(string value, int lineIndex)
        {
            float parsed;
            if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed)
                || float.IsNaN(parsed) || float.IsInfinity(parsed))
                throw new InvalidDataException(
                    "Invalid numeric value at CSV line " + (lineIndex + 1) + ": " + value);
            return parsed;
        }

        private static float ParseOptionalFloat(string value, int lineIndex)
        {
            if (string.IsNullOrWhiteSpace(value))
                return 0f;
            return ParseFloat(value, lineIndex);
        }

        private static int ParseOptionalInt(string value, int lineIndex)
        {
            if (string.IsNullOrWhiteSpace(value))
                return 0;
            int parsed;
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)
                || parsed < 0)
                throw new InvalidDataException(
                    "Invalid integer at CSV line " + (lineIndex + 1) + ": " + value);
            return parsed;
        }

        private static NewEdenSurfaceType ParseSurfaceType(string value, int lineIndex)
        {
            switch (value)
            {
                case "ocean": return NewEdenSurfaceType.Ocean;
                case "water": return NewEdenSurfaceType.Water;
                case "land": return NewEdenSurfaceType.Land;
                case "lake": return NewEdenSurfaceType.Lake;
                default: throw new InvalidDataException("Unknown surface type at line " + (lineIndex + 1));
            }
        }

        private static NewEdenRegion ParseRegion(string value, int lineIndex)
        {
            switch (value)
            {
                case "OCEAN": return NewEdenRegion.Ocean;
                case "SOUTHERN_SEA": return NewEdenRegion.SouthernSea;
                case "AURIS": return NewEdenRegion.Auris;
                case "TARGON": return NewEdenRegion.Targon;
                case "VERES": return NewEdenRegion.Veres;
                case "EDEN": return NewEdenRegion.Eden;
                case "INNER_SEA": return NewEdenRegion.InnerSea;
                case "LAKE": return NewEdenRegion.Lake;
                case "ISLAND": return NewEdenRegion.Island;
                default: throw new InvalidDataException("Unknown region at line " + (lineIndex + 1));
            }
        }

        private static NewEdenFlowDirection ParseFlowDirection(string value, int lineIndex)
        {
            if (string.IsNullOrWhiteSpace(value))
                return NewEdenFlowDirection.None;
            switch (value)
            {
                case "N": return NewEdenFlowDirection.North;
                case "NE": return NewEdenFlowDirection.NorthEast;
                case "E": return NewEdenFlowDirection.East;
                case "SE": return NewEdenFlowDirection.SouthEast;
                case "S": return NewEdenFlowDirection.South;
                case "SW": return NewEdenFlowDirection.SouthWest;
                case "W": return NewEdenFlowDirection.West;
                case "NW": return NewEdenFlowDirection.NorthWest;
                default: throw new InvalidDataException("Unknown D8 direction at line " + (lineIndex + 1));
            }
        }

        private static int GetOptionalIndex(
            string value,
            Dictionary<string, int> lookup,
            int lineIndex)
        {
            if (string.IsNullOrWhiteSpace(value))
                return -1;
            int existing;
            if (lookup.TryGetValue(value, out existing))
                return existing;
            if (lookup.Count >= 255)
                throw new InvalidDataException("Too many lookup values at line " + (lineIndex + 1));
            int next = lookup.Count;
            lookup.Add(value, next);
            return next;
        }

        private static string[] ToArray(Dictionary<string, int> lookup)
        {
            string[] result = new string[lookup.Count];
            foreach (KeyValuePair<string, int> pair in lookup)
                result[pair.Value] = pair.Key;
            return result;
        }

        private static void CreateAssetFolders(string targetDirectory)
        {
            string[] parts = targetDirectory.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
