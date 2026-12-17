using System;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Game.World;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>DD-8: the weather turns slowly by region chances, stays clear indoors, and a save keeps it.</summary>
    public class WeatherTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static WeatherSettingsData Settings => WeatherRules.Settings(Registry);

        private static PartyState Party()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.quickstart-fighter").Clone());
            return party;
        }

        [Test]
        public void TheSettings_AreInData()
        {
            CollectionAssert.Contains(Settings.OutdoorScenes, "Silverdell");
            Assert.IsNotEmpty(Settings.Regions);
            Assert.Greater(Settings.ChangeEveryHours, 0);
        }

        [Test]
        public void Indoors_IsAlwaysClear()
        {
            var party = Party();
            party.WeatherOverride = WeatherKind.Rain;
            Assert.AreEqual(WeatherKind.Clear, WeatherRules.Now(party, "Mine_UpperWorkings", Settings));
            Assert.AreEqual(WeatherKind.Rain, WeatherRules.Now(party, "Silverdell", Settings));
        }

        [Test]
        public void TheWeather_HoldsForHours_ThenMayTurn_AndEveryKindHappens()
        {
            var party = Party();
            party.PlaythroughId = "weather-test";
            var first = WeatherRules.Now(party, "Silverdell", Settings);
            party.Clock.Advance((Settings.ChangeEveryHours * 60) - 1);
            Assert.AreEqual(first, WeatherRules.Now(party, "Silverdell", Settings), "it holds for the whole spell");

            var region = Settings.Regions[0];
            var counts = Enum.GetValues(typeof(WeatherKind)).Cast<WeatherKind>().ToDictionary(k => k, k => 0);
            for (var period = 0; period < 2000; period++)
            {
                counts[WeatherRules.Roll("weather-test", region, period, 14)]++;
            }

            foreach (var pair in counts)
            {
                Assert.Greater(pair.Value, 50, pair.Key + " happens");
            }

            var morningFog = Enumerable.Range(0, 2000).Count(p => WeatherRules.Roll("weather-test", region, p, 6) == WeatherKind.Fog);
            Assert.Greater(morningFog, counts[WeatherKind.Fog], "mornings are foggier");
        }

        [Test]
        public void ASave_KeepsTheWeather()
        {
            var party = Party();
            party.Clock.Advance(500);
            var before = WeatherRules.Now(party, "Silverdell", Settings);
            var json = SaveFormat.Text(SaveWriter.Write(party, new LootPile(), new SaveHeader(), new SceneState { Scene = "Silverdell" }, "test"));
            var loaded = SaveReader.Read(SaveFormat.Parse(json), Registry).Party;
            Assert.AreEqual(before, WeatherRules.Now(loaded, "Silverdell", Settings), "the same playthrough and time give the same weather");

            party.WeatherOverride = WeatherKind.Fog;
            json = SaveFormat.Text(SaveWriter.Write(party, new LootPile(), new SaveHeader(), new SceneState { Scene = "Silverdell" }, "test"));
            Assert.AreEqual(WeatherKind.Fog, SaveReader.Read(SaveFormat.Parse(json), Registry).Party.WeatherOverride);
        }
    }
}
