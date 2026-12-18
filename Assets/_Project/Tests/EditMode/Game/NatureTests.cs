using System.Linq;
using Crpg.Data;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>FF-1: the moon follows the calendar, the sun crosses the sky by the clock, wind, mist and frost.</summary>
    public class NatureTests
    {
        private static NatureSettingsData Settings => Nature.Settings(TestContent.Loaded.Registry);

        private static long At(int day, double hour) => ((day - 1) * 24 * 60) + (long)(hour * 60);

        [Test]
        public void TheSettings_AreInData()
        {
            var registry = TestContent.Loaded.Registry;
            var fromData = registry.OfType<SettingsData>().Select(s => s.WorldLife?.Nature).FirstOrDefault(n => n != null);
            Assert.IsNotNull(fromData);
            Assert.IsEmpty(fromData.Check().ToList());
            Assert.AreEqual(4, fromData.WindByWeather.Count);
            Assert.IsTrue(fromData.AnimalHours.ContainsKey("owl"));
        }

        [Test]
        public void TheMoon_IsFullOnItsDay_AndNewHalfACycleLater()
        {
            var s = Settings;
            Assert.AreEqual(1.0, Nature.MoonLit(Nature.MoonPhase(s.FullMoonDay, s)), 1e-6);
            var newDay = s.FullMoonDay + 15;
            Assert.Less(Nature.MoonLit(Nature.MoonPhase(newDay, s)), 0.02);
            Assert.AreEqual(s.NewMoonLight, Nature.Moonlight(newDay, s), 0.02);
            Assert.AreEqual(1.0, Nature.Moonlight(s.FullMoonDay, s), 1e-6);
            // The cycle comes round again.
            Assert.AreEqual(Nature.MoonPhase(1, s), Nature.MoonPhase(1 + 59, s), 0.02);
        }

        [Test]
        public void TheSun_RisesHighAtNoon_AndSwingsFromEastToWest()
        {
            var s = Settings;
            var noon = (s.SunriseHour + s.SunsetHour) / 2;
            Assert.AreEqual(1.0, Nature.SunHeight(At(1, noon), s), 1e-3);
            Assert.AreEqual(0.0, Nature.SunHeight(At(1, s.SunriseHour), s), 1e-6);
            Assert.Less(Nature.SunHeight(At(1, 1), s), 0);
            var morning = Nature.SunAngles(At(1, s.SunriseHour + 0.5), 50, -55, s);
            var midday = Nature.SunAngles(At(1, noon), 50, -55, s);
            var evening = Nature.SunAngles(At(1, s.SunsetHour - 0.5), 50, -55, s);
            Assert.AreEqual(50, midday.Pitch, 0.1);
            Assert.AreEqual(-55, midday.Yaw, 0.5);
            Assert.Less(morning.Pitch, 30);
            Assert.Less(morning.Yaw, midday.Yaw);
            Assert.Greater(evening.Yaw, midday.Yaw);
            Assert.GreaterOrEqual(morning.Pitch, s.LowSunPitch);
            // At night the moon keeps the look's own angle.
            Assert.AreEqual((50.0, -55.0), Nature.SunAngles(At(1, 1), 50, -55, s));
        }

        [Test]
        public void TheWind_IsStrongerInRain_AndGusts()
        {
            var s = Settings;
            var calm = Enumerable.Range(0, 60).Select(t => Nature.Wind(WeatherKind.Fog, t, s)).Max();
            var rain = Enumerable.Range(0, 60).Select(t => Nature.Wind(WeatherKind.Rain, t, s)).ToList();
            Assert.Less(calm, rain.Min() + 0.01);
            Assert.Greater(rain.Max() - rain.Min(), 0.05, "gusts come and go");
            Assert.That(Nature.WindBearing(0, s), Is.EqualTo(s.WindBearing).Within(0.01));
        }

        [Test]
        public void Mist_LiesInTheMorning_AndFrost_OnlyLaterInTheStory()
        {
            var s = Settings;
            Assert.Greater(Nature.Mist(At(1, 7), WeatherKind.Clear, s), 0.3);
            Assert.AreEqual(0, Nature.Mist(At(1, 13), WeatherKind.Clear, s));
            Assert.AreEqual(0, Nature.Mist(At(1, 22), WeatherKind.Fog, s));
            Assert.AreEqual(0, Nature.Frost(1, At(1, 6), WeatherKind.Clear, s), "the story starts before the frosts");
            Assert.Greater(Nature.Frost(s.FrostFromDay, At(s.FrostFromDay, 6), WeatherKind.Clear, s), 0.9);
            Assert.AreEqual(0, Nature.Frost(s.FrostFromDay, At(s.FrostFromDay, 12), WeatherKind.Clear, s));
            Assert.AreEqual(0, Nature.Frost(s.FrostFromDay, At(s.FrostFromDay, 6), WeatherKind.Rain, s));
        }

        [Test]
        public void Animals_KeepTheirHours()
        {
            var s = Settings;
            Assert.IsTrue(Nature.AnimalAbout("owl", At(1, 23), s));
            Assert.IsTrue(Nature.AnimalAbout("owl", At(1, 3), s));
            Assert.IsFalse(Nature.AnimalAbout("owl", At(1, 12), s));
            Assert.IsTrue(Nature.AnimalAbout("crow", At(1, 12), s));
            Assert.IsFalse(Nature.AnimalAbout("crow", At(1, 23), s));
            Assert.IsTrue(Nature.AnimalAbout("dog", At(1, 3), s), "kinds with no hours are always about");
        }

        [Test]
        public void Windows_LightAsHouseholdsComeHome_AndGoDarkAtBedtime()
        {
            var houses = new[] { "Cottage Window", "Mill Window", "Shack 1 Window", "Shack 2 Window", "Assay House Window", "Shack 5 Window" };
            Assert.IsFalse(houses.Any(h => Nature.WindowLit(h, At(1, 12))), "no lamps at noon");
            var early = houses.Count(h => Nature.WindowLit(h, At(1, 18.1)));
            var later = houses.Count(h => Nature.WindowLit(h, At(1, 20.6)));
            Assert.Less(early, later, "more windows light as the evening goes on");
            Assert.AreEqual(houses.Length, later);
            Assert.AreEqual(0, houses.Count(h => Nature.WindowLit(h, At(1, 2))), "all abed at two in the morning");
            Assert.IsTrue(Nature.WindowLit("Lucky Strike Window", At(1, 0.5)), "the tavern keeps late hours");
            Assert.IsTrue(Nature.WindowLit("Chapel Glow", At(1, 2)));
            Assert.IsTrue(Nature.WindowLit("Street Lamp", At(1, 2)), "lamps burn all night");
            Assert.AreEqual(Nature.WindowLit("Cottage Window", At(1, 19)), Nature.WindowLit("Cottage Glow", At(1, 19)), "a house's glow keeps its windows' hours");
        }

        [Test]
        public void TreesTurn_InAMixOfColours_StablePerTree()
        {
            var s = Settings;
            var colours = Enumerable.Range(0, 300).Select(i => Nature.LeafColour(i, s)).ToList();
            for (var c = 0; c < 3; c++)
            {
                Assert.Greater(colours.Count(x => x == c), 40, $"colour {c} is common enough");
            }

            Assert.AreEqual(Nature.LeafColour(17, s), Nature.LeafColour(17, s));
        }
    }
}
