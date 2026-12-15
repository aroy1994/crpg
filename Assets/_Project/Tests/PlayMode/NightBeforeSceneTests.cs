using System.Collections;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.Unity.Combat;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Exploration;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.MainQuestTownSceneTests;
using static Crpg.Tests.PlayMode.OpeningSceneTests;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// BB-2 in the real Silverdell scene: the first rest before the council brings Harrow's riders to Lady Thorne's
    /// yard, only the earned allies and the secured witnesses are there, the fight is won with Harrow driven off, and
    /// the door opened instead means no fight at all.
    /// </summary>
    public class NightBeforeSceneTests
    {
        private const string Quest = "quest.unwritten-door";
        private const string Harrow = "creature.edwin-harrow";

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            GameSession.Clear();
            yield return null;
        }

        /// <summary>Back in Silverdell with the proof, the council called (as StoryFixesBB1SceneTests).</summary>
        internal static PartyState BeforeTheCouncil(params string[] extraFlags)
        {
            var party = BreachStorySceneTests.IntoTheBreach();
            foreach (var flag in new[] { "flag.m4-vane-visited", "flag.m4-vane-refused", "flag.m6-entered", "flag.m6-vigil-passed", "flag.m6-horror-beaten", "flag.m6-ward-chosen", "flag.m6-ward-mended", "flag.m6-done", "flag.m7-started", "flag.m7-council" }.Concat(extraFlags))
            {
                party.Flags.Set(flag, true);
            }

            party.Quests.SetStage(Quest, "proof");
            return party;
        }

        internal static IEnumerator RestAtTheLuckyStrike()
        {
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            var exploration = Object.FindAnyObjectByType<ExplorationController>();
            Warp(new Vector3(17f, 0f, 9f));
            yield return null;
            exploration.Tick();
            Assert.AreEqual("area.lucky-strike", exploration.CurrentArea.Id);
            var outcome = exploration.Rest();
            Assert.IsTrue(outcome.Completed, outcome.WhyNot);
        }

        [UnityTest]
        public IEnumerator NothingOfTheNight_ShowsInTownBeforeItComes()
        {
            BeforeTheCouncil();
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            yield return null;
            var director = NightBeforeDirector.Instance;
            Assert.IsNotNull(director, "the Silverdell scene has the night's director");
            Assert.IsNotNull(director.Marker);
            Assert.IsTrue(director.Marker.Dormant);
            Assert.IsFalse(director.Marker.GetComponentsInChildren<CombatantView>(true).Any(v => v.gameObject.activeInHierarchy), "raiders and allies are hidden");
            var spots = director.Spots.GetComponentsInChildren<NightBeforeSpot>(true);
            Assert.AreEqual(6, spots.Length, "five witnesses and the chest");
            Assert.IsFalse(spots.Any(s => s.gameObject.activeInHierarchy), "the witnesses and the chest are hidden");
            Assert.IsFalse(Object.FindAnyObjectByType<CombatController>().InCombat);
        }

        [UnityTest]
        public IEnumerator TheFirstRest_BringsTheRiders_OnlyTheEarnedStandThere_AndHarrowIsDrivenOff()
        {
            var party = BeforeTheCouncil("flag.m5-vettel-custody", "flag.s4-recruited");
            yield return RestAtTheLuckyStrike();
            Assert.IsTrue(party.Flags.GetBool(NightBefore.StartedFlag));

            yield return Talk("the riders", Prefer("Hold the yard"));
            var combat = Object.FindAnyObjectByType<CombatController>();
            yield return WaitFor(() => combat.InCombat, "the raid to start");
            var director = NightBeforeDirector.Instance;
            var encounter = combat.Encounter;
            Assert.AreEqual(Crpg.Game.Exploration.DayPhase.Night, Crpg.Game.Exploration.TimeOfDay.Phase(party.Clock.Minutes), "it is night");

            // The Grey Company and Holloway's band came (S4 recruited): two groups, so the archer and the thug stayed away.
            CollectionAssert.AreEquivalent(new[] { Harrow, "creature.hired-sword" }, encounter.Enemies.Select(e => e.StatBlock.Id).ToList());
            CollectionAssert.AreEquivalent(
                new[] { "creature.grey-company-veteran", "creature.hollow-banner-cutthroat", "creature.hollow-banner-cutthroat" },
                encounter.Allies.Select(a => a.StatBlock.Id).ToList());
            CollectionAssert.AreEquivalent(new[] { "vettel", "holloway", "chest" }, director.Targets.All.Select(t => t.Id).ToList());
            Assert.IsInstanceOf<RaidBrain>(combat.Brain);
            var harrow = encounter.Enemies.Single(e => e.StatBlock.Id == Harrow);
            Assert.IsTrue(harrow.EscapesDeath);
            Assert.IsTrue(encounter.Log.Entries.Any(e => e.Summary.Contains("witnesses")), "the log says how the witnesses are kept");

            // The party is in the yard, between the raiders and the door.
            var leader = Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>().Members.First();
            Assert.Less(Vector3.Distance(leader.transform.position, new Vector3(-46f, 0f, 12.5f)), 6f);

            yield return Fight("encounter.night-before", true);

            Assert.IsFalse(harrow.Creature.IsDead, "Harrow lives to see the council");
            Assert.IsTrue(harrow.HasFled);
            Assert.IsTrue(party.Flags.GetBool(NightBefore.FoughtFlag));
            Assert.IsTrue(party.Flags.GetBool(NightBefore.DoneFlag));
            Assert.AreEqual(0, party.Flags.GetInt(NightBefore.WitnessesLostFlag));
            Assert.IsNotInstanceOf<RaidBrain>(combat.Brain, "the raid's brain goes when the raid does");

            yield return Talk("the morning after", Prefer());
            Assert.IsTrue(party.Members.Any(m => m.Inventory.AllItems.Any(i => i.Item.Id == "item.dropped-raven-badge")), "the badge is in the pack");
        }

        /// <summary>With no allies all four raiders come: each must stand on walkable ground with a way to the door.</summary>
        [UnityTest]
        public IEnumerator EveryRaider_CanWalkToTheWitnesses()
        {
            BeforeTheCouncil("flag.m5-vettel-custody");
            yield return RestAtTheLuckyStrike();
            yield return Talk("the riders", Prefer("Hold the yard"));
            var combat = Object.FindAnyObjectByType<CombatController>();
            yield return WaitFor(() => combat.InCombat, "the raid to start");
            Assert.AreEqual(4, combat.Encounter.Enemies.Count(), "nobody earned: all four raiders");
            Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(new Vector3(-44.6f, 0f, 15.2f), out var door, 3f, UnityEngine.AI.NavMesh.AllAreas), "the door is on walkable ground");
            foreach (var view in Object.FindObjectsByType<CombatantView>(FindObjectsInactive.Exclude))
            {
                Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(view.transform.position, out var foot, 1f, UnityEngine.AI.NavMesh.AllAreas), view.name + " stands on walkable ground");
                var path = new UnityEngine.AI.NavMeshPath();
                Assert.IsTrue(UnityEngine.AI.NavMesh.CalculatePath(foot.position, door.position, UnityEngine.AI.NavMesh.AllAreas, path), view.name + " has a path");
                Assert.AreEqual(UnityEngine.AI.NavMeshPathStatus.PathComplete, path.status, view.name + " can walk to the manor door");
            }
        }

        [UnityTest]
        public IEnumerator OpeningTheDoor_MeansNoFight_AndTheYardIsEmptied()
        {
            var party = BeforeTheCouncil("flag.m5-vettel-custody");
            yield return RestAtTheLuckyStrike();

            yield return Talk("the riders", Prefer("Go down to the yard door", "Open the door"));
            var combat = Object.FindAnyObjectByType<CombatController>();
            yield return null;
            Assert.IsFalse(combat.InCombat, "no fight");
            Assert.IsTrue(party.Flags.GetBool(NightBefore.SoldFlag));
            Assert.IsTrue(party.Flags.GetBool(NightBefore.DoneFlag));
            Assert.IsTrue(party.Flags.GetBool("flag.night-before-lost-vettel"));
            Assert.IsFalse(NightBeforeDirector.Instance.Spots.GetComponentsInChildren<NightBeforeSpot>(true).Any(s => s.gameObject.activeInHierarchy));
            Assert.IsFalse(NightBeforeDirector.Instance.Marker.GetComponentsInChildren<CombatantView>(true).Any(v => v.gameObject.activeInHierarchy));
        }
    }
}
