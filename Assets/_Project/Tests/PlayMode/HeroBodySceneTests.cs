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

        /// <summary>
        /// HH-12 (replaces BB-5's model-body check, now that the appearance step is the generator): every pickable
        /// ancestry's new hero stands in the preview as a generated body of that ancestry, for both body types, in
        /// clothes; skin is a color of the body (no clothes tint is offered), so changing it rebuilds the same body
        /// in place with the same clothes and only the skin color changed.
        /// </summary>
        [UnityTest]
        public IEnumerator Creation_ShowsAGeneratedBody_ForEachAncestry_AndSkinIsNotAClothesTint()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(CreationScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(SceneNames.CharacterCreation);
#endif
            yield return OpeningSceneTests.WaitFor(() => Object.FindAnyObjectByType<CharacterCreationScreen>()?.View != null, "character creation");
            if (!GeneratedBodies.Ready)
            {
                Assert.Ignore("No generated bodies here: UMA isn't imported, or its UMAIgnore tag is missing.");
            }

            var screen = Object.FindAnyObjectByType<CharacterCreationScreen>();
            var view = screen.View;
            var draft = view.Draft;
            var root = screen.GetComponent<UIDocument>().rootVisualElement;
            Assert.IsNotNull(screen.PreviewFigure, "the preview figure");
            var ancestries = draft.AncestryOptions.Select(a => a.Id).ToList();
            Assert.IsNotEmpty(ancestries);

            foreach (var ancestry in ancestries)
            {
                draft.SetAncestry(ancestry);
                view.Go(CreationStep.Appearance);
                yield return null;

                // Read the look afresh after every redraw: the generator swaps in a completed copy whenever fitting it
                // to the ancestry or body type changes something (a type-2 body drops a beard, for one).
                var look = draft.Appearance.Look;
                Assert.IsNotNull(look, $"{ancestry}: the generator made a look");
                Assert.AreEqual(ancestry, look.Ancestry);
                Assert.IsFalse(draft.HasModelBody, $"{ancestry}: no ready-made model body (it would win over the look in play)");
                Assert.IsEmpty(Crpg.Game.Characters.Looks.LookGenerator.Problems(GeneratedBodies.Book, look, ancestry), ancestry);

                var sections = root.Query<Label>(className: "section-title").ToList().Select(l => l.text).ToList();
                CollectionAssert.Contains(sections, "Body type", ancestry);
                CollectionAssert.Contains(sections, "Colors", ancestry);
                CollectionAssert.Contains(sections, "Ears", ancestry);
                CollectionAssert.DoesNotContain(sections, "Clothing", $"{ancestry}: no clothes tint row");
                CollectionAssert.DoesNotContain(sections, "Hair color", $"{ancestry}: not the stand-in rows");

                foreach (var body in GeneratedBodies.Book.ProfileFor(ancestry).BodyTypes)
                {
                    var name = $"{ancestry} {body.Id}";
                    draft.Appearance.Look.BodyType = body.Id;
                    view.Go(CreationStep.Appearance);
                    yield return null;

                    var recipe = GeneratedBodies.RecipeOf(draft.Appearance);
                    Assert.IsNotNull(recipe, name);
                    Assert.AreEqual(body.UmaRace, recipe.Race, name);
                    var model = screen.PreviewFigure.Model;
                    Assert.IsNotNull(model, $"{name}: the preview shows a generated body");
                    Assert.AreEqual(GeneratedBodies.WearKey(recipe), model.GetComponent<PartyFigure>().Wears, name);
                    Assert.IsNotEmpty(model.GetComponentsInChildren<SkinnedMeshRenderer>(true), name);
                    var animator = model.GetComponentInChildren<Animator>();
                    Assert.IsTrue(animator != null && animator.isHuman && animator.runtimeAnimatorController != null, $"{name}: humanoid, on the shared controller");
                    Assert.IsNull(model.GetComponent<FigureAnimator>(), "the preview only stands: no walk-and-fight driver");
                    Assert.IsFalse(screen.PreviewFigure.BodyRenderer.enabled, $"{name}: the capsule is put away");
                    Assert.IsNull(screen.PreviewFigure.transform.Find("Appearance"), $"{name}: no stand-in head or hair");
                    Assert.Greater(recipe.Wardrobe.Count, recipe.Underclothes.Count, $"{name}: dressed over the underclothes");
                }

                // Skin is the body's color, not a tint on the clothes: a new skin rebuilds the same body in place,
                // with the same clothes and pieces, and only the skin color changed.
                var skins = GeneratedBodies.Book.ProfileFor(ancestry).SkinTones;
                look = draft.Appearance.Look;
                var other = skins.Select(t => t.Color).FirstOrDefault(c => !string.Equals(c, look.Skin, System.StringComparison.OrdinalIgnoreCase));
                if (other != null)
                {
                    var before = GeneratedBodies.RecipeOf(draft.Appearance);
                    var shown = screen.PreviewFigure.Model;
                    look.Skin = other;
                    view.Go(CreationStep.Appearance);
                    yield return null;
                    var after = GeneratedBodies.RecipeOf(draft.Appearance);
                    Assert.AreEqual(other, after.Colors[Crpg.Game.Characters.Looks.LookRecipe.SkinColor], ancestry);
                    Assert.AreNotEqual(before.Colors[Crpg.Game.Characters.Looks.LookRecipe.SkinColor], after.Colors[Crpg.Game.Characters.Looks.LookRecipe.SkinColor], ancestry);
                    CollectionAssert.AreEqual(before.Wardrobe, after.Wardrobe, $"{ancestry}: the clothes are untouched");
                    Assert.AreSame(shown, screen.PreviewFigure.Model, $"{ancestry}: rebuilt in place, not respawned");
                    Assert.AreEqual(GeneratedBodies.WearKey(after), screen.PreviewFigure.Model.GetComponent<PartyFigure>().Wears, ancestry);
                }

                // The portrait from the appearance is taken of the generated body (nothing to render without a graphics device).
                var portrait = AppearancePortraits.Get(CreationCatalog.AppearancePortraits[0].Id, draft.Appearance, draft.Ancestry);
                if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                {
                    Assert.IsNotNull(portrait, ancestry);
                    Assert.AreEqual(PortraitStudio.ShotWidth, portrait.width);
                }
            }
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

        /// <summary>HH-13: with no generated bodies on this computer (UMA not set up), the stand-in figures still show.</summary>
        [UnityTest]
        public IEnumerator AHeroWithAStandInBody_OrABodyThisSceneLacks_KeepsTheCapsuleFigure()
        {
            var provider = GeneratedBodies.Provider;
            GeneratedBodies.Provider = null;
            GeneratedBodies.Reset();
            try
            {
                yield return StandInsShow();
            }
            finally
            {
                GeneratedBodies.Provider = provider;
                GeneratedBodies.Reset();
            }
        }

        private static IEnumerator StandInsShow()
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
