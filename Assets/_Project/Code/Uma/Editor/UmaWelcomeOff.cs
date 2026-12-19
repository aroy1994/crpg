using UMA;
using UnityEditor;

namespace Crpg.Editor.Uma
{
    /// <summary>
    /// Playtest 2026-12-19 #11: UMA opens its "Welcome to UMA" window every time the editor starts, because the
    /// settings asset it ships with (Assets/UMA/InternalDataStore/InGame/Resources/UMASettings.asset) has its
    /// "show at startup" toggle on, and a reinstall puts it back on. UMA is third-party and not in git, so its code is
    /// left alone; this turns the window off from our side on every editor load:
    /// <list type="number">
    /// <item>UMA only shows it on the first check of an editor session, which it remembers in a session key. Setting
    /// that key here (before UMA's check runs on the first editor update) makes UMA treat the startup check as done.</item>
    /// <item>The toggle itself is turned off in every UMA settings asset, as UMA's own "Don't Show at Startup" button
    /// does, so the window stays shut even if UMA renames the key.</item>
    /// </list>
    /// UMA still opens the window when something is really wrong (its content or render-pipeline support missing),
    /// and "UMA > Welcome to UMA" opens it by hand. Tools/Setup/install-uma.ps1 turns the toggle off after an install too.
    /// </summary>
    [InitializeOnLoad]
    public static class UmaWelcomeOff
    {
        /// <summary>UMA's session key for "the startup check has run" (WelcomeToUMA.StartupCheckCompleteKey, UMA 3.1.7).</summary>
        public const string StartupCheckCompleteKey = "UMA.WelcomeToUMA.StartupCheckComplete";

        static UmaWelcomeOff()
        {
            SessionState.SetBool(StartupCheckCompleteKey, true);
            // The asset database isn't safe to use while the editor is still loading; do it once things have settled.
            EditorApplication.delayCall += TurnOffToggleOnLoad;
        }

        /// <summary>Turns "show at startup" off in every UMA settings asset; returns how many were changed.</summary>
        public static int TurnOffToggle()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return 0;
            }

            var changed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(UMASettings)))
            {
                var settings = AssetDatabase.LoadAssetAtPath<UMASettings>(AssetDatabase.GUIDToAssetPath(guid));
                if (settings != null && settings.showWelcomeToUMA)
                {
                    settings.showWelcomeToUMA = false;
                    EditorUtility.SetDirty(settings);
                    AssetDatabase.SaveAssetIfDirty(settings);
                    changed++;
                }
            }

            return changed;
        }

        private static void TurnOffToggleOnLoad() => TurnOffToggle();
    }
}
