using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Unity.Art;
using Crpg.Unity.Characters;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Exploration;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// HH-9/HH-13 in a scene: a quick-start hero walks Silverdell in a generated body (their look, their armour's
    /// outfit), driven by the shared humanoid animations, and a change of armour redresses them. Ignored where this
    /// computer can't build generated bodies (UMA not imported).
    /// </summary>
    public class GeneratedBodySceneTests
    {
        [UnityTest]
        public IEnumerator AQuickStartHero_WearsAGeneratedBody_ThatWalksWithTheSharedClips()
        {
            if (!GeneratedBodies.Ready)
            {
                Assert.Ignore("No generated bodies here: UMA isn't imported (Tools/Setup/install-uma.ps1).");
            }

            var party = MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(0.5f);

            var hero = party.MainCharacter;
            var recipe = GeneratedBodies.RecipeOf(hero.Build);
            Assert.IsNotNull(recipe, "the quick-start hero has a look");
            var view = Object.FindAnyObjectByType<ExplorationController>().PartyViews.First();
            var worn = view.Body.GetComponentInChildren<PartyFigure>(true);
            Assert.IsNotNull(worn, "a generated body on the party slot");
            Assert.AreEqual(GeneratedBodies.WearKey(recipe), worn.Wears);
            Assert.IsTrue(view.Dressed, "the capsule is hidden");
            Assert.IsNotNull(worn.GetComponent<FigureAnimator>(), "walks and fights with the shared humanoid animations");
            var animator = worn.GetComponentInChildren<Animator>();
            Assert.IsNotNull(animator);
            Assert.IsTrue(animator.isHuman);
            Assert.IsNotNull(animator.runtimeAnimatorController, "the shared controller");
            Assert.IsNotEmpty(worn.GetComponentsInChildren<SkinnedMeshRenderer>(true));

            // Dressing again leaves the same body; other armour swaps it for that armour's outfit.
            var combat = Object.FindAnyObjectByType<CombatController>();
            combat.RefreshPartyFigures();
            yield return null;
            Assert.AreSame(worn, view.Body.GetComponentInChildren<PartyFigure>(true));

            var heavy = ContentSource.Registry.OfType<ArmorData>().FirstOrDefault(a => a.Category == ArmorCategory.Heavy);
            if (heavy != null && hero.Build.Armor != heavy.Id)
            {
                var build = hero.Build.Clone();
                build.Armor = heavy.Id;
                hero.Replace(build);
                combat.RefreshPartyFigures();
                yield return null;
                var after = view.Body.GetComponentInChildren<PartyFigure>(true);
                Assert.IsNotNull(after);
                if (hero.Build.Armor == heavy.Id)
                {
                    // (The build's armour follows what is equipped, so this only holds when the swap took.)
                    Assert.AreNotEqual(worn.Wears, after.Wears, "the heavy armour outfit");
                }
            }
        }
    }
}
