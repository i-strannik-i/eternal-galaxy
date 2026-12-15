using System;
using EternalGalaxy.World.Topology;
using UnityEngine;

namespace EternalGalaxy.World.Orbital
{
    internal sealed class NewEdenOrbitalDemOptics : IDisposable
    {
        private const float ElevationRangeMetres = 4000f;
        private const float DepthRangeMetres = 6000f;
        private readonly Texture2D texture;
        private readonly Texture2D climate;
        private readonly Vector4 southPole;
        private readonly Vector4 northPole;

        public NewEdenOrbitalDemOptics(NewEdenTerrainGridAsset grid)
        {
            const int width = NewEdenTerrainGridAsset.LongitudeCount;
            const int height = NewEdenTerrainGridAsset.LatitudeCount;
            var samples = new Color[width * height];
            var climates = new Color[width * height];
            for (int i = 0; i < samples.Length; i++)
            {
                NewEdenTerrainCell cell = grid.cells[i];
                bool land = cell.surfaceType == NewEdenSurfaceType.Land;
                float elevation = land ? Mathf.Clamp01(cell.surfaceElevationMeters / ElevationRangeMetres) : 0f;
                float depth = land ? 0f : Mathf.Clamp01(cell.bathymetryDepthMeters / DepthRangeMetres);
                float inlandWater = cell.surfaceType == NewEdenSurfaceType.Lake ? 1f
                    : cell.surfaceType == NewEdenSurfaceType.Water ? 0.5f : 0f;
                samples[i] = new Color(land ? 1f : 0f, elevation, depth, inlandWater);
                float latitude = NewEdenTerrainGridAsset.GetLatitudeCenter(i / width);
                float longitude = NewEdenTerrainGridAsset.GetLongitudeCenter(i % width);
                climates[i] = ClimateFor(cell, latitude, longitude);
            }

            var format = SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf)
                ? TextureFormat.RGBAHalf : TextureFormat.RGBA32;
            texture = new Texture2D(width, height, format, false, true)
            {
                name = "New Eden 1-degree DEM optical field",
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            texture.SetPixels(samples);
            texture.Apply(false, true);

            climate = new Texture2D(width, height, TextureFormat.RGBA32, false, true)
            {
                name = "New Eden regional climate, elevation and water",
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            climate.SetPixels(climates);
            climate.Apply(false, true);

            // There is no sample at either pole. Use the same polar-belt average
            // from every longitude when shading the exact pole.
            southPole = MeanRow(0);
            northPole = MeanRow(height - 1);

            Vector4 MeanRow(int row)
            {
                Vector4 sum = Vector4.zero;
                for (int x = 0; x < width; x++)
                    sum += (Vector4)samples[row * width + x];
                return sum / width;
            }
        }

        internal static Color ClimateFor(NewEdenTerrainCell cell, float latitude, float longitude)
        {
            float temperature = 1f - 0.68f * Mathf.Pow(Mathf.Abs(latitude) / 90f, 1.15f)
                - Mathf.Max(0, cell.surfaceElevationMeters) / 6500f;
            float moisture = cell.region switch
            {
                NewEdenRegion.Veres => 0.78f,
                NewEdenRegion.Eden => 0.61f,
                NewEdenRegion.Targon => 0.39f,
                NewEdenRegion.Auris => 0.36f,
                _ => 0.65f
            };
            if (cell.region == NewEdenRegion.Veres)
                temperature += 0.12f;
            Vector3 direction = NewEdenOrbitalVisualSlice.Direction(longitude, latitude);
            float variation = Mathf.PerlinNoise(direction.x * 7f + direction.y * 3f + 12f, direction.z * 7f + 8f) - 0.5f;
            float drainage = cell.riverChannelIndex >= 0
                ? 0.14f + 0.09f * Mathf.Clamp01(Mathf.Log10(Mathf.Max(1f, cell.flowAccumulationCells)) / 3f)
                : 0f;
            return new Color(Mathf.Clamp01(temperature), Mathf.Clamp01(moisture + variation * 0.34f + drainage),
                drainage > 0f ? 1f : 0f, 1f);
        }

        public void Apply(Material material, float reliefContrast)
        {
            material.SetTexture("_DemOptics", texture);
            material.SetTexture("_Climate", climate);
            material.SetVector("_DemSouthPole", southPole);
            material.SetVector("_DemNorthPole", northPole);
            material.SetFloat("_ReliefContrast", reliefContrast);
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(texture);
            UnityEngine.Object.Destroy(climate);
        }
    }
}
