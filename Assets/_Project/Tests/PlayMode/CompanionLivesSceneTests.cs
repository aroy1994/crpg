using System.Collections;
using System.Linq;
using Crpg.Game.Exploration;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// FF-11: a companion waiting at camp stands in the valley where their day puts them, with their own model, to click;
    /// talking to them can bring them back on the spot, and then they're with the party, not out there.
    /// </summary>
    public class CompanionLivesSceneTests
    {
        private const string Wren = "companion.wren-ashby";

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
        public IEnumerator WrenAtCamp_IsOutInTheValley_AndComesAlongWhenAsked()
        {
            var party = TownLifeSceneTests.TownAt(14);
            party.JoinParty(Wren);
            party.Swap(party.FindCompanion(Wren), null, true);
            Assert.AreEqual(1, party.Camp.Count);
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1.5f);

            var director = CompanionLivesDirector.Instance;
            Assert.IsNotNull(director, "every town scene has the companions' lives");
            director.Refresh(true);
            var figure = director.FigureOf(Wren);
            Assert.IsNotNull(figure, "Wren is out in the valley");
            Assert.IsTrue(figure.activeSelf, "and up and about at two in the afternoon");
            var spot = RoutineSpot.Find(director.Places[Wren].Spot);
            Assert.IsNotNull(spot, director.Places[Wren].Spot);
            Assert.Less(Vector3.Distance(figure.transform.position, spot.transform.position), 8f);
            Assert.IsTrue(figure.GetComponentsInChildren<Renderer>().Any(), "her own model (or a stand-in)");
            var click = figure.GetComponent<Interactable>();
            Assert.AreEqual("World_Wren", click.YarnNode);

            var controller = Object.FindAnyObjectByType<DialogueController>();
            controller.StartConversation("World_Wren", figure.name);
            var panel = Object.FindAnyObjectByType<Crpg.UI.Dialogue.DialoguePanel>();
            for (var i = 0; i < 200 && !panel.IsWaitingOnOptions; i++)
            {
                if (panel.IsWaitingOnLine)
                {
                    panel.Continue();
                }

                yield return null;
            }

            panel.Choose(1);
            for (var i = 0; i < 200 && DialogueController.IsAnyOpen; i++)
            {
                if (panel.IsWaitingOnLine)
                {
                    panel.Continue();
                }

                yield return null;
            }

            Assert.IsTrue(party.Members.Any(m => m.Build.CompanionId == Wren), "back in the party on the spot");
            director.Refresh(true);
            Assert.IsNull(director.FigureOf(Wren), "and no longer out in the valley");
        }
    }
}
