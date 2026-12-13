using System;
using System.Linq;
using UnityEngine;

namespace Crpg.Unity.Session
{
    /// <summary>
    /// The one developer switch (owner, 2026-12-13; CLAUDE.md). Debug panels, test buttons, cheats, world labels used for
    /// building and testing, and system-font control hints all check it. On in the editor and development builds; off
    /// in a release build unless it was started with the <c>-dev</c> flag.
    /// </summary>
    public static class DeveloperMode
    {
        public const string LaunchFlag = "-dev";

        private static bool? _fromLaunch;

        /// <summary>Tests set this to see the game as a release build would (null = the normal rule).</summary>
        public static bool? Override { get; set; }

        public static bool IsOn => Override ?? (Application.isEditor || Debug.isDebugBuild || StartedWithFlag);

        private static bool StartedWithFlag =>
            _fromLaunch ??= Environment.GetCommandLineArgs().Any(a => string.Equals(a, LaunchFlag, StringComparison.OrdinalIgnoreCase));
    }
}
