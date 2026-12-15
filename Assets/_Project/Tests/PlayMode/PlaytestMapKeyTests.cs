using System.Collections;
using System.Linq;
using Crpg.Game.Settings;
using Crpg.Unity.Interface;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// BB-6: the map by real key presses and clicks. These run in the built player (the fixture's name puts it in the
    /// built-player test filter); in the editor's batch runs key presses never arrive, so MapSceneTests opens the map
    /// directly there.
    /// </summary>
    public class PlaytestMapKeyTests
    {
        private const string BarnQuest = "quest.s6-tithe-barn";

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            VirtualInput.RequireScreen();
            RequirePlayer();
            GameSession.Clear();
            StoryDirector.BanterOn = false;
            GameplayOptions.Hints = false;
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

        private static void RequirePlayer()
        {
#if UNITY_EDITOR
            Assert.Ignore("Key presses only arrive in the built player (-testPlatform StandaloneWindows64).");
#endif
        }

        [UnityTest]
        public IEnumerator M_OpensTheMap_AndMOrEscClosesIt()
        {
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MapSceneTests.Arrive(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            var map = MapSceneTests.Screens.AreaMap;
            Assert.IsFalse(map.IsOpen, "the map starts closed");

            yield return VirtualInput.Press(Key.M);
            Assert.IsTrue(map.IsOpen, "M opens the map");
            Assert.IsTrue(UiPointer.IsMenuOpen(), "the open map holds clicks and keys, as a menu does");

            yield return VirtualInput.Press(Key.M);
            Assert.IsFalse(map.IsOpen, "M closes it");

            yield return VirtualInput.Press(Key.M);
            yield return VirtualInput.Press(Key.Escape);
            Assert.IsFalse(map.IsOpen, "Esc closes it");
            Assert.IsFalse(MapSceneTests.Screens.GameMenu.IsOpen, "and that Esc doesn't also open the menu");
        }

        [UnityTest]
        public IEnumerator ClickingAPin_FollowsThatObjective()
        {
            var party = MainQuestTownSceneTests.AfterTheOpening();
            party.Quests.Start(BarnQuest);
            yield return MapSceneTests.Arrive(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return VirtualInput.Press(Key.M);
            yield return null;
            var barn = MapSceneTests.Screens.AreaMap.Pins.First(p => p.pin.Quest.Id == BarnQuest);
            yield return VirtualInput.ClickButton(barn.button, "the tithe barn's pin");
            Assert.AreEqual(BarnQuest, party.Quests.TrackedQuest, "a click on a pin follows it");
            Assert.IsTrue(MapSceneTests.Screens.AreaMap.IsOpen, "and the map stays open");
        }
    }
}
