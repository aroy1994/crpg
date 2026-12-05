using System;
using System.Linq;
using Crpg.Rules.Checks;
using Crpg.Rules.Spells;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Rules
{
    /// <summary>Spell rank, heightening, basic save, incapacitation, focus and slot rules (Player Core / Player Core 2).</summary>
    public class SpellRulesTests
    {
        [TestCase(1, 1)]
        [TestCase(2, 1)]
        [TestCase(3, 2)]
        [TestCase(4, 2)]
        [TestCase(5, 3)]
        [TestCase(19, 10)]
        [TestCase(20, 10)]
        public void Cantrips_HeightenToHalfLevelRoundedUp(int level, int rank)
        {
            Assert.AreEqual(rank, SpellRanks.AutoHeightened(level));
        }

        [TestCase("+1", 1, 1, 0)]
        [TestCase("+1", 1, 3, 2)]
        [TestCase("+2", 1, 2, 0)]
        [TestCase("+2", 1, 3, 1)]
        [TestCase("+2", 1, 10, 4)]
        [TestCase("+1", 0, 10, 10)]
        public void RepeatingHeightenStep_AppliesOncePerInterval(string step, int baseRank, int castRank, int repeats)
        {
            Assert.AreEqual(repeats, Heightening.Repeats(HeightenStep.Parse(step), baseRank, castRank));
        }

        [Test]
        public void FixedHeightenEntries_UseTheHighestReached()
        {
            var steps = new[] { "3", "5", "7" }.Select(HeightenStep.Parse).ToList();

            Assert.IsNull(Heightening.FixedRankInForce(steps, 2));
            Assert.AreEqual(3, Heightening.FixedRankInForce(steps, 4));
            Assert.AreEqual(7, Heightening.FixedRankInForce(steps, 10));
        }

        [TestCase("+0")]
        [TestCase("11")]
        [TestCase("rank 3")]
        public void HeightenStep_RejectsBadData(string step)
        {
            Assert.Throws<FormatException>(() => HeightenStep.Parse(step));
        }

        [TestCase(DegreeOfSuccess.CriticalSuccess, 0)]
        [TestCase(DegreeOfSuccess.Success, 5)]
        [TestCase(DegreeOfSuccess.Failure, 11)]
        [TestCase(DegreeOfSuccess.CriticalFailure, 22)]
        public void BasicSave_ScalesDamageByDegree(DegreeOfSuccess degree, int expected)
        {
            Assert.AreEqual(expected, BasicSave.Damage(11, degree));
        }

        [Test]
        public void Incapacitation_HelpsCreaturesAboveTwiceTheRank()
        {
            Assert.AreEqual(DegreeOfSuccess.Failure, Incapacitation.AdjustSave(DegreeOfSuccess.Failure, 2, 1), "level 2 vs rank 1: no help");
            Assert.AreEqual(DegreeOfSuccess.Success, Incapacitation.AdjustSave(DegreeOfSuccess.Failure, 3, 1), "level 3 vs rank 1");
            Assert.AreEqual(DegreeOfSuccess.CriticalSuccess, Incapacitation.AdjustSave(DegreeOfSuccess.CriticalSuccess, 21, 10));
            Assert.AreEqual(DegreeOfSuccess.Success, Incapacitation.AdjustSave(DegreeOfSuccess.Success, 20, 10), "level 20 vs rank 10: no help");
            Assert.AreEqual(DegreeOfSuccess.Success, Incapacitation.AdjustCasterCheck(DegreeOfSuccess.CriticalSuccess, 5, 2));
        }

        [Test]
        public void FocusPool_SpendsRefocusesAndCapsAtThree()
        {
            var pool = new FocusPool(5);
            Assert.AreEqual(3, pool.Max);

            pool.Spend();
            pool.Spend();
            Assert.AreEqual(1, pool.Current);
            Assert.IsTrue(pool.Refocus());
            Assert.AreEqual(2, pool.Current);

            pool.Refill();
            Assert.IsFalse(pool.Refocus(), "nothing to restore at full");
            pool.Spend();
            pool.Spend();
            pool.Spend();
            Assert.IsFalse(pool.CanSpend);
            Assert.Throws<InvalidOperationException>(() => pool.Spend());
        }

        [Test]
        public void PreparedSlots_SpendAndHeightenToTheSlotRank()
        {
            var slots = new PreparedSlots(new[] { new PreparedSlot(1), new PreparedSlot(2), new PreparedSlot(2, "divine font", new[] { "spell.heal" }) });

            slots.Prepare(1, "spell.fear", 1);
            Assert.AreEqual(2, slots.Expend(1), "a rank 1 spell in a rank 2 slot is cast at rank 2");
            Assert.Throws<InvalidOperationException>(() => slots.Expend(1), "a spent slot can't be cast again");

            Assert.IsNotNull(slots.CannotPrepare(0, "spell.see-the-unseen", 2), "rank 2 spell in a rank 1 slot");
            Assert.IsNotNull(slots.CannotPrepare(2, "spell.fear", 1), "font holds only heal");
            Assert.IsNull(slots.CannotPrepare(2, "spell.heal", 1));

            slots.Refresh();
            Assert.IsTrue(slots.Slots[1].IsReady);
        }

        [Test]
        public void SpontaneousSlots_SpendPerRankAndRefresh()
        {
            var slots = new SpontaneousSlots(new[] { 4, 4, 3 });

            Assert.AreEqual(3, slots.HighestRank);
            slots.Spend(3);
            slots.Spend(3);
            slots.Spend(3);
            Assert.AreEqual(0, slots.Remaining(3));
            Assert.Throws<InvalidOperationException>(() => slots.Spend(3));
            Assert.AreEqual(4, slots.Remaining(1));

            slots.Refresh();
            Assert.AreEqual(3, slots.Remaining(3));
        }

        [Test]
        public void Repertoire_OnlySignatureSpellsHeightenFreely()
        {
            var repertoire = new Repertoire();
            repertoire.Learn("spell.fear", 1, 1);
            repertoire.Learn("spell.heal", 1, 1);
            repertoire.Learn("spell.daze", 0, 0);

            Assert.IsTrue(repertoire.CanCastAt("spell.fear", 1));
            Assert.IsFalse(repertoire.CanCastAt("spell.fear", 2), "learned only at rank 1");
            Assert.IsTrue(repertoire.CanCastAt("spell.daze", 5), "cantrips are always fine");

            repertoire.Signature.Add("spell.heal");
            Assert.IsTrue(repertoire.CanCastAt("spell.heal", 10));
            Assert.IsFalse(repertoire.CanCastAt("spell.heal", 0));
        }

        [Test]
        public void SignatureSpell_LearnedHigh_CanAlsoBeCastLower()
        {
            var repertoire = new Repertoire();
            repertoire.Learn("spell.fear", 1, 3);
            Assert.IsFalse(repertoire.CanCastAt("spell.fear", 1));

            repertoire.Signature.Add("spell.fear");
            Assert.IsTrue(repertoire.CanCastAt("spell.fear", 1));
        }

        [TestCase(1, true, 1)]
        [TestCase(10, true, 10)]
        [TestCase(3, false, 0)]
        public void SorcerousPotency_AddsRankForSlotSpells(int rank, bool fromSlot, int bonus)
        {
            Assert.AreEqual(bonus, SorcerousPotency.Bonus(rank, fromSlot));
        }
    }
}
