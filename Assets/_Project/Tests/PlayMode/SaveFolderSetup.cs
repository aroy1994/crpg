using System.IO;
using NUnit.Framework;

namespace Crpg.Tests.PlayMode
{
    /// <summary>Every PlayMode test saves into a temporary folder, never the player's Documents/CRPG/Saves.</summary>
    [SetUpFixture]
    public class SaveFolderSetup
    {
        public static string Folder { get; private set; }

        [OneTimeSetUp]
        public void UseTemporarySaveFolder()
        {
            Folder = Path.Combine(Path.GetTempPath(), "crpg-playmode-saves-" + System.Guid.NewGuid().ToString("N"));
            Crpg.Unity.Session.SaveService.FolderOverride = Folder;
            UseTestOptions();
        }

        /// <summary>
        /// B-8: options go to a temporary file too, with hints off so popups don't get in the way; tests that check
        /// hints switch them on. Also used to put options back between tests.
        /// </summary>
        public static void UseTestOptions()
        {
            var path = Path.Combine(Folder, Crpg.Game.Settings.PlayerOptions.FileName);
            var options = new Crpg.Game.Settings.PlayerOptions();
            options.Gameplay.Hints = false;
            options.Save(path);
            Crpg.Unity.Settings.OptionsService.PathOverride = path;
            Crpg.Unity.Settings.OptionsService.Reload();
        }

        [OneTimeTearDown]
        public void DeleteTemporarySaveFolder()
        {
            Crpg.Unity.Session.SaveService.FolderOverride = null;
            Crpg.Unity.Settings.OptionsService.PathOverride = null;
            Crpg.Unity.Settings.OptionsService.Reload();
            if (Directory.Exists(Folder))
            {
                Directory.Delete(Folder, true);
            }
        }
    }
}
