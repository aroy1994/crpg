using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Unity.Art;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>
    /// Art test scene for a Meshy character (docs/art/meshy-pipeline.md, step 5): Art_RookTest, not in the build list.
    /// Rook (the Meshy prefab, when it exists) stands beside his current Polytope stand-in; both run Rook's controller
    /// and, in Play mode, <see cref="ClipCycler"/> plays every state in turn under the dungeon and town-dusk presets.
    ///
    /// From the command line it also, without entering Play mode:
    ///  - measures each clip on each figure (feet sliding while planted, hips drift, wrist bend) and logs "CLIP" lines;
    ///  - renders review sheets (every state at 15 %, 50 % and 95 %) to -review &lt;folder&gt;;
    ///  - renders docs/screenshots/rook-1..4.png (idle, walk, a hit, the death pose) from the game camera when Rook is in
    ///    the scene (with only the stand-in they go to the review folder instead, so docs never shows the wrong model).
    /// Batch: Unity -batchmode -executeMethod Crpg.Editor.RookTestSceneBuilder.BuildFromCommandLine [-slug s] [-review dir]
    /// </summary>
    public static class RookTestSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Art_RookTest.unity";
        private const float Pitch = 50f; // IsometricCameraRig's defaults
        private const float Yaw = 45f;
        private const float GameDistance = 8f; // the rig's closest zoom
        private const float ReviewDistance = 4.2f;

        private static readonly string[] States =
        {
            "Idle", "Walk", "Hit_Reaction_A", "Hit_Reaction_B", "Combat_Dodge", "Attack_Stab", "Shield_Block",
            MixamoClipVariants.GreatSwordInPlace, "Kneel_Down", "Kneel_Idle", "Pray_Kneeling", MixamoClipVariants.StandUp,
            "Death_Dying", "Death_FallBack",
        };

        [MenuItem("CRPG/Art/Meshy/Build Rook Test Scene")]
        public static void BuildMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Build(MeshyCharacterBuilder.DefaultSlug, null);
            }
        }

        public static void BuildFromCommandLine()
        {
            try
            {
                Build(MeshyCharacterBuilder.Arg("-slug") ?? MeshyCharacterBuilder.DefaultSlug, MeshyCharacterBuilder.Arg("-review"));
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static void Build(string slug, string reviewFolder)
        {
            var prefab = MeshyCharacterBuilder.Build(slug);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(MeshyCharacterBuilder.ControllerPath(slug));
            var scene = File.Exists(ScenePath) ? EditorSceneManager.OpenScene(ScenePath) : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            foreach (var root in scene.GetRootGameObjects())
            {
                Object.DestroyImmediate(root);
            }

            // Ground: a dark flagstone color in the world's painted shader.
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(3f, 1f, 3f);
            var groundMaterial = new Material(Shader.Find("Crpg/World/Painted") ?? Shader.Find("Universal Render Pipeline/Lit")) { name = "Ground" };
            groundMaterial.SetColor("_BaseColor", new Color(0.33f, 0.31f, 0.29f));
            groundMaterial.SetFloat("_VertexColors", 0f);
            groundMaterial.DisableKeyword("_VERTEX_COLORS");
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;

            var facing = Quaternion.Euler(0f, Yaw + 180f, 0f); // toward the camera
            var figures = new List<Animator>();
            GameObject rook = null;
            if (prefab != null)
            {
                rook = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                rook.name = "Rook (Meshy)";
                rook.transform.SetPositionAndRotation(facing * new Vector3(0.65f, 0f, 0f), facing);
                figures.Add(rook.GetComponent<Animator>());
            }

            var standIn = StandIn(controller);
            if (standIn != null)
            {
                standIn.transform.SetPositionAndRotation(facing * new Vector3(prefab != null ? -0.65f : 0f, 0f, 0f), facing);
                figures.Add(standIn.GetComponentInChildren<Animator>());
            }

            if (figures.Count == 0)
            {
                throw new InvalidOperationException("Neither Rook's prefab nor the Polytope stand-in could be built.");
            }

            // The prefab culls bone updates off screen (fine in play); here the editor samples poses with no camera
            // looking, so animate always or the figure stays in its bind pose.
            foreach (var figure in figures)
            {
                figure.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            var camera = GameCamera();
            var dungeon = DungeonPreset();
            var town = TownPreset();
            var cycler = new GameObject("Clip Cycler").AddComponent<ClipCycler>();
            var data = new SerializedObject(cycler);
            SetArray(data.FindProperty("animators"), figures.Cast<Object>().ToList());
            var states = data.FindProperty("states");
            var present = Present(controller);
            states.arraySize = present.Length;
            for (var i = 0; i < present.Length; i++)
            {
                states.GetArrayElementAtIndex(i).stringValue = present[i];
            }

            data.FindProperty("viewCamera").objectReferenceValue = camera;
            var presets = data.FindProperty("presets");
            presets.arraySize = 2;
            SetPreset(presets.GetArrayElementAtIndex(0), "Dungeon", dungeon, new Color(0.035f, 0.04f, 0.05f), new Color(0.03f, 0.028f, 0.025f), new Color(0.015f, 0.012f, 0.01f), Color.black);
            SetPreset(presets.GetArrayElementAtIndex(1), "Town at dusk", town, new Color(0.34f, 0.40f, 0.62f), new Color(0.34f, 0.30f, 0.30f), new Color(0.12f, 0.11f, 0.11f), new Color(0.26f, 0.27f, 0.38f));
            data.ApplyModifiedPropertiesWithoutUndo();
            cycler.ApplyPreset(0);
            RenderSettings.fog = false;
            RenderSettings.skybox = null;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"MESHY built {ScenePath} ({(rook != null ? "Rook and" : "only")} the Polytope stand-in)");

            if (Application.isBatchMode || reviewFolder != null)
            {
                foreach (var figure in figures)
                {
                    Measure(figure, controller);
                }

                Shots(figures, cycler, camera, rook != null, reviewFolder ?? $"Tools/Meshy/npc/{slug}/review");
                if (reviewFolder != null)
                {
                    ReviewSheets(figures, cycler, camera, reviewFolder);
                }

                // Leave the scene as saved (rest pose), not in the last sampled pose.
                EditorSceneManager.OpenScene(ScenePath);
            }
        }

        // ---- Scene parts ----

        /// <summary>Rook's current look in the story scenes: the Polytope "armored" kit in the Ashen Order's grey and red.</summary>
        private static GameObject StandIn(RuntimeAnimatorController controller)
        {
            var colors = new Dictionary<string, Color>
            {
                ["_CLOTH1COLOR"] = Hex("6b6b70"), ["_CLOTH2COLOR"] = Hex("7a1414"), ["_CLOTH3COLOR"] = Hex("7a1414") * 0.85f, ["_METAL1COLOR"] = Hex("8a8a90"),
            };
            var figure = ArtLookTestBuilder.BuildTownsperson("Rook Stand-in", false, GreyboxBuilder.OutfitParts("armored"), colors, Vector3.zero, 0f);
            if (figure == null)
            {
                Debug.LogWarning("MESHY no Polytope stand-in: the Polytope or Kevin Iglesias pack isn't imported.");
                return null;
            }

            figure.name = "Rook Stand-in (Polytope)";
            Object.DestroyImmediate(figure.GetComponent<LookTestWalker>());
            Object.DestroyImmediate(figure.GetComponent<NavMeshAgent>());
            var animator = figure.GetComponentInChildren<Animator>();
            animator.runtimeAnimatorController = controller;
            return figure;
        }

        private static Camera GameCamera()
        {
            var camera = new GameObject("Main Camera (game angle)") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.fieldOfView = 35f;
            camera.farClipPlane = 100f;
            camera.allowHDR = true;
            var extra = camera.GetUniversalAdditionalCameraData();
            extra.renderPostProcessing = true;
            extra.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camera.gameObject.AddComponent<AudioListener>();
            Aim(camera, new Vector3(0f, 0.9f, 0f), GameDistance);
            return camera;
        }

        private static void Aim(Camera camera, Vector3 target, float distance)
        {
            var rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            camera.transform.SetPositionAndRotation(target - (rotation * Vector3.forward * distance), rotation);
        }

        private static GameObject DungeonPreset()
        {
            var root = new GameObject("Preset Dungeon");
            Volume(root, ArtLookTestBuilder.DungeonProfilePath);
            // Two torches and the cold glow, as in Art_LookTest's mine corner, plus the party fill light.
            PointLight(root, "Torch Light", new Vector3(-2.2f, 2.2f, 1.5f), new Color(1f, 0.6f, 0.3f), 3.2f, 9f, true);
            PointLight(root, "Torch Light", new Vector3(2.4f, 2.2f, 2.2f), new Color(1f, 0.6f, 0.3f), 3.2f, 9f, true);
            PointLight(root, "Cold Light", new Vector3(1.5f, 1.6f, -2.5f), new Color(0.45f, 0.6f, 0.85f), 1.4f, 6f, false);
            PointLight(root, "Party Fill Light", new Vector3(-1.2f, 3.2f, -1.2f), new Color(0.85f, 0.82f, 0.78f), 0.9f, 7f, false);
            return root;
        }

        private static GameObject TownPreset()
        {
            var root = new GameObject("Preset Town Dusk");
            Volume(root, ArtLookTestBuilder.TownProfilePath);
            var sun = new GameObject("Sun (dusk)").AddComponent<Light>();
            sun.transform.SetParent(root.transform);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.68f, 0.46f);
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.transform.rotation = Quaternion.Euler(16f, 75f, 0f);
            return root;
        }

        private static void Volume(GameObject parent, string profilePath)
        {
            var volume = new GameObject("Volume").AddComponent<Volume>();
            volume.transform.SetParent(parent.transform);
            volume.isGlobal = true;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (volume.sharedProfile == null)
            {
                Debug.LogWarning($"MESHY missing {profilePath}: build Art_LookTest once (CRPG > Art > Build Art Look Test Scene).");
            }
        }

        private static void PointLight(GameObject parent, string name, Vector3 at, Color color, float intensity, float range, bool shadows)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent.transform);
            light.transform.position = at;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }

        // ---- Measuring ----

        private static void Pose(Animator animator, string state, float normalized)
        {
            ClipCycler.HoldBools(animator, state);
            animator.Play(state, 0, normalized);
            animator.Update(0f);
        }

        /// <summary>
        /// One "CLIP" line per state: how far each foot slides while planted (within 3 cm of its lowest point), how far
        /// the hips end from where they start (sideways), and the largest wrist bend (forearm to hand), sampled at 30 fps.
        /// </summary>
        private static void Measure(Animator animator, AnimatorController controller)
        {
            animator.Rebind();
            var root = animator.transform;
            var report = new StringBuilder($"CLIPS on {animator.transform.root.name}:\n");
            foreach (var state in Present(controller))
            {
                var clip = controller.layers[0].stateMachine.states.FirstOrDefault(s => s.state.name == state).state?.motion as AnimationClip;
                if (clip == null)
                {
                    continue;
                }

                var samples = Mathf.Max(2, Mathf.RoundToInt(clip.length * 30f));
                var feet = new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot }.Select(animator.GetBoneTransform).ToArray();
                var track = feet.Select(_ => new List<Vector3>()).ToArray();
                var hips = new List<Vector3>();
                var wrist = 0f;
                for (var i = 0; i <= samples; i++)
                {
                    Pose(animator, state, Mathf.Min(i / (float)samples, 0.999f));
                    for (var f = 0; f < feet.Length; f++)
                    {
                        track[f].Add(root.InverseTransformPoint(feet[f].position));
                    }

                    hips.Add(root.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.Hips).position));
                    wrist = Mathf.Max(wrist, WristBend(animator, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal),
                        WristBend(animator, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal));
                }

                var slide = track.Select(Slide).ToArray();
                var drift = Flat(hips[hips.Count - 1] - hips[0]).magnitude;
                var flags = new List<string>();
                if (state != "Walk" && slide.Max() > 0.08f)
                {
                    flags.Add("FEET SLIDE");
                }

                if (wrist > 55f)
                {
                    flags.Add("BENT WRIST");
                }

                if (state == "Walk")
                {
                    // In place, a planted foot moves back at the speed the body should move forward.
                    var speed = track.Select(t => Slide(t) / Mathf.Max(0.001f, Planted(t) * clip.length / samples)).Average();
                    flags.Add($"feet match the ground at about {speed:0.00} m/s");
                }

                report.AppendLine($"CLIP {state,-16} {clip.length,5:0.00} s  slide L {slide[0]:0.00} m R {slide[1]:0.00} m  hips drift {drift:0.00} m  wrist max {wrist:0} deg  {string.Join(", ", flags)}");
            }

            Pose(animator, "Idle", 0f);
            Debug.Log(report.ToString());
        }

        /// <summary>How many sample steps the foot stays planted (both ends within 3 cm of its lowest point).</summary>
        private static int Planted(List<Vector3> track)
        {
            var lowest = track.Min(p => p.y);
            var count = 0;
            for (var i = 1; i < track.Count; i++)
            {
                if (track[i].y < lowest + 0.03f && track[i - 1].y < lowest + 0.03f)
                {
                    count++;
                }
            }

            return count;
        }

        private static float Slide(List<Vector3> track)
        {
            var lowest = track.Min(p => p.y);
            var total = 0f;
            for (var i = 1; i < track.Count; i++)
            {
                if (track[i].y < lowest + 0.03f && track[i - 1].y < lowest + 0.03f)
                {
                    total += Flat(track[i] - track[i - 1]).magnitude;
                }
            }

            return total;
        }

        private static float WristBend(Animator animator, HumanBodyBones forearm, HumanBodyBones hand, HumanBodyBones finger)
        {
            var a = animator.GetBoneTransform(forearm);
            var b = animator.GetBoneTransform(hand);
            var c = animator.GetBoneTransform(finger);
            return a == null || b == null || c == null ? 0f : Vector3.Angle(b.position - a.position, c.position - b.position);
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // ---- Screenshots ----

        private static void Shots(List<Animator> figures, ClipCycler cycler, Camera camera, bool rookInScene, string reviewFolder)
        {
            var shots = new[] { ("Idle", 0.3f, 0), ("Walk", 0.25f, 1), ("Hit_Reaction_A", 0.3f, 0), ("Death_Dying", 1f, 1) };
            var folder = rookInScene ? "docs/screenshots" : reviewFolder;
            if (!rookInScene)
            {
                Debug.LogWarning($"MESHY Rook isn't in the scene: the four shots of the stand-in go to {reviewFolder}, not docs/screenshots.");
            }

            Directory.CreateDirectory(folder);
            for (var i = 0; i < shots.Length; i++)
            {
                var (state, time, preset) = shots[i];
                cycler.ApplyPreset(preset);
                foreach (var figure in figures)
                {
                    figure.Rebind();
                    Pose(figure, state, Mathf.Min(time, 0.999f));
                }

                Aim(camera, new Vector3(0f, 0.9f, 0f), GameDistance);
                var path = $"{folder}/rook-{i + 1}.png";
                File.WriteAllBytes(path, Render(camera, 1280, 720).EncodeToPNG());
                Debug.Log($"MESHY saved {path} ({state}, {(preset == 0 ? "dungeon" : "town at dusk")})");
            }
        }

        /// <summary>Every state at 15 %, 50 % and 95 % from the game angle, closer in, under both presets: sheets of 6 states.</summary>
        private static void ReviewSheets(List<Animator> figures, ClipCycler cycler, Camera camera, string folder)
        {
            const int w = 480;
            const int h = 360;
            var times = new[] { 0.15f, 0.5f, 0.95f };
            Directory.CreateDirectory(folder);
            for (var preset = 0; preset < 2; preset++)
            {
                cycler.ApplyPreset(preset);
                var present = Present((AnimatorController)figures[0].runtimeAnimatorController);
                for (var start = 0; start < present.Length; start += 6)
                {
                    var rows = present.Skip(start).Take(6).ToList();
                    var sheet = new Texture2D(w * times.Length, h * rows.Count, TextureFormat.RGB24, false);
                    for (var r = 0; r < rows.Count; r++)
                    {
                        for (var c = 0; c < times.Length; c++)
                        {
                            foreach (var figure in figures)
                            {
                                figure.Rebind();
                                Pose(figure, rows[r], times[c]);
                            }

                            Aim(camera, new Vector3(0f, 0.8f, 0f), ReviewDistance);
                            var tile = Render(camera, w, h);
                            sheet.SetPixels(c * w, (rows.Count - 1 - r) * h, w, h, tile.GetPixels());
                            Object.DestroyImmediate(tile);
                        }
                    }

                    sheet.Apply();
                    var path = $"{folder}/review-{(preset == 0 ? "dungeon" : "dusk")}-{start / 6 + 1}.png";
                    File.WriteAllBytes(path, sheet.EncodeToJPG(88));
                    Debug.Log($"MESHY review sheet {path}: rows {string.Join(", ", rows)}; columns 15/50/95 %");
                }
            }
        }

        private static Texture2D Render(Camera camera, int width, int height)
        {
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                shot.Apply();
                return shot;
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        // ---- Helpers ----

        /// <summary>The cycle's states that the controller has (the made clips are left out when their source is missing).</summary>
        private static string[] Present(AnimatorController controller) =>
            States.Where(s => controller.layers[0].stateMachine.states.Any(c => c.state.name == s)).ToArray();

        private static void SetPreset(SerializedProperty preset, string name, GameObject root, Color sky, Color equator, Color ground, Color background)
        {
            preset.FindPropertyRelative("name").stringValue = name;
            preset.FindPropertyRelative("root").objectReferenceValue = root;
            preset.FindPropertyRelative("ambientSky").colorValue = sky;
            preset.FindPropertyRelative("ambientEquator").colorValue = equator;
            preset.FindPropertyRelative("ambientGround").colorValue = ground;
            preset.FindPropertyRelative("background").colorValue = background;
        }

        private static void SetArray(SerializedProperty array, IList<Object> values)
        {
            array.arraySize = values.Count;
            for (var i = 0; i < values.Count; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var color) ? color : Color.magenta;
    }
}
