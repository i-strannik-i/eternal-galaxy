using System;
using EternalGalaxy.World.Topology;
using UnityEngine;

namespace EternalGalaxy.World.Orbital
{
    internal sealed class NewEdenOrbitalCoastlines : IDisposable
    {
        private readonly Texture2D partition;
        private readonly Texture2D relocation;

        public NewEdenOrbitalCoastlines(TextAsset partitionSource, TextAsset relocationSource)
        {
            partition = CreateMask(partitionSource, "candidate_not_approved",
                "NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_7.geojson");
            relocation = CreateMask(relocationSource, "candidate_relocation_not_approved",
                "NEW_EDEN_TOPOLOGY_MASK_0_5DEG_0_1.json");
        }

        public void Apply(Material material, int mode)
        {
            Texture2D mask = mode == 1 ? partition : mode == 2 ? relocation : null;
            material.SetTexture("_ShoreMask", mask);
            material.SetColor("_ShoreTint", mask == null ? Color.clear
                : mode == 1 ? new Color(1f, 0.71f, 0.24f, 0.85f) : new Color(0.35f, 0.94f, 1f, 0.85f));
        }

        private static Texture2D CreateMask(TextAsset json, string expectedStatus, string expectedSource)
        {
            NewEdenTopologyMaskData mask = json == null ? null : JsonUtility.FromJson<NewEdenTopologyMaskData>(json.text);
            if (mask == null || !mask.IsValid || mask.status != expectedStatus || mask.source != expectedSource)
            {
                Debug.LogError("[New Eden orbital] Candidate mask missing or mismatched: " + expectedStatus);
                return null;
            }

            var texture = new Texture2D(mask.width, mask.height, TextureFormat.RGBA32, false, true)
            {
                name = json.name,
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[mask.width * mask.height];
            for (int y = 0; y < mask.height; y++)
                for (int x = 0; x < mask.width; x++)
                {
                    byte value = mask.rows[y][x] == 'L' ? (byte)255 : (byte)0;
                    pixels[y * mask.width + x] = new Color32(value, value, value, 255);
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(partition);
            UnityEngine.Object.Destroy(relocation);
        }
    }
}
