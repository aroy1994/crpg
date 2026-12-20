using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Diagnostics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>QB-13: the frame-rate tour's hitch log (the slowest frames, the window summary) and its -perfscenes choice.</summary>
    public class FrameHitchesTests
    {
        private static readonly string[] Story =
        {
            "Opening_Deepdelve", "Chapel_StWendel", "Silverdell", "Mine_UpperWorkings", "Mine_DeepWorks", "Mine_Breach", "Road_BurntMill",
        };

        private static FrameSample Frame(double ms, double at, int gc = 0, long allocated = 0, double compile = 0)
            => new FrameSample(ms / 1000.0, at, gc, allocated, 0, compile, 0, 0, 0, 0, 500);

        [Test]
        public void Slowest_PicksTheFiveLongestFrames_SlowestFirst()
        {
            var frames = Enumerable.Range(0, 100).Select(i => Frame(10, i * 0.01)).ToList();
            frames[7] = Frame(31, 0.07);
            frames[20] = Frame(45, 0.2);
            frames[33] = Frame(22, 0.33);
            frames[50] = Frame(28, 0.5);
            frames[90] = Frame(25, 0.9);
            frames[91] = Frame(21, 0.91);

            var slowest = FrameHitches.Slowest(frames);

            Assert.AreEqual(5, slowest.Count);
            CollectionAssert.AreEqual(new[] { 45.0, 31.0, 28.0, 25.0, 22.0 }, slowest.Select(f => System.Math.Round(f.Ms)).ToArray());
            Assert.AreEqual(0.2, slowest[0].At, 1e-9, "each frame keeps its time into the window");
        }

        [Test]
        public void Slowest_KeepsWindowOrderForEqualFrames_AndCopesWithShortWindows()
        {
            var frames = new List<FrameSample> { Frame(30, 1), Frame(30, 2), Frame(30, 3) };
            var slowest = FrameHitches.Slowest(frames);
            Assert.AreEqual(3, slowest.Count, "fewer than five frames: all of them");
            CollectionAssert.AreEqual(new[] { 1.0, 2.0, 3.0 }, slowest.Select(f => f.At).ToArray());
            Assert.AreEqual(0, FrameHitches.Slowest(new List<FrameSample>()).Count);
            Assert.AreEqual(0, FrameHitches.Slowest(null).Count);
        }

        [Test]
        public void Rows_ShowMissingCountersAsNotAvailable()
        {
            var frame = new FrameSample(0.035, 4.3, 1, FrameHitches.Missing, -2048, FrameHitches.Missing, 0.5, 12.3, FrameHitches.Missing, 30, FrameHitches.Missing);
            var row = FrameHitches.Rows("The Chapel of St. Wendel", "arrival", "Medium", new[] { frame }).Single();
            Assert.AreEqual("| The Chapel of St. Wendel | arrival | Medium | 1 | 35.0 | 4.3 | 1 | n/a | -2.0 | n/a | 0.5 | 12.3 | n/a | 30.0 | n/a | - |", row);
            Assert.AreEqual(FrameHitches.TableHeader.Count(c => c == '|'), row.Count(c => c == '|'), "a row has the header's columns");
        }

        [Test]
        public void SummaryRow_CountsFramesUnder50Fps_GarbageAndCompiles()
        {
            // 98 frames of 10 ms and two of 40 ms: 1.06 s, 100 KB.
            var frames = Enumerable.Range(0, 98).Select(i => Frame(10, i * 0.01, allocated: 1024)).ToList();
            frames.Add(Frame(40, 0.99, gc: 1, allocated: 1024, compile: 25));
            frames.Add(Frame(40, 1.0, allocated: 1024));

            var row = FrameHitches.SummaryRow("The Burnt Mill", "arrival", "Medium", frames);

            Assert.AreEqual("| The Burnt Mill | arrival | Medium | 100 | 10.0 | 2 | 1 | 94.3 | 0.0 | 25.0 | 0.0 |", row);
            Assert.AreEqual(FrameHitches.SummaryHeader.Count(c => c == '|'), row.Count(c => c == '|'));
        }

        [Test]
        public void Rows_CarryTheNote_WithoutBreakingTheTable()
        {
            var frame = new FrameSample(0.03, 1, 0, 0, 0, 0, 0, 0, 0, 30, 500, "loop: PostLateUpdate.FinishFrameRendering 21.0 | markers: PlayerLoop 30.0");
            var row = FrameHitches.Rows("Gate", "arrival", "Medium", new[] { frame }).Single();
            StringAssert.EndsWith("| loop: PostLateUpdate.FinishFrameRendering 21.0 / markers: PlayerLoop 30.0 |", row);
            Assert.AreEqual(FrameHitches.TableHeader.Count(c => c == '|'), row.Count(c => c == '|'));
        }

        [Test]
        public void SummaryRow_HeapGrowth_CountsOnlyTheRises()
        {
            var frames = new List<FrameSample>
            {
                new FrameSample(0.5, 0.5, 0, FrameHitches.Missing, 512 * 1024, 0, 0, 0, 0, 0, 0),
                new FrameSample(0.5, 1.0, 1, FrameHitches.Missing, -4096 * 1024, 0, 0, 0, 0, 0, 0),
            };
            var row = FrameHitches.SummaryRow("Gate", "arrival", "Medium", frames);
            StringAssert.Contains("| 1 | n/a | 512.0 |", row, "GC runs, then n/a allocated (no counter), then 512 KB of growth over one second");
        }

        [Test]
        public void Top_ListsTheCostliest_OverTheFloor()
        {
            var ms = System.Diagnostics.Stopwatch.Frequency / 1000;
            var names = new[] { "Update.ScriptRunBehaviourUpdate", "PostLateUpdate.FinishFrameRendering", null, "PreUpdate.Tiny" };
            var ticks = new[] { 25 * ms, 3 * ms, 40 * ms, ms / 10 };
            Assert.AreEqual("Update.ScriptRunBehaviourUpdate 25.0, PostLateUpdate.FinishFrameRendering 3.0", FrameHitches.Top(names, ticks, 4, 3, 1.0), "costliest first; unnamed and under the floor left out");
            Assert.AreEqual("Update.ScriptRunBehaviourUpdate 25.0", FrameHitches.Top(names, ticks, 4, 1, 1.0));
            Assert.AreEqual("", FrameHitches.Top(names, ticks, 4, 3, 100.0));
        }

        [Test]
        public void SlowestSoFar_LetsInOnlyFramesThatCouldStillBeAmongTheSlowest()
        {
            var tracker = new SlowestSoFar(3);
            Assert.IsTrue(tracker.Enters(0.010));
            Assert.IsTrue(tracker.Enters(0.008));
            Assert.IsTrue(tracker.Enters(0.012), "the first three always");
            Assert.IsFalse(tracker.Enters(0.007), "quicker than all three");
            Assert.IsFalse(tracker.Enters(0.008), "no quicker than the quickest kept");
            Assert.IsTrue(tracker.Enters(0.030));
            Assert.IsTrue(tracker.Enters(0.011), "pushes out 10 ms now the 8 ms one is gone");
            Assert.IsFalse(tracker.Enters(0.0105));
        }

        [Test]
        public void PerfScenes_PicksNamedScenes_InStoryOrder()
        {
            var args = new[] { "Crpg.exe", "-perftest", "-perfscenes", "burntmill,Opening, chapel_stwendel" };
            CollectionAssert.AreEqual(new[] { "Opening_Deepdelve", "Chapel_StWendel", "Road_BurntMill" }, PerfScenes.Pick(args, "-perfscenes", Story).ToArray());
        }

        [Test]
        public void PerfScenes_MissingOrUnknown_MeasuresEverything()
        {
            CollectionAssert.AreEqual(Story, PerfScenes.Pick(new[] { "Crpg.exe", "-perftest" }, "-perfscenes", Story).ToArray());
            CollectionAssert.AreEqual(Story, PerfScenes.Pick(new[] { "Crpg.exe", "-perfscenes" }, "-perfscenes", Story).ToArray(), "no list after the flag");
            CollectionAssert.AreEqual(Story, PerfScenes.Pick(new[] { "Crpg.exe", "-perfscenes", "-perfquick" }, "-perfscenes", Story).ToArray(), "the next flag isn't a list");
            CollectionAssert.AreEqual(Story, PerfScenes.Pick(new[] { "Crpg.exe", "-perfscenes", "Nowhere" }, "-perfscenes", Story).ToArray(), "a typo measures everything");
            CollectionAssert.AreEqual(new[] { "Mine_UpperWorkings", "Mine_DeepWorks", "Mine_Breach" }, PerfScenes.Pick(new[] { "x", "-perfscenes", "mine" }, "-perfscenes", Story).ToArray(), "a shared part picks them all");
        }
    }
}
