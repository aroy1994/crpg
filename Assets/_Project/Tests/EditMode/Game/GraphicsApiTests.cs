using Crpg.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Rendering;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>DD-0: the Windows player must start on Direct3D 11 (Direct3D 12 hung at startup on the owner's laptop).</summary>
    public class GraphicsApiTests
    {
        [Test]
        public void WindowsPlayerUsesDirect3D11FirstThenDirect3D12()
        {
            Assert.IsFalse(PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64), "Auto Graphics API is on for Windows");
            var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);
            Assert.AreEqual(new[] { GraphicsDeviceType.Direct3D11, GraphicsDeviceType.Direct3D12 }, apis);
            Assert.IsTrue(GraphicsApiSetup.IsApplied());
        }
    }
}
