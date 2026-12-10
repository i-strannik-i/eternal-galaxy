using System;
using UnityEngine;

namespace EternalGalaxy
{
    public sealed partial class PlanetStart
    {
        // The local game clock runs at 24 minutes per colony day. Climate is deliberately
        // regional and lightweight: New Eden's arrival valley uses the approved temperate profile.
        private const double ColonyDaySeconds = 24 * 60;
        private const double WeatherPeriodSeconds = 180;
        // Prototype cadence only; final duration must follow the approved planetary calendar.
        private const double ColonySeasonDays = 24;
        private static readonly DateTimeOffset ColonyEpoch =
            new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

        private enum ColonySeason { Spring, Summer, Autumn, Winter }
        private enum ColonyWeather { Clear, LightCloud, Overcast, Fog, Rain }

        private static readonly ColonyWeather[] Forecast =
        {
            ColonyWeather.Clear, ColonyWeather.LightCloud, ColonyWeather.Overcast,
            ColonyWeather.Rain, ColonyWeather.LightCloud, ColonyWeather.Fog,
            ColonyWeather.Clear, ColonyWeather.Rain
        };
        private static readonly float[] SeasonalMeanTemperatures = { 12f, 22f, 11f, 2f };
        private static readonly float[] SeasonalTemperatureRanges = { 5f, 4f, 5f, 3f };

        private float nextWeatherUpdate;
        private int colonyMinutes;
        private string colonyDayPhase;
        private ColonySeason season;
        private ColonyWeather weather;
        private GameObject rain;
        private Mesh rainMesh;
        private Material rainMaterial;
        private ParticleSystem rainSplashes;
        private Material rainSplashMaterial;
        private GameObject rainAudioObject;
        private AudioSource rainAudio;
        private AudioClip rainAudioClip;
        private float rainIntensity;
        private float rainSplashEmissionAccumulator;
        private float wetness;
        private float windIntensity;
        private float colonyTemperature;
        private Vector2 windDirection = new Vector2(0.82f, 0.57f);

        private void UpdateColonyWeather()
        {
            if (inAcademyFlight || Time.unscaledTime < nextWeatherUpdate)
                return;
            nextWeatherUpdate = Time.unscaledTime + 0.20f;
            ApplyColonyWeather((DateTimeOffset.UtcNow - ColonyEpoch).TotalSeconds);
        }

        private void ApplyColonyWeather(double elapsed)
        {
            double cycle = elapsed / ColonyDaySeconds;
            float day = (float)(cycle - Math.Floor(cycle));
            double gameDays = Math.Max(0.0, cycle);
            double yearDay = gameDays % (ColonySeasonDays * 4.0);
            season = (ColonySeason)Math.Min(3, (int)(yearDay / ColonySeasonDays));
            float seasonProgress = (float)((yearDay % ColonySeasonDays) / ColonySeasonDays);
            colonyMinutes = Mathf.FloorToInt(day * 1440f);

            int step = (int)Math.Floor(elapsed / WeatherPeriodSeconds);
            int index = ((step + (int)season * 2) % Forecast.Length + Forecast.Length) % Forecast.Length;
            ColonyWeather incoming = Forecast[index];
            ColonyWeather outgoing = Forecast[(index + Forecast.Length - 1) % Forecast.Length];
            float blend = Mathf.SmoothStep(0f, 1f,
                (float)((elapsed - Math.Floor(elapsed / WeatherPeriodSeconds) * WeatherPeriodSeconds) / 22.0));
            weather = blend < 0.5f ? outgoing : incoming;

            float cloud = Mathf.Lerp(CloudCover(outgoing), CloudCover(incoming), blend);
            float fog = Mathf.Lerp(FogDensity(outgoing), FogDensity(incoming), blend);
            rainIntensity = Mathf.Lerp(outgoing == ColonyWeather.Rain ? 1f : 0f,
                incoming == ColonyWeather.Rain ? 1f : 0f, blend);
            windIntensity = Mathf.Lerp(WindStrength(outgoing), WindStrength(incoming), blend);
            float windAngle = 0.23f + Mathf.Sin((float)elapsed * 0.00031f) * 0.58f
                + Mathf.Sin((float)elapsed * 0.00011f + 1.7f) * 0.24f;
            windDirection = new Vector2(Mathf.Cos(windAngle), Mathf.Sin(windAngle));

            float seasonalWave = Mathf.Sin(seasonProgress * Mathf.PI);
            colonyTemperature = SeasonalMeanTemperatures[(int)season]
                + SeasonalTemperatureRanges[(int)season] * seasonalWave
                - cloud * 2.2f - rainIntensity * 1.4f;

            // Rain wets surfaces; they dry gradually after precipitation ends.
            wetness = Mathf.MoveTowards(wetness, rainIntensity,
                Time.unscaledDeltaTime * (rainIntensity > wetness ? 0.34f : 0.035f));

            float angle = (day - 0.25f) * 2f * Mathf.PI;
            Vector3 direction = new Vector3(-Mathf.Cos(angle), Mathf.Sin(angle) * 0.82f,
                Mathf.Sin(angle) * 0.57f).normalized;
            colonyDayPhase = DayPhase(direction.y, colonyMinutes);
            float light = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.2f, 0.23f, direction.y));
            float sun = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.03f, 0.30f, direction.y))
                * (1f - cloud * 0.75f);
            float warmth = 1f - Mathf.InverseLerp(0f, 0.48f, Mathf.Abs(direction.y));
            Color sunlight = Color.Lerp(new Color(1f, 0.93f, 0.83f),
                new Color(1f, 0.52f, 0.26f), warmth);
            Color zenith = Color.Lerp(new Color(0.009f, 0.016f, 0.036f),
                new Color(0.27f, 0.45f, 0.65f), light);
            Color horizon = Color.Lerp(new Color(0.031f, 0.049f, 0.092f),
                new Color(0.55f, 0.66f, 0.74f), light);
            horizon = Color.Lerp(horizon, new Color(0.68f, 0.38f, 0.26f),
                warmth * light * (1f - cloud) * 0.66f);
            horizon = Color.Lerp(horizon, new Color(0.40f, 0.47f, 0.54f)
                * Mathf.Lerp(0.26f, 1f, light), cloud * 0.62f);
            Color ambient = Color.Lerp(new Color(0.16f, 0.21f, 0.32f),
                new Color(0.70f, 0.76f, 0.86f), light);

            colonySun.transform.rotation = Quaternion.LookRotation(-direction);
            colonySun.color = sunlight;
            colonySun.intensity = sun;
            SetColonyLighting(ambient, sunlight * sun, horizon, fog);
            Shader.SetGlobalVector("_ColonySunDirection", direction);
            Shader.SetGlobalVector("_ColonyWind",
                new Vector4(windDirection.x, windDirection.y, windIntensity, (float)elapsed));
            Shader.SetGlobalFloat("_ColonyWetness", wetness);
            Shader.SetGlobalFloat("_ColonySeason", (float)season);
            Shader.SetGlobalFloat("_ColonyTemperature", colonyTemperature);
            wildlife?.SetSeason((int)season);
            if (meadowFlowers != null)
                meadowFlowers.gameObject.SetActive(season == ColonySeason.Spring || season == ColonySeason.Summer);

            sky.SetColor("_Zenith", zenith);
            sky.SetColor("_Haze", horizon);
            sky.SetVector("_SunDirection", direction);
            sky.SetColor("_SunTint", sunlight);
            SetSurfaceCelestialSky(cycle, day, cloud, fog);
            sky.SetVector("_Weather", new Vector4(light, cloud,
                (float)(elapsed % 1400 / 1400), sun));
        }

        private static void SetColonyLighting(Color ambient, Color sunlight, Color horizon, float fog)
        {
            Shader.SetGlobalColor("_ColonyAmbient", ambient);
            Shader.SetGlobalColor("_ColonySunlight", sunlight);
            Shader.SetGlobalVector("_ColonyFog",
                new Vector4(horizon.r, horizon.g, horizon.b, fog));
        }

        private static float CloudCover(ColonyWeather state) => state switch
        {
            ColonyWeather.Rain => 0.96f,
            ColonyWeather.Fog => 0.77f,
            ColonyWeather.Overcast => 0.88f,
            ColonyWeather.LightCloud => 0.42f,
            _ => 0.13f
        };

        private static float FogDensity(ColonyWeather state) => state switch
        {
            ColonyWeather.Fog => 0.047f,
            ColonyWeather.Rain => 0.025f,
            ColonyWeather.Overcast => 0.018f,
            ColonyWeather.LightCloud => 0.011f,
            _ => 0.007f
        };

        private static float WindStrength(ColonyWeather state) => state switch
        {
            ColonyWeather.Rain => 0.82f,
            ColonyWeather.Overcast => 0.55f,
            ColonyWeather.LightCloud => 0.34f,
            ColonyWeather.Fog => 0.16f,
            _ => 0.22f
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
            ColonyWeather.Overcast => "пасмурно",
            ColonyWeather.LightCloud => "переменная облачность",
            _ => "ясно"
        };

        private string SeasonCaption() => season switch
        {
            ColonySeason.Spring => "весна",
            ColonySeason.Summer => "лето",
            ColonySeason.Autumn => "осень",
            _ => "зима"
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
            {
                if (rainAudio != null)
                    rainAudio.volume = 0f;
                if (rainSplashes != null && rainSplashes.isPlaying)
                    rainSplashes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                rainSplashEmissionAccumulator = 0f;
                return;
            }
            Vector3 position = view.transform.position;
            rain.transform.position = new Vector3(position.x, 0.08f, position.z);
            rainMaterial.SetFloat("_RainStrength", rainIntensity);
            if (rainSplashes != null)
            {
                // Emit each impact at the sampled local ground height. A flat box emitter
                // floats above hills and sinks below depressions in this sculpted valley.
                if (!rainSplashes.isPlaying)
                    rainSplashes.Play();
                // Accumulate fractional emissions so splash density is stable across frame rates.
                rainSplashEmissionAccumulator += 115f * rainIntensity * Time.deltaTime;
                int splashCount = Mathf.FloorToInt(rainSplashEmissionAccumulator);
                rainSplashEmissionAccumulator -= splashCount;
                for (int i = 0; i < splashCount; i++)
                {
                    Vector2 offset = UnityEngine.Random.insideUnitCircle * 14f;
                    float x = position.x + offset.x;
                    float z = position.z + offset.y;
                    var impact = new ParticleSystem.EmitParams
                    {
                        position = new Vector3(x, SampleLandscapeSurface(x, z) + 0.035f, z),
                        startColor = new Color(0.72f, 0.84f, 0.91f, 0.52f)
                    };
                    rainSplashes.Emit(impact, 1);
                }
            }
            if (rainAudio != null)
                rainAudio.volume = 0.16f * rainIntensity;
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
                var drop = new Vector3((float)random.NextDouble() * 36f - 18f,
                    (float)random.NextDouble() * 16f,
                    (float)random.NextDouble() * 36f - 18f);
                points[first] = drop;
                points[first + 1] = drop;
                sides[first + 1] = Vector2.right;
                indices[first] = first;
                indices[first + 1] = first + 1;
            }
            rainMesh = new Mesh { name = "New Eden valley rain" };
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

            BuildRainImpacts();
            BuildRainAmbience();
        }

        private void BuildRainImpacts()
        {
            var host = new GameObject("Rain · ground splashes");
            host.transform.SetParent(transform, false);
            rainSplashes = host.AddComponent<ParticleSystem>();
            var main = rainSplashes.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 260;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.16f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.065f);
            main.startColor = new Color(0.72f, 0.84f, 0.91f, 0.52f);

            var emission = rainSplashes.emission;
            emission.rateOverTime = 0f;
            var shape = rainSplashes.shape;
            shape.enabled = false; // Positions are sampled against the actual valley surface.

            var velocity = rainSplashes.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = new ParticleSystem.MinMaxCurve(0.12f, 0.32f);

            var color = rainSplashes.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.5f, 0f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(gradient);

            var particleRenderer = host.GetComponent<ParticleSystemRenderer>();
            Shader particleShader = Shader.Find("Sprites/Default");
            if (particleShader != null)
            {
                rainSplashMaterial = new Material(particleShader);
                particleRenderer.sharedMaterial = rainSplashMaterial;
            }
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
            particleRenderer.receiveShadows = false;
        }

        private void BuildRainAmbience()
        {
            const int sampleRate = 22050;
            const int seconds = 3;
            int sampleCount = sampleRate * seconds;
            var samples = new float[sampleCount];
            var random = new System.Random(8128);
            float filtered = 0f;
            for (int i = 0; i < sampleCount; i++)
            {
                float noise = (float)random.NextDouble() * 2f - 1f;
                filtered += (noise - filtered) * 0.075f;
                float distantRumble = Mathf.Sin(i * 0.00071f) * 0.12f
                    + Mathf.Sin(i * 0.00019f + 1.4f) * 0.08f;
                float edgeFade = Mathf.Min(1f, Mathf.Min(i / 220f, (sampleCount - 1 - i) / 220f));
                samples[i] = Mathf.Clamp((filtered * 0.72f + distantRumble) * 0.34f * edgeFade, -1f, 1f);
            }

            rainAudioClip = AudioClip.Create("New Eden · soft rainfall ambience",
                sampleCount, 1, sampleRate, false);
            rainAudioClip.SetData(samples, 0);
            rainAudioObject = new GameObject("Rain · valley ambience");
            rainAudioObject.transform.SetParent(transform, false);
            rainAudio = rainAudioObject.AddComponent<AudioSource>();
            rainAudio.clip = rainAudioClip;
            rainAudio.loop = true;
            rainAudio.playOnAwake = false;
            rainAudio.spatialBlend = 0f;
            rainAudio.volume = 0f;
            var rainFilter = rainAudioObject.AddComponent<AudioLowPassFilter>();
            rainFilter.cutoffFrequency = 2600f;
            rainFilter.lowpassResonanceQ = 0.7f;
            rainAudio.Play();
        }

        private void DisposeColonyWeather()
        {
            if (rainAudio != null)
                rainAudio.Stop();
            if (rainAudioObject != null)
                Destroy(rainAudioObject);
            Destroy(rainAudioClip);
            Destroy(rainSplashMaterial);
            Destroy(rainMaterial);
            Destroy(rainMesh);
        }
    }
}
