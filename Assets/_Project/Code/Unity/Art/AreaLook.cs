using System;
using Crpg.Game.Exploration;
using UnityEngine;
using UnityEngine.Rendering;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// CC-2: how a place is lit at one time of day: the key light (sun, moon, or the dim fill of a place with no sky),
    /// the sky fill, the depth fog, the exposure, how strongly lamps and ward-lights burn, how strongly figures are
    /// rimmed, and the post-processing profile (colour grade, bloom, vignette). All of it is for the picture only:
    /// the rules' light levels (bright, dim, darkness) come from areas and light zones and are not touched.
    /// </summary>
    [Serializable]
    public sealed class AreaLookLight
    {
        [Header("Key light (the scene's one shadowed directional light)")]
        public Color KeyColor = Color.white;
        public float KeyIntensity = 1f;

        [Tooltip("Degrees above the horizon.")]
        public float KeyPitch = 45f;

        [Tooltip("Compass direction the light travels along.")]
        public float KeyYaw = -55f;

        [Range(0f, 1f)] public float ShadowStrength = 0.85f;

        [Header("Fill (trilight ambient)")]
        public Color Sky = Color.gray;
        public Color Equator = Color.gray;
        public Color Ground = Color.gray;

        [Tooltip("How much of the sky smooth surfaces mirror.")]
        public float Reflections = 0.4f;

        [Header("Depth fog (linear: none before Start, full at End; metres from the camera)")]
        public Color FogColor = Color.gray;
        public float FogStart = 25f;
        public float FogEnd = 200f;

        [Header("Picture")]
        [Tooltip("Post-exposure in stops, added on top of the profile's grade.")]
        public float Exposure;

        [Tooltip("Multiplies every warm local light (torches, lanterns, windows, candles).")]
        public float WarmLights = 1f;

        [Tooltip("Multiplies every cool local light (ward-light, moonlit openings).")]
        public float CoolLights = 1f;

        [Tooltip("Strength of the rim that lifts figures off the ground (shader global _CrpgFigureRim).")]
        public float FigureRim = 0.3f;

        [Tooltip("The grade, bloom and vignette for this time.")]
        public VolumeProfile Profile;

        /// <summary>The numbers of <see cref="ToRow"/>, in order.</summary>
        public const int RowLength = 26;

        /// <summary>Every number as one row, so looks can be mixed by weight (<see cref="AreaLookBlend.Mix"/>).</summary>
        public float[] ToRow() => new[]
        {
            KeyColor.r, KeyColor.g, KeyColor.b, KeyIntensity, KeyPitch, KeyYaw, ShadowStrength,
            Sky.r, Sky.g, Sky.b, Equator.r, Equator.g, Equator.b, Ground.r, Ground.g, Ground.b, Reflections,
            FogColor.r, FogColor.g, FogColor.b, FogStart, FogEnd,
            Exposure, WarmLights, CoolLights, FigureRim,
        };

        /// <summary>A light from a mixed row (it has no profile: profiles are mixed as volumes).</summary>
        public static AreaLookLight FromRow(float[] row) => new AreaLookLight
        {
            KeyColor = new Color(row[0], row[1], row[2]),
            KeyIntensity = row[3],
            KeyPitch = row[4],
            KeyYaw = row[5],
            ShadowStrength = row[6],
            Sky = new Color(row[7], row[8], row[9]),
            Equator = new Color(row[10], row[11], row[12]),
            Ground = new Color(row[13], row[14], row[15]),
            Reflections = row[16],
            FogColor = new Color(row[17], row[18], row[19]),
            FogStart = row[20],
            FogEnd = row[21],
            Exposure = row[22],
            WarmLights = row[23],
            CoolLights = row[24],
            FigureRim = row[25],
        };
    }

    /// <summary>
    /// CC-2: one place's look ("Art Direction" section 5): its light by day, at dusk and at night. A place under the
    /// sky follows the party clock; a place with no sky (the mine, the Breach, the chapel) or one the story fixes at
    /// an hour (the Burnt Mill at dusk) shows one time always. Made by CRPG > Art > Build Area Looks; tune the numbers
    /// in AreaLookNumbers.cs and rebuild, or edit the asset to try a value (a rebuild writes the table's numbers back).
    /// </summary>
    public sealed class AreaLook : ScriptableObject
    {
        [SerializeField] private string lookId = string.Empty;
        [SerializeField, Tooltip("On: day, dusk and night follow the party clock. Off: the fixed time always shows.")]
        private bool followsClock;

        [SerializeField] private LookTime fixedTime = LookTime.Day;
        [SerializeField] private AreaLookLight day = new AreaLookLight();
        [SerializeField] private AreaLookLight dusk = new AreaLookLight();
        [SerializeField] private AreaLookLight night = new AreaLookLight();

        /// <summary>A short name ("old-dell", "mine-upper"), for screenshots and logs. Not a content ID: saves never hold it.</summary>
        public string LookId
        {
            get => lookId;
            set => lookId = value;
        }

        public bool FollowsClock
        {
            get => followsClock;
            set => followsClock = value;
        }

        public LookTime FixedTime
        {
            get => fixedTime;
            set => fixedTime = value;
        }

        public AreaLookLight Light(LookTime time) => time == LookTime.Day ? day : time == LookTime.Dusk ? dusk : night;

        public void SetLight(LookTime time, AreaLookLight light)
        {
            if (time == LookTime.Day)
            {
                day = light;
            }
            else if (time == LookTime.Dusk)
            {
                dusk = light;
            }
            else
            {
                night = light;
            }
        }
    }
}
