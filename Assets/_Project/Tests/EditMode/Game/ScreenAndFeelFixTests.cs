using System;
using System.IO;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Game.Story;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>P-4 (playtest section D): the rules behind fixes 27, 28 and 29.</summary>
    public class ScreenAndFeelFixTests
    {
        [Test]
        public void Fix28_JournalUpdated_NeverTwiceInARow()
        {
            var notices = new JournalNotices();
            Assert.IsTrue(notices.ShouldShow("quest.a", isPlainUpdate: false, now: 0), "a new quest shows");
            Assert.IsFalse(notices.ShouldShow("quest.a", isPlainUpdate: true, now: 0.5), "its first objective, at once, doesn't");
            Assert.IsTrue(notices.ShouldShow("quest.a", isPlainUpdate: true, now: 10), "a later update shows");
            Assert.IsFalse(notices.ShouldShow("quest.b", isPlainUpdate: true, now: 10.5), "a second update straight after doesn't");
            Assert.IsTrue(notices.ShouldShow("quest.b", isPlainUpdate: false, now: 11), "a finished quest always shows");
            Assert.IsTrue(notices.ShouldShow("quest.c", isPlainUpdate: true, now: 11.2), "another quest's update after a finish shows");
        }

        [Test]
        public void Fix27_AnUnnamedSave_IsCalledByPlaceAndTime()
        {
            var folder = Path.Combine(Path.GetTempPath(), "crpg-p4-saves-" + Guid.NewGuid().ToString("N"));
            try
            {
                var now = new DateTime(2026, 12, 13, 20, 5, 0, DateTimeKind.Utc);
                var slots = new SaveSlots(folder, TestContent.Loaded.Registry.Get<SettingsData>("settings.saves").Saves, () => now);
                var save = new JObject { ["header"] = new JObject { ["location"] = "Silverdell" } };
                var when = now.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
                Assert.AreEqual($"Silverdell, {when}", slots.DefaultName(save));
                Assert.AreEqual($"Save {when}", slots.DefaultName(new JObject()));

                var (party, loot) = SaveTests.RichGame();
                var real = SaveWriter.Write(party, loot, new SaveHeader(), new SceneState { Scene = "Silverdell", Location = "Silverdell" }, "test");
                slots.SaveManual(real, "   ");
                Assert.AreEqual($"Silverdell, {when}", slots.Latest().Label, "an empty name gets the default");
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }

        [Test]
        public void Fix29_AClericCanHealDace_AndItSpendsTheSpell()
        {
            var party = new PartyState(YarnRun.Registry);
            party.Add(YarnRun.Registry.Get<BuildData>("build.quickstart-cleric").Clone());
            var run = new YarnRun(party, "Cast heal");
            Assert.IsTrue(run.Api.CanCast("spell.heal"), "the quick-start cleric has heal today");
            var before = CountUsableHeals(party);

            run.Play("Opening_InjuredMiner");

            Assert.IsTrue(run.Said("Warm light"), run.Transcript);
            Assert.IsTrue(party.Flags.GetBool("flag.m1-miner-saved"), run.Transcript);
            Assert.AreEqual(before - 1, CountUsableHeals(party), "one heal was spent");
        }

        [Test]
        public void Fix29_WithoutHeal_TheChoiceIsntOffered()
        {
            var run = new YarnRun(YarnRun.NewParty(), "carry you");
            Assert.IsFalse(run.Api.CanCast("spell.heal"));
            run.Play("Opening_InjuredMiner");
            Assert.IsFalse(run.Offered.Exists(o => o.Contains("Cast heal") && !o.StartsWith("(unavailable)")), string.Join("\n", run.Offered));
        }

        private static int CountUsableHeals(PartyState party)
        {
            var count = 0;
            foreach (var option in party.Members[0].Spells.CastOptions())
            {
                if (option.Spell.Id == "spell.heal" && option.Usable)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
