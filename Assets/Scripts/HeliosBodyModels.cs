using System;
using EternalGalaxy.World.Orbital;
using UnityEngine;
using Random = System.Random;

namespace EternalGalaxy
{
    internal static class HeliosBodyModels
    {
        internal static (Color baseColor, Color highlights, float style) Surface(string id) => id switch
        {
            "Planet_1" => (new Color(.23f,.16f,.12f), new Color(.69f,.38f,.23f), 0),
            "Planet_2" => (new Color(.09f,.27f,.26f), new Color(.42f,.52f,.28f), 4),
            "Planet_3" => (new Color(.20f,.34f,.45f), new Color(.78f,.87f,.88f), 1),
            "Planet_4" => (new Color(.25f,.095f,.071f), new Color(.64f,.30f,.22f), 0),
            "Planet_5" => (new Color(.31f,.23f,.18f), new Color(.77f,.65f,.43f), 0),
            "Planet_6" => (new Color(.32f,.22f,.19f), new Color(.76f,.79f,.75f), 2),
            "Moon_2_1" => (new Color(.22f,.23f,.24f), new Color(.56f,.55f,.52f), 3),
            "Belt_4_NOTABLE" => (new Color(.24f,.27f,.31f), new Color(.67f,.72f,.73f), 1),
            _ => (new Color(.18f,.15f,.14f), new Color(.50f,.43f,.34f), 3)
        };

        internal static Mesh Create(string id, int seed, bool rock, bool gas, bool star, bool lowDetail = false)
        {
            int rings = lowDetail ? 8 : rock ? 28 : 64;
            int columns = lowDetail ? 14 : rock ? 48 : 128;
            var mesh = NewEdenOrbitalShells.CreateSphere(columns, rings);
            mesh.name = id + " surface";
            var vertices = mesh.vertices;
            var rng = new Random(seed);
            float strength = star || gas ? 0 : rock ? 0.29f : id == "Moon_2_1" ? 0.032f : 0.016f;
            int count = star || gas ? 0 : rock ? 9 : 19;
            var craters = new (Vector3 Center, float Radius)[count];
            for (int i = 0; i < count; i++)
            {
                float z = (float)rng.NextDouble()*2f-1f;
                float angle = (float)rng.NextDouble()*Mathf.PI*2;
                float radial = Mathf.Sqrt(1-z*z);
                float radius = Mathf.Lerp(.07f,.26f,(float)rng.NextDouble());
                craters[i] = (new Vector3(radial*Mathf.Cos(angle), z, radial*Mathf.Sin(angle)), radius);
            }

            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 n = vertices[i];
                float noise = Mathf.PerlinNoise(n.x*3.7f + seed*.17f, n.y*3.7f+n.z*2.9f+10f) - .5f;
                float second = Mathf.PerlinNoise(n.z*8.5f+n.y*2.5f+14f,n.x*8.2f+seed*.23f) - .5f;
                float height = strength * (noise + second*.31f);
                foreach (var crater in craters)
                {
                    float radial = (n-crater.Center).magnitude / crater.Radius;
                    if (radial > 1.16f)
                        continue;
                    float bowl = 1f - Mathf.SmoothStep(0f,1f,Mathf.Clamp01(radial));
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(radial - .93f) * 5.5f);
                    height += strength*crater.Radius*(rim*.29f - bowl*.75f);
                }
                Vector3 form = new Vector3(n.x, n.y*(gas ? .91f : rock ? .73f : .997f), n.z*(rock ? .86f : 1f));
                vertices[i] = form*(1f+height)*.5f;
            }
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
