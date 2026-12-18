using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>FF-5: in the rain, the party looks soaked unless cloaked; under a clear sky, nobody does.</summary>
    public class ComfortSceneTests
    {
        [UnitySetUp]
        public IEnumerator Fresh()
        {
            GameSession.Clear();
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            Crpg.Unity.Story.StoryDirector.BanterOn = true;
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator InTheRain_TheUncloakedLookSoaked()
        {
            var party = TownLifeSceneTests.TownAt(11);
            party.WeatherOverride = Crpg.Game.World.WeatherKind.Rain;
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            WeatherDirector.Instance.Snap();
            yield return null;
            var comfort = Object.FindAnyObjectByType<ComfortDirector>();
            Assert.That(comfort, Is.Not.Null, "the weather director brings comfort");
            comfort.Refresh();
            Assert.That(comfort.Soaked.First(), Is.True);

            var hero = party.Members[0];
            var cloak = new InventoryItem(ContentSource.Registry.Get<ItemData>("item.hooded-traveling-cloak"));
            Assert.That(hero.Inventory.Grid.TryAdd(cloak), Is.True);
            Assert.That(hero.Inventory.TryEquip(cloak, EquipSlot.Worn), Is.Null);
            comfort.Refresh();
            Assert.That(comfort.Soaked.First(), Is.False, "a cloak keeps the rain off");

            party.WeatherOverride = Crpg.Game.World.WeatherKind.Clear;
            yield return null;
            comfort.Refresh();
            Assert.That(comfort.Soaked.All(s => !s), Is.True);
        }
    }
}
