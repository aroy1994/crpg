using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// FF-12: the rest as a camp scene: the kind of place, 24 camp conversations in data that unlock by story step,
    /// approval and the day's events, the watch, and the meal cooked at night and eaten on waking.
    /// </summary>
    public class CampSceneTests
    {
        private const string Wren = "companion.wren-ashby";
        private const string Tobs = "companion.tobias-underhill";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static string Yarn => File.ReadAllText("Assets/_Project/Dialogue/Camp/Camp.yarn").Replace("\r", string.Empty);

        private static PartyState WithWren()
        {
            var party = YarnRun.NewParty(("build.wren-ashby", 0));
            return party;
        }

        private static string Tonight(PartyState party) => Banter.Pick(party, BanterData.CampTrigger)?.Id;

        [TearDown]
        public void Done() => CampScene.End();

        [Test]
        public void ThreeKindsOfRestSpot()
        {
            var settings = CampScene.Settings(Registry);
            Assert.That(settings.Check(), Is.Empty);
            Assert.AreEqual("inn", settings.PlaceFor("area.lucky-strike").Kind);
            Assert.AreEqual("company", settings.PlaceFor("area.grey-company-camp").Kind);
            Assert.AreEqual("outdoors", settings.PlaceFor("area.dellwood").Kind);
            Assert.IsTrue(settings.PlaceFor("area.dellwood").LightsFire);
            StringAssert.Contains("title: Camp_Scene\n", Yarn);
            StringAssert.Contains("<<camp_sleep>>", Yarn);
            StringAssert.Contains("Just sleep. (Skip the evening.)", Yarn);
        }

        [Test]
        public void TwentyFourCampConversations_EachAShortSceneWithChoicesThatMoveApproval()
        {
            var talks = Registry.OfType<BanterData>().Where(b => b.Trigger == BanterData.CampTrigger).ToList();
            Assert.AreEqual(24, talks.Count);
            var yarn = Yarn;
            foreach (var talk in talks)
            {
                var node = Regex.Match(yarn, $"title: {talk.YarnNode}\n---([\\s\\S]*?)===");
                Assert.IsTrue(node.Success, talk.YarnNode);
                StringAssert.Contains("<<jump Camp_Sleep>>", node.Groups[1].Value, talk.YarnNode);
                Assert.That(Regex.Matches(node.Groups[1].Value, "^-> ", RegexOptions.Multiline).Count, Is.GreaterThanOrEqualTo(2), talk.YarnNode + " has a choice");
                StringAssert.Contains("<<standing companion.", node.Groups[1].Value, talk.YarnNode + " moves approval");
            }

            // Each companion has their own, and the pairs test each other.
            foreach (var id in new[] { Wren, Tobs, "companion.aurelian-vance" })
            {
                Assert.That(talks.Count(t => t.Companions.Count == 1 && t.Companions[0] == id), Is.GreaterThanOrEqualTo(5), id);
            }

            Assert.That(talks.Count(t => t.Companions.Count > 1), Is.GreaterThanOrEqualTo(4));
        }

        [Test]
        public void TheTalksUnlock_ByStoryStep_Approval_AndTheDay()
        {
            var party = WithWren();
            Assert.IsNull(Tonight(party), "Wren hasn't volunteered yet");
            party.Flags.Set("flag.m2-wren-volunteered", true);
            Assert.AreEqual("banter.camp-wren-first-night", Tonight(party), "the first night after the blast");

            party.Flags.Set("flag.fought-day", (int)party.Clock.Day);
            Assert.AreEqual("banter.camp-wren-after-fight", Tonight(party), "a fight today comes first");
            party.Clock.Advance(PartyClock.MinutesPerDay);
            Assert.AreEqual("banter.camp-wren-first-night", Tonight(party), "yesterday's fight is old news");

            party.Standing.Set(Wren, -20, "test");
            Assert.AreEqual("banter.camp-wren-strained", Tonight(party), "low approval");
            party.Standing.Set(Wren, 0, "test");

            Banter.Played(Registry.Get<BanterData>("banter.camp-wren-first-night"), party);
            Assert.AreNotEqual("banter.camp-wren-first-night", Tonight(party), "heard once");
            party.Flags.Set("flag.m7-started", true);
            Assert.AreEqual("banter.camp-wren-before-council", Tonight(party), "before the council");
        }

        [Test]
        public void TheWatch_TrustsACompanion_AndTheMealIsEatenOnWaking()
        {
            var party = WithWren();
            var night = CampScene.Begin(party, "area.dellwood");
            Assert.AreEqual("outdoors", night.Kind);
            var before = party.Standing.Get(Wren);
            StringAssert.Contains("first watch", CampScene.SetWatch(party, Wren));
            Assert.AreEqual(before + CampScene.Settings(Registry).WatchApproval, party.Standing.Get(Wren));

            var item = new InventoryItem(Registry.Get<ItemData>("item.game-rabbit"));
            Assert.IsTrue(party.MainCharacter.Inventory.Grid.TryAdd(item));
            night.Cook = true;
            Assert.AreEqual(1, CampScene.Woke(party), "breakfast for one from one rabbit");
            Assert.IsNull(CampScene.Current, "the night is over");
            Assert.AreEqual(1, party.Members.Count(m => Comfort.IsWellFed(party, m)), "well fed for the day ahead");

            CampScene.Begin(party, "area.lucky-strike");
            Assert.AreEqual("inn", CampScene.Current.Kind);
            Assert.AreEqual(0, CampScene.Woke(party), "no cooking chosen, nothing eaten");
        }
    }
}
