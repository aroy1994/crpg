using System;
using System.IO;
using System.Linq;
using Crpg.Game.Saves;
using UnityEditor;
using UnityEngine;

namespace Crpg.Editor
{
    /// <summary>
    /// AA-2: a test run started from the command line (-batchmode -runTests) keeps the game's options, saves, portraits
    /// and logs in a folder of its own under the system's temp folder. Without this the tests read the player's real
    /// options file (so a hint the player had already seen made a test fail) and could write beside their saves.
    /// Playing in the editor by hand is unchanged.
    /// </summary>
    public static class TestRunDataFolder
    {
        private const string ClearedKey = "Crpg.TestRunDataFolder.Cleared";

        public static string Path => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "crpg-test-data-editor");

        [InitializeOnLoadMethod]
        private static void UseIt()
        {
            if (!Application.isBatchMode || !Environment.GetCommandLineArgs().Contains("-runTests") || DataFolder.Override != null)
            {
                return;
            }

            // Once per editor run (this method runs again after every script reload): start from an empty folder, so one
            // run's options can't change the next run's results.
            if (!SessionState.GetBool(ClearedKey, false))
            {
                SessionState.SetBool(ClearedKey, true);
                try
                {
                    if (Directory.Exists(Path))
                    {
                        Directory.Delete(Path, true);
                    }
                }
                catch (IOException)
                {
                    // Another run still holds a file: keep going with what is there.
                }
            }

            Directory.CreateDirectory(Path);
            DataFolder.Override = Path;
        }
    }
}
