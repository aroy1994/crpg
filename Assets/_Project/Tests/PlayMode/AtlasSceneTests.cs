using System.Collections;
using System.Linq;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// DD-2: the World tab of the map screen in the real game. It opens from the map, zooms (animated) through all
    /// four levels and back out, writes names on each, and shows "You are here" at Silverdell.
    /// </summary>
    public class AtlasSceneTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheWorldTab_ZoomsThroughEveryLevel_WithNamesAndYouAreHere()
        {
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MapSceneTests.Arrive(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            var map = MapSceneTests.Screens.AreaMap;
            map.Open();
            map.ShowTab(true);
            yield return null;
            var atlas = map.World;
            Assert.IsNotNull(atlas, "the World tab shows the atlas");
            Assert.IsNull(atlas.Message, "the atlas has its pictures (Crpg > Maps > Re-import Atlas)");
            Assert.AreEqual(4, atlas.Atlas.LevelCount);

            for (var level = 0; level < 4; level++)
            {
                if (level > 0)
                {
                    atlas.GoTo(level);
                    yield return OpeningSceneTests.WaitFor(() => !atlas.Animating, "the zoom to level " + level);
                }

                yield return null;
                Assert.AreEqual(level, atlas.Level);
                Assert.IsTrue(atlas.Names.Count > 0, "names on level " + level);
                Assert.IsNotNull(atlas.HereMarker, "You are here, level " + level);
            }

            Assert.IsTrue(atlas.Names.Any(n => n.text == "Silverdell"), "Silverdell is named on the Thornvale");
            atlas.GoTo(0);
            yield return OpeningSceneTests.WaitFor(() => atlas.Level == 0 && !atlas.Animating, "the zoom back out");

            map.ShowTab(false);
            Assert.IsNull(map.World, "back to this place's map");
            map.Close();
        }
    }
}
