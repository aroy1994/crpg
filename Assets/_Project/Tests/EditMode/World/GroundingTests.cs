using System.IO;
using System.Linq;
using Crpg.Editor.Dressing;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Crpg.Tests.EditMode.World
{
    /// <summary>DD-7: in every story scene, nothing of the set dressing or world objects floats or sinks, and each scene is dressed.</summary>
    public class GroundingTests
    {
        [TestCaseSource(typeof(GroundingCheck), nameof(GroundingCheck.StoryScenes))]
        public void NothingFloatsOrSinks_AndTheSceneIsDressed(string scene)
        {
            var path = AssetDatabase.FindAssets("t:Scene " + scene).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == scene);
            Assert.IsNotNull(path, scene);
            var open = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Assert.IsTrue(open.GetRootGameObjects().Any(g => g.name == DressingPlacer.RootName), scene + " has its set dressing (Crpg > World > Place Set Dressing)");
            var problems = GroundingCheck.Check().Where(p => p.strict).Select(p => p.what).ToList();
            CollectionAssert.IsEmpty(problems, scene);
        }
    }
}
