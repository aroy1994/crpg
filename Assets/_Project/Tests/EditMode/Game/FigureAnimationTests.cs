using System.Linq;
using Crpg.Data;
using Crpg.Game.Animation;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// Z-6: the decisions behind the figures' animations: which gait and how fast to play it so the feet don't slide,
    /// and which movement answers each beat of a fight. Weapons come from the real item data.
    /// </summary>
    public class FigureAnimationTests
    {
        private const string Fighter = "build.quickstart-fighter";

        private static CombatWeapon Weapon(string itemId) => CombatWeapon.From(TestContent.Loaded.Registry.Get<WeaponData>(itemId));

        // ---- Walking and running ----

        [Test]
        public void StandingStill_IsIdle_AtNormalPlayback()
        {
            var plan = LocomotionPlanner.Plan(0.05f, 1f, Gait.Walk);
            Assert.AreEqual(Gait.Idle, plan.Gait);
            Assert.AreEqual(1f, plan.PlaybackSpeed);
            Assert.AreEqual(0f, plan.Blend);
        }

        [Test]
        public void TownsfolkPace_Walks_AndTheFeetKeepUp()
        {
            var profile = LocomotionProfile.Default;
            foreach (var speed in new[] { 1.0f, 1.9f, 2.2f })
            {
                var plan = LocomotionPlanner.Plan(speed, 1f, Gait.Idle, profile);
                Assert.AreEqual(Gait.Walk, plan.Gait, $"{speed} m/s");
                Assert.AreEqual(speed / profile.WalkClipSpeed, plan.PlaybackSpeed, 0.001f, $"{speed} m/s");
                Assert.AreEqual(0f, LocomotionPlanner.SlideSpeed(speed, 1f, plan, profile), 0.001f, $"no slide at {speed} m/s");
            }
        }

        [Test]
        public void CombatPace_Runs_AndTheFeetKeepUp()
        {
            var profile = LocomotionProfile.Default;
            var plan = LocomotionPlanner.Plan(3.5f, 1f, Gait.Idle, profile);
            Assert.AreEqual(Gait.Run, plan.Gait);
            Assert.AreEqual(2f, plan.Blend);
            Assert.AreEqual(3.5f / profile.RunClipSpeed, plan.PlaybackSpeed, 0.001f);
            Assert.AreEqual(0f, LocomotionPlanner.SlideSpeed(3.5f, 1f, plan, profile), 0.001f);
        }

        [Test]
        public void WalkAndRun_SwitchWithHysteresis()
        {
            var profile = LocomotionProfile.Default;
            var between = (profile.RunAbove + profile.WalkBelow) * 0.5f;
            Assert.Less(profile.WalkBelow, profile.RunAbove);
            Assert.AreEqual(Gait.Walk, LocomotionPlanner.Plan(between, 1f, Gait.Walk, profile).Gait, "a walker between the two thresholds keeps walking");
            Assert.AreEqual(Gait.Walk, LocomotionPlanner.Plan(between, 1f, Gait.Idle, profile).Gait, "and so does someone setting off");
            Assert.AreEqual(Gait.Run, LocomotionPlanner.Plan(between, 1f, Gait.Run, profile).Gait, "a runner between them keeps running");
            Assert.AreEqual(Gait.Run, LocomotionPlanner.Plan(profile.RunAbove + 0.05f, 1f, Gait.Walk, profile).Gait, "above the upper one a walker runs");
            Assert.AreEqual(Gait.Walk, LocomotionPlanner.Plan(profile.WalkBelow - 0.05f, 1f, Gait.Run, profile).Gait, "below the lower one a runner walks");
        }

        [Test]
        public void SmallFigure_TakesQuickerSteps_AndRunsSooner()
        {
            var profile = LocomotionProfile.Default;
            const float scale = 0.6f; // Tobs

            var walking = LocomotionPlanner.Plan(1.2f, scale, Gait.Idle, profile);
            Assert.AreEqual(Gait.Walk, walking.Gait);
            Assert.AreEqual(1.2f / (profile.WalkClipSpeed * scale), walking.PlaybackSpeed, 0.001f);
            Assert.Greater(walking.PlaybackSpeed, LocomotionPlanner.Plan(1.2f, 1f, Gait.Idle, profile).PlaybackSpeed, "shorter legs, quicker steps");
            Assert.AreEqual(0f, LocomotionPlanner.SlideSpeed(1.2f, scale, walking, profile), 0.001f);

            // 2.2 m/s is a walk for an adult and a run for someone 0.6 as tall.
            Assert.AreEqual(Gait.Walk, LocomotionPlanner.Plan(2.2f, 1f, Gait.Idle, profile).Gait);
            var running = LocomotionPlanner.Plan(2.2f, scale, Gait.Idle, profile);
            Assert.AreEqual(Gait.Run, running.Gait);
            Assert.AreEqual(0f, LocomotionPlanner.SlideSpeed(2.2f, scale, running, profile), 0.001f);
        }

        [Test]
        public void Playback_StaysWithinItsLimits()
        {
            var profile = LocomotionProfile.Default;
            Assert.AreEqual(profile.MinPlayback, LocomotionPlanner.Plan(0.2f, 1f, Gait.Idle, profile).PlaybackSpeed, 0.001f, "a crawl isn't played in slow motion");
            Assert.AreEqual(profile.MaxPlayback, LocomotionPlanner.Plan(20f, 1f, Gait.Idle, profile).PlaybackSpeed, 0.001f, "nor a dash as a blur");
        }

        [Test]
        public void WalkOnlyProfile_NeverRuns()
        {
            var plan = LocomotionPlanner.Plan(6f, 1f, Gait.Run, LocomotionProfile.WalkOnly);
            Assert.AreEqual(Gait.Walk, plan.Gait);
        }

        // ---- Which swing for which weapon (from the item data) ----

        [TestCase("item.longsword", AnimationCue.AttackSlash)]
        [TestCase("item.mace", AnimationCue.AttackSlash)]
        [TestCase("item.club", AnimationCue.AttackSlash)]
        [TestCase("item.hatchet", AnimationCue.AttackSlash)]
        [TestCase("item.fist", AnimationCue.AttackSlash)]
        [TestCase("item.dagger", AnimationCue.AttackStab)]
        [TestCase("item.rapier", AnimationCue.AttackStab)]
        [TestCase("item.shortsword", AnimationCue.AttackStab)]
        [TestCase("item.spear", AnimationCue.AttackStab)]
        [TestCase("item.greatsword", AnimationCue.AttackGreat)]
        [TestCase("item.greataxe", AnimationCue.AttackGreat)]
        [TestCase("item.glaive", AnimationCue.AttackGreat)]
        [TestCase("item.shortbow", AnimationCue.Bow)]
        [TestCase("item.longbow", AnimationCue.Bow)]
        [TestCase("item.crossbow", AnimationCue.Bow)]
        [TestCase("item.javelin", AnimationCue.Throw)]
        [TestCase("item.dart", AnimationCue.Throw)]
        [TestCase("item.sling", AnimationCue.Throw)]
        public void EachWeaponKind_HasItsAttack(string itemId, AnimationCue expected)
        {
            Assert.AreEqual(expected, CombatAnimationPlanner.ForAttack(Weapon(itemId)));
        }

        [Test]
        public void StatBlockStrikes_AreReadTheSameWay()
        {
            var cutthroat = Enemy(0, 0);
            Assert.AreEqual(AnimationCue.AttackStab, CombatAnimationPlanner.ForAttack(cutthroat.MeleeWeapon), "the cutthroat's shortsword (piercing)");
            Assert.AreEqual(AnimationCue.Bow, CombatAnimationPlanner.ForAttack(cutthroat.RangedWeapon), "the cutthroat's shortbow");
            Assert.AreEqual(AnimationCue.AttackSlash, CombatAnimationPlanner.ForAttack(null), "no weapon known: a plain swing");
        }

        // ---- Beats of a fight ----

        [Test]
        public void ARealStrike_CarriesItsWeapon_SoTheAttackerSwingsToMatch()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5, 1);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            encounter.Log.DrainFx();
            dice.Enqueue(20);
            dice.Enqueue(Enumerable.Repeat(1, 12).ToArray());
            var weapon = fighter.Weapons.First();

            encounter.Perform(new StrikeAction(weapon), ActionTarget.For(foe), out var why);
            Assert.IsNull(why, why);

            var fx = encounter.Log.DrainFx().Single(f => f.Kind == CombatFxKind.Strike);
            Assert.AreSame(weapon, fx.Weapon);
            Assert.AreEqual(CombatAnimationPlanner.ForAttack(weapon), CombatAnimationPlanner.CueFor(fx, fighter, 0));
            if (!CombatAnimationPlanner.IsDown(foe))
            {
                // QB-10: a natural 20 is usually a critical hit, which staggers rather than flinches.
                Assert.AreEqual(fx.IsHeavy ? AnimationCue.Stagger : AnimationCue.HitA, CombatAnimationPlanner.CueFor(fx, foe, 0), "the one hit flinches (or staggers on a critical)");
            }
        }

        [Test]
        public void Target_Flinches_Ducks_OrBlocks()
        {
            var attacker = Enemy(0, 0);
            var target = Enemy(0, 5, 1);
            var bystander = Enemy(5, 5, 2);
            var hit = new CombatFx(CombatFxKind.Strike, attacker, target) { Degree = DegreeOfSuccess.Success, Amount = 4, Weapon = Weapon("item.greatsword") };
            var miss = new CombatFx(CombatFxKind.Strike, attacker, target) { Degree = DegreeOfSuccess.Failure, Weapon = Weapon("item.shortbow"), Ranged = true };

            Assert.AreEqual(AnimationCue.AttackGreat, CombatAnimationPlanner.CueFor(hit, attacker, 0));
            Assert.AreEqual(AnimationCue.HitA, CombatAnimationPlanner.CueFor(hit, target, 0));
            Assert.AreEqual(AnimationCue.HitB, CombatAnimationPlanner.CueFor(hit, target, 1), "the second hit uses the other clip");
            Assert.AreEqual(AnimationCue.HitA, CombatAnimationPlanner.CueFor(hit, target, 2));
            Assert.AreEqual(AnimationCue.None, CombatAnimationPlanner.CueFor(hit, bystander, 0), "nobody else moves");

            Assert.AreEqual(AnimationCue.Bow, CombatAnimationPlanner.CueFor(miss, attacker, 0));
            Assert.AreEqual(AnimationCue.Dodge, CombatAnimationPlanner.CueFor(miss, target, 0), "a miss is ducked");
            target.ShieldRaised = true;
            Assert.AreEqual(AnimationCue.Block, CombatAnimationPlanner.CueFor(miss, target, 0), "or turned on a raised shield");
            target.ShieldRaised = false;

            var stopped = new CombatFx(CombatFxKind.Strike, attacker, target) { Degree = DegreeOfSuccess.Success, Amount = 0 };
            Assert.AreEqual(AnimationCue.None, CombatAnimationPlanner.CueFor(stopped, target, 0), "a hit that did nothing isn't flinched at");
            Assert.AreEqual(AnimationCue.AttackSlash, CombatAnimationPlanner.CueFor(stopped, attacker, 0), "a Strike with no weapon noted is a plain swing");

            var block = new CombatFx(CombatFxKind.ShieldBlock, attacker, target) { Amount = 3 };
            Assert.AreEqual(AnimationCue.Block, CombatAnimationPlanner.CueFor(block, target, 0));
            Assert.AreEqual(AnimationCue.None, CombatAnimationPlanner.CueFor(block, attacker, 0));
        }

        [Test]
        public void Spells_AreCast_AndHurt()
        {
            var caster = Enemy(0, 0);
            var target = Enemy(0, 10, 1);
            var cast = new CombatFx(CombatFxKind.SpellCast, caster, target) { Ranged = true };
            var burn = new CombatFx(CombatFxKind.SpellHit, caster, target) { Amount = 6, Degree = DegreeOfSuccess.Failure };
            var heal = new CombatFx(CombatFxKind.SpellHit, caster, target) { Amount = 6, Healing = true };

            Assert.AreEqual(AnimationCue.Cast, CombatAnimationPlanner.CueFor(cast, caster, 0));
            Assert.AreEqual(AnimationCue.None, CombatAnimationPlanner.CueFor(cast, target, 0), "the target waits for the spell to land");
            Assert.AreEqual(AnimationCue.HitB, CombatAnimationPlanner.CueFor(burn, target, 1));
            Assert.AreEqual(AnimationCue.None, CombatAnimationPlanner.CueFor(heal, target, 0), "healing doesn't hurt");
        }

        [Test]
        public void Reactions_AreTheTargetsAnswers()
        {
            foreach (var cue in new[] { AnimationCue.HitA, AnimationCue.HitB, AnimationCue.Dodge, AnimationCue.Block })
            {
                Assert.IsTrue(CombatAnimationPlanner.IsReaction(cue), cue.ToString());
            }

            foreach (var cue in new[] { AnimationCue.AttackSlash, AnimationCue.AttackStab, AnimationCue.AttackGreat, AnimationCue.Bow, AnimationCue.Throw, AnimationCue.Cast, AnimationCue.None })
            {
                Assert.IsFalse(CombatAnimationPlanner.IsReaction(cue), cue.ToString());
            }
        }

        // ---- Falling, and getting up ----

        [Test]
        public void DownMeansDeadOrUnconscious_NotStunned()
        {
            var creature = Enemy(0, 0);
            Assert.IsFalse(CombatAnimationPlanner.IsDown(creature));
            Assert.IsFalse(CombatAnimationPlanner.IsDown(null));

            creature.Creature.Conditions.Add(ConditionCatalog.Stunned, 1);
            Assert.IsFalse(CombatAnimationPlanner.IsDown(creature), "a stunned creature stays on its feet");

            creature.Creature.Conditions.Add(ConditionCatalog.Unconscious);
            Assert.IsTrue(CombatAnimationPlanner.IsDown(creature));
            creature.Creature.Conditions.Remove(ConditionCatalog.Unconscious);
            Assert.IsFalse(CombatAnimationPlanner.IsDown(creature), "woken: it gets back up");

            creature.Creature.Die();
            Assert.IsTrue(CombatAnimationPlanner.IsDown(creature));
            var blow = new CombatFx(CombatFxKind.Strike, Enemy(0, 5, 1), creature) { Degree = DegreeOfSuccess.Success, Amount = 30 };
            Assert.AreEqual(AnimationCue.None, CombatAnimationPlanner.CueFor(blow, creature, 0), "the killing blow is answered by the fall, not a flinch");
        }

        [Test]
        public void DeathVariant_IsTheSameEveryTimeForACreature_AndBothAreUsed()
        {
            var ids = Enumerable.Range(0, 40).Select(i => $"{Cutthroat}#{i}").ToList();
            foreach (var id in ids)
            {
                var variant = CombatAnimationPlanner.DeathVariant(id);
                Assert.AreEqual(variant, CombatAnimationPlanner.DeathVariant(id), id);
                Assert.That(variant, Is.InRange(0, CombatAnimationPlanner.DeathVariants - 1), id);
            }

            Assert.AreEqual(CombatAnimationPlanner.DeathVariants, ids.Select(id => CombatAnimationPlanner.DeathVariant(id)).Distinct().Count(), "both death clips get used");

            // Fixed answers: the choice must not change between runs or machines (string.GetHashCode would).
            Assert.AreEqual(Fnv("creature.hollow-banner-cutthroat#0"), CombatAnimationPlanner.DeathVariant("creature.hollow-banner-cutthroat#0"));
            Assert.AreEqual(0, CombatAnimationPlanner.DeathVariant(null));
            Assert.AreEqual(0, CombatAnimationPlanner.DeathVariant("anything", 1));
        }

        private static int Fnv(string text)
        {
            unchecked
            {
                var hash = 2166136261u;
                foreach (var c in text)
                {
                    hash = (hash ^ c) * 16777619u;
                }

                return (int)(hash % 2u);
            }
        }

        [Test]
        public void StoryPoses_SetTheKneelAndPraySwitches()
        {
            Assert.AreEqual((false, false), CombatAnimationPlanner.ForPose(StoryPose.Standing));
            Assert.AreEqual((true, false), CombatAnimationPlanner.ForPose(StoryPose.Kneeling));
            Assert.AreEqual((true, true), CombatAnimationPlanner.ForPose(StoryPose.Praying), "praying is done kneeling");
        }
    }
}
