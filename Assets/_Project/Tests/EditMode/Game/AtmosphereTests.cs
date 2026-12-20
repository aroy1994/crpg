using System;
using System.Linq;
using Crpg.Game.Exploration;
using Crpg.Game.Party;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>QB-5: the air over the area looks: when the morning mist lies, and what mist, overcast and rain do to a look.</summary>
    public class AtmosphereTests
    {
        private static long At(int hour, int minute = 0) => (3 * PartyClock.MinutesPerDay) + (hour * 60) + minute;

        /// <summary>A look's row (AreaLookLight.ToRow order): key 1.4, shadow 0.8, fog colour 0.5 grey from 20 to 200 m, exposure 0.2.</summary>
        private static float[] Row()
        {
            var row = new float[26];
            row[Atmosphere.KeyIntensity] = 1.4f;
            row[Atmosphere.Shadow] = 0.8f;
            row[Atmosphere.FogR] = 0.5f;
            row[Atmosphere.FogG] = 0.5f;
            row[Atmosphere.FogB] = 0.5f;
            row[Atmosphere.FogStart] = 20f;
            row[Atmosphere.FogEnd] = 200f;
            row[Atmosphere.Exposure] = 0.2f;
            row[25] = 0.3f;
            return row;
        }

        [TestCase(3, 0, 0f, TestName = "No mist at three in the morning")]
        [TestCase(5, 0, 0.5f, TestName = "The mist is rising at five")]
        [TestCase(6, 30, 1f, TestName = "Thickest at half past six")]
        [TestCase(8, 45, 0.5f, TestName = "Thinning at a quarter to nine")]
        [TestCase(12, 0, 0f, TestName = "None at noon")]
        [TestCase(19, 30, 0f, TestName = "None at dusk")]
        [TestCase(1, 0, 0f, TestName = "None at one in the morning")]
        public void MorningMist_LiesInTheEarlyMorningOnly(int hour, int minute, float expected)
        {
            Assert.AreEqual(expected, Atmosphere.MorningMist(At(hour, minute)), 0.001f);
        }

        [Test]
        public void MorningMist_StaysBetweenZeroAndOne_AndHasNoJumps()
        {
            var last = Atmosphere.MorningMist(0);
            for (var minute = 1; minute < PartyClock.MinutesPerDay; minute++)
            {
                var mist = Atmosphere.MorningMist(minute);
                Assert.That(mist, Is.InRange(0f, 1f), $"minute {minute}");
                Assert.Less(Math.Abs(mist - last), 0.02f, $"a jump at minute {minute}");
                last = mist;
            }
        }

        [Test]
        public void Weights_MistOnlyWhereTheLookFollowsTheClock()
        {
            var town = Atmosphere.Weights(1f, At(6, 30), 0f, 0f);
            var mine = Atmosphere.Weights(0f, At(6, 30), 0f, 0f);
            Assert.AreEqual(1f, town[0], 0.001f, "the town at dawn");
            Assert.AreEqual(0f, mine[0], 0.001f, "the mine has no morning");
            Assert.AreEqual(0.5f, Atmosphere.Weights(0.5f, At(6, 30), 0f, 0f)[0], 0.001f, "half way through a change of area");
        }

        [Test]
        public void Weights_RainTakesOverFromOvercast_AndBothThinTheMist()
        {
            var grey = Atmosphere.Weights(1f, At(12), 1f, 0f);
            Assert.AreEqual(new[] { 0f, 1f, 0f }, grey, "a grey noon");
            var wet = Atmosphere.Weights(1f, At(12), 1f, 1f);
            Assert.AreEqual(new[] { 0f, 0f, 1f }, wet, "rain is its own layer, not rain on overcast");
            var mistyGrey = Atmosphere.Weights(1f, At(6, 30), 1f, 0f);
            Assert.AreEqual(0.5f, mistyGrey[0], 0.001f, "cloud halves the mist");
            Assert.AreEqual(0f, Atmosphere.Weights(1f, At(6, 30), 1f, 1f)[0], 0.001f, "rain clears it");
        }

        [Test]
        public void Apply_AtNoWeight_ChangesNothing()
        {
            var row = Row();
            Assert.AreEqual(row, Atmosphere.ApplyAll(row, new[] { 0f, 0f, 0f }));
            Assert.AreEqual(row, Atmosphere.Apply(row, Atmosphere.Rain, 0f));
        }

        [Test]
        public void Apply_TheMistBringsTheFogInAndSoftensTheShadows()
        {
            var row = Row();
            var misty = Atmosphere.Apply(row, Atmosphere.Mist, 1f);
            Assert.Less(misty[Atmosphere.FogStart], row[Atmosphere.FogStart], "closer");
            Assert.Less(misty[Atmosphere.FogEnd], row[Atmosphere.FogEnd], "thicker");
            Assert.Less(misty[Atmosphere.Shadow], row[Atmosphere.Shadow], "softer shadows");
            Assert.Less(misty[Atmosphere.KeyIntensity], row[Atmosphere.KeyIntensity], "a weaker sun");
            Assert.Greater(misty[Atmosphere.FogB], misty[Atmosphere.FogR], "cool, pale air");
            Assert.AreEqual(row[25], misty[25], "numbers the air doesn't touch are left alone");
            Assert.AreEqual(0.5f, row[Atmosphere.FogR], "the look's own row is not changed");
        }

        [Test]
        public void Apply_HalfWeight_IsHalfWay()
        {
            var row = Row();
            var full = Atmosphere.Apply(row, Atmosphere.Overcast, 1f);
            var half = Atmosphere.Apply(row, Atmosphere.Overcast, 0.5f);
            Assert.AreEqual((row[Atmosphere.FogG] + full[Atmosphere.FogG]) / 2f, half[Atmosphere.FogG], 0.001f);
            Assert.AreEqual((row[Atmosphere.FogStart] + full[Atmosphere.FogStart]) / 2f, half[Atmosphere.FogStart], 0.001f);
        }

        [Test]
        public void Apply_TheFogNeverBecomesAWall_AndThePartyStaysClear()
        {
            var row = Row();
            row[Atmosphere.FogStart] = 14f;
            row[Atmosphere.FogEnd] = 20f;
            var all = Atmosphere.ApplyAll(row, new[] { 1f, 1f, 1f });
            Assert.GreaterOrEqual(all[Atmosphere.FogEnd] - all[Atmosphere.FogStart], 10f);
            foreach (var layer in Atmosphere.Layers)
            {
                // The camera is 8 m (closest zoom) to 40 m from the party; at the usual 20 m, a look's fog that starts at
                // 14 m or more must still start at 6 m or more under any one layer, so the party never vanishes.
                Assert.GreaterOrEqual(14f * layer.FogStartScale, 6f, layer.Name);
                Assert.That(layer.FogColourShare, Is.InRange(0f, 1f), layer.Name);
            }
        }

        [Test]
        public void Rows_AreTheAreaLookRow()
        {
            // The indices must match AreaLookLight.ToRow (Crpg.Unity, reached by name: this assembly doesn't reference it).
            var type = Type.GetType("Crpg.Unity.Art.AreaLookLight, Crpg.Unity");
            Assert.IsNotNull(type, "AreaLookLight");
            var light = Activator.CreateInstance(type);
            type.GetField("KeyIntensity").SetValue(light, 1.23f);
            type.GetField("ShadowStrength").SetValue(light, 0.45f);
            type.GetField("FogStart").SetValue(light, 17f);
            type.GetField("FogEnd").SetValue(light, 171f);
            type.GetField("Exposure").SetValue(light, 0.33f);
            type.GetField("FogColor").SetValue(light, new UnityEngine.Color(0.1f, 0.2f, 0.3f));
            var row = (float[])type.GetMethod("ToRow").Invoke(light, null);
            Assert.GreaterOrEqual(row.Length, Atmosphere.MinRowLength);
            Assert.AreEqual(1.23f, row[Atmosphere.KeyIntensity], 0.0001f);
            Assert.AreEqual(0.45f, row[Atmosphere.Shadow], 0.0001f);
            Assert.AreEqual(17f, row[Atmosphere.FogStart], 0.0001f);
            Assert.AreEqual(171f, row[Atmosphere.FogEnd], 0.0001f);
            Assert.AreEqual(0.33f, row[Atmosphere.Exposure], 0.0001f);
            Assert.AreEqual(new[] { 0.1f, 0.2f, 0.3f }, new[] { row[Atmosphere.FogR], row[Atmosphere.FogG], row[Atmosphere.FogB] }.Select(v => (float)Math.Round(v, 3)).ToArray());
        }
    }
}
