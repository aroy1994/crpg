using Crpg.Game.Exploration;
using Crpg.Unity.Exploration;
using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// V-1: an outdoor scene's light follows the party clock. The scene is built at dusk; this blends to a clear
    /// midday and a blue moonlit night (<see cref="TimeOfDay.Daylight"/> and <see cref="TimeOfDay.Twilight"/>), and
    /// lights windows and night lamps from dusk to dawn. It sets the exploration controller's base light, so dim places
    /// and darkness still darken on top of it. The rules' light levels don't change.
    /// </summary>
    public sealed class TimeOfDayLighting : MonoBehaviour
    {
        [Header("Midday")]
        [SerializeField] private Color daySun = new Color(1f, 0.95f, 0.85f);
        [SerializeField] private float daySunIntensity = 1.5f;
        [SerializeField] private float daySunPitch = 55f;
        [SerializeField] private Color daySky = new Color(0.62f, 0.68f, 0.78f);
        [SerializeField] private Color dayEquator = new Color(0.5f, 0.5f, 0.46f);
        [SerializeField] private Color dayGround = new Color(0.3f, 0.27f, 0.22f);
        [SerializeField] private Color dayFog = new Color(0.62f, 0.66f, 0.7f);

        [Header("Night")]
        [SerializeField] private Color nightSun = new Color(0.55f, 0.65f, 0.95f);
        // Z-4 (R5-20, owner D5): night stays night (blue, moonlit), but its darkest level is lifted so buildings, people
        // and the ground stay readable: a stronger moon and about half again as much sky fill (was 0.38 and
        // sky 0.2/0.24/0.38, equator 0.14/0.15/0.22, ground 0.07/0.07/0.1, fog 0.1/0.12/0.2).
        [SerializeField] private float nightSunIntensity = 0.62f;
        [SerializeField] private float nightSunPitch = 40f;
        [SerializeField] private Color nightSky = new Color(0.31f, 0.37f, 0.54f);
        [SerializeField] private Color nightEquator = new Color(0.25f, 0.27f, 0.37f);
        [SerializeField] private Color nightGround = new Color(0.15f, 0.15f, 0.2f);
        [SerializeField] private Color nightFog = new Color(0.14f, 0.17f, 0.26f);

        [SerializeField, Tooltip("Turned on from dusk to dawn: window glows, night-only lamps.")]
        private GameObject[] lampsLit = new GameObject[0];

        private Light _sun;
        private ExplorationController _exploration;
        private Color _duskSun, _duskSky, _duskEquator, _duskGround, _duskFog;
        private float _duskIntensity, _duskPitch, _yaw;
        private bool? _lit;

        public GameObject[] LampsLit { get => lampsLit; set => lampsLit = value; }

        /// <summary>
        /// CC-2: true while an area look lights the scene (AreaLookDirector). This component then only lights the
        /// windows and night lamps by the clock and reports the daylight; the sun, sky and fog are the look's.
        /// </summary>
        public bool LookDriven { get; set; }

        /// <summary>CC-2: an hour to show instead of the party clock's (screenshots); null follows the clock.</summary>
        public long? ClockOverride { get; set; }

        /// <summary>The blend now (0 night, 1 midday), for tests and screenshots.</summary>
        public float Daylight { get; private set; }

        private void Awake()
        {
            // The scene as built is the dusk look.
            _sun = RenderSettings.sun != null ? RenderSettings.sun : FindAnyObjectByType<Light>();
            if (_sun != null && _sun.type != LightType.Directional)
            {
                _sun = null;
                foreach (var light in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                {
                    if (light.type == LightType.Directional)
                    {
                        _sun = light;
                        break;
                    }
                }
            }

            if (_sun != null)
            {
                _duskSun = _sun.color;
                _duskIntensity = _sun.intensity;
                var angles = _sun.transform.eulerAngles;
                _duskPitch = angles.x;
                _yaw = angles.y;
            }

            _duskSky = RenderSettings.ambientSkyColor;
            _duskEquator = RenderSettings.ambientEquatorColor;
            _duskGround = RenderSettings.ambientGroundColor;
            _duskFog = RenderSettings.fogColor;
            _exploration = FindAnyObjectByType<ExplorationController>();
        }

        private void Update() => Apply(ClockOverride ?? GameSession.PartyForScene()?.Clock.Minutes ?? RoutineWalker.NoClockMinutes);

        /// <summary>Lights the scene for a time of day (public for screenshots and tests).</summary>
        public void Apply(long clockMinutes)
        {
            var daylight = (float)TimeOfDay.Daylight(clockMinutes);
            var twilight = (float)TimeOfDay.Twilight(clockMinutes);
            Daylight = daylight;
            if (LookDriven)
            {
                LightLamps(clockMinutes);
                return;
            }

            Color Blend(Color night, Color day, Color dusk) => Color.Lerp(Color.Lerp(night, day, daylight), dusk, twilight);
            float Mix(float night, float day, float dusk) => Mathf.Lerp(Mathf.Lerp(night, day, daylight), dusk, twilight);

            var sky = Blend(nightSky, daySky, _duskSky);
            var equator = Blend(nightEquator, dayEquator, _duskEquator);
            var ground = Blend(nightGround, dayGround, _duskGround);
            var intensity = Mix(nightSunIntensity, daySunIntensity, _duskIntensity);
            if (_sun != null)
            {
                _sun.color = Blend(nightSun, daySun, _duskSun);
                _sun.transform.rotation = Quaternion.Euler(Mix(nightSunPitch, daySunPitch, _duskPitch), _yaw, 0f);
            }

            RenderSettings.fogColor = Blend(nightFog, dayFog, _duskFog);
            if (_exploration != null)
            {
                _exploration.SetBaseLighting(intensity, sky, equator, ground);
            }
            else
            {
                if (_sun != null)
                {
                    _sun.intensity = intensity;
                }

                RenderSettings.ambientSkyColor = sky;
                RenderSettings.ambientEquatorColor = equator;
                RenderSettings.ambientGroundColor = ground;
            }

            LightLamps(clockMinutes);
        }

        private long _litMinute = long.MinValue;

        private void LightLamps(long clockMinutes)
        {
            // FF-1: each household's windows light as it comes home and go dark at its bedtime (by the building's name).
            // Checked once a clock minute.
            if (clockMinutes == _litMinute)
            {
                return;
            }

            _litMinute = clockMinutes;
            _lit = TimeOfDay.LampsLit(clockMinutes);
            foreach (var lamp in lampsLit)
            {
                if (lamp != null)
                {
                    var on = Crpg.Game.World.Nature.WindowLit(lamp.name, clockMinutes);
                    if (lamp.activeSelf != on)
                    {
                        lamp.SetActive(on);
                    }
                }
            }
        }
    }
}
