using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Lore;
using Crpg.Game.Party;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>GG-E: the Encyclopedia's pages, links, unlocks and search.</summary>
    public class EncyclopediaTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static PartyState Fresh() => new PartyState(Registry);

        /// <summary>A party with every flag any page or section waits for set, every person met, every book found and every creature faced.</summary>
        private static PartyState Everything()
        {
            var party = Fresh();
            foreach (var entry in Registry.OfType<EncyclopediaEntryData>())
            {
                if (!string.IsNullOrEmpty(entry.Unlock))
                {
                    party.Flags.Set(entry.Unlock, true);
                }

                foreach (var s in entry.Sections)
                {
                    party.Flags.Set(s.Flag, true);
                }
            }

            foreach (var p in Registry.OfType<PersonData>())
            {
                party.People.Meet(p.Id);
            }

            foreach (var b in Registry.OfType<BookData>())
            {
                party.Library.Read(b.Id);
            }

            foreach (var c in Registry.OfType<CreatureData>())
            {
                party.Lore.Faced(c.Id);
            }

            return party;
        }

        [Test]
        public void EveryDataItem_HasAPage()
        {
            var ids = new HashSet<string>(Encyclopedia.AllIds(Registry));
            IEnumerable<ContentItem> Kinds() => Registry.OfType<ConditionData>().Cast<ContentItem>()
                .Concat(Registry.OfType<ActionData>()).Concat(Registry.OfType<TraitData>())
                .Concat(Registry.OfType<SpellData>().Where(EngineSupport.IsBuilt)).Concat(Registry.OfType<FeatData>().Where(EngineSupport.IsBuilt))
                .Concat(Registry.OfType<ClassData>()).Concat(Registry.OfType<AncestryData>()).Concat(Registry.OfType<HeritageData>())
                .Concat(Registry.OfType<BackgroundData>()).Concat(Registry.OfType<ItemData>()).Concat(Registry.OfType<SaintData>())
                .Concat(Registry.OfType<FactionData>()).Concat(Registry.OfType<PersonData>()).Concat(Registry.OfType<BookData>());
            var missing = Kinds().Where(i => !string.IsNullOrWhiteSpace(i.Description) || i is PersonData || i is BookData).Where(i => !ids.Contains(Encyclopedia.PageIdFor(i.Id))).Select(i => i.Id).ToList();
            Assert.IsEmpty(missing, string.Join(", ", missing.Take(20)));
            Assert.Greater(Registry.OfType<EncyclopediaEntryData>().Count(e => e.Category == "Rules"), 25, "the hand-written core rules");
            Assert.GreaterOrEqual(Registry.OfType<EncyclopediaEntryData>().Count(e => e.Category != "Rules"), 30, "about 30 drafted world pages");
            foreach (var entry in Registry.OfType<EncyclopediaEntryData>())
            {
                foreach (var flag in new[] { entry.Unlock }.Concat(entry.Sections.Select(s => s.Flag)).Where(f => !string.IsNullOrEmpty(f)))
                {
                    Assert.AreEqual("bool", Registry.Get<FlagData>(flag).Type.ToString().ToLowerInvariant(), $"{entry.Id}: {flag} is a yes/no flag");
                }
            }
        }

        [Test]
        public void EveryLink_PointsToAnOpenPage()
        {
            foreach (var party in new[] { Fresh(), Everything() })
            {
                foreach (var page in Encyclopedia.Open(party))
                {
                    foreach (var id in Encyclopedia.LinksIn(Encyclopedia.Link(party, page.Text, page.Id)))
                    {
                        Assert.IsNotNull(Encyclopedia.Find(party, id), $"{page.Id} links to {id}");
                        Assert.AreNotEqual(page.Id, id, "no page links to itself");
                    }
                }
            }
        }

        [Test]
        public void NoLockedPage_CanBeReachedByLinkOrSearch()
        {
            var party = Fresh();
            Assert.IsNull(Encyclopedia.Find(party, "ency.the-mark"));
            Assert.IsFalse(Encyclopedia.Search(party, "the Mark").Any(p => p.Id == "ency.the-mark"));
            Assert.IsFalse(Encyclopedia.LinksIn(Encyclopedia.Link(party, "The Mark stirs. Wren remembers Lowmere.")).Any(), "locked pages give no link");
            foreach (var q in new[] { "Mark", "Lowmere", "Silverdell", "sleep", "Banners", "frightened" })
            {
                foreach (var hit in Encyclopedia.Search(party, q))
                {
                    Assert.IsNotNull(Encyclopedia.Find(party, hit.Id), hit.Id);
                }
            }

            party.Flags.Set("flag.m1-marked", true);
            Assert.IsNotNull(Encyclopedia.Find(party, "ency.the-mark"));
        }

        [Test]
        public void NoPage_NamesThePrisoner_OrSaysPathfinder_AndTheWorldPagesKeepTownsfolkWords()
        {
            var party = Everything();
            foreach (var page in Encyclopedia.Open(party))
            {
                StringAssert.DoesNotContain("Vaelthas", page.Text + page.Title, page.Id);
                StringAssert.DoesNotContain("Pathfinder", page.Text + page.Title, page.Id);
                StringAssert.DoesNotContain("Paizo", page.Text + page.Title, page.Id);
            }

            foreach (var entry in Registry.OfType<EncyclopediaEntryData>())
            {
                var all = entry.Name + entry.Text + string.Concat(entry.Sections.Select(s => s.Title + s.Text));
                StringAssert.DoesNotContain("Vigil", all, entry.Id);
                StringAssert.DoesNotContain("ward stone", all, entry.Id);
            }
        }

        [Test]
        public void Search_FindsByNameAndKeyword_SilverdellsPlacePeopleAndBooks()
        {
            var party = Fresh();
            party.People.Meet("person.osric-penn");
            party.Library.Read("book.founding-and-electors");
            var hits = Encyclopedia.Search(party, "Silverdell").ToList();
            Assert.AreEqual("ency.silverdell", hits[0].Id, "the place first");
            Assert.IsTrue(hits.Any(p => p.Category == "People"), "its people");
            Assert.IsTrue(hits.Any(p => p.Category == Encyclopedia.LibraryCategory), "its lore books");
            Assert.IsTrue(Encyclopedia.Search(party, "Will DC").Any(p => p.Id == "ency.will-save"), "by keyword");
        }

        [Test]
        public void Frightened_LinksToItsPage_WhichLinksOnToTheWillSave()
        {
            var party = Fresh();
            var log = Encyclopedia.Link(party, "Mags Vettel Demoralizes Wren: Wren is frightened 1.");
            CollectionAssert.Contains(Encyclopedia.LinksIn(log).ToList(), "ency.condition.frightened");
            var page = Encyclopedia.Find(party, "ency.condition.frightened");
            CollectionAssert.Contains(Encyclopedia.LinksIn(Encyclopedia.Link(party, page.Text, page.Id)).ToList(), "ency.will-save");
            StringAssert.StartsWith("Fear shakes your focus.", page.Short);
        }

        [Test]
        public void OnlyTheFirstMention_IsLinked()
        {
            var party = Fresh();
            var linked = Encyclopedia.Link(party, "frightened, then frightened again");
            Assert.AreEqual(1, Encyclopedia.LinksIn(linked).Count());
        }

        [Test]
        public void WorldPages_GrowWithTheStory()
        {
            var party = Fresh();
            var before = Encyclopedia.Find(party, "ency.ring-people").Text;
            party.Flags.Set("flag.m6-vigil-met", true);
            var after = Encyclopedia.Find(party, "ency.ring-people").Text;
            Assert.Greater(after.Length, before.Length);
            StringAssert.StartsWith(before, after);
        }

        [Test]
        public void AnOldSave_GetsTheRightUnlocks_AndNoFloodOfNewDots()
        {
            var party = Fresh();
            party.Flags.Set("flag.c1-started", true);
            party.Flags.Set("flag.s3-offered", true);
            party.Lore.Import(null); // a save from before GG-E
            Assert.IsNotNull(Encyclopedia.Find(party, "ency.lowmere-burning"));
            Assert.IsNotNull(Encyclopedia.Find(party, "ency.quiet-sleep"));
            Encyclopedia.Notice(party);
            Assert.AreEqual(0, party.Lore.UnreadCount, "everything open at the first look counts as read");
            party.Flags.Set("flag.m1-marked", true);
            Encyclopedia.Notice(party);
            Assert.IsTrue(party.Lore.IsUnread("ency.the-mark"));
            Assert.AreEqual("ency.the-mark", party.Lore.RecentlyFound[0]);
            var copy = new EncyclopediaLedger();
            copy.Import(party.Lore.Export());
            Assert.IsTrue(copy.IsUnread("ency.the-mark"));
        }

        [Test]
        public void Creatures_OpenWhenFaced_AndKeepWhatWasRecalled()
        {
            var party = Fresh();
            var rat = Registry.OfType<CreatureData>().First(c => !string.IsNullOrWhiteSpace(c.Description));
            Assert.IsNull(Encyclopedia.Find(party, Encyclopedia.PageIdFor(rat.Id)));
            party.Lore.Recalled(rat.Id, new[] { "It fears fire." });
            StringAssert.Contains("It fears fire.", Encyclopedia.Find(party, Encyclopedia.PageIdFor(rat.Id)).Text);
        }
    }
}
