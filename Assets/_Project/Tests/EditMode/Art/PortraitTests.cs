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
    }
}
