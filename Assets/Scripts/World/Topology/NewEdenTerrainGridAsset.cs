using UnityEngine;

namespace EternalGalaxy.World.Topology
{
    public enum NewEdenSurfaceType
    {
        Ocean = 0, Water = 1, Land = 2, Lake = 3
    }

    public enum NewEdenRegion
    {
        Ocean = 0, SouthernSea = 1, Auris = 2, Targon = 3, Veres = 4,
        Eden = 5, InnerSea = 6, Lake = 7, Island = 8
    }

    public enum NewEdenFlowDirection
    {
        None = 0, North = 1, NorthEast = 2, East = 3, SouthEast = 4,
        South = 5, SouthWest = 6, West = 7, NorthWest = 8
    }

    [System.Serializable]
    public struct NewEdenTerrainCell
    {
        public float surfaceElevationMeters;
        public float bathymetryDepthMeters;
        public int flowAccumulationCells;
        public NewEdenSurfaceType surfaceType;
        public NewEdenRegion region;
        public NewEdenFlowDirection flowDirection;
        // -1 means no channel/basin value is assigned.
        public int riverChannelIndex;
        public int drainageBasinIndex;
    }

    [CreateAssetMenu(
        fileName = "NewEdenTerrainGrid_1deg_0_1",
        menuName = "Eternal Galaxy/World/New Eden Terrain Grid")]
    public sealed class NewEdenTerrainGridAsset : ScriptableObject
    {
        public const int LongitudeCount = 360;
        public const int LatitudeCount = 180;
        public const int ExpectedCellCount = LongitudeCount * LatitudeCount;

        public string sourceVersion = "1deg_0_1";
        public string sourcePath;
        public float cellSizeDegrees = 1f;
        public NewEdenTerrainCell[] cells;
        public string[] riverChannelNames;
        public string[] drainageBasinNames;
        public int landCellCount;
        public int waterCellCount;
        public int lakeCellCount;
        public int oceanCellCount;
        public int riverChannelCellCount;

        public bool IsValid
        {
            get
            {
                return cells != null
                    && cells.Length == ExpectedCellCount
                    && cellSizeDegrees > 0f;
            }
        }

        public NewEdenTerrainCell GetCell(int longitudeIndex, int latitudeIndex)
        {
            if (!IsValid)
                throw new System.InvalidOperationException("New Eden terrain grid asset is not valid.");
            if (longitudeIndex < 0 || longitudeIndex >= LongitudeCount)
                throw new System.ArgumentOutOfRangeException(nameof(longitudeIndex));
            if (latitudeIndex < 0 || latitudeIndex >= LatitudeCount)
                throw new System.ArgumentOutOfRangeException(nameof(latitudeIndex));

            return cells[latitudeIndex * LongitudeCount + longitudeIndex];
        }

        public static float GetLongitudeCenter(int longitudeIndex)
        {
            return -179.5f + longitudeIndex;
        }

        public static float GetLatitudeCenter(int latitudeIndex)
        {
            return -89.5f + latitudeIndex;
        }
    }
}
