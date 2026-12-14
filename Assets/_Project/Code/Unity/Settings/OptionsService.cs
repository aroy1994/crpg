using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Settings;
using Crpg.Game.Story;
using Crpg.Unity.Content;
using UnityEngine;

namespace Crpg.Unity.Settings
{
    /// <summary>
    /// B-8: loads the player's options when the game starts, applies them (graphics, audio, keys, gameplay) and saves
    /// them to options.json beside the save folder, so they persist across restarts and don't belong to any save.
    /// Also owns the tutorial hints, which remember what they showed in the same file.
    /// </summary>
    public static class OptionsService
    {
        private static PlayerOptions _current;
        private static TutorialHints _hints;

        /// <summary>Tests point this elsewhere so they never touch the player's real options.</summary>
        public static string PathOverride { get; set; }

        public static string FilePath => PathOverride ?? Path.Combine(Crpg.Game.Saves.DataFolder.Persistent(Application.persistentDataPath), PlayerOptions.FileName);

        public static PlayerOptions Current => _current ?? (_current = PlayerOptions.Load(FilePath));

        public static TutorialHints Hints => _hints ?? (_hints = new TutorialHints(ContentSource.Registry, Current));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Startup()
        {
            // A-2: the company name moved Unity's data folder; bring the old options file across before reading it.
            try
            {
                // AA-2: with a test folder, nothing of the player's is read, copied or moved.
                var copied = Crpg.Game.Saves.DataFolder.Override != null ? 0 : Crpg.Game.Saves.DataFolderMigration.CopyAcross(
                    Crpg.Game.Saves.DataFolderMigration.OldFolderFor(Application.persistentDataPath), Application.persistentDataPath);
                if (copied > 0)
                {
                    Debug.Log($"Copied {copied} file(s) from the old DefaultCompany data folder to {Application.persistentDataPath}.");
                }
            }
            catch (IOException e)
            {
                Debug.LogWarning($"Couldn't copy the old data folder: {e.Message}");
            }

            Reload();
        }

        /// <summary>Reads the file again and applies everything (startup, tests).</summary>
        public static void Reload()
        {
            _current = PlayerOptions.Load(FilePath);
            _hints = null;
            ApplyAll();
        }

        public static void Save()
        {
            Current.BindingOverrides = GameInput.SaveOverrides();
            try
            {
                Current.Save(FilePath);
            }
            catch (IOException e)
            {
                Debug.LogWarning($"Couldn't save the options: {e.Message}");
            }
        }

        public static void ApplyAll()
        {
            ApplyGraphics();
            AudioVolumes.Apply(Current.Audio);
            GameInput.LoadOverrides(Current.BindingOverrides);
            GameplayOptions.Apply(Current.Gameplay);
        }

        public static void ApplyGraphics()
        {
            var g = Current.Graphics;
            GraphicsQuality.Apply(g.QualityLevel);

            QualitySettings.vSyncCount = g.VSync ? 1 : 0;
            if (Application.isPlaying)
            {
                UiScaling.Apply(g.UiScale);
            }

            Application.targetFrameRate = g.VSync || g.FrameCap <= 0 ? -1 : g.FrameCap;
            ApplyBrightness();
            if (Application.isEditor || Application.isBatchMode)
            {
                return; // the editor window's size and mode are the editor's own
            }

            var mode = g.Mode == GraphicsOptionsData.Fullscreen ? FullScreenMode.ExclusiveFullScreen
                : g.Mode == GraphicsOptionsData.Windowed ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
            var width = g.Width > 0 ? g.Width : Screen.currentResolution.width;
            var height = g.Height > 0 ? g.Height : Screen.currentResolution.height;
            Screen.SetResolution(width, height, mode);
        }

        /// <summary>U-3 (owner): applies only the Brightness option (cheap, so the slider can call it while it moves).</summary>
        public static void ApplyBrightness()
        {
            if (Application.isPlaying)
            {
                BrightnessVolume.Apply(Current.Graphics.Brightness);
            }
        }

        /// <summary>The screen sizes offered, largest first, without duplicates from refresh rates.</summary>
        public static (int Width, int Height)[] Resolutions() =>
            Screen.resolutions.Select(r => (r.width, r.height)).Distinct().OrderByDescending(r => r.width * r.height).ToArray();
    }
}
