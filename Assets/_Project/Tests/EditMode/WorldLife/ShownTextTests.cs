using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Text;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.WorldLife
{
    /// <summary>
    /// QA H-2 (owner, 2026-12-19): writers' working markers ("GG-4 (draft): ..." and a closing "Draft.") never reach the
    /// screen. The inventory tooltip and the Standing screen show descriptions only through <see cref="ShownText"/>.
    /// </summary>
    public class ShownTextTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static void AssertUnmarked(string shown, string id)
        {
            if (shown == null)
            {
                return;
            }

            StringAssert.DoesNotContain("(draft)", shown.ToLowerInvariant(), id);
            Assert.IsFalse(ShownText.EndsWithMarker(shown), $"{id}: ends with the Draft. marker");
            Assert.AreEqual(shown.Trim(), shown, id);
        }

        [Test]
        public void EveryItemDescription_TheInventoryCanShow_IsFreeOfMarkers()
        {
            var items = Registry.OfType<ItemData>().ToList();
            Assert.IsNotEmpty(items);
            foreach (var item in items)
            {
                AssertUnmarked(ShownText.ItemDescription(item), item.Id);
            }
        }

        [Test]
        public void EveryDescription_TheStandingScreenCanShow_IsFreeOfMarkers()
        {
            var shown = new List<ContentItem>();
            shown.AddRange(Registry.OfType<CompanionData>());
            shown.AddRange(Registry.OfType<FactionData>());
            shown.AddRange(Registry.OfType<IndividualData>());
            Assert.IsNotEmpty(shown);
            foreach (var item in shown)
            {
                AssertUnmarked(ShownText.StandingDescription(item), item.Id);
            }
        }

        /// <summary>The tally sheet's text is the player's: only the tag comes off, and it starts with a capital.</summary>
        [Test]
        public void TheTallySheet_KeepsItsText_WithoutTheTag()
        {
            var item = Registry.Get<ItemData>("item.fletch-tally");
            var shown = ShownText.ItemDescription(item);
            StringAssert.StartsWith("A folded tally", shown);
            StringAssert.EndsWith(item.Description.Substring(item.Description.IndexOf("tally", System.StringComparison.Ordinal)), shown);
        }

        /// <summary>The FF-A notes on three townsfolk say who owns what (for the theft rules): writers' notes, never shown.</summary>
        [TestCase("individual.gerta-stone")]
        [TestCase("individual.hester-coombs")]
        [TestCase("individual.old-hamm")]
        public void AnOwnershipNote_IsNotShown_OnTheStandingScreen(string id)
        {
            var person = Registry.Get<IndividualData>(id);
            if (!ShownText.HasDraftTag(person.Description))
            {
                Assert.Pass($"{id} has an approved description now.");
            }

            Assert.IsNull(ShownText.StandingDescription(person));
        }

        [Test]
        public void AnApprovedDescription_IsShownAsWritten()
        {
            var person = Registry.OfType<IndividualData>().First(i => !ShownText.IsMarked(i.Description) && !string.IsNullOrEmpty(i.Description));
            Assert.AreEqual(person.Description.Trim(), ShownText.StandingDescription(person));
        }

        [TestCase("GG-4 (draft): a folded tally.", "A folded tally.")]
        [TestCase("FF-A (draft): The house is hers.", "The house is hers.")]
        [TestCase("(draft): plain.", "Plain.")]
        [TestCase("Spoken in the hills. Draft.", "Spoken in the hills.")]
        [TestCase("FF-2 (Draft): both. Draft.", "Both.")]
        [TestCase("A cold Overdraft.", "A cold Overdraft.")]
        [TestCase("He drafted a letter (draft): kept mid-text.", "He drafted a letter (draft): kept mid-text.")]
        [TestCase("Draft.", null)]
        [TestCase(null, null)]
        public void TheMarkers_ComeOff_OnlyWhereTheyAreMarkers(string text, string shown)
        {
            Assert.AreEqual(shown, ShownText.Of(text));
        }
    }
}
