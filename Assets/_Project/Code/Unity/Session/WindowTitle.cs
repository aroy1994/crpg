using UnityEngine;

namespace Crpg.Unity.Session
{
    /// <summary>
    /// X-1: the Windows window title shows the game's name. Unity titles the window with productName, which has to stay
    /// "CRPG" (it names the data folder for saves, options and logs), so the title is set once the window exists.
    /// </summary>
    public static class WindowTitle
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern System.IntPtr GetActiveWindow();

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern bool SetWindowTextW(System.IntPtr window, string text);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Apply()
        {
            // The active window is ours unless the player clicked elsewhere while it started; then use the process's.
            var window = GetActiveWindow();
            if (window == System.IntPtr.Zero)
            {
                window = System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;
            }

            if (window != System.IntPtr.Zero)
            {
                SetWindowTextW(window, GameTitle.Full);
            }
        }
#endif
    }
}
