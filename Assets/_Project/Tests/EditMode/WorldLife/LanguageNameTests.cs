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

        /// <summary>QA H-2 (owner): the "Draft." marker on world notes is for the writers; no shown note carries it.</summary>
        [Test]
        public void NoShownLanguageNote_CarriesTheDraftMarker()
        {
            var ids = Registry.OfType<SettingsData>().Where(s => s.Languages != null).SelectMany(s => s.Languages.Languages).Select(l => l.Id).ToList();
            Assert.IsNotEmpty(ids);
            foreach (var id in ids)
            {
                var note = LanguageNames.NoteOf(Registry, id);
                if (note != null)
                {
                    StringAssert.DoesNotEndWith(LanguageNames.DraftMarker, note, id);
                    StringAssert.DoesNotContain(" Draft.", note, id);
                    Assert.AreEqual(note.Trim(), note, id);
                }
            }
        }

        [Test]
        public void TheDraftMarker_IsTakenOff_AndOnlyAsAWordOfItsOwn()
        {
            Assert.AreEqual("Spoken in the hills.", LanguageNames.Shown("Spoken in the hills. Draft."));
            Assert.AreEqual("Spoken in the hills.", LanguageNames.Shown("Spoken in the hills.  Draft.  "));
            Assert.AreEqual("A cold Overdraft.", LanguageNames.Shown("A cold Overdraft."));
            Assert.AreEqual("Spoken in the hills.", LanguageNames.Shown("Spoken in the hills."));
            Assert.IsNull(LanguageNames.Shown("Draft."));
            Assert.IsNull(LanguageNames.Shown(null));
        }

        /// <summary>QA H-2: a marked note (Gnomish at the time) loses only the marker on screen.</summary>
        [Test]
        public void AMarkedNote_KeepsItsWords()
        {
            var marked = Registry.OfType<SettingsData>().Where(s => s.Languages != null).SelectMany(s => s.Languages.Languages)
                .FirstOrDefault(l => LanguageNames.IsDraft(Registry, l.Id));
            if (marked == null)
            {
                Assert.Pass("No language note is marked as a draft any more.");
            }

            var shown = LanguageNames.NoteOf(Registry, marked.Id);
            StringAssert.StartsWith(shown, marked.Note, marked.Id);
            Assert.Greater(shown.Length, 0, marked.Id);
        }

        [Test]
        public void ListJoinsNames()
        {
            Assert.AreEqual("Westerish, Homespeech", LanguageNames.List(Registry, new[] { "common", "halfling" }));
        }
    }
}
