using System;
using System.IO;
using Crpg.Game.Saves;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>AA-2: the test data folder keeps a test run out of the player's saves, options and logs.</summary>
    public class DataFolderTests
    {
        [TearDown]
        public void BackToTheRealFolders()
        {
            DataFolder.Override = null;
        }

        [Test]
        public void TheLaunchArgument_GivesTheFolder_AndIsIgnoredWithoutAPath()
        {
            var folder = Path.Combine(Path.GetTempPath(), "crpg-data-folder-test");
            Assert.AreEqual(Path.GetFullPath(folder), DataFolder.FromArguments(new[] { "Crpg.exe", "-smoketest", DataFolder.Flag, folder }));
            Assert.IsNull(DataFolder.FromArguments(new[] { "Crpg.exe", "-smoketest" }));
            Assert.IsNull(DataFolder.FromArguments(new[] { "Crpg.exe", DataFolder.Flag }));
            Assert.IsNull(DataFolder.FromArguments(new[] { "Crpg.exe", DataFolder.Flag, "-dev" }));
            Assert.IsNull(DataFolder.FromArguments(null));
        }

        [Test]
        public void WithoutIt_TheGameUsesThePlayersOwnFolders()
        {
            DataFolder.Override = null;
            var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            Assert.AreEqual(Path.Combine(documents, "CRPG"), DataFolder.Documents);
            Assert.AreEqual(Path.Combine(documents, "CRPG", "Saves"), SaveSlots.DefaultFolder);
            Assert.AreEqual("unity-data", DataFolder.Persistent("unity-data"));
        }

        [Test]
        public void WithIt_SavesOptionsAndLogs_AllGoInside()
        {
            var folder = Path.Combine(Path.GetTempPath(), "crpg-data-folder-test");
            DataFolder.Override = folder;
            StringAssert.StartsWith(folder, SaveSlots.DefaultFolder);
            StringAssert.StartsWith(folder, DataFolder.Documents);
            StringAssert.StartsWith(folder, DataFolder.Persistent("unity-data"));
            StringAssert.DoesNotContain(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), SaveSlots.DefaultFolder);
        }
    }
}
