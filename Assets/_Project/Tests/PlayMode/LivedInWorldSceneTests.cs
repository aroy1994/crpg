using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Unity.Content;
using Crpg.Unity.Exploration;
using Crpg.Unity.World;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// DD-4 to DD-6 in the real scenes: every world object is placed and bound, every examine line finds its object,
    /// and the Alt overlay names what's in view without plates on top of each other.
    /// </summary>
    public class LivedInWorldSceneTests
    {
        private static readonly (string scene, string spawn)[] Scenes =
        {
            (SceneNames.Opening, SceneNames.NewGameSpawn),
            (SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn),
            (SceneNames.Chapel, "chapel.door"),
            (SceneNames.BurntMill, "burntmill.road"),
            (SceneNames.MineUpperWorkings, "upper.from-town"),
            (SceneNames.MineDeepWorks, "deep.from-upper"),
            (SceneNames.MineBreach, "breach.from-deep"),
        };

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Crpg.Unity.Story.StoryDirector.BanterOn = true;
            GameSession.Clear();
            yield return null;
        }

        private static Crpg.UI.Party.PartyScreens Screens => Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator EveryScene_HasItsWorldObjects_ExamineLines_AndACleanAltOverlay()
        {
            var registry = ContentSource.Registry;
            foreach (var (scene, spawn) in Scenes)
            {
                GameSession.Clear();
                BreachStorySceneTests.IntoTheBreach();
                yield return MainQuestTownSceneTests.Go(scene, spawn);
                yield return new WaitForSeconds(1f);

                var placed = Object.FindObjectsByType<WorldObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(w => w.ObjectId).ToList();
                var listed = registry.OfType<WorldObjectSetData>().Where(s => s.Scene == scene).SelectMany(s => s.Objects).Select(o => o.Id).ToList();
                CollectionAssert.AreEquivalent(listed, placed, scene + ": the scene holds exactly its listed world objects (rerun Crpg > World > Place World Objects)");
                foreach (var thing in Object.FindObjectsByType<WorldObject>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    Assert.IsNotNull(thing.Searchable, thing.ObjectId + " can be searched or picked up");
                }

                var lines = registry.OfType<ExamineSetData>().Where(s => s.Scene == scene).SelectMany(s => s.Lines).Select(l => l.Id).ToList();
                var bound = Object.FindObjectsByType<Examinable>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(e => e.LineId).ToList();
                CollectionAssert.IsSubsetOf(lines, bound, scene + ": every examine line found its object");

                var screens = Screens;
                screens.ForceHighlight = true;
                yield return null;
                yield return null;
                Debug.Log($"DD-6 {scene}: {screens.Highlight.Names.Count()} names under Alt: {string.Join(", ", screens.Highlight.Names.Take(12))}");
                Assert.AreEqual(0, screens.Highlight.Overlaps, scene + ": no plate sits on another");
                screens.ForceHighlight = false;
                yield return null;
                Assert.IsFalse(screens.Highlight.Showing, "letting go of Alt hides it");

                var examinable = Object.FindObjectsByType<Examinable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault();
                if (examinable != null)
                {
                    screens.ShowExamine(examinable);
                    Assert.AreEqual(examinable.Line, screens.LastExamine);
                }
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Weather_ShowsOutdoors_FollowsTheOption_AndStaysClearIndoors()
        {
            var party = MainQuestTownSceneTests.AfterTheOpening();
            party.WeatherOverride = Crpg.Game.World.WeatherKind.Rain;
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(0.5f);
            var director = Object.FindAnyObjectByType<Crpg.Unity.World.WeatherDirector>();
            Assert.IsNotNull(director, "the town has weather");
            Assert.AreEqual(Crpg.Game.World.WeatherKind.Rain, director.Showing);
            Assert.Greater(director.RainAmount, 0.9f, "a loaded scene shows its weather at once");
            Assert.IsNotNull(GameObject.Find("Rain"), "rain falls");
            Assert.Less(Crpg.Unity.World.WeatherDirector.SunFactor, 1f);

            Crpg.Game.Settings.GameplayOptions.Weather = false;
            try
            {
                yield return null;
                Assert.AreEqual(Crpg.Game.World.WeatherKind.Clear, director.Showing, "the Weather option off: clear skies");
            }
            finally
            {
                Crpg.Game.Settings.GameplayOptions.Weather = true;
            }

            party.WeatherOverride = Crpg.Game.World.WeatherKind.Fog;
            yield return MainQuestTownSceneTests.Go(SceneNames.MineUpperWorkings, "upper.from-town");
            yield return new WaitForSeconds(0.5f);
            director = Object.FindAnyObjectByType<Crpg.Unity.World.WeatherDirector>();
            Assert.AreEqual(Crpg.Game.World.WeatherKind.Clear, director.Showing, "no fog in the mine");
        }

        private static bool InView(Transform who, Vector3 spot)
        {
            var eye = who.position + (Vector3.up * 1.6f);
            var target = spot + (Vector3.up * 0.6f);
            return Physics.RaycastAll(eye, (target - eye).normalized, Vector3.Distance(eye, target), ~0, QueryTriggerInteraction.Ignore)
                .All(h => h.collider.transform.IsChildOf(who) || h.collider.GetComponentInParent<Crpg.Unity.Exploration.Searchable>() != null);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator TwoSeenThefts_InSilverdell_BringSergeantMoss()
        {
            var party = MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(1f);
            var screens = Screens;
            // A townsperson with nothing between their eyes and the spot in front of them (some face a wall or a stall).
            var watcher = Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None)
                .Where(i => i.Kind == InteractableKind.Talk && i.gameObject.activeInHierarchy && i.GetComponentInChildren<Renderer>() != null && !i.name.StartsWith("Readable"))
                .OrderBy(i => i.name)
                .First(i => InView(i.transform, i.transform.position + (i.transform.forward * 1.5f)));
            var owned = Object.FindObjectsByType<WorldObject>(FindObjectsSortMode.None).Where(w => w.Owner != null && w.Searchable != null).Take(2).ToList();
            Assert.AreEqual(2, owned.Count, "Silverdell has owned things");

            // Right under a townsperson's nose.
            var spot = watcher.transform.position + (watcher.transform.forward * 1.5f);
            owned[0].transform.position = spot;
            owned[1].transform.position = spot + (watcher.transform.right * 0.8f);
            Physics.SyncTransforms();
            // GG-3: a small thing is palmed past an onlooker on a good Thievery roll; this test is about being seen.
            Crpg.Unity.Exploration.ExplorationController.Instance.Roller = new ExplorationSceneTests.FixedDice(1);

            Assert.IsFalse(screens.JudgeTheft(owned[0].Searchable), "the first seen theft: a shout, no sergeant yet");
            Assert.IsTrue(screens.LastTheft.Seen, "the townsperson saw it");
            Assert.IsTrue(party.Flags.GetBool(Crpg.Game.Theft.TheftRules.TheftSeenFlag), "barks can react");
            Assert.IsTrue(screens.JudgeTheft(owned[1].Searchable), "the second seen theft in town brings Moss");
            yield return null;
            var dialogue = Object.FindAnyObjectByType<Crpg.Unity.Dialogue.DialogueController>();
            Assert.IsTrue(dialogue.IsRunning, "Sergeant Moss confronts the party");
        }
    }
}
