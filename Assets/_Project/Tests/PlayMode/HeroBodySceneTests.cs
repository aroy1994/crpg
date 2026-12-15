using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Party;
using Crpg.UI.Creation;
using Crpg.Unity.Art;
using Crpg.Unity.Characters;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Exploration;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// BB-5: a new hero of each first-release ancestry shows a real model in character creation and in the game. Needs
    /// the character models on this computer and the scenes rebuilt since (the figure library is made by the scene
    /// builders); without them these tests are ignored, and the last one checks the stand-in figure still works.
    /// </summary>
    public class HeroBodySceneTests
    {
        internal const string CreationScenePath = "Assets/_Project/Scenes/CharacterCreation.unity";

        /// <summary>One quick-start build per first-release ancestry (the hero's class doesn't matter here).</summary>
        internal static readonly (string ancestry, string build)[] Heroes =
        {
            ("ancestry.human", "build.quickstart-cleric"),
            ("ancestry.dwarf", "build.quickstart-fighter"),
            ("ancestry.elf", "build.quickstart-rogue"),
            ("ancestry.halfling", "build.quickstart-sorcerer"),
        };

        private const string NoModels = "The hero bodies aren't in this scene: the character models aren't on this computer, or the scenes weren't rebuilt after BB-5 "
            + "(CRPG > Build Menu Scenes and the story scenes).";

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            StoryDirector.BanterOn = true;
            GameSession.Clear();
            yield return null;
        }

        /// <summary>The ancestry's bodies the open scene can show.</summary>
        internal static IReadOnlyList<HeroBodyData> Showable(string ancestry) =>
            HeroBodies.ModelsFor(ContentSource.Registry, ancestry, PartyFigures.CanShow);

        internal static bool EveryAncestryHasAModelHere => Heroes.All(h => Showable(h.ancestry).Count > 0);

        /// <summary>
        /// A party of four heroes, one of each ancestry, each given the first body of its ancestry (and, from the second
        /// on, a clothes tint). The bodies are picked from the data, not from a scene: the scene decides later whether
        /// it can show them.
        /// </summary>
        internal static PartyState FourHeroes()
        {
            var registry = ContentSource.Registry;
            PartyState party = null;
            for (var i = 0; i < Heroes.Length; i++)
            {
                var build = registry.Get<BuildData>(Heroes[i].build).Clone();
                Assert.AreEqual(Heroes[i].ancestry, build.AncestryId, Heroes[i].build);
                var body = HeroBodies.ModelsFor(registry, build.AncestryId, _ => true).First();
                build.Appearance.Body = body.Id;
                build.Appearance.ClothingTint = i == 0 || body.Tints.Count == 0 ? null : body.Tints[(i - 1) % body.Tints.Count].Id;
                if (party == null)
                {
                    party = MainQuestTownSceneTests.AfterTheOpening();
                    var main = party.MainCharacter.Build;
                    Assert.AreEqual(Heroes[1].ancestry, main.AncestryId, "the stand-in party's hero is the dwarf fighter");
                }

                if (build.AncestryId == party.MainCharacter.Build.AncestryId)
                {
                    party.MainCharacter.Build.Appearance.Body = build.Appearance.Body;
                    party.MainCharacter.Build.Appearance.ClothingTint = build.Appearance.ClothingTint;
                }
                else
                {
                    party.Add(build);
                }
            }

            HeroPointQuiet.ForSceneParty();
            return party;
        }

        [UnityTest]
        public IEnumerator Creation_ShowsARealModel_ForEachAncestry_AndOnlyClothesCanBeTinted()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(CreationScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(SceneNames.CharacterCreation);
#endif
            yield return OpeningSceneTests.WaitFor(() => Object.FindAnyObjectByType<CharacterCreationScreen>()?.View != null, "character creation");
            if (!EveryAncestryHasAModelHere)
            {
                Assert.Ignore(NoModels);
            }

            var screen = Object.FindAnyObjectByType<CharacterCreationScreen>();
            var view = screen.View;
            var draft = view.Draft;
            var root = screen.GetComponent<UIDocument>().rootVisualElement;
            Assert.IsNotNull(screen.PreviewFigure, "the preview figure");

            foreach (var (ancestry, _) in Heroes)
            {
                draft.SetAncestry(ancestry);
                view.Go(CreationStep.Appearance);
                yield return null;

                var offered = draft.OfferedBodies;
                CollectionAssert.AreEquivalent(Showable(ancestry).Select(b => b.Id).ToList(), offered.Select(o => o.Id).ToList(), ancestry);
                Assert.IsTrue(draft.HasModelBody, $"{ancestry}: a new hero starts in a model body");
                var model = screen.PreviewFigure.Model;
                Assert.IsNotNull(model, $"{ancestry}: the preview shows the model");
                Assert.IsNotEmpty(model.GetComponentsInChildren<SkinnedMeshRenderer>(true), ancestry);
                Assert.IsNull(model.GetComponent<FigureAnimator>(), "the preview only stands: no walk-and-fight driver");
                Assert.IsFalse(screen.PreviewFigure.BodyRenderer.enabled, $"{ancestry}: the capsule is put away");
                Assert.IsNull(screen.PreviewFigure.transform.Find("Appearance"), $"{ancestry}: no stand-in head or hair");

                // The rows that shape the stand-in figure are gone; Body and Clothing remain.
                var sections = root.Query<Label>(className: "section-title").ToList().Select(l => l.text).ToList();
                CollectionAssert.Contains(sections, "Body");
                CollectionAssert.DoesNotContain(sections, "Head");
                CollectionAssert.DoesNotContain(sections, "Hair");
                CollectionAssert.DoesNotContain(sections, "Hair color");
                CollectionAssert.DoesNotContain(sections, "Skin");
                CollectionAssert.DoesNotContain(sections, "Eyes");

                // Every body on offer shows, and a tint changes the material without replacing anything else.
                foreach (var option in offered)
                {
                    draft.SetBody(option.Id);
                    view.Go(CreationStep.Appearance);
                    yield return null;
                    Assert.IsNotNull(screen.PreviewFigure.Model, option.Id);
                    Assert.AreEqual(PartyFigures.WearKey(draft.Appearance), screen.PreviewFigure.Model.GetComponent<PartyFigure>().Wears, option.Id);
                }

                var tints = draft.OfferedClothingTints;
                if (tints.Count > 0)
                {
                    CollectionAssert.Contains(root.Query<Label>(className: "section-title").ToList().Select(l => l.text).ToList(), "Clothing");
                    var plain = screen.PreviewFigure.Model.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterial;
                    Assert.IsNotNull(root.Q<Button>("clothing-tint-" + tints[0].Id), "the tint's swatch");
                    draft.Appearance.ClothingTint = tints[0].Id;
                    view.Go(CreationStep.Appearance);
                    yield return null;
                    var tinted = screen.PreviewFigure.Model.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterial;
                    Assert.AreNotSame(plain, tinted, $"{draft.Appearance.Body}: the {tints[0].Id} tint is another material");
                    Assert.IsTrue(tinted.IsKeywordEnabled("_CLOTH_TINT"), "the clothes-only tint");
                    draft.Appearance.ClothingTint = null;
                }

                // The portrait from the appearance is taken of the model (nothing to render without a graphics device).
                var portrait = AppearancePortraits.Get(CreationCatalog.AppearancePortraits[0].Id, draft.Appearance, draft.Ancestry);
                if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                {
                    Assert.IsNotNull(portrait, ancestry);
                    Assert.AreEqual(PortraitStudio.ShotWidth, portrait.width);
                }
            }

            // Back to an ancestry with no bodies: the capsule figure returns.
            draft.SetAncestry("ancestry.reedfolk");
            view.Go(CreationStep.Appearance);
            yield return null;
            Assert.IsNull(screen.PreviewFigure.Model);
            Assert.IsTrue(screen.PreviewFigure.BodyRenderer.enabled, "the capsule is back");
            Assert.IsNotNull(screen.PreviewFigure.transform.Find("Appearance"), "with its head and hair");
            CollectionAssert.Contains(root.Query<Label>(className: "section-title").ToList().Select(l => l.text).ToList(), "Head");
        }

        [UnityTest]
        public IEnumerator InTheGame_AHeroOfEachAncestry_WearsTheChosenModel()
        {
            var party = FourHeroes();
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(0.5f);
            if (!party.Members.All(m => PartyFigures.CanShow(m.Build.Appearance.Body)))
            {
                Assert.Ignore(NoModels);
            }

            var views = Object.FindAnyObjectByType<ExplorationController>().PartyViews.ToList();
            Assert.AreEqual(4, views.Count);
            var combat = Object.FindAnyObjectByType<CombatController>();
            for (var i = 0; i < views.Count; i++)
            {
                var member = party.Members[i];
                var view = views[i];
                var worn = view.Body.GetComponentInChildren<PartyFigure>(true);
                Assert.IsNotNull(worn, $"{member.Name}: a model on the party slot");
                Assert.AreEqual(PartyFigures.WearKey(member.Build.Appearance), worn.Wears, member.Name);
                Assert.IsTrue(view.Dressed, $"{member.Name}: the capsule is hidden under the model");
                Assert.IsNull(view.transform.Find("Appearance"), $"{member.Name}: no stand-in head");
                Assert.IsNotEmpty(worn.GetComponentsInChildren<SkinnedMeshRenderer>(true), member.Name);
                Assert.IsNotNull(worn.GetComponent<FigureAnimator>(), $"{member.Name}: walks and fights with the shared humanoid animations");
                Assert.AreEqual(PartyFigures.FigureName, worn.gameObject.name);
                var height = PartyFigures.HeightOf(member.Build.Appearance.Body);
                Assert.Greater(height, 0.8f);
                Assert.AreEqual(1f, worn.transform.lossyScale.y, 0.02f, $"{member.Name}: the model stands at its own size");
                if (!string.IsNullOrEmpty(member.Build.Appearance.ClothingTint))
                {
                    Assert.IsTrue(worn.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterials[0].IsKeywordEnabled("_CLOTH_TINT"), $"{member.Name}: tinted clothes");
                }
            }

            // Dressing again (it runs after every level-up and equipment change) leaves the same figure standing...
            var before = views[0].Body.GetComponentInChildren<PartyFigure>(true);
            combat.RefreshPartyFigures();
            yield return null;
            Assert.AreSame(before, views[0].Body.GetComponentInChildren<PartyFigure>(true));

            // ...and a new tint swaps it.
            var hero = party.Members[0].Build;
            var tint = ContentSource.Registry.Get<HeroBodyData>(hero.Appearance.Body).Tints.Select(t => t.Id).FirstOrDefault(t => t != hero.Appearance.ClothingTint);
            if (tint != null)
            {
                hero.Appearance.ClothingTint = tint;
                combat.RefreshPartyFigures();
                yield return null;
                var after = views[0].Body.GetComponentsInChildren<PartyFigure>(true);
                Assert.AreEqual(1, after.Length, "one figure on the slot");
                Assert.AreEqual(PartyFigures.WearKey(hero.Appearance), after[0].Wears);
            }
        }

        [UnityTest]
        public IEnumerator AHeroWithAStandInBody_OrABodyThisSceneLacks_KeepsTheCapsuleFigure()
        {
            var party = MainQuestTownSceneTests.AfterTheOpening();
            var second = ContentSource.Registry.Get<BuildData>("build.quickstart-rogue").Clone();
            second.Appearance.Body = "body.model.no-such-model";
            party.Add(second);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(0.5f);

            Assert.IsFalse(HeroBodies.IsModel(party.MainCharacter.Build.Appearance.Body), "the quick-start hero has a stand-in body");
            var views = Object.FindAnyObjectByType<ExplorationController>().PartyViews.ToList();
            Assert.AreEqual(2, views.Count);
            foreach (var view in views)
            {
                Assert.IsNull(view.Body.GetComponentInChildren<PartyFigure>(true), "no model");
                Assert.IsFalse(view.Dressed, "the capsule shows");
                Assert.IsNotNull(view.transform.Find("Appearance/Head"), "with the stand-in head");
            }
        }
    }
}
