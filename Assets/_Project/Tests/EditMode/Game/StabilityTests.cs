using System;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Diagnostics;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Game.Settings;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>V-5: saves and options are written whole or not at all, and the log file behaves.</summary>
    public class StabilityTests
    {
        private string _folder;

        [SetUp]
        public void MakeFolder()
        {
            _folder = Path.Combine(Path.GetTempPath(), "crpg-v5-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void RemoveFolder()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        [Test]
        public void WriteAtomically_ReplacesTheFile_AndLeavesNoTemp()
        {
            var path = Path.Combine(_folder, "a.json");
            SaveSlots.WriteAtomically(path, new byte[] { 1, 2, 3 });
            SaveSlots.WriteAtomically(path, new byte[] { 4, 5 });

            CollectionAssert.AreEqual(new byte[] { 4, 5 }, File.ReadAllBytes(path));
            Assert.IsEmpty(Directory.GetFiles(_folder, "*" + SaveSlots.TempSuffix));
        }

        [Test]
        public void AWriteCutOffBeforeTheSwap_KeepsTheOldSave_AndDropsTheLeftover()
        {
            var slots = new SaveSlots(_folder, new SaveSettingsData());
            var path = Path.Combine(_folder, "autosave-1.json");
            File.WriteAllText(path, "{\"header\":{}}");
            File.WriteAllText(path + SaveSlots.TempSuffix, "{\"header\":{\"na");

            slots.RecoverInterruptedWrites();

            Assert.AreEqual("{\"header\":{}}", File.ReadAllText(path), "the old save is untouched");
            Assert.IsFalse(File.Exists(path + SaveSlots.TempSuffix));
        }

        [Test]
        public void AFirstSaveCutOffAtTheSwap_IsRecovered_WhenTheLeftoverIsWhole()
        {
            var slots = new SaveSlots(_folder, new SaveSettingsData());
            var path = Path.Combine(_folder, "quicksave.json");
            File.WriteAllText(path + SaveSlots.TempSuffix, "{\"header\":{\"name\":\"Quicksave\"}}");
            File.WriteAllText(Path.Combine(_folder, "manual-1.json") + SaveSlots.TempSuffix, "{\"hea");

            slots.RecoverInterruptedWrites();

            Assert.IsTrue(File.Exists(path), "a complete leftover becomes the save");
            Assert.IsFalse(File.Exists(Path.Combine(_folder, "manual-1.json")), "a broken one never does");
            Assert.IsEmpty(Directory.GetFiles(_folder, "*" + SaveSlots.TempSuffix));
        }

        [Test]
        public void Saving_OverAnAutosave_KeepsEveryOtherSlot()
        {
            var registry = TestContent.Loaded.Registry;
            var party = new PartyState(registry);
            party.Add(registry.Get<BuildData>("build.quickstart-fighter").Clone());
            var clock = new DateTime(2026, 12, 13, 1, 0, 0, DateTimeKind.Utc);
            var slots = new SaveSlots(_folder, new SaveSettingsData(), () => clock = clock.AddMinutes(5));
            var scene = new SceneState { Scene = "Silverdell", Location = "Silverdell" };
            for (var i = 0; i < 5; i++)
            {
                Assert.IsTrue(slots.SaveAuto(SaveWriter.Write(party, new Crpg.Game.Inventory.LootPile(), new SaveHeader(), scene, "test")).Saved);
            }

            Assert.IsTrue(slots.List().All(s => s.Problem == null));
            Assert.IsEmpty(Directory.GetFiles(_folder, "*" + SaveSlots.TempSuffix));
        }

        [Test]
        public void TheLog_HasTheVersionFirst_KeepsTenRuns_AndKeepsErrorsPastTheCap()
        {
            for (var i = 0; i < 12; i++)
            {
                using (new LogWriter(_folder, "CRPG 0.1.0", new DateTime(2026, 12, 13, 1, 0, i)))
                {
                }
            }

            var logs = Path.Combine(_folder, LogWriter.FolderName);
            Assert.AreEqual(LogWriter.KeepRuns, Directory.GetFiles(logs, "*.log").Length);

            string file;
            using (var log = new LogWriter(_folder, "CRPG 0.1.0", new DateTime(2026, 12, 13, 2, 0, 0)))
            {
                file = log.FilePath;
                var line = new string('x', 1000);
                for (var i = 0; i < 4500; i++)
                {
                    log.Write("Log", line, null, false, DateTime.Now);
                }

                log.Write("Error", "the last thing", "at Somewhere()", true, DateTime.Now);
            }

            var text = File.ReadAllLines(file);
            Assert.AreEqual("CRPG 0.1.0", text[0]);
            Assert.That(text, Has.Some.Contains("only warnings and errors"));
            Assert.That(text, Has.Some.Contains("Error: the last thing"));
            Assert.That(text, Has.Some.Contains("at Somewhere()"));
            Assert.Less(new FileInfo(file).Length, LogWriter.OrdinaryLinesCapBytes + 10000);
        }

        [Test]
        public void QualityLevel_DefaultsToHigh_AndAnUnknownOneBecomesHigh()
        {
            Assert.AreEqual("high", new PlayerOptions().Graphics.QualityLevel);
            var options = PlayerOptions.Parse("{\"graphics\":{\"qualityLevel\":\"ultra\",\"quality\":2}}");
            Assert.AreEqual("high", options.Graphics.QualityLevel);
            var medium = PlayerOptions.Parse("{\"graphics\":{\"qualityLevel\":\"medium\"}}");
            Assert.AreEqual("medium", medium.Graphics.QualityLevel);
        }
    }
}
