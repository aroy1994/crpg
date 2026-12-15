using System;
using UnityEngine;

namespace Crpg.Unity.Art
{
    /// <summary>AA-3: the three times of day the look test is photographed at.</summary>
    public enum LookTestTime
    {
        Day,
        Dusk,
        Night,
    }

    /// <summary>One time of day: the sun, the sky fill, the fog and whether the lamps burn.</summary>
    [Serializable]
    public struct LookTestLightSetting
    {
        public Color SunColor;
        public float SunIntensity;

        [Tooltip("Degrees above the horizon.")]
        public float SunPitch;

        [Tooltip("Compass direction the light travels along (the game's town sun is -55).")]
        public float SunYaw;

        [Range(0f, 1f)] public float ShadowStrength;
        public Color Sky;
        public Color Equator;
        public Color Ground;
        public Color FogColor;
        public float FogDensity;

        [Tooltip("How much of the sky the smooth surfaces mirror (only the Lit materials of scene B show it).")]
        public float Reflections;

        public bool LampsLit;
    }

    /// <summary>
    /// AA-3 (first look test): lights a look-test scene for day, dusk or night. The dev scenes have no party and no
    /// clock, so the game's own <see cref="Crpg.Unity.World.TimeOfDayLighting"/> (which reads the party clock every
    /// frame) can't be told the hour; this sets the same things by hand: the sun, the three ambient colours, the fog
    /// and the lamps. All the numbers of both looks are in this file: <see cref="GameLook"/> (scene A) and
    /// <see cref="TargetLook"/> (scene B). In the editor, right-click the component for Day, Dusk and Night.
    /// </summary>
    public sealed class LookTestLight : MonoBehaviour
    {
        /// <summary>The compass direction of the town's sun in the game (GreyboxBuilder.BuildSilverdell).</summary>
        public const float TownSunYaw = -55f;

        [SerializeField] private Light sun;
        [SerializeField, Tooltip("Point lights that burn at dusk and at night.")] private Light[] lamps = new Light[0];
        [SerializeField, Tooltip("Its background takes the fog's colour, so the far ground fades into it.")] private Camera viewCamera;
        [SerializeField] private LookTestLightSetting day;
        [SerializeField] private LookTestLightSetting dusk;
        [SerializeField] private LookTestLightSetting night;
        [SerializeField, Tooltip("The time the scene shows when it starts.")] private LookTestTime startTime = LookTestTime.Dusk;

        /// <summary>The time last applied.</summary>
        public LookTestTime Current { get; private set; }

        public LookTestTime StartTime
        {
            get => startTime;
            set => startTime = value;
        }

        /// <summary>Used by the scene builder.</summary>
        public void Configure(Light sunLight, Light[] lampLights, Camera camera, LookTestLightSetting[] settings)
        {
            sun = sunLight;
            lamps = lampLights ?? new Light[0];
            viewCamera = camera;
            day = settings[(int)LookTestTime.Day];
            dusk = settings[(int)LookTestTime.Dusk];
            night = settings[(int)LookTestTime.Night];
        }

        public LookTestLightSetting SettingFor(LookTestTime time) =>
            time == LookTestTime.Day ? day : time == LookTestTime.Night ? night : dusk;

        // ---- The numbers (the only place they are kept) ----

        /// <summary>
        /// Scene A: the town's light exactly as the game has it. Day and night are TimeOfDayLighting's midday and night
        /// (V-1, Z-4); dusk is the light Silverdell is built with (U-3's ambient, AA-2's golden sun). The fog is the
        /// town's thin haze at every hour. The scene builder warns if the game's numbers have moved away from these.
        /// </summary>
        public static LookTestLightSetting[] GameLook() => new[]
        {
            // Day: a clear midday, high sun, bright sky fill.
            new LookTestLightSetting
            {
                SunColor = new Color(1f, 0.95f, 0.85f), SunIntensity = 1.5f, SunPitch = 55f, SunYaw = TownSunYaw, ShadowStrength = 1f,
                Sky = new Color(0.62f, 0.68f, 0.78f), Equator = new Color(0.5f, 0.5f, 0.46f), Ground = new Color(0.3f, 0.27f, 0.22f),
                FogColor = new Color(0.62f, 0.66f, 0.7f), FogDensity = 0.0035f, Reflections = 1f, LampsLit = false,
            },
            // Dusk: the look the town is built in.
            new LookTestLightSetting
            {
                SunColor = new Color(1f, 0.8f, 0.6f), SunIntensity = 1.15f, SunPitch = 32f, SunYaw = TownSunYaw, ShadowStrength = 1f,
                Sky = new Color(0.52f, 0.54f, 0.66f), Equator = new Color(0.4f, 0.37f, 0.38f), Ground = new Color(0.2f, 0.18f, 0.16f),
                FogColor = new Color(0.34f, 0.32f, 0.35f), FogDensity = 0.0035f, Reflections = 1f, LampsLit = true,
            },
            // Night: blue and moonlit, lifted so the ground stays readable (owner, D5).
            new LookTestLightSetting
            {
                SunColor = new Color(0.55f, 0.65f, 0.95f), SunIntensity = 0.62f, SunPitch = 40f, SunYaw = TownSunYaw, ShadowStrength = 1f,
                Sky = new Color(0.31f, 0.37f, 0.54f), Equator = new Color(0.25f, 0.27f, 0.37f), Ground = new Color(0.15f, 0.15f, 0.2f),
                FogColor = new Color(0.14f, 0.17f, 0.26f), FogDensity = 0.0035f, Reflections = 1f, LampsLit = true,
            },
        };

        /// <summary>
        /// Scene B: the target look ("Art Direction" section 5). The sun keeps the game's compass direction, so the same
        /// faces are lit in A and B; what changes is its height and colour, softer shadows, less sky fill (physically
        /// based materials need less than the painted shader to stay readable, and ambient occlusion needs room to
        /// show), and a real depth haze.
        /// </summary>
        public static LookTestLightSetting[] TargetLook() => new[]
        {
            // Day: a soft, slightly hazy sun between overcast and golden; shadows present but not hard.
            new LookTestLightSetting
            {
                SunColor = new Color(1f, 0.93f, 0.8f), SunIntensity = 1.3f, SunPitch = 50f, SunYaw = TownSunYaw, ShadowStrength = 0.8f,
                Sky = new Color(0.58f, 0.64f, 0.74f), Equator = new Color(0.46f, 0.46f, 0.43f), Ground = new Color(0.27f, 0.24f, 0.2f),
                FogColor = new Color(0.66f, 0.69f, 0.72f), FogDensity = 0.008f, Reflections = 0.6f, LampsLit = false,
            },
            // Dusk: a low warm sun and long shadows, cool fill from the sky behind; the lamps are lit.
            new LookTestLightSetting
            {
                SunColor = new Color(1f, 0.72f, 0.48f), SunIntensity = 1.25f, SunPitch = 18f, SunYaw = TownSunYaw, ShadowStrength = 0.9f,
                Sky = new Color(0.42f, 0.45f, 0.6f), Equator = new Color(0.38f, 0.33f, 0.33f), Ground = new Color(0.18f, 0.16f, 0.14f),
                FogColor = new Color(0.5f, 0.4f, 0.36f), FogDensity = 0.011f, Reflections = 0.4f, LampsLit = true,
            },
            // Night: dim cool moonlight with warm lamps carrying the scene; dark, but faces and the ground still read.
            new LookTestLightSetting
            {
                SunColor = new Color(0.55f, 0.66f, 0.95f), SunIntensity = 0.4f, SunPitch = 45f, SunYaw = TownSunYaw, ShadowStrength = 0.7f,
                Sky = new Color(0.2f, 0.25f, 0.4f), Equator = new Color(0.15f, 0.17f, 0.26f), Ground = new Color(0.09f, 0.09f, 0.13f),
                FogColor = new Color(0.08f, 0.1f, 0.17f), FogDensity = 0.012f, Reflections = 0.15f, LampsLit = true,
            },
        };

        private void OnEnable() => Apply(startTime);

        [ContextMenu("Day")]
        private void ShowDay() => Apply(LookTestTime.Day);

        [ContextMenu("Dusk")]
        private void ShowDusk() => Apply(LookTestTime.Dusk);

        [ContextMenu("Night")]
        private void ShowNight() => Apply(LookTestTime.Night);

        /// <summary>Lights the scene for a time of day.</summary>
        public void Apply(LookTestTime time)
        {
            Current = time;
            var setting = SettingFor(time);
            if (sun != null)
            {
                sun.color = setting.SunColor;
                sun.intensity = setting.SunIntensity;
                sun.shadowStrength = setting.ShadowStrength;
                sun.transform.rotation = Quaternion.Euler(setting.SunPitch, setting.SunYaw, 0f);
            }

            RenderSettings.ambientSkyColor = setting.Sky;
            RenderSettings.ambientEquatorColor = setting.Equator;
            RenderSettings.ambientGroundColor = setting.Ground;
            RenderSettings.fogColor = setting.FogColor;
            RenderSettings.fogDensity = setting.FogDensity;
            RenderSettings.reflectionIntensity = setting.Reflections;
            // The Lit materials read the ambient colours through the ambient probe: have it recomputed now.
            DynamicGI.UpdateEnvironment();

            if (viewCamera != null)
            {
                viewCamera.backgroundColor = setting.FogColor;
            }

            foreach (var lamp in lamps)
            {
                if (lamp != null)
                {
                    lamp.enabled = setting.LampsLit;
                }
            }
        }
    }
}
