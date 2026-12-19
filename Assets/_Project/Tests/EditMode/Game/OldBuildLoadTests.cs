using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Saves;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// FF-18: saves written by the released builds themselves (their smoke test: a new game, the arrival autosave, a
    /// fight in the Upper Workings, a quicksave), kept in Fixtures/Builds/&lt;version&gt;, must load in this build with
    /// nothing missing, and save again. Add a folder for each new playtest build. The fixtures are permanent: never
    /// rewrite them.
    /// </summary>
    public class OldBuildLoadTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static string BuildsFolder => Path.Combine(UnityEngine.Application.dataPath, "_Project", "Tests", "EditMode", "Fixtures", "Builds");

        public static IEnumerable<TestCaseData> Fixtures()
        {
            if (!Directory.Exists(BuildsFolder))
            {
                yield break;
            }

            foreach (var file in Directory.GetFiles(BuildsFolder, "*.json", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal))
            {
                var version = Path.GetFileName(Path.GetDirectoryName(file));
                yield return new TestCaseData(file).SetName($"OldBuildSave_Loads({version}, {Path.GetFileNameWithoutExtension(file)})");
            }
        }

        [Test]
        public void ThereAreSaves_FromThe016To019Builds()
        {
            foreach (var version in new[] { "0.1.6", "0.1.7", "0.1.8", "0.1.9" })
            {
                var folder = Path.Combine(BuildsFolder, version);
                Assert.IsTrue(Directory.Exists(folder), version);
                Assert.IsNotEmpty(Directory.GetFiles(folder, "*.json"), version);
            }
        }

        [TestCaseSource(nameof(Fixtures))]
        public void OldBuildSave_Loads(string file)
        {
            var save = SaveFormat.Parse(File.ReadAllText(file));
            var loaded = SaveReader.Read(save, Registry);
            Assert.IsEmpty(loaded.Missing, "nothing in the save is missing from the game");
            Assert.IsNotEmpty(loaded.Party.Members);
            Assert.IsFalse(string.IsNullOrEmpty(loaded.Scene?.Scene), "it knows where the party is");

            var again = SaveWriter.Write(loaded.Party, loaded.Loot, loaded.Header, loaded.Scene, "test");
            var reloaded = SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(again)), Registry);
            Assert.AreEqual(loaded.Party.Members.Count, reloaded.Party.Members.Count);
            Assert.AreEqual(loaded.Scene.Scene, reloaded.Scene.Scene);
            Assert.AreEqual(loaded.Party.Clock.Minutes, reloaded.Party.Clock.Minutes);
        }
    }
}
