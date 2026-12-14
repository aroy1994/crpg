using System.Collections;
using System.Linq;
using Crpg.Game.Animation;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Ai;
using Crpg.Rules.Checks;
using Crpg.Unity.Art;
using Crpg.Unity.Combat;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.DialogueDriver;
using P = Crpg.Unity.Art.HumanoidAnimatorParameters;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// Z-6: in a real fight with human foes (the saboteurs in the Upper Workings), a figure swings when its creature
    /// Strikes, flinches when it's hurt, and falls and stays down when it dies, without the old tip-onto-its-side.
    /// Needs the two free character packs and the shared controller (CRPG/Art/Build Humanoid Controller) in the project.
    /// </summary>
    public class FigureAnimationSceneTests
    {
        private const string Saboteurs = "encounter.mine-saboteurs";

        /// <summary>Enemies that just stand there, so nothing but the test moves the figures.</summary>
        private sealed class PassiveBrain : IEnemyBrain
        {
            public AiDecision Decide(Encounter encounter, Combatant self) => AiDecision.EndTurn("passive test enemy");
        }

        [UnitySetUp]
        public IEnumerator Fresh()
        {
            GameSession.Clear();
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            Crpg.Unity.Story.StoryDirector.BanterOn = true;
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator AHumanFoe_Swings_Flinches_AndFalls()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/_Project/Scenes/{SceneNames.MineUpperWorkings}.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
            yield return null;
            HeroPointQuiet.ForSceneParty();
            var combat = Object.FindAnyObjectByType<CombatController>();
            combat.Brain = new PassiveBrain();
            combat.AiStepDelay = 0.02f;
            var marker = Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude).Single(m => m.EncounterId == Saboteurs);
            foreach (var other in Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude).Where(m => m != marker))
            {
                other.gameObject.SetActive(false);
            }

            var drivers = marker.GetComponentsInChildren<FigureAnimator>();
            if (drivers.Length == 0)
            {
                Assert.Ignore("The saboteurs have no humanoid figures here (the free character packs aren't in this project, or the scene was built before Z-6).");
            }

            Assert.IsTrue(NavMesh.SamplePosition(marker.transform.position + new Vector3(-4f, 0f, 0f), out var hit, 3f, NavMesh.AllAreas));
            foreach (var member in Object.FindAnyObjectByType<PartyController>().Members)
            {
                member.Agent.Warp(hit.position + new Vector3(-0.8f * member.Slot, 0f, 0f));
            }

            combat.StartCombat("The party attacks.", marker);
            yield return WaitFor(() => combat.InCombat, "the fight to start", 5f);
            yield return new WaitForSeconds(0.3f);

            var view = marker.GetComponentsInChildren<CombatantView>().First(v => v.GetComponentInChildren<FigureAnimator>() != null && v.Combatant != null);
            var driver = view.GetComponentInChildren<FigureAnimator>();
            var animator = driver.Animator;
            var foe = view.Combatant;
            var hero = combat.Views.First(v => v.Side == CombatSide.Party && v.Combatant != null).Combatant;
            Assert.IsNotNull(animator, "the figure has an Animator");
            Assert.IsTrue(P.Has(animator, P.Dead) && P.Has(animator, P.Gait), "the figure uses the shared humanoid controller (CRPG/Art/Build Humanoid Controller, then rebuild the scenes)");
            if (!driver.CanFall)
            {
                Assert.Ignore("The controller has no death clip: the owner's Mixamo clips aren't in this project (Tools/Mixamo/README.md).");
            }

            Assert.IsTrue(view.FigureFalls, "it falls with its own death clip, so the view doesn't tip it over");
            Assert.IsTrue(animator.GetBool(P.CombatHash), "in a fight it stands ready");
            Assert.IsFalse(animator.GetBool(P.DeadHash));

            // A Strike by the foe: the same beat the rules write for a real one, handed on by the controller.
            var weapon = foe.MeleeWeapon;
            var attack = CombatAnimationPlanner.ForAttack(weapon);
            combat.Encounter.Log.Fx(new CombatFx(CombatFxKind.Strike, foe, hero) { Degree = DegreeOfSuccess.Success, Amount = 3, Weapon = weapon });
            combat.SendMessage("FlushFloatingText");
            Assert.AreEqual(attack, driver.LastCue, "the attacker swings at once");
            Assert.IsTrue(animator.GetBool(P.TriggerFor(attack)), $"the {P.TriggerFor(attack)} trigger is set");
            yield return WaitFor(() => InState(animator, P.TriggerFor(attack)), "the attack clip to start", 2f);

            // Damage to the foe: it flinches, a moment after the blow starts.
            var fired = driver.CuesFired;
            combat.Encounter.Log.Fx(new CombatFx(CombatFxKind.Strike, hero, foe) { Degree = DegreeOfSuccess.Success, Amount = 4, Weapon = hero.MeleeWeapon });
            combat.SendMessage("FlushFloatingText");
            Assert.AreEqual(fired, driver.CuesFired, "the flinch waits for the blow");
            yield return WaitFor(() => driver.CuesFired > fired, "the hit reaction", 2f);
            Assert.AreEqual(AnimationCue.HitA, driver.LastCue);
            yield return WaitFor(() => InState(animator, P.HitA), "the hit clip to start", 2f);

            // Death: Dead goes on and stays on, the death clip plays, and the body isn't also tipped over by the view.
            foe.Creature.Die();
            view.ShowState();
            yield return WaitFor(() => driver.ShowsDown && animator.GetBool(P.DeadHash), "the figure to fall", 2f);
            var variant = CombatAnimationPlanner.DeathVariant(foe.Id);
            Assert.AreEqual(variant, animator.GetInteger(P.DeathVariantHash));
            yield return WaitFor(() => InState(animator, P.DeathStates[variant]), "the death clip to start", 2f);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(animator.GetBool(P.DeadHash), "a dead creature stays down");
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName(P.DeathStates[variant]), "and stays in its death clip");
            Assert.Less(Quaternion.Angle(view.Body.localRotation, Quaternion.identity), 1f, "the death clip does the falling: the body isn't laid on its side as well");

            // Nothing more plays on a body.
            fired = driver.CuesFired;
            combat.Encounter.Log.Fx(new CombatFx(CombatFxKind.Strike, hero, foe) { Degree = DegreeOfSuccess.Success, Amount = 4 });
            combat.SendMessage("FlushFloatingText");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(fired, driver.CuesFired, "the dead don't flinch");
        }

        private static bool InState(Animator animator, string state) =>
            animator.GetCurrentAnimatorStateInfo(0).IsName(state) || (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).IsName(state));
    }
}
