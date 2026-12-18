using System.Diagnostics;
using UnityEngine;

namespace Crpg.Unity.Session
{
    /// <summary>
    /// HH-15: a line in Player.log at each early start-up stage Unity lets us hook, with the time since the process
    /// began. If the game ever freezes at start-up again, the last line shows how far it got (input start-up happens
    /// before the first of these, so a freeze with none of them is in Unity's own start-up).
    /// </summary>
    public static class StartupCheckpoints
    {
        public const string Prefix = "[startup] ";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void SubsystemRegistration() => Mark("subsystem registration");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void AfterAssembliesLoaded() => Mark("assemblies loaded");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        private static void BeforeSplashScreen() => Mark("before splash screen");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void BeforeSceneLoad() => Mark("before first scene");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AfterSceneLoad() => Mark("first scene loaded");

        public static void Mark(string stage)
        {
            var since = (System.DateTime.Now - Process.GetCurrentProcess().StartTime).TotalSeconds;
            UnityEngine.Debug.Log($"{Prefix}{stage} ({since:0.00} s after launch)");
        }
    }
}
