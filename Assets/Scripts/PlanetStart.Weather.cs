using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        private const double ColonyDaySeconds = 24 * 60;
        private const double WeatherPeriodSeconds = 180;
        private static readonly DateTimeOffset ColonyEpoch = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        private enum ColonyWeather { Clear, Cloudy, Fog, Rain }
        private static readonly ColonyWeather[] Forecast =
        {
            ColonyWeather.Clear, ColonyWeather.Cloudy, ColonyWeather.Rain, ColonyWeather.Cloudy,
            ColonyWeather.Fog, ColonyWeather.Clear, ColonyWeather.Rain, ColonyWeather.Clear
        };
        private float nextWeatherUpdate;
        private int colonyMinutes;
        private string colonyDayPhase;
        private ColonyWeather weather;
        private GameObject rain;
        private Mesh rainMesh;
        private Material rainMaterial;
        private float rainIntensity;

        private void UpdateColonyWeather()
        {
            if ((kernRideTerrain == null && inAcademyFlight && (!ValleyFlightActive || valleyFlightPhase == ValleyFlightPhase.Approach))
                || Time.unscaledTime < nextWeatherUpdate)
                return;
            nextWeatherUpdate = Time.unscaledTime + 0.20f;
            ApplyColonyWeather((DateTimeOffset.UtcNow - ColonyEpoch).TotalSeconds);
        }

        private void ApplyColonyWeather(double elapsed)
        {
            double cycle = elapsed / ColonyDaySeconds;
            float day = (float)(cycle - Math.Floor(cycle));
            colonyMinutes = Mathf.FloorToInt(day * 1440f);
            bool previewDay = kernRideTerrain != null ? kernRideDaylight : ValleyFlightActive && valleyDaylight;
            if (previewDay)
                day = .47f;
            int step = (int)Math.Floor(elapsed / WeatherPeriodSeconds);
            int index = ((step % Forecast.Length) + Forecast.Length) % Forecast.Length;
            ColonyWeather incoming = Forecast[index];
            ColonyWeather outgoing = Forecast[(index + Forecast.Length - 1) % Forecast.Length];
            float blend = Mathf.SmoothStep(0f, 1f, (float)((elapsed - step * WeatherPeriodSeconds) / 22));
            weather = blend < 0.5f ? outgoing : incoming;
            float cloud = previewDay ? .18f : Mathf.Lerp(CloudCover(outgoing), CloudCover(incoming), blend);
            float fog = previewDay ? FogDensity(ColonyWeather.Clear) : Mathf.Lerp(FogDensity(outgoing), FogDensity(incoming), blend);
            rainIntensity = previewDay ? 0f : Mathf.Lerp(outgoing == ColonyWeather.Rain ? 1f : 0f, incoming == ColonyWeather.Rain ? 1f : 0f, blend);

            float angle = (day - 0.25f) * 2f * Mathf.PI;
            Vector3 direction = new Vector3(-Mathf.Cos(angle), Mathf.Sin(angle) * 0.82f, Mathf.Sin(angle) * 0.57f).normalized;
            colonyDayPhase = DayPhase(direction.y, colonyMinutes);
            float light = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.2f, 0.23f, direction.y));
            float sun = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.03f, 0.30f, direction.y)) * (1f - cloud * 0.75f);
            float warmth = 1f - Mathf.InverseLerp(0f, 0.48f, Mathf.Abs(direction.y));
            Color sunlight = Color.Lerp(new Color(1f, 0.93f, 0.83f), new Color(1f, 0.64f, 0.40f), warmth);
            Color zenith = Color.Lerp(new Color(0.009f, 0.016f, 0.036f), new Color(0.27f, 0.45f, 0.65f), light);
            Color horizon = Color.Lerp(new Color(0.031f, 0.049f, 0.092f), new Color(0.55f, 0.66f, 0.74f), light);
            horizon = Color.Lerp(horizon, new Color(0.77f, 0.48f, 0.34f), warmth * light * (1f - cloud) * 0.66f);
            horizon = Color.Lerp(horizon, new Color(0.40f, 0.47f, 0.54f) * Mathf.Lerp(0.26f, 1f, light), cloud * 0.62f);
            Color ambient = Color.Lerp(new Color(0.16f, 0.21f, 0.32f), new Color(0.70f, 0.76f, 0.86f), light);

            colonySun.transform.rotation = Quaternion.LookRotation(-direction);
            colonySun.color = sunlight;
            colonySun.intensity = sun;
            Color distanceHaze = Color.Lerp(horizon, new Color(.48f, .59f, .72f), light * (1 - cloud) * .54f);
            SetColonyLighting(ambient, sunlight * sun, distanceHaze, fog);
            Shader.SetGlobalVector("_ColonySunDirection", direction);
            sky.SetColor("_Zenith", zenith);
            sky.SetColor("_Haze", horizon);
            sky.SetVector("_SunDirection", direction);
            sky.SetColor("_SunTint", sunlight);
            SetSurfaceCelestialSky(cycle, day, cloud, fog);
            float cloudDrift = (float)(elapsed % 1400 / 1400);
            Shader.SetGlobalVector("_EdenWaterWeather", new Vector4(cloudDrift, rainIntensity, light, 0));
            sky.SetVector("_Weather", new Vector4(light, cloud, cloudDrift,
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.04f, 0.035f, direction.y)) * (1f - cloud * 0.90f)));
        }

        private static void SetColonyLighting(Color ambient, Color sunlight, Color horizon, float fog)
        {
            Shader.SetGlobalColor("_ColonyAmbient", ambient);
            Shader.SetGlobalColor("_ColonySunlight", sunlight);
            Shader.SetGlobalVector("_ColonyFog", new Vector4(horizon.r, horizon.g, horizon.b, fog));
        }

        private static float CloudCover(ColonyWeather state) => state switch
        {
            ColonyWeather.Rain => 0.96f,
            ColonyWeather.Fog => 0.77f,
            ColonyWeather.Cloudy => 0.62f,
            _ => 0.13f
        };

        private static float FogDensity(ColonyWeather state) => state switch
        {
            ColonyWeather.Fog => 0.047f,
            ColonyWeather.Rain => 0.025f,
            ColonyWeather.Cloudy => 0.014f,
            _ => 0.009f
        };

        private static string DayPhase(float sunElevation, int localMinutes)
        {
            if (sunElevation < -0.10f)
                return "ночь";
            if (sunElevation > 0.10f)
                return "день";
            return localMinutes < 720 ? "рассвет" : "закат";
        }

        private string WeatherCaption() => weather switch
        {
            ColonyWeather.Rain => "дождь",
            ColonyWeather.Fog => "туман",
            ColonyWeather.Cloudy => "облачно",
            _ => "ясно"
        };

        private void DrawRain()
        {
            bool visible = walker != null && !inAcademyFlight && rainIntensity > 0.01f;
            if (visible && rain == null)
                BuildRain();
            if (rain == null)
                return;
            rain.SetActive(visible);
            if (!visible)
                return;
            Vector3 position = view.transform.position;
            rain.transform.position = new Vector3(position.x, 0.08f, position.z);
            rainMaterial.SetFloat("_RainStrength", rainIntensity);
        }

        private void BuildRain()
        {
            const int count = 430;
            var random = new System.Random(534);
            var points = new Vector3[count * 2];
            var indices = new int[points.Length];
            var sides = new Vector2[points.Length];
            for (int i = 0; i < count; i++)
            {
                int first = i * 2;
                var drop = new Vector3((float)random.NextDouble() * 36f - 18f, (float)random.NextDouble() * 16f,
                    (float)random.NextDouble() * 36f - 18f);
                points[first] = drop;
                points[first + 1] = drop;
                sides[first + 1] = Vector2.right;
                indices[first] = first;
                indices[first + 1] = first + 1;
            }
            rainMesh = new Mesh { name = "Shelter valley rain" };
            rainMesh.vertices = points;
            rainMesh.uv = sides;
            rainMesh.SetIndices(indices, MeshTopology.Lines, 0);
            rainMesh.bounds = new Bounds(Vector3.up * 8f, new Vector3(40, 18, 40));
            rainMaterial = new Material(Resources.Load<Shader>("Colony/ColonyRain"));
            rain = new GameObject("Rain volume", typeof(MeshFilter), typeof(MeshRenderer));
            rain.transform.SetParent(transform);
            rain.GetComponent<MeshFilter>().sharedMesh = rainMesh;
            MeshRenderer renderer = rain.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = rainMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void DisposeColonyWeather()
        {
            Destroy(rainMaterial);
            Destroy(rainMesh);
        }
    }
}
