using System.Linq;
using Crpg.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crpg.Tests.EditMode.Art
{
    /// <summary>CC-1.3: the ground shader compiles in each of its modes (a broken one draws magenta and logs nothing in a batch build).</summary>
    public class Blender2ShaderTests
    {
        [TestCase("")]
        [TestCase(Blender2Shaders.GroundSplatKeyword)]
        [TestCase(Blender2Shaders.GroundPatchKeyword)]
        [TestCase(Blender2Shaders.GroundPatchKeyword + " " + Blender2Shaders.GroundEdgeKeyword)]
        public void TheGroundShaderCompiles(string keywords)
        {
            var shader = Shader.Find(Blender2Shaders.Ground);
            Assert.IsNotNull(shader, Blender2Shaders.Ground);
            foreach (var fog in new[] { "FOG_EXP2", "FOG_LINEAR" })
            {
                var material = new Material(shader);
                material.EnableKeyword(fog);
                foreach (var keyword in keywords.Split(' ').Where(k => k.Length > 0))
                {
                    material.EnableKeyword(keyword);
                }

                for (var pass = 0; pass < shader.passCount; pass++)
                {
                    ShaderUtil.CompilePass(material, pass, true);
                }

                Object.DestroyImmediate(material);
            }

            var errors = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)
                .Select(m => $"{m.message} (line {m.line}, {m.platform})").ToList();
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
        }

        [Test]
        public void TheGroundShaderHasEveryPropertyTheBuilderSets()
        {
            var shader = Shader.Find(Blender2Shaders.Ground);
            Assert.IsNotNull(shader, Blender2Shaders.Ground);
            var material = new Material(shader);
            var names = Blender2Shaders.LayerMap.Concat(Blender2Shaders.LayerNormal).Concat(Blender2Shaders.LayerMask)
                .Concat(Blender2Shaders.LayerTiling).Concat(Blender2Shaders.LayerTint)
                .Concat(new[] { Blender2Shaders.PatchAmount, Blender2Shaders.PatchScale, Blender2Shaders.MacroStrength, Blender2Shaders.MacroScale, Blender2Shaders.EdgeWidth, Blender2Shaders.SplatToggle, Blender2Shaders.PatchToggle, Blender2Shaders.EdgeToggle });
            var missing = names.Where(n => !material.HasProperty(n)).ToList();
            Object.DestroyImmediate(material);
            Assert.IsEmpty(missing, string.Join(", ", missing));
        }
    }
}
