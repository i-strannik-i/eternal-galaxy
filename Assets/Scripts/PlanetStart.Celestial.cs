using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private Texture2D galacticMap;
        private Texture2D selenaMap;
        private Texture2D granMap;
        private Material orbitSky;
        private Skybox flightSkybox;
        private static readonly Quaternion GalacticTilt = Quaternion.Euler(49f, 172f, -23f);
        private const float HeliosRadius = 56f;

        private void PrepareCelestialSky()
        {
            galacticMap = Resources.Load<Texture2D>("Colony/GalacticSky");
            selenaMap = Resources.Load<Texture2D>("Colony/SelenaSurface");
            granMap = Resources.Load<Texture2D>("Colony/GranSurface");
            sky.SetTexture("_GalacticMap", galacticMap);
            sky.SetTexture("_SelenaMap", selenaMap);
            sky.SetTexture("_GranMap", granMap);
        }

        private void SetSurfaceCelestialSky(double cycle, float day, float cloud, float fog)
        {
            Quaternion skyRotation = GalacticTilt * Quaternion.AngleAxis(day * 360f, new Vector3(0f, 0.71f, 0.71f));
            sky.SetVector("_GalacticRotation", RotationVector(skyRotation));
            float moonPhase = Fraction(cycle / 19.0);
            float giantPhase = Fraction(cycle / 113.0);
            Vector3 moon = CelestialTrack(day - moonPhase, -21f, 33f);
            Vector3 giant = CelestialTrack(day - giantPhase + 0.051f, 53f, 28f);
            sky.SetVector("_Selena", AngularDisk(moon, 0.033f));
            sky.SetVector("_Gran", AngularDisk(giant, 0.015f));
            float visibility = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.13f, 0.96f, cloud));
            sky.SetFloat("_SkyExtinction", Mathf.Clamp01(visibility * 0.79f + Mathf.Max(0f, fog - 0.013f) * 17f));
        }

        private static float Fraction(double value) => (float)(value - System.Math.Floor(value));

        private static Vector3 CelestialTrack(float phase, float bearing, float maxElevation)
        {
            float angle = 2f * Mathf.PI * phase;
            float elevation = maxElevation * Mathf.Deg2Rad;
            Vector3 position = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle) * Mathf.Sin(elevation),
                Mathf.Cos(angle) * Mathf.Cos(elevation));
            return Quaternion.Euler(0, bearing, 0) * position;
        }

        private static Vector4 AngularDisk(Vector3 position, float radius) =>
            new Vector4(position.x, position.y, position.z, radius);

        private static Vector4 RotationVector(Quaternion rotation) =>
            new Vector4(rotation.x, rotation.y, rotation.z, rotation.w);

        private void ShowOrbitSky()
        {
            if (orbitSky == null)
            {
                orbitSky = new Material(Resources.Load<Shader>("Colony/OrbitSky"));
                orbitSky.SetTexture("_GalacticMap", galacticMap);
                orbitSky.SetVector("_GalacticRotation", RotationVector(GalacticTilt));
                flightSkybox = view.gameObject.AddComponent<Skybox>();
                flightSkybox.material = orbitSky;
            }
            if (!ArrivalServer.SignedIn && ArrivalServer.OfflineHelios()?.system is { } snapshot)
                BuildOfflineFlightSky(snapshot);
            else
            {
                orbitSky.SetFloat("_UseSkyStars", 0f);
                Vector3 star = orbit.TransformPoint(OrbitalDestinations[0].Position);
                orbitSky.SetVector("_HeliosPosition", new Vector4(star.x, star.y, star.z, HeliosRadius));
            }
            flightSkybox.enabled = true;
            view.clearFlags = CameraClearFlags.Skybox;
        }

        private void HideOrbitSky()
        {
            if (flightSkybox != null)
                flightSkybox.enabled = false;
        }
    }
}
