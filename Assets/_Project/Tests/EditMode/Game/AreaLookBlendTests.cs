using System.Linq;
using Crpg.Game.Exploration;
using Crpg.Game.Party;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>CC-2: the arithmetic of area looks: time-of-day weights, mixing rows of numbers, stacked volumes, area fades.</summary>
    public class AreaLookBlendTests
    {
        private static long At(int hour, int minute = 0) => (2 * PartyClock.MinutesPerDay) + (hour * 60) + minute;

        [TestCase(12, 0, 1f, 0f, 0f, TestName = "Noon is all day")]
        [TestCase(1, 0, 0f, 0f, 1f, TestName = "One at night is all night")]
        [TestCase(19, 30, 0f, 1f, 0f, TestName = "Mid-dusk is all dusk")]
        [TestCase(6, 0, 0f, 1f, 0f, TestName = "Mid-dawn shows the dusk look")]
        [TestCase(18, 45, 0.375f, 0.5f, 0.125f, TestName = "Early dusk is mostly day turning to dusk")]
        [TestCase(20, 15, 0.125f, 0.5f, 0.375f, TestName = "Late dusk is mostly night")]
        public void TimeWeights_FollowTheClock(int hour, int minute, float day, float dusk, float night)
        {
            var weights = AreaLookBlend.TimeWeights(At(hour, minute));
            Assert.AreEqual(day, weights[(int)LookTime.Day], 0.001f, "day");
            Assert.AreEqual(dusk, weights[(int)LookTime.Dusk], 0.001f, "dusk");
            Assert.AreEqual(night, weights[(int)LookTime.Night], 0.001f, "night");
        }

        [Test]
        public void TimeWeights_AlwaysAddUpToOne()
        {
            for (var minute = 0; minute < PartyClock.MinutesPerDay; minute += 7)
            {
                var weights = AreaLookBlend.TimeWeights(minute);
                Assert.AreEqual(1f, weights.Sum(), 0.0001f, $"minute {minute}");
                Assert.IsTrue(weights.All(w => w >= 0f), $"minute {minute}");
            }
        }

        [Test]
        public void TimeWeights_MoveSmoothlyThroughTheDay()
        {
            // No jump anywhere on the clock, midnight included: dawn (the shortest change, two hours) moves a weight
            // by at most 0.025 a minute.
            var before = AreaLookBlend.TimeWeights(-1);
            for (var minute = 0; minute <= PartyClock.MinutesPerDay; minute++)
            {
                var now = AreaLookBlend.TimeWeights(minute);
                for (var i = 0; i < 3; i++)
                {
                    Assert.Less(System.Math.Abs(now[i] - before[i]), 0.03f, $"minute {minute}, weight {i}");
                }

                before = now;
            }
        }

        [TestCase(LookTime.Day)]
        [TestCase(LookTime.Dusk)]
        [TestCase(LookTime.Night)]
        public void AHeldTime_IsWhatItsClockHourShows(LookTime time)
        {
            var held = AreaLookBlend.TimeWeights(time);
            var clock = AreaLookBlend.TimeWeights(AreaLookBlend.ClockMinutesFor(time));
            CollectionAssert.AreEqual(held, clock);
            Assert.AreEqual(time != LookTime.Day, TimeOfDay.LampsLit(AreaLookBlend.ClockMinutesFor(time)), "lamps burn at dusk and at night");
        }

        [Test]
        public void Mix_IsTheWeightedSum()
        {
            var rows = new[] { new[] { 1f, 10f, 0f }, new[] { 3f, 20f, 1f }, null };
            CollectionAssert.AreEqual(new[] { 1.5f, 12.5f, 0.25f }, AreaLookBlend.Mix(rows, new[] { 0.75f, 0.25f, 0f }));
            CollectionAssert.AreEqual(rows[1], AreaLookBlend.Mix(rows, new[] { 0f, 1f, 0f }), "all of one row is that row");
            Assert.IsNull(AreaLookBlend.Mix(rows, new[] { 0f, 0f, 1f }), "nothing to mix");
            Assert.Throws<System.ArgumentException>(() => AreaLookBlend.Mix(rows, new[] { 1f }));
            Assert.Throws<System.ArgumentException>(() => AreaLookBlend.Mix(new[] { new[] { 1f }, new[] { 1f, 2f } }, new[] { 0.5f, 0.5f }));
        }

        [Test]
        public void Mix_OfDayAndNightAtDusk_LiesBetweenThem()
        {
            // A sun of 1.45 by day, 1.3 at dusk and 0.72 by night, at a quarter to seven in the evening.
            var rows = new[] { new[] { 1.45f }, new[] { 1.3f }, new[] { 0.72f } };
            var mixed = AreaLookBlend.Mix(rows, AreaLookBlend.TimeWeights(At(18, 45)))[0];
            Assert.AreEqual((1.45f * 0.375f) + (1.3f * 0.5f) + (0.72f * 0.125f), mixed, 0.0001f);
            Assert.Less(mixed, 1.45f);
            Assert.Greater(mixed, 0.72f);
        }

        /// <summary>What a stack of volumes shows: each laid over the result below by its weight.</summary>
        private static float Stacked(float[] values, float[] stackWeights, float below = -99f)
        {
            var shown = below;
            for (var i = 0; i < values.Length; i++)
            {
                shown += (values[i] - shown) * stackWeights[i];
            }

            return shown;
        }

        [TestCase(1f, 0f, 0f)]
        [TestCase(0f, 1f, 0f)]
        [TestCase(0.5f, 0.5f, 0f)]
        [TestCase(0.2f, 0.3f, 0.5f)]
        [TestCase(0f, 0.25f, 0.75f)]
        [TestCase(0.6f, 0f, 0.4f)]
        public void StackWeights_ShowEachVolumeByItsShare(float a, float b, float c)
        {
            var shares = new[] { a, b, c };
            var values = new[] { 10f, 20f, 40f };
            var stack = AreaLookBlend.StackWeights(shares);
            Assert.AreEqual((10f * a) + (20f * b) + (40f * c), Stacked(values, stack), 0.001f, "whatever lay below is covered completely");
            for (var i = 0; i < 3; i++)
            {
                Assert.AreEqual(shares[i] <= 0f, stack[i] <= 0f, $"volume {i}: off exactly when it has no share");
            }
        }

        [Test]
        public void StackWeights_OfNothing_AreAllZero()
        {
            CollectionAssert.AreEqual(new[] { 0f, 0f }, AreaLookBlend.StackWeights(new[] { 0f, 0f }));
        }

        [Test]
        public void Ease_StartsAndEndsGently()
        {
            Assert.AreEqual(0f, AreaLookBlend.Ease(0f));
            Assert.AreEqual(1f, AreaLookBlend.Ease(1f));
            Assert.AreEqual(0.5f, AreaLookBlend.Ease(0.5f), 0.0001f);
            Assert.Less(AreaLookBlend.Ease(0.1f), 0.1f);
            Assert.Greater(AreaLookBlend.Ease(0.9f), 0.9f);
            Assert.AreEqual(0f, AreaLookBlend.Ease(-3f));
            Assert.AreEqual(1f, AreaLookBlend.Ease(3f));
        }

        [Test]
        public void ATransition_StartsOnOneLook()
        {
            var transition = new AreaLookTransition(2);
            CollectionAssert.AreEqual(new[] { 1f, 0f }, transition.Shares);
            Assert.IsFalse(transition.Blending);
            transition.Step(1f, 2.5f);
            CollectionAssert.AreEqual(new[] { 1f, 0f }, transition.Shares, "nothing to fade");
            transition.GoTo(0);
            Assert.IsFalse(transition.Blending, "going where you are changes nothing");
        }

        [Test]
        public void ATransition_FadesOverTheBlendTime()
        {
            var transition = new AreaLookTransition(2);
            transition.GoTo(1);
            Assert.IsTrue(transition.Blending);
            CollectionAssert.AreEqual(new[] { 1f, 0f }, transition.Shares, "the fade starts from what shows");

            transition.Step(1.25f, 2.5f);
            Assert.AreEqual(0.5f, transition.Shares[0], 0.0001f);
            Assert.AreEqual(0.5f, transition.Shares[1], 0.0001f);

            var last = 0.5f;
            for (var i = 0; i < 5; i++)
            {
                transition.Step(0.2f, 2.5f);
                Assert.Greater(transition.Shares[1], last, "the new look only ever grows");
                Assert.AreEqual(1f, transition.Shares.Sum(), 0.0001f);
                last = transition.Shares[1];
            }

            transition.Step(5f, 2.5f);
            CollectionAssert.AreEqual(new[] { 0f, 1f }, transition.Shares);
            Assert.IsFalse(transition.Blending);
            Assert.AreEqual(1, transition.Target);
        }

        [Test]
        public void ATransition_TurnedBackHalfWay_FadesFromTheMixOnScreen()
        {
            var transition = new AreaLookTransition(2);
            transition.GoTo(1);
            transition.Step(1.25f, 2.5f);
            transition.GoTo(0);
            CollectionAssert.AreEqual(new[] { 0.5f, 0.5f }, transition.Shares.Select(s => (float)System.Math.Round(s, 4)).ToArray(), "no jump when the party turns back");
            transition.Step(1.25f, 2.5f);
            Assert.AreEqual(0.75f, transition.Shares[0], 0.0001f);
            transition.Step(1.25f, 2.5f);
            CollectionAssert.AreEqual(new[] { 1f, 0f }, transition.Shares);
        }

        [Test]
        public void ATransition_ThroughThreeLooks_KeepsEveryShareInStep()
        {
            var transition = new AreaLookTransition(3);
            transition.GoTo(1);
            transition.Step(1.25f, 2.5f);
            transition.GoTo(2);
            transition.Step(1.25f, 2.5f);
            var shares = transition.Shares;
            Assert.AreEqual(0.25f, shares[0], 0.0001f);
            Assert.AreEqual(0.25f, shares[1], 0.0001f);
            Assert.AreEqual(0.5f, shares[2], 0.0001f);
        }

        [Test]
        public void ATransition_SnapsWithoutAFade_AndAZeroBlendTimeIsInstant()
        {
            var transition = new AreaLookTransition(3, 2);
            CollectionAssert.AreEqual(new[] { 0f, 0f, 1f }, transition.Shares);
            transition.Snap(1);
            CollectionAssert.AreEqual(new[] { 0f, 1f, 0f }, transition.Shares);
            Assert.IsFalse(transition.Blending);

            transition.GoTo(0);
            transition.Step(0.01f, 0f);
            CollectionAssert.AreEqual(new[] { 1f, 0f, 0f }, transition.Shares);
        }

        [Test]
        public void ATransition_RefusesALookThatIsNotThere()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new AreaLookTransition(0));
            var transition = new AreaLookTransition(2);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => transition.GoTo(2));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => transition.Snap(-1));
        }
    }
}
