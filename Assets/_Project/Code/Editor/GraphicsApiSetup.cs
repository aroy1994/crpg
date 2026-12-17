using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Crpg.Editor
{
    /// <summary>
    /// DD-0: the Windows player tries Direct3D 11 first and Direct3D 12 second. Since 15 Dec 2026 every build hung at
    /// startup under Direct3D 12 on the owner's laptop (no window, the log stops after engine init) while
    /// <c>-force-d3d11</c> worked, so D3D11 leads and D3D12 stays as the fallback. The owner approved this
    /// ProjectSettings change. Batch mode: <c>-executeMethod Crpg.Editor.GraphicsApiSetup.ApplyFromCommandLine</c>.
    /// </summary>
    public static class GraphicsApiSetup
    {
        public static readonly GraphicsDeviceType[] WindowsApis = { GraphicsDeviceType.Direct3D11, GraphicsDeviceType.Direct3D12 };

        /// <summary>True when the Windows player's API list is exactly <see cref="WindowsApis"/>, in that order.</summary>
        public static bool IsApplied()
        {
            if (PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64))
            {
                return false;
            }

            return PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64).SequenceEqual(WindowsApis);
        }

        [MenuItem("CRPG/Build/Use Direct3D 11 First")]
        public static void Apply()
        {
            if (IsApplied())
            {
                Debug.Log("Graphics APIs already Direct3D 11, Direct3D 12.");
                return;
            }

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, WindowsApis);
            AssetDatabase.SaveAssets();
            Debug.Log("Graphics APIs set: Direct3D 11, Direct3D 12.");
        }

        public static void ApplyFromCommandLine()
        {
            try
            {
                Apply();
                EditorApplication.Exit(IsApplied() ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
