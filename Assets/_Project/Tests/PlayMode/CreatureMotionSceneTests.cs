using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Animation;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Ai;
using Crpg.Game.Combat.Spells;
using Crpg.Rules.Checks;
using Crpg.Unity.Combat;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.DialogueDriver;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// BB-4: in the story's own encounters, every creature that isn't a person with clips moves when it acts and shows
    /// a hit and its death: the rats and the crawler in the collapsed tunnels, and the Vigil's warden and ward-frames in
    /// the Breach. Works on scenes built before BB-4 too (the animals are capsules there, and tip over instead of
    /// folding up), so it says which it found.
    /// </summary>
    public class CreatureMotionSceneTests
    {
        /// <summary>Enemies that just stand there, so nothing but the test moves them.</summary>
        private sealed class PassiveBrain : IEnemyBrain
        {
            public AiDecision Decide(Encounter encounter, Combatant self) => AiDecision.EndTurn("passive test enemy");
        }

        [UnitySetUp]
        public IEnumerator Fresh()
        {
            GameSession.Clear();
            StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            StoryDirector.BanterOn = true;
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator TheVerminNest_EveryCreatureLunges_Flinches_AndDies()
        {
            BreachStorySceneTests.IntoTheBreach();
            yield return MainQuestTownSceneTests.Go(SceneNames.MineUpperWorkings, "upper.from-town");
            var combat = Object.FindAnyObjectByType<CombatController>();
            yield return Fight(combat, "encounter.mine-vermin-nest", new Vector3(-2f, 0f, 0.5f));
            var foes = Foes(combat);
            Assert.IsNotEmpty(foes, "the tunnel rats and the rubble crawler");
            foreach (var foe in foes)
            {
                var motion = foe.GetComponent<CreatureMotion>();
                Assert.AreEqual(CreatureGait.Scuttle, motion.Profile.Gait, foe.name);
                Debug.Log($"BB-4 {foe.name}: {(foe.Dressed ? "a body with " + motion.PartCount + " moving parts" : "a capsule (scene built before BB-4)")}");
                yield return ShowsAttackHitAndDeath(combat, foe);
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator TheVigil_Drifts_Flickers_AndFades_AndASpellShowsItsShape()
        {
            BreachStorySceneTests.IntoTheBreach();
            yield return MainQuestTownSceneTests.Go(SceneNames.MineBreach, "breach.from-deep");
            var combat = Object.FindAnyObjectByType<CombatController>();
            yield return Fight(combat, "encounter.breach-vigil-final", new Vector3(-5f, 0f, 2f));
            var foes = Foes(combat);
            var warden = foes.First(v => v.ContentId == "creature.vigil-warden");
            var frame = foes.First(v => v.ContentId == "creature.vigil-armor");
            var hero = combat.Views.First(v => v.Side == CombatSide.Party && v.Combatant != null);
            var feedback = combat.GetComponent<CombatFeedback>();

            // A spell's effect comes from its data: a 15-foot cone of cold, then a bolt and a beam at one creature.
            var terrain = combat.Terrain;
            var cone = new SpellArea(AreaShape.Cone, 15f, terrain.ToFeet(hero.transform.position), terrain.ToFeet(frame.transform.position));
            feedback.Play(new CombatFx(CombatFxKind.SpellCast, hero.Combatant, null) { DamageType = "cold", Area = cone });
            Assert.AreEqual(SpellEffectShape.Cone, feedback.LastPlan.Shape);
            Assert.AreEqual("cold", feedback.LastPlan.Look.Element);
            Assert.AreEqual(15f, feedback.LastPlan.SizeFeet);
            Assert.Greater(feedback.LiveEffects, 0, "the cone is in the air");
            foreach (var type in SpellEffectPlanner.SpellDamageTypes)
            {
                feedback.Play(new CombatFx(CombatFxKind.SpellCast, hero.Combatant, frame.Combatant) { DamageType = type, IsAttack = true });
                Assert.AreEqual(SpellEffectShape.Bolt, feedback.LastPlan.Shape, type);
                feedback.Play(new CombatFx(CombatFxKind.SpellCast, hero.Combatant, frame.Combatant) { DamageType = type });
                Assert.AreEqual(SpellEffectShape.Ray, feedback.LastPlan.Shape, type);
                var burst = new SpellArea(AreaShape.Burst, 10f, terrain.ToFeet(hero.transform.position), terrain.ToFeet(frame.transform.position));
                feedback.Play(new CombatFx(CombatFxKind.SpellCast, hero.Combatant, null) { DamageType = type, Area = burst });
                Assert.AreEqual(SpellEffectShape.Burst, feedback.LastPlan.Shape, type);
                Assert.AreEqual(type, feedback.LastPlan.Look.Element);
                yield return null;
            }

            yield return new WaitForSeconds(5f);
            Assert.AreEqual(0, feedback.LiveEffects, "every effect clears itself away");

            // The warden: a ghost. It drifts, thins when hurt, and fades instead of falling.
            var ghost = warden.GetComponent<CreatureMotion>();
            Assert.AreEqual(CreatureGait.Drift, ghost.Profile.Gait);
            Assert.IsTrue(ghost.OwnsFall, "a ghost's death is a fade, whatever body it has");
            yield return ShowsAttackHitAndDeath(combat, warden);
            Assert.Less(ghost.Pose.Alpha, 0.05f, "it has faded away");
            Assert.Less(Quaternion.Angle(warden.Body.localRotation, Quaternion.identity), 30f, "and wasn't tipped onto its side");

            // The ward-frame: a construct. Stiff; it comes apart if the scene gave it loose bands, and topples if not.
            var rigid = frame.GetComponent<CreatureMotion>();
            Assert.AreEqual(CreatureGait.Rigid, rigid.Profile.Gait);
            Debug.Log($"BB-4 {frame.name}: {rigid.PartCount} loose parts, {(rigid.OwnsFall ? "falls apart" : "topples (scene built before BB-4)")}");
            yield return ShowsAttackHitAndDeath(combat, frame);
        }

        /// <summary>One creature strikes, is struck and dies, and its body shows each.</summary>
        private static IEnumerator ShowsAttackHitAndDeath(CombatController combat, CombatantView view)
        {
            var motion = view.GetComponent<CreatureMotion>();
            var feedback = combat.GetComponent<CombatFeedback>();
            var foe = view.Combatant;
            var hero = combat.Views.First(v => v.Side == CombatSide.Party && v.Combatant != null).Combatant;
            Assert.IsNotNull(motion, view.name + " can be moved by code");
            Assert.IsTrue(motion.Driving, view.name + " has no clips of its own, so code moves it");

            // Its Strike: the same beat the rules write for a real one. It goes at the hero and comes back.
            combat.Encounter.Log.Fx(new CombatFx(CombatFxKind.Strike, foe, hero) { Degree = DegreeOfSuccess.Success, Amount = 3, Weapon = foe.MeleeWeapon });
            combat.SendMessage("FlushFloatingText");
            Assert.AreEqual(CreatureMoment.Attack, motion.LastMoment, view.name + " attacks");
            Assert.IsTrue(motion.Lunging);
            var toHero = combat.ViewOf(hero).transform.position - view.transform.position;
            toHero.y = 0f;
            var reached = 0f;
            yield return WaitFor(() =>
            {
                var moved = view.transform.TransformVector(new Vector3(view.MotionOffset.x, 0f, view.MotionOffset.z));
                reached = Mathf.Max(reached, Vector3.Dot(moved, toHero.normalized));
                return !motion.Lunging;
            }, view.name + " to finish its lunge", 3f);
            // A quarter of its reach is enough to be sure of the direction even when the test's frames are slow.
            Assert.Greater(reached, motion.Profile.Lunge * 0.25f, view.name + " went toward its target");

            // Hurt: it flinches (and the feedback flashes it and pushes it back, as for anyone).
            combat.Encounter.Log.Fx(new CombatFx(CombatFxKind.Strike, hero, foe) { Degree = DegreeOfSuccess.Success, Amount = 4, Weapon = hero.MeleeWeapon });
            combat.SendMessage("FlushFloatingText");
            Assert.AreEqual(CreatureMoment.Hit, motion.LastMoment, view.name + " is hit");
            var rest = MotionPose.Rest;
            var jolted = false;
            yield return WaitFor(() =>
            {
                var pose = motion.Pose;
                jolted |= Mathf.Abs(pose.Pitch) > 1.5f || Mathf.Abs(pose.Yaw) > 1.5f || pose.Alpha < 0.9f || Mathf.Abs(pose.ScaleY - rest.ScaleY) > 0.04f;
                return !motion.Flinching;
            }, view.name + " to finish flinching", 3f);
            Assert.IsTrue(jolted, view.name + " showed the hit");

            // Death: shown once, and it stays down.
            var deaths = feedback.DeathsShown;
            foe.Creature.Die();
            view.ShowState();
            yield return WaitFor(() => motion.DeathProgress >= 1f, view.name + " to die", 4f);
            Assert.AreEqual(CreatureMoment.Death, motion.LastMoment);
            Assert.AreEqual(deaths + 1, feedback.DeathsShown, "its death leaves something in the air");
            // Long enough for a toppling body to come to rest. (If this was the last foe the fight is over by now; a
            // scene may clear its dead away then, so only a body that's still there is looked at.)
            yield return new WaitForSeconds(1.5f);
            if (!view.isActiveAndEnabled)
            {
                yield break;
            }

            if (motion.OwnsFall)
            {
                Assert.IsTrue(view.MotionScale.y < 0.5f || motion.Pose.Alpha < 0.05f, view.name + " folded up or faded");
            }
            else
            {
                Assert.IsTrue(view.Settled, view.name + " came to rest");
                Assert.Greater(Quaternion.Angle(view.Body.localRotation, Quaternion.identity), 60f, view.name + " tipped over");
            }

            // Nothing more plays on a body.
            var moments = motion.MomentsPlayed;
            if (combat.Encounter != null)
            {
                combat.Encounter.Log.Fx(new CombatFx(CombatFxKind.Strike, hero, foe) { Degree = DegreeOfSuccess.Success, Amount = 4 });
                combat.SendMessage("FlushFloatingText");
            }

            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(moments, motion.MomentsPlayed, "the dead don't flinch");
        }

        private static List<CombatantView> Foes(CombatController combat) =>
            combat.Views.Where(v => v != null && v.Side == CombatSide.Enemies && v.Combatant != null && !v.Combatant.IsRemoved && v.isActiveAndEnabled).ToList();

        /// <summary>Puts the party beside an encounter and starts the fight, with enemies that only stand.</summary>
        private static IEnumerator Fight(CombatController combat, string encounterId, Vector3 offset)
        {
            HeroPointQuiet.ForSceneParty();
            combat.Brain = new PassiveBrain();
            combat.AiStepDelay = 0.02f;
            yield return new WaitForSeconds(0.5f);
            StopTalk();
            var marker = Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude).Single(m => m.EncounterId == encounterId);
            foreach (var other in Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude).Where(m => m != marker))
            {
                other.gameObject.SetActive(false);
            }

            Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(marker.transform.position + offset, out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas), "walkable ground beside " + encounterId);
            foreach (var member in Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>().Members)
            {
                member.Agent.Warp(hit.position + new Vector3(-0.8f * member.Slot, 0f, 0f));
            }

            yield return new WaitForSeconds(0.5f);
            StopTalk();
            if (!combat.InCombat)
            {
                combat.StartCombat("The party attacks.", marker);
            }

            yield return WaitFor(() => combat.InCombat, "the fight to start", 5f);
            yield return new WaitForSeconds(0.5f);
            StopTalk();
        }

        private static void StopTalk()
        {
            if (DialogueController.IsAnyOpen)
            {
                DialogueController.Active.Runner.Stop();
            }
        }
    }
}
