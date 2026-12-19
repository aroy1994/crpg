using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crpg.Unity.Art;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using P = Crpg.Unity.Art.HumanoidAnimatorParameters;

namespace Crpg.Editor
{
    /// <summary>
    /// MQ-1, MQ-7 and MQ-13: the Unity stage for the Meshy animals made in the r3 art pass (CRPG-blender-out/r3/meshy,
    /// SUMMARY section 5). The FBX files and their base-colour maps are copied in by hand first:
    ///  - MQ-7 and MQ-13 into Art/Generated/Meshy/Animals/&lt;name&gt;/ (&lt;name&gt;.fbx, T_&lt;name&gt;_BaseColor.png);
    ///  - MQ-1 over the old wildlife in Art/Generated/Wildlife/Resources/Wildlife (same names, so the .meta GUIDs and
    ///    AnimalLife's "Wildlife/crow" paths hold), with the maps in Art/Generated/Wildlife/Painted.
    /// This then sets the import (Generic rig and avatar for the quadrupeds, Humanoid for the ape, no root motion,
    /// clips named from the takes, idle and walk looping), makes a painted material per piece the way the Meshy
    /// characters get theirs (Crpg/Art/MaskTint, base colour only, moved to the lit figure shader while that look is
    /// live), an Animator controller per rigged animal (idle/walk blend, attack, hit; the dog: idle, walk, lie, wag)
    /// whose parameters are the shared humanoid ones, so <see cref="FigureAnimator"/> drives it unchanged, and a prefab
    /// with an LOD group under Meshy/Animals/Prefabs. The prefabs are listed in a <see cref="MeshyAnimalLibrary"/> in
    /// Resources, so data can name them as "meshy-animals/&lt;name&gt;". Rerunning rebuilds everything in place.
    /// Batch: Unity -batchmode -executeMethod Crpg.Editor.MeshyAnimalImport.ImportFromCommandLine
    /// Log lines start with "MESHY animals"; report in Logs/meshy-animals-import.txt.
    /// </summary>
    public static class MeshyAnimalImport
    {
        public const string Root = "Assets/_Project/Art/Generated/Meshy/Animals";
        public const string PrefabFolder = Root + "/Prefabs";
        public const string LibraryFolder = Root + "/Resources/MeshyAnimals";
        public const string LibraryPath = LibraryFolder + "/MeshyAnimalLibrary.asset";
        public const string WildlifeFolder = "Assets/_Project/Art/Generated/Wildlife/Resources/Wildlife";
        public const string WildlifeMaps = "Assets/_Project/Art/Generated/Wildlife/Painted";
        public const string ReportPath = "Logs/meshy-animals-import.txt";
        public const string Set = MeshyAnimalLibrary.Set;

        /// <summary>The dog lying on its side (MQ-7): the dog's model and clips, held in its "lie" clip.</summary>
        public const string DogLying = "dog_lying";

        public enum Rig
        {
            /// <summary>One pose, no bones: moved by code where it moves at all.</summary>
            Static,

            /// <summary>Meshy's quadruped rig: Generic.</summary>
            Quadruped,

            /// <summary>Meshy's biped rig with Mixamo bone names: Humanoid.</summary>
            Biped,

            /// <summary>MQ-1: Body with Head, WingL, WingR and Tail parts, moved by AnimalLife.</summary>
            Wildlife,
        }

        public sealed class Piece
        {
            public string Name;
            public string Queue;
            public Rig Rig;

            /// <summary>The takes in a rigged FBX, by the last part of their name (dog_Rig|dog|idle is "idle").</summary>
            public string[] Clips = new string[0];

            /// <summary>
            /// Playtest 2026-12-19 #2: degrees about Y that turn the model so its head points along the prefab's +Z
            /// (the way the game walks it). The r3 Meshy export comes out facing Unity -Z (head bone at -Z, tail at +Z,
            /// checked on every rigged animal; the statics share the same export), so the dog walked tail first. The
            /// ape keeps 0: it is Humanoid, and its clips (Root Transform Rotation based on body orientation) already
            /// face the body along the Animator's +Z.
            /// </summary>
            public float Turn = ForwardTurn;

            public bool Rigged => Rig == Rig.Quadruped || Rig == Rig.Biped;

            public string Folder => Rig == Rig.Wildlife ? WildlifeFolder : $"{Root}/{Name}";

            public string ModelPath => $"{Folder}/{Name}.fbx";
        }

        /// <summary>The turn every Meshy animal export needs: it faces -Z as it comes in.</summary>
        public const float ForwardTurn = 180f;

        /// <summary>The name of the prefab's child that holds the model (and the Animator), turned by <see cref="Piece.Turn"/>.</summary>
        public const string ModelChild = "Model";

        private static readonly string[] Fighting = { "idle", "walk", "attack", "hit" };

        /// <summary>All 27 pieces of SUMMARY section 5: 5 for MQ-7, 14 for MQ-13, 8 for MQ-1.</summary>
        public static readonly Piece[] Pieces =
        {
            new Piece { Name = "dog", Queue = "MQ-7", Rig = Rig.Quadruped, Clips = new[] { "idle", "walk", "lie", "wag" } },
            new Piece { Name = "cat_sitting", Queue = "MQ-7", Rig = Rig.Static },
            new Piece { Name = "cat_asleep", Queue = "MQ-7", Rig = Rig.Static },
            new Piece { Name = "hen", Queue = "MQ-7", Rig = Rig.Static },
            new Piece { Name = "hen_pecking", Queue = "MQ-7", Rig = Rig.Static },
            new Piece { Name = "wolf", Queue = "MQ-13", Rig = Rig.Quadruped, Clips = Fighting },
            new Piece { Name = "bear", Queue = "MQ-13", Rig = Rig.Quadruped, Clips = Fighting },
            new Piece { Name = "lynx", Queue = "MQ-13", Rig = Rig.Quadruped, Clips = Fighting },
            new Piece { Name = "boar", Queue = "MQ-13", Rig = Rig.Quadruped, Clips = Fighting },
            new Piece { Name = "badger", Queue = "MQ-13", Rig = Rig.Quadruped, Clips = Fighting },
            new Piece { Name = "ape", Queue = "MQ-13", Rig = Rig.Biped, Clips = Fighting, Turn = 0f },
            new Piece { Name = "crocodile", Queue = "MQ-13", Rig = Rig.Quadruped, Clips = Fighting },
            new Piece { Name = "horse", Queue = "MQ-13", Rig = Rig.Quadruped, Clips = Fighting },
            new Piece { Name = "drake", Queue = "MQ-13", Rig = Rig.Quadruped, Clips = Fighting },
            new Piece { Name = "hawk", Queue = "MQ-13", Rig = Rig.Static },
            new Piece { Name = "bat", Queue = "MQ-13", Rig = Rig.Static },
            new Piece { Name = "snake", Queue = "MQ-13", Rig = Rig.Static },
            new Piece { Name = "scorpion", Queue = "MQ-13", Rig = Rig.Static },
            new Piece { Name = "dromaeosaur", Queue = "MQ-13", Rig = Rig.Static },
            new Piece { Name = "crow", Queue = "MQ-1", Rig = Rig.Wildlife },
            new Piece { Name = "sparrow", Queue = "MQ-1", Rig = Rig.Wildlife },
            new Piece { Name = "owl", Queue = "MQ-1", Rig = Rig.Wildlife },
            new Piece { Name = "chicken", Queue = "MQ-1", Rig = Rig.Wildlife },
            new Piece { Name = "heron", Queue = "MQ-1", Rig = Rig.Wildlife },
            new Piece { Name = "squirrel", Queue = "MQ-1", Rig = Rig.Wildlife },
            new Piece { Name = "fish", Queue = "MQ-1", Rig = Rig.Wildlife },
            new Piece { Name = "frog", Queue = "MQ-1", Rig = Rig.Wildlife },
        };

        /// <summary>Every prefab this makes (the data's "meshy-animals/&lt;name&gt;" names): one per MQ-7/MQ-13 piece, and the lying dog.</summary>
        public static IEnumerable<string> PrefabNames => Pieces.Where(p => p.Rig != Rig.Wildlife).Select(p => p.Name).Concat(new[] { DogLying });

        public static string PrefabPath(string name) => $"{PrefabFolder}/{name}.prefab";

        public static Piece Find(string name) => Pieces.FirstOrDefault(p => p.Name == name);

        /// <summary>True for a model under Meshy/Animals: our own import settings, not the Blender kit's.</summary>
        public static bool IsAnimalPath(string path) => path != null && path.StartsWith(Root + "/", StringComparison.Ordinal);

        /// <summary>Loops while it stands or walks; a one-off otherwise (the dog's lie is held at its end).</summary>
        public static bool Loops(string clip) => clip == "idle" || clip == "walk" || clip == "wag";

        // ---- Entry points ----

        [MenuItem("CRPG/Art/Meshy/Import Animals")]
        public static void ImportMenu() => Import();

        public static void ImportFromCommandLine()
        {
            try
            {
                var problems = Import();
                EditorApplication.Exit(problems == 0 ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Imports everything; returns the number of problems (missing files, invalid avatars).</summary>
        public static int Import()
        {
            AssetDatabase.Refresh();
            var report = new StringBuilder();
            var problems = 0;
            var library = new List<MeshyAnimalLibrary.Entry>();
            MeshyCharacterBuilder.EnsureFolder(PrefabFolder);
            MeshyCharacterBuilder.EnsureFolder(LibraryFolder);
            foreach (var piece in Pieces)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(piece.ModelPath) == null)
                {
                    Line(report, $"!! {piece.Queue} {piece.Name}: no model at {piece.ModelPath} (copy it from r3/meshy/out first)");
                    problems++;
                    continue;
                }

                try
                {
                    if (piece.Rig == Rig.Wildlife)
                    {
                        problems += Wildlife(piece, report);
                        continue;
                    }

                    EnsureImport(piece);
                    Avatar avatar = null;
                    if (piece.Rigged)
                    {
                        problems += SetClips(piece, report);
                        avatar = piece.Rig == Rig.Biped
                            ? MeshyCharacterBuilder.CheckAvatar(piece.ModelPath)
                            : AssetDatabase.LoadAllAssetsAtPath(piece.ModelPath).OfType<Avatar>().FirstOrDefault();
                        if (avatar == null || !avatar.isValid)
                        {
                            Line(report, $"!! {piece.Name}: no valid avatar");
                            problems++;
                        }
                    }

                    var material = BuildMaterial(piece.Name, $"{piece.Folder}/T_{piece.Name}_BaseColor.png", $"{piece.Folder}/M_{piece.Name}.mat", report, ref problems);
                    var controller = piece.Rigged ? BuildController(piece, $"{piece.Folder}/{piece.Name}.controller", report, ref problems) : null;
                    var prefab = BuildPrefab(piece, piece.Name, controller, avatar, material, report);
                    library.Add(new MeshyAnimalLibrary.Entry { name = piece.Name, prefab = prefab, turn = piece.Turn });
                    if (piece.Name == "dog")
                    {
                        var lying = BuildLyingController(piece, $"{piece.Folder}/{DogLying}.controller", report, ref problems);
                        library.Add(new MeshyAnimalLibrary.Entry { name = DogLying, prefab = BuildPrefab(piece, DogLying, lying, avatar, material, report), turn = piece.Turn });
                    }
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    Line(report, $"!! {piece.Name}: {e.Message}");
                    problems++;
                }
            }

            WriteLibrary(library);
            AssetDatabase.SaveAssets();
            Line(report, $"{library.Count} prefabs in {LibraryPath}; {problems} problem(s).");
            Directory.CreateDirectory("Logs");
            File.WriteAllText(ReportPath, report.ToString());
            return problems;
        }

        private static void Line(StringBuilder report, string line)
        {
            report.AppendLine(line);
            if (line.StartsWith("!!", StringComparison.Ordinal))
            {
                Debug.LogWarning("MESHY animals " + line);
            }
            else
            {
                Debug.Log("MESHY animals " + line);
            }
        }

        // ---- Import settings ----

        /// <summary>What the postprocessor sets on every import; true when the importer already had it.</summary>
        public static bool Apply(ModelImporter importer, Piece piece)
        {
            var before = (importer.animationType, importer.importAnimation, importer.materialImportMode, importer.bakeAxisConversion, importer.avatarSetup);
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.isReadable = false;
            importer.addCollider = false;
            importer.optimizeGameObjects = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None; // the prefab gets the painted material
            importer.importAnimation = piece.Rigged;
            importer.animationType = piece.Rig == Rig.Biped ? ModelImporterAnimationType.Human
                : piece.Rig == Rig.Quadruped ? ModelImporterAnimationType.Generic
                : ModelImporterAnimationType.None;
            if (piece.Rigged)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.motionNodeName = string.Empty; // no root motion: the game moves the animal, the walk plays in place
            }

            return before == (importer.animationType, importer.importAnimation, importer.materialImportMode, importer.bakeAxisConversion, importer.avatarSetup);
        }

        private static void EnsureImport(Piece piece)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(piece.ModelPath);
            if (!Apply(importer, piece))
            {
                importer.SaveAndReimport(); // imported before the postprocessor below was compiled
            }
        }

        /// <summary>One clip per take, named by the take's last part, idle and walk (and the dog's wag) looping.</summary>
        private static int SetClips(Piece piece, StringBuilder report)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(piece.ModelPath);
            var takes = importer.defaultClipAnimations;
            var clips = takes.Select(take =>
            {
                take.name = ClipName(take.takeName);
                take.loopTime = Loops(take.name);
                take.loopPose = false;
                take.lockRootRotation = true;
                take.lockRootHeightY = true;
                take.lockRootPositionXZ = true;
                return take;
            }).ToArray();
            var names = clips.Select(c => c.name).ToList();
            var missing = piece.Clips.Where(c => !names.Contains(c)).ToList();
            var current = importer.clipAnimations.Select(c => $"{c.name}:{c.loopTime}").OrderBy(n => n);
            if (!current.SequenceEqual(clips.Select(c => $"{c.name}:{c.loopTime}").OrderBy(n => n)))
            {
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }

            Line(report, $"{piece.Queue} {piece.Name}: {piece.Rig}, clips {string.Join(", ", names)}{(missing.Count > 0 ? $"; !! MISSING {string.Join(", ", missing)}" : string.Empty)}");
            return missing.Count;
        }

        public static string ClipName(string take) => take == null ? null : take.Substring(take.LastIndexOf('|') + 1);

        private static AnimationClip Clip(Piece piece, string name) =>
            AssetDatabase.LoadAllAssetsAtPath(piece.ModelPath).OfType<AnimationClip>().FirstOrDefault(c => c.name == name);

        // ---- Material ----

        /// <summary>
        /// The Meshy characters' painted material (<see cref="MeshyCharacterBuilder.BuildMaterial"/>): Crpg/Art/MaskTint
        /// with the base texture used as it is, the painted look on and a thin ink line; then the lit figure shader
        /// while that look is live.
        /// </summary>
        private static Material BuildMaterial(string name, string texturePath, string path, StringBuilder report, ref int problems)
        {
            var shader = Shader.Find("Crpg/Art/MaskTint") ?? throw new InvalidOperationException("Shader Crpg/Art/MaskTint didn't compile.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            var baseColor = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (baseColor == null)
            {
                Line(report, $"!! {name}: no {texturePath}; the material is plain white");
                problems++;
            }

            material.SetTexture("_Texture2", baseColor);
            material.SetFloat("_BaseOnly", 1f);
            material.EnableKeyword("_BASE_ONLY");
            material.SetFloat("_Painted", 1f);
            material.EnableKeyword("_PAINTED");
            material.SetFloat("_BaseSmoothness", 0.15f);
            material.SetFloat("_OutlineWidth", 0.0025f);
            EditorUtility.SetDirty(material);
            Art.ArtLookConverter.FinishFigure(material);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        // ---- Controllers ----

        /// <summary>
        /// Locomotion (idle, walk, and walk again for a run, on Gait, at MoveRate), then one-offs from anywhere: every
        /// attack trigger plays "attack", both hit triggers play "hit". The dog has no fight clips: it lies down while
        /// Lie is set and wags while Wag is set. The names are <see cref="HumanoidAnimatorParameters"/>' own.
        /// </summary>
        private static AnimatorController BuildController(Piece piece, string path, StringBuilder report, ref int problems)
        {
            var controller = Fresh(path);
            var machine = controller.layers[0].stateMachine;
            controller.AddParameter(P.Speed, AnimatorControllerParameterType.Float);
            controller.AddParameter(P.Gait, AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter { name = P.MoveRate, type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var idle = Clip(piece, "idle");
            var walk = Clip(piece, "walk");
            if (idle == null || walk == null)
            {
                Line(report, $"!! {piece.Name}: no idle or walk clip");
                problems++;
            }

            var locomotion = controller.CreateBlendTreeInController(P.LocomotionState, out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = P.Gait;
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, 1f);
            tree.AddChild(walk, 2f);
            locomotion.speedParameter = P.MoveRate;
            locomotion.speedParameterActive = true;
            machine.defaultState = locomotion;

            if (piece.Name == "dog")
            {
                controller.AddParameter("Lie", AnimatorControllerParameterType.Bool);
                controller.AddParameter("Wag", AnimatorControllerParameterType.Bool);
                Held(machine, locomotion, Clip(piece, "lie"), "lie", "Lie", new Vector2(300, -120));
                Held(machine, locomotion, Clip(piece, "wag"), "wag", "Wag", new Vector2(300, -200));
            }
            else
            {
                foreach (var trigger in P.Triggers)
                {
                    controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
                }

                OneShot(machine, locomotion, Clip(piece, "attack"), "attack", new[] { P.AttackSlash, P.AttackStab, P.AttackGreat, P.Bow, P.Throw, P.Cast }, 0);
                OneShot(machine, locomotion, Clip(piece, "hit"), "hit", new[] { P.HitA, P.HitB }, 1);
            }

            EditorUtility.SetDirty(controller);
            return controller;
        }

        /// <summary>The lying dog: its lie clip, started at its end so it is already down when the scene opens.</summary>
        private static AnimatorController BuildLyingController(Piece piece, string path, StringBuilder report, ref int problems)
        {
            var controller = Fresh(path);
            var machine = controller.layers[0].stateMachine;
            var lie = Clip(piece, "lie");
            if (lie == null)
            {
                Line(report, "!! dog: no lie clip for the lying dog");
                problems++;
            }

            var state = machine.AddState("lie", new Vector2(300, 0));
            state.motion = lie;
            state.cycleOffset = 0.99f;
            machine.defaultState = state;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimatorController Fresh(string path)
        {
            // Rebuilt in place, so anything pointing at it (the GUID) keeps working.
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path) ?? AnimatorController.CreateAnimatorControllerAtPath(path);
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

            foreach (var old in AssetDatabase.LoadAllAssetsAtPath(path).OfType<BlendTree>().ToList())
            {
                UnityEngine.Object.DestroyImmediate(old, true);
            }

            return controller;
        }

        private static void OneShot(AnimatorStateMachine machine, AnimatorState back, Motion clip, string name, IEnumerable<string> triggers, int row)
        {
            var state = machine.AddState(name, new Vector2(650, row * 60));
            state.motion = clip;
            foreach (var trigger in triggers)
            {
                var enter = machine.AddAnyStateTransition(state);
                enter.hasExitTime = false;
                enter.duration = 0.1f;
                enter.canTransitionToSelf = false;
                enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);
            }

            var leave = state.AddTransition(back);
            leave.hasExitTime = true;
            leave.exitTime = 0.9f;
            leave.duration = 0.2f;
        }

        private static void Held(AnimatorStateMachine machine, AnimatorState from, Motion clip, string name, string flag, Vector2 at)
        {
            var state = machine.AddState(name, at);
            state.motion = clip;
            var enter = from.AddTransition(state);
            enter.hasExitTime = false;
            enter.duration = 0.3f;
            enter.AddCondition(AnimatorConditionMode.If, 0f, flag);
            var leave = state.AddTransition(from);
            leave.hasExitTime = false;
            leave.duration = 0.3f;
            leave.AddCondition(AnimatorConditionMode.IfNot, 0f, flag);
        }

        // ---- Prefab ----

        private static GameObject BuildPrefab(Piece piece, string name, RuntimeAnimatorController controller, Avatar avatar, Material material, StringBuilder report)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(piece.ModelPath);
            var root = new GameObject(name);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                // Playtest 2026-12-19 #2: the model (and its Animator) sits on a child turned to face the root's +Z,
                // the way the game walks and turns the root. The turn can't go on the root (the game sets that) or on
                // the rig node (the clips key it), and the Animator's own transform is never animated.
                instance.name = ModelChild;
                instance.transform.SetParent(root.transform, false);
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.Euler(0f, piece.Turn, 0f);
                foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
                {
                    UnityEngine.Object.DestroyImmediate(collider);
                }

                foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.sharedMaterials = Enumerable.Repeat(material, Mathf.Max(1, renderer.sharedMaterials.Length)).ToArray();
                    if (renderer is SkinnedMeshRenderer skinned)
                    {
                        skinned.updateWhenOffscreen = false;
                    }
                }

                if (controller != null)
                {
                    var animator = instance.GetComponent<Animator>();
                    if (animator == null)
                    {
                        animator = instance.AddComponent<Animator>();
                    }

                    animator.avatar = avatar;
                    animator.runtimeAnimatorController = controller;
                    animator.applyRootMotion = false;
                    animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                }

                var lods = Lods(root);
                var bounds = Bounds(root);
                var triangles = root.GetComponentsInChildren<Renderer>(true).Sum(Triangles);
                var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(name));
                Line(report, $"  {name}: {PrefabPath(name)}, {bounds.size.x:0.00} x {bounds.size.y:0.00} x {bounds.size.z:0.00} m, turned {piece.Turn:0} degrees, {lods} LOD level(s), {triangles} triangles in all{(controller != null ? ", " + controller.name + ".controller" : string.Empty)}");
                return saved;
            }
            finally
            {
                if (instance != null)
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                }

                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// An LOD group from the _LOD0 / _LOD1 mesh names (the bat, cut into wings, has one level and no group). The
        /// animals are small on screen from the game camera, so the first level holds down to 2% of the screen's height.
        /// </summary>
        private static int Lods(GameObject instance)
        {
            var levels = instance.GetComponentsInChildren<Renderer>(true)
                .Select(r => (renderer: r, level: LodLevel(r.name)))
                .Where(p => p.level >= 0).GroupBy(p => p.level).OrderBy(g => g.Key).ToList();
            if (levels.Count < 2)
            {
                return 1;
            }

            var cuts = new[] { 0.02f, 0.002f };
            var group = instance.GetComponent<LODGroup>();
            if (group == null)
            {
                group = instance.AddComponent<LODGroup>();
            }

            group.SetLODs(levels.Select((g, i) => new LOD(cuts[Mathf.Min(i, cuts.Length - 1)], g.Select(p => p.renderer).ToArray())).ToArray());
            group.RecalculateBounds();
            return levels.Count;
        }

        private static int LodLevel(string name)
        {
            var at = name.LastIndexOf("_LOD", StringComparison.OrdinalIgnoreCase);
            return at >= 0 && int.TryParse(name.Substring(at + 4), out var level) ? level : -1;
        }

        private static Bounds Bounds(GameObject instance)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            var bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds();
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds;
        }

        private static int Triangles(Renderer renderer)
        {
            var mesh = renderer is SkinnedMeshRenderer skinned ? skinned.sharedMesh
                : renderer.GetComponent<MeshFilter>() != null ? renderer.GetComponent<MeshFilter>().sharedMesh : null;
            return mesh != null ? (int)Enumerable.Range(0, mesh.subMeshCount).Sum(i => (long)mesh.GetIndexCount(i) / 3) : 0;
        }

        private static void WriteLibrary(List<MeshyAnimalLibrary.Entry> entries)
        {
            var library = AssetDatabase.LoadAssetAtPath<MeshyAnimalLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<MeshyAnimalLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            library.SetAll(entries.Where(e => e.prefab != null));
            EditorUtility.SetDirty(library);
        }

        // ---- MQ-1 wildlife ----

        /// <summary>
        /// The wildlife keep their old import (the Blender kit's, no rig: AnimalLife moves their parts). Each material
        /// in the FBX (M_crow, M_crow_Wing) is pointed at a painted material made from its map, so the birds keep their
        /// Meshy colours; AnimalLife then leaves them be instead of laying the old vertex-colour material over them.
        /// </summary>
        private static int Wildlife(Piece piece, StringBuilder report)
        {
            var problems = 0;
            var importer = (ModelImporter)AssetImporter.GetAtPath(piece.ModelPath);
            var names = AssetDatabase.LoadAssetAtPath<GameObject>(piece.ModelPath).GetComponentsInChildren<Renderer>(true)
                .SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.name).Distinct().ToList();
            if (names.Count == 0)
            {
                names.Add($"M_{piece.Name}");
            }

            var changed = false;
            foreach (var name in names)
            {
                var map = $"{WildlifeMaps}/T_{name.Substring(name.StartsWith("M_", StringComparison.Ordinal) ? 2 : 0)}_BaseColor.png";
                var material = BuildMaterial(name, map, $"{WildlifeMaps}/{name}.mat", report, ref problems);
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), name);
                if (!importer.GetExternalObjectMap().TryGetValue(id, out var current) || current != material)
                {
                    importer.AddRemap(id, material);
                    changed = true;
                }
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }

            var parts = AssetDatabase.LoadAssetAtPath<GameObject>(piece.ModelPath).GetComponentsInChildren<Transform>(true).Select(t => t.name)
                .Where(n => n == "Body" || n == "Head" || n == "WingL" || n == "WingR" || n == "Tail").ToList();
            Line(report, $"MQ-1 {piece.Name}: materials {string.Join(", ", names)}; parts {string.Join(", ", parts)}");
            // A one-root FBX comes in with its root (Body) renamed to the file name; AnimalLife uses the model root then.
            if (!parts.Contains("Body") && piece.Name != "frog" && !parts.Any())
            {
                Line(report, $"!! {piece.Name}: no Body part");
                problems++;
            }

            return problems;
        }
    }

    /// <summary>MQ-7 / MQ-13: the import settings for the Meshy animals, on every import (KitModelImporter leaves them alone).</summary>
    public sealed class MeshyAnimalModelImporter : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!MeshyAnimalImport.IsAnimalPath(assetPath))
            {
                return;
            }

            var piece = MeshyAnimalImport.Find(Path.GetFileNameWithoutExtension(assetPath));
            if (piece != null)
            {
                MeshyAnimalImport.Apply((ModelImporter)assetImporter, piece);
            }
        }
    }
}
