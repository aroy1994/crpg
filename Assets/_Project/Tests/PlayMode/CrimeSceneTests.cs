using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Inventory;
using Crpg.Game.Sneaking;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// GG-3: crime in Silverdell with the GG-0 senses: a pocket picked from behind, a home broken into at night while
    /// the household sleeps, and a theft behind someone's back going unseen.
    /// </summary>
    public class CrimeSceneTests
    {
        /// <summary>Rolls a repeating pattern (the scene rolls for other things between the ones a test cares about).</summary>
        private sealed class CycleDice : Crpg.Rules.Dice.IDiceRoller
        {
            private readonly int[] _rolls;
            private int _next;

            public CycleDice(params int[] rolls) => _rolls = rolls;

            public int Roll(int sides) => Mathf.Clamp(_rolls[_next++ % _rolls.Length], 1, sides);
        }

        [UnityTearDown]
        public IEnumerator Clean()
        {
            SneakMode.On = false;
            Crime.Forget();
            GameSession.Clear();
            yield return null;
        }

        private static Crpg.UI.Party.PartyScreens Screens => Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();

        private static IEnumerator Town(int hour)
        {
            GameSession.Clear();
            var party = TownLifeSceneTests.TownAt(hour);
            party.WeatherOverride = Crpg.Game.World.WeatherKind.Clear;
            Assert.IsTrue(party.Members[0].Inventory.Grid.TryAdd(new InventoryItem(party.Registry.Get<ItemData>("item.thieves-toolkit"))));
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1f);
        }

        private static void StandAt(Vector3 at)
        {
            Assert.IsTrue(NavMesh.SamplePosition(at, out var hit, 2f, NavMesh.AllAreas), "ground at " + at);
            OpeningSceneTests.Warp(hit.position);
            Physics.SyncTransforms();
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator Pickpocket_FromBehind_TakesThePurse_AndFailingIsCaught()
        {
            yield return Town(10);
            var marks = Object.FindObjectsByType<NamedLife>(FindObjectsSortMode.None)
                .Where(l => l.IsShown && l.Person != null && l.GetComponentInChildren<Interactable>() != null).OrderBy(l => l.name).ToList();
            Assert.GreaterOrEqual(marks.Count, 2, "townsfolk about at ten");
            var exploration = ExplorationController.Instance;
            SneakMode.On = true;
            WatchDirector.GaitOverride = Gait.Sneak;
            try
            {
                exploration.Roller = new ExplorationSceneTests.FixedDice(20);
                var mark = marks[0];
                NamedLife.Off = true; // they stand still for the test
                StandAt(mark.transform.position - (mark.transform.forward * 1.2f));
                yield return null;
                var copper = GameSession.Party.Purse.Copper;
                Screens.PickPocket(mark);
                Assert.IsNotNull(Screens.LastCrime, "the attempt was made from behind");
                Assert.IsTrue(Screens.LastCrime.Done, Screens.LastCrime.Text);
                Assert.Greater(GameSession.Party.Purse.Copper, copper, "the purse is the party's");

                exploration.Roller = new ExplorationSceneTests.FixedDice(1);
                var second = marks[1];
                StandAt(second.transform.position - (second.transform.forward * 1.2f));
                yield return null;
                var leader = Object.FindAnyObjectByType<PartyController>().Leader;
                Assert.LessOrEqual(Vector3.Distance(leader.transform.position, second.transform.position), Crpg.UI.Party.PartyScreens.CrimeReach, "still beside the second mark");
                Assert.AreNotEqual(mark.Person.Id, second.Person.Id, "two different people");
                Screens.PickPocket(second);
                Assert.IsTrue(Screens.LastCrime.Caught, "a fumble is caught");
                Assert.IsTrue(Screens.LastTheft.Seen, "the DD-5 theft rules: standing falls");
                Assert.AreNotEqual(AlertState.Unaware, WatchDirector.Instance.StateOf(second), "the victim is on guard now");
            }
            finally
            {
                NamedLife.Off = false;
                WatchDirector.GaitOverride = null;
            }
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator NightBreakIn_PicksTheDoorWhileTheySleep_AndTheDoorOpens()
        {
            yield return Town(23);
            var party = GameSession.Party;
            var door = Object.FindObjectsByType<HomeDoor>(FindObjectsSortMode.None)
                .Where(d => !d.LeadsOut && Crpg.Game.World.Touch.HomeLocked(party, d.HomeId) != null).OrderBy(d => d.name).FirstOrDefault();
            Assert.IsNotNull(door, "a home barred at night");
            var interactable = door.GetComponent<Interactable>();
            StandAt(door.transform.position + (door.transform.forward * 1.2f));
            SneakMode.On = true;
            // Lock roll 20 (two successes a time), the household rolls 1: quiet work, they sleep on.
            ExplorationController.Instance.Roller = new CycleDice(20, 1);
            for (var i = 0; i < 3 && !Crime.BrokenInto(party, door.HomeId); i++)
            {
                Screens.BreakIn(interactable, door);
                Assert.IsFalse(Screens.LastCrime.Caught, Screens.LastCrime.Text);
                yield return null;
            }

            Assert.IsTrue(Crime.BrokenInto(party, door.HomeId), "picked open");
            Assert.IsNull(Crpg.Game.World.Touch.HomeLocked(party, door.HomeId), "the door opens to the party tonight");
            Assert.IsFalse(party.Thefts.SeenByScene.Any(), "nobody the wiser");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator Theft_BehindSomeonesBack_GoesUnseen()
        {
            yield return Town(10);
            var watcher = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None)
                .Where(i => i.Kind == InteractableKind.Talk && i.gameObject.activeInHierarchy && i.GetComponentInChildren<Renderer>() != null && !i.name.StartsWith("Readable"))
                .OrderBy(i => i.name).First();
            NamedLife.Off = true;
            try
            {
                var owned = Object.FindObjectsByType<WorldObject>(FindObjectsSortMode.None).First(w => w.Owner != null && w.Searchable != null);
                // Behind them, two paces back: nothing between, but out of their view.
                owned.transform.position = watcher.transform.position - (watcher.transform.forward * 2f);
                Physics.SyncTransforms();
                // Nobody else near enough to see it: the test is about one pair of eyes.
                foreach (var other in Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None)
                    .Where(i => (i.Kind == InteractableKind.Talk || i.Kind == InteractableKind.Merchant) && i != watcher && Vector3.Distance(i.transform.position, owned.transform.position) < 20f).ToList())
                {
                    other.gameObject.SetActive(false);
                }

                foreach (var other in AmbientBarks.Speakers().Where(s => s != null && s != watcher.transform && Vector3.Distance(s.position, owned.transform.position) < 20f).ToList())
                {
                    other.gameObject.SetActive(false);
                }

                ExplorationController.Instance.Roller = new ExplorationSceneTests.FixedDice(1);
                Screens.JudgeTheft(owned.Searchable);
                Assert.IsFalse(Screens.LastTheft.Seen, "out of view: unseen, even with a clumsy hand");
            }
            finally
            {
                NamedLife.Off = false;
            }
        }
    }
}
