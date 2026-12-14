#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.Linq;
using Crpg.Game.Animation;
using Crpg.Game.Combat;
using Crpg.Rules.Checks;
using Crpg.Unity.Art;
using Crpg.Unity.Combat;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>Z-6: the humanoid animations in a fight: a foe mid-swing, and a death.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator Z6_ASwing_AndADeath()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            GameSession.Clear();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            StoryDirector.BanterOn = false;
            Crpg.Unity.Settings.OptionsService.Current.Gameplay.Hints = false;
            Crpg.Game.Settings.GameplayOptions.Hints = false;

            // The saboteurs in the Upper Workings: two Hollow Banner cutthroats, by their lantern.
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.MineUpperWorkings, "upper.from-town");
            var combat = Object.FindAnyObjectByType<CombatController>();
            combat.Brain = new PassiveBrain(); // the picture is posed: nobody acts but as told below
            combat.AiStepDelay = 0.05f;
            yield return FightAt("encounter.mine-saboteurs", new Vector3(-1.5f, 0f, 0f));

            var foes = combat.Views.Where(v => v.Side == CombatSide.Enemies && v.Combatant != null && !v.Combatant.IsRemoved && v.GetComponentInChildren<FigureAnimator>() != null)
                .OrderBy(v => v.name).ToList();
            Assert.GreaterOrEqual(foes.Count, 2, "two human foes with animated figures (build the humanoid controller, then rebuild the scenes)");
            var hero = combat.Views.First(v => v.Side == CombatSide.Party && v.Combatant != null);
            var striker = foes.OrderBy(v => Vector3.Distance(v.transform.position, hero.transform.position)).First();
            var archer = foes.First(v => v != striker);
            Face(striker.transform, hero.transform.position);
            Face(archer.transform, hero.transform.position);
            var between = (striker.transform.position + hero.transform.position) * 0.5f;
            Look(between, 8f);
            yield return new WaitForSeconds(0.8f);
            yield return ShadersReady();

            // Z-6-1: mid-swing. One cutthroat thrusts at the hero while the other draws a bow; the hero is hit.
            combat.Encounter.Log.Fx(new CombatFx(CombatFxKind.Strike, striker.Combatant, hero.Combatant) { Degree = DegreeOfSuccess.Success, Amount = 4, DamageType = "piercing", Weapon = striker.Combatant.MeleeWeapon });
            combat.Encounter.Log.Fx(new CombatFx(CombatFxKind.Strike, archer.Combatant, hero.Combatant) { Degree = DegreeOfSuccess.Failure, Ranged = true, Weapon = archer.Combatant.RangedWeapon });
            combat.SendMessage("FlushFloatingText");
            var strikeDriver = striker.GetComponentInChildren<FigureAnimator>();
            Debug.Log($"Z6 swing: {striker.name} plays {strikeDriver.LastCue}, {archer.name} plays {archer.GetComponentInChildren<FigureAnimator>().LastCue}");
            Assert.AreEqual(CombatAnimationPlanner.ForAttack(striker.Combatant.MeleeWeapon), strikeDriver.LastCue);
            // About a third of the way into the thrust (2.6 s clip, played half as fast again).
            yield return new WaitForSeconds(0.6f);
            var info = strikeDriver.Animator.GetCurrentAnimatorStateInfo(0);
            Debug.Log($"Z6 swing: animator at {info.normalizedTime:0.00} of its state, in transition {strikeDriver.Animator.IsInTransition(0)}");
            yield return CaptureJpg("Z-6-1");
            yield return new WaitForSeconds(1.5f);

            // Z-6-2: a death in combat. The striker is cut down and falls; the other flinches from a second blow.
            combat.Encounter.Log.Fx(new CombatFx(CombatFxKind.Strike, hero.Combatant, striker.Combatant) { Degree = DegreeOfSuccess.CriticalSuccess, Amount = 30, DamageType = "slashing", Weapon = hero.Combatant.MeleeWeapon });
            striker.Combatant.Creature.Die();
            striker.ShowState();
            combat.SendMessage("FlushFloatingText");
            yield return WaitUntil(() => strikeDriver.ShowsDown, 3f);
            Assert.IsTrue(strikeDriver.ShowsDown, "the figure is told its creature is dead");
            Look((striker.transform.position + archer.transform.position) * 0.5f, 8f);
            // Far enough into the fall to read as one (the two death clips run 2.6 s and 4.4 s).
            yield return new WaitForSeconds(1.7f);
            info = strikeDriver.Animator.GetCurrentAnimatorStateInfo(0);
            Debug.Log($"Z6 death: animator at {info.normalizedTime:0.00} of its state; Dead {strikeDriver.Animator.GetBool(HumanoidAnimatorParameters.DeadHash)}, variant {strikeDriver.Animator.GetInteger(HumanoidAnimatorParameters.DeathVariantHash)}");
            yield return CaptureJpg("Z-6-2");
            StoryDirector.BanterOn = true;
        }

        private static void Face(Transform who, Vector3 toward)
        {
            var flat = toward - who.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.001f)
            {
                who.rotation = Quaternion.LookRotation(flat);
            }
        }
    }
}

#endif
