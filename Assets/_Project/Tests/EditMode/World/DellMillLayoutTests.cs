using System.Linq;
using Crpg.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Crpg.Tests.EditMode.World
{
    /// <summary>
    /// PT-3 #4 (owner playtest, 19 Dec): the Dell mill and the Dell footbridge no longer sit in one spot. The mill stands
    /// on its own race (a channel off the Silverrun and back into it), its wheel in the race's water, and the footbridge
    /// spans the river well away from both. Checked on the builder's layout (no scene needed).
    /// </summary>
    public class DellMillLayoutTests
    {
        [Test]
        public void TheMillAndTheFootbridge_AreAtLeast15mApart()
        {
            var bridge = GreyboxBuilder.DellFootbridgePosition;
            Assert.That(Vector2.Distance(GreyboxBuilder.DellMillPosition, bridge), Is.GreaterThanOrEqualTo(15f), "the mill");
            Assert.That(Vector2.Distance(GreyboxBuilder.DellMillWheelPosition, bridge), Is.GreaterThanOrEqualTo(15f), "the wheel");
            Assert.That(Vector2.Distance(GreyboxBuilder.DellMillDoorPosition, bridge), Is.GreaterThanOrEqualTo(15f), "the bakehouse door");

            // The race's two mouths on the river are well clear of the bridge too (it was 6 m from FF-0's race mouth).
            var race = GreyboxBuilder.MillRaceLine;
            Assert.That(Vector2.Distance(race.First(), bridge), Is.GreaterThanOrEqualTo(10f), "the race's head");
            Assert.That(Vector2.Distance(race.Last(), bridge), Is.GreaterThanOrEqualTo(10f), "the race's tail");
        }

        [Test]
        public void TheFootbridge_SpansTheRiver()
        {
            var at = GreyboxBuilder.DellFootbridgePosition;
            var halfWidth = GreyboxBuilder.SilverrunHalfWidth;
            Assert.That(GreyboxBuilder.DistanceToSilverrun(at), Is.LessThan(halfWidth * 0.5f), "the bridge's middle is over the water");

            // Its two ends (it runs along its yaw) land on the banks, past the water on each side.
            var along = (Vector2)(Quaternion.Euler(0f, 0f, -GreyboxBuilder.DellFootbridgeYaw) * Vector2.up);
            var half = GreyboxBuilder.DellFootbridgeSpan / 2f;
            foreach (var end in new[] { at + (along * half), at - (along * half) })
            {
                Assert.That(GreyboxBuilder.DistanceToSilverrun(end), Is.GreaterThan(halfWidth + 1f), $"the bridge end at {end} is on the bank");
            }

            // The river runs across the bridge, not along it.
            var downstream = new Vector2(at.x, at.y - 2f);
            var acrossTheBridge = Mathf.Abs(Vector2.Dot(along, Vector2.up));
            Assert.That(acrossTheBridge, Is.LessThan(0.3f), "the bridge crosses the river square (the river runs north-south here)");
            Assert.That(GreyboxBuilder.DistanceToSilverrun(downstream), Is.LessThan(halfWidth), "the river carries on past the bridge");
        }

        [Test]
        public void TheRace_TurnsOffTheRiver_PassesTheWheel_AndGoesBack()
        {
            var race = GreyboxBuilder.MillRaceLine;
            Assert.That(GreyboxBuilder.DistanceToSilverrun(race.First()), Is.LessThan(0.5f), "the race turns off the Silverrun");
            Assert.That(GreyboxBuilder.DistanceToSilverrun(race.Last()), Is.LessThan(0.5f), "and goes back into it");

            // The wheel stands in the race (its axle across it), and the race is straight for the wheel's 5 m.
            var wheel = GreyboxBuilder.DellMillWheelPosition;
            Assert.That(GreyboxBuilder.DistanceToMillRace(wheel), Is.LessThan(0.2f), "the wheel is in the race");
            foreach (var reach in new[] { -2.6f, 2.6f })
            {
                Assert.That(GreyboxBuilder.DistanceToMillRace(wheel + new Vector2(0f, reach)), Is.LessThan(0.2f), "the race runs straight past the wheel's rim");
            }

            // The mill itself stands on dry ground beside the race, not in it.
            Assert.That(GreyboxBuilder.DistanceToMillRace(GreyboxBuilder.DellMillPosition), Is.GreaterThan(GreyboxBuilder.MillRaceWidth + 2f));
            Assert.That(GreyboxBuilder.DistanceToSilverrun(GreyboxBuilder.DellMillPosition), Is.GreaterThan(10f), "the mill isn't on the river");
        }

        [Test]
        public void TheWater_IsAtASaneLevel_NotFloatingOrBuried()
        {
            // The race's water stands at the river's level (it comes off the river and goes back into it)...
            var race = GreyboxBuilder.MillRaceSurface;
            Assert.That(Mathf.Abs(race - GreyboxBuilder.SilverrunSurfaceAtFootbridge), Is.LessThan(0.1f), "the race's water is level with the river");

            // ...below the yard at the mill door (no water floating over the ground)...
            var yard = GreyboxBuilder.DellGroundHeight(GreyboxBuilder.DellMillDoorPosition);
            Assert.That(yard - race, Is.InRange(0.6f, 2f), "the race's water lies down in its cut, below the yard");

            // ...and above the race's bed at the wheel (not buried under the ground).
            var bed = GreyboxBuilder.DellGroundHeight(GreyboxBuilder.DellMillWheelPosition);
            Assert.That(race - bed, Is.InRange(0.2f, 0.8f), "there is water over the race's bed at the wheel");
        }
    }
}
