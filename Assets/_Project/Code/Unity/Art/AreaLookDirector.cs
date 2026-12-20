using System.Linq;
using System.Collections.Generic;
using Crpg.Game.Exploration;
using Crpg.Unity.Exploration;
using Crpg.Unity.Session;
using Crpg.Unity.Settings;
using Crpg.Unity.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// CC-2: lights a scene from its area looks. One per scene. Each frame it works out which look shows (by the
    /// party's area, fading over a couple of seconds) and which time (by the party clock, or the look's fixed time),
    /// and sets the key light, the sky fill, the fog, the exposure, the lamps' strength, the figures' rim and the
    /// weights of the post-processing volumes. The arithmetic is <see cref="AreaLookBlend"/>; this only carries the
    /// result into Unity. It works through <see cref="ExplorationController.SetBaseLighting"/>, so dim places and
    /// darkness still darken the picture on top, and it never touches the rules' light levels.
    /// Switching the component off hands the lamps, the scene's older volumes and the clock lighting back to what
    /// drove them before. The full rollback to the old lighting is AreaLookSetup.Enabled = false and a scene rebuild
    /// (a scene with a look is saved lit as that look, with linear fog).
    /// </summary>
    public sealed class AreaLookDirector : MonoBehaviour
    {
        /// <summary>The shader global the figure shaders read for their rim (Helper A's figure rim term).</summary>
        public const string RimGlobal = "_CrpgFigureRim";

        /// <summary>The scene's old volumes used 0 to 10; the options' brightness volume is at 1000.</summary>
        public const float VolumePriority = 20f;

        private static readonly int RimId = Shader.PropertyToID(RimGlobal);

        private static HideFlags VolumeFlags => Application.isPlaying ? HideFlags.None : HideFlags.DontSave;

        [SerializeField] private AreaLookSet looks;
        [SerializeField, Tooltip("Left empty, the scene's brightest directional light is used.")]
        private Light keyLight;

        private sealed class LocalLight
        {
            public Light Light;
            public LightFlicker Flicker;
            public float Base;
            public bool Warm;
        }

        private readonly List<Volume> _volumes = new List<Volume>();
        private readonly List<Volume> _layerVolumes = new List<Volume>();
        private readonly List<VolumeProfile> _profiles = new List<VolumeProfile>();
        private readonly List<Volume> _silenced = new List<Volume>();
        private readonly List<LocalLight> _locals = new List<LocalLight>();
        private float[][] _rows;
        private int[] _profileOf;
        private float[] _profileShares;
        private AreaLookTransition _transition;
        private Volume _exposureVolume;
        private ColorAdjustments _exposure;
        private GameObject _volumeRoot;
        private Light _key;
        private Camera _camera;
        private ExplorationController _exploration;
        private TimeOfDayLighting _timeOfDay;
        private LookTime? _heldTime;
        private bool _heldLook;
        private bool _prepared;
        private bool _areaSeen;
        private long _appliedMinute = long.MinValue;
        private float _sentExposure = float.NaN;

        public AreaLookSet Set
        {
            get => looks;
            set => looks = value;
        }

        public Light KeyLight
        {
            get => keyLight;
            set => keyLight = value;
        }

        private static Light _shadowOwner;

        /// <summary>
        /// QB-5: true while a running area look sets this light's shadow strength (its base, times the weather's
        /// layers): the weather director then leaves the shadows alone, so the two never fight frame to frame.
        /// </summary>
        public static bool OwnsShadows(Light light) => light != null && _shadowOwner == light;

        /// <summary>The mixed light last applied (for tests, the check tool and the developer readout).</summary>
        public AreaLookLight Current { get; private set; }

        /// <summary>QB-5: the weights of the morning mist, overcast and rain layers last applied (Atmosphere.Layers order).</summary>
        public float[] CurrentLayers { get; private set; } = new float[3];

        /// <summary>The short name of the look shown or being faded to.</summary>
        public string CurrentLookId => _transition != null && looks != null ? looks.Entries[_transition.Target].Look?.LookId : null;

        /// <summary>True while one area's look is fading into another's.</summary>
        public bool Blending => _transition != null && _transition.Blending;

        private void OnEnable()
        {
            Prepare();
            if (_prepared)
            {
                ApplyNow();
            }
        }

        private void OnDisable() => Unprepare();

        private void Update()
        {
            if (!_prepared)
            {
                return;
            }

            if (!_heldLook)
            {
                // QB-5: while a time is held for a screenshot, the look is the one of the area the camera looks at (the
                // fixed camera spots don't always bring the party along: the opening's adit was shot lit as the yard).
                var area = _heldTime.HasValue ? AreaAtCamera() : -1;
                if (area < 0)
                {
                    area = _exploration != null && _exploration.CurrentArea != null ? looks.IndexForArea(_exploration.CurrentArea.Id) : -1;
                }

                if (area >= 0)
                {
                    if (_areaSeen && !_heldTime.HasValue)
                    {
                        _transition.GoTo(area);
                    }
                    else if (!_areaSeen || _transition.Target != area || _transition.Blending)
                    {
                        // The first area after a load (the party is already there: nothing to fade from), or a held
                        // screenshot moving to another spot: at once, no fade.
                        _transition.Snap(area);
                        _appliedMinute = long.MinValue;
                    }

                    _areaSeen = true;
                }
            }

            var blending = _transition.Blending;
            _transition.Step(Time.deltaTime, looks.BlendSeconds);
            var minute = ClockMinutes();
            // The look only changes with the clock or during a fade. In the editor it is set every frame, so a number
            // changed on a look asset shows at once in Play mode.
            if (blending || minute != _appliedMinute || Application.isEditor)
            {
                if (Application.isEditor)
                {
                    CacheRows();
                }

                Apply(minute, false);
            }
        }

        // ---- Screenshots, tests and the check tool ----

        /// <summary>
        /// Shows one time of day (and, if named, one look) at once, with no fade, and keeps it until
        /// <see cref="Release"/>. Returns false when the scene has no look with that name.
        /// </summary>
        public bool Hold(LookTime? time, string lookId = null)
        {
            Prepare();
            if (!_prepared)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(lookId))
            {
                var index = looks.IndexForLook(lookId);
                if (index < 0)
                {
                    return false;
                }

                _transition.Snap(index);
                _heldLook = true;
            }

            _heldTime = time;
            if (_timeOfDay != null)
            {
                // Windows and night lamps follow the held hour too.
                _timeOfDay.ClockOverride = time.HasValue ? AreaLookBlend.ClockMinutesFor(time.Value) : (long?)null;
                if (!Application.isPlaying && time.HasValue)
                {
                    // In Edit mode nothing runs by itself (the check tool): light the lamps now.
                    _timeOfDay.Apply(_timeOfDay.ClockOverride.Value);
                }
            }

            ApplyNow();
            return true;
        }

        /// <summary>Back to the clock and the party's area.</summary>
        public void Release()
        {
            _heldTime = null;
            _heldLook = false;
            if (_timeOfDay != null)
            {
                _timeOfDay.ClockOverride = null;
            }

            if (_prepared)
            {
                ApplyNow();
            }
        }

        /// <summary>Sets the whole look this instant (also in Edit mode, where nothing else runs).</summary>
        public void ApplyNow()
        {
            Prepare();
            if (_prepared)
            {
                CacheRows();
                Apply(ClockMinutes(), true);
            }
        }

        /// <summary>Takes the look off again (the check tool, after its pictures in Edit mode). Switching the component off does the same.</summary>
        public void Stop() => Unprepare();

        private static long ClockMinutes() => GameSession.PartyForScene()?.Clock.Minutes ?? RoutineWalker.NoClockMinutes;

        // ---- Set-up ----

        private void Prepare()
        {
            if (_prepared || looks == null || looks.Entries.Length == 0)
            {
                return;
            }

            _transition = new AreaLookTransition(looks.Entries.Length);
            _areaSeen = false;
            // Only this scene's own: another scene may still be loaded beside it for a moment.
            _exploration = InScene(FindAnyObjectByType<ExplorationController>());
            _timeOfDay = InScene(FindAnyObjectByType<TimeOfDayLighting>());
            _camera = InScene(Camera.main);
            _key = keyLight != null ? keyLight : BrightestDirectional();
            _shadowOwner = _key;
            CollectLocalLights();
            BuildVolumes();
            CacheRows();
            if (_timeOfDay != null)
            {
                // It keeps lighting the windows and lamps by the clock; the sun, sky and fog are this component's now.
                _timeOfDay.LookDriven = true;
            }

            if (_camera != null)
            {
                _camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            _prepared = true;
        }

        /// <summary>The look of the smallest area zone around the camera rig's ground point, or -1.</summary>
        private int AreaAtCamera()
        {
            var rig = InScene(FindAnyObjectByType<Crpg.Unity.Movement.IsometricCameraRig>());
            if (rig == null)
            {
                return -1;
            }

            var at = rig.transform.position + new Vector3(0f, 1f, 0f);
            AreaZone best = null;
            foreach (var zone in FindObjectsByType<AreaZone>(FindObjectsInactive.Exclude))
            {
                if (zone.gameObject.scene == gameObject.scene && zone.Contains(at) && (best == null || zone.Volume < best.Volume))
                {
                    best = zone;
                }
            }

            return best != null ? looks.IndexForArea(best.AreaId) : -1;
        }

        private T InScene<T>(T found) where T : Component => found != null && found.gameObject.scene == gameObject.scene ? found : null;

        private void Unprepare()
        {
            if (!_prepared)
            {
                return;
            }

            _prepared = false;
            if (_shadowOwner == _key)
            {
                _shadowOwner = null;
            }

            foreach (var volume in _silenced)
            {
                if (volume != null)
                {
                    volume.enabled = true;
                }
            }

            _silenced.Clear();
            foreach (var local in _locals)
            {
                if (local.Flicker != null)
                {
                    local.Flicker.Scale = 1f;
                }

                if (local.Light != null && (local.Flicker == null || !Application.isPlaying))
                {
                    local.Light.intensity = local.Base;
                }
            }

            _locals.Clear();
            if (_timeOfDay != null)
            {
                _timeOfDay.LookDriven = false;
                _timeOfDay.ClockOverride = null;
            }

            if (_volumeRoot != null)
            {
                if (_exposureVolume != null && _exposureVolume.sharedProfile != null)
                {
                    Discard(_exposureVolume.sharedProfile);
                }

                Discard(_volumeRoot);
            }

            _volumes.Clear();
            _layerVolumes.Clear();
            _profiles.Clear();
            _heldTime = null;
            _heldLook = false;
            Shader.SetGlobalFloat(RimId, 0f);
        }

        private static void Discard(Object thing)
        {
            if (Application.isPlaying)
            {
                Destroy(thing);
            }
            else
            {
                DestroyImmediate(thing);
            }
        }

        private Light BrightestDirectional()
        {
            if (RenderSettings.sun != null && RenderSettings.sun.gameObject.scene == gameObject.scene)
            {
                return RenderSettings.sun;
            }

            Light best = null;
            foreach (var light in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (light.type == LightType.Directional && light.gameObject.scene == gameObject.scene && (best == null || light.intensity > best.intensity))
                {
                    best = light;
                }
            }

            return best;
        }

        /// <summary>
        /// The scene's own lamps, torches, windows and ward-lights (not lights made later: held torches and spell
        /// effects keep their own strength). Warm and cool are told apart by colour.
        /// </summary>
        private void CollectLocalLights()
        {
            _locals.Clear();
            foreach (var light in FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                // Violet belongs to the Touched alone: a look never makes it stronger or weaker.
                if (light.type == LightType.Directional || light.gameObject.scene != gameObject.scene || IsViolet(light.color))
                {
                    continue;
                }

                _locals.Add(new LocalLight
                {
                    Light = light,
                    Flicker = light.GetComponent<LightFlicker>(),
                    Base = light.intensity,
                    Warm = IsWarm(light.color),
                });
            }
        }

        /// <summary>Firelight is redder than it is blue; ward-light is not.</summary>
        public static bool IsWarm(Color colour) => colour.r > colour.b * 1.1f;

        /// <summary>Red and blue both well above green: the Touched's violet (the mine builder's WardViolet is 0.62, 0.35, 1).</summary>
        public static bool IsViolet(Color colour) => colour.r > colour.g * 1.2f && colour.b > colour.g * 1.3f;

        /// <summary>
        /// One global volume per profile the scene's looks use, stacked in a fixed order, plus one on top that carries
        /// only the exposure. The scene's older global volumes are switched off while this component is on.
        /// </summary>
        private void BuildVolumes()
        {
            foreach (var volume in FindObjectsByType<Volume>(FindObjectsInactive.Exclude))
            {
                if (volume.isGlobal && volume.enabled && volume.gameObject.scene == gameObject.scene)
                {
                    volume.enabled = false;
                    _silenced.Add(volume);
                }
            }

            // Never saved into a scene from Edit mode. In play they are plain objects: Unity's searches skip DontSave
            // objects, and the options' brightness volume must find the exposure volume.
            _volumeRoot = new GameObject("Area Look Volumes") { hideFlags = VolumeFlags };
            _volumeRoot.transform.SetParent(transform, false);
            _profiles.Clear();
            _volumes.Clear();
            foreach (var entry in looks.Entries)
            {
                for (var t = 0; t < 3 && entry?.Look != null; t++)
                {
                    var profile = entry.Look.Light((LookTime)t).Profile;
                    if (profile != null && !_profiles.Contains(profile))
                    {
                        _profiles.Add(profile);
                        _volumes.Add(AddVolume(profile.name, VolumePriority + _profiles.Count, profile));
                    }
                }
            }

            _profileShares = new float[_profiles.Count];
            // QB-5: the air's grades (mist, overcast, rain) lie over the area grades, weighted by how much of each shows.
            _layerVolumes.Clear();
            var layers = looks.LayerProfiles;
            for (var i = 0; i < Atmosphere.Layers.Length; i++)
            {
                var profile = layers != null && i < layers.Length ? layers[i] : null;
                var volume = profile != null ? AddVolume(profile.name, VolumePriority + 40f + i, profile) : null;
                if (volume != null)
                {
                    volume.weight = 0f;
                    volume.enabled = false;
                }

                _layerVolumes.Add(volume);
            }

            var exposureProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            exposureProfile.name = "Area Look Exposure (runtime)";
            exposureProfile.hideFlags = HideFlags.DontSave;
            _exposure = exposureProfile.Add<ColorAdjustments>(false);
            _exposure.postExposure.Override(0f);
            // Above the grades, so the options' brightness volume reads the scene's exposure from this one.
            _exposureVolume = AddVolume("Exposure", VolumePriority + 60f, exposureProfile);
        }

        private Volume AddVolume(string name, float priority, VolumeProfile profile)
        {
            var go = new GameObject("Look Volume " + name) { hideFlags = VolumeFlags };
            go.transform.SetParent(_volumeRoot.transform, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = priority;
            volume.sharedProfile = profile;
            return volume;
        }

        /// <summary>Each look's three rows of numbers, and which volume each uses.</summary>
        private void CacheRows()
        {
            var count = looks.Entries.Length * 3;
            if (_rows == null || _rows.Length != count)
            {
                _rows = new float[count][];
                _profileOf = new int[count];
            }

            for (var i = 0; i < count; i++)
            {
                var look = looks.Entries[i / 3]?.Look;
                var light = look != null ? look.Light((LookTime)(i % 3)) : null;
                _rows[i] = light?.ToRow();
                _profileOf[i] = light != null ? _profiles.IndexOf(light.Profile) : -1;
            }
        }

        // ---- The look itself ----

        private void Apply(long clockMinutes, bool instant)
        {
            _appliedMinute = clockMinutes;
            var shares = _transition.Shares;
            var weights = new float[_rows.Length];
            System.Array.Clear(_profileShares, 0, _profileShares.Length);
            for (var i = 0; i < shares.Length; i++)
            {
                var look = looks.Entries[i]?.Look;
                if (shares[i] <= 0f || look == null)
                {
                    continue;
                }

                var times = _heldTime.HasValue ? AreaLookBlend.TimeWeights(_heldTime.Value)
                    : look.FollowsClock ? AreaLookBlend.TimeWeights(clockMinutes)
                    : AreaLookBlend.TimeWeights(look.FixedTime);
                for (var t = 0; t < 3; t++)
                {
                    var index = (i * 3) + t;
                    weights[index] = shares[i] * times[t];
                    if (_profileOf[index] >= 0)
                    {
                        _profileShares[_profileOf[index]] += weights[index];
                    }
                }
            }

            var mixed = AreaLookBlend.Mix(_rows, weights);
            if (mixed == null)
            {
                return;
            }

            // QB-5: the air over the look: morning mist where the look follows the clock, and the weather's grey sky or rain.
            var onClock = 0f;
            for (var i = 0; i < shares.Length; i++)
            {
                if (shares[i] > 0f && looks.Entries[i]?.Look != null && looks.Entries[i].Look.FollowsClock)
                {
                    onClock += shares[i];
                }
            }

            var mistClock = _heldTime.HasValue ? AreaLookBlend.ClockMinutesFor(_heldTime.Value) : clockMinutes;
            // Only this scene's own weather director, and only while it runs (a scene left loaded by an earlier one
            // keeps its director, and its weather, until it is switched off).
            var weather = Application.isPlaying ? InScene(WeatherDirector.Instance) : null;
            if (weather != null && !weather.isActiveAndEnabled)
            {
                weather = null;
            }

            var layerWeights = Atmosphere.Weights(onClock, mistClock, weather != null ? weather.CloudAmount : 0f, weather != null ? weather.RainAmount : 0f);
            CurrentLayers = layerWeights;
            if (mixed.Length >= Atmosphere.MinRowLength)
            {
                mixed = Atmosphere.ApplyAll(mixed, layerWeights);
            }

            for (var i = 0; i < _layerVolumes.Count; i++)
            {
                if (_layerVolumes[i] != null)
                {
                    _layerVolumes[i].weight = layerWeights[i];
                    _layerVolumes[i].enabled = layerWeights[i] > 0.001f;
                }
            }

            var light = AreaLookLight.FromRow(mixed);
            var followsClock = !_heldTime.HasValue && Enumerable.Range(0, shares.Length).Any(i => shares[i] > 0f && looks.Entries[i]?.Look != null && looks.Entries[i].Look.FollowsClock);
            if (followsClock && Application.isPlaying && Crpg.Unity.World.NatureDirector.Instance != null)
            {
                // FF-1: the sun crosses the sky by the clock, and the moon's phase sets the night's light.
                Crpg.Unity.World.NatureDirector.AdjustLight(light, clockMinutes);
            }

            Current = light;
            var stack = AreaLookBlend.StackWeights(_profileShares);
            for (var i = 0; i < _volumes.Count; i++)
            {
                _volumes[i].weight = stack[i];
                _volumes[i].enabled = stack[i] > 0f;
            }

            _exposure.postExposure.Override(light.Exposure);
            if (float.IsNaN(_sentExposure) || Mathf.Abs(light.Exposure - _sentExposure) > 0.01f)
            {
                _sentExposure = light.Exposure;
                if (Application.isPlaying && !Mathf.Approximately(BrightnessVolume.Offset, 0f))
                {
                    // The player's brightness is an offset on the scene's exposure, read when it is set: have it read again.
                    BrightnessVolume.Apply(BrightnessVolume.Offset);
                }
            }

            if (_key != null)
            {
                _key.color = light.KeyColor;
                _key.shadowStrength = Mathf.Clamp01(light.ShadowStrength);
                _key.transform.rotation = Quaternion.Euler(light.KeyPitch, light.KeyYaw, 0f);
            }

            RenderSettings.fogColor = light.FogColor;
            RenderSettings.fogStartDistance = light.FogStart;
            RenderSettings.fogEndDistance = Mathf.Max(light.FogStart + 1f, light.FogEnd);
            RenderSettings.reflectionIntensity = Mathf.Clamp01(light.Reflections);
            if (_camera != null && _camera.clearFlags == CameraClearFlags.SolidColor)
            {
                // The far ground fades into the fog's colour, never into a different one.
                _camera.backgroundColor = light.FogColor;
            }

            var explored = Application.isPlaying && _exploration != null && _exploration.isActiveAndEnabled;
            if (explored)
            {
                // The exploration controller owns the final brightness: it darkens dim places and darkness from this base.
                _exploration.SetBaseLighting(light.KeyIntensity, light.Sky, light.Equator, light.Ground);
            }

            if (!explored || instant)
            {
                if (_key != null)
                {
                    _key.intensity = light.KeyIntensity;
                }

                RenderSettings.ambientSkyColor = light.Sky;
                RenderSettings.ambientEquatorColor = light.Equator;
                RenderSettings.ambientGroundColor = light.Ground;
            }

            foreach (var local in _locals)
            {
                var scale = local.Warm ? light.WarmLights : light.CoolLights;
                if (local.Flicker != null && Application.isPlaying)
                {
                    // The flicker sets the light every frame from its own base: it is told the scale.
                    local.Flicker.Scale = scale;
                }
                else if (local.Light != null)
                {
                    local.Light.intensity = local.Base * scale;
                }
            }

            Shader.SetGlobalFloat(RimId, light.FigureRim);
        }
    }
}
