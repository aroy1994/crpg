using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Story;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>T-7: which banter plays: everyone named in the party, the trigger, flags, approval, and once only.</summary>
    public class BanterTests
    {
        private const string Wren = "companion.wren-ashby";

        private static PartyState WithCompanions(params string[] builds)
        {
            var party = new PartyState(TestContent.Loaded.Registry);
            foreach (var build in builds)
            {
                party.Add(TestContent.Loaded.Registry.Get<BuildData>(build).Clone());
            }

            return party;
        }

        [Test]
        public void AreaBanter_NeedsBothCompanions_AndPlaysOnce()
        {
            var party = WithCompanions("build.wren-ashby");
            Assert.IsNull(Banter.Pick(party, BanterData.AreaTrigger, "area.mine-upper-workings"), "Tobs isn't here");

            party = WithCompanions("build.wren-ashby", "build.tobs");
            var banter = Banter.Pick(party, BanterData.AreaTrigger, "area.mine-upper-workings");
            Assert.AreEqual("banter.wren-tobs-upper", banter?.Id);
            Assert.IsNull(Banter.Pick(party, BanterData.AreaTrigger, "area.mine-breach"), "no Wren-and-Tobs banter in the Breach");

            Banter.Played(banter, party);
            Assert.IsNull(Banter.Pick(party, BanterData.AreaTrigger, "area.mine-upper-workings"), "once only");
        }

        [Test]
        public void FlagBanter_WaitsForItsFlags()
        {
            var party = WithCompanions("build.wren-ashby", "build.tobs");
            Assert.IsNull(Banter.Pick(party, BanterData.FlagTrigger));
            party.Flags.Set("flag.m5-tobs-forgiven", true);
            Assert.AreEqual("banter.wren-tobs-forgiven", Banter.Pick(party, BanterData.FlagTrigger)?.Id);
        }

        [Test]
        public void WrensQuest_NeedsLoyal()
        {
            var party = WithCompanions("build.wren-ashby");
            party.Flags.Set("flag.m5-evidence-found", true);
            party.Standing.Set(Wren, 20, "test");
            Assert.IsNull(Banter.Pick(party, BanterData.FlagTrigger), "Friendly isn't enough");
            party.Standing.Set(Wren, 30, "test");
            Assert.AreEqual("banter.c1-start", Banter.Pick(party, BanterData.FlagTrigger)?.Id);
        }

        [Test]
        public void BanterSeen_IsSaved()
        {
            var party = WithCompanions("build.wren-ashby", "build.tobs");
            party.Quests.BanterSeen.Add("banter.wren-tobs-upper");
            var copy = new PartyState(TestContent.Loaded.Registry);
            copy.Quests.Import(party.Quests.Export());
            Assert.IsTrue(copy.Quests.BanterSeen.Contains("banter.wren-tobs-upper"));
        }
    }
}
