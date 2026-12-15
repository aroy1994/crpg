using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crpg.Tests.EditMode.Art
{
    /// <summary>Y-1: the Blender models' review scene is a developer scene, and their materials use our world shaders.</summary>
    public class BlenderModelsTests
    {
        // The same paths as BlenderModelsImporter (this assembly does not reference the editor tools).
        private const string ScenePath = "Assets/_Project/Scenes/Dev/BlenderModelsReview.unity";
        private const string TargetRoot = "Assets/_Project/Art/Generated/Blender";
        private const string PaintedShader = "Crpg/World/Painted";

        [Test]
        public void ReviewSceneExistsAndStaysOutOfTheBuild()
        {
            Assert.IsTrue(File.Exists(ScenePath), "the review scene is missing");
            var inBuild = EditorBuildSettings.scenes.Select(s => s.path).Where(p => p.Contains("/Scenes/Dev/")).ToList();
            Assert.IsEmpty(inBuild, "developer scenes must not be in the build: " + string.Join(", ", inBuild));
        }

        [Test]
        public void EveryModelMaterialUsesAWorldShader()
        {
            // CC-1: the painted shader before the art switch, URP Lit or Crpg/World/Lit after it.
            var allowed = new[] { PaintedShader, "Universal Render Pipeline/Lit", "Crpg/World/Lit" };
            var guids = AssetDatabase.FindAssets("t:Material", new[] { TargetRoot });
            Assert.Greater(guids.Length, 400, "the committed materials are missing");
            var wrong = guids.Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !allowed.Contains(AssetDatabase.LoadAssetAtPath<Material>(p).shader.name)).ToList();
            Assert.IsEmpty(wrong, string.Join(", ", wrong.Take(10)));
        }

        [Test]
        public void PaintedShaderCompilesWithTheBakedMaps()
        {
            var shader = Shader.Find(PaintedShader);
            var material = new Material(shader);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_MASKMAP");
            material.EnableKeyword("_EMISSIONMAP");
            material.EnableKeyword("FOG_EXP2");
            for (var pass = 0; pass < shader.passCount; pass++)
            {
                ShaderUtil.CompilePass(material, pass, true);
            }

            Object.DestroyImmediate(material);
            var errors = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)
                .Select(m => $"{m.message} (line {m.line})").ToList();
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }
    }
}
