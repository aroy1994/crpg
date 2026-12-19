using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// FF-A, clips wired 2026-12-18: the Mixamo "life" clips (sit, sleep, lean, work, carry, social, small life, the
    /// party's touches) and the few made from them here.
    ///  1. <see cref="CopyAll"/> copies the owner's downloads from Tools/Mixamo/_incoming/ (laptop-only) into
    ///     Assets/ThirdParty/Animations/Mixamo/Life/ (git-ignored) under game names. The owner's files are never moved
    ///     or renamed. <see cref="MixamoAnimationImporter"/> sets each copy up as Humanoid, in place, on first import.
    ///  2. <see cref="MakeVariants"/> saves the made clips as .anim beside them:
    ///     - seated clips moved onto the seat (Mixamo makes them with the seat at the feet' origin, but a use spot is
    ///       where the body stands before sitting, so they're lined up with the end of Stand To Sit);
    ///     - Sitting Drinking without its 4.7 s walk to the chair;
    ///     - a held sleeping pose at the end of Lying Down (beds), and Sleeping Idle moved onto the bedroll;
    ///     - keyframed work clips Mixamo has no clip for (hammer, chop, sweep, stir, knead, scrub, warm hands, read):
    ///       a base clip with a few arm and back muscles swung by sine curves. These are first passes, made without a
    ///       look in Unity: the numbers are in <see cref="Overlays"/>.
    ///  3. <see cref="HumanoidControllerBuilder"/> makes one Animator state per "Life_" clip; data names them in
    ///     settings.world-life.json (animation.clips[].state).
    /// Batch: Unity -batchmode -executeMethod Crpg.Editor.LifeClipLibrary.ImportFromCommandLine
    /// </summary>
    public static class LifeClipLibrary
    {
        public const string Incoming = "Tools/Mixamo/_incoming/";
        public const string Folder = MixamoAnimationImporter.Folder + "Life/";

        /// <summary>States start with this; "Src_" copies are only sources for a made clip.</summary>
        public const string StatePrefix = "Life_";
        public const string SourcePrefix = "Src_";

        /// <summary>The clip the seated clips line up with: their first frame sits where Stand To Sit ends.</summary>
        public const string SitDown = "Life_Sit_Down";

        /// <summary>The owner's download (path under _incoming), the game name, and whether it repeats.</summary>
        public static readonly (string file, string name, bool loop)[] Copies =
        {
            // Sit
            ("Sit/Stand To Sit.fbx", SitDown, false),
            ("Sit/Sit To Stand.fbx", "Src_Sit_Up", false),
            ("Sit/Seated Idle.fbx", "Src_Sit_Idle", true),
            // The loose "Sitting Idle.fbx" is the same clip as existing/ (4.30 s, same poses): existing/ is used.
            ("existing/X Bot@Sitting Idle.fbx", "Src_Sit_Idle2", true),
            ("existing/X Bot@Sitting Talking.fbx", "Src_Sit_Talk", true),
            ("Social/Talking.fbx", "Src_Sit_Talk2", true), // this "Talking" is seated (hips at 0.64 m)
            ("Sit/Sitting Laughing.fbx", "Src_Sit_Laugh", true),
            ("Sit/Sitting Drinking.fbx", "Src_Sit_Drink", false),
            ("Sit/Sitting Clap.fbx", "Src_Sit_Clap", true),
            ("Sit/Sitting Disapproval.fbx", "Src_Sit_Disapproval", true),
            ("Sit/Sitting Angry.fbx", "Src_Sit_Angry", true),
            ("Sit/Sitting Rubbing Arm.fbx", "Src_Sit_RubArm", true),
            ("Sit/Sitting Yell.fbx", "Src_Sit_Yell", true),
            ("Social/Standing Clap.fbx", "Src_Sit_StandClap", false), // rises from a seat, claps, sits again
            ("Work/Writing.fbx", "Src_Sit_Write", true),
            ("Work/Typing.fbx", "Src_Sit_Ledger", true),
            // Sleep
            ("Sleep/Lying Down.fbx", "Life_Sleep_LieDown", false), // ends lying at bed height (hips 0.8 m)
            ("Sleep/Sleeping Idle.fbx", "Src_Sleep_Ground", true),
            ("Sleep/Laying Sleeping.fbx", "Life_Sleep_Laying", true),
            ("Sleep/Standing Up.fbx", "Life_Sleep_GetUp", false),
            ("existing/X Bot@Getting Up.fbx", "Life_Sleep_GetUpBack", false),
            // Lean
            ("Lean/Leaning On A Wall.fbx", "Life_Lean_Rail", true),
            ("existing/X Bot@Leaning.fbx", "Life_Lean_Wall", true),
            // Work
            ("Work/Dig And Plant Seeds.fbx", "Life_Work_PlantSeeds", true),
            ("Work/Plant A Plant.fbx", "Life_Work_Plant", true),
            ("Work/Pull Plant.fbx", "Life_Work_PullPlant", true),
            ("Work/Pulling A Rope.fbx", "Life_Work_HaulRope", true),
            ("Work/Pull Heavy Object.fbx", "Life_Work_PullHeavy", true),
            ("Work/Fishing Cast.fbx", "Life_Work_FishCast", false),
            ("Work/Fishing Idle.fbx", "Life_Work_FishIdle", true),
            ("Work/Wheelbarrow Walk.fbx", "Life_Work_BarrowWalk", true),
            ("Work/Wheelbarrow Idle.fbx", "Life_Work_BarrowIdle", true),
            ("Work/Wheelbarrow Dump.fbx", "Life_Work_BarrowDump", false),
            ("existing/X Bot@Digging.fbx", "Life_Work_Dig", true),
            ("existing/X Bot@Pushing.fbx", "Life_Work_Push", false),
            ("existing/X Bot@Idle.fbx", "Src_Stand_Idle", true),
            // Carry
            ("Carry/Carrying.fbx", "Life_Carry_Walk", true),
            ("Carry/Carrying Turn.fbx", "Life_Carry_Turn", false),
            ("Carry/Box Idle.fbx", "Life_Carry_Idle", true),
            ("Carry/Box Turn.fbx", "Life_Carry_BoxTurn", false),
            ("Carry/Lifting.fbx", "Life_Carry_Lift", false),
            ("Carry/Lifting Object.fbx", "Life_Carry_LiftObject", false),
            ("Carry/Picking Up Object.fbx", "Life_Carry_PickUp", false),
            ("Carry/Holding Idle.fbx", "Life_Carry_HoldIdle", true),
            ("Carry/Holding Walk.fbx", "Life_Carry_HoldWalk", true),
            ("existing/X Bot@Picking Up.fbx", "Life_Carry_PickUpGround", false),
            // Social
            ("existing/X Bot@Talking.fbx", "Life_Social_Talk", true),
            ("existing/X Bot@Standing Arguing.fbx", "Life_Social_Argue", true),
            ("existing/X Bot@Pointing Gesture.fbx", "Life_Social_Point", false),
            ("existing/X Bot@Cheering.fbx", "Life_Social_Cheer", false),
            ("Social/Agreeing.fbx", "Life_Social_Agree", false),
            ("Social/Angry Gesture.fbx", "Life_Social_AngryGesture", false),
            ("Social/Angry Point.fbx", "Life_Social_AngryPoint", false),
            ("Social/Beckoning.fbx", "Life_Social_Beckon", false),
            ("Social/Clapping.fbx", "Life_Social_Clap", true),
            ("Social/Crying.fbx", "Life_Social_Cry", true),
            ("Social/Guitar Playing.fbx", "Life_Social_Guitar", true),
            ("Social/Laughing.fbx", "Life_Social_Laugh", true),
            ("Social/Playing The Violin.fbx", "Life_Social_Fiddle", true),
            ("Social/Quick Formal Bow.fbx", "Life_Social_BowFormal", false),
            ("Social/Quick Informal Bow.fbx", "Life_Social_BowInformal", false),
            ("Social/Shaking Hands 2.fbx", "Life_Social_Handshake", false),
            ("Social/Shaking Head No.fbx", "Life_Social_ShakeHead", false),
            ("Social/Shrugging.fbx", "Life_Social_Shrug", false),
            ("Social/Standing Greeting.fbx", "Life_Social_Greet", false),
            ("Social/Thoughtful Head Shake.fbx", "Life_Social_Thoughtful", false),
            ("Social/Waving.fbx", "Life_Social_Wave", false),
            // Small life
            ("Life/Neck Stretching.fbx", "Life_Small_NeckStretch", false),
            ("Life/Arm Stretching.fbx", "Life_Small_Stretch", false),
            ("Life/Yawn.fbx", "Life_Small_Yawn", false),
            ("Life/Drunk Idle Variation.fbx", "Life_Small_DrunkIdle", true),
            ("Life/Drunk Walk.fbx", "Life_Small_DrunkWalk", true),
            ("Life/Praying.fbx", "Life_Small_PrayStanding", true),
            ("existing/X Bot@Looking Around.fbx", "Life_Small_LookAround", true),
            ("existing/X Bot@Bored.fbx", "Life_Small_Bored", true),
            ("existing/X Bot@Searching Pockets.fbx", "Life_Small_CheckPouch", false),
            // The party
            ("Party/Kneeling Down.fbx", "Life_Kneel_Down", false),
            ("Party/Kneel.fbx", "Life_Party_KneelBrief", false), // kneels, stays a moment, stands
            ("Party/Kneeling Pointing.fbx", "Life_Party_SearchBody", true),
            ("Party/Open Door Outwards.fbx", "Life_Party_DoorOut", false),
            ("Party/Opening Door Inwards.fbx", "Life_Party_DoorIn", false),
            ("Party/Opening.fbx", "Life_Party_OpenChest", false),
            ("Party/Climbing Ladder.fbx", "Life_Party_Climb", true),
            ("Party/Start Climbing Ladder.fbx", "Life_Party_ClimbStart", false),
            ("Party/Climbing To Top.fbx", "Life_Party_ClimbTop", false),
            ("Party/Throwing.fbx", "Life_Party_Dice", false),
            ("Work/Pulling Lever.fbx", "Life_Party_Lever", false),
            ("existing/X Bot@Drinking.fbx", "Life_Party_Drink", false),
            ("existing/X Bot@Opening A Lid.fbx", "Life_Party_OpenLid", false),
            // Sneaking (GG-1's sneak mode)
            ("existing/X Bot@Sneak Walk.fbx", "Sneak_Walk", true),
            // Not copied: "Party/Throw.fbx" (the same clip as Attack_Throw), the loose top-level copies (the
            // subfolders hold the same files) and "Sit To Stand (1).fbx" (a duplicate).
        };

        /// <summary>Clips that repeat (the importer reads this).</summary>
        public static IEnumerable<string> LoopingNames => Copies.Where(c => c.loop).Select(c => c.name);

        private enum Op
        {
            Seat,
            SeatTurned,
            Hold,
            Same,
            Overlay,
        }

        private sealed class Variant
        {
            public string Name;
            public string Base;
            public Op Op;
            public bool Loop = true;
            public float From;
            public int Cycles = 1;
            public (string muscle, float add, float swing, float phase)[] Muscles;
        }

        private static Variant Seat(string name, bool loop = true) => new Variant { Name = name, Base = SourcePrefix + name.Substring(StatePrefix.Length), Op = Op.Seat, Loop = loop };

        private static Variant Overlay(string name, string baseClip, int cycles, params (string, float, float, float)[] muscles) =>
            new Variant { Name = name, Base = baseClip, Op = Op.Overlay, Cycles = cycles, Muscles = muscles };

        private const float Pi = Mathf.PI;

        /// <summary>
        /// Made clips. Overlay muscles: (Unity muscle name, added to the base clip, sine swing, sine phase in radians),
        /// the sine running <c>Cycles</c> times over the clip. Muscle values are Unity's -1..1 humanoid ranges.
        /// </summary>
        private static readonly Variant[] Overlays =
        {
            Seat("Life_Sit_Up", loop: false),
            Seat("Life_Sit_Idle"), Seat("Life_Sit_Idle2"), Seat("Life_Sit_Talk"), Seat("Life_Sit_Talk2"),
            Seat("Life_Sit_Laugh"), Seat("Life_Sit_Clap"), Seat("Life_Sit_Disapproval"), Seat("Life_Sit_Angry"),
            Seat("Life_Sit_RubArm"), Seat("Life_Sit_Yell"), Seat("Life_Sit_StandClap", loop: false),
            Seat("Life_Sit_Write"), Seat("Life_Sit_Ledger"),
            // The drinker walks 2.9 m and turns round before sitting at 4.7 s: keep the drinking, face it forward.
            new Variant { Name = "Life_Sit_Drink", Base = "Src_Sit_Drink", Op = Op.SeatTurned, From = 4.7f },
            // A bedroll is a seat-sized step behind its use spot, like a bench.
            new Variant { Name = "Life_Sleep_Ground", Base = "Src_Sleep_Ground", Op = Op.Seat },
            new Variant { Name = "Life_Sleep_Bed", Base = "Life_Sleep_LieDown", Op = Op.Hold },
            // The builder's Kneel_Idle state is tied to the Kneel switch; this copy is free to cross-fade into.
            new Variant { Name = "Life_Kneel_Idle", Base = "Kneel_Idle", Op = Op.Same },

            // Keyframed work (Mixamo has none): first passes, to be checked on a figure in Unity.
            Overlay("Life_Work_Hammer", "Src_Stand_Idle", 2,
                ("Right Arm Front-Back", 0.45f, 0f, 0f), ("Right Arm Down-Up", 0.35f, 0.45f, 0f), ("Right Forearm Stretch", -0.35f, 0.35f, 0f),
                ("Left Arm Front-Back", 0.35f, 0f, 0f), ("Left Forearm Stretch", -0.4f, 0f, 0f), ("Spine Front-Back", 0.1f, 0.08f, Pi)),
            Overlay("Life_Work_Chop", "Src_Stand_Idle", 2,
                ("Right Arm Front-Back", 0.5f, 0f, 0f), ("Left Arm Front-Back", 0.5f, 0f, 0f), ("Right Arm Down-Up", 0.4f, 0.55f, 0f),
                ("Left Arm Down-Up", 0.4f, 0.55f, 0f), ("Spine Front-Back", 0.1f, 0.15f, Pi), ("Chest Front-Back", 0f, 0.1f, Pi)),
            Overlay("Life_Work_Sweep", "Src_Stand_Idle", 2,
                ("Right Arm Front-Back", 0.4f, 0f, 0f), ("Left Arm Front-Back", 0.4f, 0f, 0f), ("Right Forearm Stretch", -0.2f, 0f, 0f),
                ("Left Forearm Stretch", -0.2f, 0f, 0f), ("Spine Twist Left-Right", 0f, 0.35f, 0f), ("Chest Twist Left-Right", 0f, 0.2f, 0f),
                ("Spine Front-Back", 0.15f, 0f, 0f)),
            Overlay("Life_Work_Stir", "Src_Stand_Idle", 3,
                ("Right Arm Front-Back", 0.45f, 0.1f, 0f), ("Right Arm Down-Up", 0f, 0.1f, Pi / 2f), ("Right Forearm Stretch", -0.4f, 0f, 0f),
                ("Spine Front-Back", 0.15f, 0f, 0f)),
            Overlay("Life_Work_Knead", "Src_Stand_Idle", 3,
                ("Right Arm Front-Back", 0.4f, 0.08f, 0f), ("Left Arm Front-Back", 0.4f, 0.08f, Pi), ("Right Forearm Stretch", -0.3f, 0.15f, 0f),
                ("Left Forearm Stretch", -0.3f, 0.15f, Pi), ("Spine Front-Back", 0.2f, 0.05f, 0f)),
            Overlay("Life_Kneel_WarmHands", "Kneel_Idle", 2,
                ("Right Arm Front-Back", 0.55f, 0f, 0f), ("Left Arm Front-Back", 0.55f, 0f, 0f), ("Right Forearm Stretch", -0.25f, 0f, 0f),
                ("Left Forearm Stretch", -0.25f, 0f, 0f), ("Right Hand Down-Up", 0.3f, 0f, 0f), ("Left Hand Down-Up", 0.3f, 0f, 0f),
                ("Right Forearm Twist In-Out", 0f, 0.1f, 0f), ("Left Forearm Twist In-Out", 0f, 0.1f, Pi)),
            Overlay("Life_Work_Scrub", "Kneel_Idle", 5,
                ("Spine Front-Back", 0.3f, 0f, 0f), ("Right Arm Front-Back", 0.5f, 0.12f, 0f), ("Left Arm Front-Back", 0.5f, 0.12f, Pi),
                ("Right Forearm Stretch", -0.1f, 0.2f, 0f), ("Left Forearm Stretch", -0.1f, 0.2f, Pi)),
            Overlay("Life_Party_Read", "Life_Carry_HoldIdle", 3,
                ("Head Nod Down-Up", -0.35f, 0f, 0f), ("Neck Nod Down-Up", -0.2f, 0f, 0f), ("Head Turn Left-Right", 0f, 0.08f, 0f)),
        };

        [MenuItem("CRPG/Art/Import Life Clips (FF-A)")]
        public static void ImportMenu() => Import();

        public static void ImportFromCommandLine()
        {
            try
            {
                var ok = Import();
                EditorApplication.Exit(ok ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Copies, imports, makes the variants and rebuilds the shared humanoid controller.</summary>
        public static bool Import()
        {
            CopyAll();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            MakeVariants();
            return HumanoidControllerBuilder.Build() != null;
        }

        /// <summary>Copies each download missing from the game folder, or newer than the copy there.</summary>
        public static int CopyAll()
        {
            Directory.CreateDirectory(Folder);
            int copied = 0, missing = 0;
            foreach (var (file, name, _) in Copies)
            {
                var from = Incoming + file;
                var to = Folder + name + ".fbx";
                if (!File.Exists(from))
                {
                    Debug.LogWarning($"LIFE {name}: {from} is missing (the downloads are laptop-only).");
                    missing++;
                    continue;
                }

                if (File.Exists(to) && File.GetLastWriteTimeUtc(to) >= File.GetLastWriteTimeUtc(from))
                {
                    continue;
                }

                File.Copy(from, to, true);
                copied++;
            }

            Debug.Log($"LIFE copied {copied} clip(s) into {Folder}; {missing} missing; {Copies.Length} listed.");
            return copied;
        }

        /// <summary>Makes each clip in <see cref="Overlays"/> that is missing or older than its source.</summary>
        public static void MakeVariants()
        {
            if (!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
            {
                return;
            }

            var report = new StringBuilder("LIFE made clips:\n");
            var sitDown = Clip(SitDown);
            foreach (var variant in Overlays)
            {
                var source = Clip(variant.Base);
                var sourcePath = source != null ? AssetDatabase.GetAssetPath(source) : null;
                if (source == null)
                {
                    report.AppendLine($"  {variant.Name}: SKIPPED, no {variant.Base}");
                    continue;
                }

                if ((variant.Op == Op.Seat || variant.Op == Op.SeatTurned) && sitDown == null)
                {
                    report.AppendLine($"  {variant.Name}: SKIPPED, no {SitDown} to line it up with");
                    continue;
                }

                var path = Folder + variant.Name + ".anim";
                if (File.Exists(path) && File.GetLastWriteTimeUtc(path) > File.GetLastWriteTimeUtc(sourcePath))
                {
                    continue;
                }

                var clip = Make(variant, source, sitDown);
                if (File.Exists(path))
                {
                    AssetDatabase.DeleteAsset(path);
                }

                AssetDatabase.CreateAsset(clip, path);
                report.AppendLine($"  {variant.Name}: {variant.Op} from {variant.Base}, {clip.length:0.00} s{(variant.Loop ? ", loops" : string.Empty)}");
            }

            AssetDatabase.SaveAssets();
            Debug.Log(report.ToString());
        }

        /// <summary>A life clip by name: a made .anim first, then a copied .fbx, then the older Mixamo copies (Kneel_Idle).</summary>
        public static AnimationClip Clip(string name)
        {
            foreach (var path in new[] { Folder + name + ".anim", MixamoAnimationImporter.Folder + name + ".anim" })
            {
                var made = File.Exists(path) ? AssetDatabase.LoadAssetAtPath<AnimationClip>(path) : null;
                if (made != null)
                {
                    return made;
                }
            }

            foreach (var path in new[] { Folder + name + ".fbx", MixamoAnimationImporter.Folder + name + ".fbx" })
            {
                if (File.Exists(path))
                {
                    var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => c.name == name);
                    if (clip != null)
                    {
                        return clip;
                    }
                }
            }

            return null;
        }

        /// <summary>Every clip that becomes an Animator state: the "Life_" names, made ones in place of their sources.</summary>
        public static IEnumerable<AnimationClip> StateClips()
        {
            var names = Copies.Select(c => c.name).Concat(Overlays.Select(v => v.Name)).Where(n => n.StartsWith(StatePrefix)).Distinct();
            foreach (var name in names.OrderBy(n => n))
            {
                var clip = Clip(name);
                if (clip != null)
                {
                    yield return clip;
                }
            }
        }

        // ---- Making ----

        private static AnimationClip Make(Variant variant, AnimationClip source, AnimationClip sitDown)
        {
            var rate = source.frameRate > 0f ? source.frameRate : 30f;
            var from = variant.Op == Op.Hold ? source.length : Mathf.Clamp(variant.From, 0f, source.length);
            var length = variant.Op == Op.Hold ? 1f : source.length - from;
            var frames = Mathf.Max(1, Mathf.RoundToInt(length * rate));
            var bindings = AnimationUtility.GetCurveBindings(source);
            var curves = bindings.ToDictionary(b => b, b => AnimationUtility.GetEditorCurve(source, b));
            float Sample(string property, float t)
            {
                var binding = bindings.FirstOrDefault(b => b.propertyName == property);
                return binding.propertyName == property && curves[binding] != null ? curves[binding].Evaluate(t) : 0f;
            }

            // Lining up: move (and for the turned drinker, turn) the body so its first frame sits where Stand To Sit ends.
            var shift = Vector3.zero;
            var turn = Quaternion.identity;
            var start = new Vector3(Sample("RootT.x", from), 0f, Sample("RootT.z", from));
            if (variant.Op == Op.Seat || variant.Op == Op.SeatTurned)
            {
                var sitBindings = AnimationUtility.GetCurveBindings(sitDown);
                float SitAt(string property)
                {
                    var b = sitBindings.FirstOrDefault(x => x.propertyName == property);
                    return b.propertyName == property ? AnimationUtility.GetEditorCurve(sitDown, b).Evaluate(sitDown.length) : 0f;
                }

                var seat = new Vector3(SitAt("RootT.x"), 0f, SitAt("RootT.z"));
                if (variant.Op == Op.SeatTurned)
                {
                    var seatYaw = new Quaternion(SitAt("RootQ.x"), SitAt("RootQ.y"), SitAt("RootQ.z"), SitAt("RootQ.w")).eulerAngles.y;
                    var ownYaw = RootQ(Sample, from).eulerAngles.y;
                    turn = Quaternion.Euler(0f, seatYaw - ownYaw, 0f);
                }

                shift = seat;
            }

            var clip = new AnimationClip { name = variant.Name, frameRate = rate };
            var rootQ = new[] { "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };
            foreach (var binding in bindings)
            {
                var keys = new Keyframe[frames + 1];
                var property = binding.propertyName;
                var muscle = variant.Muscles?.FirstOrDefault(m => m.muscle == property) ?? default;
                for (var i = 0; i <= frames; i++)
                {
                    var t = i / rate;
                    var at = variant.Op == Op.Hold ? from : from + t;
                    float value;
                    if (property == "RootT.x" || property == "RootT.z")
                    {
                        var body = new Vector3(Sample("RootT.x", at), 0f, Sample("RootT.z", at)) - start;
                        var moved = (variant.Op == Op.Seat || variant.Op == Op.SeatTurned) ? turn * body + shift : body + start;
                        value = property == "RootT.x" ? moved.x : moved.z;
                    }
                    else if (variant.Op == Op.SeatTurned && rootQ.Contains(property))
                    {
                        var q = turn * RootQ(Sample, at);
                        value = property == "RootQ.x" ? q.x : property == "RootQ.y" ? q.y : property == "RootQ.z" ? q.z : q.w;
                    }
                    else
                    {
                        value = curves[binding].Evaluate(variant.Op == Op.Overlay ? at % Mathf.Max(0.01f, source.length) : at);
                        if (muscle.muscle != null)
                        {
                            value += muscle.add + (muscle.swing * Mathf.Sin((2f * Pi * variant.Cycles * t / length) + muscle.phase));
                        }
                    }

                    keys[i] = new Keyframe(t, value);
                }

                var curve = new AnimationCurve(keys);
                for (var i = 0; i < keys.Length; i++)
                {
                    curve.SmoothTangents(i, 0f);
                }

                AnimationUtility.SetEditorCurve(clip, binding, curve);
            }

            // A muscle the base clip doesn't move still gets its swing.
            foreach (var muscle in variant.Muscles ?? Array.Empty<(string, float, float, float)>())
            {
                if (bindings.Any(b => b.propertyName == muscle.muscle))
                {
                    continue;
                }

                var keys = Enumerable.Range(0, frames + 1).Select(i => new Keyframe(i / rate, muscle.add + (muscle.swing * Mathf.Sin((2f * Pi * variant.Cycles * (i / rate) / length) + muscle.phase)))).ToArray();
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), muscle.muscle), new AnimationCurve(keys));
                Debug.LogWarning($"LIFE {variant.Name}: {variant.Base} has no \"{muscle.muscle}\" curve; one was added (check the muscle name).");
            }

            var settings = AnimationUtility.GetAnimationClipSettings(source);
            settings.startTime = 0f;
            settings.stopTime = frames / rate;
            settings.loopTime = variant.Loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        private static Quaternion RootQ(Func<string, float, float> sample, float t)
        {
            var q = new Quaternion(sample("RootQ.x", t), sample("RootQ.y", t), sample("RootQ.z", t), sample("RootQ.w", t));
            return q.x == 0f && q.y == 0f && q.z == 0f && q.w == 0f ? Quaternion.identity : q.normalized;
        }
    }
}
