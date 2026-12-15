using System;
using System.IO;

namespace Crpg.Game.Saves
{
    /// <summary>
    /// AA-2: one switch that moves everything the game writes (saves, portraits, exports, options, logs) into a
    /// folder of its own, so a test run can never touch a player's real files while they are playing another copy.
    /// Start the game with <c>-saveRoot &lt;path&gt;</c>, or set <see cref="Override"/> before anything is read.
    /// Without it the game uses Documents/CRPG and Unity's own data folder, as always.
    /// </summary>
    public static class DataFolder
    {
        // AA-4: not "-dataFolder". That is one of Unity's own launch arguments, and Windows Defender closes any Unity
        // game started with it (it treats it as an attack on the Unity player, CVE-2025-59489).
        public const string Flag = "-saveRoot";

        private static string _override;
        private static bool _argumentRead;

        /// <summary>The test folder, or null for the player's real folders.</summary>
        public static string Override
        {
            get
            {
                if (_override == null && !_argumentRead)
                {
                    _argumentRead = true;
                    _override = FromArguments(Environment.GetCommandLineArgs());
                }

                return _override;
            }

            set
            {
                _argumentRead = true;
                _override = string.IsNullOrWhiteSpace(value) ? null : value;
            }
        }

        /// <summary>The path after <see cref="Flag"/>, or null when it isn't there (or has no path after it).</summary>
        public static string FromArguments(string[] arguments)
        {
            if (arguments == null)
            {
                return null;
            }

            var index = Array.IndexOf(arguments, Flag);
            if (index < 0 || index + 1 >= arguments.Length || arguments[index + 1].StartsWith("-"))
            {
                return null;
            }

            return Path.GetFullPath(arguments[index + 1]);
        }

        /// <summary>Where Documents/CRPG lives: the player's Documents, or "Documents" inside the test folder.</summary>
        public static string Documents =>
            Path.Combine(Override != null ? Path.Combine(Override, "Documents") : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "CRPG");

        /// <summary>Options and logs: Unity's data folder (passed in, so this class needs no engine), or "Data" inside the test folder.</summary>
        public static string Persistent(string unityDataFolder) => Override != null ? Path.Combine(Override, "Data") : unityDataFolder;
    }
}
