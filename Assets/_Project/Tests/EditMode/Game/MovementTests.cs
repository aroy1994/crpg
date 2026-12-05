using System;
using System.Linq;
using Crpg.Game.Movement;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    public class MovementTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void Feet_DefaultIsFivePerUnit()
        {
            var feet = new FeetConversion();

            Assert.AreEqual(25f, feet.ToFeet(5f), Tolerance);
            Assert.AreEqual(6f, feet.ToUnits(30f), Tolerance);
            Assert.AreEqual("35 ft", feet.Describe(34.6f));
        }

        [Test]
        public void Feet_ScaleIsOneSetting()
        {
            Assert.AreEqual(30f, new FeetConversion(3f).ToFeet(10f), Tolerance);
            Assert.Throws<ArgumentOutOfRangeException>(() => new FeetConversion(0f));
        }

        [Test]
        public void PathLength_AddsEachLeg()
        {
            var corners = new[] { new GroundPoint(0f, 0f), new GroundPoint(3f, 4f), new GroundPoint(3f, 10f) };

            Assert.AreEqual((5f + 6f) * 5f, new FeetConversion().PathLengthFeet(corners), Tolerance);
            Assert.AreEqual(0f, new FeetConversion().PathLengthFeet(new[] { new GroundPoint(1f, 1f) }));
        }

        [Test]
        public void Formation_LeaderOnTarget_OthersInPairsBehind()
        {
            var offsets = Formation.LocalOffsets(4, 2f);

            AssertPoint(0f, 0f, offsets[0]);
            AssertPoint(-1f, -2f, offsets[1]);
            AssertPoint(1f, -2f, offsets[2]);
            AssertPoint(-1f, -4f, offsets[3]);
        }

        [Test]
        public void Formation_NoTwoMembersShareASpot()
        {
            var offsets = Formation.LocalOffsets(6, 1.5f);

            for (var i = 0; i < offsets.Count; i++)
            {
                for (var j = i + 1; j < offsets.Count; j++)
                {
                    Assert.GreaterOrEqual(GroundPoint.Distance(offsets[i], offsets[j]), 1.5f - Tolerance, $"slots {i} and {j}");
                }
            }
        }

        [Test]
        public void Formation_TurnsToFaceTheHeading()
        {
            var behind = new GroundPoint(0f, -2f);
            var right = new GroundPoint(1f, 0f);
            var east = new GroundPoint(5f, 0f);

            AssertPoint(-2f, 0f, Formation.Rotate(behind, east));
            AssertPoint(0f, -1f, Formation.Rotate(right, east));
            AssertPoint(0f, -2f, Formation.Rotate(behind, new GroundPoint(0f, 0f)));
        }

        [Test]
        public void Formation_PlaceAroundTarget()
        {
            var places = Formation.Place(new GroundPoint(10f, 10f), new GroundPoint(0f, -1f), 2, 2f);

            AssertPoint(10f, 10f, places[0]);
            AssertPoint(11f, 12f, places[1]);
        }

        [Test]
        public void Selection_StartsWithLeader_AndClickSelectsOne()
        {
            var selection = new PartySelection(4);
            Assert.IsTrue(selection.IsOnlyLeader);

            selection.SelectOnly(2);

            CollectionAssert.AreEqual(new[] { 2 }, selection.Selected);
            Assert.IsFalse(selection.IsOnlyLeader);
            Assert.AreEqual(2, selection.Primary);
        }

        [Test]
        public void Selection_ShiftToggles_ButNeverEmpties()
        {
            var selection = new PartySelection(4);

            selection.Toggle(3);
            CollectionAssert.AreEqual(new[] { 0, 3 }, selection.Selected);
            selection.Toggle(0);
            CollectionAssert.AreEqual(new[] { 3 }, selection.Selected);
            selection.Toggle(3);
            CollectionAssert.AreEqual(new[] { 3 }, selection.Selected, "The last selected member stays selected.");
        }

        [Test]
        public void Selection_Box_ReplacesOrAdds_AndIgnoresEmptyBoxes()
        {
            var selection = new PartySelection(4);

            selection.SelectBox(new[] { 1, 2 }, additive: false);
            CollectionAssert.AreEqual(new[] { 1, 2 }, selection.Selected);
            selection.SelectBox(new[] { 3 }, additive: true);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, selection.Selected);
            selection.SelectBox(Enumerable.Empty<int>(), additive: false);
            Assert.AreEqual(3, selection.Count);
            Assert.Throws<ArgumentOutOfRangeException>(() => selection.SelectOnly(4));
        }

        private static void AssertPoint(float x, float z, GroundPoint actual)
        {
            Assert.AreEqual(x, actual.X, Tolerance, $"x of {actual}");
            Assert.AreEqual(z, actual.Z, Tolerance, $"z of {actual}");
        }
    }
}
