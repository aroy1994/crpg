using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// FF-7: Silverdell's town states are built into the scene (props, wear and people), shown only while on, and the
    /// objects they hide exist; every companion line's place is in the scene.
    /// </summary>
    public class ReactivitySceneTests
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
        public IEnumerator TheTownStates_AreBuilt_AndShowWithTheStory()
        {
            var party = TownLifeSceneTests.TownAt(12);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(0.5f);
            var director = TownStateDirector.Instance;
            Assert.That(director, Is.Not.Null, "the weather director brings the town states");

            var marks = Object.FindObjectsByType<TownStateMark>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var states = ContentSource.Registry.OfType<TownStateData>().Where(s => s.Scene == SceneNames.Silverdell).ToList();
            foreach (var state in states)
            {
                var mark = marks.FirstOrDefault(m => m.StateId == state.Id);
                Assert.That(mark, Is.Not.Null, state.Id + " is built");
                // A vignette's Meshy animal (MQ-7: Tinker lying by the mine gate) has an animator too, but isn't one of its people.
                var people = mark.GetComponentsInChildren<Animator>(true).Count(a => a.GetComponentsInParent<Transform>(true).All(t => !t.name.StartsWith("Vignette ")));
                Assert.That(people, Is.EqualTo(state.People.Count), state.Id + ": its people");
                if (state.Vignettes.Count + state.Wear.Count + state.People.Count > 0)
                {
                    Assert.That(mark.GetComponentsInChildren<Renderer>(true).Length, Is.Positive, state.Id);
                }
            }

            foreach (var name in states.SelectMany(s => s.Hide))
            {
                Assert.That(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(t => t.name == name), Is.True, name);
            }

            // Day one: mourning candles, nothing of the Night Before; the Company stands in the lane once it starts.
            director.Refresh();
            Assert.That(director.Showing, Does.Contain("townstate.silverdell.mourning"));
            Assert.That(director.Showing, Does.Not.Contain("townstate.silverdell.night-before-company"));
            var company = marks.First(m => m.StateId == "townstate.silverdell.night-before-company").gameObject;
            Assert.That(company.activeSelf, Is.False);
            party.Flags.Set("flag.night-before-started", true);
            director.Refresh();
            Assert.That(company.activeSelf, Is.True);
            Assert.That(director.Showing, Does.Not.Contain("townstate.silverdell.mourning"), "stage D");

            // After the council with the sale going ahead: the tinker has gone.
            party.Flags.Set("flag.night-before-done", true);
            party.Flags.Set("flag.m7-done", true);
            director.Refresh();
            Assert.That(company.activeSelf, Is.False);
            var tinker = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(t => t.name == "Vignette Tinker's pitch");
            Assert.That(tinker.gameObject.activeSelf, Is.False);
            party.Flags.Set("flag.m7-sale-cancelled", true);
            director.Refresh();
            Assert.That(tinker.gameObject.activeSelf, Is.True, "back when the sale is off");
            Assert.That(director.Showing, Does.Contain("townstate.silverdell.after-council-glad"));
        }

        [UnityTest]
        public IEnumerator EveryCompanionLine_HasItsPlaceInTheScene()
        {
            TownLifeSceneTests.TownAt(12);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(0.5f);
            var lines = CompanionLinesDirector.Instance;
            Assert.That(lines, Is.Not.Null);
            var spots = Object.FindObjectsByType<ActivitySpot>(FindObjectsSortMode.None);
            foreach (var line in ContentSource.Registry.OfType<BarkData>().Where(b => b.Companion != null))
            {
                var at = line.Spot != null
                    ? spots.FirstOrDefault(s => s.Id == line.Spot)?.transform
                    : Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == line.Near);
                Assert.That(at, Is.Not.Null, line.Id + ": " + (line.Spot ?? line.Near));
                if (at.GetComponent<NamedLife>() == null)
                {
                    Assert.That(lines.IsNear(line, at.position), Is.True, line.Id + " is near its own place");
                }
            }
        }
    }
}
