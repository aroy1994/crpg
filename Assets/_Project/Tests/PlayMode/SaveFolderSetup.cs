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
        }

        [OneTimeTearDown]
        public void DeleteTemporarySaveFolder()
        {
            Crpg.Unity.Session.SaveService.FolderOverride = null;
            if (Directory.Exists(Folder))
            {
                Directory.Delete(Folder, true);
            }
        }
    }
}
