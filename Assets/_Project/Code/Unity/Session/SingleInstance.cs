using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;

namespace Crpg.Unity.Session
{
    /// <summary>
    /// P-1 (playtest fix 6): only one copy of the game runs at a time. A second start brings the running copy's window
    /// forward and quits before loading anything, so two copies never write the same saves and options. Windows
    /// players only; the editor and test runs are untouched.
    /// </summary>
    public static class SingleInstance
    {
        /// <summary>Per user session; the name is fixed so every build of the game shares it.</summary>
        public const string MutexName = "Local\\RoyGames-CRPG-SingleInstance";

        // Held for the life of the process: the OS releases it when the game exits or crashes.
        private static Mutex _mutex;

        /// <summary>True when this process owns the game (or the guard doesn't apply here).</summary>
        public static bool IsFirst { get; private set; } = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Claim()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            try
            {
                _mutex = new Mutex(true, MutexName, out var created);
                IsFirst = created;
            }
            catch (Exception e)
            {
                // If the OS won't give us the lock, run rather than refuse to start.
                UnityEngine.Debug.LogWarning("Single-instance check skipped: " + e.Message);
                return;
            }

            if (IsFirst)
            {
                UnityEngine.Debug.Log("Single-instance check: this is the only copy running.");
                return;
            }

            UnityEngine.Debug.Log("Another copy of the game is running: bringing it forward and quitting.");
            BringOtherForward();
            Application.Quit();
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private const int ShowRestore = 9;

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr window, int command);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr window);

        private static void BringOtherForward()
        {
            try
            {
                var me = Process.GetCurrentProcess();
                foreach (var other in Process.GetProcessesByName(me.ProcessName))
                {
                    if (other.Id == me.Id || other.MainWindowHandle == IntPtr.Zero)
                    {
                        continue;
                    }

                    if (IsIconic(other.MainWindowHandle))
                    {
                        ShowWindow(other.MainWindowHandle, ShowRestore);
                    }

                    SetForegroundWindow(other.MainWindowHandle);
                    return;
                }
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("Couldn't bring the running copy forward: " + e.Message);
            }
        }
#endif
    }
}
