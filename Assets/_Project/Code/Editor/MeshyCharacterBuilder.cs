using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Crpg.Editor
{
    /// <summary>
    /// Unity step of the Meshy character pipeline (docs/art/meshy-pipeline.md, step 4), for one character slug:
    ///  - checks the owner's Mixamo clips (Humanoid, names and lengths as in Tools/Mixamo/README.md);
    ///  - builds the character's animator controller (Kevin Iglesias idle and walk, the Mixamo combat and story clips);
    ///  - when the exported FBX is there: checks the Humanoid avatar and, if Unity's automatic mapping failed, maps
    ///    the bones by their Mixamo names; makes the painted-look material (Crpg/Art/MaskTint, base texture only)
    ///    and a prefab with the Animator, the material and a capsule collider.
    /// Everything goes in Assets/_Project/Art/Generated/Characters/&lt;slug&gt;/. Log lines start with "MESHY" or "MIXAMO".
    /// Batch: Unity -batchmode -executeMethod Crpg.Editor.MeshyCharacterBuilder.BuildFromCommandLine -slug matthias-rook
    /// </summary>
    public static class MeshyCharacterBuilder
    {
        public const string DefaultSlug = "matthias-rook";
        private const string KevinPack = "Assets/Kevin Iglesias/Human Animations/Animations/";

        /// <summary>The game copies in Tools/Mixamo/README.md: name, length in seconds, looping.</summary>
        public static readonly (string name, float length, bool loop)[] MixamoClips =
        {
            ("Combat_Dodge", 1.63f, false), ("Death_Dying", 4.40f, false), ("Death_FallBack", 2.60f, false),
            ("Attack_GreatSwordSlash", 3.53f, false), ("Hit_Reaction_A", 2.73f, false), ("Hit_Reaction_B", 2.30f, false),
            ("Idle_Injured", 9.33f, true), ("Kneel_Down", 2.77f, false), ("Kneel_Idle", 4.67f, true),
            ("Pray_Kneeling", 1.93f, true), ("Attack_Stab", 2.63f, false), ("Attack_BowDraw", 1.03f, false),
            ("Shield_Block", 0.67f, false), ("Attack_SwordShieldSlash", 1.67f, false), ("Attack_Throw", 2.20f, false),
        };

        /// <summary>Unity's Humanoid bone names (HumanTrait.BoneName) to Mixamo's, used only when automatic mapping fails.</summary>
        private static readonly Dictionary<string, string> MixamoBones = BuildMixamoMap();

        /// <summary>Characters/&lt;slug&gt;, unless the cast table (AA-1) puts this character somewhere else (the howe-guard).</summary>
        public static string FolderOf(string slug) => MeshyCast.FolderOfAsset(slug) ?? MeshyCharacterImporter.Folder + slug;

        public static string ModelPath(string slug) => $"{FolderOf(slug)}/{slug}.fbx";

        public static string ControllerPath(string slug) => $"{FolderOf(slug)}/{slug}.controller";

        public static string PrefabPath(string slug) => $"{FolderOf(slug)}/{slug}.prefab";

        [MenuItem("CRPG/Art/Meshy/Build Rook (controller, material, prefab)")]
        public static void BuildRook() => Build(DefaultSlug);

        [MenuItem("CRPG/Art/Meshy/Check Mixamo Clips")]
        public static void CheckMixamoMenu() => CheckMixamoClips();

        public static void BuildFromCommandLine()
        {
            try
            {
                Build(Arg("-slug") ?? DefaultSlug);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Returns the prefab, or null when the character's FBX hasn't been exported yet.</summary>
        public static GameObject Build(string slug)
        {
            EnsureFolder(FolderOf(slug));
            var problems = CheckMixamoClips();
            var controller = BuildController(ControllerPath(slug));
            Debug.Log($"MESHY controller {ControllerPath(slug)}: {controller.layers[0].stateMachine.states.Length} states");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(slug)) == null)
            {
                Debug.LogWarning($"MESHY no model at {ModelPath(slug)}: run Tools/Blender/build_meshy_character.py first. Controller only.");
                return null;
            }

            var avatar = CheckAvatar(ModelPath(slug));
            var material = BuildMaterial(slug);
            var prefab = BuildPrefab(slug, controller, avatar, material);
            Debug.Log($"MESHY built {PrefabPath(slug)} ({problems} Mixamo problem(s))");
            return prefab;
        }

        // ---- Mixamo clips ----

        /// <summary>Logs one line per clip and returns how many problems it found.</summary>
        public static int CheckMixamoClips()
        {
            var problems = 0;
            foreach (var (name, length, loop) in MixamoClips)
            {
                var path = $"{MixamoAnimationImporter.Folder}{name}.fbx";
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    Debug.LogWarning($"MIXAMO {name}: missing ({path})");
                    problems++;
                    continue;
                }

                var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToList();
                var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                var clip = clips.FirstOrDefault(c => c.name == name);
                var issues = new List<string>();
                if (importer.animationType != ModelImporterAnimationType.Human)
                {
                    issues.Add($"rig {importer.animationType}, not Humanoid");
                }

                if (avatar == null || !avatar.isValid || !avatar.isHuman)
                {
                    issues.Add("no valid Humanoid avatar");
                }

                if (clip == null)
                {
                    issues.Add($"no clip named {name} (has: {string.Join(", ", clips.Select(c => c.name))})");
                }
                else
                {
                    if (!clip.humanMotion)
                    {
                        issues.Add("clip is not human motion");
                    }

                    if (Mathf.Abs(clip.length - length) > 0.05f)
                    {
                        issues.Add($"length {clip.length:0.00} s, README says {length:0.00} s");
                    }

                    if (clip.isLooping != loop)
                    {
                        issues.Add($"looping {clip.isLooping}, README says {loop}");
                    }
                }

                if (clips.Count > 1)
                {
                    issues.Add($"{clips.Count} clips in the file");
                }

                problems += issues.Count;
                var line = $"MIXAMO {name}: {(issues.Count == 0 ? "OK" : string.Join("; ", issues))}" + (clip != null ? $" ({clip.length:0.00} s{(clip.isLooping ? ", loops" : string.Empty)})" : string.Empty);
                if (issues.Count == 0)
                {
                    Debug.Log(line);
                }
                else
                {
                    Debug.LogWarning(line);
                }
            }

            Debug.Log($"MIXAMO checked {MixamoClips.Length} clips: {problems} problem(s)");
            return problems;
        }

        public static AnimationClip MixamoClip(string name) =>
            AssetDatabase.LoadAllAssetsAtPath($"{MixamoAnimationImporter.Folder}{name}.fbx").OfType<AnimationClip>().FirstOrDefault(c => c.name == name)
            ?? throw new InvalidOperationException($"Mixamo clip {name} is missing: see Tools/Mixamo/README.md.");

        private static AnimationClip KevinClip(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(KevinPack + path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"))
            ?? throw new InvalidOperationException($"Missing {KevinPack + path}: import 'Human Basic Motions FREE'.");

        // ---- Controller ----

        /// <summary>
        /// Idle and walk (Kevin Iglesias, "Speed" above 0.1 walks), plus triggers for the Mixamo clips: Hit (A),
        /// HitHeavy (B), Dodge, Stab, Block, Die (Dying), DieBack (FallBack); bools Kneel (kneel down, then hold) and
        /// Pray (from the kneel); trigger HeavySlash for the great sword slash made in place (<see cref="MixamoClipVariants"/>;
        /// the original travels 3.2 m). Clearing Kneel stands up with Kneel_Down played backwards. One-shot clips return
        /// to Idle; the deaths stay down. State names are the clip names, so tests and the cycler can play them.
        /// </summary>
        public static AnimatorController BuildController(string path)
        {
            MixamoClipVariants.MakeAll();
            // Rebuilt in place each time, so anything pointing at the controller (the GUID) keeps working.
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            }

            var machine = controller.layers[0].stateMachine;
            foreach (var state in machine.states.ToList())
            {
                machine.RemoveState(state.state);
            }

            foreach (var transition in machine.anyStateTransitions.ToList())
            {
                machine.RemoveAnyStateTransition(transition);
            }

            foreach (var parameter in controller.parameters.ToList())
            {
                controller.RemoveParameter(parameter);
            }

            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            foreach (var trigger in new[] { "Hit", "HitHeavy", "Dodge", "Stab", "Block", "HeavySlash", "Die", "DieBack" })
            {
                controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
            }

            controller.AddParameter("Kneel", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Pray", AnimatorControllerParameterType.Bool);

            AnimatorState Add(string name, Motion motion, Vector2 at)
            {
                var state = machine.AddState(name, at);
                state.motion = motion;
                return state;
            }

            var idle = Add("Idle", KevinClip("Male/Idles/HumanM@Idle01.fbx"), new Vector2(300, 0));
            var walk = Add("Walk", KevinClip("Male/Movement/Walk/HumanM@Walk01_Forward.fbx"), new Vector2(300, 100));
            machine.defaultState = idle;
            Condition(Transition(idle, walk, false, 0.18f), AnimatorConditionMode.Greater, "Speed", 0.1f);
            Condition(Transition(walk, idle, false, 0.18f), AnimatorConditionMode.Less, "Speed", 0.1f);

            var row = 0;
            foreach (var (name, trigger) in new[] { ("Hit_Reaction_A", "Hit"), ("Hit_Reaction_B", "HitHeavy"), ("Combat_Dodge", "Dodge"), ("Attack_Stab", "Stab"), ("Shield_Block", "Block") })
            {
                var state = Add(name, MixamoClip(name), new Vector2(650, row++ * 60));
                Condition(AnyState(machine, state, 0.1f), AnimatorConditionMode.If, trigger, 0f);
                Transition(state, idle, true, 0.2f, exitTime: 0.92f);
            }

            var slash = MixamoClipVariants.Load(MixamoClipVariants.GreatSwordInPlace);
            if (slash != null)
            {
                var state = Add(MixamoClipVariants.GreatSwordInPlace, slash, new Vector2(650, row++ * 60));
                Condition(AnyState(machine, state, 0.1f), AnimatorConditionMode.If, "HeavySlash", 0f);
                Transition(state, idle, true, 0.2f, exitTime: 0.94f);
            }

            foreach (var (name, trigger) in new[] { ("Death_Dying", "Die"), ("Death_FallBack", "DieBack") })
            {
                var state = Add(name, MixamoClip(name), new Vector2(650, row++ * 60));
                Condition(AnyState(machine, state, 0.1f), AnimatorConditionMode.If, trigger, 0f);
            }

            var kneelDown = Add("Kneel_Down", MixamoClip("Kneel_Down"), new Vector2(0, 220));
            var kneel = Add("Kneel_Idle", MixamoClip("Kneel_Idle"), new Vector2(0, 300));
            var pray = Add("Pray_Kneeling", MixamoClip("Pray_Kneeling"), new Vector2(0, 380));
            Condition(Transition(idle, kneelDown, false, 0.2f), AnimatorConditionMode.If, "Kneel", 0f);
            Transition(kneelDown, kneel, true, 0.15f, exitTime: 0.95f);
            Condition(Transition(kneel, pray, false, 0.3f), AnimatorConditionMode.If, "Pray", 0f);
            Condition(Transition(pray, kneel, false, 0.3f), AnimatorConditionMode.IfNot, "Pray", 0f);
            var standUpClip = MixamoClipVariants.Load(MixamoClipVariants.StandUp);
            if (standUpClip != null)
            {
                var standUp = Add(MixamoClipVariants.StandUp, standUpClip, new Vector2(0, 460));
                Condition(Transition(kneel, standUp, false, 0.2f), AnimatorConditionMode.IfNot, "Kneel", 0f);
                Transition(standUp, idle, true, 0.2f, exitTime: 0.92f);
            }
            else
            {
                // The stand-up clip couldn't be made: blend straight back to the idle.
                Condition(Transition(kneel, idle, false, 0.45f), AnimatorConditionMode.IfNot, "Kneel", 0f);
            }

            Condition(Transition(kneelDown, idle, false, 0.45f), AnimatorConditionMode.IfNot, "Kneel", 0f);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static AnimatorStateTransition Transition(AnimatorState from, AnimatorState to, bool exit, float duration, float exitTime = 0f)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = exit;
            transition.exitTime = exitTime;
            transition.duration = duration;
            return transition;
        }

        private static AnimatorStateTransition AnyState(AnimatorStateMachine machine, AnimatorState to, float duration)
        {
            var transition = machine.AddAnyStateTransition(to);
            transition.hasExitTime = false;
            transition.duration = duration;
            transition.canTransitionToSelf = false;
            return transition;
        }

        private static AnimatorStateTransition Condition(AnimatorStateTransition transition, AnimatorConditionMode mode, string parameter, float threshold)
        {
            transition.AddCondition(mode, threshold, parameter);
            return transition;
        }

        // ---- Avatar ----

        /// <summary>
        /// The Humanoid avatar made from the model. When Unity's automatic mapping didn't give a valid avatar, maps the
        /// bones by Mixamo name (with or without a "mixamorig:" prefix) and re-imports. Logs what's mapped.
        /// </summary>
        public static Avatar CheckAvatar(string modelPath)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                Debug.LogWarning($"MESHY {modelPath}: automatic Humanoid mapping failed; mapping by Mixamo bone names.");
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                var bones = model.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToList();
                var description = importer.humanDescription;
                description.human = MixamoBones
                    .Select(pair => (human: pair.Key, bone: bones.FirstOrDefault(b => b == pair.Value || b.EndsWith(":" + pair.Value))))
                    .Where(pair => pair.bone != null)
                    .Select(pair => new HumanBone { humanName = pair.human, boneName = pair.bone, limit = new HumanLimit { useDefaultValues = true } })
                    .ToArray();
                importer.humanDescription = description;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
                avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();
                importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            }

            var mapped = importer.humanDescription.human.ToDictionary(b => b.humanName, b => b.boneName);
            var missingRequired = Enumerable.Range(0, HumanTrait.BoneCount).Where(HumanTrait.RequiredBone).Select(i => HumanTrait.BoneName[i]).Where(n => !mapped.ContainsKey(n)).ToList();
            var fingers = mapped.Keys.Count(k => k.Contains("Proximal") || k.Contains("Intermediate") || k.Contains("Distal"));
            var optional = new[] { "UpperChest", "LeftShoulder", "RightShoulder", "LeftToes", "RightToes", "Neck" }.Where(n => !mapped.ContainsKey(n)).ToList();
            var valid = avatar != null && avatar.isValid && avatar.isHuman;
            var line = $"MESHY avatar {(valid ? "valid" : "INVALID")}: {mapped.Count} bones mapped ({fingers} finger bones); "
                       + $"missing required: {(missingRequired.Count == 0 ? "none" : string.Join(", ", missingRequired))}; "
                       + $"missing optional: {(optional.Count == 0 ? "none" : string.Join(", ", optional))}; "
                       + $"Hips -> {(mapped.TryGetValue("Hips", out var hips) ? hips : "?")}, Head -> {(mapped.TryGetValue("Head", out var head) ? head : "?")}";
            if (valid)
            {
                Debug.Log(line);
            }
            else
            {
                Debug.LogError(line);
            }

            return avatar;
        }

        private static Dictionary<string, string> BuildMixamoMap()
        {
            var map = new Dictionary<string, string>
            {
                ["Hips"] = "Hips", ["Spine"] = "Spine", ["Chest"] = "Spine1", ["UpperChest"] = "Spine2", ["Neck"] = "Neck", ["Head"] = "Head",
            };
            foreach (var side in new[] { "Left", "Right" })
            {
                map[side + "Shoulder"] = side + "Shoulder";
                map[side + "UpperArm"] = side + "Arm";
                map[side + "LowerArm"] = side + "ForeArm";
                map[side + "Hand"] = side + "Hand";
                map[side + "UpperLeg"] = side + "UpLeg";
                map[side + "LowerLeg"] = side + "Leg";
                map[side + "Foot"] = side + "Foot";
                map[side + "Toes"] = side + "ToeBase";
                foreach (var finger in new[] { "Thumb", "Index", "Middle", "Ring", "Little" })
                {
                    var mixamo = finger == "Little" ? "Pinky" : finger;
                    var parts = new[] { "Proximal", "Intermediate", "Distal" };
                    for (var i = 0; i < 3; i++)
                    {
                        map[$"{side} {finger} {parts[i]}"] = $"{side}Hand{mixamo}{i + 1}";
                    }
                }
            }

            return map;
        }

        // ---- Material and prefab ----

        /// <summary>Crpg/Art/MaskTint with the painted look on and the base texture used as it is (no masks).</summary>
        public static Material BuildMaterial(string slug)
        {
            var path = $"{FolderOf(slug)}/{slug}_Painted.mat";
            var shader = Shader.Find("Crpg/Art/MaskTint") ?? throw new InvalidOperationException("Shader Crpg/Art/MaskTint didn't compile.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            var baseColor = AssetDatabase.LoadAssetAtPath<Texture2D>($"{FolderOf(slug)}/Textures/{slug}_BaseColor.png");
            if (baseColor == null)
            {
                Debug.LogWarning($"MESHY {slug}: no Textures/{slug}_BaseColor.png; the material is plain white.");
            }

            material.SetTexture("_Texture2", baseColor);
            material.SetFloat("_BaseOnly", 1f);
            material.EnableKeyword("_BASE_ONLY");
            material.SetFloat("_Painted", 1f);
            material.EnableKeyword("_PAINTED");
            material.SetFloat("_BaseSmoothness", 0.15f);
            // Thinner than the Polytope portraits' 0.0035: at the game camera's distance a thick ink line turns to scribble.
            material.SetFloat("_OutlineWidth", 0.0025f);
            EditorUtility.SetDirty(material);
            // CC-1: while the lit look is live, the material moves to Crpg/Art/FigureLit here (ArtLookConverter).
            Art.ArtLookConverter.FinishFigure(material);
            AssetDatabase.SaveAssets();
            return material;
        }

        public const string RightHandSocket = "Hand_R";
        public const string LeftHandSocket = "Hand_L";
        public const string BackSocket = "Back";

        public static GameObject BuildPrefab(string slug, RuntimeAnimatorController controller, Avatar avatar, Material material) =>
            BuildPrefab(slug, controller, avatar, material, 1.8f);

        /// <summary>
        /// AA-1: <paramref name="height"/> is the character's own (the model is made that tall in Blender), for the
        /// click capsule and the sockets' offsets. The prefab also gets three named sockets for hand props.
        /// </summary>
        public static GameObject BuildPrefab(string slug, RuntimeAnimatorController controller, Avatar avatar, Material material, float height)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(slug));
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                var animator = instance.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = instance.AddComponent<Animator>(); // (Unity objects: no ?? with GetComponent)
                }

                animator.avatar = avatar;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                foreach (var renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                    renderer.updateWhenOffscreen = false;
                }

                var capsule = instance.GetComponent<CapsuleCollider>();
                if (capsule == null)
                {
                    capsule = instance.AddComponent<CapsuleCollider>();
                }

                capsule.center = new Vector3(0f, height * 0.5f, 0f);
                capsule.height = height;
                capsule.radius = Mathf.Min(0.3f, height * 0.25f);
                capsule.direction = 1;
                AddSockets(instance, animator, height);
                EnsureLodGroup(instance);
                var lods = instance.GetComponent<LODGroup>();
                Debug.Log($"MESHY prefab: {instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length} skinned renderers, LOD group {(lods != null ? lods.lodCount + " levels" : "none")}");
                return PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath(slug));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        /// <summary>
        /// Hand_R and Hand_L on the hand bones, Back on the upper spine. Each socket is turned to the character's own
        /// axes as it stands in its rest pose (+Z ahead, +Y up), whatever way the bone itself points, so a prop's
        /// rotation in a socket means the same on every character. In the rest pose the arms are out to the sides,
        /// palms down: the grip of a closed fist then runs front to back, which is the axis that stays put when the
        /// arm drops to the side.
        /// </summary>
        private static void AddSockets(GameObject instance, Animator animator, float height)
        {
            var reach = height / 1.8f;
            Socket(instance, animator, RightHandSocket, HumanBodyBones.RightHand, new[] { "RightHand" }, true, 0.07f * reach, Vector3.zero);
            Socket(instance, animator, LeftHandSocket, HumanBodyBones.LeftHand, new[] { "LeftHand" }, true, 0.07f * reach, Vector3.zero);
            Socket(instance, animator, BackSocket, HumanBodyBones.UpperChest, new[] { "Spine2", "Spine1" }, false, 0f, new Vector3(0f, 0.04f, -0.14f) * reach);
        }

        private static void Socket(GameObject instance, Animator animator, string name, HumanBodyBones bone, string[] boneNames, bool pastParentBone, float along, Vector3 offset)
        {
            var parent = Bone(instance, animator, bone, boneNames);
            if (parent == null)
            {
                Debug.LogWarning($"MESHY {instance.name}: no bone for the {name} socket ({string.Join(", ", boneNames)}); props for it are skipped.");
                return;
            }

            var socket = parent.Find(name);
            if (socket == null)
            {
                socket = new GameObject(name).transform;
                socket.SetParent(parent, false);
            }

            // The palm sits a little past the wrist, along the forearm.
            var position = parent.position + (instance.transform.rotation * offset);
            var before = pastParentBone ? parent.parent : null;
            if (before != null && along > 0f)
            {
                position += (parent.position - before.position).normalized * along;
            }

            socket.SetPositionAndRotation(position, instance.transform.rotation);
        }

        /// <summary>Unity makes the LOD group itself from the _LOD0.._LODn mesh names; this is only for a model where it didn't.</summary>
        private static void EnsureLodGroup(GameObject instance)
        {
            if (instance.GetComponent<LODGroup>() != null)
            {
                return;
            }

            var levels = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Select(r => (renderer: (Renderer)r, level: LodLevel(r.name)))
                .Where(p => p.level >= 0).GroupBy(p => p.level).OrderBy(g => g.Key).ToList();
            if (levels.Count < 2)
            {
                return;
            }

            // Share of the screen's height below which the next level takes over; the last number is where it stops drawing.
            var cuts = new[] { 0.5f, 0.2f, 0.05f };
            var lods = levels.Select((g, i) => new LOD(i == levels.Count - 1 ? 0.01f : cuts[Mathf.Min(i, cuts.Length - 1)], g.Select(p => p.renderer).ToArray())).ToArray();
            var group = instance.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
        }

        private static int LodLevel(string name)
        {
            var at = name.LastIndexOf("_LOD", StringComparison.OrdinalIgnoreCase);
            return at >= 0 && int.TryParse(name.Substring(at + 4), out var level) ? level : -1;
        }

        private static Transform Bone(GameObject instance, Animator animator, HumanBodyBones bone, string[] names)
        {
            // By the Mixamo names first (with or without their prefix): they need no initialised Animator, which a
            // figure standing in the editor may not have. Then by the Humanoid mapping.
            var all = instance.GetComponentsInChildren<Transform>(true);
            var named = names.Select(n => all.FirstOrDefault(t => t.name == n || t.name.EndsWith(":" + n))).FirstOrDefault(t => t != null);
            if (named != null)
            {
                return named;
            }

            var human = animator != null && animator.avatar != null && animator.avatar.isHuman && animator.avatar.isValid;
            return human ? animator.GetBoneTransform(bone) : null;
        }

        // ---- Helpers ----

        public static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
