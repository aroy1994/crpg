using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Game.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crpg.Tests.EditMode.Art
{
    /// <summary>V-2: the cast's portraits exist for everyone the spec names, are rendered, and match dialogue speakers.</summary>
    public class PortraitTests
    {
        private const string Folder = "Assets/_Project/Art/Portraits/Resources/Portraits";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        [TestCase("Wren")]
        [TestCase("Tobs")]
        [TestCase("Vance")]
        [TestCase("Lady Thorne")]
        [TestCase("Inquisitor Rook")]
        [TestCase("Brunna")]
        [TestCase("Father Tobin")]
        [TestCase("Captain Hale")]
        [TestCase("Osric Penn")]
        [TestCase("Sir Garrick")]
        [TestCase("Master Brack")]
        [TestCase("Sergeant Vettel")]
        [TestCase("Elsa Reed")]
        [TestCase("Bishop Anselm")]
        [TestCase("Factor Teague")]
        [TestCase("Captain Harrow")]
        public void EveryoneTheSpecNames_HasARenderedPortrait_UnderTheirDialogueName(string speaker)
        {
            var portrait = Registry.OfType<PortraitData>().SingleOrDefault(p => p.Speakers.Contains(speaker));
            Assert.IsNotNull(portrait, speaker);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{portrait.Id}.png");
            Assert.IsNotNull(texture, $"{portrait.Id}: run CRPG > Art > Render Portraits");
            Assert.AreEqual(384, texture.width);
            Assert.AreEqual(512, texture.height);
        }

        [Test]
        public void SpeakerNames_AreOnesTheDialogueUses()
        {
            var dialogue = Path.Combine(Application.dataPath, "_Project", "Dialogue");
            var used = Directory.EnumerateFiles(dialogue, "*.yarn", SearchOption.AllDirectories)
                .SelectMany(File.ReadAllLines)
                .Select(l => Regex.Match(l, @"^\s*([A-Z][A-Za-z' .]{1,30}):"))
                .Where(m => m.Success)
                .Select(m => m.Groups[1].Value)
                .ToHashSet();
            foreach (var portrait in Registry.OfType<PortraitData>())
            {
                Assert.IsTrue(portrait.Speakers.Any(used.Contains), $"{portrait.Id}: none of its speaker names speaks in the dialogue");
            }
        }

        [Test]
        public void Companions_NameTheirPortraits()
        {
            foreach (var (build, portrait) in new[] { ("build.wren-ashby", "portrait.wren-ashby"), ("build.tobs", "portrait.tobias-underhill"), ("build.vance", "portrait.aurelian-vance") })
            {
                Assert.AreEqual(portrait, Registry.Get<BuildData>(build).Portrait, build);
                Assert.IsTrue(Registry.Contains(portrait));
            }
        }

        [Test]
        public void AppearancePortraits_AreOptionsBesideThePlaceholders()
        {
            Assert.AreEqual(3, CreationCatalog.AppearancePortraits.Count);
            Assert.IsTrue(CreationCatalog.AppearancePortraits.All(o => CreationCatalog.IsAppearancePortrait(o.Id)));
            Assert.IsFalse(CreationCatalog.IsAppearancePortrait(CreationCatalog.Portraits[0].Id));
            Assert.AreEqual(8, CreationCatalog.Portraits.Count, "the 8 placeholders stay");
        }

        /// <summary>Owner, 2026-12-19 (QA 0.1.10): a new hero starts with a portrait rendered from their own look.</summary>
        [Test]
        public void ANewHero_StartsWithTheirOwnLook_AndThePaintedOnesStayChoices()
        {
            var draft = new CharacterDraft(Registry);
            Assert.AreEqual(CreationCatalog.DefaultPortrait, draft.Portrait);
            Assert.IsTrue(CreationCatalog.IsAppearancePortrait(draft.Portrait), "rendered from the appearance, not the Ember silhouette");
            Assert.AreEqual(CreationCatalog.AppearancePortraits[0].Id, draft.Portrait);
            Assert.AreEqual("portrait.placeholder-1", CreationCatalog.Portraits[0].Id, "Ember is still offered");
            Assert.IsEmpty(draft.Problems(CreationStep.Portrait), "the default counts as chosen");
        }

        /// <summary>A build that already names a portrait keeps it through a respec; one that names none keeps the face it showed.</summary>
        [Test]
        public void ABuildsPortrait_IsKept_WhenItIsLoadedIntoADraft()
        {
            var build = Registry.Get<BuildData>("build.quickstart-fighter").Clone();
            foreach (var chosen in new[] { CreationCatalog.Portraits[3].Id, CreationCatalog.AppearancePortraits[2].Id, CreationCatalog.CustomPortraitPrefix + "C:/pics/me.png" })
            {
                build.Portrait = chosen;
                Assert.AreEqual(chosen, CharacterDraft.FromBuild(build, Registry).Portrait, chosen);
            }

            build.Portrait = null;
            Assert.AreEqual(CreationCatalog.UnchosenPortrait, CharacterDraft.FromBuild(build, Registry).Portrait, "an older build without a portrait keeps the silhouette it was shown with");
        }
    }
}
