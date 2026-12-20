using Crpg.Data;
using Crpg.Game.Settings;
using Crpg.Game.World;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Crpg.Unity.World
{
    /// <summary>
    /// DD-8: shows the weather outdoors: cloud takes some of the sun and greys the light, rain falls around the camera
    /// with a damp, darker look, fog thickens the air and softens shadows. Changes blend in slowly. The Weather option
    /// (off: always clear) and Low quality (fewer drops) are honoured. The weather itself comes from WeatherRules.
    /// </summary>
    public sealed class WeatherDirector : MonoBehaviour
    {
        /// <summary>FF-1: the scene's weather (the nature director reads what is showing).</summary>
        public static WeatherDirector Instance { get; private set; }

        private void Awake()
        {
            Instance = this;

            // FF-5: comfort (soaked looks, grumbles, the shift horn) lives wherever the weather does.
            if (GetComponent<ComfortDirector>() == null)
            {
                gameObject.AddComponent<ComfortDirector>();
                gameObject.AddComponent<TouchDirector>();
                // FF-7: the town's looks with the story and calendar, and the companions' words for places.
                gameObject.AddComponent<TownStateDirector>();
                gameObject.AddComponent<CompanionLinesDirector>();
                gameObject.AddComponent<IdleLifeDirector>();
                // FF-11: companions waiting at camp live in the valley.
                gameObject.AddComponent<CompanionLivesDirector>();
            }
        }

        /// <summary>How much of the sun gets through (1: all). Read by the scene's lighting each frame.</summary>
        public static float SunFactor { get; private set; } = 1f;

        /// <summary>How bright the ambient light stays (1: as built).</summary>
        public static float AmbientFactor { get; private set; } = 1f;

        /// <summary>DD-8: how wet the ground is (0 dry, 1 soaked): follows the rain, drying more slowly than it wets.</summary>
        public static float Wetness { get; private set; }

        /// <summary>How grey the light is (0: as built, 1: fully grey).</summary>
        public static float Greyness { get; private set; }

        /// <summary>The weather being shown (for tests and screenshots).</summary>
        public WeatherKind Showing { get; private set; } = WeatherKind.Clear;

        public float RainAmount => _rain;

        /// <summary>QB-5: how cloudy it is (0 clear, 1 grey sky), for the area look's overcast grade.</summary>
        public float CloudAmount => _cloud;

        public float FogAmount => _fog;

        private WeatherSettingsData _settings;
        private float _cloud;
        private float _rain;
        private float _fog;
        private bool _first = true;
        private ParticleSystem _drops;
        private Light _sun;
        private float _sunShadows = 1f;
        private bool _fogWas;
        private Color _fogColorWas;
        private float _fogDensityWas;
        private FogMode _fogModeWas;

        public static Color Grey(Color color)
        {
            var g = color.grayscale;
            return Color.Lerp(color, new Color(g, g, g * 1.04f, color.a), Greyness);
        }

        private bool _fogging;
        private bool _wasIndoors;
        private float _quickUntil;

        private void Start()
        {
            _settings = ContentSource.Registry != null ? WeatherRules.Settings(ContentSource.Registry) : new WeatherSettingsData();
            _sun = System.Linq.Enumerable.FirstOrDefault(FindObjectsByType<Light>(FindObjectsSortMode.None), l => l.type == LightType.Directional);
            _sunShadows = _sun != null ? _sun.shadowStrength : 1f;
            _fogWas = RenderSettings.fog;
            _fogColorWas = RenderSettings.fogColor;
            _fogDensityWas = RenderSettings.fogDensity;
            _fogModeWas = RenderSettings.fogMode;
        }

        private void Update()
        {
            var party = GameSession.PartyForScene();
            var scene = SceneManager.GetActiveScene().name;
            var kind = party == null || !GameplayOptions.Weather ? WeatherKind.Clear : WeatherRules.Now(party, scene, _settings);
            var look = Camera.main != null ? Camera.main.transform.position + (Camera.main.transform.forward * 16f) : Vector3.zero;
            var area = GetComponent<Crpg.Unity.Exploration.ExplorationController>()?.CurrentArea;
            var indoors = HomeInterior.At(new Vector3(look.x, 0f, look.z)) != null || (area != null && _settings.IndoorAreas.Contains(area.Id));
            if (indoors)
            {
                kind = WeatherKind.Clear; // DD-10: indoors, in a home or under the tavern's roof
            }

            if (indoors != _wasIndoors)
            {
                // Stepping under a roof (or out) changes what you see at once, not over the slow weather blend.
                _wasIndoors = indoors;
                _quickUntil = Time.time + 1.5f;
            }

            Showing = kind;
            var cloud = kind == WeatherKind.Clear ? 0f : 1f;
            var rain = kind == WeatherKind.Rain ? 1f : 0f;
            var fog = kind == WeatherKind.Fog ? 1f : 0f;
            var step = _first ? 1f : Time.time < _quickUntil ? Time.deltaTime : Time.deltaTime / Mathf.Max(1f, _settings.BlendSeconds);
            _first = false;
            _cloud = Mathf.MoveTowards(_cloud, cloud, step);
            _rain = Mathf.MoveTowards(_rain, rain, step);
            _fog = Mathf.MoveTowards(_fog, fog, step);
            Wetness = Mathf.MoveTowards(Wetness, rain, rain > Wetness ? step : step * 0.4f);
            // QB-2: wet ground, timber and stone after rain (none under a roof).
            SurfaceWetness.Publish(Wetness, indoors);
            Apply();
        }

        /// <summary>Shows the weather at once (tests and screenshots set an override, then call this).</summary>
        public void Snap() => _first = true;

        private void Apply()
        {
            SunFactor = 1f - (0.4f * _cloud) - (0.15f * _rain) - (0.2f * _fog);
            AmbientFactor = 1f - (0.12f * _cloud) - (0.1f * _rain);
            Greyness = Mathf.Clamp01((0.45f * _cloud) + (0.2f * _rain) + (0.25f * _fog));
            if (_sun != null)
            {
                // QB-5: one owner for the sun's shadows. Where an area look lights the scene, it sets them (its base,
                // scaled by its overcast and rain layers from this director's amounts); this only does it elsewhere.
                if (!Crpg.Unity.Art.AreaLookDirector.OwnsShadows(_sun))
                {
                    _sun.shadowStrength = _sunShadows * (1f - (0.45f * _cloud) - (0.2f * _fog));
                }
            }

            if (_fog > 0.001f)
            {
                if (!_fogging)
                {
                    // Take the area look's fog as it is now, to give back when the fog lifts.
                    _fogging = true;
                    _fogWas = RenderSettings.fog;
                    _fogColorWas = RenderSettings.fogColor;
                    _fogDensityWas = RenderSettings.fogDensity;
                    _fogModeWas = RenderSettings.fogMode;
                }

                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = Color.Lerp(_fogWas ? _fogColorWas : new Color(0.55f, 0.58f, 0.6f), new Color(0.6f, 0.63f, 0.66f), 0.6f);
                RenderSettings.fogDensity = Mathf.Lerp(_fogWas ? _fogDensityWas : 0f, 0.022f, _fog);
            }
            else if (_fogging)
            {
                // Only when the weather fog lifts: otherwise the area look owns the fog.
                _fogging = false;
                RenderSettings.fog = _fogWas;
                RenderSettings.fogColor = _fogColorWas;
                RenderSettings.fogDensity = _fogDensityWas;
                RenderSettings.fogMode = _fogModeWas;
            }

            Drops();
        }

        private void Drops()
        {
            Loops();
            if (_rain <= 0.001f)
            {
                if (_drops != null)
                {
                    _drops.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }

                return;
            }

            var camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            if (_drops == null)
            {
                _drops = MakeDrops();
            }

            // Around where the camera looks, high enough to fall through the view.
            var look = camera.transform.position + (camera.transform.forward * 16f);
            _drops.transform.position = new Vector3(look.x, look.y + 12f, look.z);
            var emission = _drops.emission;
            var full = _settings.RainDrops * (Crpg.Unity.Settings.GraphicsQuality.Current == Crpg.Unity.Settings.GraphicsQuality.Low ? 0.33f : 1f);
            emission.rateOverTime = full * _rain;
            if (!_drops.isPlaying)
            {
                _drops.Play();
            }
        }

        private AudioSource _rainLoop;
        private AudioSource _canvasLoop;

        /// <summary>DD-11: rain on roofs (and on canvas when the camera looks over the Grey Company camp), as loud as it rains.</summary>
        private void Loops()
        {
            var look = Camera.main != null ? Camera.main.transform.position + (Camera.main.transform.forward * 16f) : Vector3.zero;
            var camp = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Silverdell" && Vector2.Distance(new Vector2(look.x, look.z), new Vector2(28f, -30f)) < 14f;
            Loop(ref _rainLoop, Crpg.Game.Audio.AudioIds.PlaceRain, _rain * (camp ? 0.5f : 1f));
            Loop(ref _canvasLoop, Crpg.Game.Audio.AudioIds.PlaceRainCanvas, camp ? _rain : 0f);
        }

        private void Loop(ref AudioSource source, string cueId, float amount)
        {
            if (source == null)
            {
                if (amount <= 0.001f)
                {
                    return;
                }

                var cue = Crpg.Unity.Audio.AudioDirector.CueOf(cueId);
                var clip = cue != null ? Crpg.Unity.Audio.AudioDirector.FirstClip(cue) : null;
                if (clip == null)
                {
                    return;
                }

                source = gameObject.AddComponent<AudioSource>();
                source.clip = clip;
                source.loop = true;
                source.spatialBlend = 0f;
                source.outputAudioMixerGroup = Crpg.Unity.Audio.AudioDirector.MixerGroup(Crpg.Unity.Audio.AudioDirector.AmbientGroup);
                source.volume = 0f;
                source.Play();
            }

            var target = (float)(Crpg.Unity.Audio.AudioDirector.CueOf(cueId)?.Volume ?? 0.6) * amount;
            source.volume = Mathf.MoveTowards(source.volume, target, Time.deltaTime * 0.5f);
        }

        private static ParticleSystem MakeDrops()
        {
            var go = new GameObject("Rain");
            var drops = go.AddComponent<ParticleSystem>();
            drops.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = drops.main;
            main.loop = true;
            main.startLifetime = 1.1f;
            main.startSpeed = 14f;
            main.startSize = 0.012f;
            main.startColor = new Color(0.78f, 0.82f, 0.9f, 0.22f);
            main.maxParticles = 2000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = drops.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 0.5f, 34f);
            shape.rotation = new Vector3(90f, 0f, 0f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.2f;
            renderer.velocityScale = 0.018f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader != null)
            {
                var material = new Material(shader);
                material.SetColor("_BaseColor", new Color(0.8f, 0.85f, 0.95f, 0.28f));
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.renderQueue = 3000;
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                renderer.sharedMaterial = material;
            }

            return drops;
        }

        /// <summary>
        /// QB-5: a switched-off weather director shows no weather: its light factors go back to clear at once. (They are
        /// statics the scene's lighting reads every frame; left as they were, a director switched off in the rain kept
        /// greying and dimming whatever was lit next, as the area-look tests found.) Wetness dries as it always has.
        /// </summary>
        private void OnDisable()
        {
            SunFactor = 1f;
            AmbientFactor = 1f;
            Greyness = 0f;
            _first = true;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            SunFactor = 1f;
            AmbientFactor = 1f;
            Greyness = 0f;
            Wetness = 0f;
        }
    }
}
