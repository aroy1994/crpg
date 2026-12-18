using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// FF-10: every found story is built into Silverdell with its props and one thing to click; Lark's den shows only
    /// once she has told of it; opening a story's node sets its flag.
    /// </summary>
    public class FoundStorySceneTests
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
        public IEnumerator TheFoundStories_AreInTheValley_AndFindingOneSetsItsFlag()
        {
            var party = TownLifeSceneTests.TownAt(12);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1.5f);
            var director = TownStateDirector.Instance;
            var marks = Object.FindObjectsByType<TownStateMark>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var story in ContentSource.Registry.OfType<FoundStoryData>())
            {
                var mark = marks.FirstOrDefault(m => m.StateId == story.Id);
                Assert.That(mark, Is.Not.Null, story.Id + " is built");
                var click = mark.GetComponentsInChildren<Interactable>(true).SingleOrDefault(i => i.name == story.ObjectName);
                Assert.That(click, Is.Not.Null, story.Id + ": " + story.ObjectName);
                Assert.That(click.YarnNode, Is.EqualTo(story.Node));
                Assert.That(mark.GetComponentsInChildren<Renderer>(true).Length, Is.Positive, story.Id + " has something to see");
            }

            director.Refresh();
            Assert.That(director.Showing, Does.Contain("found.overturned-cart"));
            Assert.That(director.Showing, Does.Not.Contain("found.lark-den"), "only once Lark has told of it");
            party.Flags.Set("flag.found-lark-den", true);
            director.Refresh();
            Assert.That(director.Showing, Does.Contain("found.lark-den"));

            var controller = Object.FindAnyObjectByType<DialogueController>();
            controller.StartConversation("Found_FirstShiftBeech", string.Empty);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(party.Flags.IsSet("flag.found-first-shift-beech"), Is.True);
            DialogueController.Active.Runner.Stop();
            yield return new WaitForSecondsRealtime(0.3f);
        }
    }
}
