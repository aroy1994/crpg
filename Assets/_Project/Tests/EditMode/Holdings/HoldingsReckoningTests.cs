using System;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Holdings;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Rules.Checks;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Holdings.HoldingsContent;

namespace Crpg.Tests.EditMode.Holdings
{
    /// <summary>HA-2: the holding's state and the Reckoning, rule by rule.</summary>
    public class HoldingsReckoningTests
    {
        private const string Wren = "companion.wren-ashby";
        private const string Tobs = "companion.tobias-underhill";

        /// <summary>Opens a Reckoning on the rig's day without banking any income (for tests that set the treasury by hand).</summary>
        private static Reckoning OpenWithoutIncome(HoldingRig rig, int seed = 1234)
        {
            rig.State.LastAccrualDay = rig.Day;
            return rig.Open(seed);
        }

        /// <summary>Rules everything safely, sets Strain by hand, and closes: the Strain bands judge exactly that number.</summary>
        private static ReckoningSummary CloseAtStrain(HoldingRig rig, int strain)
        {
            var reckoning = OpenWithoutIncome(rig);
            rig.DecideTheRest(reckoning, "safe");
            rig.State.Strain = strain;
            var summary = reckoning.Close();
            rig.Day += HoldingRig.Gap;
            return summary;
        }

        // ---- The 7-day gap; a Reckoning never starts on its own ----

        [Test]
        public void AReckoning_NeedsSevenDaysAfterTheLast_AndNeverStartsOnItsOwn()
        {
            var rig = new HoldingRig(Thorne, day: 0);
            Assert.IsTrue(rig.Service.CanHoldReckoning(0), "the first can be held at once");
            rig.Next();
            Assert.IsFalse(rig.Service.CanHoldReckoning(6));
            Assert.AreEqual(1, rig.Service.DaysUntilReckoning(6));
            Assert.IsTrue(rig.Service.CanHoldReckoning(7));
            Assert.Throws<InvalidOperationException>(() => rig.Service.OpenReckoning(6));

            rig.Service.Accrue(365);
            Assert.IsNull(rig.State.Open, "time passing banks income but never opens a Reckoning");
            Assert.AreEqual(1, rig.State.ReckoningsHeld);

            var open = rig.Service.OpenReckoning(7, () => 1);
            Assert.IsFalse(rig.Service.CanHoldReckoning(30), "not while one is open");
            Assert.Throws<InvalidOperationException>(() => rig.Service.OpenReckoning(30));
            rig.DecideTheRest(open, "safe");
            open.Close();
        }

        // ---- Banking ----

        [Test]
        public void IncomeIsBankedWhileAway_UpToFourReckoningsWorth()
        {
            var rig = new HoldingRig(Thorne, day: 0);
            var income = rig.Service.IncomePerReckoning();
            Assert.AreEqual(10 + (4 * 1), income.Crowns, "crowns base + 4 per Purse (Purse 1), nothing built yet");

            rig.Service.Accrue(6);
            Assert.AreEqual(0, rig.State.BankedReckonings, "less than a week earns nothing yet");
            rig.Service.Accrue(7);
            Assert.AreEqual(1, rig.State.BankedReckonings);
            Assert.AreEqual(income.Crowns, rig.State.BankedCrowns);

            rig.Service.Accrue(100);
            Assert.AreEqual(4, rig.State.BankedReckonings, "capped at four weeks' worth");
            Assert.AreEqual(4 * income.Crowns, rig.State.BankedCrowns);
            Assert.AreEqual(98, rig.State.LastAccrualDay, "the weeks past the cap are used up, not saved for later");

            var before = rig.State.Resources.Crowns;
            rig.Day = 100;
            var reckoning = rig.Open();
            Assert.AreEqual(4 * income.Crowns, rig.State.Open.Income);
            Assert.AreEqual(before + (4 * income.Crowns), rig.State.Resources.Crowns, "Thorne's service costs no coin");
            Assert.AreEqual(0, rig.State.BankedReckonings);
            Assert.AreEqual(0, rig.State.BankedCrowns);
            rig.DecideTheRest(reckoning, "safe");
            reckoning.Close();
        }

        // ---- Dues by tenure ----

        [Test]
        public void ThorneService_IsAFlagRequest_NeverCoin()
        {
            var rig = new HoldingRig(Thorne, day: 0);
            rig.State.Resources.Crowns = 40;
            var reckoning = OpenWithoutIncome(rig);
            Assert.AreEqual(40, rig.State.Resources.Crowns, "no coin taken");
            CollectionAssert.Contains(rig.Flags.Writes, ("flag.sample-thorne-service-asked", 1));
            rig.DecideTheRest(reckoning, "safe");
            reckoning.Close();
            rig.Day += 7;
            rig.Next(advance: false);
            Assert.AreEqual(2, rig.Flags.GetInt("flag.sample-thorne-service-asked"), "one request per Reckoning");
        }

        [Test]
        public void TheBishopsTithe_IsATenthOfTheIncome()
        {
            var rig = new HoldingRig(Bishop, day: 0);
            rig.Day = 70;
            var reckoning = rig.Open();
            var income = rig.State.Open.Income;
            Assert.Greater(income, 20);
            var tithe = reckoning.Log.Single(e => e.Kind == "dues" && e.Id == "tithe");
            Assert.AreEqual(-(int)Math.Floor(income * 0.1), tithe.Amount);
        }

        [Test]
        public void TheBanksNote_IsPaid_OrBringsALien_ThenTheClerk_NeverTheWholeHolding()
        {
            var rig = new HoldingRig(Bank, day: 0);
            rig.State.Resources.Crowns = 20;
            var reckoning = OpenWithoutIncome(rig);
            Assert.AreEqual(8, rig.State.Resources.Crowns, "the note (12) is paid");
            rig.DecideTheRest(reckoning, "safe");
            reckoning.Close();
            rig.Day += 7;

            rig.Service.AssignSeat("seat.steward", Tobs);
            rig.State.Resources.Crowns = 0;
            var strain = rig.State.Strain;
            reckoning = OpenWithoutIncome(rig);
            Assert.AreEqual(1, rig.State.MissedPayments);
            Assert.AreEqual(12, rig.State.Arrears);
            Assert.AreEqual(1, rig.State.Plots.Count(p => p.Lien), "a lien on one plot");
            Assert.IsNull(rig.State.ClerkSeat, "the clerk comes with the second missed payment");
            Assert.That(reckoning.Log.Any(e => e.Kind == "strain" && e.Note == "dues missed"));
            rig.DecideTheRest(reckoning, "safe");
            reckoning.Close();
            rig.Day += 7;

            rig.State.Resources.Crowns = 0;
            reckoning = OpenWithoutIncome(rig);
            Assert.AreEqual("seat.steward", rig.State.ClerkSeat);
            Assert.AreEqual("individual.sample-simeon-dray", rig.Service.SeatHolder("seat.steward"), "the clerk takes the Steward's seat");
            Assert.IsTrue(rig.Service.IsFree(Tobs), "Tobs is displaced");
            Assert.AreEqual(1, rig.State.Plots.Count(p => p.Lien), "still one plot: never the whole holding");
            Assert.Throws<InvalidOperationException>(() => rig.Service.AssignSeat("seat.steward", Tobs));
            rig.DecideTheRest(reckoning, "safe");
            reckoning.Close();
            rig.Day += 7;

            for (var i = 0; i < 5; i++)
            {
                rig.State.Resources.Crowns = 0;
                rig.State.Strain = 0;
                reckoning = OpenWithoutIncome(rig);
                rig.DecideTheRest(reckoning, "safe");
                reckoning.Close();
                rig.Day += 7;
            }

            Assert.Less(rig.State.Plots.Count(p => p.Lien), rig.Service.PlotCount, "the holding is never taken whole");
            Assert.AreEqual(rig.Catalog.Holding("holding.sample-lowmere").HallStructure, rig.Service.PlotAt(0).Structure, "the hall stays");

            rig.State.Resources.Crowns = rig.State.Arrears + 5;
            rig.Service.PayArrears();
            Assert.AreEqual(0, rig.State.Plots.Count(p => p.Lien));
            Assert.IsNull(rig.State.ClerkSeat);
            Assert.IsNull(rig.Service.SeatHolder("seat.steward"));
            Assert.DoesNotThrow(() => rig.Service.AssignSeat("seat.steward", Tobs));
        }

        [Test]
        public void TheRavensDue_IsPaidInSilver_OrRaisesStrain_WithoutALien()
        {
            var rig = new HoldingRig(Blackwood, day: 0);
            rig.State.Resources.Crowns = 15;
            var reckoning = OpenWithoutIncome(rig);
            Assert.AreEqual(15 - rig.Catalog.Tenure(Blackwood).Dues.Amount, rig.State.Resources.Crowns, "the due is paid in silver");
            rig.DecideTheRest(reckoning, "safe");
            reckoning.Close();
            rig.Day += 7;

            rig.State.Resources.Crowns = 2;
            reckoning = OpenWithoutIncome(rig);
            Assert.That(reckoning.Log.Any(e => e.Kind == "dues" && e.Note == "missed"));
            Assert.That(reckoning.Log.Any(e => e.Kind == "strain" && e.Note == "dues missed"));
            Assert.AreEqual(0, rig.State.Plots.Count(p => p.Lien));
            Assert.AreEqual(0, rig.State.Arrears);
        }

        // ---- Strain bands ----

        [Test]
        public void Settled_DoesNothing()
        {
            var rig = new HoldingRig(Bishop);
            var summary = CloseAtStrain(rig, 2);
            Assert.AreEqual("settled", summary.Band);
            Assert.IsFalse(summary.Entries.Any(e => e.Kind == "warning" || e.Kind == "closed" || e.Kind == "crisis"));
        }

        [Test]
        public void Grumbling_GivesMinusOneToHoldingChecks_AndAnAdvisorWarning()
        {
            var rig = new HoldingRig(Bishop);
            var reckoning = OpenWithoutIncome(rig);
            rig.State.Strain = 5;
            Assert.AreEqual(-1, rig.Service.CheckModifiers("seat.magistrate").Single(m => m.Source == "strain").Value);
            rig.State.Strain = 3;
            Assert.IsFalse(rig.Service.CheckModifiers("seat.magistrate").Any(m => m.Source == "strain"));
            rig.DecideTheRest(reckoning, "safe");
            rig.State.Strain = 5;
            var summary = reckoning.Close();
            Assert.AreEqual("grumbling", summary.Band);
            Assert.That(summary.Entries.Any(e => e.Kind == "warning"));
        }

        [Test]
        public void Troubled_ClosesOneStructure_UntilStrainDrops_AndCallsAConfrontation()
        {
            var rig = new HoldingRig(Bishop);
            CollectionAssert.Contains(rig.Service.ActiveEffectTags().ToList(), "chapel-blessing");
            var summary = CloseAtStrain(rig, 8);
            Assert.AreEqual("troubled", summary.Band);
            CollectionAssert.AreEqual(new[] { 1 }, rig.State.ClosedPlots, "the chapel closes");
            CollectionAssert.DoesNotContain(rig.Service.ActiveEffectTags().ToList(), "chapel-blessing");
            Assert.IsTrue(rig.Flags.GetBool("flag.holding-confrontation"));

            CloseAtStrain(rig, 7);
            Assert.AreEqual(1, rig.State.ClosedPlots.Count, "still one, while Troubled");
            CloseAtStrain(rig, 6);
            Assert.IsEmpty(rig.State.ClosedPlots, "it opens again once Strain drops");
        }

        [Test]
        public void Crisis_SetsTheCrisisFlag_ThenStrainResetsToFive()
        {
            var rig = new HoldingRig(Thorne);
            var summary = CloseAtStrain(rig, 10);
            Assert.AreEqual(CrisisOutcome.Fired, summary.Crisis);
            Assert.IsTrue(rig.Flags.GetBool("flag.holding-crisis"));
            Assert.AreEqual(5, rig.State.Strain);
            Assert.AreEqual(1, rig.State.CrisesFired);
            Assert.IsFalse(rig.State.Wardship, "one crisis isn't a wardship");
        }

        [Test]
        public void RulingByFear_WallAtLeastStrain_HoldsOffTheCrisis_WithoutCuringAnything()
        {
            var rig = new HoldingRig(Thorne);
            rig.State.Tier = HoldingTier.Barony;
            rig.State.Stats.Wall = 10;
            var summary = CloseAtStrain(rig, 10);
            Assert.AreEqual(CrisisOutcome.HeldByWall, summary.Crisis);
            Assert.AreEqual(10, rig.State.Strain, "Strain stays where it is");
            Assert.IsFalse(rig.Flags.Writes.Any(w => w.id == "flag.holding-crisis"));

            rig.State.Stats.Wall = 9;
            summary = CloseAtStrain(rig, 10);
            Assert.AreEqual(CrisisOutcome.Fired, summary.Crisis, "the Wall drops below Strain: the crisis comes");
        }

        [Test]
        public void RulingByFear_CantHoldACrisisInTheManor_WhereWallCapsAtFive()
        {
            var rig = new HoldingRig(Thorne);
            rig.Service.ChangeStat(HoldingStat.Wall, 10, "test");
            Assert.AreEqual(5, rig.State.Stats.Wall);
            Assert.AreEqual(CrisisOutcome.Fired, CloseAtStrain(rig, 10).Crisis);
        }

        [Test]
        public void StewardMode_NeverReachesACrisis_AndLeavesStoryMattersToTheLord()
        {
            var rig = new HoldingRig(Blackwood);
            rig.Service.SetStewardMode(true);
            var neededTheLord = 0;
            for (var i = 0; i < 30; i++)
            {
                var summary = rig.Next(reckoning =>
                {
                    rig.Service.ChangeStrain(6, "a hard week");
                    neededTheLord += reckoning.NeedsTheLord.Count;
                    Assert.IsTrue(reckoning.Undecided.All(m => rig.Catalog.Matter(m).Story), "the steward rules the everyday matters");
                    rig.DecideTheRest(reckoning, "harsh");
                });
                Assert.AreNotEqual(CrisisOutcome.Fired, summary.Crisis);
                Assert.LessOrEqual(rig.State.Strain, 9);
            }

            Assert.AreEqual(0, rig.State.CrisesFired);
            Assert.IsFalse(rig.Flags.Writes.Any(w => w.id == "flag.holding-crisis"));
            Assert.Greater(neededTheLord, 0, "the Raven's levy still came to the lord");
            Assert.That(rig.State.Open == null);
        }

        // ---- Wardship ----

        [Test]
        public void ASecondCrisis_BeforeTheFirstIsResolved_BringsAWardship_AndARecoveryFlagEndsIt()
        {
            var rig = new HoldingRig(Bishop);
            var normalIncome = rig.Service.IncomePerReckoning();
            rig.Flags.Set("flag.holding-crisis", true);
            var summary = CloseAtStrain(rig, 10);
            Assert.AreEqual(CrisisOutcome.Wardship, summary.Crisis);
            Assert.IsTrue(rig.State.Wardship);
            CollectionAssert.Contains(rig.Flags.Writes, ("flag.holding-wardship-recovered", 0));

            Assert.AreEqual((int)Math.Floor(normalIncome.Crowns * 0.5), rig.Service.IncomePerReckoning().Crowns, "income drops");
            rig.State.ClosedPlots.Clear();
            CollectionAssert.AreEquivalent(new[] { "hall-rest", "hall-stash" }, rig.Service.ActiveEffectTags().ToList(), "perks drop; the hall, rest and stash stay");
            Assert.AreEqual(3, rig.State.Plots.Count, "nothing is taken away for good");

            rig.Next(advance: false);
            Assert.IsTrue(rig.State.Wardship, "no recovery yet");
            rig.Flags.Set("flag.holding-wardship-recovered", true);
            rig.Day += 7;
            var reckoning = rig.Open();
            Assert.IsFalse(rig.State.Wardship, "the recovery flag ends it at the next Ledger");
            Assert.That(reckoning.Log.Any(e => e.Kind == "wardship" && e.Amount == -1));
        }

        // ---- Tier 2 ----

        [Test]
        public void TheManorCapsAtFive_AndTheBaronyNeedsEveryCondition()
        {
            var rig = new HoldingRig(Thorne);
            rig.Service.ChangeStat(HoldingStat.Purse, 20, "test");
            Assert.AreEqual(5, rig.State.Stats.Purse, "the Manor caps at 5");

            rig.State.Stats = new HoldingStatsData { Hearth = 4, Purse = 4, Wall = 4, Word = 4 };
            Assert.IsFalse(rig.Service.CanRiseToBarony, "stats alone aren't enough");
            rig.Flags.Set("flag.barony-story-step", true);
            Assert.IsFalse(rig.Service.CanRiseToBarony, "the recognition is missing");
            rig.Flags.Set("flag.barony-recognised", true);
            rig.State.Stats.Word = 3;
            Assert.IsFalse(rig.Service.CanRiseToBarony, "every stat at 4");
            Assert.Throws<InvalidOperationException>(() => rig.Service.RiseToBarony());
            Assert.Throws<InvalidOperationException>(() => rig.Service.AssignSeat("seat.envoy", Wren), "Barony seats wait for the Barony");
            Assert.Throws<InvalidOperationException>(() => rig.Service.AddSite("site.sample-fellwatch", SiteTerms.Taken));

            rig.State.Stats.Word = 4;
            rig.Service.PlotAt(0).Level = 2; // the hall's first upgrade, so the thin case is over
            Assert.IsTrue(rig.Service.CanRiseToBarony);
            rig.Service.RiseToBarony();
            Assert.AreEqual(HoldingTier.Barony, rig.State.Tier);
            rig.Service.ChangeStat(HoldingStat.Purse, 20, "test");
            Assert.AreEqual(10, rig.State.Stats.Purse, "the Barony caps at 10");
            Assert.DoesNotThrow(() => rig.Service.AssignSeat("seat.envoy", Wren));
            rig.Service.AddSite("site.sample-fellwatch", SiteTerms.Taken);
            Assert.Throws<InvalidOperationException>(() => rig.Service.AddSite("site.sample-burnt-mill", SiteTerms.Sworn), "not on terms the site allows");
            Assert.AreEqual(18 + 3, rig.Service.PlotCount, "the Barony's plots plus the site's");
        }

        // ---- Holding checks: approval, empty seats, DC ----

        [TestCase("Devoted", 2)]
        [TestCase("Loyal", 1)]
        [TestCase("Friendly", 0)]
        [TestCase("Neutral", 0)]
        [TestCase("Uneasy", -1)]
        public void TheAdvisorsApproval_ModifiesHoldingChecks(string word, int modifier)
        {
            var rig = new HoldingRig(Thorne);
            rig.Service.AssignSeat("seat.magistrate", Wren);
            rig.Skills.People[Wren] = 5;
            rig.Standing.Words[Wren] = word;
            var modifiers = rig.Service.CheckModifiers("seat.magistrate");
            Assert.AreEqual(5, modifiers.Single(m => m.Source == Wren).Value, "her own best skill for the seat");
            Assert.AreEqual(modifier, modifiers.Where(m => m.Source == "approval").Sum(m => m.Value));
            Assert.AreEqual(0, modifiers.Where(m => m.Source == "word").Sum(m => m.Value), "Word 2 ÷ 3 rounds down to 0");
            rig.State.Stats.Word = 3;
            Assert.AreEqual(1, rig.Service.CheckModifiers("seat.magistrate").Single(m => m.Source == "word").Value, "Word 3 ÷ 3");
        }

        [Test]
        public void ADisillusionedAdvisor_WarnsOnce_ThenGivesUpTheSeat()
        {
            var rig = new HoldingRig(Thorne);
            rig.Service.AssignSeat("seat.captain", Wren);
            rig.Standing.Words[Wren] = "Disillusioned";
            var first = rig.Next();
            Assert.That(first.Entries.Any(e => e.Kind == "warning" && e.Id == Wren));
            Assert.AreEqual(Wren, rig.Service.SeatHolder("seat.captain"), "still seated after the warning");

            rig.Standing.Words[Wren] = "Friendly";
            rig.Next();
            CollectionAssert.DoesNotContain(rig.State.SeatWarnings, Wren, "the warning lifts when approval recovers");

            rig.Standing.Words[Wren] = "Hostile";
            rig.Next();
            rig.Next();
            Assert.IsNull(rig.Service.SeatHolder("seat.captain"), "she gives up the seat after one warning");
        }

        [Test]
        public void AnEmptySeat_UsesThePlayersOwnSkill_AtMinusTwo()
        {
            var rig = new HoldingRig(Thorne);
            rig.Skills.Player = 7;
            var modifiers = rig.Service.CheckModifiers("seat.steward");
            Assert.AreEqual(7, modifiers.Single(m => m.Source == "the lord's own skill").Value);
            Assert.AreEqual(-2, modifiers.Single(m => m.Source == "empty seat").Value);
            Assert.IsFalse(modifiers.Any(m => m.Source == "approval"));
        }

        [TestCase(1)]
        [TestCase(20)]
        public void HoldingChecks_UseTheLevelBasedDc_AndTheFourDegrees(int level)
        {
            var rig = new HoldingRig(Thorne) { PartyLevel = level };
            rig.Service.AssignSeat("seat.captain", Wren);
            rig.Skills.People[Wren] = 4;
            var reckoning = OpenWithoutIncome(rig);
            var check = rig.Service.HoldingCheck("seat.captain", "hard", 1, "test");
            Assert.AreEqual(LevelBasedDc.ForLevel(level) + 2 + 1, check.Dc, "level DC + the hard step + 1 extra");
            Assert.AreEqual(4, check.TotalModifier, "skill 4, Wall 1 ÷ 3 = 0, Neutral approval 0, Settled");
            Assert.AreEqual(DegreeOfSuccessRules.Determine(check.Total, check.Dc, check.NaturalRoll), check.Degree, "the existing nat 20 / nat 1 rule");

            // A natural 20 and a natural 1 shift the degree one step, as everywhere else.
            var keyFor20 = Enumerable.Range(0, 400).Select(i => "k" + i).First(k => new SeededDice(1234, k).Roll(20) == 20);
            var twenty = rig.Service.HoldingCheck("seat.captain", "veryHard", 30, keyFor20);
            Assert.AreEqual(20, twenty.NaturalRoll);
            Assert.AreEqual(DegreeOfSuccessRules.Improve(twenty.DegreeBeforeDieAdjustment), twenty.Degree);
            rig.DecideTheRest(reckoning, "safe");
            reckoning.Close();
        }

        // ---- No reload luck (H12) ----

        private static string Play(HoldingRig rig, bool reverse)
        {
            for (var i = 0; i < 6; i++)
            {
                rig.Next(reckoning =>
                {
                    var order = reverse ? reckoning.Heard.Reverse().ToList() : reckoning.Heard.ToList();
                    foreach (var id in order)
                    {
                        var matter = rig.Catalog.Matter(id);
                        reckoning.Rule(id, (matter.Rulings.FirstOrDefault(r => r.Rolls) ?? matter.Rulings[0]).Id);
                    }
                }, seed: 9000 + i);
            }

            return SaveFormat.ToJson(rig.State).ToString();
        }

        [Test]
        public void TheSameSeedAndChoices_GiveTheSameReckonings()
        {
            var a = Play(new HoldingRig(Thorne), reverse: false);
            var b = Play(new HoldingRig(Thorne), reverse: false);
            Assert.AreEqual(a, b);

            // Each check draws its die from the seed and its own key, so other draws never shift it.
            var dice = new SeededDice(5, "matter:x");
            var first = dice.Roll(20);
            new SeededDice(5, "matter:y").Roll(20);
            Assert.AreEqual(first, new SeededDice(5, "matter:x").Roll(20));
            Assert.AreNotEqual(a, Play(new HoldingRig(Thorne), reverse: true), "different choices, a different story");
        }

        [Test]
        public void ReloadingMidReckoning_RollsTheSame()
        {
            var straight = new HoldingRig(Thorne);
            straight.Next();
            straight.Day += 7;
            var reckoning = straight.Open(seed: 77);
            var matter = reckoning.Heard.First(m => straight.Catalog.Matter(m).Rulings.Any(r => r.Rolls));
            var ruling = straight.Catalog.Matter(matter).Rulings.First(r => r.Rolls).Id;
            var expected = reckoning.Rule(matter, ruling).Check;

            var reloaded = new HoldingRig(Thorne);
            reloaded.Next();
            reloaded.Day += 7;
            reloaded.Open(seed: 77);
            var saved = SaveFormat.ToJson(reloaded.State);
            var state = SaveFormat.From<HoldingState>(saved);
            Assert.AreEqual(77, state.Open.Seed, "the seed is in the save");
            reloaded.Reload(state);
            Assert.Throws<InvalidOperationException>(() => reloaded.Service.OpenReckoning(reloaded.Day + 30), "the open one must be resumed, not redrawn");
            var again = reloaded.Service.Resume().Rule(matter, ruling).Check;
            Assert.AreEqual(expected.NaturalRoll, again.NaturalRoll);
            Assert.AreEqual(expected.Degree, again.Degree);
        }

        // ---- Standing and flags only through the services ----

        [Test]
        public void StandingAndFlagWrites_GoThroughTheServices()
        {
            var rig = new HoldingRig(Thorne);
            var reckoning = rig.Open();
            CollectionAssert.Contains(reckoning.Heard, "matter.sample-families-return", "story matters are heard first");
            reckoning.Rule("matter.sample-families-return", "welcome-them");
            CollectionAssert.Contains(rig.Standing.Changes.Select(c => (c.id, c.amount)).ToList(), (Wren, 3));
            CollectionAssert.Contains(rig.Flags.Writes, ("flag.sample-families-welcomed", 1));

            var forbidden = new[] { "Standing", "Approval", "Reputation", "Morality", "Mark", "Values" };
            foreach (var type in new[] { typeof(HoldingState), typeof(PlotState), typeof(SeatState), typeof(CourtEntry), typeof(OpenReckoningState) })
            {
                foreach (var property in type.GetProperties())
                {
                    Assert.IsFalse(forbidden.Any(f => property.Name.Contains(f)), $"{type.Name}.{property.Name}: the holding keeps no standing of its own");
                }
            }

            rig.DecideTheRest(reckoning, "safe");
            reckoning.Close();
        }

        [Test]
        public void TheRealServices_ArePlayerStandingAndTheStoryFlags()
        {
            var registry = Registry;
            var party = new PartyState(registry);
            party.Add(registry.Get<BuildData>("build.hero").Clone());
            party.Add(registry.Get<BuildData>("build.wren-ashby").Clone());
            party.Holding = HoldingService.Begin(Catalog, Thorne, 0);
            var service = HoldingService.ForParty(party, Catalog);
            var before = party.Standing.Get(Wren);

            var reckoning = service.OpenReckoning(0, () => 3);
            reckoning.Rule("matter.sample-families-return", "welcome-them");
            Assert.AreEqual(before + 3, party.Standing.Get(Wren), "written through PlayerStanding");
            Assert.IsTrue(party.Flags.GetBool("flag.sample-families-welcomed"), "written through the story flags");
            Assert.AreEqual(1, party.Flags.GetInt("flag.sample-thorne-service-asked"));
            Assert.AreEqual(new StandingService(party.Standing).ApprovalWord(Wren), party.Standing.GetWord(Wren), "companions' approval words");
            foreach (var id in reckoning.Undecided.ToList())
            {
                reckoning.Rule(id, registry.Get<MatterData>(id).Rulings.First(r => r.Tags.Contains("safe")).Id);
            }

            reckoning.Close();
        }

        [Test]
        public void SkillModifiers_ComeFromTheRulesEngine()
        {
            var registry = Registry;
            var party = new PartyState(registry);
            party.Add(registry.Get<BuildData>("build.hero").Clone());
            party.Add(registry.Get<BuildData>("build.wren-ashby").Clone());
            var skills = new PartySkills(party);
            Assert.AreEqual(party.Members[1].Character.GetStatistic("skill.diplomacy").Modifier, skills.SkillModifier(Wren, "skill.diplomacy"));
            Assert.AreEqual(party.MainCharacter.Character.GetStatistic("skill.society").Modifier, skills.PlayerSkillModifier("skill.society"));

            var fighter = CharacterFactory.Create(registry.Get<BuildData>("build.quickstart-fighter"), registry).Character;
            Assert.AreEqual(fighter.GetStatistic("skill.athletics").Modifier, skills.SkillModifier("individual.captain-hale", "skill.athletics"), "an individual uses their seat build");

            var tobs = CharacterFactory.Create(registry.OfType<BuildData>().First(b => b.CompanionId == Tobs), registry).Character;
            Assert.AreEqual(tobs.GetStatistic("skill.society").Modifier, skills.SkillModifier(Tobs, "skill.society"), "a companion away from the party uses their build");
            Assert.IsNull(skills.SkillModifier("individual.sample-brother-osgood", "skill.society"), "no build: no skill of their own");
        }

        // ---- The court ----

        [Test]
        public void EveryMatterHeard_NeedsARulingOrAnExplicitLeaveIt()
        {
            var rig = new HoldingRig(Thorne);
            var reckoning = rig.Open();
            Assert.That(reckoning.Heard.Count, Is.InRange(1, 3));
            Assert.Throws<InvalidOperationException>(() => reckoning.Close());
            foreach (var id in reckoning.Heard)
            {
                reckoning.LeaveIt(id);
            }

            Assert.DoesNotThrow(() => reckoning.Close());
        }

        [Test]
        public void LeavingAMatter_WorsensIt_OnlyWhenHeardAndLeft_AndNoMatterExpires()
        {
            var rig = new HoldingRig(Thorne);
            const string Matter = "matter.sample-boundary-dispute";
            var left = 0;
            for (var i = 0; i < 20 && left < 2; i++)
            {
                rig.Next(reckoning =>
                {
                    if (reckoning.Heard.Contains(Matter))
                    {
                        var strain = rig.State.Strain;
                        reckoning.LeaveIt(Matter);
                        left++;
                        Assert.AreEqual(Math.Min(10, strain + left), rig.State.Strain, "worse each time it's left");
                    }
                });
                rig.State.Strain = 0;
            }

            Assert.AreEqual(2, left);
            var entry = rig.State.Court.Single(c => c.Matter == Matter);
            Assert.AreEqual(2, entry.TimesLeft);
            Assert.IsTrue(rig.State.Court.Where(c => c.Matter != Matter).All(c => c.TimesLeft == 0), "waiting unheard never worsens a matter");

            RulingOutcome outcome = null;
            for (var i = 0; i < 20 && outcome == null; i++)
            {
                rig.Next(reckoning =>
                {
                    if (reckoning.Heard.Contains(Matter))
                    {
                        outcome = reckoning.Rule(Matter, "hear-both");
                    }
                });
            }

            Assert.IsNotNull(outcome, "a left matter comes back; it never expires");
            Assert.AreEqual(LevelBasedDc.ForLevel(1) + 0 + 2, outcome.Check.Dc, "+1 DC for each time it was left");
        }

        [Test]
        public void AMatterLeftAgainAndAgain_IsStillThere()
        {
            var rig = new HoldingRig(Thorne);
            for (var i = 0; i < 20; i++)
            {
                rig.Next(reckoning =>
                {
                    foreach (var id in reckoning.Heard)
                    {
                        reckoning.LeaveIt(id);
                    }
                });
                rig.State.Strain = 0;
            }

            Assert.That(rig.State.Court.Any(c => c.Matter == "matter.sample-families-return"), "even the story matter waits");
            Assert.That(rig.State.Court.Sum(c => c.TimesLeft), Is.GreaterThanOrEqualTo(20));
        }

        // ---- Works, projects, errands ----

        [Test]
        public void Works_TakeReckonings_PayTheirCosts_AndRespectTheChapelOrTheStones()
        {
            var rig = new HoldingRig(Thorne);
            rig.State.Resources.Crowns = 500;
            rig.State.Resources.Stores = 100;
            var reckoning = OpenWithoutIncome(rig);
            rig.State.Resources.Labour = 20;
            Assert.IsNotNull(rig.Service.WhyNotBuild(2, "structure.sample-chapel"), "plot 2 holds the stones");
            reckoning.Build(1, "structure.sample-chapel");
            StringAssert.Contains("can't stand with", rig.Service.WhyNotBuild(2, "structure.sample-standing-stones"));
            reckoning.Build(3, "structure.sample-farmstead");
            Assert.AreEqual(500 - 20 - 15, rig.State.Resources.Crowns);
            StringAssert.Contains("isn't open", rig.Service.WhyNotBuild(9, "structure.sample-market"), "a thin case: 9 plots until the hall's first upgrade");
            Assert.IsNotNull(rig.Service.WhyNotBuild(4, "structure.sample-keep"), "the keep needs the Barony");
            reckoning.Upgrade(0);
            reckoning.StartProject("project.sample-mend-the-road");
            rig.DecideTheRest(reckoning, "safe");
            reckoning.Close();
            Assert.AreEqual(0, rig.Service.PlotAt(1).Level, "not finished yet");

            rig.Day += 7;
            var hearth = rig.State.Stats.Hearth;
            var word = rig.State.Stats.Word;
            reckoning = OpenWithoutIncome(rig);
            Assert.AreEqual(1, rig.Service.PlotAt(1).Level, "a 1-Reckoning work is finished at the next Ledger");
            Assert.IsFalse(rig.Service.PlotAt(1).Derelict);
            Assert.AreEqual(1, rig.Service.PlotAt(3).Level);
            Assert.AreEqual(hearth + 1, rig.State.Stats.Hearth, "the farmstead's Hearth");
            Assert.AreEqual(word + 1, rig.State.Stats.Word, "the chapel's Word");
            Assert.AreEqual(1, rig.Service.PlotAt(0).Level, "the hall upgrade takes 2 Reckonings");
            rig.DecideTheRest(reckoning, "safe");
            reckoning.Close();

            rig.Day += 7;
            var purse = rig.State.Stats.Purse;
            reckoning = OpenWithoutIncome(rig);
            Assert.AreEqual(2, rig.Service.PlotAt(0).Level);
            Assert.AreEqual(12, rig.Service.PlotCount, "the hall's first upgrade opens all twelve");
            Assert.AreEqual(purse + 1, rig.State.Stats.Purse, "the road project's Purse");
            rig.DecideTheRest(reckoning, "safe");
            reckoning.Close();
        }

        [Test]
        public void Errands_ComeBackAReckoningLater_AndTheWorstIsARest_NeverADeath()
        {
            var rig = new HoldingRig(Thorne);
            rig.Skills.People[Tobs] = 40;
            rig.Skills.People[Wren] = -40;
            var reckoning = OpenWithoutIncome(rig);
            reckoning.SendErrand("errand.sample-buy-seed", Tobs);
            reckoning.SendErrand("errand.sample-scout-the-pass", Wren);
            Assert.Throws<InvalidOperationException>(() => reckoning.SendErrand("errand.sample-scout-the-pass", Tobs), "already away");
            Assert.Throws<InvalidOperationException>(() => rig.Service.AssignSeat("seat.steward", Tobs), "away followers can't sit");
            rig.DecideTheRest(reckoning, "safe");
            reckoning.Close();
            Assert.AreEqual(2, rig.State.Errands.Count, "still away after one Reckoning's sitting");

            rig.Day += 7;
            var stores = rig.State.Resources.Stores;
            reckoning = OpenWithoutIncome(rig);
            stores = rig.State.Resources.Stores;
            rig.DecideTheRest(reckoning, "safe");
            stores = rig.State.Resources.Stores;
            var summary = reckoning.Close();
            Assert.IsEmpty(rig.State.Errands);
            Assert.AreEqual(stores + 14, rig.State.Resources.Stores, "a critical success brings the most seed");
            Assert.That(summary.Entries.Any(e => e.Kind == "errand" && e.Note.Contains("rests")));
            Assert.IsFalse(rig.Service.IsFree(Wren), "Wren rests a Reckoning");

            rig.Day += 7;
            reckoning = OpenWithoutIncome(rig);
            Assert.Throws<InvalidOperationException>(() => reckoning.SendErrand("errand.sample-buy-seed", Wren));
            rig.DecideTheRest(reckoning, "safe");
            reckoning.Close();
            Assert.IsTrue(rig.Service.IsFree(Wren), "and is back after it");
        }

        // ---- The Raven's shadow ----

        [Test]
        public void TheRavensShadow_AdvancesOnlyWithItsStoryFlags_NeverWithTime()
        {
            var rig = new HoldingRig(Blackwood);
            for (var i = 0; i < 10; i++)
            {
                rig.Next();
            }

            Assert.AreEqual(0, rig.State.RavensShadow, "ten weeks, no shadow");
            rig.Flags.Set("flag.sample-ravens-shadow-1", true);
            rig.Flags.Set("flag.sample-ravens-shadow-2", true);
            rig.Next();
            Assert.AreEqual(2, rig.State.RavensShadow);
            rig.Next();
            Assert.AreEqual(2, rig.State.RavensShadow, "each flag counts once");
            foreach (var i in Enumerable.Range(3, 3))
            {
                rig.Flags.Set("flag.sample-ravens-shadow-" + i, true);
            }

            rig.Next();
            Assert.AreEqual(5, rig.State.RavensShadow, "capped at 5");

            var thorne = new HoldingRig(Thorne);
            thorne.Flags.Set("flag.sample-ravens-shadow-1", true);
            thorne.Next();
            Assert.AreEqual(0, thorne.State.RavensShadow, "only Blackwood's tenure keeps the shadow");
        }
    }
}
