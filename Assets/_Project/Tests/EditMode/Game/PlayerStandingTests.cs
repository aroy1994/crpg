using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Story;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    public class PlayerStandingTests
    {
        private const string Grey = "faction.grey-company";
        private const string Banners = "faction.hollow-banners";
        private const string Blackwood = "faction.house-blackwood";
        private const string FreeLords = "faction.free-lords";
        private const string Wren = "companion.wren-ashby";
        private const string Tobs = "companion.tobias-underhill";
        private const string Vance = "companion.aurelian-vance";
        private const string Thorne = "individual.elinor-thorne";

        private static PlayerStanding NewStanding() => new PlayerStanding(TestContent.Loaded.Registry);

        [Test]
        public void Values_StartFromData_AndClampToTheirRange()
        {
            var standing = NewStanding();
            Assert.AreEqual(0, standing.Get(Grey));

            standing.Change(Grey, 150, "test");
            Assert.AreEqual(100, standing.Get(Grey));
            standing.Change(Wren, -300, "test");
            Assert.AreEqual(-100, standing.Get(Wren));
            standing.Change(StandingIds.Mark, -20, "test");
            Assert.AreEqual(0, standing.Get(StandingIds.Mark), "the Mark never goes below 0");
            standing.Set(StandingIds.Mark, 140, "test");
            Assert.AreEqual(100, standing.Get(StandingIds.Mark));
            standing.Set(StandingIds.GoodEvil, -140, "test");
            Assert.AreEqual(-100, standing.Get(StandingIds.GoodEvil));
        }

        [TestCase(-100, "Hated", "Hostile")]
        [TestCase(-60, "Hated", "Hostile")]
        [TestCase(-59, "Hostile", "Disillusioned")]
        [TestCase(-30, "Hostile", "Disillusioned")]
        [TestCase(-29, "Wary", "Uneasy")]
        [TestCase(-10, "Wary", "Uneasy")]
        [TestCase(-9, "Neutral", "Neutral")]
        [TestCase(0, "Neutral", "Neutral")]
        [TestCase(9, "Neutral", "Neutral")]
        [TestCase(10, "Friendly", "Friendly")]
        [TestCase(29, "Friendly", "Friendly")]
        [TestCase(30, "Trusted", "Loyal")]
        [TestCase(59, "Trusted", "Loyal")]
        [TestCase(60, "Revered", "Devoted")]
        [TestCase(100, "Revered", "Devoted")]
        public void Words_FollowTheBands(int score, string reputation, string approval)
        {
            var standing = NewStanding();
            standing.Set(Grey, score, "test");
            standing.Set(Thorne, score, "test");
            standing.Set(Wren, score, "test");

            Assert.AreEqual(reputation, standing.GetWord(Thorne));
            Assert.AreEqual(approval, standing.GetWord(Wren));
            Assert.AreEqual(reputation, standing.GetWord(Grey));
        }

        [TestCase(0, 0, "True Neutral")]
        [TestCase(29, 29, "True Neutral")]
        [TestCase(30, 0, "Neutral Good")]
        [TestCase(-29, -29, "True Neutral")]
        [TestCase(-30, 0, "Neutral Evil")]
        [TestCase(0, 30, "Lawful Neutral")]
        [TestCase(0, -30, "Chaotic Neutral")]
        [TestCase(30, 30, "Lawful Good")]
        [TestCase(-30, -30, "Chaotic Evil")]
        public void MoralityLabel_SwitchesAtThirty(int goodEvil, int lawChaos, string label)
        {
            var standing = NewStanding();
            standing.Set(StandingIds.GoodEvil, goodEvil, "test");
            standing.Set(StandingIds.LawChaos, lawChaos, "test");

            Assert.AreEqual(label, standing.GetMoralityLabel());
        }

        [TestCase(10, -5)]
        [TestCase(7, -3)]
        [TestCase(-7, 3)]
        [TestCase(1, 0)]
        [TestCase(-10, 5)]
        public void RivalFaction_MovesTheOtherWayByHalf_RoundedTowardZero(int change, int rivalChange)
        {
            var standing = NewStanding();
            standing.Change(Grey, change, "test");

            Assert.AreEqual(change, standing.Get(Grey));
            Assert.AreEqual(rivalChange, standing.Get(Banners));
        }

        [Test]
        public void RivalChange_DoesNotChain()
        {
            var standing = NewStanding();
            standing.Change(Blackwood, 20, "test");

            Assert.AreEqual(-10, standing.Get(FreeLords));
            Assert.AreEqual(20, standing.Get(Blackwood), "Blackwood isn't pushed back by its rival's change");
        }

        [Test]
        public void IndividualChange_LeavesTheirFactionAlone()
        {
            var standing = NewStanding();
            standing.Change(Thorne, 15, "test");

            Assert.AreEqual(0, standing.Get(FreeLords));
        }

        [TestCase(0, 0)]
        [TestCase(19, 0)]
        [TestCase(20, 1)]
        [TestCase(44, 1)]
        [TestCase(45, 2)]
        [TestCase(69, 2)]
        [TestCase(70, 3)]
        [TestCase(100, 3)]
        public void MarkStage_FollowsTheScore(int mark, int stage)
        {
            var standing = NewStanding();
            standing.Set(StandingIds.Mark, mark, "test");

            Assert.AreEqual(stage, standing.GetMarkStage());
            Assert.AreEqual(new[] { "mark-stage.faint", "mark-stage.spreading", "mark-stage.marked", "mark-stage.claimed" }[stage], standing.MarkStageId);
        }

        [Test]
        public void MarkAmounts_AreNamed()
        {
            var standing = NewStanding();
            standing.ChangeMark("gift", "test");
            standing.ChangeMark("mark.favor", "test");
            standing.ChangeMark("rite", "test");

            Assert.AreEqual(10 + 3 - 5, standing.Get(StandingIds.Mark));
            Assert.Throws<ArgumentException>(() => standing.ChangeMark("bargain", "test"));
        }

        [Test]
        public void WarningAndConfrontation_FireOncePerDrop_AndReArm()
        {
            var standing = NewStanding();
            var warnings = new List<string>();
            var confrontations = new List<string>();
            standing.CompanionWarning += warnings.Add;
            standing.CompanionConfrontation += confrontations.Add;

            standing.Set(Wren, -29, "test");
            Assert.IsEmpty(warnings);
            standing.Set(Wren, -30, "test");
            standing.Change(Wren, -5, "test");
            Assert.AreEqual(1, warnings.Count, "once per drop");
            standing.Set(Wren, -60, "test");
            standing.Change(Wren, -10, "test");
            Assert.AreEqual(1, confrontations.Count);
            Assert.AreEqual(1, warnings.Count);

            standing.Set(Wren, -29, "test");
            standing.Set(Wren, -30, "test");
            Assert.AreEqual(2, warnings.Count, "re-armed after climbing back above −30");
            standing.Set(Wren, -60, "test");
            Assert.AreEqual(2, confrontations.Count);
        }

        [Test]
        public void CompanionLeaves_OnlyWhenCalled()
        {
            var standing = NewStanding();
            var left = new List<string>();
            standing.CompanionLeft += left.Add;

            standing.Set(Wren, -100, "test");
            Assert.IsFalse(standing.HasLeft(Wren), "never leaves silently");
            standing.CompanionLeaves(Wren);
            Assert.IsTrue(standing.HasLeft(Wren));
            CollectionAssert.AreEqual(new[] { Wren }, left);
        }

        [Test]
        public void Drift_MovingTowardAndAway_ChangesApproval()
        {
            var standing = NewStanding();
            standing.PartyCompanions = () => new[] { Wren, Tobs, Vance };

            // Wren is lawful good, Tobs chaotic neutral, Vance lawful neutral.
            standing.Set(StandingIds.GoodEvil, 30, "test");
            Assert.AreEqual(5, standing.Get(Wren));
            Assert.AreEqual(0, standing.Get(Tobs), "neutral on Good/Evil: no reaction");
            Assert.AreEqual(0, standing.Get(Vance));

            standing.Set(StandingIds.LawChaos, -30, "test");
            Assert.AreEqual(0, standing.Get(Wren), "moved away from lawful");
            Assert.AreEqual(5, standing.Get(Tobs), "moved toward chaotic");
            Assert.AreEqual(-5, standing.Get(Vance));

            standing.Set(StandingIds.LawChaos, -50, "test");
            Assert.AreEqual(5, standing.Get(Tobs), "no label change, no reaction");

            standing.Set(StandingIds.LawChaos, 0, "test");
            Assert.AreEqual(0, standing.Get(Tobs), "Chaotic back to Neutral is away from Tobs");
            Assert.AreEqual(0, standing.Get(Vance), "and toward Vance");
        }

        [Test]
        public void Drift_IgnoresCompanionsOutsideTheParty()
        {
            var standing = NewStanding();
            standing.PartyCompanions = () => new[] { Tobs };
            standing.Set(StandingIds.GoodEvil, 30, "test");

            Assert.AreEqual(0, standing.Get(Wren));
        }

        [Test]
        public void UnknownIds_Throw()
        {
            var standing = NewStanding();
            Assert.Throws<ArgumentException>(() => standing.Get("faction.grey-compnay"));
            Assert.Throws<ArgumentException>(() => standing.Change("item.longsword", 5, "test"));
            Assert.Throws<ArgumentException>(() => standing.Meet("standing.nonsense"));
            Assert.Throws<ArgumentException>(() => standing.GetWord(StandingIds.GoodEvil));
        }

        [Test]
        public void Events_CarryVisibility_AndTheLogRecordsEverything()
        {
            var standing = NewStanding();
            var changes = new List<StandingChange>();
            standing.Changed += changes.Add;

            standing.Change(StandingIds.GoodEvil, 5, "spared the thief");
            standing.ChangeMark("favor", "took the whisper's help");
            standing.Change(Grey, 4, "paid the company");
            standing.Change(Thorne, -3, "refused her");
            standing.Change(Wren, 2, "kept a promise");

            CollectionAssert.AreEqual(new[] { false, false, true, true, true, true }, changes.Select(c => c.Visible));
            Assert.AreEqual(Banners, changes[3].Id, "the rival's change comes right after");
            Assert.AreEqual(6, standing.Log.Count);
            Assert.AreEqual("spared the thief", standing.Log[0].Reason);
            Assert.AreEqual(-2, standing.Log[3].Amount);
        }

        [Test]
        public void Met_TracksWhoThePlayerKnows()
        {
            var standing = NewStanding();
            Assert.IsFalse(standing.HasMet(Thorne));
            standing.Meet(Thorne);
            standing.Meet(Grey);

            Assert.IsTrue(standing.HasMet(Thorne));
            Assert.AreEqual(2, standing.Met.Count);
        }

        [Test]
        public void NoteNames_UseShortNames()
        {
            var standing = NewStanding();
            Assert.AreEqual("Wren", standing.NoteName(Wren));
            Assert.AreEqual("Tobs", standing.NoteName(Tobs));
            Assert.AreEqual("Lady Thorne", standing.NoteName(Thorne));
            Assert.AreEqual("The Grey Company", standing.NoteName(Grey));
        }
    }
}

namespace Crpg.Tests.EditMode.Game
{
    using Crpg.Data;
    using Crpg.Game.Party;
    using Crpg.Rules.Statistics;

    /// <summary>Standing working through the party: loyalty bonus and drift from party membership.</summary>
    public class PartyStandingTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static PartyState NewParty()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.hero").Clone());
            party.Add(Registry.Get<BuildData>("build.wren-ashby").Clone());
            party.Add(Registry.Get<BuildData>("build.tobs").Clone());
            return party;
        }

        [Test]
        public void LoyalCompanion_GetsAStatusBonusToInitiativeAndWill()
        {
            var party = NewParty();
            var wren = party.Members.First(m => m.Build.CompanionId == "companion.wren-ashby");
            var initiative = wren.Character.Initiative().Modifier;
            var will = wren.Character.GetStatistic(StandardStatistics.Will).Modifier;
            var reflex = wren.Character.GetStatistic(StandardStatistics.Reflex).Modifier;

            party.Standing.Set("companion.wren-ashby", 29, "test");
            Assert.AreEqual(initiative, wren.Character.Initiative().Modifier, "Friendly isn't enough");

            party.Standing.Set("companion.wren-ashby", 30, "test");
            Assert.AreEqual(initiative + 1, wren.Character.Initiative().Modifier);
            Assert.AreEqual(will + 1, wren.Character.GetStatistic(StandardStatistics.Will).Modifier);
            Assert.AreEqual(reflex, wren.Character.GetStatistic(StandardStatistics.Reflex).Modifier);
            var loyalty = wren.Character.GetStatistic(StandardStatistics.Will).Breakdown.Applied.Single(m => m.Source == PartyMember.LoyaltySource);
            Assert.AreEqual(Crpg.Rules.Modifiers.ModifierType.Status, loyalty.Type);

            var tobs = party.Members.First(m => m.Build.CompanionId == "companion.tobias-underhill");
            Assert.AreEqual(0, tobs.LoyaltyBonus, "only the loyal companion");
            Assert.AreEqual(0, party.MainCharacter.LoyaltyBonus);

            wren.Replace(wren.Build);
            Assert.AreEqual(will + 1, wren.Character.GetStatistic(StandardStatistics.Will).Modifier, "kept through a rebuild");

            party.Standing.Set("companion.wren-ashby", 10, "test");
            Assert.AreEqual(will, wren.Character.GetStatistic(StandardStatistics.Will).Modifier);
        }

        [Test]
        public void Drift_ReachesCompanionsInTheParty()
        {
            var party = NewParty();
            party.Standing.Set(Crpg.Game.Story.StandingIds.LawChaos, -40, "test");

            Assert.AreEqual(-5, party.Standing.Get("companion.wren-ashby"));
            Assert.AreEqual(5, party.Standing.Get("companion.tobias-underhill"));
            Assert.AreEqual(0, party.Standing.Get("companion.aurelian-vance"), "Vance isn't in this party");
        }
    }
}
