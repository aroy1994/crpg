using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Unity.Content;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// FF-6: in Silverdell the seats, street lamps, gates and stray dogs are touchable (each shows under the Alt key, so
    /// each has a named Touch interactable); a lamp goes out and comes back; a gate swings; a fed dog follows; the
    /// party sits; and the shutters close in the rain.
    /// </summary>
    public class TouchSceneTests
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

        private static Interactable[] Touchables() =>
            Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None).Where(i => i.Kind == InteractableKind.Touch).ToArray();

        [UnityTest]
        public IEnumerator TheTown_IsTouchable()
        {
            var party = TownLifeSceneTests.TownAt(22);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(0.5f);
            var touch = Object.FindAnyObjectByType<TouchDirector>();
            Assert.That(touch, Is.Not.Null, "the weather director brings the touchable town");
            touch.Install();
            var all = Touchables();
            Assert.That(all.All(i => !string.IsNullOrEmpty(i.DisplayName)), Is.True, "the Alt key shows them by name");
            Assert.That(all.Count(i => i.GetComponent<SeatTouch>() != null), Is.GreaterThan(10), "benches and fires");
            Assert.That(all.Count(i => i.GetComponent<LampTouch>() != null), Is.GreaterThanOrEqualTo(2), "the lantern posts");
            Assert.That(all.Count(i => i.GetComponent<GateLatch>() != null), Is.GreaterThanOrEqualTo(1), "a field gate");

            // A lamp goes out, the street notices, and it lights again.
            var lamp = all.Select(i => i.GetComponent<LampTouch>()).First(l => l != null && !l.IsOut);
            Assert.That(lamp.Use(party), Is.EqualTo(touch.Settings.LampOut));
            yield return null;
            Assert.That(lamp.IsOut, Is.True);
            Assert.That(lamp.Use(party), Is.EqualTo(touch.Settings.LampLit));
            yield return null;
            Assert.That(lamp.IsOut, Is.False);

            // A gate swings open when pushed and shuts when pulled.
            var gate = all.Select(i => i.GetComponent<GateLatch>()).First(g => g != null);
            gate.Use(party);
            yield return new WaitForSeconds(1f);
            Assert.That(gate.Gate.IsOpen, Is.True);
            Assert.That(Quaternion.Angle(gate.transform.localRotation, Quaternion.identity) > 30f || gate.GetComponent<Swing>().IsOpen, Is.True);
            gate.Use(party);
            Assert.That(gate.Gate.IsOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator AFedDog_Follows_AndThePartySits()
        {
            var party = TownLifeSceneTests.TownAt(11);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1f);
            var touch = Object.FindAnyObjectByType<TouchDirector>();
            touch.Install();

            var dog = Object.FindObjectsByType<DogTouch>(FindObjectsSortMode.None).FirstOrDefault();
            Assert.That(dog, Is.Not.Null, "the stray dogs are touchable");
            Assert.That(party.Members[0].Inventory.Grid.TryAdd(new InventoryItem(ContentSource.Registry.Get<ItemData>("item.game-rabbit"))), Is.True);
            Assert.That(dog.Use(party), Is.EqualTo(touch.Settings.DogFed));
            Assert.That(dog.Following, Is.True);

            // The party sits at the nearest bench.
            var controller = Object.FindAnyObjectByType<PartyController>();
            var seat = Object.FindObjectsByType<SeatTouch>(FindObjectsSortMode.None)
                .Where(s => s.Spot.Kind == "bench" && s.Spot.Occupant == null)
                .OrderBy(s => Vector3.Distance(s.transform.position, controller.Leader.transform.position))
                .First();
            seat.Use(party);
            var sitter = controller.Leader.GetComponent<PartySitter>();
            Assert.That(sitter, Is.Not.Null);
            Assert.That(sitter.Seat, Is.Not.Null);
            for (var t = 0f; t < 20f && !sitter.Settled; t += 0.25f)
            {
                yield return new WaitForSeconds(0.25f);
            }

            Assert.That(sitter.Settled, Is.True, "the leader reaches the bench and sits");
        }

        [UnityTest]
        public IEnumerator TheShutters_CloseInTheRain()
        {
            var party = TownLifeSceneTests.TownAt(11);
            party.WeatherOverride = Crpg.Game.World.WeatherKind.Clear;
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            WeatherDirector.Instance.Snap();
            yield return null;
            var touch = Object.FindAnyObjectByType<TouchDirector>();
            touch.Install();
            touch.Refresh();
            Assert.That(touch.ShuttersClosed, Is.False);
            party.WeatherOverride = Crpg.Game.World.WeatherKind.Rain;
            WeatherDirector.Instance.Snap();
            yield return null;
            touch.Refresh();
            Assert.That(touch.ShuttersClosed, Is.True);
        }
    }
}
