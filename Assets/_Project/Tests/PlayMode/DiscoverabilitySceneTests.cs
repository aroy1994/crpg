using System.Collections;
using System.Linq;
using Crpg.Game.Travel;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using static Crpg.Tests.PlayMode.DialogueDriver;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// PT-3 (playtest #8): the owner couldn't find how to travel or how to go into buildings. At a road's end a Travel
    /// button stands over the way out and opens the travel map; the map has a Travel button; every door in town reads
    /// "Enter: the place". Pointing at a door (needs a screen) brightens it, shows its label and the door cursor.
    /// </summary>
    public class DiscoverabilitySceneTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            SaveFolderSetup.UseTestOptions();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameSession.Clear();
            SaveFolderSetup.UseTestOptions();
            yield return null;
        }

        private static Crpg.UI.Party.PartyScreens Screens => Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();

        [UnityTest]
        public IEnumerator AtARoadsEnd_ATravelButtonShows_AndOpensTheTravelMap()
        {
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.BurntMill, "burntmill.road");
            yield return new WaitForSeconds(0.5f);

            var exit = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None).Single(i => i.Kind == InteractableKind.Exit && i.TargetScene == SceneNames.Silverdell);
            StringAssert.Contains(WayLabels.ExitLine, exit.HoverText, "the label says how to go and how to travel");
            Assert.IsFalse(exit.IsDoorway);

            // Far off: no button. At the way out: the button stands over it.
            OpeningSceneTests.Warp(exit.transform.position + new Vector3(0f, 0f, 25f));
            yield return new WaitForSeconds(0.3f);
            Assert.IsNull(Screens.TravelButtonFor, "no Travel button far from the road's end");
            OpeningSceneTests.Warp(exit.transform.position + new Vector3(0f, 0f, 3f));
            yield return WaitFor(() => Screens.TravelButtonFor == exit, "the Travel button at the road's end");
            Assert.AreEqual(WayLabels.TravelButton, Screens.TravelButton.text);

            // It does what Shift-click does: the travel map.
            Screens.TravelFromWay();
            yield return null;
            Assert.IsTrue(Screens.AreaMap.IsOpen, "the map opened");
            Assert.IsTrue(Screens.AreaMap.WorldTabShown, "on the World tab");
            Assert.IsNotNull(Screens.AreaMap.World?.Travel, "with the travel layer");
            Assert.IsNull(Screens.TravelButtonFor, "the button steps aside while the map is open");

            // The map screen has its own Travel button, on this place's tab too.
            Screens.AreaMap.ShowTab(false);
            yield return null;
            Assert.IsNotNull(Screens.AreaMap.Screen.Q<Button>("map-travel"), "a Travel button on the map");
            Screens.AreaMap.Close();
        }

        [UnityTest]
        public IEnumerator EveryTownDoor_SaysEnter_AndPointingAtOne_BrightensIt_WithTheDoorCursor()
        {
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(0.5f);

            var doors = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None).Where(i => i.Kind == InteractableKind.Door).ToList();
            Assert.IsNotEmpty(doors, "the town has doors");
            foreach (var door in doors)
            {
                Assert.IsTrue(door.IsDoorway);
                var leadsOut = door.GetComponent<HomeDoor>() is HomeDoor home && home.LeadsOut;
                Assert.AreEqual(WayLabels.Door(door.DisplayName, leadsOut), door.HoverText, door.name);
            }

            var chapel = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None).Single(i => i.Kind == InteractableKind.Exit && i.TargetScene == SceneNames.Chapel);
            StringAssert.StartsWith(WayLabels.EnterPrefix, chapel.HoverText, "the chapel's door reads as a door");

            // Pointing needs a screen (real Input System events).
            VirtualInput.RequireScreen();
            var street = doors.Where(d => !(d.GetComponent<HomeDoor>() is HomeDoor h && h.LeadsOut))
                .OrderBy(d => Vector3.Distance(d.transform.position, Object.FindAnyObjectByType<PartyController>().Leader.transform.position)).First();
            OpeningSceneTests.Warp(street.transform.position + new Vector3(0f, 0f, -4f));
            yield return new WaitForSeconds(0.5f);
            yield return VirtualInput.Point(VirtualInput.ScreenPointOf(street.GetComponent<Collider>().bounds.center));
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(street.HoverText, Screens.HoverName, "the label beside the pointer");
            Assert.IsTrue(GameCursor.OverDoor, "the door cursor");
            Assert.AreSame(street, DoorHighlight.Lit, "the door brightens");

            yield return VirtualInput.Point(new Vector2(4f, 4f));
            yield return new WaitForSeconds(0.2f);
            Assert.IsNull(DoorHighlight.Lit, "and goes back when the pointer leaves");
        }
    }
}
