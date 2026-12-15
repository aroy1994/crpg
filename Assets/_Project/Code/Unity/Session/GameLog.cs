using System;
using Crpg.Game.Diagnostics;
using UnityEngine;

namespace Crpg.Unity.Session
{
    /// <summary>
    /// V-5: sends Unity's log to the game's own log file (<see cref="LogWriter"/>) in the data folder's Logs folder.
    /// Only in the built game: the editor and the test runs keep to the Console, so they don't fill the owner's folder.
    /// </summary>
    public static class GameLog
    {
        private static LogWriter _writer;

        /// <summary>The log file of this run, or null in the editor.</summary>
        public static string FilePath => _writer?.FilePath;

        /// <summary>"CRPG 0.1.0" and so on: the first line of the log, also shown on the main menu.</summary>
        public static string VersionLine => $"{Application.productName} {Application.version}";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Start()
        {
            if (Application.isEditor)
            {
                return;
            }

            Open(Crpg.Game.Saves.DataFolder.Persistent(Application.persistentDataPath));
        }

        /// <summary>Opens the log in <paramref name="dataFolder"/>/Logs and starts writing to it (the built game does this itself).</summary>
        public static void Open(string dataFolder)
        {
            Close();
            try
            {
                var header = $"{VersionLine} (Unity {Application.unityVersion}) on {SystemInfo.operatingSystem}, {SystemInfo.graphicsDeviceName}, {SystemInfo.systemMemorySize} MB";
                _writer = new LogWriter(dataFolder, header, DateTime.Now);
                Application.logMessageReceivedThreaded += OnLog;
                Application.quitting += Close;
                // AA-4: say when and why the game closes, so a game that closes by itself can be traced in the log.
                Application.wantsToQuit -= OnWantsToQuit;
                Application.wantsToQuit += OnWantsToQuit;
            }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException)
            {
                // No log is better than no game.
                _writer = null;
                Debug.LogWarning("Couldn't open the log file: " + e.Message);
            }
        }

        private static bool OnWantsToQuit()
        {
            Debug.Log($"The game was asked to close (frame {Time.frameCount}, {Time.realtimeSinceStartup:0.0} s after start).");
            return true;
        }

        public static void Close()
        {
            Application.logMessageReceivedThreaded -= OnLog;
            Application.quitting -= Close;
            _writer?.Dispose();
            _writer = null;
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            var severe = type != LogType.Log;
            _writer?.Write(type.ToString(), message, stack, severe, DateTime.Now);
        }
    }
}
