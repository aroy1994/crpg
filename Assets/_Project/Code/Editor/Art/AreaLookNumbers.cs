using Crpg.Game.Exploration;
using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// CC-2: every number of the area looks, in one place ("Art Direction" section 5). Change a number here, then run
    /// CRPG > Art > Build Area Looks: the profiles and look assets are rewritten from this table (the scenes hold only
    /// a reference, so they need no rebuild). Then CRPG > Art > Check Area Looks measures how bright each came out.
    /// Colours are linear red, green, blue. Nothing here is a rules number: light levels come from areas and zones.
    /// </summary>
    internal static class AreaLookNumbers
    {
        // ---- Grades (one Volume profile each) ----

        internal sealed class Grade
        {
            public string Name;
            public Color Filter = Color.white;
            public float Temperature, Tint, Contrast, Saturation;

            /// <summary>Tint of the darks and how far they are lifted off black (URP "lift": r, g, b, offset).</summary>
            public Vector4 Lift = new Vector4(1f, 1f, 1f, 0f);

            public float BloomThreshold = 1.1f, BloomIntensity = 0.3f, BloomScatter = 0.6f;
            public Color BloomTint = Color.white;
            public float Vignette = 0.2f;
        }

        private static Grade G(string name, Color filter, float temperature, float tint, float contrast, float saturation,
            float bloomThreshold, float bloomIntensity, float bloomScatter, float vignette)
        {
            return new Grade
            {
                Name = name, Filter = filter, Temperature = temperature, Tint = tint, Contrast = contrast, Saturation = saturation,
                BloomThreshold = bloomThreshold, BloomIntensity = bloomIntensity, BloomScatter = bloomScatter, Vignette = vignette,
            };
        }

        /// <summary>Vignette smoothness, the same everywhere: a wide, soft falloff that never reads as a frame.</summary>
        public const float VignetteSmoothness = 0.45f;

        /// <summary>
        /// The grades. Bloom thresholds sit at or above 1, so only things brighter than a sunlit white wall bloom:
        /// flames, lamp glass, ward-light, spells. Saturation stays near zero or a little above (the look test's
        /// colours came out muddy), contrast is modest, and nothing has film grain or chromatic aberration.
        /// </summary>
        public static readonly Grade[] Grades =
        {
            //  name             filter                          temp  tint  contr  sat   bloom thr/int/scatter  vignette
            G("OldDell_Day",    new Color(1f, 0.985f, 0.95f),      6f,   0f,   8f,   6f,  1.15f, 0.25f, 0.6f,   0.18f),
            G("OldDell_Dusk",   new Color(1f, 0.95f, 0.88f),      12f,   0f,  10f,   4f,  1.1f,  0.45f, 0.65f,  0.22f),
            G("Diggings_Day",   new Color(1f, 0.98f, 0.94f),       2f,   0f,  14f,  -2f,  1.15f, 0.2f,  0.6f,   0.2f),
            G("Diggings_Dusk",  new Color(1f, 0.94f, 0.86f),      10f,   0f,  14f,   0f,  1.1f,  0.5f,  0.65f,  0.24f),
            new Grade
            {
                // Night in town: deep blue-grey with warm windows. The darks are lifted a little and tinted blue, so
                // the night never falls to black; a touch more saturation keeps the orange of windows against the blue.
                Name = "Town_Night", Filter = new Color(0.9f, 0.95f, 1f), Temperature = -12f, Contrast = 6f, Saturation = 4f,
                Lift = new Vector4(0.97f, 1f, 1.07f, 0.02f), BloomThreshold = 1f, BloomIntensity = 0.6f, BloomScatter = 0.7f, Vignette = 0.26f,
            },
            G("Road_Day",       new Color(0.97f, 0.98f, 1f),      -2f,   0f,   4f,   2f,  1.2f,  0.15f, 0.6f,   0.2f),
            G("Road_Dusk",      new Color(1f, 0.93f, 0.86f),       8f,   0f,   8f,   2f,  1.1f,  0.4f,  0.65f,  0.26f),
            G("Mine_Upper",     new Color(1f, 0.96f, 0.9f),        8f,   0f,  10f,  -4f,  1f,    0.55f, 0.7f,   0.3f),
            G("Mine_Deep",      new Color(0.94f, 0.98f, 1f),      -6f,   0f,  10f,  -8f,  1f,    0.5f,  0.7f,   0.32f),
            new Grade
            {
                // The Breach: cold blue-white. The tint leans to green, never to magenta, so the grade itself cannot
                // turn the place violet: violet comes only from the Touched's own lights and frost.
                Name = "Breach", Filter = new Color(0.92f, 0.98f, 1f), Temperature = -14f, Tint = -6f, Contrast = 12f, Saturation = -6f,
                BloomThreshold = 0.95f, BloomIntensity = 0.7f, BloomScatter = 0.75f, BloomTint = new Color(0.85f, 0.93f, 1f), Vignette = 0.3f,
            },
            G("Chapel",         new Color(1f, 0.97f, 0.9f),       10f,   0f,   4f,   0f,  1f,    0.6f,  0.75f,  0.28f),
            // DD-1: the Lucky Strike inside: firelight warm, a little bloom on the flames, a soft vignette.
            G("Tavern",         new Color(1f, 0.93f, 0.84f),      16f,   0f,   6f,   4f,  1f,    0.55f, 0.75f,  0.3f),
            G("Gate",           new Color(1f, 0.95f, 0.88f),       8f,   0f,  10f,   0f,  1.05f, 0.5f,  0.65f,  0.28f),
            G("Title",          new Color(1f, 0.96f, 0.9f),        6f,   0f,   8f,  -4f,  1f,    0.5f,  0.7f,   0.35f),
            G("Studio",         Color.white,                       0f,   0f,   4f,   0f,  1.2f,  0.15f, 0.6f,   0.15f),
        };

        // ---- Lights ----
        //
        // Fog is linear and measured from the camera, which sits 8 (closest zoom) to 40 (farthest) metres from the party:
        // a fog that starts at 24 leaves the party clear at the usual zoom of 20 and hazes only the far ground.

        internal sealed class LightRow
        {
            public Color Key, Sky, Equator, Ground, Fog;
            public float Intensity, Pitch, Yaw, Shadow, Reflections, FogStart, FogEnd, Exposure, Warm, Cool, Rim;
            public string Grade;
        }

        internal sealed class Look
        {
            public string Id;
            public bool FollowsClock;
            public LookTime FixedTime;
            public LightRow Day, Dusk, Night;
        }

        private static LightRow L(Color key, float intensity, float pitch, float yaw, float shadow, Color sky, Color equator, Color ground,
            float reflections, Color fog, float fogStart, float fogEnd, float exposure, float warm, float cool, float rim, string grade)
        {
            return new LightRow
            {
                Key = key, Intensity = intensity, Pitch = pitch, Yaw = yaw, Shadow = shadow, Sky = sky, Equator = equator, Ground = ground,
                Reflections = reflections, Fog = fog, FogStart = fogStart, FogEnd = fogEnd, Exposure = exposure, Warm = warm, Cool = cool, Rim = rim, Grade = grade,
            };
        }

        private static Color C(float r, float g, float b) => new Color(r, g, b);

        /// <summary>The town's sun direction since the first build (GreyboxBuilder.BuildSilverdell); both town looks share it, so shadows don't swing when the party crosses from one to the other.</summary>
        private const float TownYaw = -55f;

        private const float RoadYaw = -40f;

        /// <summary>The moon over the town, bright enough to read the ground (owner, 2026-12-12): above Batch 8's readable night (0.62).</summary>
        private static readonly Color Moon = C(0.56f, 0.67f, 0.96f);

        private static Look Fixed(string id, LightRow row) => new Look { Id = id, FollowsClock = false, FixedTime = LookTime.Day, Day = row, Dusk = row, Night = row };

        public static readonly Look[] Looks =
        {
            new Look
            {
                // Old Dell: late golden sun, warm windows at dusk, a thin warm haze.
                Id = "old-dell", FollowsClock = true,
                //       key colour            int    pitch yaw      shadow sky                     equator                 ground                  refl  fog colour              start end   exp    warm   cool rim   grade
                Day =   L(C(1f, 0.92f, 0.76f), 1.45f, 44f, TownYaw, 0.8f,  C(0.6f, 0.66f, 0.76f),  C(0.5f, 0.49f, 0.44f),  C(0.3f, 0.27f, 0.22f),  0.5f, C(0.74f, 0.72f, 0.66f), 30f, 260f, 0.2f,  1f,    1f,  0.2f, "OldDell_Day"),
                Dusk =  L(C(1f, 0.74f, 0.48f), 1.3f,  20f, TownYaw, 0.85f, C(0.48f, 0.5f, 0.64f),  C(0.42f, 0.37f, 0.36f), C(0.22f, 0.19f, 0.17f), 0.4f, C(0.56f, 0.44f, 0.38f), 26f, 200f, 0.25f, 1.25f, 1f,  0.3f, "OldDell_Dusk"),
                Night = L(Moon,                0.72f, 42f, TownYaw, 0.65f, C(0.34f, 0.42f, 0.62f), C(0.27f, 0.3f, 0.42f),  C(0.17f, 0.18f, 0.24f), 0.25f, C(0.15f, 0.19f, 0.29f), 22f, 150f, 0.3f,  1.5f,  1f,  0.5f, "Town_Night"),
            },
            new Look
            {
                // The Diggings: harsher light and harder shadows on raw timber and mud; dust by day, smoke at night, lanterns.
                Id = "diggings", FollowsClock = true,
                Day =   L(C(1f, 0.95f, 0.84f), 1.6f,  44f, TownYaw, 0.95f, C(0.58f, 0.63f, 0.72f), C(0.5f, 0.48f, 0.43f),  C(0.32f, 0.28f, 0.23f), 0.4f, C(0.72f, 0.67f, 0.58f), 26f, 210f, 0.15f, 1f,    1f,  0.2f, "Diggings_Day"),
                Dusk =  L(C(1f, 0.7f, 0.44f),  1.35f, 20f, TownYaw, 0.95f, C(0.44f, 0.46f, 0.6f),  C(0.4f, 0.35f, 0.33f),  C(0.22f, 0.19f, 0.16f), 0.35f, C(0.52f, 0.4f, 0.33f),  24f, 180f, 0.25f, 1.3f,  1f,  0.3f, "Diggings_Dusk"),
                Night = L(Moon,                0.7f,  42f, TownYaw, 0.7f,  C(0.33f, 0.4f, 0.6f),   C(0.26f, 0.29f, 0.4f),  C(0.17f, 0.17f, 0.22f), 0.2f, C(0.17f, 0.19f, 0.26f), 20f, 130f, 0.3f,  1.6f,  1f,  0.5f, "Town_Night"),
            },
            new Look
            {
                // The road and the woods' edge: soft overcast, ground mist. The Burnt Mill is always at dusk (its story hour).
                Id = "road", FollowsClock = false, FixedTime = LookTime.Dusk,
                Day =   L(C(0.92f, 0.93f, 0.95f), 1f, 55f, RoadYaw, 0.55f, C(0.62f, 0.65f, 0.7f),  C(0.52f, 0.52f, 0.5f),  C(0.3f, 0.28f, 0.24f),  0.4f, C(0.66f, 0.68f, 0.68f), 22f, 170f, 0.2f,  1f,    1f,  0.25f, "Road_Day"),
                Dusk =  L(C(1f, 0.68f, 0.46f), 1.15f, 26f, RoadYaw, 0.85f, C(0.46f, 0.46f, 0.58f), C(0.4f, 0.35f, 0.33f),  C(0.21f, 0.18f, 0.16f), 0.35f, C(0.46f, 0.38f, 0.36f), 20f, 140f, 0.25f, 1.2f,  1f,  0.35f, "Road_Dusk"),
                Night = L(Moon,                0.7f,  42f, RoadYaw, 0.65f, C(0.33f, 0.41f, 0.6f),  C(0.26f, 0.29f, 0.4f),  C(0.16f, 0.17f, 0.23f), 0.2f, C(0.14f, 0.18f, 0.27f), 18f, 120f, 0.3f,  1.5f,  1f,  0.5f, "Town_Night"),
            },
            // The Upper Workings: lanterns and torches carry the picture (warm pools); a faint neutral fill from above
            // gives the rock its form and the one shadow. Dust in the air. The exposure makes up for the darkness
            // dimming the exploration controller lays on top (x0.6), which stays as it is.
            Fixed("mine-upper", L(C(0.72f, 0.7f, 0.72f), 0.45f, 60f, -40f, 0.7f, C(0.34f, 0.33f, 0.36f), C(0.27f, 0.25f, 0.24f), C(0.16f, 0.14f, 0.12f), 0.15f, C(0.1f, 0.085f, 0.07f), 24f, 110f, 0.5f, 1.5f, 1f, 0.5f, "Mine_Upper")),
            // The Deep Works: the same lamps, but the fill turns cold and the air damp.
            Fixed("mine-deep", L(C(0.62f, 0.7f, 0.85f), 0.45f, 60f, -40f, 0.7f, C(0.3f, 0.34f, 0.42f), C(0.23f, 0.25f, 0.29f), C(0.13f, 0.13f, 0.14f), 0.2f, C(0.06f, 0.08f, 0.1f), 22f, 100f, 0.5f, 1.4f, 1.1f, 0.55f, "Mine_Deep")),
            // The Breach: cold blue-white ward-light; the fill is blue-green, with no violet in it anywhere.
            Fixed("breach", L(C(0.78f, 0.9f, 1f), 0.75f, 60f, -40f, 0.75f, C(0.36f, 0.44f, 0.56f), C(0.24f, 0.3f, 0.36f), C(0.12f, 0.15f, 0.16f), 0.3f, C(0.05f, 0.09f, 0.11f), 24f, 120f, 0.45f, 1f, 1.3f, 0.55f, "Breach")),
            // The chapel: the key is the one high window; candles do the rest; the fog is the incense haze.
            Fixed("chapel", L(C(1f, 0.93f, 0.8f), 0.7f, 52f, -30f, 0.8f, C(0.4f, 0.38f, 0.36f), C(0.34f, 0.3f, 0.26f), C(0.18f, 0.15f, 0.12f), 0.3f, C(0.1f, 0.085f, 0.07f), 22f, 90f, 0.3f, 1.3f, 1f, 0.3f, "Chapel")),
            // DD-1: the Lucky Strike's taproom: low firelight from the hearth and the table lamps, warm fill, a soft haze of
            // pipe smoke close in. The key barely matters (the roof shades it); the lamps do the work.
            Fixed("tavern", L(C(1f, 0.78f, 0.55f), 0.45f, 50f, TownYaw, 0.6f, C(0.36f, 0.3f, 0.26f), C(0.32f, 0.25f, 0.19f), C(0.18f, 0.13f, 0.09f), 0.2f, C(0.3f, 0.21f, 0.14f), 14f, 70f, 0.35f, 1.6f, 0.8f, 0.3f, "Tavern")),
            // The Deepdelve gate (the opening): the mine's mouth under a low red sun.
            Fixed("gate", L(C(1f, 0.64f, 0.42f), 1f, 16f, -60f, 0.9f, C(0.46f, 0.47f, 0.6f), C(0.38f, 0.34f, 0.34f), C(0.2f, 0.17f, 0.15f), 0.35f, C(0.38f, 0.31f, 0.3f), 18f, 120f, 0.25f, 1.3f, 1f, 0.4f, "Gate")),
            // The title screen's backdrop: dark and warm; the fog colour is the old menu background.
            Fixed("title", L(C(1f, 0.8f, 0.6f), 0.9f, 28f, -50f, 0.85f, C(0.3f, 0.3f, 0.36f), C(0.22f, 0.2f, 0.19f), C(0.1f, 0.09f, 0.08f), 0.3f, C(0.06f, 0.055f, 0.05f), 12f, 90f, 0.15f, 1.3f, 1f, 0.4f, "Title")),
            // Character creation's preview: the portrait studio's light (StudioLook), neutral and flattering, with the
            // scene's own cool rim light left as built. The fog colour is the old background; the figure stands well before it starts.
            Fixed("studio", L(C(1f, 0.93f, 0.84f), 1.35f, 30f, 35f, 0.7f, C(0.3f, 0.3f, 0.33f), C(0.24f, 0.23f, 0.23f), C(0.14f, 0.12f, 0.11f), 0.3f, C(0.09f, 0.08f, 0.07f), 30f, 200f, 0.1f, 1f, 1f, 0.25f, "Studio")),
        };

        // ---- Which scene shows which look ----

        internal sealed class SceneLooks
        {
            public string Scene;

            /// <summary>Asset path of the scene (story scenes are found by name).</summary>
            public string Path;

            /// <summary>Look id, then the area IDs it covers (the first look is the one the scene starts in).</summary>
            public (string look, string[] areas)[] Looks;

            /// <summary>How far the exploration controller dims the place's own light (1 bright, 0.82 dim, 0.6 darkness); the check tool measures with it.</summary>
            public float Dimmed = 1f;
        }

        private static string[] Areas(params string[] ids) => ids;

        public const float BlendSeconds = 2.5f;

        public static readonly SceneLooks[] Scenes =
        {
            new SceneLooks
            {
                Scene = SceneNames.Silverdell,
                Looks = new[]
                {
                    ("old-dell", Areas("area.silverdell-old-dell")),
                    ("diggings", Areas("area.silverdell-diggings", "area.grey-company-camp")),
                    ("tavern", Areas("area.lucky-strike")),
                },
            },
            new SceneLooks
            {
                Scene = SceneNames.Opening,
                Looks = new[] { ("gate", Areas("area.deepdelve-approach")), ("mine-upper", Areas("area.deepdelve-deep-gallery")) },
            },
            new SceneLooks { Scene = SceneNames.Chapel, Looks = new[] { ("chapel", Areas()) }, Dimmed = 0.82f },
            new SceneLooks { Scene = SceneNames.BurntMill, Looks = new[] { ("road", Areas()) }, Dimmed = 0.82f },
            new SceneLooks { Scene = SceneNames.MineUpperWorkings, Looks = new[] { ("mine-upper", Areas()) }, Dimmed = 0.6f },
            new SceneLooks { Scene = SceneNames.MineDeepWorks, Looks = new[] { ("mine-deep", Areas()) }, Dimmed = 0.6f },
            new SceneLooks { Scene = SceneNames.MineBreach, Looks = new[] { ("breach", Areas()) }, Dimmed = 0.6f },
            new SceneLooks { Scene = SceneNames.MainMenu, Path = MenuScenesBuilder.MainMenuPath, Looks = new[] { ("title", Areas()) } },
            new SceneLooks { Scene = SceneNames.CharacterCreation, Path = MenuScenesBuilder.CreationPath, Looks = new[] { ("studio", Areas()) } },
        };

        // ---- Ambient occlusion (a renderer feature on Assets/Settings/PC_Renderer.asset, not a Volume) ----

        public const float OcclusionIntensity = 0.9f;
        public const float OcclusionRadius = 0.4f;
        public const float OcclusionDirectLighting = 0.3f;
        public const float OcclusionFalloff = 80f;
    }
}
