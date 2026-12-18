using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// FF-11: companions waiting at camp keep a day in the valley: a place every hour, a cold greeting and the far spot
    /// when approval is low, Tobs hiding while Rook is in town, brought back on the spot, and seeing what the party does.
    /// </summary>
    public class CompanionLivesTests
    {
        private const string Wren = "companion.wren-ashby";
        private const string Tobs = "companion.tobias-underhill";
        private const string Vance = "companion.aurelian-vance";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static CompanionLivesSettingsData Settings => CompanionLives.Settings(Registry);

        private static long At(int day, int hour) => (long)day * PartyClock.MinutesPerDay + hour * 60;

        /// <summary>The hero and all three companions, then the given ones sent to camp.</summary>
        private static PartyState Party(params string[] atCamp)
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.quickstart-fighter").Clone());
            foreach (var id in new[] { Wren, Tobs, Vance })
            {
                party.JoinParty(id);
            }

            foreach (var id in atCamp)
            {
                Assert.IsNull(party.WhyCantSwap(party.FindCompanion(id), null, true));
                party.Swap(party.FindCompanion(id), null, true);
            }

            return party;
        }

        [Test]
        public void EachCompanion_HasADayInTheValley_AndANodeToTalk()
        {
            Assert.That(Registry.OfType<SettingsData>().Where(s => s.CompanionLives != null).SelectMany(s => s.CheckFields()), Is.Empty);
            CollectionAssert.AreEquivalent(new[] { Wren, Tobs, Vance }, Settings.Companions.Select(c => c.Companion));
            var yarn = File.ReadAllText("Assets/_Project/Dialogue/Companions/World.yarn").Replace("\r", string.Empty);
            // Every spot is one the townsfolk's schedules use (so it's in the scene).
            var known = Registry.OfType<ScheduleData>().SelectMany(s => s.Slots.Concat(s.Days.SelectMany(d => d.Slots))).SelectMany(s => s.Spots).ToHashSet();
            foreach (var life in Settings.Companions)
            {
                StringAssert.Contains($"title: {life.Node}\n", yarn);
                var node = Regex.Match(yarn, $"title: {life.Node}\n---([\\s\\S]*?)===").Groups[1].Value;
                StringAssert.Contains($"<<join_from_world {life.Companion}>>", node);
                foreach (var spot in life.Slots.Concat(life.Hides.SelectMany(h => h.Slots)).SelectMany(s => s.Spots))
                {
                    Assert.That(known, Does.Contain(spot), life.Companion + ": " + spot);
                }
            }
        }

        [Test]
        public void OnlyThoseWaitingAtCamp_AreOutInTheValley()
        {
            var party = Party(Wren);
            CollectionAssert.AreEqual(new[] { Wren }, CompanionLives.InTheValley(party, Settings).Select(l => l.Companion));
            Assert.IsEmpty(CompanionLives.InTheValley(Party(), Settings));
        }

        [Test]
        public void TheSchedule_PutsThemSomewhereEveryHour_AndAsleepAtNight()
        {
            var party = Party(Wren, Tobs);
            var wren = Settings.For(Wren);
            var afternoon = CompanionLives.Now(party, wren, Settings, At(3, 14));
            Assert.That(new[] { "silverdell.graveyard", "silverdell.chapel-steps" }, Does.Contain(afternoon.Spot));
            Assert.IsFalse(CompanionLives.Now(party, wren, Settings, At(3, 23)).Shown, "asleep in her tent");
            Assert.AreEqual(afternoon.Spot, CompanionLives.Now(party, wren, Settings, At(3, 15)).Spot, "steady through the slot");
            var tobs = CompanionLives.Now(party, Settings.For(Tobs), Settings, At(3, 19));
            Assert.That(tobs.Where, Does.Contain("dice"));
            for (var hour = 0; hour < 24; hour++)
            {
                Assert.IsNotNull(CompanionLives.Now(party, Settings.For(Vance), Settings, At(1, hour)).Where);
            }
        }

        [Test]
        public void AnUneasyCompanion_KeepsAway_AndTobsHidesFromRook()
        {
            var party = Party(Wren, Tobs);
            var wren = Settings.For(Wren);
            double? Near(string spot) => spot == "silverdell.graveyard" ? 5 : 80;
            Assert.IsFalse(CompanionLives.Now(party, wren, Settings, At(3, 14), Near).KeepsAway);
            party.Standing.Set(Wren, -20, "test");
            var cold = CompanionLives.Now(party, wren, Settings, At(3, 14), Near);
            Assert.IsTrue(cold.KeepsAway);
            Assert.AreEqual("silverdell.chapel-steps", cold.Spot, "the spot furthest from the party");

            var tobs = Settings.For(Tobs);
            Assert.IsNull(CompanionLives.Now(party, tobs, Settings, At(3, 19)).Hiding);
            party.Flags.Set("flag.rook-arrived", true);
            var hiding = CompanionLives.Now(party, tobs, Settings, At(3, 19));
            Assert.IsNotNull(hiding.Hiding);
            Assert.That(new[] { "silverdell.mine-track", "silverdell.footbridge-north" }, Does.Contain(hiding.Spot));
            party.Flags.Set("flag.m7-rook-denounced", true);
            Assert.IsNull(CompanionLives.Now(party, tobs, Settings, At(3, 19)).Hiding, "back to the dice once Rook is done");
        }

        [Test]
        public void ACompanionMetInTheValley_ComesAlongOnTheSpot()
        {
            var party = Party(Wren);
            Assert.AreEqual(3, party.Members.Count);
            var line = party.BringIn(Wren);
            StringAssert.Contains("Wren", line);
            Assert.IsTrue(party.Members.Any(m => m.Build.CompanionId == Wren));
            Assert.IsEmpty(party.Camp);
            StringAssert.Contains("already", party.BringIn(Wren));
        }

        [Test]
        public void ACompanionNearby_SeesATheft_AndReactsThroughApproval()
        {
            var party = Party(Wren);
            var before = party.Standing.Get(Wren);
            Crpg.Game.Theft.TheftRules.Steal(party, "individual.brunna-ironvein", true, "Silverdell", Registry);
            Assert.AreEqual(before, party.Standing.Get(Wren), "too far off to see");
            party.Standing.WatchingCompanions = () => new[] { Wren };
            Crpg.Game.Theft.TheftRules.Steal(party, "individual.brunna-ironvein", true, "Silverdell", Registry);
            Assert.Less(party.Standing.Get(Wren), before, "Wren saw it from across the street");
        }
    }
}
