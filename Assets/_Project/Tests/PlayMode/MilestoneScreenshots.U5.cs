#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Spells;
using Crpg.Rules.Checks;
using Crpg.Unity.Combat;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>U-5: combat feel. A fight in the flooded gallery with a critical hit, a fire burst, a cold cone and a bolt.</summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        public IEnumerator U5_CombatFeel()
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
            BreachStorySceneTests.IntoTheBreach();
            yield return MainQuestTownSceneTests.Go(SceneNames.MineDeepWorks, "deep.from-upper");
            yield return FightAt("encounter.mine-flooded-gallery", new Vector3(-3f, 0f, 2f));

            var combat = Object.FindAnyObjectByType<CombatController>();
            var feedback = combat.GetComponent<CombatFeedback>();
            Assert.IsNotNull(feedback, "combat plays its feedback");
            Assert.IsNotNull(CombatFxLibrary.Load(), "the effects library is in Resources");
            var heroes = combat.Views.Where(v => v.Combatant.Side == CombatSide.Party).ToList();
            var foes = combat.Views.Where(v => v.Combatant.Side != CombatSide.Party && !v.Combatant.IsRemoved).ToList();
            var hero = heroes.First();
            var caster = heroes.Last();
            var foe = foes.OrderBy(f => Vector3.Distance(f.transform.position, hero.transform.position)).First();
            var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            Look((hero.transform.position + foe.transform.position) * 0.5f, 11f);
            yield return new WaitForSeconds(0.5f);

            // 1. A critical hit: the foe flashes, is shoved back, sparks fly, and the camera jolts.
            Crpg.Game.Settings.GameplayOptions.CameraShake = true;
            feedback.Play(new CombatFx(CombatFxKind.Strike, hero.Combatant, foe.Combatant) { Degree = DegreeOfSuccess.CriticalSuccess, Amount = 14, DamageType = "slashing" });
            Assert.IsTrue(rig.IsShaking, "a critical hit shakes the camera");
            yield return new WaitForSeconds(0.06f);
            yield return CaptureWithUi("U-5-1");
            Crpg.Game.Settings.GameplayOptions.CameraShake = false;
            feedback.Play(new CombatFx(CombatFxKind.Strike, hero.Combatant, foe.Combatant) { Degree = DegreeOfSuccess.CriticalSuccess, Amount = 14, DamageType = "slashing" });
            Assert.IsFalse(rig.IsShaking, "with the option off, it doesn't");
            Crpg.Game.Settings.GameplayOptions.CameraShake = true;
            feedback.Play(new CombatFx(CombatFxKind.Strike, foe.Combatant, hero.Combatant) { Degree = DegreeOfSuccess.Failure });
            feedback.Play(new CombatFx(CombatFxKind.ShieldBlock, foe.Combatant, hero.Combatant) { Amount = 3 });
            yield return new WaitForSeconds(1.2f);

            // 2. A fire burst over the foes.
            var feet = combat.Terrain;
            var center = foe.transform.position;
            var caught = foes.Where(f => Vector3.Distance(f.transform.position, center) < 4f).ToList();
            var burst = new SpellArea(AreaShape.Burst, 10f, feet.ToFeet(caster.transform.position), feet.ToFeet(center));
            feedback.Play(new CombatFx(CombatFxKind.SpellCast, caster.Combatant, null) { SpellId = "spell.fireball", DamageType = "fire", Area = burst, Ranged = true });
            foreach (var f in caught)
            {
                feedback.Play(new CombatFx(CombatFxKind.SpellHit, caster.Combatant, f.Combatant) { DamageType = "fire", Degree = DegreeOfSuccess.Failure, Amount = 9 });
            }

            Look(center, 13f);
            yield return new WaitForSeconds(0.55f);
            yield return CaptureWithUi("U-5-2");
            yield return new WaitForSeconds(1.5f);

            // 3. A cone of cold from the caster's hands.
            var cone = new SpellArea(AreaShape.Cone, 15f, feet.ToFeet(caster.transform.position), feet.ToFeet(foe.transform.position));
            feedback.Play(new CombatFx(CombatFxKind.SpellCast, caster.Combatant, null) { DamageType = "cold", Area = cone });
            feedback.Play(new CombatFx(CombatFxKind.SpellHit, caster.Combatant, foe.Combatant) { DamageType = "cold", Degree = DegreeOfSuccess.CriticalFailure, Amount = 12 });
            Look((caster.transform.position + foe.transform.position) * 0.5f, 12f);
            yield return new WaitForSeconds(0.32f);
            yield return CaptureWithUi("U-5-3");
            yield return new WaitForSeconds(1.5f);

            // 4. A bolt of electricity leaving the hero, while a healing glow rises around them.
            // The nearest foe, so hero, bolt and target share one frame.
            var far = foe;
            Look((caster.transform.position * 0.7f) + (far.transform.position * 0.3f), 11f);
            yield return new WaitForSeconds(0.6f);
            feedback.Play(new CombatFx(CombatFxKind.SpellHit, caster.Combatant, hero.Combatant) { Healing = true });
            feedback.Play(new CombatFx(CombatFxKind.SpellCast, caster.Combatant, far.Combatant) { DamageType = "electricity", Ranged = true, IsAttack = true });
            feedback.Play(new CombatFx(CombatFxKind.SpellHit, caster.Combatant, far.Combatant) { DamageType = "electricity", Degree = DegreeOfSuccess.Success, IsAttack = true, Amount = 6 });
            yield return new WaitForSeconds(0.07f);
            Assert.Greater(feedback.LiveEffects, 0, "bolts and glows are in the air");
            yield return CaptureWithUi("U-5-4");

            // The real thing: a Strike through the rules reaches the feedback too.
            var before = feedback.Played.Count;
            combat.Encounter.Log.Fx(new CombatFx(CombatFxKind.Strike, hero.Combatant, foe.Combatant) { Degree = DegreeOfSuccess.Success, Amount = 5 });
            combat.Encounter.Log.Float(foe.Combatant, "Hit! 5");
            combat.SendMessage("FlushFloatingText");
            Assert.AreEqual(before + 1, feedback.Played.Count, "the controller hands each beat to the feedback");

            // Everything clears away, and nothing's left lit or flashing.
            yield return new WaitForSeconds(3.5f);
            Assert.AreEqual(0, feedback.LiveEffects, "effects clean themselves up");
            Assert.IsTrue(combat.Views.All(v => v.Settled), "every body is back where its state puts it");
            StoryDirector.BanterOn = true;
        }
    }
}

#endif
