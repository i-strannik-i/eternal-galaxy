using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const float OfflineSkyDepth = 925f;
        private Transform offlineSkyBodies;
        private Vector3? offlineSunlight;
        private Vector3 offlineEdenOffset;
        private readonly List<(Transform Model, Vector3 Offset, float RadiusAu)> offlineSkyCatalog = new();

        private void BuildOfflineFlightSky(ArrivalServer.HeliosSnapshot snapshot)
        {
            var meridian = snapshot.stations.First(body => body.id == "MERIDIAN");
            var earth = snapshot.massiveBodies.First(body => body.id == "Planet_2");
            var stars = HeliosStarlight.Ids.Select(id => snapshot.massiveBodies.First(body => body.id == id)).ToArray();
            Vector3 earthOffset = HeliosSurvey.FromOrigin(earth, meridian, 0, 1f);
            // Rotate the whole ephemeris together to set the training camera's initial heading.
            var orientation = Quaternion.FromToRotation(earthOffset.normalized,
                new Vector3(.42f, -.24f, 1f).normalized);
            offlineEdenOffset = orientation * earthOffset;
            offlineSkyCatalog.Clear();
            offlineSkyBodies = Building(orbit, "Небесный фон · эфемерида J0.0", Vector3.zero);
            var light = new HeliosStarlight();
            float maximumFlux = 0f;
            for (int i = 0; i < HeliosStarlight.Ids.Length; ++i)
            {
                var star = stars[i];
                Vector3 offset = orientation * HeliosSurvey.FromOrigin(star, meridian, 0, 1f);
                float flux = HeliosStarlight.Flux(i, offset);
                if (flux > maximumFlux)
                {
                    offlineSunlight = offset.normalized;
                    maximumFlux = flux;
                }
            }

            for (int i = 0; i < HeliosStarlight.Ids.Length; ++i)
            {
                var star = stars[i];
                Vector3 offset = orientation * HeliosSurvey.FromOrigin(star, meridian, 0, 1f);
                float relativeFlux = HeliosStarlight.Flux(i, offset) / maximumFlux;
                light.SetSkyStar(i, offset, (float)(star.radiusKm / HeliosSurvey.KmPerAu), Mathf.Sqrt(relativeFlux));
            }
            orbitSky.SetFloat("_UseSkyStars", 1f);
            light.ApplySky(orbitSky);

            foreach (var body in snapshot.massiveBodies)
            {
                if (body.id.StartsWith("Star_", System.StringComparison.Ordinal) ||
                    (MeridianFreightActive && body.id == earth.id))
                    continue;

                Vector3 offset = orientation * HeliosSurvey.FromOrigin(body, meridian, 0, 1f);
                var model = Building(offlineSkyBodies, body.id, Vector3.zero);
                offlineSkyCatalog.Add((model, offset, (float)(body.radiusKm / HeliosSurvey.KmPerAu)));
                var mesh = HeliosBodyModels.Create(body.id, 17, false, body.id == "Planet_6", false,
                    lowDetail: body.id != "Planet_2");
                orbitMeshes.Add(mesh);
                model.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;

                var surface = HeliosBodyModels.Surface(body.id);
                var material = new Material(Resources.Load<Shader>("Colony/HeliosTerrain")) { color = surface.baseColor };
                orbitMaterials.Add(material);
                material.SetFloat("_Style", surface.style);
                material.SetFloat("_Seed", 17f);
                material.SetColor("_Secondary", surface.highlights);
                if (body.id == "Planet_2")
                {
                    material.SetTexture("_SurfaceMap", Resources.Load<Texture2D>("Colony/EdenSurface"));
                    material.SetTexture("_CloudMap", Resources.Load<Texture2D>("Colony/EdenClouds"));
                }
                for (int i = 0; i < HeliosStarlight.Ids.Length; ++i)
                {
                    light.SetSource(i, orientation * HeliosSurvey.FromOrigin(stars[i], body, 0, 1f));
                }
                light.Apply(material);
                var renderer = model.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                if (body.id == "Planet_2" && offlineSunlight.HasValue)
                    BuildAtmosphere(model, new Color(.15f, .45f, 1f, .87f), offlineSunlight.Value, 1.038f);
            }

            UpdateOfflineSkyRange(1f);
            FollowOfflineSky();
        }

        private void UpdateOfflineSkyRange(float edenRangeFraction)
        {
            Vector3 observer = offlineEdenOffset * (1f - edenRangeFraction);
            foreach (var body in offlineSkyCatalog)
            {
                Vector3 offset = body.Offset - observer;
                // The distant render shell preserves the angular radius for the current observer.
                body.Model.localPosition = offset.normalized * OfflineSkyDepth;
                body.Model.localScale = Vector3.one * (2f * OfflineSkyDepth * body.RadiusAu / offset.magnitude);
            }
        }

        private void FollowOfflineSky()
        {
            if (offlineSkyBodies != null)
                offlineSkyBodies.position = view.transform.position;
        }
    }
}
