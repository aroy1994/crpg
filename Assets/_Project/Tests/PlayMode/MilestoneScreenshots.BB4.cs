#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Spells;
using Crpg.Rules.Checks;
using Crpg.Unity.Combat;
using Crpg.Unity.Exploration;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// BB-4: creatures and effects. A mine fight with the rats and the crawler mid-lunge, a Breach fight with the Vigil
    /// (a warden fading, a ward-frame struck), and a spell mid-cast (a cone of fire over the Touched).
    /// </summary>
    public partial class MilestoneScreenshots
    {
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator BB4_CreaturesAndEffects()
        {
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            GameSession.Clear();
            StoryDirector.BanterOn = false;
            // Pictures as the player sees them: no area names or other developer labels in the world.
            DeveloperMode.Override = false;
            try
            {
                var party = BreachStorySceneTests.IntoTheBreach();
                foreach (var flag in new[] { "flag.m4-vane-visited", "flag.m4-vane-refused", "flag.m5-done", "flag.m6-entered" })
                {
                    party.Flags.Set(flag, true);
                }

                // BB-4-1: a mine fight. The tunnel rats and the rubble crawler in the collapsed tunnels; one rat leaps
                // at the hero while the hero's blow lands on the crawler.
                yield return MainQuestTownSceneTests.Go(SceneNames.MineUpperWorkings, "upper.from-town");
                var combat = Posed();
                var exploration = Object.FindAnyObjectByType<ExplorationController>();
                GiveTorch(exploration, exploration.PartyViews.First());
                yield return FightAt("encounter.mine-vermin-nest", new Vector3(-2.5f, 0f, 1f));
                var hero = combat.Views.First(v => v.Side == CombatSide.Party && v.Combatant != null);
                var foes = Bb4Foes(combat);
                Assert.IsNotEmpty(foes, "the vermin nest");
                Debug.Log("BB-4-1: " + string.Join(", ", foes.Select(f => $"{f.name} {(f.Dressed ? "body" : "capsule")} {f.GetComponent<CreatureMotion>()?.Profile?.Gait}")));
                foreach (var foe in foes)
                {
                    Face(foe.transform, hero.transform.position);
                }

                Look(foes.Aggregate(hero.transform.position, (sum, v) => sum + v.transform.position) / (foes.Count + 1), 8.5f);
                yield return new WaitForSeconds(1f);
                yield return ShadersReady();
                var feedback = combat.GetComponent<CombatFeedback>();
                Bb4Beat(combat, new CombatFx(CombatFxKind.Strike, foes[0].Combatant, hero.Combatant) { Degree = DegreeOfSuccess.Failure, Weapon = foes[0].Combatant.MeleeWeapon });
                Bb4Beat(combat, new CombatFx(CombatFxKind.Strike, hero.Combatant, foes.Last().Combatant) { Degree = DegreeOfSuccess.Success, Amount = 5, DamageType = "slashing", Weapon = hero.Combatant.MeleeWeapon });
                yield return new WaitForSeconds(0.11f);
                yield return CaptureJpg("BB-4-1");
                yield return new WaitForSeconds(1.5f);

                // BB-4-2: the Breach, the Vigil. The warden drifts at the hero; a ward-frame takes a critical hit.
                yield return MainQuestTownSceneTests.Go(SceneNames.MineBreach, "breach.from-deep");
                combat = Posed();
                yield return FightAt("encounter.breach-vigil-final", new Vector3(-4f, 0f, 1.5f));
                hero = combat.Views.First(v => v.Side == CombatSide.Party && v.Combatant != null);
                foes = Bb4Foes(combat);
                var warden = foes.First(v => v.ContentId == "creature.vigil-warden");
                var frame = foes.First(v => v.ContentId == "creature.vigil-armor");
                Debug.Log("BB-4-2: " + string.Join(", ", foes.Select(f => $"{f.name} {(f.Dressed ? "body" : "capsule")} {f.GetComponent<CreatureMotion>()?.Profile?.Gait} parts {f.GetComponent<CreatureMotion>()?.PartCount}")));
                Look((hero.transform.position + warden.transform.position + frame.transform.position) / 3f, 10f);
                yield return new WaitForSeconds(1f);
                yield return ShadersReady();
                feedback = combat.GetComponent<CombatFeedback>();
                Bb4Beat(combat, new CombatFx(CombatFxKind.Strike, warden.Combatant, hero.Combatant) { Degree = DegreeOfSuccess.Success, Amount = 4, DamageType = "void", Weapon = warden.Combatant.MeleeWeapon });
                Bb4Beat(combat, new CombatFx(CombatFxKind.Strike, hero.Combatant, frame.Combatant) { Degree = DegreeOfSuccess.CriticalSuccess, Amount = 12, DamageType = "slashing", Weapon = hero.Combatant.MeleeWeapon });
                yield return new WaitForSeconds(0.14f);
                yield return CaptureJpg("BB-4-2");
                yield return new WaitForSeconds(1.5f);

                // BB-4-3: a spell mid-cast. A 15-foot cone of fire from the party's caster over the Touched in the stone halls.
                yield return MainQuestTownSceneTests.Go(SceneNames.MineBreach, "breach.from-deep");
                combat = Posed();
                yield return FightAt("encounter.breach-touched", new Vector3(-3.5f, 0f, 1.5f));
                var heroes = combat.Views.Where(v => v.Side == CombatSide.Party && v.Combatant != null).ToList();
                var caster = heroes.Last();
                foes = Bb4Foes(combat);
                Debug.Log("BB-4-3: " + string.Join(", ", foes.Select(f => $"{f.name} {(f.Dressed ? "body" : "capsule")} {f.GetComponent<CreatureMotion>()?.Profile?.Gait}")));
                var nearest = foes.OrderBy(f => Vector3.Distance(f.transform.position, caster.transform.position)).First();
                Look((caster.transform.position + nearest.transform.position) * 0.5f, 10f);
                yield return new WaitForSeconds(1f);
                yield return ShadersReady();
                feedback = combat.GetComponent<CombatFeedback>();
                var terrain = combat.Terrain;
                var cone = new SpellArea(AreaShape.Cone, 15f, terrain.ToFeet(caster.transform.position), terrain.ToFeet(nearest.transform.position));
                Bb4Beat(combat, new CombatFx(CombatFxKind.SpellCast, caster.Combatant, null) { SpellId = "spell.breathe-fire", DamageType = "fire", Area = cone });
                foreach (var foe in foes.Where(f => cone.Contains(terrain.ToFeet(f.transform.position))))
                {
                    Bb4Beat(combat, new CombatFx(CombatFxKind.SpellHit, caster.Combatant, foe.Combatant) { DamageType = "fire", Degree = DegreeOfSuccess.Failure, Amount = 7 });
                }

                Assert.AreEqual(SpellEffectShape.Cone, feedback.LastPlan.Shape, "the effect is chosen from the spell's area");
                yield return new WaitForSeconds(0.3f);
                yield return CaptureJpg("BB-4-3");
                yield return new WaitForSeconds(1f);
            }
            finally
            {
                DeveloperMode.Override = null;
                StoryDirector.BanterOn = true;
            }
        }

        /// <summary>One visual beat, sent the way the rules send it, so the effects and the creatures' own motion both play.</summary>
        private static void Bb4Beat(CombatController combat, CombatFx fx)
        {
            combat.Encounter.Log.Fx(fx);
            combat.SendMessage("FlushFloatingText");
        }

        /// <summary>The scene's fight, with enemies that only stand (the picture is posed).</summary>
        private static CombatController Posed()
        {
            var combat = Object.FindAnyObjectByType<CombatController>();
            combat.Brain = new PassiveBrain();
            combat.AiStepDelay = 0.05f;
            return combat;
        }

        private static System.Collections.Generic.List<CombatantView> Bb4Foes(CombatController combat) =>
            combat.Views.Where(v => v != null && v.Side == CombatSide.Enemies && v.Combatant != null && !v.Combatant.IsRemoved && v.isActiveAndEnabled).ToList();
    }
}
#endif
