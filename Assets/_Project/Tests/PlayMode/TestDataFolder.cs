using System.IO;
using UnityEngine;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// AA-2: a test run in the built player keeps everything it writes (logs, options, saves, its result file) in a
    /// folder of its own under the system's temp folder, so it can run while someone plays another copy of the game.
    /// This assembly is only in the test player, never in a release build.
    /// </summary>
    public static class TestDataFolder
    {
        public static string Path => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "crpg-test-data");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void UseIt()
        {
            if (Application.isEditor || Crpg.Game.Saves.DataFolder.Override != null)
            {
                return;
            }

            Directory.CreateDirectory(Path);
            Crpg.Game.Saves.DataFolder.Override = Path;
        }
    }
}
