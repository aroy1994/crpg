using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>DD-9: barks and pairs follow the party's deeds through flags; routines name visible jobs.</summary>
    public class TownsfolkTalkTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static PartyState Party()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.quickstart-fighter").Clone());
            return party;
        }

        private static string[] Lines(PartyState party, string area = null) =>
            BarkPicker.Current(Registry.OfType<BarkData>(), area, party).SelectMany(b => b.Lines).ToArray();

        [Test]
        public void ThereAreAboutEightyNewBarks_AndTenPairs()
        {
            var newSets = new[]
            {
                "bread", "weather", "grey-company", "silver", "mine-shut", "camp-watch", "rook", "the-dead", "miners-saved", "miners-lost",
                "dace", "proof-thorne", "proof-bank", "proof-church", "theft", "mark-covered", "denounced", "lucky-strike-late",
            };
            var lines = newSets.Sum(s => Registry.Get<BarkData>("bark.silverdell-" + s).Lines.Count);
            Assert.That(lines, Is.InRange(70, 95));
            Assert.That(Registry.OfType<BarkPairData>().Count(), Is.InRange(9, 12));
            foreach (var pair in Registry.OfType<BarkPairData>())
            {
                Assert.That(pair.Lines.Count, Is.InRange(4, 6), pair.Id);
            }
        }

        [Test]
        public void ASeenTheft_IsTalkedAbout()
        {
            var party = Party();
            var theft = Registry.Get<BarkData>("bark.silverdell-theft").Lines;
            Assert.IsFalse(Lines(party).Intersect(theft).Any(), "nobody talks of a theft before one is seen");
            Crpg.Game.Theft.TheftRules.Steal(party, "individual.brunna-ironvein", true, "Silverdell", Registry);
            Assert.IsTrue(party.Flags.GetBool(Crpg.Game.Theft.TheftRules.TheftSeenFlag));
            CollectionAssert.IsSubsetOf(theft, Lines(party));
        }

        [Test]
        public void SavedMiners_AndTheProof_AreTalkedAbout()
        {
            var party = Party();
            var saved = Registry.Get<BarkData>("bark.silverdell-miners-saved").Lines;
            var lost = Registry.Get<BarkData>("bark.silverdell-miners-lost").Lines;
            party.Flags.Set("flag.m3-miners-resolved", true);
            CollectionAssert.IsSubsetOf(saved, Lines(party));
            party.Flags.Set("flag.m3-miners-left", true);
            Assert.IsFalse(Lines(party).Intersect(saved).Any(), "left behind: no thanks in the street");
            CollectionAssert.IsSubsetOf(lost, Lines(party));

            var proof = Registry.Get<BarkData>("bark.silverdell-proof-thorne").Lines;
            Assert.IsFalse(Lines(party).Intersect(proof).Any());
            party.Flags.Set("flag.m7-done", true);
            party.Flags.Set("flag.m7-proof-thorne", true);
            CollectionAssert.IsSubsetOf(proof, Lines(party));
        }

        [Test]
        public void Pairs_FollowFlagsAndArea_AndPlayOncePerVisit()
        {
            var party = Party();
            var pairs = Registry.OfType<BarkPairData>().ToList();
            var theft = pairs.Single(p => p.Id == "barkpair.theft-stallholders");
            Assert.IsFalse(BarkPairPicker.Current(pairs, theft.AreaId, party).Contains(theft));
            party.Flags.Set(Crpg.Game.Theft.TheftRules.TheftSeenFlag, true);
            Assert.IsTrue(BarkPairPicker.Current(pairs, theft.AreaId, party).Contains(theft));

            var picker = new BarkPairPicker();
            var heard = Enumerable.Range(0, 20).Select(_ => picker.Next(pairs, theft.AreaId, party, n => 0)).TakeWhile(p => p != null).ToList();
            Assert.IsNotEmpty(heard);
            Assert.AreEqual(heard.Count, heard.Distinct().Count(), "no pair twice in one visit");
        }

        [Test]
        public void Routines_NameVisibleJobs()
        {
            Assert.AreEqual("hammer", Registry.Get<RoutineData>("routine.silverdell-smith-striker").Slots[0].Task);
            Assert.AreEqual("carry", Registry.Get<RoutineData>("routine.silverdell-baker").Slots[0].Task);
            Assert.AreEqual("sweep", Registry.Get<RoutineData>("routine.silverdell-lay-sister").Slots[0].Task);
            var vendor = Registry.Get<RoutineData>("routine.silverdell-market-vendor").Slots[0];
            Assert.AreEqual("call", vendor.Task);
            Assert.That(vendor.Calls.Count, Is.GreaterThanOrEqualTo(4));
            foreach (var routine in Registry.OfType<RoutineData>())
            {
                CollectionAssert.IsEmpty(routine.CheckFields(), routine.Id);
            }
        }
    }
}
