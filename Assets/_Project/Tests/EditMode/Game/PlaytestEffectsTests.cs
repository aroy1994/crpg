using System;
using System.Linq;
using Crpg.Game.Audio;
using Crpg.Game.Story;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// PT-1 (owner playtest 0.1.9): the camp fire's flicker, the Mark's cold (its timing and the frost's reach), and
    /// the generated story sounds (the blast, the rockfall, the cold rush and its release).
    /// </summary>
    public class PlaytestEffectsTests
    {
        // ---- The fire's light ----

        [Test]
        public void FireFlicker_StaysWithinItsAmount_AndMoves()
        {
            var lowest = double.MaxValue;
            var highest = double.MinValue;
            for (var t = 0.0; t < 120.0; t += 0.01)
            {
                var b = FlameFlicker.Brightness(12.5, t, 0.3);
                Assert.That(b, Is.InRange(0.7 - 1e-9, 1.3 + 1e-9), $"t={t}");
                lowest = Math.Min(lowest, b);
                highest = Math.Max(highest, b);
            }

            // A fire, not a steady lamp: over two minutes it swings well both ways.
            Assert.Less(lowest, 0.85);
            Assert.Greater(highest, 1.1);
        }

        [Test]
        public void FireFlicker_IsSmooth_NotJumping()
        {
            // At 60 frames a second, no frame's change is more than a fraction of the whole swing.
            var previous = FlameFlicker.Brightness(3.0, 0.0, 0.3);
            for (var t = 1.0 / 60.0; t < 30.0; t += 1.0 / 60.0)
            {
                var b = FlameFlicker.Brightness(3.0, t, 0.3);
                Assert.Less(Math.Abs(b - previous), 0.12, $"t={t}");
                previous = b;
            }
        }

        [Test]
        public void FireFlicker_TwoFires_DontFlickerInStep()
        {
            var differs = Enumerable.Range(0, 200).Any(i => Math.Abs(FlameFlicker.Brightness(1.0, i * 0.1, 0.3) - FlameFlicker.Brightness(57.0, i * 0.1, 0.3)) > 0.05);
            Assert.IsTrue(differs);
            Assert.AreEqual(FlameFlicker.Brightness(1.0, 4.2, 0.3), FlameFlicker.Brightness(1.0, 4.2, 0.3), "the same fire and time is the same brightness");
        }

        [Test]
        public void FireFlicker_NoAmount_IsSteady() => Assert.AreEqual(1.0, FlameFlicker.Brightness(9.0, 7.7, 0.0), 1e-12);

        // ---- The Mark's cold ----

        private static double Run(MarkChillCurve curve, double seconds, double step = 0.02)
        {
            for (var t = 0.0; t < seconds - 1e-9; t += step)
            {
                curve.Step(step);
            }

            return curve.Amount;
        }

        [Test]
        public void Chill_Held_CreepsInOverTheRiseTime_AndLiftsFaster()
        {
            var curve = new MarkChillCurve();
            curve.Hold(true);
            Assert.AreEqual(ChillChange.Began, curve.Step(0.02));
            Assert.Less(Run(curve, MarkChillCurve.RiseSeconds * 0.5), 0.6, "half way in, half cold");
            Assert.AreEqual(1.0, Run(curve, MarkChillCurve.RiseSeconds), 1e-9, "full once the rise time has passed");
            Assert.AreEqual(1.0, Run(curve, 10.0), 1e-9, "a dream holds it");

            curve.Hold(false);
            Assert.Less(MarkChillCurve.FallSeconds, MarkChillCurve.RiseSeconds, "the cold creeps in; the release is a breath out");
            Assert.AreEqual(0.0, Run(curve, MarkChillCurve.FallSeconds + 0.05), 1e-9);
        }

        [Test]
        public void Chill_Eased_StartsAndStopsGently()
        {
            var curve = new MarkChillCurve();
            curve.Hold(true);
            curve.Step(0.05);
            Assert.Less(curve.Eased, curve.Amount, "slow off the mark");
            Run(curve, MarkChillCurve.RiseSeconds);
            Assert.AreEqual(1.0, curve.Eased, 1e-9);
        }

        [Test]
        public void Chill_Pulse_ComesIn_Holds_AndReleasesOnce()
        {
            var curve = new MarkChillCurve();
            curve.Pulse(4.0, 0.6);
            var began = 0;
            var released = 0;
            var peak = 0.0;
            for (var t = 0.0; t < 8.0; t += 0.02)
            {
                var change = curve.Step(0.02);
                began += change == ChillChange.Began ? 1 : 0;
                released += change == ChillChange.Released ? 1 : 0;
                peak = Math.Max(peak, curve.Amount);
            }

            Assert.AreEqual(1, began, "the rush swells in once");
            Assert.AreEqual(1, released, "the release sighs out once");
            Assert.AreEqual(0.6, peak, 1e-9, "a touch goes only as deep as its strength");
            Assert.AreEqual(0.0, curve.Amount, 1e-9, "and it's gone after");
        }

        [Test]
        public void Chill_TouchDuringADream_DoesNotLiftIt()
        {
            var curve = new MarkChillCurve();
            curve.Hold(true);
            Run(curve, 3.0);
            curve.Pulse(1.0, 0.5);
            Assert.AreEqual(1.0, Run(curve, 3.0), 1e-9);
        }

        [Test]
        public void Frost_NoneWithoutCold_EdgesFirst_MiddleAlwaysClear()
        {
            for (var pattern = 0.0; pattern <= 1.0; pattern += 0.25)
            {
                Assert.AreEqual(0.0, MarkChillCurve.FrostCover(0.0, pattern, 0.0), "no cold, no frost, even at the edge");
                Assert.AreEqual(0.0, MarkChillCurve.FrostCover(1.0, pattern, 1.0), "the middle of the screen stays clear");
            }

            Assert.AreEqual(1.0, MarkChillCurve.FrostCover(0.0, 0.5, 1.0), 1e-9, "the edge is frosted at full cold");
            // Half cold: the edge has frost that a point further in hasn't yet.
            Assert.Greater(MarkChillCurve.FrostCover(0.05, 0.3, 0.5), MarkChillCurve.FrostCover(0.3, 0.3, 0.5));
            // It creeps: more cold, more frost at the same point.
            Assert.GreaterOrEqual(MarkChillCurve.FrostCover(0.2, 0.3, 0.9), MarkChillCurve.FrostCover(0.2, 0.3, 0.6));
        }

        [Test]
        public void Shimmer_IsSlow_AndInRange()
        {
            var previous = MarkChillCurve.Shimmer(0.0);
            for (var t = 0.0; t < 60.0; t += 1.0 / 30.0)
            {
                var s = MarkChillCurve.Shimmer(t);
                Assert.That(s, Is.InRange(0.0, 1.0));
                Assert.Less(Math.Abs(s - previous), 0.06, "slow, not a flicker");
                previous = s;
            }
        }

        // ---- The generated sounds ----

        [TestCase(SoundSynth.Blast)]
        [TestCase(SoundSynth.Rockfall)]
        [TestCase(SoundSynth.ColdRush)]
        [TestCase(SoundSynth.ColdRelease)]
        public void Sound_IsTheRightLength_LoudEnough_AndNeverClips(string name)
        {
            var samples = SoundSynth.Make(name);
            Assert.AreEqual((int)(SoundSynth.Seconds(name) * SoundSynth.SampleRate), samples.Length);
            var peak = samples.Max(s => Math.Abs(s));
            Assert.LessOrEqual(peak, 1f);
            Assert.Greater(peak, 0.5f);
            Assert.IsFalse(samples.Any(float.IsNaN));
            CollectionAssert.AreEqual(samples, SoundSynth.Make(name), "the same every time");
        }

        [Test]
        public void Sound_UnknownName_IsNothing()
        {
            Assert.IsNull(SoundSynth.Make("no-such-sound"));
            Assert.AreEqual(0.0, SoundSynth.Seconds("no-such-sound"));
        }

        [Test]
        public void Blast_HitsHard_AndRumblesAway()
        {
            var samples = SoundSynth.Make(SoundSynth.Blast);
            var start = Rms(samples, 0.0, 0.5);
            var tail = Rms(samples, 4.0, 5.0);
            Assert.Greater(start, tail * 3.0, "loudest at the hit");
            Assert.Greater(tail, 0.0, "still rumbling at the end");
            Assert.Greater(Rms(samples, 1.5, 2.5), 0.01, "rock still falling after the boom");
        }

        [Test]
        public void ColdRush_Swells_AndReleaseFades()
        {
            var rush = SoundSynth.Make(SoundSynth.ColdRush);
            Assert.Greater(Rms(rush, 2.0, 2.6), Rms(rush, 0.0, 0.6) * 3.0, "it swells in");
            var release = SoundSynth.Make(SoundSynth.ColdRelease);
            Assert.Greater(Rms(release, 0.1, 0.4), Rms(release, 1.2, 1.6) * 3.0, "it lets go");
        }

        private static double Rms(float[] samples, double from, double to)
        {
            var a = (int)(from * SoundSynth.SampleRate);
            var b = Math.Min(samples.Length, (int)(to * SoundSynth.SampleRate));
            var sum = 0.0;
            for (var i = a; i < b; i++)
            {
                sum += samples[i] * samples[i];
            }

            return Math.Sqrt(sum / Math.Max(1, b - a));
        }
    }
}
