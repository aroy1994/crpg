using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// FF-2: in Silverdell every one of the valley's people is there with their day, no nameless townsfolk are left,
    /// every place their days name is in the scene and walkable from the green, talking to someone puts them in the
    /// journal's People tab, and a fight sends people indoors.
    /// </summary>
    public class PeopleSceneTests
    {
        [UnitySetUp]
        public IEnumerator Fresh()
        {
            GameSession.Clear();
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            NamedLife.RainOverride = false;
            NamedLife.FightOverride = null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            Crpg.Unity.Story.StoryDirector.BanterOn = true;
            NamedLife.RainOverride = null;
            NamedLife.FightOverride = null;
            GameSession.Clear();
            yield return null;
        }

        private static NamedLife[] Lives() => Object.FindObjectsByType<NamedLife>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        [UnityTest]
        public IEnumerator EveryValleyPerson_IsInSilverdell_AndNoOneIsNameless()
        {
            TownLifeSceneTests.TownAt(11);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(0.5f);
            var lives = Lives();
            foreach (var person in ContentSource.Registry.OfType<PersonData>().Where(p => p.Scene == "Silverdell" && !p.Absent))
            {
                Assert.That(lives.Any(l => l.Person == person), Is.True, person.Id + " isn't living in Silverdell");
            }

            var nameless = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(i => i.Kind == InteractableKind.Talk && i.DisplayName == "Townsperson" && i.gameObject.scene.name == SceneNames.Silverdell);
            Assert.That(nameless.Select(i => i.name), Is.Empty, "no nameless clones");
        }

        [UnityTest]
        public IEnumerator EveryPlaceTheirDaysName_IsInTheScene_AndWalkable()
        {
            TownLifeSceneTests.TownAt(11);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            // From where the party stands on the road in: anywhere they go, the party can follow.
            var leader = Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>().Leader.transform.position;
            Assert.That(NavMesh.SamplePosition(leader, out var from, 3f, NavMesh.AllAreas), Is.True);
            var spots = ContentSource.Registry.OfType<ScheduleData>()
                .SelectMany(s => s.Slots.Concat(s.Days.SelectMany(d => d.Slots)).Where(x => !ScheduleData.IsIndoors(x.Activity)).SelectMany(x => x.Spots))
                .Append(Crpg.Game.World.TownPeople.Graveyard).Append(Crpg.Game.World.TownPeople.ChapelSteps)
                .Where(s => s != null && s != ScheduleData.Post).Distinct().ToList();
            var problems = new System.Collections.Generic.List<string>();
            foreach (var id in spots)
            {
                var spot = RoutineSpot.Find(id);
                if (spot == null)
                {
                    problems.Add(id + ": not in the scene");
                    continue;
                }

                // Somewhere within the spot (the middle, or round its edge) the party can reach.
                var reachable = Enumerable.Range(0, 9).Any(k =>
                {
                    var point = spot.transform.position + (k == 0 ? Vector3.zero : Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * Mathf.Max(0.5f, spot.Radius));
                    var path = new NavMeshPath();
                    return NavMesh.SamplePosition(point, out var to, 1.5f, NavMesh.AllAreas)
                        && NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
                });
                if (!reachable)
                {
                    var near = NavMesh.SamplePosition(spot.transform.position, out var hit, 3f, NavMesh.AllAreas) ? hit.position.ToString() : "no navmesh";
                    problems.Add($"{id} at {spot.transform.position} (navmesh {near}): can't be walked to from the road in");
                }
            }

            Assert.That(problems, Is.Empty);
        }

        [UnityTest]
        public IEnumerator TalkingToSomeone_PutsThemInThePeopleTab()
        {
            var party = TownLifeSceneTests.TownAt(11);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            Assert.That(Crpg.UI.Story.JournalView.PeopleMet(party), Is.Empty);
            var hester = ContentSource.Registry.Get<PersonData>("person.hester-coombs");
            var dialogue = Object.FindAnyObjectByType<Crpg.Unity.Dialogue.DialogueController>();
            dialogue.StartConversation("Silverdell_Townsfolk", hester.FigureName);
            yield return null;
            Assert.That(party.People.HasMet(hester.Id), Is.True);
            Assert.That(Crpg.UI.Story.JournalView.PeopleMet(party).Select(p => p.Id), Does.Contain(hester.Id));
            var today = Crpg.Game.World.Week.Weekday(party.Clock.Minutes, Crpg.Game.World.Week.Settings(party.Registry));
            var lines = Crpg.UI.Story.JournalView.PersonLines(hester, party, today).ToList();
            Assert.That(lines, Has.Some.StartsWith("Usually:"));
            Assert.That(lines, Has.Some.StartsWith("Lives at"));
        }

        [UnityTest]
        public IEnumerator AFight_SendsTownsfolkIndoors()
        {
            TownLifeSceneTests.TownAt(11);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1.2f);
            var outBefore = Lives().Count(l => l.Person != null && l.IsShown);
            Assert.That(outBefore, Is.GreaterThan(10));
            NamedLife.FightOverride = true;
            yield return new WaitForSeconds(1.5f);
            // Those the story keeps out of the scene for now (not shown at all) have no door to go through.
            var stillOut = Lives().Where(l => l.Person != null && l.isActiveAndEnabled && l.IsShown && l.Step != null && !l.Step.Indoors && !l.Step.Pinned)
                .Select(l => l.Person.Id).ToList();
            Assert.That(stillOut, Is.Empty, "out of doors during a fight");
        }
    }
}
