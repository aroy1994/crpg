using System.Linq;
using Crpg.Data;
using Crpg.Game.Text;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.WorldLife
{
    /// <summary>DD-1: the player sees in-world language names; the data IDs stay as built.</summary>
    public class LanguageNameTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        [TestCase("common", "Westerish")]
        [TestCase("dwarven", "Holdspeech")]
        [TestCase("elven", "Elvish")]
        [TestCase("halfling", "Homespeech")]
        [TestCase("sanctic", "Sanctic")]
        public void EachLanguageShowsItsInWorldName(string id, string name)
        {
            Assert.AreEqual(name, LanguageNames.Of(Registry, id));
        }

        [Test]
        public void EveryLanguageAnAncestryOrCreatureUsesHasAName()
        {
            var used = Registry.OfType<AncestryData>().SelectMany(a => a.Languages).Concat(Registry.OfType<CreatureData>().SelectMany(c => c.Languages)).Distinct();
            var named = Registry.OfType<SettingsData>().Where(s => s.Languages != null).SelectMany(s => s.Languages.Languages).Select(l => l.Id).ToList();
            CollectionAssert.IsSubsetOf(used.ToList(), named);
        }

        [Test]
        public void DataIdsAreUnchanged()
        {
            Assert.AreEqual(new[] { "common", "dwarven" }, Registry.Get<AncestryData>("ancestry.dwarf").Languages.ToArray());
        }

        [Test]
        public void ListJoinsNames()
        {
            Assert.AreEqual("Westerish, Homespeech", LanguageNames.List(Registry, new[] { "common", "halfling" }));
        }
    }
}
