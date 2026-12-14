using System;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Saves;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>4-4 SV-2 to SV-4: manual saves, one quicksave, rotating autosaves, no saving in combat.</summary>
    public class SaveSlotsTests
    {
        private string _folder;
        private DateTime _now;
        private SaveSlots _slots;

        [SetUp]
        public void MakeFolder()
        {
            _folder = Path.Combine(Path.GetTempPath(), "crpg-saves-test-" + Guid.NewGuid().ToString("N"));
            _now = new DateTime(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);
            var settings = TestContent.Loaded.Registry.Get<SettingsData>("settings.saves").Saves;
            _slots = new SaveSlots(_folder, settings, () => _now);
        }

        [TearDown]
        public void DeleteFolder()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        private static JObject AnySave()
        {
            var (party, loot) = SaveTests.RichGame();
            return SaveWriter.Write(party, loot, new SaveHeader(), new SceneState { Scene = "Test_Movement", Location = "Test grounds" }, "test");
        }

        private void Later(double seconds) => _now = _now.AddSeconds(seconds);

        [Test]
        public void Settings_ComeFromData()
        {
            var settings = TestContent.Loaded.Registry.Get<SettingsData>("settings.saves").Saves;
            Assert.AreEqual(5, settings.AutosaveSlots);
            Assert.AreEqual(30, settings.AutosaveMinSeconds);
        }

        [Test]
        public void Autosaves_RotateThroughFiveFiles_ReplacingTheOldest()
        {
            var save = AnySave();
            for (var i = 0; i < 7; i++)
            {
                Assert.IsTrue(_slots.SaveAuto(save).Saved, "autosave " + i);
                Later(40);
            }

            var autos = _slots.List().Where(s => s.Kind == SaveKind.Auto).ToList();
            Assert.AreEqual(5, autos.Count);
            var times = autos.Select(s => s.Header.SavedAtUtc).OrderBy(t => t).ToList();
            Assert.AreEqual(new DateTime(2026, 12, 5, 12, 1, 20, DateTimeKind.Utc), times[0], "the two oldest were replaced");
            Assert.AreEqual("Autosave", autos[0].Label);
        }

        [Test]
        public void Autosaves_OfTwoPlaythroughs_NeverReplaceEachOther()
        {
            var first = AnySave();
            var second = AnySave();
            Assert.AreNotEqual((string)first["header"]["playthrough"], (string)second["header"]["playthrough"]);
            for (var i = 0; i < 7; i++)
            {
                Assert.IsTrue(_slots.SaveAuto(first).Saved);
                Later(40);
            }

            for (var i = 0; i < 2; i++)
            {
                Assert.IsTrue(_slots.SaveAuto(second).Saved);
                Later(40);
            }

            var autos = _slots.List().Where(s => s.Kind == SaveKind.Auto).ToList();
            Assert.AreEqual(5, autos.Count(s => s.Header.Playthrough == (string)first["header"]["playthrough"]), "the first game keeps its five");
            Assert.AreEqual(2, autos.Count(s => s.Header.Playthrough == (string)second["header"]["playthrough"]));
        }

        [Test]
        public void OldSharedAutosaves_AreKept_WhenANewGameAutosaves()
        {
            // A format 1 autosave from before playthroughs, in one of the old shared slots.
            var old = AnySave();
            old["saveVersion"] = 1;
            ((JObject)old["header"]).Remove("playthrough");
            old["header"]["kind"] = "auto";
            old["header"]["name"] = "Autosave";
            Directory.CreateDirectory(_folder);
            File.WriteAllText(Path.Combine(_folder, SaveSlots.AutosavePrefix + "1.json"), SaveFormat.Text(old));

            var save = AnySave();
            for (var i = 0; i < 7; i++)
            {
                Assert.IsTrue(_slots.SaveAuto(save).Saved);
                Later(40);
            }

            Assert.IsTrue(File.Exists(Path.Combine(_folder, SaveSlots.AutosavePrefix + "1.json")), "the old shared autosave is still there");
            Assert.AreEqual(6, _slots.List().Count(s => s.Kind == SaveKind.Auto && s.Problem == null), "and it still reads, beside the new game's five");
        }

        [Test]
        public void Autosave_IsSkippedIfTheLastWasUnderThirtySecondsAgo()
        {
            var save = AnySave();
            Assert.IsTrue(_slots.SaveAuto(save).Saved);
            Later(29);
            Assert.IsFalse(_slots.SaveAuto(save).Saved);
            Later(1);
            Assert.IsTrue(_slots.SaveAuto(save).Saved);
        }

        [Test]
        public void Quicksave_OverwritesTheOneQuicksave()
        {
            var save = AnySave();
            _slots.SaveQuick(save);
            Later(5);
            _slots.SaveQuick(save, new byte[] { 1, 2, 3 });

            var quick = _slots.List().Where(s => s.Kind == SaveKind.Quick).ToList();
            Assert.AreEqual(1, quick.Count);
            Assert.AreEqual(_now, quick[0].Header.SavedAtUtc);
            Assert.IsNotNull(quick[0].ThumbnailPath);
            Assert.AreEqual(quick[0].Path, _slots.Quicksave().Path);
        }

        [Test]
        public void ManualSaves_AreUnlimited_NamedAndOverwritable()
        {
            var save = AnySave();
            for (var i = 0; i < 6; i++)
            {
                _slots.SaveManual(save, "Save " + i);
                Later(1);
            }

            Assert.AreEqual(6, _slots.List().Count);
            var oldest = _slots.List().Last();
            Assert.AreEqual("Save 0", oldest.Label);
            _slots.SaveManual(save, "Renamed", null, oldest);

            Assert.AreEqual(6, _slots.List().Count, "overwriting keeps the count");
            Assert.AreEqual("Renamed", _slots.Latest().Label);
            Assert.AreEqual(oldest.Path, _slots.Latest().Path);
            Assert.AreEqual("Test grounds", _slots.Latest().Header.Location);
            Assert.AreEqual(1, _slots.Latest().Header.PartyLevel);
        }

        [Test]
        public void Delete_RemovesTheSaveAndItsThumbnail()
        {
            _slots.SaveManual(AnySave(), "Doomed", new byte[] { 1 });
            var slot = _slots.List().Single();
            _slots.Delete(slot);

            Assert.IsEmpty(_slots.List());
            Assert.IsFalse(File.Exists(Path.ChangeExtension(slot.Path, ".png")));
        }

        [Test]
        public void Combat_BlocksEverySave()
        {
            var save = AnySave();
            _slots.InCombat = () => true;

            foreach (var result in new[] { _slots.SaveManual(save, "x"), _slots.SaveQuick(save), _slots.SaveAuto(save) })
            {
                Assert.IsFalse(result.Saved);
                Assert.AreEqual(SaveSlots.CombatMessage, result.Message);
            }

            Assert.IsEmpty(_slots.List());
        }

        [Test]
        public void NewerSave_IsListedWithItsProblem_AndContinueSkipsIt()
        {
            var save = AnySave();
            _slots.SaveManual(save, "Old");
            Later(5);
            var path = _slots.SaveManual(save, "From the future").Path;
            var raw = SaveFormat.Parse(File.ReadAllText(path));
            raw["saveVersion"] = SaveMigrations.CurrentVersion + 1;
            File.WriteAllText(path, SaveFormat.Text(raw));

            var future = _slots.List().Single(s => s.Path == path);
            StringAssert.Contains("newer version", future.Problem);
            Assert.AreEqual("Old", _slots.Latest().Label);
        }

        [Test]
        public void SavedFile_LoadsBack()
        {
            var path = _slots.SaveManual(AnySave(), "Round trip").Path;
            var slot = _slots.List().Single(s => s.Path == path);
            var loaded = SaveReader.Read(_slots.Read(slot), TestContent.Loaded.Registry);

            Assert.AreEqual(4, loaded.Party.Members.Count);
            Assert.AreEqual("Round trip", loaded.Header.Name);
            Assert.AreEqual(SaveKind.Manual, loaded.Header.Kind);
        }
    }
}
