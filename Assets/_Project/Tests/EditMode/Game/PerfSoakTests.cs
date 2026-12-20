using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Diagnostics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>QB-11: the perf probe's load limit and the soak's memory-climb verdict.</summary>
    public class PerfSoakTests
    {
        private const long Mb = 1024L * 1024L;

        private static List<MemorySample> Series(int minutes, double startMb, double mbPerHour, double wobbleMb = 0)
        {
            return Enumerable.Range(1, minutes).Select(m =>
            {
                var wobble = m % 2 == 0 ? wobbleMb : -wobbleMb;
                var bytes = (long)((startMb + (mbPerHour * m / 60.0) + wobble) * Mb);
                return new MemorySample(m, "Silverdell", bytes, bytes * 2, bytes / 4, bytes / 4, bytes * 3, 60);
            }).ToList();
        }

        [Test]
        public void ALoadOverTenSeconds_IsSlow_AndOneUnderIsNot()
        {
            Assert.IsTrue(PerfSoak.IsSlowLoad(10.4));
            Assert.AreEqual("SLOW", PerfSoak.LoadMark(10.4));
            Assert.IsFalse(PerfSoak.IsSlowLoad(9.9));
            Assert.AreEqual("", PerfSoak.LoadMark(9.9));
            Assert.IsFalse(PerfSoak.IsSlowLoad(10.0), "the limit is 'over 10 s', so exactly 10 s passes");
        }

        [Test]
        public void TheSlope_IsPerHour()
        {
            var minutes = new List<double> { 10, 20, 30, 40 };
            var values = new List<double> { 100, 105, 110, 115 }; // 5 per 10 minutes
            Assert.AreEqual(30.0, PerfSoak.SlopePerHour(minutes, values), 1e-9);
            Assert.AreEqual(0.0, PerfSoak.SlopePerHour(new List<double> { 5 }, new List<double> { 1 }));
        }

        [Test]
        public void AFlatSeries_SaysNoClimb()
        {
            var verdict = PerfSoak.Verdict(Series(120, 800, 0, wobbleMb: 3));
            Assert.IsTrue(verdict.EnoughSamples);
            Assert.IsFalse(verdict.Climbs);
            Assert.AreEqual("no climb", verdict.Word);
            StringAssert.Contains("no climb", verdict.ToMarkdown());
        }

        [Test]
        public void ARisingSeries_SaysClimbs()
        {
            var verdict = PerfSoak.Verdict(Series(120, 800, 40));
            Assert.IsTrue(verdict.Climbs);
            Assert.AreEqual("CLIMBS", verdict.Word);
            var allocated = verdict.Measures.First(m => m.Name == "Unity allocated");
            Assert.AreEqual(40.0, allocated.SlopeMbPerHour, 0.01);
            Assert.AreEqual(800 + (40 * 10 / 60.0), allocated.StartMb, 0.01, "the start is minute 10, after the warm-up");
        }

        [Test]
        public void TheWarmUp_IsLeftOutOfTheFit()
        {
            // A big climb in the first ten minutes (shaders, pools), flat after it: no climb.
            var samples = Series(120, 800, 0).Select(s => s.Minutes < 10
                ? new MemorySample(s.Minutes, s.Scene, s.Allocated / 2, s.Reserved / 2, s.Managed / 2, s.MonoUsed / 2, s.WorkingSet / 2, s.Fps)
                : s).ToList();
            Assert.IsFalse(PerfSoak.Verdict(samples).Climbs);
        }

        [Test]
        public void TooFewSamples_GiveNoVerdict()
        {
            var verdict = PerfSoak.Verdict(Series(1, 800, 0));
            Assert.IsFalse(verdict.EnoughSamples);
            Assert.AreEqual("not enough samples", verdict.Word);
        }

        [Test]
        public void TheArguments_ReadMinutesAndQualities()
        {
            var args = new[] { "Crpg.exe", "-perfsoak", "120", "-perfquality", "Medium,HIGH" };
            Assert.AreEqual(120.0, PerfArguments.Number(args, "-perfsoak"));
            Assert.IsNull(PerfArguments.Number(new[] { "Crpg.exe", "-perfsoak" }, "-perfsoak"));
            Assert.IsNull(PerfArguments.Number(new[] { "Crpg.exe", "-perfsoak", "-dev" }, "-perfsoak"));
            var known = new[] { "low", "medium", "high" };
            CollectionAssert.AreEqual(new[] { "medium", "high" }, PerfArguments.Qualities(args, "-perfquality", known));
            CollectionAssert.AreEqual(known, PerfArguments.Qualities(new[] { "Crpg.exe" }, "-perfquality", known));
            CollectionAssert.AreEqual(known, PerfArguments.Qualities(new[] { "Crpg.exe", "-perfquality", "ultra" }, "-perfquality", known));
        }
    }
}
