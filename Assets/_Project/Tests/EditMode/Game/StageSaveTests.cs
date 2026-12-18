using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// V-5: saves made at every stage of every quest, by the game as it was at the end of Batch 4 (Fixtures/Stages/batch-4,
    /// written by this same file run against that code) and by this batch (Fixtures/Stages/batch-6), must all load, keep
    /// their quest stage, and save again. The fixtures are permanent, like the v1 fixture: never rewrite them.
    /// </summary>
    public class StageSaveTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static string StagesFolder => Path.Combine(UnityEngine.Application.dataPath, "_Project", "Tests", "EditMode", "Fixtures", "Stages");

        private static readonly DateTime SavedAt = new DateTime(2026, 12, 13, 2, 0, 0, DateTimeKind.Utc);

        /// <summary>Every fixture: (batch, file, quest, stage).</summary>
        public static IEnumerable<TestCaseData> Fixtures()
        {
            if (!Directory.Exists(StagesFolder))
            {
                yield break;
            }

            foreach (var file in Directory.GetFiles(StagesFolder, "*.json", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal))
            {
                var batch = Path.GetFileName(Path.GetDirectoryName(file));
                var parts = Path.GetFileNameWithoutExtension(file).Split(new[] { "--" }, StringSplitOptions.None);
                yield return new TestCaseData(file, parts[0], parts[1]).SetName($"StageSave_Loads({batch}, {parts[0]}, {parts[1]})");
            }
        }

        [Test]
        public void ThereAreFixtures_FromBatch4_AndBatch6_ForEveryStage()
        {
            var stages = Registry.OfType<QuestData>().Where(q => q.Category != QuestData.Errand).SelectMany(q => q.Stages.Select(s => $"{q.Id}--{s.Id}")).ToList();
            foreach (var batch in new[] { "batch-4", "batch-6" })
            {
                var folder = Path.Combine(StagesFolder, batch);
                Assert.IsTrue(Directory.Exists(folder), batch);
                var files = Directory.GetFiles(folder, "*.json").Select(Path.GetFileNameWithoutExtension).ToList();
                if (batch == "batch-6")
                {
                    CollectionAssert.IsSubsetOf(stages, files, "a batch-6 save at every quest stage");
                }
                else
                {
                    Assert.Greater(files.Count, 20, "batch 4 saves at its quest stages");
                }
            }
        }

        [TestCaseSource(nameof(Fixtures))]
        public void StageSave_Loads(string file, string questId, string stageId)
        {
            var loaded = SaveReader.Read(SaveFormat.Parse(File.ReadAllText(file)), Registry);
            Assert.IsEmpty(loaded.Missing, "nothing in the save is missing from the game");
            Assert.AreEqual(stageId, loaded.Party.Quests.StageOf(questId));
            Assert.IsNotEmpty(loaded.Party.Members);

            // And it saves again, keeping the stage.
            var again = SaveWriter.Write(loaded.Party, loaded.Loot, loaded.Header, loaded.Scene, "test");
            var reloaded = SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(again)), Registry);
            Assert.AreEqual(stageId, reloaded.Party.Quests.StageOf(questId));
            Assert.AreEqual(loaded.Party.Members.Count, reloaded.Party.Members.Count);
        }

        /// <summary>
        /// Writes a save at every stage of every quest into Fixtures/Stages/&lt;label&gt; (label from CRPG_FIXTURE_LABEL,
        /// default batch-6). Run by hand only, once per batch that needs fixtures; it only uses APIs that existed in
        /// Batch 4, so the same file wrote the batch-4 set against that code.
        /// </summary>
        [Test, Explicit("Writes permanent stage fixtures")]
        public void WriteStageFixtures()
        {
            var label = Environment.GetEnvironmentVariable("CRPG_FIXTURE_LABEL");
            label = string.IsNullOrEmpty(label) ? "batch-6" : label;
            var folder = Path.Combine(StagesFolder, label);
            Directory.CreateDirectory(folder);
            foreach (var quest in Registry.OfType<QuestData>().Where(q => q.Category != QuestData.Errand))
            {
                for (var i = 0; i < quest.Stages.Count; i++)
                {
                    var party = new PartyState(Registry);
                    party.Add(Registry.Get<BuildData>("build.quickstart-fighter").Clone());
                    foreach (var companion in new[] { "companion.wren-ashby", "companion.tobias-underhill" })
                    {
                        if (Registry.Contains(companion))
                        {
                            party.JoinParty(companion);
                        }
                    }

                    // No story flags: with them the quest log moves stages on by itself, and the save is about the stage.
                    party.Quests.Start(quest.Id);
                    party.Quests.SetStage(quest.Id, quest.Stages[i].Id);
                    party.Purse.Add(250);
                    var header = new SaveHeader { Name = $"{quest.Name}: {quest.Stages[i].Id}", Kind = SaveKind.Manual, SavedAtUtc = SavedAt };
                    var scene = new SceneState
                    {
                        Scene = "Silverdell",
                        Location = "Silverdell",
                        Camera = new CameraState { X = 0, Y = 10, Z = 0, Zoom = 12 },
                        Positions = party.Members.Select((m, n) => new PositionState { BuildId = m.Build.Id, X = n, Y = 0, Z = 0, Yaw = 0 }).ToList(),
                    };
                    var save = SaveWriter.Write(party, new LootPile(), header, scene, label);
                    File.WriteAllText(Path.Combine(folder, $"{quest.Id}--{quest.Stages[i].Id}.json"), SaveFormat.Text(save));
                }
            }
        }
    }
}
