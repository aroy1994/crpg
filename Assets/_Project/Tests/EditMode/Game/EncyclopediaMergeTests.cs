using System.Linq;
using Crpg.Data;
using Crpg.Game.Lore;
using Crpg.Game.Party;
using Crpg.Game.Text;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>QB-13: merged Encyclopedia pages (aliasOf), and no writers' draft marker on any page.</summary>
    public class EncyclopediaMergeTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        [TestCase("ency.ashen-order", "ency.faction.order-of-the-pyre", "The Ashen Order")]
        [TestCase("ency.hollow-banners", "ency.faction.hollow-banners", "The Hollow Banners")]
        public void AMergedPage_IsOnePage_AndItsOldIdStillFindsIt(string alias, string real, string title)
        {
            var party = new PartyState(Registry);
            Assert.AreEqual(real, Registry.Get<EncyclopediaEntryData>(alias).AliasOf);
            Assert.AreEqual(real, Encyclopedia.Resolve(Registry, alias));
            Assert.AreEqual(real, Encyclopedia.Find(party, alias)?.Id, "the old ID opens the real page");
            Assert.AreEqual(real, Encyclopedia.PageAbout(party, alias));
            Assert.AreEqual(1, Encyclopedia.Open(party).Count(p => p.Title == title), "one page, not two");
            Assert.IsFalse(Encyclopedia.AllIds(Registry).Contains(alias), "the alias is not a page of its own");
            Assert.AreEqual("ency.calendar", Encyclopedia.Resolve(Registry, "ency.calendar"), "a real page resolves to itself");
        }

        [Test]
        public void TheAshenOrder_KeepsBothTexts_AndItsKeywordsLinkThere()
        {
            var party = new PartyState(Registry);
            var page = Encyclopedia.Find(party, "ency.faction.order-of-the-pyre");
            StringAssert.Contains(Registry.Get<FactionData>("faction.order-of-the-pyre").Description, page.Text);
            StringAssert.Contains("Stonehaven", page.Text);
            Assert.AreEqual("ency.faction.order-of-the-pyre", Encyclopedia.Lookup(party, "Ashen inquisitor"));
        }

        [Test]
        public void TheHollowBanners_AddTheirStory_UnderTheOldFlags()
        {
            var party = new PartyState(Registry);
            var before = Encyclopedia.Find(party, "ency.faction.hollow-banners").Text;
            StringAssert.DoesNotContain("deserters", before, "the merged text waits for its own unlock");
            party.Flags.Set("flag.m2-thorne-met", true);
            var met = Encyclopedia.Find(party, "ency.faction.hollow-banners").Text;
            StringAssert.StartsWith(before, met);
            StringAssert.Contains("deserters", met);
            StringAssert.DoesNotContain("Who paid them", met);
            party.Flags.Set("flag.m5-evidence-found", true);
            StringAssert.Contains("Who paid them", Encyclopedia.Find(party, "ency.faction.hollow-banners").Text);
        }

        [Test]
        public void NoOpenPage_ShowsAWritersDraftMarker()
        {
            var party = new PartyState(Registry);
            foreach (var page in Encyclopedia.Open(party))
            {
                StringAssert.DoesNotContain("(draft)", page.Text.ToLowerInvariant(), page.Id);
                Assert.IsFalse(ShownText.EndsWithMarker(page.Text), $"{page.Id}: ends with the Draft. marker");
            }

            StringAssert.StartsWith("A folded tally", Encyclopedia.Find(party, "ency.item.fletch-tally").Text, "the tag comes off, the text stays");
        }
    }
}
