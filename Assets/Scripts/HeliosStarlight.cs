using UnityEngine;

namespace EternalGalaxy
{
    internal sealed class HeliosStarlight
    {
        internal static readonly string[] Ids = { "Star_A", "Star_B", "Star_C" };
        // Solar luminosities in the canonical helios_triad_v4_1 catalog.
        private static readonly float[] Luminosity = { .75f, .35f, .04f };
        private static readonly Color[] Tints =
        {
            new(1f, .96f, .83f), new(1f, .80f, .55f), new(1f, .52f, .34f)
        };
        private static readonly int UseStellarLight = Shader.PropertyToID("_UseStellarLight");
        private static readonly int StellarDirections = Shader.PropertyToID("_StellarDirections");
        private static readonly int StellarColors = Shader.PropertyToID("_StellarColors");
        private static readonly int StellarPositions = Shader.PropertyToID("_StellarPositions");
        private static readonly int UseStellarPositions = Shader.PropertyToID("_UseStellarPositions");
        private static readonly int SkyStars = Shader.PropertyToID("_SkyStars");
        private static readonly int SkyTints = Shader.PropertyToID("_SkyTints");
        private readonly Vector4[] directions = new Vector4[Ids.Length];
        private readonly Vector4[] colors = new Vector4[Ids.Length];
        private readonly Vector4[] positions = new Vector4[Ids.Length];
        private readonly Vector4[] skyStars = new Vector4[Ids.Length];
        private readonly Vector4[] skyTints = new Vector4[Ids.Length];

        internal static Color Tint(string id) => Tints[System.Array.IndexOf(Ids, id)];

        internal static float Flux(int index, Vector3 offsetAu) =>
            Luminosity[index] / Mathf.Max(offsetAu.sqrMagnitude, 1e-8f);

        internal void SetSource(int index, Vector3 offsetAu)
        {
            Vector3 direction = offsetAu.normalized;
            directions[index] = new Vector4(direction.x, direction.y, direction.z, Flux(index, offsetAu));
        }

        internal void Apply(Material material)
        {
            float total = 0;
            foreach (Vector4 source in directions)
                total += source.w;

            // Display exposure adapts to wide orbital distances and preserves each star's share.
            float exposure = 1.43f / Mathf.Max(total, 1e-8f);
            for (int i = 0; i < Ids.Length; i++)
                colors[i] = (Vector4)Tints[i] * (directions[i].w * exposure);
            material.SetFloat(UseStellarLight, 1f);
            material.SetVectorArray(StellarDirections, directions);
            material.SetVectorArray(StellarColors, colors);
        }

        internal void SetPosition(int index, Vector3 position)
        {
            positions[index] = new Vector4(position.x, position.y, position.z, Luminosity[index]);
        }

        internal void ApplyPositions(Material material)
        {
            for (int i = 0; i < Ids.Length; i++)
                colors[i] = Tints[i];
            material.SetFloat(UseStellarPositions, 1f);
            material.SetVectorArray(StellarPositions, positions);
            material.SetVectorArray(StellarColors, colors);
        }

        internal void SetSkyStar(int index, Vector3 offset, float radius, float intensity = 1f)
        {
            float distance = Mathf.Max(offset.magnitude, 0.001f);
            Vector3 direction = offset / distance;
            float angularRadius = Mathf.Min(radius / distance, 0.40f);
            skyStars[index] = new Vector4(direction.x, direction.y, direction.z, angularRadius);
            Color tint = Tints[index];
            skyTints[index] = new Vector4(tint.r, tint.g, tint.b,
                Mathf.Lerp(.64f, .92f, Mathf.InverseLerp(.04f, .75f, Luminosity[index])) * intensity);
        }

        internal void ApplySky(Material sky)
        {
            sky.SetVectorArray(SkyStars, skyStars);
            sky.SetVectorArray(SkyTints, skyTints);
        }
    }
}
