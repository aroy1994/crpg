using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using B = Crpg.Game.Animation.BlendTimes;
using P = Crpg.Unity.Art.HumanoidAnimatorParameters;

namespace Crpg.Editor
{
    /// <summary>
    /// Z-6: builds the one Animator Controller every humanoid figure shares (the party, townsfolk, human foes, and
    /// later the Meshy characters, which use the same Mixamo skeleton):
    ///   Assets/_Project/Art/Generated/Characters/Humanoid.controller
    ///   Assets/_Project/Art/Generated/Characters/Humanoid_Female.overrideController (the same, with the women's idle, walk, run and talk)
    /// Idle, walk, run and talk come from the free Kevin Iglesias pack; the fighting, dying, kneeling and praying
    /// clips are the owner's Mixamo downloads (Tools/Mixamo/README.md). Neither set is in git, so every clip is looked
    /// up by path here and a missing one is skipped or replaced by the next best, with one warning that lists them.
    /// Parameter and state names: <see cref="Crpg.Unity.Art.HumanoidAnimatorParameters"/>.
    /// Batch: Unity -batchmode -executeMethod Crpg.Editor.HumanoidControllerBuilder.BuildFromCommandLine
    /// </summary>
    public static class HumanoidControllerBuilder
    {
        public const string Folder = "Assets/_Project/Art/Generated/Characters";
        public const string ControllerPath = Folder + "/Humanoid.controller";
        public const string FemaleOverridePath = Folder + "/Humanoid_Female.overrideController";

        private const string KevinPack = "Assets/Kevin Iglesias/Human Animations/Animations/";
        private const string KevinIdle = "Male/Idles/HumanM@Idle01.fbx";
        private const string KevinIdle2 = "Male/Idles/HumanM@Idle02.fbx";
        private const string KevinWalk = "Male/Movement/Walk/HumanM@Walk01_Forward.fbx";
        private const string KevinRun = "Male/Movement/Run/HumanM@Run01_Forward.fbx";
        private const string KevinTalk = "Male/Social/Conversation/HumanM@Talk01.fbx";

        // The clips as made take two or three seconds; a Strike is one of three actions in a turn, so they play faster.
        private const float SlashSpeed = 1.2f;
        private const float StabSpeed = 1.5f;
        private const float GreatSpeed = 1.8f;
        private const float ThrowSpeed = 1.3f;
        private const float HitSpeed = 1.5f;
        private const float DodgeSpeed = 1.2f;

        // QB-10: a stagger plays the heavier flinch at its own pace (slower than a flinch), so a critical hit reads as weight.
        private const float StaggerSpeed = 1.0f;

        /// <summary>A one-off state: its trigger, the clips to try in order, how fast it plays, and whether asking again restarts it.</summary>
        private sealed class OneShot
        {
            public string Trigger;
            public string[] Clips;
            public float Speed = 1f;
            public bool Restarts;

            /// <summary>QB-10: the blend in and out (<see cref="Crpg.Game.Animation.BlendTimes"/>).</summary>
            public float In = B.AttackIn;
            public float Out = B.OneShotOut;
        }

        /// <summary>
        /// Clips are named as in Tools/Mixamo/README.md (an .fbx, or an .anim made by <see cref="MixamoClipVariants"/>),
        /// or by their path in the Kevin Iglesias pack. The first one found is used.
        /// </summary>
        private static readonly OneShot[] OneShots =
        {
            new OneShot { Trigger = P.AttackSlash, Clips = new[] { "Attack_SwordShieldSlash", "Attack_Stab" }, Speed = SlashSpeed, Restarts = true },
            new OneShot { Trigger = P.AttackStab, Clips = new[] { "Attack_Stab", "Attack_SwordShieldSlash" }, Speed = StabSpeed, Restarts = true },
            // The downloaded great sword slash travels 3.2 m: only the in-place copy is used, else the one-handed slash.
            new OneShot { Trigger = P.AttackGreat, Clips = new[] { MixamoClipVariants.GreatSwordInPlace, "Attack_SwordShieldSlash" }, Speed = GreatSpeed, Restarts = true },
            new OneShot { Trigger = P.Bow, Clips = new[] { "Attack_BowDraw", "Attack_Throw" }, Restarts = true },
            new OneShot { Trigger = P.Throw, Clips = new[] { "Attack_Throw", "Attack_SwordShieldSlash" }, Speed = ThrowSpeed, Restarts = true },
            // No casting clip in either set yet: the overarm throw stands in.
            new OneShot { Trigger = P.Cast, Clips = new[] { "Cast_Spell", "Attack_Throw" }, Speed = ThrowSpeed, Restarts = true },
            new OneShot { Trigger = P.HitA, Clips = new[] { "Hit_Reaction_A", "Hit_Reaction_B" }, Speed = HitSpeed, Restarts = true, In = B.HitIn },
            new OneShot { Trigger = P.HitB, Clips = new[] { "Hit_Reaction_B", "Hit_Reaction_A" }, Speed = HitSpeed, Restarts = true, In = B.HitIn },
            new OneShot { Trigger = P.Block, Clips = new[] { "Shield_Block" }, In = B.DefendIn },
            new OneShot { Trigger = P.Dodge, Clips = new[] { "Combat_Dodge" }, Speed = DodgeSpeed, In = B.DefendIn },
            // QB-10: a critical hit. "Hit_Stagger" is a Mixamo stagger-back if the owner downloads one (Tools/Mixamo/README.md);
            // until then the heavier flinch at a slower pace, with the knock-back the game adds (HitRecoil).
            new OneShot { Trigger = P.Stagger, Clips = new[] { "Hit_Stagger", "Hit_Reaction_B", "Hit_Reaction_A" }, Speed = StaggerSpeed, Restarts = true, In = B.StaggerIn, Out = B.StaggerOut },
        };

        [MenuItem("CRPG/Art/Build Humanoid Controller")]
        public static void BuildMenu() => Build();

        public static void BuildFromCommandLine()
        {
            try
            {
                var controller = Build();
                EditorApplication.Exit(controller != null ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Builds the controller when it isn't there yet (the scene builders call this first).</summary>
        public static void EnsureBuilt()
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) == null)
            {
                Build();
            }
        }

        /// <summary>The shared controller for a figure, or null when it hasn't been built (use the old idle-walk-talk one then).</summary>
        public static RuntimeAnimatorController SharedFor(bool female)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null || !female)
            {
                return controller;
            }

            var women = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(FemaleOverridePath);
            return women != null ? women : (RuntimeAnimatorController)controller;
        }

        /// <summary>Null when the idle and walk aren't in the project (the free pack is missing): nothing is written.</summary>
        public static AnimatorController Build()
        {
            var idle = Kevin(KevinIdle);
            var walk = Kevin(KevinWalk);
            if (idle == null || walk == null)
            {
                Debug.LogWarning($"HUMANOID not built: no idle or walk in {KevinPack} (import 'Human Basic Motions FREE'). Figures keep the old idle-walk-talk controllers.");
                return null;
            }

            try
            {
                MixamoClipVariants.MakeAll(); // Kneel_StandUp and the in-place great sword slash, when their sources are here
                LifeClipLibrary.MakeVariants(); // FF-A: the seated, sleeping and keyframed work clips
            }
            catch (Exception e)
            {
                Debug.LogWarning("HUMANOID couldn't make the Mixamo clip variants: " + e.Message);
            }

            var report = new StringBuilder("HUMANOID controller states:\n");
            var missing = new List<string>();
            EnsureFolder(Folder);

            // Rebuilt in place each time, so every figure pointing at the controller (by GUID) keeps working.
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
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

            foreach (var old in AssetDatabase.LoadAllAssetsAtPath(ControllerPath).OfType<BlendTree>().ToList())
            {
                UnityEngine.Object.DestroyImmediate(old, true); // last build's locomotion blend tree
            }

            controller.AddParameter(P.Speed, AnimatorControllerParameterType.Float);
            controller.AddParameter(P.Gait, AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter { name = P.MoveRate, type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            foreach (var flag in new[] { P.Combat, P.Talk, P.Dead, P.Kneel, P.Pray, P.Sneak })
            {
                controller.AddParameter(flag, AnimatorControllerParameterType.Bool);
            }

            controller.AddParameter(P.DeathVariant, AnimatorControllerParameterType.Int);
            foreach (var trigger in P.Triggers)
            {
                controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
            }

            AnimatorState Add(string name, Motion motion, Vector2 at, float speed = 1f)
            {
                var state = machine.AddState(name, at);
                state.motion = motion;
                state.speed = speed;
                return state;
            }

            // ---- Standing and moving: one blend from idle through walk to run ----
            var run = Kevin(KevinRun);
            if (run == null)
            {
                missing.Add("run (walk clip used)");
            }

            var locomotion = controller.CreateBlendTreeInController(P.LocomotionState, out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = P.Gait;
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, 1f);
            tree.AddChild(run != null ? run : walk, 2f);
            // Only these clips follow the ground speed; a swing or a fall plays at its own pace.
            locomotion.speedParameter = P.MoveRate;
            locomotion.speedParameterActive = true;
            machine.defaultState = locomotion;
            report.AppendLine($"  {P.LocomotionState}: blend on {P.Gait}: 0 {idle.name}, 1 {walk.name}, 2 {(run != null ? run.name : walk.name + " (no run clip)")}");

            // ---- Combat idle and talk: held while standing still ----
            var ready = Kevin(KevinIdle2);
            if (ready == null)
            {
                missing.Add("combat idle (plain idle used)");
            }

            var combatIdle = Add(P.CombatIdleState, ready != null ? ready : idle, new Vector2(300, -120));
            Held(locomotion, combatIdle, P.Combat);
            report.AppendLine($"  {P.CombatIdleState}: {(ready != null ? ready.name : idle.name)} (no fighting stance in either set)");

            var talkClip = Kevin(KevinTalk);
            if (talkClip != null)
            {
                var talk = Add(P.TalkState, talkClip, new Vector2(300, -200));
                Held(locomotion, talk, P.Talk);
                report.AppendLine($"  {P.TalkState}: {talkClip.name}");
            }
            else
            {
                missing.Add("talk");
            }

            // ---- One-off moves: from anywhere, then back to standing ----
            var row = 0;
            foreach (var shot in OneShots)
            {
                var clip = shot.Clips.Select(Mixamo).FirstOrDefault(c => c != null);
                if (clip == null)
                {
                    missing.Add($"{shot.Trigger} ({string.Join(" or ", shot.Clips)})");
                    continue;
                }

                var state = Add(shot.Trigger, clip, new Vector2(650, row++ * 60), shot.Speed);
                var enter = AnyState(machine, state, shot.In, shot.Restarts);
                enter.AddCondition(AnimatorConditionMode.If, 0f, shot.Trigger);
                enter.AddCondition(AnimatorConditionMode.IfNot, 0f, P.Dead);
                // QB-10: the blend out ends as the clip ends (no freeze on its last frame, no cut), and in a fight it goes
                // straight back to the fighting stance instead of standing for a moment and then blending again.
                var exitAt = B.ExitTime(clip.length, shot.Speed, shot.Out);
                var toStance = Transition(state, combatIdle, true, shot.Out, exitTime: exitAt);
                toStance.AddCondition(AnimatorConditionMode.If, 0f, P.Combat);
                toStance.AddCondition(AnimatorConditionMode.Less, 0.1f, P.Speed);
                Transition(state, locomotion, true, shot.Out, exitTime: exitAt);
                var fallback = clip.name != shot.Clips[0];
                report.AppendLine($"  {shot.Trigger}: {clip.name}{(fallback ? $" (FALLBACK: no {shot.Clips[0]})" : string.Empty)}, x{shot.Speed:0.0}");
            }

            // ---- Getting up (from a kneel, or after being revived) ----
            var standUpClip = Mixamo(MixamoClipVariants.StandUp);
            AnimatorState standUp = null;
            if (standUpClip != null)
            {
                standUp = Add(P.StandUpState, standUpClip, new Vector2(0, 460));
                Transition(standUp, locomotion, true, 0.2f, exitTime: 0.92f);
                report.AppendLine($"  {P.StandUpState}: {standUpClip.name}");
            }
            else
            {
                missing.Add($"{P.StandUpState} ({MixamoClipVariants.StandUp}; a blend back to standing is used)");
            }

            // ---- Death: falls and stays down; which clip is the creature's own (DeathVariant) ----
            var deaths = P.DeathStates.Select(Mixamo).ToList();
            var firstDeath = deaths.FirstOrDefault(c => c != null);
            for (var i = 0; i < P.DeathStates.Length && firstDeath != null; i++)
            {
                var clip = deaths[i] != null ? deaths[i] : firstDeath;
                var state = Add(P.DeathStates[i], clip, new Vector2(650, row++ * 60));
                var fall = AnyState(machine, state, B.DeathIn, false);
                fall.AddCondition(AnimatorConditionMode.If, 0f, P.Dead);
                fall.AddCondition(AnimatorConditionMode.Equals, i, P.DeathVariant);
                var rise = Transition(state, standUp != null ? standUp : locomotion, false, B.Rise);
                rise.AddCondition(AnimatorConditionMode.IfNot, 0f, P.Dead);
                report.AppendLine($"  {P.DeathStates[i]}: {clip.name}{(deaths[i] == null ? " (FALLBACK)" : string.Empty)}, holds its last frame");
            }

            if (firstDeath == null)
            {
                missing.Add("death (figures are laid on their side, as before)");
            }

            // ---- Kneel and pray (story scenes) ----
            var kneelDownClip = Mixamo(P.KneelDownState);
            var kneelIdleClip = Mixamo(P.KneelIdleState);
            if (kneelDownClip != null && kneelIdleClip != null)
            {
                var kneelDown = Add(P.KneelDownState, kneelDownClip, new Vector2(0, 220));
                var kneel = Add(P.KneelIdleState, kneelIdleClip, new Vector2(0, 300));
                Transition(locomotion, kneelDown, false, B.KneelIn).AddCondition(AnimatorConditionMode.If, 0f, P.Kneel);
                Transition(kneelDown, kneel, true, 0.15f, exitTime: 0.95f);
                Transition(kneelDown, locomotion, false, B.KneelOut).AddCondition(AnimatorConditionMode.IfNot, 0f, P.Kneel);
                Transition(kneel, standUp != null ? standUp : locomotion, false, standUp != null ? 0.2f : B.KneelOut).AddCondition(AnimatorConditionMode.IfNot, 0f, P.Kneel);
                report.AppendLine($"  {P.KneelDownState}: {kneelDownClip.name}; {P.KneelIdleState}: {kneelIdleClip.name}");

                var prayClip = Mixamo(P.PrayState);
                if (prayClip != null)
                {
                    var pray = Add(P.PrayState, prayClip, new Vector2(0, 380));
                    Transition(kneel, pray, false, 0.3f).AddCondition(AnimatorConditionMode.If, 0f, P.Pray);
                    Transition(pray, kneel, false, 0.3f).AddCondition(AnimatorConditionMode.IfNot, 0f, P.Pray);
                    Transition(pray, kneel, false, 0.3f).AddCondition(AnimatorConditionMode.IfNot, 0f, P.Kneel);
                    report.AppendLine($"  {P.PrayState}: {prayClip.name}");
                }
                else
                {
                    missing.Add(P.PrayState);
                }
            }
            else
            {
                missing.Add("kneel (Kneel_Down and Kneel_Idle)");
            }

            AddSneak(machine, locomotion, report, missing);
            AddLife(machine, locomotion, report, missing);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            BuildFemaleOverride(controller, report);
            AssetDatabase.SaveAssets();

            Debug.Log(report.ToString());
            if (missing.Count > 0)
            {
                Debug.LogWarning("HUMANOID clips not found, so these states are missing or use a stand-in: " + string.Join("; ", missing) + ". The Mixamo clips are not in git: see Tools/Mixamo/README.md.");
            }

            CheckClips();
            var problems = Audit(controller);
            Debug.Log(problems.Count == 0 ? "HUMANOID audit: no state without a clip, no dead end, no instant cut." : "HUMANOID audit PROBLEMS:\n  " + string.Join("\n  ", problems));
            return controller;
        }

        // ---- QB-10: pops and T-poses ----

        /// <summary>
        /// QB-10: what makes a figure pop or stand in the bind pose (arms out): a state with no clip (or a blend tree with
        /// an empty slot), a one-off with no way back to standing (it freezes on its last frame forever), a cut with no
        /// blend, a layer over the first with no avatar mask (it would pose the whole body), or a trigger with no state.
        /// Death states are meant to hold their last frame.
        /// </summary>
        public static List<string> Audit(AnimatorController controller)
        {
            var problems = new List<string>();
            if (controller == null)
            {
                problems.Add("no controller");
                return problems;
            }

            for (var i = 0; i < controller.layers.Length; i++)
            {
                var layer = controller.layers[i];
                if (i > 0 && layer.avatarMask == null && layer.defaultWeight > 0f)
                {
                    problems.Add($"layer {layer.name}: no avatar mask, so it poses the whole body");
                }

                var machine = layer.stateMachine;
                foreach (var child in machine.states)
                {
                    var state = child.state;
                    if (state.motion == null)
                    {
                        problems.Add($"{state.name}: no clip (the bind pose shows)");
                        continue;
                    }

                    if (state.motion is BlendTree tree && tree.children.Any(c => c.motion == null))
                    {
                        problems.Add($"{state.name}: a blend tree slot with no clip");
                    }

                    var holds = P.DeathStates.Contains(state.name);
                    var loops = state.motion is BlendTree || (state.motion is AnimationClip clip && clip.isLooping);
                    var timedOut = state.transitions.Any(t => t.hasExitTime && t.conditions.Length == 0);
                    var anyOut = state.transitions.Length > 0;
                    // A one-off sat in by code (a life clip, the kneel) leaves by a switch; a one-off from a trigger must end by itself.
                    if (!holds && !loops && !timedOut && (P.Triggers.Contains(state.name) || !anyOut))
                    {
                        problems.Add($"{state.name}: plays once with no way back to standing (it freezes on its last frame)");
                    }

                    foreach (var t in state.transitions.Where(t => t.duration <= 0f && t.destinationState != state))
                    {
                        problems.Add($"{state.name} -> {(t.destinationState != null ? t.destinationState.name : "exit")}: no blend (a pop)");
                    }
                }

                foreach (var t in machine.anyStateTransitions.Where(t => t.duration <= 0f))
                {
                    problems.Add($"any -> {(t.destinationState != null ? t.destinationState.name : "?")}: no blend (a pop)");
                }

                if (i == 0)
                {
                    var names = new HashSet<string>(machine.states.Select(s => s.state.name));
                    foreach (var trigger in P.Triggers.Where(t => controller.parameters.Any(p => p.name == t) && !names.Contains(t)))
                    {
                        problems.Add($"trigger {trigger}: no state plays it");
                    }
                }
            }

            return problems;
        }

        /// <summary>QB-10: the audit over every generated character and animal controller, logged for the owner.</summary>
        [MenuItem("CRPG/Art/Audit Animator Controllers")]
        public static void AuditAll()
        {
            var report = new StringBuilder("ANIMATOR audit (states with no clip, dead ends, cuts, unmasked layers):\n");
            foreach (var guid in AssetDatabase.FindAssets("t:AnimatorController", new[] { "Assets/_Project/Art/Generated" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("/Bot/"))
                {
                    continue;
                }

                var problems = Audit(AssetDatabase.LoadAssetAtPath<AnimatorController>(path));
                report.AppendLine($"  {path}: {(problems.Count == 0 ? "ok" : string.Join("; ", problems))}");
            }

            Debug.Log(report.ToString());
        }

        // ---- FF-A: sneaking and the life clips ----

        /// <summary>The crouched sneak walk, while the Sneak switch is on and the figure moves.</summary>
        private static void AddSneak(AnimatorStateMachine machine, AnimatorState locomotion, StringBuilder report, List<string> missing)
        {
            var clip = LifeClipLibrary.Clip(P.SneakState);
            if (clip == null)
            {
                missing.Add($"{P.SneakState} (the party walks normally while sneaking)");
                return;
            }

            var sneak = machine.AddState(P.SneakState, new Vector2(300, -280));
            sneak.motion = clip;
            var enter = Transition(locomotion, sneak, false, B.SneakIn);
            enter.AddCondition(AnimatorConditionMode.If, 0f, P.Sneak);
            enter.AddCondition(AnimatorConditionMode.Greater, 0.1f, P.Speed);
            Transition(sneak, locomotion, false, B.SneakOut).AddCondition(AnimatorConditionMode.IfNot, 0f, P.Sneak);
            Transition(sneak, locomotion, false, B.SneakOut).AddCondition(AnimatorConditionMode.Less, 0.1f, P.Speed);
            report.AppendLine($"  {P.SneakState}: {clip.name}");
        }

        /// <summary>
        /// One state per life clip ("Life_…"), entered only by a cross-fade from code (LifeClipPlayer), so none needs a
        /// switch. A clip that plays once goes back to standing when it ends, and moving always ends a life clip
        /// (except the carrying and barrow walks, which are meant to be walked in).
        /// </summary>
        private static void AddLife(AnimatorStateMachine machine, AnimatorState locomotion, StringBuilder report, List<string> missing)
        {
            var count = 0;
            foreach (var clip in LifeClipLibrary.StateClips())
            {
                var state = machine.AddState(clip.name, new Vector2(1000 + ((count / 30) * 260), (count % 30) * 50));
                state.motion = clip;
                if (!clip.isLooping)
                {
                    Transition(state, locomotion, true, B.LifeOut, exitTime: B.ExitTime(clip.length, 1f, B.LifeOut));
                }

                if (!clip.name.Contains("Walk"))
                {
                    Transition(state, locomotion, false, B.LifeToMoving).AddCondition(AnimatorConditionMode.Greater, 0.1f, P.Speed);
                }

                count++;
            }

            if (count == 0)
            {
                missing.Add("life clips (none imported: run CRPG > Art > Import Life Clips; townsfolk keep their stand-ins)");
            }

            report.AppendLine($"  life clips: {count} states (Life_…)");
        }

        // ---- The women's clips ----

        /// <summary>The same controller with the pack's female idle, walk, run and talk in place of the male ones.</summary>
        private static void BuildFemaleOverride(AnimatorController controller, StringBuilder report)
        {
            var women = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(FemaleOverridePath);
            if (women == null)
            {
                women = new AnimatorOverrideController(controller);
                AssetDatabase.CreateAsset(women, FemaleOverridePath);
            }
            else
            {
                women.runtimeAnimatorController = controller;
            }

            var swaps = new Dictionary<AnimationClip, AnimationClip>();
            foreach (var path in new[] { KevinIdle, KevinIdle2, KevinWalk, KevinRun, KevinTalk })
            {
                var his = Kevin(path);
                var hers = Kevin(path.Replace("Male/", "Female/").Replace("HumanM@", "HumanF@"));
                if (his != null && hers != null)
                {
                    swaps[his] = hers;
                }
            }

            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            women.GetOverrides(pairs);
            for (var i = 0; i < pairs.Count; i++)
            {
                pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(pairs[i].Key, pairs[i].Key != null && swaps.TryGetValue(pairs[i].Key, out var hers) ? hers : null);
            }

            women.ApplyOverrides(pairs);
            EditorUtility.SetDirty(women);
            report.AppendLine($"  {Path.GetFileName(FemaleOverridePath)}: {swaps.Count} clip(s) swapped for the women's");
        }

        // ---- Checks (logged, nothing is changed: the packs' own files and settings aren't ours to edit) ----

        /// <summary>
        /// Logs, for every Mixamo clip in the project: Humanoid or not, its length, whether it loops, and whether its
        /// root motion is baked into the pose (so it can't move the figure). Then the ground speed the pack's walk and
        /// run were made at (from their root-motion copies), to compare with the numbers FigureAnimator uses.
        /// </summary>
        [MenuItem("CRPG/Art/Check Humanoid Clips")]
        public static void CheckClips()
        {
            var lines = new StringBuilder("HUMANOID clip check:\n");
            var problems = 0;
            var folder = MixamoAnimationImporter.Folder.TrimEnd('/');
            var files = AssetDatabase.IsValidFolder(folder) ? Directory.GetFiles(folder, "*.fbx").Select(f => f.Replace('\\', '/')).OrderBy(f => f).ToList() : new List<string>();
            foreach (var file in files)
            {
                var name = Path.GetFileNameWithoutExtension(file);
                var importer = AssetImporter.GetAtPath(file) as ModelImporter;
                var clip = Mixamo(name);
                if (importer == null || clip == null)
                {
                    lines.AppendLine($"  {name}: PROBLEM no clip of that name in the file");
                    problems++;
                    continue;
                }

                var take = importer.clipAnimations.FirstOrDefault(c => c.name == name) ?? importer.defaultClipAnimations.FirstOrDefault();
                var baked = take != null && take.lockRootRotation && take.lockRootHeightY && take.lockRootPositionXZ;
                var human = importer.animationType == ModelImporterAnimationType.Human;
                if (!human || !baked)
                {
                    problems++;
                }

                lines.AppendLine($"  {name}: {(human ? "Humanoid" : "PROBLEM not Humanoid")}, {clip.length:0.00} s, {(clip.isLooping ? "loops" : "plays once")}, root motion {(baked ? "baked into the pose (in place)" : "PROBLEM not baked: it would move the figure")}");
            }

            if (files.Count == 0)
            {
                lines.AppendLine($"  no Mixamo clips in {folder} (they are not in git)");
            }

            foreach (var (label, path) in new[] { ("walk", "Male/Movement/Walk/RootMotion/HumanM@Walk01_Forward [RM].fbx"), ("run", "Male/Movement/Run/RootMotion/HumanM@Run01_Forward [RM].fbx") })
            {
                var moving = Kevin(path);
                if (moving != null)
                {
                    lines.AppendLine($"  {label} clip ground speed (from its root-motion copy): {moving.averageSpeed.magnitude:0.00} m/s, {moving.length:0.00} s a cycle");
                }
            }

            lines.AppendLine($"  {files.Count} Mixamo clip(s), {problems} problem(s)");
            Debug.Log(lines.ToString());
        }

        // ---- Helpers ----

        /// <summary>A Mixamo clip by its game name: the imported .fbx, or an .anim made from one. Null when it isn't in the project.</summary>
        private static AnimationClip Mixamo(string name)
        {
            var fbx = $"{MixamoAnimationImporter.Folder}{name}.fbx";
            if (File.Exists(fbx))
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().FirstOrDefault(c => c.name == name);
                if (clip != null)
                {
                    return clip;
                }
            }

            return AssetDatabase.LoadAssetAtPath<AnimationClip>($"{MixamoAnimationImporter.Folder}{name}.anim");
        }

        private static AnimationClip Kevin(string path) =>
            File.Exists(KevinPack + path)
                ? AssetDatabase.LoadAllAssetsAtPath(KevinPack + path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"))
                : null;

        /// <summary>
        /// A pose held while a switch is on and the figure stands still: in from standing, out when the switch goes
        /// off or the figure moves. A clip that doesn't loop on import is replayed (the packs' settings aren't ours to change).
        /// </summary>
        private static void Held(AnimatorState standing, AnimatorState held, string flag)
        {
            var enter = Transition(standing, held, false, B.HeldIn);
            enter.AddCondition(AnimatorConditionMode.If, 0f, flag);
            enter.AddCondition(AnimatorConditionMode.Less, 0.1f, P.Speed);
            Transition(held, standing, false, B.HeldOut).AddCondition(AnimatorConditionMode.IfNot, 0f, flag);
            Transition(held, standing, false, B.HeldToMoving).AddCondition(AnimatorConditionMode.Greater, 0.1f, P.Speed);
            if (held.motion is AnimationClip clip && !clip.isLooping)
            {
                var again = Transition(held, held, true, 0.1f, exitTime: 0.95f);
                again.AddCondition(AnimatorConditionMode.If, 0f, flag);
            }
        }

        private static AnimatorStateTransition Transition(AnimatorState from, AnimatorState to, bool exit, float duration, float exitTime = 0f)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = exit;
            transition.exitTime = exitTime;
            transition.hasFixedDuration = true;
            transition.duration = duration;
            return transition;
        }

        private static AnimatorStateTransition AnyState(AnimatorStateMachine machine, AnimatorState to, float duration, bool restarts)
        {
            var transition = machine.AddAnyStateTransition(to);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = duration;
            transition.canTransitionToSelf = restarts;
            return transition;
        }

        private static void EnsureFolder(string path)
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
