using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Exploration;
using Crpg.Game.Sneaking;
using Crpg.Unity.Combat;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// GG-1: sneaking out of a fight. The sneak toggle halves the party's pace and counts as Avoid Notice; one member
    /// can go ahead alone; at the Burnt Mill and the Deep Works hideout the party can sneak past the foes, or sneak up
    /// and attack, rolling Stealth for initiative, with the foes it beat unable to see it (off-guard to it).
    /// </summary>
    public class SneakSceneTests
    {
        private sealed class HighDice : Crpg.Rules.Dice.IDiceRoller
        {
            public int Roll(int sides) => sides;
        }

        private static Crpg.Data.EncounterRoutineData _campRoutine;

        [UnityTearDown]
        public IEnumerator Clean()
        {
            if (_campRoutine != null)
            {
                _campRoutine.Watch = 1;
                _campRoutine = null;
            }

            SneakMode.On = false;
            WatchDirector.GaitOverride = null;
            GameSession.Clear();
            yield return null;
        }

        private static IEnumerable<object[]> Places()
        {
            yield return new object[] { SceneNames.BurntMill, "burntmill.road", "encounter.s4-burnt-mill", "flag.s4-fight" };
            yield return new object[] { SceneNames.MineDeepWorks, "deep.from-upper", "encounter.mine-banner-hideout", null };
        }

        private static IEnumerator Arrive(string scene, string spawn, string flag)
        {
            GameSession.Clear();
            MainQuestTownSceneTests.AfterTheOpening();
            if (flag != null)
            {
                GameSession.Party.Flags.Set(flag, true);
            }

            GameSession.Party.WeatherOverride = Crpg.Game.World.WeatherKind.Clear;
            yield return MapSceneTests.Arrive(scene, spawn);
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>The encounter, the others put away; its first figure, and a walkable spot that far in front of it.</summary>
        private static (EncounterMarker marker, CombatantView foe, Vector3 spot) Ready(string encounterId, float feet)
        {
            var marker = Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(m => m.EncounterId == encounterId);
            marker.transform.SetParent(null, true);
            marker.gameObject.SetActive(true);
            foreach (var other in Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(m => m != marker))
            {
                other.gameObject.SetActive(false);
            }

            var foe = marker.GetComponentsInChildren<CombatantView>().First(v => v.gameObject.activeInHierarchy);
            var exploration = ExplorationController.Instance;
            var want = foe.transform.position + (foe.transform.forward * feet / exploration.FeetPerUnit);
            Assert.IsTrue(NavMesh.SamplePosition(want, out var hit, 4f, NavMesh.AllAreas), "ground in front of " + foe.name);
            return (marker, foe, hit.position);
        }

        [UnityTest]
        public IEnumerator Sneaking_HalvesThePace_AndCountsAsAvoidNotice_AndOneCanGoAhead()
        {
            GameSession.Clear();
            MainQuestTownSceneTests.AfterTheOpening();
            GameSession.Party.JoinParty("companion.wren-ashby");
            yield return MapSceneTests.Arrive(SceneNames.BurntMill, "burntmill.road");
            yield return new WaitForSeconds(0.5f);
            var exploration = ExplorationController.Instance;
            var party = Object.FindAnyObjectByType<PartyController>();
            var leader = party.Members.First(m => m.Slot == 0);
            var walk = leader.Agent.speed;
            exploration.ToggleSneak();
            yield return null;
            Assert.IsTrue(SneakMode.On);
            Assert.AreEqual(walk / 2f, leader.Agent.speed, 0.01f, "Sneak: half speed");
            Assert.IsTrue(GameSession.Party.Members.All(m => ExplorationActivities.Effective(m) == ExplorationActivity.AvoidNotice));
            exploration.ToggleSneak();
            yield return null;
            Assert.AreEqual(walk, leader.Agent.speed, 0.01f);

            // Send the last member ahead alone: the others stay put.
            var walkers = party.Members.Where(m => m.isActiveAndEnabled && m.Agent.isActiveAndEnabled && m.Agent.isOnNavMesh).ToList();
            Assert.GreaterOrEqual(walkers.Count, 2, "at least two in the party");
            var scout = walkers.Last();
            var stay = walkers.Where(m => m != scout).Select(m => m.transform.position).ToList();
            party.Selection.SelectOnly(scout.Slot);
            party.RefreshSelection();
            Assert.IsTrue(party.OrderMove(scout.transform.position + (scout.transform.forward * 4f)));
            yield return new WaitForSeconds(1.5f);
            var others = walkers.Where(m => m != scout).ToList();
            for (var i = 0; i < others.Count; i++)
            {
                Assert.Less(Vector3.Distance(others[i].transform.position, stay[i]), 0.3f, others[i].DisplayName + " waits");
            }
        }

        [UnityTest]
        public IEnumerator SneakPast_GoesUnnoticed([ValueSource(nameof(Places))] object[] place)
        {
            yield return Arrive((string)place[0], (string)place[1], (string)place[3]);
            var (_, foe, spot) = Ready((string)place[2], 35f);
            var exploration = ExplorationController.Instance;
            exploration.Roller = new ExplorationSceneTests.FixedDice(20);
            SneakMode.On = true;
            WatchDirector.GaitOverride = Gait.Sneak;
            OpeningSceneTests.Warp(spot);
            yield return new WaitForSeconds(3f);
            var combat = Object.FindAnyObjectByType<CombatController>();
            Assert.IsFalse(combat.InCombat, "the party slips by in front of " + foe.name);
            Assert.AreNotEqual(AlertState.Alert, WatchDirector.Instance.StateOf(foe));
        }

        [UnityTest]
        public IEnumerator SneakAttack_RollsStealthForInitiative_AndTheFoesCantSeeTheParty([ValueSource(nameof(Places))] object[] place)
        {
            yield return Arrive((string)place[0], (string)place[1], (string)place[3]);
            var (marker, foe, spot) = Ready((string)place[2], 25f);
            var exploration = ExplorationController.Instance;
            exploration.Roller = new ExplorationSceneTests.FixedDice(20);
            SneakMode.On = true;
            WatchDirector.GaitOverride = Gait.Sneak;
            OpeningSceneTests.Warp(spot);
            yield return new WaitForSeconds(1f);
            var combat = Object.FindAnyObjectByType<CombatController>();
            Assert.IsFalse(combat.InCombat);

            combat.DiceRoller = new HighDice();
            combat.StartCombat("The party attacks from hiding.", marker);
            yield return OpeningSceneTests.WaitFor(() => combat.InCombat, "the ambush");
            yield return new WaitForSeconds(0.5f);
            var encounter = combat.Encounter;
            var heroes = encounter.Combatants.Where(c => c.Side == CombatSide.Party).ToList();
            Assert.IsTrue(heroes.All(h => h.InitiativeStatistic == Stealth.StealthId), "sneaking: Stealth for initiative");
            var foes = encounter.Combatants.Where(c => c.Side == CombatSide.Enemies && !c.IsRemoved).ToList();
            Assert.IsTrue(foes.Any(f => heroes.Any(h => encounter.Detection.IsUnseenBy(h, f))), "a foe whose Perception DC was beaten can't see the sneaker: off-guard to them");
        }

        /// <summary>GG-2: the Burnt Mill camp by night: the watch walks, the rest sleep; a careful approach leaves them asleep, a careless one wakes one.</summary>
        [UnityTest]
        public IEnumerator NightApproach_SleepersStayAsleep_UnlessTheyHearSomething()
        {
            yield return ArriveAt(SceneNames.BurntMill, "burntmill.road", "flag.s4-fight", 2);
            var (marker, _, _) = Ready("encounter.s4-burnt-mill", 10f);
            var director = WatchDirector.Instance;
            director.RoutinesNow();
            var figures = marker.GetComponentsInChildren<CombatantView>().Where(v => v.gameObject.activeInHierarchy).ToList();
            Assert.AreEqual(RoutineActivity.Patrol, director.ActivityOf(figures[0]), "the first keeps watch");
            if (figures.Count < 2)
            {
                // A small party meets a small camp (one figure, the watch): let it sleep too, for this test.
                _campRoutine = Crpg.Unity.Content.ContentSource.Registry.Get<Crpg.Data.EncounterData>("encounter.s4-burnt-mill").Routine;
                _campRoutine.Watch = 0;
                director.RoutinesNow();
            }

            var sleeper = figures[figures.Count - 1];
            Assert.IsTrue(director.IsAsleep(sleeper), "the rest sleep at 2 in the morning");

            // Keep the watch out of it: the test is about the sleeper.
            foreach (var other in figures.Where(f => f != sleeper))
            {
                other.gameObject.SetActive(false);
            }

            var exploration = ExplorationController.Instance;
            var beside = sleeper.transform.position + (Vector3.right * (8f / exploration.FeetPerUnit));
            NavMesh.SamplePosition(beside, out var near, 3f, NavMesh.AllAreas);
            exploration.Roller = new ExplorationSceneTests.FixedDice(1);
            SneakMode.On = true;
            WatchDirector.GaitOverride = Gait.Sneak;
            OpeningSceneTests.Warp(near.position);
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(director.IsAsleep(sleeper), "a sleeper rolling a 1 doesn't hear a sneaker");
            Assert.AreEqual(AlertState.Unaware, director.StateOf(sleeper));

            // Now someone stomps about: the noise wakes the sleeper, who gets up wondering.
            exploration.Roller = new ExplorationSceneTests.FixedDice(20);
            WatchDirector.GaitOverride = Gait.Run;
            OpeningSceneTests.Warp(near.position + (Vector3.forward * 0.6f));
            yield return OpeningSceneTests.WaitFor(() => !director.IsAsleep(sleeper), "the sleeper to wake", 5f);
            Assert.AreNotEqual(AlertState.Unaware, director.StateOf(sleeper), "woken by a noise: it looks about");
        }

        /// <summary>GG-2: a watcher that hears something walks over to look, then gives up and goes back, warier.</summary>
        [UnityTest]
        public IEnumerator Searching_WalksOverToLook_ThenGivesUp_AndGoesBack()
        {
            yield return ArriveAt(SceneNames.MineDeepWorks, "deep.from-upper", null, 20);
            var (marker, _, _) = Ready("encounter.mine-flooded-gallery", 0f);
            var foe = marker.GetComponentsInChildren<CombatantView>().Last(v => v.gameObject.activeInHierarchy); // a centipede: quicker than the ooze
            var director = WatchDirector.Instance;
            var settings = director.Settings;
            var start = foe.transform.position;
            var watcher = director.WatcherOf(foe);
            var clue = start + (foe.transform.forward * (20f / ExplorationController.Instance.FeetPerUnit));
            NavMesh.SamplePosition(clue, out var hit, 3f, NavMesh.AllAreas);
            var party = Object.FindAnyObjectByType<PartyController>();
            foreach (var member in party.Members)
            {
                member.Agent.Warp(member.transform.position + (Vector3.back * 200f));
            }

            var oldSearch = settings.SearchSeconds;
            settings.SearchSeconds = 3;
            try
            {
                watcher.Force(AlertState.Searching, Time.time, director.FeetAt(hit.position));
                yield return new WaitForSeconds(2f);
                Assert.Greater(Vector3.Distance(foe.transform.position, start), 0.5f, "walks over to look");
                yield return OpeningSceneTests.WaitFor(() => watcher.State == AlertState.Unaware, "to give up", 10f);
                Assert.IsTrue(watcher.Wary(Time.time), "warier after a search");
                yield return OpeningSceneTests.WaitFor(() => Vector3.Distance(foe.transform.position, start) < 1.5f, "to go back", 15f);
            }
            finally
            {
                settings.SearchSeconds = oldSearch;
            }
        }

        private static IEnumerator ArriveAt(string scene, string spawn, string flag, int hour)
        {
            GameSession.Clear();
            MainQuestTownSceneTests.AfterTheOpening();
            if (flag != null)
            {
                GameSession.Party.Flags.Set(flag, true);
            }

            GameSession.Party.WeatherOverride = Crpg.Game.World.WeatherKind.Clear;
            GameSession.Party.Clock.Advance(TimeOfDay.MinutesUntilHour(GameSession.Party.Clock.Minutes, hour));
            yield return MapSceneTests.Arrive(scene, spawn);
            yield return new WaitForSeconds(0.5f);
        }
    }
}
