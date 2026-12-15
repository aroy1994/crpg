using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Unity.Art;
using Crpg.Unity.Movement;
using Crpg.Unity.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>
    /// AA-3 (first look test, "Art Direction" section 12): the same Silverdell corner built twice as developer scenes
    /// (Scenes/Dev, never in the build). LookTest_A is the game's current look: the painted shaders with their
    /// outline, the town's lighting presets. LookTest_B is the target look: every material swapped for a physically
    /// based copy that uses the same textures, a Volume of its own, depth fog and its own copy of the render pipeline
    /// (for ambient occlusion). Nothing here is used by the game and the game's own assets are only read.
    /// No game systems are in these scenes: no party, no NavMesh, no UI. Figures stand in their idle animation.
    /// Batch mode: -executeMethod Crpg.Editor.GreyboxBuilder.BuildLookTestFromCommandLine
    /// </summary>
    public static partial class GreyboxBuilder
    {
        public const string LookTestSceneA = "Assets/_Project/Scenes/Dev/LookTest_A.unity";
        public const string LookTestSceneB = "Assets/_Project/Scenes/Dev/LookTest_B.unity";

        /// <summary>Empty objects the screenshot test points the camera at (zoom 8: the party; zoom 20: the whole corner).</summary>
        public const string LookTestNearTarget = "Look Target 8";

        public const string LookTestFarTarget = "Look Target 20";

        private const string LookTestFolder = "Assets/_Project/Art/LookTest";
        private const string LookTestMaterialFolder = LookTestFolder + "/Materials";
        private const string LookTestProfilePath = LookTestFolder + "/LookTest_B_Profile.asset";
        private const string LookTestPipelinePath = LookTestFolder + "/LookTest_B_Pipeline.asset";
        private const string LookTestRendererPath = LookTestFolder + "/LookTest_B_Renderer.asset";

        /// <summary>The game's pipeline settings on a PC (read, copied, never changed).</summary>
        private const string LookTestSourcePipeline = "Assets/Settings/PC_RPAsset.asset";

        private const string LookTestLitShader = "Universal Render Pipeline/Lit";
        private const string LookTestVertexLitShader = "Crpg/LookTest/LitVertexColor";
        private const string LookTestCharacterShader = "Crpg/Art/MaskTint";
        private const string LookTestAmbientOcclusion = "ScreenSpaceAmbientOcclusion";

        /// <summary>
        /// True: scene B has its own sun, sky fill and haze (LookTestLight.TargetLook). False: B is lit exactly as A
        /// (LookTestLight.GameLook), so the only differences are the materials and the post-processing.
        /// </summary>
        private static readonly bool LookTestTargetHasOwnLight = true;

        /// <summary>The baked masks' smoothness is used a little under full strength: fresh bakes read as wet at 1.</summary>
        private const float LookTestSmoothnessScale = 0.85f;

        /// <summary>Surfaces with no mask (characters, flat colours): matte, as cloth, skin and rough timber are.</summary>
        private const float LookTestPlainSmoothness = 0.15f;

        /// <summary>Lantern glass is made brighter than the bloom's threshold, so only lights bloom.</summary>
        private const float LookTestGlowBoost = 2f;

        // ---- The layout (x east, z north; the camera looks north-east, so "in front" is the south-west) ----

        private static readonly Rect LookTestBounds = new Rect(-20f, -20f, 40f, 40f);
        private static readonly Rect LookTestStreet = new Rect(-20f, -3f, 40f, 6f);
        private static readonly Rect LookTestCobbles = new Rect(-12f, -2.5f, 15.5f, 5f);
        private static readonly Rect LookTestMud = new Rect(1f, -8.5f, 8f, 5f);
        private static readonly Rect LookTestGateYard = new Rect(4.5f, -2.5f, 11.5f, 5f);
        private static readonly Vector3 LookTestPartySpot = new Vector3(-1.5f, 0f, -0.4f);
        private static readonly Vector3 LookTestFarFocus = new Vector3(1.5f, 0f, 1.5f);
        private static readonly Color LookTestLampColour = new Color(1f, 0.7f, 0.4f);

        [MenuItem("CRPG/Art/Build Look Test Scenes A and B (AA-3)")]
        public static void BuildLookTest()
        {
            EnsureFolder(Path.GetDirectoryName(LookTestSceneA).Replace('\\', '/'));
            EnsureFolder(LookTestMaterialFolder);
            MeshyCast.Reload();
            LookTestCheckGameLight();
            LookTestBuildScene(LookTestSceneA, false);
            LookTestBuildScene(LookTestSceneB, true);
            AssetDatabase.SaveAssets();
        }

        public static void BuildLookTestFromCommandLine()
        {
            try
            {
                BuildLookTest();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static void LookTestBuildScene(string path, bool target)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var env = Root("Environment");
            var dressing = Root("Dressing");
            var people = Root("People");
            var lights = Root("Lights");
            var sun = LookTestSun(lights);
            var camera = LookTestCameraRig();
            LookTestRenderSettings(sun);

            _townMissing = 0;
            LookTestGround(dressing, target ? "B" : "A");
            LookTestHouse(env, dressing);
            LookTestMarket(env, dressing);
            LookTestMineGate(env, dressing);
            var lamps = LookTestLamps(env, lights);
            LookTestPeople(people);
            LookTestTargets();
            if (_townMissing > 0)
            {
                // The FBX files are laptop-only (git-ignored): a checkout without them gets the ground, the stalls and the lights.
                Debug.LogWarning($"AA-3: {_townMissing} Blender pieces were not found for {path} (Art/Generated/Blender): they are left out.");
            }

            var light = lights.AddComponent<LookTestLight>();
            var ownLight = target && LookTestTargetHasOwnLight;
            light.Configure(sun, lamps.ToArray(), camera, ownLight ? LookTestLight.TargetLook() : LookTestLight.GameLook());
            if (target)
            {
                LookTestTargetMaterials();
                LookTestTargetVolume(lights);
                LookTestTargetPipeline(lights);
            }
            else
            {
                LookTestGameGrade(lights);
            }

            // Saved at dusk, the hour the town itself is built in.
            light.StartTime = LookTestTime.Dusk;
            light.Apply(LookTestTime.Dusk);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"Built {path}");
        }

        // ---- Scene core: sun, camera, render settings ----

        private static Light LookTestSun(GameObject lights)
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(lights.transform, false);
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            return sun;
        }

        /// <summary>The game's camera rig (same lens, angle and zoom code as the story scenes), with nothing to follow.</summary>
        private static Camera LookTestCameraRig()
        {
            var rigObject = new GameObject("Camera Rig");
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.SetParent(rigObject.transform, false);
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.fieldOfView = 40f;
            camera.farClipPlane = 200f;
            cameraObject.AddComponent<AudioListener>();
            // Both looks have a grade; B's bloom and vignette need it too.
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var rig = rigObject.AddComponent<IsometricCameraRig>();
            var data = new SerializedObject(rig);
            data.FindProperty("viewCamera").objectReferenceValue = camera;
            // Nobody plays here: a pointer resting at the Game view's edge must not slide a screenshot away.
            data.FindProperty("edgePanEnabled").boolValue = false;
            data.FindProperty("distance").floatValue = 20f;
            data.FindProperty("panBounds").rectValue = LookTestBounds;
            data.ApplyModifiedPropertiesWithoutUndo();
            rig.LookAt(LookTestFarFocus);
            return camera;
        }

        private static void LookTestRenderSettings(Light sun)
        {
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            // The town's fog kind (GreyboxBuilder.SetLighting); LookTestLight sets its colour and thickness per hour.
            RenderSettings.fogMode = FogMode.ExponentialSquared;
        }

        private static void LookTestTargets()
        {
            var near = new GameObject(LookTestNearTarget);
            near.transform.position = LookTestPartySpot;
            var far = new GameObject(LookTestFarTarget);
            far.transform.position = LookTestFarFocus;
        }

        /// <summary>
        /// Scene A's light is a copy of the game's numbers (LookTestLight.GameLook). This reads the game's own
        /// TimeOfDayLighting defaults and the town's dusk sun and says so when the copy has gone stale.
        /// </summary>
        private static void LookTestCheckGameLight()
        {
            var look = LookTestLight.GameLook();
            var probeObject = new GameObject("AA-3 light probe") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var data = new SerializedObject(probeObject.AddComponent<TimeOfDayLighting>());
                var stale = new List<string>();
                void Colour(string property, Color copy)
                {
                    var found = data.FindProperty(property);
                    if (found == null || (Vector4)found.colorValue != (Vector4)copy)
                    {
                        stale.Add(property);
                    }
                }

                void Number(string property, float copy)
                {
                    var found = data.FindProperty(property);
                    if (found == null || !Mathf.Approximately(found.floatValue, copy))
                    {
                        stale.Add(property);
                    }
                }

                var day = look[(int)LookTestTime.Day];
                var night = look[(int)LookTestTime.Night];
                Colour("daySun", day.SunColor);
                Number("daySunIntensity", day.SunIntensity);
                Number("daySunPitch", day.SunPitch);
                Colour("daySky", day.Sky);
                Colour("dayEquator", day.Equator);
                Colour("dayGround", day.Ground);
                Colour("dayFog", day.FogColor);
                Colour("nightSun", night.SunColor);
                Number("nightSunIntensity", night.SunIntensity);
                Number("nightSunPitch", night.SunPitch);
                Colour("nightSky", night.Sky);
                Colour("nightEquator", night.Equator);
                Colour("nightGround", night.Ground);
                Colour("nightFog", night.FogColor);
                if (TownColourPass && (Vector4)look[(int)LookTestTime.Dusk].SunColor != (Vector4)TownDuskSun)
                {
                    stale.Add("the town's dusk sun (TownDuskSun)");
                }

                if (stale.Count > 0)
                {
                    Debug.LogWarning($"AA-3: scene A's light no longer matches the game's: {string.Join(", ", stale)}. Update LookTestLight.GameLook.");
                }
            }
            finally
            {
                Object.DestroyImmediate(probeObject);
            }
        }

        // ---- The corner ----

        private static void LookTestGround(GameObject dressing, string letter)
        {
            // The town's own painted ground (vertex colours on the kit's paint material) and its cobbles.
            PaintedGround(dressing, "Ground-LookTest", LookTestBounds, 30f, LookTestGroundColour, LookTestHillLift);
            // Cobbles() makes its mesh asset anew each time: one per scene, or building B would orphan A's.
            Cobbles(dressing, "Cobbles-LookTest-" + letter, LookTestCobbles);
        }

        /// <summary>Grass as Silverdell's (the same recipe), an earth street under the cobbles, the gate's yard and a patch of churned mud.</summary>
        private static Color LookTestGroundColour(float x, float z)
        {
            var lush = Color.Lerp(new Color(0.22f, 0.29f, 0.16f), new Color(0.35f, 0.4f, 0.22f), Mathf.PerlinNoise((x * 0.08f) + 50f, (z * 0.08f) + 50f));
            var colour = Color.Lerp(lush, new Color(0.45f, 0.42f, 0.27f), Mathf.Clamp01((Mathf.PerlinNoise((x * 0.03f) + 40f, (z * 0.03f) + 50f) - 0.55f) * 3f));
            var wear = 0.88f + (0.24f * Mathf.PerlinNoise((x * 0.5f) + 50f, (z * 0.5f) + 50f));
            colour = Color.Lerp(colour, new Color(0.42f, 0.34f, 0.25f) * wear, Coverage(LookTestStreet, x, z, 1.6f));
            colour = Color.Lerp(colour, new Color(0.34f, 0.29f, 0.23f) * wear, Coverage(LookTestGateYard, x, z, 2f));
            var mud = Coverage(LookTestMud, x, z, 2.5f);
            colour = Color.Lerp(colour, new Color(0.37f, 0.3f, 0.22f) * wear, mud);
            var puddle = Mathf.Clamp01((Mathf.PerlinNoise((x * 0.35f) + 57f, (z * 0.35f) + 53f) - 0.5f) * 6f) * mud;
            colour = Color.Lerp(colour, new Color(0.19f, 0.16f, 0.13f), puddle * 0.85f);
            colour.a = 1f;
            return colour;
        }

        /// <summary>The hill the mine is cut into rises just behind the gate's frame.</summary>
        private static float LookTestHillLift(float x, float z)
        {
            var east = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(15.4f, 18.5f, x));
            var along = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-10f, -4f, z)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(10f, 4f, z));
            return east * along * 6f;
        }

        private static void LookTestHouse(GameObject env, GameObject dressing)
        {
            if (TownModel(TownHouseKit, "house_wall_plain") == null)
            {
                Debug.LogWarning("AA-3: the house kit's models aren't in this checkout (Art/Generated/Blender/house-interior): the house is left out.");
                return;
            }

            // Two bays deep, its door and a window to the south (toward the camera), as AA-2's Old Dell houses.
            TownHouse(env, "House Look Test", new Vector3(-5f, 0f, 8f), 180f,
                new[] { "house_wall_plain", "house_wall_brick" }, new[] { "house_wall_window", "house_wall_plain" });
            TownFence(env, "Look test yard", new Vector3(-13f, 0f, 5.8f), new Vector3(-9f, 0f, 5.8f), "fence_picket_panel", "fence_post");
            TownLoose(dressing, TownClutter,
                ("barrel", -6.7f, 0f, 5.5f, 0f), ("bucket", -6.1f, 0f, 5.3f, 40f), ("crate_small", -2.4f, 0f, 5.6f, 12f), ("jug_clay", -2.4f, 0.36f, 5.6f, 0f),
                ("basket_open", -1.7f, 0f, 5.4f, 0f), ("cabbage", -1.7f, 0.08f, 5.4f, 0f), ("sack_tied", -7.4f, 0f, 5.6f, 25f));
        }

        private static void LookTestMarket(GameObject env, GameObject dressing)
        {
            // Z-4's stalls (the kit's, painted by vertex colour). At yaw 0 a stall's counter faces south.
            LookTestKit(env, "stall_produce", "Market Stall 1", new Vector3(4.6f, 0f, 5f), 0f);
            LookTestKit(env, "stall_cloth", "Market Stall 2", new Vector3(8f, 0f, 5.6f), 350f);
            TownLoose(dressing, TownClutter,
                ("basket_open", 6.3f, 0f, 4.3f, 0f), ("apples_three", 6.3f, 0.1f, 4.3f, 0f), ("sack_tied", 2.8f, 0f, 4.7f, 0f), ("jar_clay_tall", 9.8f, 0f, 4.9f, 0f),
                ("basket_lidded", 6.4f, 0f, 5.1f, 30f), ("crate_small", 2.7f, 0f, 5.5f, 20f), ("cheese_wheel", 2.7f, 0.36f, 5.5f, 0f));
        }

        private static void LookTestMineGate(GameObject env, GameObject dressing)
        {
            // The track runs east into the hill; the double frame stands across it at the mouth (yaw 90: the way through runs along x).
            TownBlock(env, TownMineKit, "mine_timber_double_frame", new Vector3(14.6f, 0f, 0f), 90f);
            for (var x = 6f; x <= 14f; x += 2f)
            {
                TownPiece(dressing, TownMineKit, "mine_rail_straight", new Vector3(x, 0f, 0f), 90f);
            }

            TownPiece(dressing, TownMineKit, "mine_rail_end_stop", new Vector3(4.4f, 0f, 0f), 270f);
            // Rail tops are 0.12 m.
            TownBlock(env, TownMineKit, "mine_cart_loaded", new Vector3(9f, 0.12f, 0f), 90f);
            TownBlock(env, TownMineKit, "mine_hand_cart", new Vector3(6.2f, 0f, -4.4f), 25f);
            TownBlock(env, TownMineKit, "mine_crate_stack", new Vector3(12.4f, 0f, 2.7f), 8f);
            TownBlock(env, TownMineKit, "mine_crate_small", new Vector3(11.1f, 0f, 2.9f), 35f);
            TownPiece(dressing, TownMineKit, "mine_shoring_panel", new Vector3(15.9f, 0f, -2.6f), 270f);
            TownPiece(dressing, TownMineKit, "mine_shoring_panel", new Vector3(15.9f, 0f, 2.6f), 270f);
            TownFence(env, "Look test gate yard", new Vector3(10f, 0f, -3.4f), new Vector3(14f, 0f, -3.4f), "fence_rail_panel", "fence_post_round");
            TownLoose(dressing, TownClutter,
                ("pickaxe", 11.7f, 0f, 2f, 40f), ("shovel", 13.2f, 0f, 2.2f, 100f), ("rope_coil", 10.4f, 0f, 2.4f, 0f), ("bucket", 12f, 0f, -2.4f, 0f));

            // The dark of the mine's mouth behind the frame: the game's own material, only read (Silverdell's builder owns it).
            var dark = AssetDatabase.LoadAssetAtPath<Material>($"{AssetFolder}/Materials/Mine Mouth.mat");
            if (dark != null)
            {
                var mouth = Box(env, "Mine Mouth", new Vector3(16.5f, 1.3f, 0f), new Vector3(1.4f, 2.6f, 2.6f), dark);
                // Nothing here fades (no party to hide), and a fader would find nothing to do.
                Object.DestroyImmediate(mouth.GetComponent<Fadeable>());
            }
        }

        /// <summary>
        /// Three lantern posts, each with a warm point light at its lantern, so dusk and night have light sources (and
        /// B's bloom has something to act on). The lights are made even where the post's model is missing.
        /// </summary>
        private static List<Light> LookTestLamps(GameObject env, GameObject lights)
        {
            var lamps = new List<Light>();
            var spots = new[]
            {
                (name: "House Lamp", at: new Vector3(-1.9f, 0f, 5.2f), yaw: 180f, shadows: true),
                (name: "Market Lamp", at: new Vector3(6.3f, 0f, 6.5f), yaw: 180f, shadows: false),
                (name: "Gate Lamp", at: new Vector3(12.7f, 0f, -2.5f), yaw: 90f, shadows: false),
            };
            foreach (var (name, at, yaw, shadows) in spots)
            {
                var head = at + new Vector3(0f, 1.69f, 0f);
                var post = TownBlock(env, TownMineKit, "mine_lantern_post", at, yaw, new Vector3(0.3f, 2.4f, 0.3f));
                if (post != null)
                {
                    foreach (var renderer in post.GetComponentsInChildren<Renderer>())
                    {
                        // The light sits inside the lantern: its cage would throw a great shadow over the ground.
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                    }

                    // The lantern hangs 0.62 m out along the arm, 1.69 m up (AA-2's mine lamps): the arm's side is read
                    // from the model's outline, so this holds whichever way the import turned it.
                    var toArm = post.transform.TransformPoint(TownBounds(post).center) - at;
                    toArm.y = 0f;
                    if (toArm.sqrMagnitude > 0.0001f)
                    {
                        head += toArm.normalized * 0.62f;
                    }
                }

                lamps.Add(Glow(lights, name, head, LookTestLampColour, 9f, 2.5f, shadows));
            }

            return lamps;
        }

        private static void LookTestPeople(GameObject people)
        {
            // The party in a shallow row across the camera's view (its right is south-east), turned a little toward it.
            var right = new Vector3(0.707f, 0f, -0.707f);
            var party = new[] { ("wren-ashby", "Wren Ashby"), ("town-guard", "Hero (stand-in)"), ("aurelian-vance", "Magister Aurelian Vance"), ("tobs-underhill", "Tobs") };
            for (var i = 0; i < party.Length; i++)
            {
                LookTestFigure(people, party[i].Item1, party[i].Item2, LookTestPartySpot + (right * ((i - 1.5f) * 1.15f)), 205f);
            }

            // Lady Thorne with two townsfolk between the street and the house.
            LookTestFigure(people, "elinor-thorne", "Lady Elinor Thorne", new Vector3(-3.6f, 0f, 3.4f), 175f);
            LookTestFigure(people, "weaver", "Townswoman", new Vector3(-2.3f, 0f, 3.9f), 235f);
            LookTestFigure(people, "elder", "Townsman", new Vector3(-4.9f, 0f, 4.1f), 130f);
        }

        /// <summary>One Meshy figure standing in its idle animation; left out (with a warning) where its model isn't on this computer.</summary>
        private static void LookTestFigure(GameObject parent, string slug, string name, Vector3 at, float yaw)
        {
            var figure = MeshyCast.Spawn(slug);
            if (figure == null)
            {
                Debug.LogWarning($"AA-3: the Meshy model '{slug}' isn't built on this computer: {name} is left out.");
                return;
            }

            figure.name = name;
            figure.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            figure.transform.SetParent(parent.transform, true);
            var animator = figure.GetComponent<Animator>();
            if (animator != null)
            {
                // A figure at the frame's edge must not be caught unposed.
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
        }

        /// <summary>A kit prefab, or nothing (with a warning) where the kit hasn't been built.</summary>
        private static GameObject LookTestKit(GameObject parent, string kitName, string name, Vector3 at, float yaw)
        {
            try
            {
                return Kit(parent, kitName, name, at, yaw);
            }
            catch (InvalidOperationException e)
            {
                Debug.LogWarning($"AA-3: {name} is left out. {e.Message}");
                return null;
            }
        }

        // ---- A: the game's grade ----

        private static void LookTestGameGrade(GameObject lights)
        {
            // The town preset, and over it AA-2's Silverdell colour (only read here: Silverdell's builder owns both).
            Grade(lights, ArtLookTestBuilder.TownProfilePath);
            var colour = AssetDatabase.LoadAssetAtPath<VolumeProfile>(TownGradePath);
            if (!TownColourPass || colour == null)
            {
                return;
            }

            var volume = new GameObject("Grade AA-2 (Silverdell colour)").AddComponent<Volume>();
            volume.transform.SetParent(lights.transform, false);
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = colour;
        }

        // ---- B: materials ----

        /// <summary>
        /// Gives every renderer in the open scene a physically based copy of its material (Art/LookTest/Materials,
        /// "B_" and the source's name), using the same textures. Baked Blender pieces keep their normal map and their
        /// mask (metal, occlusion, smoothness); characters have only a base colour; vertex-painted kit pieces and the
        /// ground go on the look test's own small shader, because URP's Lit shader doesn't read vertex colours.
        /// </summary>
        private static void LookTestTargetMaterials()
        {
            var copies = new Dictionary<Material, Material>();
            var notes = new SortedSet<string>();
            var count = new LookTestCount();
            foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                if (renderer is ParticleSystemRenderer)
                {
                    continue;
                }

                var materials = renderer.sharedMaterials;
                var changed = false;
                for (var i = 0; i < materials.Length; i++)
                {
                    var source = materials[i];
                    if (source == null)
                    {
                        continue;
                    }

                    if (!copies.TryGetValue(source, out var copy))
                    {
                        copies[source] = copy = LookTestLitCopy(source, notes, count);
                    }

                    changed |= copy != source;
                    materials[i] = copy;
                }

                if (changed)
                {
                    renderer.sharedMaterials = materials;
                }
            }

            Debug.Log($"AA-3 B materials: {count.Made} made in {LookTestMaterialFolder} ({count.Normal} with a normal map, {count.Mask} with a mask map, {count.Glow} glowing, " +
                $"{count.VertexPaint} vertex-painted, {count.Characters} characters with a base colour only).");
            if (notes.Count > 0)
            {
                Debug.LogWarning("AA-3 B materials, to check:\n" + string.Join("\n", notes));
            }
        }

        private sealed class LookTestCount
        {
            public int Made, Normal, Mask, Glow, VertexPaint, Characters;
        }

        private static Material LookTestLitCopy(Material source, SortedSet<string> notes, LookTestCount count)
        {
            var shaderName = source.shader != null ? source.shader.name : string.Empty;
            if (shaderName == LookTestLitShader || shaderName == LookTestVertexLitShader)
            {
                return source; // already physically based (the cobbles)
            }

            if (shaderName != WorldShader && shaderName != LookTestCharacterShader)
            {
                notes.Add($"{source.name}: shader '{shaderName}' was left as it is");
                return source;
            }

            var copy = LookTestMaterialAsset(source.name);
            count.Made++;
            if (shaderName == LookTestCharacterShader)
            {
                LookTestCharacterCopy(source, copy, notes, count);
            }
            else if (source.IsKeywordEnabled("_VERTEX_COLORS"))
            {
                LookTestVertexPaintCopy(source, copy, notes, count);
            }
            else
            {
                LookTestBakedCopy(source, copy, count);
            }

            EditorUtility.SetDirty(copy);
            return copy;
        }

        private static Material LookTestMaterialAsset(string sourceName)
        {
            var safe = string.Concat(sourceName.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
            var path = $"{LookTestMaterialFolder}/B_{safe}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(LookTestLitShader));
                AssetDatabase.CreateAsset(material, path);
            }

            return material;
        }

        /// <summary>A baked Blender piece or a flat painted colour (Crpg/World/Painted without vertex colours) on URP Lit.</summary>
        private static void LookTestBakedCopy(Material source, Material copy, LookTestCount count)
        {
            var normal = source.IsKeywordEnabled("_NORMALMAP") ? source.GetTexture("_BumpMap") : null;
            var mask = source.IsKeywordEnabled("_MASKMAP") ? source.GetTexture("_MaskMap") : null;
            var glowMap = source.IsKeywordEnabled("_EMISSIONMAP") ? source.GetTexture("_EmissionMap") : null;
            var glow = source.GetColor("_EmissionColor") * LookTestGlowBoost;
            // A sheen the painted material was given by hand (water, polished stone) carries over.
            var smoothness = Mathf.Max(LookTestPlainSmoothness, source.GetFloat("_Smoothness"));
            LookTestLit(copy, source.GetTexture("_BaseMap"), source.GetTextureScale("_BaseMap"), source.GetTextureOffset("_BaseMap"), source.GetColor("_BaseColor"), normal, mask, glowMap, glow, smoothness);
            count.Normal += normal != null ? 1 : 0;
            count.Mask += mask != null ? 1 : 0;
            count.Glow += glow.maxColorComponent > 0.001f ? 1 : 0;
        }

        /// <summary>A kit piece or the ground: its colour is in the mesh, so it goes on the look test's vertex-colour shader.</summary>
        private static void LookTestVertexPaintCopy(Material source, Material copy, SortedSet<string> notes, LookTestCount count)
        {
            count.VertexPaint++;
            var shader = Shader.Find(LookTestVertexLitShader);
            if (shader == null || ShaderUtil.ShaderHasError(shader))
            {
                // Without the shader the piece would be plain white: a flat earth colour is the lesser evil.
                notes.Add($"{source.name}: the shader {LookTestVertexLitShader} is missing or didn't compile, so its vertex paint is lost in B (flat colour instead)");
                LookTestLit(copy, null, Vector2.one, Vector2.zero, new Color(0.4f, 0.36f, 0.3f), null, null, null, Color.black, LookTestPlainSmoothness);
                return;
            }

            copy.shader = shader;
            copy.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
            copy.SetTextureScale("_BaseMap", source.GetTextureScale("_BaseMap"));
            copy.SetTextureOffset("_BaseMap", source.GetTextureOffset("_BaseMap"));
            copy.SetColor("_BaseColor", source.GetColor("_BaseColor"));
            copy.SetFloat("_Smoothness", Mathf.Max(LookTestPlainSmoothness, source.GetFloat("_Smoothness")));
            copy.SetFloat("_Metallic", 0f);
            copy.SetColor("_EmissionColor", source.GetColor("_EmissionColor") * LookTestGlowBoost);
        }

        /// <summary>A character (Crpg/Art/MaskTint): the Meshy models paint everything into one base texture.</summary>
        private static void LookTestCharacterCopy(Material source, Material copy, SortedSet<string> notes, LookTestCount count)
        {
            count.Characters++;
            var baseMap = source.GetTexture("_Texture2");
            if (!source.IsKeywordEnabled("_BASE_ONLY"))
            {
                notes.Add($"{source.name}: a mask-tinted character (Polytope): B shows its untinted base texture");
            }

            if (source.IsKeywordEnabled("_CLOTH_TINT"))
            {
                notes.Add($"{source.name}: its clothes tint is not carried into B");
            }

            // Only what the model's folder really has: Meshy's web exports came with a base colour and nothing else.
            var normal = LookTestSiblingMap(baseMap, "Normal");
            foreach (var unused in new[] { "Metallic", "Roughness", "MetallicRoughness" })
            {
                if (LookTestSiblingMap(baseMap, unused) != null)
                {
                    notes.Add($"{source.name}: a {unused} map exists but is not used (URP Lit wants metal in red and smoothness in alpha of one map)");
                }
            }

            var smoothness = source.HasProperty("_BaseSmoothness") ? source.GetFloat("_BaseSmoothness") : LookTestPlainSmoothness;
            LookTestLit(copy, baseMap, Vector2.one, Vector2.zero, Color.white, normal, null, null, Color.black, smoothness);
            count.Normal += normal != null ? 1 : 0;
        }

        /// <summary>The texture beside a "..._BaseColor" texture with another map's name, or null.</summary>
        private static Texture LookTestSiblingMap(Texture baseMap, string map)
        {
            var path = baseMap != null ? AssetDatabase.GetAssetPath(baseMap) : null;
            return string.IsNullOrEmpty(path) || !path.Contains("_BaseColor") ? null : AssetDatabase.LoadAssetAtPath<Texture>(path.Replace("_BaseColor", "_" + map));
        }

        /// <summary>Sets a material up as URP Lit (metallic workflow, opaque) with the maps it is given; a null map is switched off.</summary>
        private static void LookTestLit(Material material, Texture baseMap, Vector2 tiling, Vector2 offset, Color colour, Texture normal, Texture mask, Texture glowMap, Color glow, float smoothness)
        {
            material.shader = Shader.Find(LookTestLitShader);
            material.SetTexture("_BaseMap", baseMap);
            material.SetTextureScale("_BaseMap", tiling);
            material.SetTextureOffset("_BaseMap", offset);
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_WorkflowMode", 1f);
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_Metallic", 0f);

            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 1f);
            LookTestKeyword(material, "_NORMALMAP", normal != null);

            // The bakes' mask is packed as URP Lit reads it: metal in red, occlusion in green, smoothness in alpha.
            material.SetTexture("_MetallicGlossMap", mask);
            material.SetFloat("_SmoothnessTextureChannel", 0f);
            material.SetFloat("_Smoothness", mask != null ? LookTestSmoothnessScale : smoothness);
            LookTestKeyword(material, "_METALLICSPECGLOSSMAP", mask != null);
            material.SetTexture("_OcclusionMap", mask);
            material.SetFloat("_OcclusionStrength", 1f);
            LookTestKeyword(material, "_OCCLUSIONMAP", mask != null);

            var glows = glow.maxColorComponent > 0.001f;
            material.SetTexture("_EmissionMap", glows ? glowMap : null);
            material.SetColor("_EmissionColor", glows ? glow : Color.black);
            LookTestKeyword(material, "_EMISSION", glows);
            material.globalIlluminationFlags = glows ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }

        private static void LookTestKeyword(Material material, string keyword, bool on)
        {
            if (on)
            {
                material.EnableKeyword(keyword);
            }
            else
            {
                material.DisableKeyword(keyword);
            }
        }

        // ---- B: the Volume ----

        /// <summary>
        /// "Art Direction" section 5: a gentle warm grade, soft bloom on light sources only (a threshold above anything
        /// the sun lights), a light vignette. Film grain and chromatic aberration are set to nothing here on purpose,
        /// so no default profile can bring them in.
        /// </summary>
        private static void LookTestTargetVolume(GameObject lights)
        {
            var profile = LookTestProfile(LookTestProfilePath, p =>
            {
                p.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
                var colour = p.Add<ColorAdjustments>(true);
                colour.postExposure.Override(0.15f);
                colour.contrast.Override(8f);
                colour.saturation.Override(-6f);
                colour.colorFilter.Override(new Color(1f, 0.97f, 0.93f));
                p.Add<WhiteBalance>(true).temperature.Override(6f);
                var bloom = p.Add<Bloom>(true);
                bloom.threshold.Override(1.25f);
                bloom.intensity.Override(0.4f);
                bloom.scatter.Override(0.6f);
                var vignette = p.Add<Vignette>(true);
                vignette.intensity.Override(0.2f);
                vignette.smoothness.Override(0.4f);
                p.Add<FilmGrain>(true).intensity.Override(0f);
                p.Add<ChromaticAberration>(true).intensity.Override(0f);
            });

            var volume = new GameObject("Volume (target look)").AddComponent<Volume>();
            volume.transform.SetParent(lights.transform, false);
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        /// <summary>A volume profile rebuilt in place (same asset, same GUID), as the A-1 presets are.</summary>
        private static VolumeProfile LookTestProfile(string path, Action<VolumeProfile> fill)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            foreach (var component in profile.components.ToList())
            {
                Object.DestroyImmediate(component, true);
            }

            profile.components.Clear();
            fill(profile);
            foreach (var component in profile.components)
            {
                component.name = component.GetType().Name;
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ---- B: its own pipeline (ambient occlusion is a renderer feature, not a Volume override) ----

        private static void LookTestTargetPipeline(GameObject lights)
        {
            RenderPipelineAsset pipeline = null;
            try
            {
                pipeline = LookTestPipelineCopy();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            if (pipeline == null)
            {
                Debug.LogWarning($"AA-3: scene B's own pipeline could not be made. By hand: duplicate {LookTestSourcePipeline} and its renderer into {LookTestFolder} as " +
                    "LookTest_B_Pipeline and LookTest_B_Renderer, point the copy's renderer list at the copied renderer, raise its Screen Space Ambient Occlusion, " +
                    "and put the pipeline on the 'Lights' object's LookTestPipeline in LookTest_B. Until then B draws with the game's pipeline.");
            }

            lights.AddComponent<LookTestPipeline>().Pipeline = pipeline;
        }

        /// <summary>
        /// Copies the game's PC pipeline asset and its renderer into Art/LookTest and tunes the copy's ambient occlusion.
        /// The originals in Assets/Settings are only read. A rebuild copies again (so B follows the game's settings) and
        /// keeps the copies' GUIDs, so scene B's reference holds.
        /// </summary>
        private static RenderPipelineAsset LookTestPipelineCopy()
        {
            var source = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(LookTestSourcePipeline);
            if (source == null)
            {
                source = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            }

            if (source == null)
            {
                return null;
            }

            var sourceRenderers = new SerializedObject(source).FindProperty("m_RendererDataList");
            var sourceRenderer = sourceRenderers != null && sourceRenderers.arraySize > 0 ? sourceRenderers.GetArrayElementAtIndex(0).objectReferenceValue : null;
            if (sourceRenderer == null)
            {
                return null;
            }

            LookTestCopyKeepingGuid(AssetDatabase.GetAssetPath(sourceRenderer), LookTestRendererPath);
            LookTestCopyKeepingGuid(AssetDatabase.GetAssetPath(source), LookTestPipelinePath);
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(LookTestRendererPath);
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(LookTestPipelinePath);
            if (renderer == null || pipeline == null)
            {
                return null;
            }

            // The copied pipeline still lists the game's renderer: point it at the copy, and only at the copy.
            var data = new SerializedObject(pipeline);
            var list = data.FindProperty("m_RendererDataList");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            var index = data.FindProperty("m_DefaultRendererIndex");
            if (index != null)
            {
                index.intValue = 0;
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            LookTestAmbientOcclusionOn(renderer);
            EditorUtility.SetDirty(renderer);
            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();
            return pipeline;
        }

        /// <summary>As CopySceneKeepingGuid, for any asset file: an existing copy has its content replaced and keeps its .meta.</summary>
        private static void LookTestCopyKeepingGuid(string source, string path)
        {
            if (File.Exists(path))
            {
                File.Copy(source, path, overwrite: true);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            else if (!AssetDatabase.CopyAsset(source, path))
            {
                throw new InvalidOperationException($"Couldn't copy {source} to {path}.");
            }

            // A file copied over an old one still carries the source's name inside.
            var main = AssetDatabase.LoadMainAssetAtPath(path);
            var name = Path.GetFileNameWithoutExtension(path);
            if (main != null && main.name != name)
            {
                main.name = name;
                EditorUtility.SetDirty(main);
            }
        }

        /// <summary>
        /// Makes sure the renderer has the Screen Space Ambient Occlusion feature, switched on and stronger than the
        /// game's (whose painted shaders hardly show it): contact shadows under eaves, carts and feet.
        /// </summary>
        private static void LookTestAmbientOcclusionOn(ScriptableRendererData renderer)
        {
            var feature = renderer.rendererFeatures.FirstOrDefault(f => f != null && f.GetType().Name == LookTestAmbientOcclusion);
            if (feature == null)
            {
                feature = LookTestAddAmbientOcclusion(renderer);
            }

            if (feature == null)
            {
                Debug.LogWarning($"AA-3: no Screen Space Ambient Occlusion on {LookTestRendererPath}: add the renderer feature by hand (Add Renderer Feature in its inspector).");
                return;
            }

            feature.SetActive(true);
            var data = new SerializedObject(feature);
            void Number(string property, float value)
            {
                var found = data.FindProperty("m_Settings." + property);
                if (found == null)
                {
                    Debug.LogWarning($"AA-3: the ambient occlusion feature has no setting '{property}' in this URP version: set it by hand on {LookTestRendererPath}.");
                }
                else if (found.propertyType == SerializedPropertyType.Float)
                {
                    found.floatValue = value;
                }
            }

            Number("Intensity", 1.1f);
            Number("Radius", 0.45f);
            Number("DirectLightingStrength", 0.35f);
            Number("Falloff", 100f);
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(feature);
        }

        /// <summary>
        /// Only for a project whose renderer has no ambient occlusion yet (ours has one, which the copy brings along).
        /// The feature's class is internal to URP, so it is made by name.
        /// </summary>
        private static ScriptableRendererFeature LookTestAddAmbientOcclusion(ScriptableRendererData renderer)
        {
            var type = typeof(UniversalRenderPipelineAsset).Assembly.GetType("UnityEngine.Rendering.Universal." + LookTestAmbientOcclusion);
            if (type == null)
            {
                return null;
            }

            var feature = (ScriptableRendererFeature)ScriptableObject.CreateInstance(type);
            feature.name = LookTestAmbientOcclusion;
            AssetDatabase.AddObjectToAsset(feature, renderer);
            renderer.rendererFeatures.Add(feature);
            // URP keeps a second list of the features' file ids in step with the first; its own check rebuilds it.
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            typeof(ScriptableRendererData).GetMethod("ValidateRendererFeatures", hidden)?.Invoke(renderer, null);
            return feature;
        }
    }
}
