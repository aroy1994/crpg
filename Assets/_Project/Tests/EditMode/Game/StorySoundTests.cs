using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Game.Audio;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>QB-13: every sound the story asks for with &lt;&lt;sfx&gt;&gt; exists, generated or recorded.</summary>
    public class StorySoundTests
    {
        private static readonly Regex SfxLine = new Regex(@"<<sfx\s+([^\s>]+)\s*>>");

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static string DialogueFolder =>
            Path.Combine(Path.GetDirectoryName(TestContent.DataRoot.TrimEnd('/', '\\')), "Dialogue");

        [Test]
        public void AGeneratedName_HasNoCue_AndAnyOtherNameIsACue()
        {
            Assert.IsNull(StorySounds.CueFor(SoundSynth.Blast));
            Assert.IsNull(StorySounds.CueFor(SoundSynth.ColdRelease));
            Assert.IsNull(StorySounds.CueFor(null));
            Assert.IsNull(StorySounds.CueFor(string.Empty));
            Assert.AreEqual("audio.sfx.story-bell", StorySounds.CueFor("bell"));
            Assert.AreEqual(AudioIds.DoorStone, StorySounds.CueFor(AudioIds.DoorStone));
        }

        [Test]
        public void EverySfxLineInTheStory_NamesASoundThatExists()
        {
            var asked = new List<(string file, string name)>();
            foreach (var file in Directory.GetFiles(DialogueFolder, "*.yarn", SearchOption.AllDirectories))
            {
                foreach (var line in File.ReadAllLines(file).Where(line => !line.TrimStart().StartsWith("//")))
                {
                    asked.AddRange(SfxLine.Matches(line).Cast<Match>().Select(m => (Path.GetFileName(file), m.Groups[1].Value)));
                }
            }

            Assert.That(asked.Count, Is.GreaterThan(3), "the story's <<sfx>> lines were not found");
            foreach (var (file, name) in asked)
            {
                var cueId = StorySounds.CueFor(name);
                if (cueId == null)
                {
                    continue;
                }

                Assert.IsTrue(Registry.TryGet<AudioCueData>(cueId, out var cue), $"{file}: <<sfx {name}>> has no cue {cueId}");
                Assert.AreEqual(AudioCueData.Effect, cue.Kind, $"{file}: {cueId} is not an effect");
                Assert.IsNotEmpty(cue.Clips, $"{file}: {cueId} has no clips");
            }
        }
    }
}
