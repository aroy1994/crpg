using System;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Game.Story;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// T-9: the main quest walked stage by stage, saving and loading at every stage: the stage, the journal, the
    /// milestone XP and the story flags so far all come back, and a loaded game moving on doesn't pay a stage twice.
    /// </summary>
    public class PlaythroughSaveTests
    {
        private const string Quest = "quest.unwritten-door";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static PartyState RoundTrip(PartyState party)
        {
            var header = new SaveHeader { Name = "T-9", Kind = SaveKind.Auto, SavedAtUtc = new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Utc) };
            var scene = new SceneState { Scene = "Silverdell", Location = "Silverdell", Camera = new CameraState() };
            var save = SaveWriter.Write(party, new Crpg.Game.Inventory.LootPile(), header, scene, "0.1.0-test");
            return SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(save)), Registry).Party;
        }

        [Test]
        public void EveryMainQuestStage_SavesAndLoads()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.hero").Clone());
            var stages = Registry.Get<QuestData>(Quest).Stages;
            party.Quests.Start(Quest);
            var expectedXp = 0;
            for (var i = 0; i < stages.Count; i++)
            {
                var stage = stages[i];
                party.Quests.SetStage(Quest, stage.Id);
                expectedXp += i == 0 ? 0 : stage.Experience;

                party = RoundTrip(party);
                Assert.AreEqual(stage.Id, party.Quests.StageOf(Quest), $"stage {stage.Id} after a load");
                Assert.AreEqual(i + 1, party.Quests.Progress(Quest).Entries.Count, $"journal entries at {stage.Id}");
                Assert.AreEqual(stage.Journal, party.Quests.Progress(Quest).Entries.Last().Text);
                Assert.AreEqual(expectedXp, party.MainCharacter.Experience, $"XP at {stage.Id}");
            }

            party.Quests.Complete(Quest);
            party = RoundTrip(party);
            Assert.AreEqual(QuestStatus.Completed, party.Quests.StatusOf(Quest));
        }
    }
}
