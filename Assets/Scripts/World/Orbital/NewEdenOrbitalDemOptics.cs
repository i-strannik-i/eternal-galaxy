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
        private readonly Vector4 southPole;
        private readonly Vector4 northPole;

        public NewEdenOrbitalDemOptics(NewEdenTerrainGridAsset grid)
        {
            const int width = NewEdenTerrainGridAsset.LongitudeCount;
            const int height = NewEdenTerrainGridAsset.LatitudeCount;
            var samples = new Color[width * height];
            for (int i = 0; i < samples.Length; i++)
            {
                NewEdenTerrainCell cell = grid.cells[i];
                bool land = cell.surfaceType == NewEdenSurfaceType.Land;
                float elevation = land ? Mathf.Clamp01(cell.surfaceElevationMeters / ElevationRangeMetres) : 0f;
                float depth = land ? 0f : Mathf.Clamp01(cell.bathymetryDepthMeters / DepthRangeMetres);
                float inlandWater = cell.surfaceType == NewEdenSurfaceType.Lake ? 1f
                    : cell.surfaceType == NewEdenSurfaceType.Water ? 0.5f : 0f;
                samples[i] = new Color(land ? 1f : 0f, elevation, depth, inlandWater);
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

        public void Apply(Material material, float reliefContrast)
        {
            material.SetTexture("_DemOptics", texture);
            material.SetVector("_DemSouthPole", southPole);
            material.SetVector("_DemNorthPole", northPole);
            material.SetFloat("_ReliefContrast", reliefContrast);
        }

        public void Dispose() => UnityEngine.Object.Destroy(texture);
    }
}
