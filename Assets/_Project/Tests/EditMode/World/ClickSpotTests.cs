using System.IO;
using System.Linq;
using Crpg.Editor.Dressing;
using Crpg.Editor.World;
using Crpg.Game.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Crpg.Tests.EditMode.World
{
    /// <summary>
    /// H-15: in every story scene, each activity spot (the chapel's altars, candles and tithe box among them) and each
    /// seat the party can use has a click box the hover ray sees, a name beside the pointer, and nothing over it.
    /// </summary>
    public class ClickSpotTests
    {
        [TestCaseSource(typeof(GroundingCheck), nameof(GroundingCheck.StoryScenes))]
        public void EverySpot_CanBePointedAt_AndNamesItself(string scene)
        {
            var path = AssetDatabase.FindAssets("t:Scene " + scene).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == scene);
            Assert.IsNotNull(path, scene);
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var seats = Comfort.Settings(TestContent.Loaded.Registry).Touch.SeatKinds;
            CollectionAssert.IsEmpty(ClickSpotCheck.Check(seats), scene);
        }

        [Test]
        public void TheChapelsSpots_AreAllInItsScene()
        {
            var path = AssetDatabase.FindAssets("t:Scene Chapel_StWendel").Select(AssetDatabase.GUIDToAssetPath).First(p => Path.GetFileNameWithoutExtension(p) == "Chapel_StWendel");
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var placed = ClickSpotCheck.PlacedActivityIds().ToList();
            var wanted = TestContent.Loaded.Registry.Get<Crpg.Data.ActivitySetData>("activities.chapel").Spots.Select(s => s.Id);
            CollectionAssert.IsSubsetOf(wanted, placed);
        }
    }
}
