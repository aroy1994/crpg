using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters.Looks;
using Crpg.Uma;
using Crpg.Unity.Characters;
using Crpg.Unity.Content;
using NUnit.Framework;
using UMA;
using UMA.CharacterSystem;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Crpg.Tests.Uma
{
    /// <summary>
    /// HH-9, HH-13, HH-14 with UMA itself (edit mode, bodies generated at once): every pickable ancestry's two body
    /// types build a body with its underclothes, a humanoid skeleton and the shared controller; every outfit goes on
    /// every body type; two hundred random characters build without an error. Needs UMA imported
    /// (Tools/Setup/install-uma.ps1) and the library builder run once (Crpg.Editor.Uma.UmaLibraryBuilder).
    /// </summary>
    public class UmaBodyTests
    {
        private GameObject _root;

        private static LookBook Book => GeneratedBodies.Book;

        private static IEnumerable<AppearanceProfileData> Profiles =>
            ContentSource.Registry.OfType<AppearanceProfileData>()
                .Where(p => ContentSource.Registry.TryGet<AncestryData>(p.AncestryId, out var a) && GameRelease.IsSelectable(a.PlayerSelectableFrom))
                .OrderBy(p => p.Id, StringComparer.Ordinal);

        [SetUp]
        public void SetUp()
        {
            Assume.That(UMAAssetIndexer.Instance, Is.Not.Null, "UMA is not set up on this computer");
            Assume.That(UmaBodyProvider.IgnoreTagDefined(), "UMA's ignore tag isn't in the project's tags");
            UmaBodyProvider.Register();
            GeneratedBodies.Reset();
            _root = new GameObject("UMA Test Root");
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
            {
                Object.DestroyImmediate(_root);
            }
        }

        [Test]
        public void EveryPickableAncestry_AndBodyType_BuildsAClothedHumanoidBody()
        {
            var settings = CrpgUmaSettings.Load();
            foreach (var profile in Profiles)
            {
                foreach (var body in profile.BodyTypes)
                {
                    var name = $"{profile.Id} {body.Id}";
                    var recipe = LookRecipe.For(Book, LookGenerator.Default(Book, profile.AncestryId, 21, body.Id));
                    var figure = GeneratedBodies.Spawn(recipe, _root.transform, false);
                    Assert.IsNotNull(figure, name);
                    var avatar = figure.GetComponentInChildren<DynamicCharacterAvatar>();
                    Assert.IsTrue(UmaBodyProvider.WearsUnderclothes(avatar, recipe), name + ": teen rating");
                    Assert.IsNotEmpty(avatar.GetComponentsInChildren<SkinnedMeshRenderer>(), name);
                    var animator = figure.GetComponentInChildren<Animator>();
                    Assert.IsNotNull(animator, name);
                    Assert.IsTrue(animator.isHuman, name + ": humanoid, so the shared clips play");
                    if (settings != null)
                    {
                        Assert.AreEqual(settings.For(body.FemaleClips), animator.runtimeAnimatorController, name);
                    }

                    Assert.AreEqual(Vector3.one, figure.transform.localScale, name + ": the holder is unscaled");
                    Object.DestroyImmediate(figure);
                }
            }
        }

        [Test]
        public void EveryOutfit_GoesOnEveryBodyType()
        {
            var human = Book.ProfileFor("ancestry.human");
            foreach (var body in human.BodyTypes)
            {
                foreach (var category in new[] { "none", "light", "medium", "heavy" })
                {
                    var name = $"{body.Id} {category}";
                    var recipe = LookRecipe.For(Book, LookGenerator.Default(Book, human.AncestryId, 5, body.Id), category);
                    var figure = GeneratedBodies.Spawn(recipe, _root.transform, false);
                    Assert.IsNotNull(figure, name);
                    var worn = new HashSet<string>(figure.GetComponentInChildren<DynamicCharacterAvatar>().WardrobeRecipes.Values.Where(r => r != null).Select(r => r.name));
                    foreach (var piece in Book.OutfitFor(category, body.Id).RecipesFor(body.Id))
                    {
                        Assert.IsTrue(worn.Contains(piece), $"{name}: {piece}");
                    }

                    Object.DestroyImmediate(figure);
                }
            }
        }

        [Test]
        public void EveryWardrobeRecipeTheLooksName_IsInUmasLibrary()
        {
            var missing = ContentSource.Registry.OfType<LookData>().Where(l => !l.Generated && l.Recipes != null)
                .SelectMany(l => l.Recipes.SelectMany(p => p.Value.Select(r => (look: l.Id, recipe: r))))
                .Where(x => UMAAssetIndexer.Instance.GetRecipe(x.recipe, false) == null)
                .Select(x => $"{x.look}: {x.recipe}").ToList();
            CollectionAssert.IsEmpty(missing);
        }

        /// <summary>HH-14: two hundred random characters, rebuilt on one body, none logging an error.</summary>
        [Test]
        public void TwoHundredRandomCharacters_BuildWithoutErrors()
        {
            var random = new System.Random(2026);
            var profiles = Profiles.ToList();
            GameObject figure = null;
            for (var i = 0; i < 200; i++)
            {
                var profile = profiles[random.Next(profiles.Count)];
                var look = LookGenerator.Default(Book, profile.AncestryId, random.Next());
                LookGenerator.Randomise(Book, look, random, bodyTypeToo: true);
                var recipe = LookRecipe.For(Book, look, new[] { "none", "light", "medium", "heavy" }[random.Next(4)]);
                if (figure == null)
                {
                    figure = GeneratedBodies.Spawn(recipe, _root.transform, false);
                    Assert.IsNotNull(figure, $"#{i} {profile.Id}");
                }
                else
                {
                    Assert.IsTrue(GeneratedBodies.Apply(figure, recipe), $"#{i} {profile.Id} {look.BodyType}");
                }

                Assert.IsTrue(UmaBodyProvider.WearsUnderclothes(figure.GetComponentInChildren<DynamicCharacterAvatar>(), recipe), $"#{i}");
            }

            LogAssert.NoUnexpectedReceived();
        }
    }
}
