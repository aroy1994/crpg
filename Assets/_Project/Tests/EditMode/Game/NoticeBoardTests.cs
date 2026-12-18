using System.Linq;
using Crpg.Data;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// FF-6: the Silverdell notice board follows the story and the party's deeds: a stage's papers go up at that
    /// stage and come down at the stage after next; the ending's notice matches the ending; deeds put up their own;
    /// newest on top, at most five.
    /// </summary>
    public class NoticeBoardTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private const string Board = "readable.notice-board";

        private static string[] Ids(Crpg.Game.Party.PartyState party) => NoticeBoard.Showing(party, Board).Select(n => n.Id).ToArray();

        [Test]
        public void EveryNotice_IsSound_AndPinnedToTheBoard()
        {
            var notices = Registry.OfType<NoticeData>().ToList();
            Assert.That(notices.Count, Is.EqualTo(21));
            Assert.That(notices.All(n => n.Board == Board && n.CheckFields().Count() == 0), Is.True);
        }

        [Test]
        public void TheBoard_FollowsTheStory()
        {
            var party = YarnRun.NewParty();
            Assert.That(Ids(party), Does.Contain("notice.dell.funeral").And.Contain("notice.dell.mine-closed"));
            Assert.That(Ids(party).Length, Is.InRange(2, NoticeBoard.MaxShown));

            party.Flags.Set("flag.rook-arrived", true);
            Assert.That(Ids(party).First(), Does.StartWith("notice.dell.").And.Not.EqualTo("notice.dell.funeral"), "newest on top");
            Assert.That(Ids(party), Does.Contain("notice.dell.lady-law"));

            party.Flags.Set("flag.m4-started", true);
            Assert.That(Ids(party), Has.None.EqualTo("notice.dell.funeral"), "stage A's papers are gone by C");
            Assert.That(Ids(party), Does.Contain("notice.dell.diggers-wanted"));
            Assert.That(Ids(party), Has.None.EqualTo("notice.dell.valuation"), "only after the debts are known");
            party.Flags.Set("flag.m2-lead-penn", true);
            Assert.That(Ids(party), Does.Contain("notice.dell.valuation"));

            party.Flags.Set("flag.night-before-started", true);
            party.Flags.Set("flag.m7-done", true);
            party.Flags.Set("flag.m7-proof-blackwood", true);
            Assert.That(Ids(party), Does.Contain("notice.dell.e-blackwood").And.Not.Contain("notice.dell.e-thorne"));
            Assert.That(NoticeBoard.Text(party, Registry.Get<ReadableData>(Board), null), Does.Contain("raven's beak"));
        }

        [Test]
        public void TheParty_PutsUpItsOwnNotices()
        {
            var party = YarnRun.NewParty();
            Assert.That(Ids(party), Has.None.EqualTo("notice.dell.thanks"));
            party.Flags.Set("flag.m1-miner-saved", true);
            Assert.That(Ids(party).Take(2), Is.EquivalentTo(new[] { "notice.dell.thanks", "notice.dell.dace" }), "deeds on top");
            party.Flags.Set("flag.favour-brack-weights-done", true);
            foreach (var id in new[] { "flag.favour-col-letter-done", "flag.favour-dewberry-trout-done", "flag.favour-sybil-pies-done", "flag.favour-durgan-apprentice-done" }) party.Flags.Set(id, true);
            Assert.That(Ids(party), Does.Contain("notice.dell.kind-errands"));
            Assert.That(Ids(party).Length, Is.LessThanOrEqualTo(NoticeBoard.MaxShown));
            party.Flags.Set("flag.lost-dog-found", true);
            Assert.That(Ids(party), Has.None.EqualTo("notice.dell.lost-dog"), "taken down once the dog's found");
        }

        [Test]
        public void TheStages_ReadTheirFlags()
        {
            var party = YarnRun.NewParty();
            Assert.That(StoryStage.Letter(party), Is.EqualTo("A"));
            party.Flags.Set("flag.rook-arrived", true);
            Assert.That(StoryStage.Letter(party), Is.EqualTo("B"));
            party.Flags.Set("flag.m4-started", true);
            Assert.That(StoryStage.Letter(party), Is.EqualTo("C"));
            party.Flags.Set("flag.night-before-started", true);
            Assert.That(StoryStage.Letter(party), Is.EqualTo("D"));
            party.Flags.Set("flag.m7-done", true);
            Assert.That(StoryStage.Letter(party), Is.EqualTo("E"));
        }
    }
}
