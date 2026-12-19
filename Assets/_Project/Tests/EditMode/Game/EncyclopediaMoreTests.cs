using Crpg.Data;
using Crpg.Game.Lore;
using Crpg.Game.Party;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// Owner, 2026-12-18 (Batch 14 question 2): the More key (F1) opens the Encyclopedia page for whatever is under the
    /// pointer. These check the lookups behind it: a hover box's content ID, or a name pointed at in the world.
    /// </summary>
    public class EncyclopediaMoreTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        [Test]
        public void AContentId_FindsItsOpenPage()
        {
            var party = new PartyState(Registry);
            Assert.AreEqual("ency.condition.frightened", Encyclopedia.PageAbout(party, "condition.frightened"), "rules pages are open from the start");
            Assert.AreEqual("ency.item.longsword", Encyclopedia.PageAbout(party, "item.longsword"));
            Assert.AreEqual("ency.calendar", Encyclopedia.PageAbout(party, "ency.calendar"), "a page ID is taken as it is");
            Assert.IsNull(Encyclopedia.PageAbout(party, "item.no-such-thing"));
            Assert.IsNull(Encyclopedia.PageAbout(party, null));
            Assert.IsNull(Encyclopedia.PageAbout(null, "condition.frightened"));
        }

        [Test]
        public void ALockedPage_IsNotOffered()
        {
            var party = new PartyState(Registry);
            var creature = "creature.blackwood-knight";
            Assert.IsNull(Encyclopedia.PageAbout(party, creature), "not faced yet");
            party.Lore.Faced(creature);
            Assert.AreEqual("ency." + creature, Encyclopedia.PageAbout(party, creature));
        }

        [Test]
        public void APersonPointedAt_FindsTheirPage_OnceMet()
        {
            var party = new PartyState(Registry);
            Assert.IsNull(Encyclopedia.PageTitled(party, "Kit Varley"));
            party.People.Meet("person.kit-varley");
            Assert.AreEqual("ency.person.kit-varley", Encyclopedia.PageTitled(party, "Kit Varley"));
            Assert.AreEqual("ency.person.kit-varley", Encyclopedia.PageTitled(party, " kit varley "), "case and spaces don't matter");
            Assert.IsNull(Encyclopedia.PageTitled(party, "Frightened"), "a name in the world never opens a rule");
            Assert.IsNull(Encyclopedia.PageTitled(party, ""));
        }

        [Test]
        public void TheHint_NamesTheBoundKey()
        {
            Assert.AreEqual("More (F1)", Encyclopedia.MoreHint("F1"));
            Assert.AreEqual("More (K)", Encyclopedia.MoreHint("K"), "a rebound key shows as bound");
            Assert.AreEqual("More (F1)", Encyclopedia.MoreHint(null));
        }
    }
}
