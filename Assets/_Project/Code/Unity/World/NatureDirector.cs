using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.World;
using Crpg.Unity.Art;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-1 ("Nature that lives"): the outdoor scenes' sky and air. The sun crosses the sky by the clock and the moon
    /// lights the night by its phase (through the area look); cloud shadows drift over the ground with the wind; one wind
    /// moves the grass, the trees, the signs and banners, the smoke and the falling leaves together; morning mist lies
    /// over the water and frost whitens cold dawns later in the story. Numbers in settings.world-life (nature).
    /// The camera looks down on the valley and never sees the sky, so there are no stars or moon to draw: the moon is
    /// its light.
    /// </summary>
    public sealed class NatureDirector : MonoBehaviour
    {
        private static readonly int WindId = Shader.PropertyToID("_CrpgWind");
        private static readonly int WindClockId = Shader.PropertyToID("_CrpgWindClock");
        private static readonly int FrostId = Shader.PropertyToID("_CrpgFrost");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public static NatureDirector Instance { get; private set; }

        /// <summary>The wind now: strength (0 still, about 1 a gale) and the way it blows (world x, z).</summary>
        public static float WindStrength { get; private set; } = 0.35f;

        public static Vector2 WindDirection { get; private set; } = new Vector2(0.8f, 0.6f);

        /// <summary>
        /// Playtest 2026-12-19 #1: the sway clock (radians) the shaders sway by instead of the time; it only moves on,
        /// faster or slower with the wind, so a gust never makes the grass jump (<see cref="WindState"/>).
        /// </summary>
        public static float WindClock { get; private set; }

        /// <summary>A multiplier for things that sway in the wind (1 at an ordinary breeze).</summary>
        public static float SwayScale => Instance == null ? 1f : Mathf.Clamp(WindStrength / 0.35f, 0.25f, 2.5f);

        /// <summary>For tests and screenshots: the mist and frost showing now (0-1).</summary>
        public float MistNow { get; private set; }

        public float FrostNow { get; private set; }

        public int FallingLeaves => _leaves != null ? _leaves.particleCount : 0;

        private NatureSettingsData _settings;
        private Light _sun;
        private UniversalAdditionalLightData _sunData;
        private Texture2D _cookie;
        private float _cookieDarkness = -1f;
        private Vector2 _cookieOffset;
        private WindZone _windZone;
        private ParticleSystem _leaves;
        private ParticleSystem _mist;
        private Material _mistMaterial;
        private readonly List<Vector3> _trees = new List<Vector3>();
        private float _nextSlow;
        private readonly WindState _wind = new WindState();

        /// <summary>Puts the director into an outdoor scene (the exploration controller calls this when a scene opens).</summary>
        public static NatureDirector Ensure(GameObject host)
        {
            if (Instance != null)
            {
                return Instance;
            }

            return host.AddComponent<NatureDirector>();
        }

        /// <summary>
        /// The area look's key light for the clock: the sun's path by day (low and long-shadowed at the ends), the moon's
        /// strength by night. Called by the look as it mixes a time of day.
        /// </summary>
        public static void AdjustLight(AreaLookLight light, long clockMinutes)
        {
            if (light == null)
            {
                return;
            }

            var settings = Instance != null ? Instance._settings : Nature.Settings(ContentSource.Registry);
            var (pitch, yaw) = Nature.SunAngles(clockMinutes, light.KeyPitch, light.KeyYaw, settings);
            light.KeyPitch = (float)pitch;
            light.KeyYaw = (float)yaw;
            var height = Nature.SunHeight(clockMinutes, settings);
            if (height < 0)
            {
                var day = (int)(clockMinutes / Crpg.Game.Party.PartyClock.MinutesPerDay) + 1;
                light.KeyIntensity *= (float)Nature.Moonlight(day, settings);
            }
            else if (height < 0.35 && Crpg.Game.Exploration.TimeOfDay.HourOfDay(clockMinutes) < 12)
            {
                // Sunrise is pinker and paler than sunset's gold.
                var share = 1f - (float)(height / 0.35);
                light.KeyColor = Color.Lerp(light.KeyColor, light.KeyColor * new Color(1f, 0.9f, 0.96f), share);
            }
        }

        private void Awake()
        {
            Instance = this;
            _settings = Nature.Settings(ContentSource.Registry);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (_sun != null)
            {
                _sun.cookie = null;
            }

            Shader.SetGlobalFloat(FrostId, 0f);
            Shader.SetGlobalVector(WindId, Vector4.zero);
        }

        private void Start()
        {
            _sun = RenderSettings.sun != null ? RenderSettings.sun : FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
            _sunData = _sun != null ? _sun.GetComponent<UniversalAdditionalLightData>() : null;
            _windZone = new GameObject("Wind").AddComponent<WindZone>();
            _windZone.transform.SetParent(transform, false);
            _windZone.mode = WindZoneMode.Directional;
            foreach (var smoke in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Where(p => p.name.ToLowerInvariant().Contains("smoke")))
            {
                // Smoke leans with the wind.
                var forces = smoke.externalForces;
                forces.enabled = true;
                forces.multiplier = 0.6f;
            }

            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                var n = t.name.ToLowerInvariant();
                if ((n.StartsWith("tree") || n.Contains("tree-")) && !n.Contains("pine") && !n.Contains("yew") && !n.Contains("dead") && !n.Contains("stump"))
                {
                    _trees.Add(t.position);
                }
            }

            _leaves = MakeLeaves();
            _mist = MakeMist();
        }

        private void Update()
        {
            var party = GameSession.PartyForScene();
            var clock = party?.Clock.Minutes ?? RoutineWalker.NoClockMinutes;
            var day = party?.Clock.Day ?? 1;
            var weather = WeatherDirector.Instance != null ? WeatherDirector.Instance.Showing : WeatherKind.Clear;
            Wind(weather);
            if (Time.time >= _nextSlow)
            {
                _nextSlow = Time.time + 0.5f;
                Leaves();
                MistAndFrost(clock, day, weather);
            }

            CloudShadows(clock, weather);
        }

        private void Wind(WeatherKind weather)
        {
            // Playtest 2026-12-19 #1: eased, bounded, and swaying on its own clock (see WindState).
            _wind.Step(weather, Time.time, Time.deltaTime, _settings);
            WindStrength = (float)_wind.Strength;
            WindClock = (float)_wind.Clock;
            var bearing = (float)_wind.Bearing * Mathf.Deg2Rad;
            WindDirection = new Vector2(Mathf.Sin(bearing), Mathf.Cos(bearing));
            // x, z: the way it blows; z: strength (0.35 an ordinary breeze); w: how fast things flutter (now only a
            // record: the shaders sway by _CrpgWindClock, which already runs at that rate).
            Shader.SetGlobalVector(WindId, new Vector4(WindDirection.x, WindDirection.y, WindStrength, (float)Nature.SwayRate(_wind.Strength)));
            Shader.SetGlobalFloat(WindClockId, WindClock);
            if (_windZone != null)
            {
                _windZone.transform.rotation = Quaternion.LookRotation(new Vector3(WindDirection.x, 0f, WindDirection.y));
                _windZone.windMain = WindStrength * 1.6f;
                _windZone.windTurbulence = 0.3f + WindStrength;
            }
        }

        /// <summary>Soft cloud shadows drifting over the ground by day, from a cookie on the sun.</summary>
        private void CloudShadows(long clock, WeatherKind weather)
        {
            if (_sun == null || _sunData == null)
            {
                return;
            }

            var daylight = (float)Crpg.Game.Exploration.TimeOfDay.Daylight(clock);
            var darkness = (float)_settings.CloudShadowByWeather.ElementAtOrDefault((int)weather) * daylight;
            darkness = Mathf.Round(darkness * 20f) / 20f; // a new texture only when it changes by a step
            if (darkness <= 0.01f || !GraphicsAllowShadows())
            {
                if (_sun.cookie != null)
                {
                    _sun.cookie = null;
                }

                return;
            }

            if (!Mathf.Approximately(darkness, _cookieDarkness) || _cookie == null)
            {
                _cookieDarkness = darkness;
                _cookie = CloudCookie(_cookie, darkness);
            }

            _sun.cookie = _cookie;
            _cookieOffset += WindDirection * (WindStrength * (float)_settings.CloudShadowSpeed * Time.deltaTime);
            var size = (float)_settings.CloudShadowSize;
            _sunData.lightCookieSize = new Vector2(size, size);
            _sunData.lightCookieOffset = new Vector2(Mathf.Repeat(_cookieOffset.x, size), Mathf.Repeat(_cookieOffset.y, size));
        }

        private static bool GraphicsAllowShadows() => Crpg.Unity.Settings.GraphicsQuality.Current != Crpg.Unity.Settings.GraphicsQuality.Low;

        /// <summary>A tiling pattern of soft cloud patches: 1 under clear sky, down to 1 - darkness under cloud.</summary>
        private static Texture2D CloudCookie(Texture2D texture, float darkness)
        {
            const int size = 128;
            texture ??= new Texture2D(size, size, TextureFormat.R8, false) { wrapMode = TextureWrapMode.Repeat, name = "Cloud Shadows" };
            var pixels = new byte[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var n = (TileNoise(x, y, size, 4, 11) * 0.65f) + (TileNoise(x, y, size, 8, 23) * 0.35f);
                    var cloud = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.7f, n));
                    pixels[(y * size) + x] = (byte)Mathf.RoundToInt((1f - (cloud * darkness)) * 255f);
                }
            }

            texture.SetPixelData(pixels, 0);
            texture.Apply(false);
            return texture;
        }

        /// <summary>Smooth value noise that tiles: a grid of `cells` random values, wrapped at the edges.</summary>
        private static float TileNoise(int x, int y, int size, int cells, int seed)
        {
            var fx = (float)x / size * cells;
            var fy = (float)y / size * cells;
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = Mathf.SmoothStep(0f, 1f, fx - x0), ty = Mathf.SmoothStep(0f, 1f, fy - y0);
            float V(int i, int j)
            {
                i = ((i % cells) + cells) % cells;
                j = ((j % cells) + cells) % cells;
                var h = (uint)((i * 73856093) ^ (j * 19349663) ^ (seed * 83492791));
                h ^= h >> 13;
                h *= 0x5bd1e995;
                h ^= h >> 15;
                return (h & 0xffff) / 65535f;
            }

            return Mathf.Lerp(Mathf.Lerp(V(x0, y0), V(x0 + 1, y0), tx), Mathf.Lerp(V(x0, y0 + 1), V(x0 + 1, y0 + 1), tx), ty);
        }

        // ---- Falling leaves ----

        private ParticleSystem MakeLeaves()
        {
            var material = Resources.Load<Material>("Wildlife/Leaf");
            if (material == null || _trees.Count == 0)
            {
                return null;
            }

            var go = new GameObject("Falling Leaves");
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.startLifetime = 7f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.13f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.6f, 0.18f), new Color(0.55f, 0.22f, 0.08f));
            main.gravityModifier = 0.03f;
            main.maxParticles = 400;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(30f, 2f, 30f);
            var rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 0.4f;
            var forces = system.externalForces;
            forces.enabled = true;
            forces.multiplier = 0.5f;
            var collision = system.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.dampen = 1f;
            collision.bounce = 0f;
            collision.lifetimeLoss = 0.6f;
            collision.quality = ParticleSystemCollisionQuality.Low;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            system.Play();
            return system;
        }

        /// <summary>Leaves fall where the camera looks, as many as there are trees near it, more in a wind.</summary>
        private void Leaves()
        {
            var camera = Camera.main;
            if (_leaves == null || camera == null)
            {
                return;
            }

            var look = camera.transform.position + (camera.transform.forward * 16f);
            var near = 0;
            foreach (var tree in _trees)
            {
                if (((tree.x - look.x) * (tree.x - look.x)) + ((tree.z - look.z) * (tree.z - look.z)) < 18f * 18f)
                {
                    near++;
                }
            }

            _leaves.transform.position = new Vector3(look.x, look.y + 7f, look.z);
            var emission = _leaves.emission;
            var low = Crpg.Unity.Settings.GraphicsQuality.Current == Crpg.Unity.Settings.GraphicsQuality.Low ? 0.4f : 1f;
            emission.rateOverTime = Mathf.Min(60f, near * (float)_settings.LeavesPerTree * (0.3f + (WindStrength * 2f)) * low);
        }

        // ---- Mist and frost ----

        private ParticleSystem MakeMist()
        {
            var material = Resources.Load<Material>("Wildlife/Mist");
            if (material == null)
            {
                return null;
            }

            // Banks of mist over the water and its banks, placed once (they drift a little and never die).
            var spots = new List<Vector3>();
            foreach (var water in FindObjectsByType<WaterSurface>(FindObjectsSortMode.None))
            {
                var mesh = water.GetComponent<MeshFilter>().sharedMesh;
                if (mesh == null || !mesh.isReadable)
                {
                    continue;
                }

                var vertices = mesh.vertices;
                for (var i = 0; i < vertices.Length; i += 23)
                {
                    spots.Add(water.transform.TransformPoint(vertices[i]));
                }
            }

            if (spots.Count == 0)
            {
                return null;
            }

            _mistMaterial = new Material(material);
            var go = new GameObject("Morning Mist");
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 1e6f;
            main.maxParticles = spots.Count * 2;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = system.emission;
            emission.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            renderer.sharedMaterial = _mistMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var random = new System.Random(7);
            foreach (var spot in spots)
            {
                for (var k = 0; k < 2; k++)
                {
                    var offset = new Vector3(((float)random.NextDouble() - 0.5f) * 10f, 0.4f + ((float)random.NextDouble() * 0.6f), ((float)random.NextDouble() - 0.5f) * 10f);
                    system.Emit(new ParticleSystem.EmitParams
                    {
                        position = spot + offset,
                        startSize = 9f + ((float)random.NextDouble() * 7f),
                        rotation = (float)(random.NextDouble() * 360.0),
                        startColor = Color.white,
                        startLifetime = 1e6f,
                        velocity = new Vector3(((float)random.NextDouble() - 0.5f) * 0.08f, 0f, ((float)random.NextDouble() - 0.5f) * 0.08f),
                    }, 1);
                }
            }

            system.Play();
            return system;
        }

        private void MistAndFrost(long clock, int day, WeatherKind weather)
        {
            MistNow = (float)Nature.Mist(clock, weather, _settings);
            FrostNow = (float)Nature.Frost(day, clock, weather, _settings);
            Shader.SetGlobalFloat(FrostId, FrostNow);
            if (_mistMaterial != null)
            {
                var color = RenderSettings.fogColor;
                color = Color.Lerp(color, Color.white, 0.35f);
                color.a = MistNow * 0.55f;
                _mistMaterial.SetColor(BaseColorId, color);
                _mist.GetComponent<ParticleSystemRenderer>().enabled = MistNow > 0.01f;
            }
        }
    }
}
