using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Data
{
    /// <summary>U-2: reedfolk, dragonblood and duskwalker exist as data (NPCs may use them) but aren't player choices yet.</summary>
    public class WorldAncestryTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        [Test]
        public void Reedfolk_IsAPlayerChoice_FromHH2()
        {
            var reedfolk = Registry.Get<AncestryData>("ancestry.reedfolk");
            Assert.AreEqual(6, reedfolk.HitPoints);
            Assert.AreEqual("small", reedfolk.Size);
            Assert.AreEqual(25, reedfolk.Speed);
            CollectionAssert.AreEqual(new[] { "dexterity", "wisdom", "free" }, reedfolk.AttributeBoosts);
            CollectionAssert.AreEqual(new[] { "strength" }, reedfolk.AttributeFlaws);
            Assert.AreEqual("low-light", reedfolk.Vision);

            var draft = new CharacterDraft(Registry);
            // HH-2 (every-hero): reedfolk joins character creation.
            CollectionAssert.Contains(draft.AncestryOptions.Select(a => a.Id).ToList(), "ancestry.reedfolk");
            CollectionAssert.IsSubsetOf(new[] { "ancestry.human", "ancestry.dwarf", "ancestry.elf", "ancestry.halfling" }, draft.AncestryOptions.Select(a => a.Id).ToList());
        }

        [TestCase("heritage.dragonblood")]
        [TestCase("heritage.duskwalker")]
        [TestCase("heritage.changeling")]
        [TestCase("heritage.nephilim")]
        [TestCase("heritage.dhampir")]
        public void VersatileHeritages_AreOfferedToEveryAncestry(string id)
        {
            var heritage = Registry.Get<HeritageData>(id);
            Assert.IsNull(heritage.AncestryId, "versatile: any ancestry");
            Assert.IsTrue(heritage.IsPlayerSelectable, "HH-2: versatile heritages join creation");
            Assert.IsFalse(heritage.Legacy, "Remaster heritages, not legacy ones");
            foreach (var ancestry in new[] { "ancestry.human", "ancestry.dwarf", "ancestry.elf", "ancestry.halfling" })
            {
                var draft = new CharacterDraft(Registry);
                draft.SetAncestry(ancestry);
                CollectionAssert.Contains(draft.HeritageOptions.Select(h => h.Id).ToList(), id, ancestry);
            }

            Assert.IsTrue(Registry.Get<HeritageData>("heritage.half-orc").IsPlayerSelectable, "other heritages are unaffected");
        }

        [TestCase("ancestry.reedfolk")]
        [TestCase("heritage.dragonblood")]
        [TestCase("heritage.duskwalker")]
        public void NeverTiedToTheElderAge(string id)
        {
            var text = Registry.Get<ContentItem>(id).Description;
            foreach (var word in new[] { "Elder", "Vigil", "Prisoner", "tripkee" })
            {
                StringAssert.DoesNotContain(word, text, id);
            }
        }
    }
}
