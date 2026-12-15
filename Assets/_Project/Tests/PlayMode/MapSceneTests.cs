using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Settings;
using Crpg.Game.Story;
using Crpg.UI.Exploration;
using Crpg.UI.Party;
using Crpg.Unity.Interface;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// BB-6: the map screen and the objective marker in the real scenes. M opens the map in every story area (and
    /// says so plainly where there is none), M or Esc closes it, the open objectives are pinned, following one moves
    /// the marker, and the "Objective markers" option hides it. These need the maps baked (CRPG > Bake Maps).
    /// </summary>
    public class MapSceneTests
    {
        private const string MainQuest = "quest.unwritten-door";
        private const string BarnQuest = "quest.s6-tithe-barn";

        /// <summary>Every story scene, with a spawn point to arrive at.</summary>
        private static readonly (string scene, string spawn)[] StoryScenes =
        {
            (SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn),
            (SceneNames.BurntMill, "burntmill.road"),
            (SceneNames.MineUpperWorkings, "upper.from-town"),
            (SceneNames.MineDeepWorks, "deep.from-upper"),
            (SceneNames.MineBreach, "breach.from-deep"),
            (SceneNames.Opening, "opening.gallery"),
            (SceneNames.Chapel, "chapel.door"),
        };

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            StoryDirector.BanterOn = false;
            GameplayOptions.Hints = false;
            GameplayOptions.ObjectiveMarkers = true;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            StoryDirector.BanterOn = true;
            GameplayOptions.Apply(Crpg.Unity.Settings.OptionsService.Current.Gameplay);
            GameSession.Clear();
            yield return null;
        }

        private static PartyScreens Screens => Object.FindAnyObjectByType<PartyScreens>();

        private static IEnumerator Arrive(string scene, string spawn)
        {
            yield return MainQuestTownSceneTests.Go(scene, spawn);
            yield return OpeningSceneTests.WaitFor(() => Screens != null && Screens.AreaMap != null && !HudLayout.Loading, "the screens in " + scene);
            yield return new WaitForSeconds(0.5f);
        }

        [UnityTest]
        public IEnumerator M_OpensTheMap_InEveryStoryArea_AndMOrEscClosesIt()
        {
            MainQuestTownSceneTests.AfterTheOpening();
            foreach (var (scene, spawn) in StoryScenes)
            {
                yield return Arrive(scene, spawn);
                var map = Screens.AreaMap;
                Assert.IsFalse(map.IsOpen, scene + ": the map starts closed");

                yield return VirtualInput.Press(Key.M);
                Assert.IsTrue(map.IsOpen, scene + ": M opens the map");
                Assert.IsTrue(UiPointer.IsMenuOpen(), scene + ": the open map holds clicks and keys, as a menu does");
                Assert.IsNotNull(map.Map, scene + " has a map file");
                if (map.Map.HasPicture)
                {
                    Assert.IsNotNull(MapView.Picture(map.Map), scene + ": the picture is baked (CRPG > Bake Maps)");
                    Assert.IsNull(map.Message, scene + ": a map, not a message");
                    Assert.IsNotNull(map.PartyMarker, scene + ": the party is marked");
                    Assert.AreEqual(map.Map.Places.Count, map.Screen.Query<Label>(className: "map-place").ToList().Count, scene + ": every named place is written on it");
                }
                else
                {
                    StringAssert.Contains("no map", map.Message, scene + ": says plainly that there is none");
                }

                yield return VirtualInput.Press(Key.M);
                Assert.IsFalse(map.IsOpen, scene + ": M closes it");
                Assert.IsFalse(UiPointer.IsMenuOpen());

                yield return VirtualInput.Press(Key.M);
                yield return VirtualInput.Press(Key.Escape);
                Assert.IsFalse(map.IsOpen, scene + ": Esc closes it");
                Assert.IsFalse(Screens.GameMenu.IsOpen, scene + ": and that Esc doesn't also open the menu");
            }
        }

        [UnityTest]
        public IEnumerator OpenObjectives_ArePinned_AndFollowingOneMovesTheMarker()
        {
            var party = MainQuestTownSceneTests.AfterTheOpening();
            party.Quests.Start(BarnQuest);
            yield return Arrive(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            var screens = Screens;

            // With no choice made, the main quest is followed: Lady Thorne, at the manor.
            yield return new WaitForSeconds(0.7f);
            Assert.IsNotNull(screens.Objective.Target, "the marker has somewhere to point");
            Assert.AreEqual("Lady Elinor Thorne", screens.Objective.Target.Name);
            Assert.IsTrue(screens.Objective.CompassShown, "the objective is on the compass");

            screens.AreaMap.Open();
            yield return null;
            var pins = screens.AreaMap.Pins;
            Assert.IsTrue(pins.Any(p => p.pin.Quest.Id == MainQuest && p.button.ClassListContains("map-pin--tracked")), "the followed objective's pin stands out");
            var barn = pins.FirstOrDefault(p => p.pin.Quest.Id == BarnQuest);
            Assert.IsNotNull(barn.button, "the side quest's objective is pinned too");
            Assert.IsFalse(barn.button.ClassListContains("map-pin--tracked"));

            screens.AreaMap.Track(BarnQuest, barn.pin.Objective.Id);
            Assert.AreEqual(BarnQuest, party.Quests.TrackedQuest);
            Assert.IsTrue(screens.AreaMap.Pins.Any(p => p.pin.Quest.Id == BarnQuest && p.button.ClassListContains("map-pin--tracked")), "the map redraws with the new choice");
            screens.AreaMap.Close();
            screens.Objective.Refresh();
            yield return null;
            yield return null;
            Assert.AreEqual("Tithe barn", screens.Objective.Target.Name, "the marker follows the choice");

            // The option turns the markers off, and back on.
            GameplayOptions.ObjectiveMarkers = false;
            yield return null;
            yield return null;
            Assert.IsFalse(screens.Objective.CompassShown);
            Assert.IsFalse(screens.Objective.EdgeShown);
            GameplayOptions.ObjectiveMarkers = true;
            yield return null;
            yield return null;
            Assert.IsTrue(screens.Objective.CompassShown);

            // Hidden while a menu is open.
            screens.GameMenu.Open();
            yield return null;
            yield return null;
            Assert.IsFalse(screens.Objective.CompassShown, "no markers behind the Esc menu");
            screens.GameMenu.Close();
        }

        [UnityTest]
        public IEnumerator AnObjectiveInAnotherScene_PointsAtTheWayOut()
        {
            // Stage "summoned": Lady Thorne is in Silverdell; from inside the chapel the way there is its door.
            MainQuestTownSceneTests.AfterTheOpening();
            yield return Arrive(SceneNames.Chapel, "chapel.cot");
            yield return new WaitForSeconds(0.7f);
            var target = Screens.Objective.Target;
            Assert.IsNotNull(target, "the chapel's exits are baked");
            Assert.IsTrue(target.IsExit);
            Assert.AreEqual("Door to Old Dell", target.Name);
        }

        [UnityTest]
        public IEnumerator ClickingAPin_FollowsThatObjective()
        {
            VirtualInput.RequireScreen();
            var party = MainQuestTownSceneTests.AfterTheOpening();
            party.Quests.Start(BarnQuest);
            yield return Arrive(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return VirtualInput.Press(Key.M);
            yield return null;
            var barn = Screens.AreaMap.Pins.First(p => p.pin.Quest.Id == BarnQuest);
            yield return VirtualInput.ClickButton(barn.button, "the tithe barn's pin");
            Assert.AreEqual(BarnQuest, party.Quests.TrackedQuest, "a click on a pin follows it");
            Assert.IsTrue(Screens.AreaMap.IsOpen, "and the map stays open");
        }
    }
}
