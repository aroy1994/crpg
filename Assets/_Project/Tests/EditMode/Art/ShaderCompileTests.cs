using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Crpg.Tests.EditMode.Art
{
    /// <summary>U-4: our own shaders compile (a broken one draws magenta in the game and logs nothing in batch builds).</summary>
    public class ShaderCompileTests
    {
        [TestCase("Crpg/World/Painted")]
        [TestCase("Crpg/World/Lit")]
        [TestCase("Crpg/Art/FigureLit")]
        [TestCase("Crpg/Effects/Ghost")]
        [TestCase("Crpg/Effects/FrostOverlay")]
        [TestCase("Crpg/Effects/SumpSlime")]
        [TestCase("Crpg/Effects/SoftGlow")]
        [TestCase("Crpg/Effects/HitFlash")]
        [TestCase("Crpg/Effects/SoftShade")]
        public void Compiles(string name)
        {
            var shader = Shader.Find(name);
            Assert.IsNotNull(shader, name);

            // The story scenes use exponential-squared fog: compile that variant too, not just the default one.
            foreach (var fog in new[] { "FOG_EXP2", "FOG_LINEAR" })
            {
                var material = new Material(shader);
                material.EnableKeyword(fog);
                for (var pass = 0; pass < shader.passCount; pass++)
                {
                    ShaderUtil.CompilePass(material, pass, true);
                }

                Object.DestroyImmediate(material);
            }

            var errors = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)
                .Select(m => $"{m.message} (line {m.line}, {m.platform})").ToList();
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), name + " has an error");
        }
    }
}
