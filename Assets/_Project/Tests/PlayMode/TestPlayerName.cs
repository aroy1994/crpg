#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.TestTools;
using UnityEngine.TestTools;

[assembly: TestPlayerBuildModifier(typeof(Crpg.Tests.PlayMode.TestPlayerName))]
[assembly: PostBuildCleanup(typeof(Crpg.Tests.PlayMode.TestPlayerName))]

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// AA-2: the test player is built under its own product name, so Unity's own files for it (Player.log, crash
    /// dumps) go to "Roy Games/CRPG Tests" and not into the real game's data folder. The name is put back as soon as
    /// the build is done; the release build refuses to run if it ever isn't (see PlayerBuild).
    /// </summary>
    public sealed class TestPlayerName : ITestPlayerBuildModifier, IPostBuildCleanup
    {
        public const string GameName = "CRPG";
        public const string TestName = "CRPG Tests";

        public BuildPlayerOptions ModifyOptions(BuildPlayerOptions playerOptions)
        {
            PlayerSettings.productName = TestName;
            return playerOptions;
        }

        public void Cleanup()
        {
            if (PlayerSettings.productName == TestName)
            {
                PlayerSettings.productName = GameName;
            }
        }
    }
}
#endif
