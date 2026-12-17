using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Crpg.Data;
using Crpg.Game.Holdings;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Holdings.HoldingsContent;

namespace Crpg.Tests.EditMode.Holdings
{
    public enum HoldingStyle
    {
        /// <summary>Seats filled, safe rulings, steady building with a reserve for the dues, arrears paid.</summary>
        Careful,

        /// <summary>No advisors, every matter left, nothing built, the lord's share always taken.</summary>
        Neglectful,

        /// <summary>Seats filled, harsh rulings, the lord's share always taken, walls built first.</summary>
        Harsh,
    }

    /// <summary>A scripted lord playing a holding for some Reckonings, with a line of numbers per Reckoning.</summary>
    internal sealed class HoldingSim
    {
        public static readonly string[] Seated = { "companion.tobias-underhill", "companion.aurelian-vance", "individual.captain-hale", "companion.wren-ashby" };

        private static readonly string[] SeatsInOrder = { "seat.steward", "seat.captain", "seat.reeve", "seat.magistrate" };

        public HoldingSim(string tenure, int seed = 1)
        {
            Rig = new HoldingRig(tenure);
            Seed = seed;
            foreach (var person in Seated)
            {
                Rig.Skills.People[person] = 6; // a trained level-1 advisor with a good stat
            }

            Rig.Skills.Player = 5;
        }

        public HoldingRig Rig { get; }

        public int Seed { get; private set; }

        public List<ReckoningSummary> Summaries { get; } = new List<ReckoningSummary>();

        /// <summary>The tier each Reckoning was held at.</summary>
        public List<HoldingTier> Tiers { get; } = new List<HoldingTier>();

        public int WorksStarted { get; private set; }

        public bool RiseWhenAble { get; set; }

        public HoldingState State => Rig.State;

        public void Play(HoldingStyle style, int reckonings)
        {
            if (style == HoldingStyle.Neglectful)
            {
                foreach (var seat in SeatsInOrder.Where(s => s != State.ClerkSeat))
                {
                    Rig.Service.ClearSeat(seat);
                }
            }
            else
            {
                for (var i = 0; i < SeatsInOrder.Length; i++)
                {
                    if (SeatsInOrder[i] != State.ClerkSeat && Rig.Service.SeatHolder(SeatsInOrder[i]) == null && Rig.Service.IsFree(Seated[i]))
                    {
                        Rig.Service.AssignSeat(SeatsInOrder[i], Seated[i]);
                    }
                }
            }

            for (var i = 0; i < reckonings; i++)
            {
                if (RiseWhenAble && Rig.Service.CanRiseToBarony)
                {
                    Rig.Service.RiseToBarony();
                }

                Tiers.Add(State.Tier);
                Summaries.Add(Rig.Next(r => Choose(r, style), seed: Seed++));
            }
        }

        private void Choose(Reckoning reckoning, HoldingStyle style)
        {
            var service = Rig.Service;
            foreach (var id in reckoning.Undecided.ToList())
            {
                var matter = Rig.Catalog.Matter(id);
                if (style == HoldingStyle.Neglectful)
                {
                    reckoning.LeaveIt(id);
                    continue;
                }

                var tags = style == HoldingStyle.Harsh ? new[] { "harsh" } : matter.Story ? new[] { "generous", "fair", "safe" } : new[] { "safe" };
                var ruling = tags.Select(t => matter.Rulings.FirstOrDefault(r => r.Tags.Contains(t))).FirstOrDefault(r => r != null) ?? matter.Rulings[0];
                reckoning.Rule(id, ruling.Id);
            }

            if (style != HoldingStyle.Careful)
            {
                reckoning.TakeLordsShare();
            }

            if (style == HoldingStyle.Neglectful)
            {
                return;
            }

            if (State.Arrears > 0 && State.Resources.Crowns >= State.Arrears + Reserve)
            {
                service.PayArrears();
            }

            BuildSomething(style);
        }

        /// <summary>The coin a careful lord keeps back for next week's dues.</summary>
        private int Reserve => Math.Max(10, Rig.Catalog.Tenure(State.Tenure).Dues.Amount);

        private static readonly string[] CarefulOrder = { "structure.sample-farmstead", "structure.sample-market", "structure.sample-chapel", "structure.sample-palisade", "structure.sample-mill", "structure.sample-standing-stones" };

        private static readonly string[] HarshOrder = { "structure.sample-palisade", "structure.sample-keep", "structure.sample-market", "structure.sample-farmstead", "structure.sample-mill" };

        private void BuildSomething(HoldingStyle style)
        {
            if (State.Works.Count > 0)
            {
                return;
            }

            var service = Rig.Service;
            foreach (var structureId in style == HoldingStyle.Harsh ? HarshOrder : CarefulOrder)
            {
                var plot = PlotFor(structureId);
                if (plot >= 0 && service.WhyNotBuild(plot, structureId) == null && Affordable(Rig.Catalog.Structure(structureId).Levels[0]))
                {
                    service.Build(plot, structureId);
                    WorksStarted++;
                    return;
                }
            }

            // Everything wanted stands: raise the lowest building (the hall first, for its plots).
            foreach (var plot in State.Plots.Where(p => p.Structure != null && !p.Derelict).OrderBy(p => p.Index == 0 ? -1 : p.Level))
            {
                if (service.WhyNotUpgrade(plot.Index) == null && Affordable(Rig.Catalog.Structure(plot.Structure).Levels[plot.Level]))
                {
                    service.Upgrade(plot.Index);
                    WorksStarted++;
                    return;
                }
            }
        }

        private bool Affordable(StructureLevelData level) => State.Resources.Crowns - level.Crowns >= Reserve && State.Resources.Stores >= level.Stores && State.Resources.Labour >= level.Labour;

        /// <summary>A derelict copy is restored where it stands; otherwise the first empty plot. -1 if it already stands.</summary>
        private int PlotFor(string structureId)
        {
            var existing = State.Plots.FirstOrDefault(p => p.Structure == structureId);
            if (existing != null)
            {
                return existing.Derelict ? existing.Index : -1;
            }

            for (var i = 1; i < Rig.Service.PlotCount; i++)
            {
                if (Rig.Service.PlotAt(i)?.Structure == null)
                {
                    return i;
                }
            }

            return -1;
        }

        public string Table(string title)
        {
            var text = new StringBuilder($"{title}\n  #  H P W Wd  Strain band        crisis     crowns stores\n");
            var n = 0;
            foreach (var s in Summaries)
            {
                n++;
                text.AppendLine($"{n,3}  {s.Stats.Hearth} {s.Stats.Purse} {s.Stats.Wall} {s.Stats.Word,2}  {s.Strain,6} {s.Band,-12} {s.Crisis,-10} {s.Crowns,6} {s.Stores,6}");
            }

            return text.ToString();
        }
    }

    /// <summary>HA-4: four tenures × three play styles × 20 Reckonings on the sample content.</summary>
    public class HoldingsBalanceTests
    {
        private const int Reckonings = 20;

        private static readonly HoldingStyle[] Styles = { HoldingStyle.Careful, HoldingStyle.Neglectful, HoldingStyle.Harsh };

        [Test]
        public void EveryTenureAndStyle_RunsTwentyReckonings_WithinTheRules_AndPrintsItsNumbers()
        {
            var report = new StringBuilder();
            foreach (var tenure in Tenures)
            {
                foreach (var style in Styles)
                {
                    var sim = new HoldingSim(tenure);
                    sim.Play(style, Reckonings);
                    report.AppendLine(sim.Table($"{tenure} / {style}"));
                    Assert.AreEqual(Reckonings, sim.State.ReckoningsHeld);
                    foreach (var s in sim.Summaries)
                    {
                        Assert.That(new[] { s.Stats.Hearth, s.Stats.Purse, s.Stats.Wall, s.Stats.Word }.All(v => v >= 0 && v <= 5), $"{tenure}/{style}: the Manor caps at 5");
                        Assert.That(s.Strain, Is.InRange(0, 10));
                    }

                    Assert.AreEqual(HoldingTier.Manor, sim.State.Tier, "no Barony without the story");
                    if (style != HoldingStyle.Neglectful)
                    {
                        Assert.Greater(sim.WorksStarted, 0, $"{tenure}/{style} built nothing");
                    }

                    if (style == HoldingStyle.Careful)
                    {
                        Assert.AreEqual(0, sim.State.CrisesFired, $"{tenure}: careful play never reaches a crisis\n{sim.Table(tenure)}");
                    }
                }
            }

            Console.WriteLine(report);
        }

        [Test]
        public void NoTenure_DeadEnds_EveryRunCanStillBuildAndRecover()
        {
            var report = new StringBuilder();
            foreach (var tenure in Tenures)
            {
                foreach (var style in Styles)
                {
                    var sim = new HoldingSim(tenure);
                    sim.Play(style, Reckonings);
                    if (sim.State.Wardship)
                    {
                        // A wardship ends through the story (H24); the recovery quest is a flag here.
                        sim.Rig.Flags.Set(Catalog.Settings.Wardship.RecoveryFlag, true);
                    }

                    var built = sim.WorksStarted;
                    var from = sim.Summaries.Count;
                    sim.Play(HoldingStyle.Careful, Reckonings);
                    var after = sim.Summaries.Skip(from).ToList();
                    report.AppendLine($"{tenure} / {style} then careful: Strain {sim.Summaries[from - 1].Strain} -> {sim.State.Strain}, crowns {sim.Summaries[from - 1].Crowns} -> {sim.State.Resources.Crowns}, works started {sim.WorksStarted - built}, wardship {sim.State.Wardship}");
                    Assert.Greater(sim.WorksStarted, built, $"{tenure}/{style}: could not build again\n{sim.Table(tenure)}");
                    Assert.LessOrEqual(sim.State.Strain, 6, $"{tenure}/{style}: did not settle\n{sim.Table(tenure)}");
                    Assert.IsFalse(sim.State.Wardship);
                    Assert.IsFalse(after.Skip(4).Any(s => s.Crisis == CrisisOutcome.Fired), $"{tenure}/{style}: still in crisis after recovering\n{sim.Table(tenure)}");
                }
            }

            Console.WriteLine(report);
        }

        [Test]
        public void StewardMode_NeverReachesACrisis_UnderAnyTenure()
        {
            foreach (var tenure in Tenures)
            {
                foreach (var style in Styles)
                {
                    var sim = new HoldingSim(tenure);
                    sim.Rig.Service.SetStewardMode(true);
                    sim.Play(style, Reckonings);
                    Assert.AreEqual(0, sim.State.CrisesFired, $"{tenure}/{style}\n{sim.Table(tenure)}");
                    Assert.IsTrue(sim.Summaries.All(s => s.Strain < 10));
                }
            }
        }

        [Test]
        public void TheBlackwoodStart_IsRecoverable()
        {
            var sim = new HoldingSim(Blackwood);
            Assert.AreEqual(0, sim.State.Stats.Hearth, "Hearth starts low");
            Assert.AreEqual(3, sim.State.Strain);
            sim.Play(HoldingStyle.Careful, Reckonings);
            Console.WriteLine(sim.Table("Blackwood, careful"));
            Assert.AreEqual(0, sim.State.CrisesFired);
            Assert.GreaterOrEqual(sim.State.Stats.Hearth, 2, "Hearth recovers");
            Assert.LessOrEqual(sim.State.Strain, 3, "Strain falls back");
            Assert.Greater(sim.State.Resources.Crowns, 0);
        }

        [Test]
        public void HarshRule_HoldsOrderByWall_AndCollapsesWhenTheWallDrops()
        {
            // At the Barony, where Wall can climb past the crisis line (the Manor's cap of 5 never can).
            var sim = new HoldingSim(Thorne);
            sim.Rig.Flags.Set(Catalog.Settings.BaronyStoryFlag, true);
            sim.Rig.Flags.Set(Catalog.Settings.BaronyRecognitionFlag, true);
            sim.State.Stats = new HoldingStatsData { Hearth = 4, Purse = 4, Wall = 4, Word = 4 };
            sim.Rig.Service.PlotAt(0).Level = 2;
            sim.Rig.Service.RiseToBarony();
            sim.Rig.Service.ChangeStat(HoldingStat.Wall, 10, "a garrison of hired swords");
            sim.State.Strain = 8;
            sim.Play(HoldingStyle.Harsh, Reckonings);
            Console.WriteLine(sim.Table("Thorne at the Barony, harsh, Wall 10"));
            Assert.That(sim.Summaries.Any(s => s.Crisis == CrisisOutcome.HeldByWall), "Strain reached the crisis line and the Wall held it");
            Assert.AreEqual(0, sim.State.CrisesFired, "no crisis while Wall ≥ Strain");
            Assert.AreEqual(10, sim.State.Strain, "fear cures nothing");

            sim.Rig.Service.ChangeStat(HoldingStat.Wall, -3, "the garrison is paid off");
            sim.Play(HoldingStyle.Harsh, 1);
            Assert.AreEqual(CrisisOutcome.Fired, sim.Summaries.Last().Crisis, "the Wall drops: the crisis comes at once");
        }

        [Test]
        public void HarshRule_AtTheManor_CantHoldACrisis()
        {
            var sim = new HoldingSim(Thorne);
            sim.Play(HoldingStyle.Harsh, Reckonings);
            Assert.LessOrEqual(sim.State.Stats.Wall, 5);
            if (sim.Summaries.Any(s => s.Strain >= 10 || s.Crisis != CrisisOutcome.None))
            {
                Assert.IsFalse(sim.Summaries.Any(s => s.Crisis == CrisisOutcome.HeldByWall), "Wall 5 never masks Strain 10");
            }
        }

        [Test]
        public void TheBarony_ComesOnlyWithEveryCondition()
        {
            // Without the story flags, even a long careful run stays a Manor.
            var noStory = new HoldingSim(Bishop) { RiseWhenAble = true };
            noStory.Play(HoldingStyle.Careful, 40);
            Assert.AreEqual(HoldingTier.Manor, noStory.State.Tier);
            Assert.That(noStory.Summaries.All(s => s.Stats.Get(HoldingStat.Hearth) <= 5 && s.Stats.Purse <= 5 && s.Stats.Wall <= 5 && s.Stats.Word <= 5));

            // With them, the rise comes on the first Reckoning every stat is at 4, and not before.
            var withStory = new HoldingSim(Bishop) { RiseWhenAble = true };
            withStory.Rig.Flags.Set(Catalog.Settings.BaronyStoryFlag, true);
            withStory.Rig.Flags.Set(Catalog.Settings.BaronyRecognitionFlag, true);
            withStory.Play(HoldingStyle.Careful, 40);
            Console.WriteLine(withStory.Table("Bishop, careful, with the story flags"));
            var firstAtFour = withStory.Summaries.FindIndex(s => s.Stats.Hearth >= 4 && s.Stats.Purse >= 4 && s.Stats.Wall >= 4 && s.Stats.Word >= 4);
            if (firstAtFour < 0)
            {
                Assert.AreEqual(HoldingTier.Manor, withStory.State.Tier);
                Assert.Inconclusive("the sample content never brought every stat to 4 in 40 Reckonings");
            }

            Assert.AreEqual(HoldingTier.Barony, withStory.State.Tier);
            Assert.That(withStory.Tiers.Take(firstAtFour + 1).All(t => t == HoldingTier.Manor), "no rise before every stat is at 4");
            Assert.AreEqual(HoldingTier.Barony, withStory.Tiers[firstAtFour + 1], "the rise comes as soon as it can");
        }
    }
}
