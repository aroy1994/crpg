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
    /// FF-3: in Silverdell, everyone with Ask-about topics can be clicked on; a townsperson opens on what they think
    /// of the party and their topics; asking marks the topic heard; a story person's own talk is followed by "Ask
    /// about something else".
    /// </summary>
    public class TalkSceneTests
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

        private static Crpg.UI.Dialogue.DialoguePanel Panel => Object.FindAnyObjectByType<Crpg.UI.Dialogue.DialoguePanel>();

        private static IEnumerator UntilOptions()
        {
            for (var i = 0; i < 200 && !Panel.IsWaitingOnOptions; i++)
            {
                if (Panel.IsWaitingOnLine)
                {
                    Panel.Continue();
                }

                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator EveryoneWithTopics_CanBeTalkedTo_InSilverdell()
        {
            TownLifeSceneTests.TownAt(11);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            var talkers = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(i => i.Kind == InteractableKind.Talk || i.Kind == InteractableKind.Merchant).Select(i => i.DisplayName).ToHashSet();
            var missing = ContentSource.Registry.OfType<TopicSetData>()
                .Select(s => ContentSource.Registry.Get<PersonData>(s.Person))
                .Where(p => p.Scene == SceneNames.Silverdell && !p.Absent && !talkers.Contains(p.FigureName) && !talkers.Any(t => PeopleBook.Find(t) == p))
                .Select(p => p.FigureName).ToList();
            Assert.That(missing, Is.Empty, "people with topics but nobody to click");

            // Shopkeepers talk from their shop.
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            screens.OpenMerchant("Ironvein Smithy", new string[0], "merchant.silverdell-smith");
            Assert.That(TalkRoute.For(null, "Ironvein Smithy").Node, Is.EqualTo("Ask_DurganIronvein"));
        }

        [UnityTest]
        public IEnumerator ATownsperson_OpensOnTheirTopics_AndAskingIsRemembered()
        {
            var party = TownLifeSceneTests.TownAt(11);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            var hester = ContentSource.Registry.Get<PersonData>("person.hester-coombs");
            var route = TalkRoute.For(TalkRoute.PlaceholderNode, hester.FigureName);
            Assert.That(route.Node, Is.EqualTo("Ask_HesterCoombs"));
            Object.FindAnyObjectByType<DialogueController>().StartConversation(route.Node, hester.FigureName, route.FollowUp);
            yield return UntilOptions();
            Assert.That(Panel.Options.Select(o => o.Text), Has.Some.Contains("Ask about Jory"));
            var jory = Panel.Options.ToList().FindIndex(o => o.Text.Contains("Jory"));
            Panel.Choose(jory + 1);
            yield return null;
            yield return null;
            yield return UntilOptions();
            Assert.That(party.People.HasHeard("topic.hester.jory"), Is.True);
            Assert.That(Panel.Options.Last().Text, Does.Contain("Goodbye"));
            Panel.Choose(Panel.Options.Count);
            for (var i = 0; i < 60 && DialogueController.IsAnyOpen; i++)
            {
                if (Panel.IsWaitingOnLine)
                {
                    Panel.Continue();
                }

                yield return null;
            }

            Assert.That(DialogueController.IsAnyOpen, Is.False, "Goodbye ends it");
        }

        [UnityTest]
        public IEnumerator AStoryPerson_GetsAskAbout_AfterTheirOwnTalk()
        {
            TownLifeSceneTests.TownAt(11);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            var route = TalkRoute.For("Silverdell_Brunna", "Brunna Ironvein");
            Assert.That(route.Node, Is.EqualTo("Silverdell_Brunna"));
            Assert.That(route.FollowUp, Is.EqualTo("Ask_BrunnaIronvein_More"));

            // Any short talk will do to see the follow-up open when it ends: here, someone else's Ask-about, left at once.
            Object.FindAnyObjectByType<DialogueController>().StartConversation("Ask_PipCoombs", "Brunna Ironvein", route.FollowUp);
            yield return UntilOptions();
            Assert.That(Panel.Options.Last().Text, Does.Contain("Goodbye"));
            Panel.Choose(Panel.Options.Count);
            yield return null;
            for (var i = 0; i < 400; i++)
            {
                if (Panel.IsWaitingOnOptions && Panel.Options.Any(o => o.Text.Contains("Ask about something else")))
                {
                    break;
                }

                if (Panel.IsWaitingOnLine)
                {
                    Panel.Continue();
                }

                yield return null;
            }

            Assert.That(Panel.Options.Select(o => o.Text), Has.Some.Contains("Ask about something else"));
        }
    }
}
