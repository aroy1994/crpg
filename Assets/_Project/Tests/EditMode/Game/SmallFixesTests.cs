using System;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Exploration;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>A-2 small fixes: the data folder move, the light cantrip toggle, Cast Knock and short turn-order names.</summary>
    public class SmallFixesTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static ExplorationSettingsData Settings => Registry.Get<SettingsData>("settings.exploration").Exploration;

        private static PartyMember Member(string buildId, int level = 1)
        {
            var party = new PartyState(Registry);
            var build = Registry.Get<BuildData>(buildId).Clone();
            build.Level = level;
            party.Add(build);
            return party.Members[0];
        }

        // ---------- data folder (company name) ----------

        [Test]
        public void OldFolder_IsTheSamePathUnderDefaultCompany()
        {
            var root = Path.Combine("C:", "Users", "someone", "AppData", "LocalLow");
            Assert.AreEqual(Path.Combine(root, "DefaultCompany", "CRPG"), DataFolderMigration.OldFolderFor(Path.Combine(root, "Roy Games", "CRPG")));
            Assert.IsNull(DataFolderMigration.OldFolderFor(Path.Combine(root, "DefaultCompany", "CRPG")), "nothing to do before the change");
        }

        [Test]
        public void CopyAcross_CopiesOnce_AndNeverOverwrites()
        {
            var temp = Path.Combine(Path.GetTempPath(), "crpg-a2-" + Guid.NewGuid().ToString("N"));
            var oldFolder = Path.Combine(temp, "DefaultCompany", "CRPG");
            var newFolder = Path.Combine(temp, "Roy Games", "CRPG");
            try
            {
                Directory.CreateDirectory(Path.Combine(oldFolder, "logs"));
                File.WriteAllText(Path.Combine(oldFolder, "options.json"), "old options");
                File.WriteAllText(Path.Combine(oldFolder, "logs", "a.log"), "log");
                Directory.CreateDirectory(newFolder);
                File.WriteAllText(Path.Combine(newFolder, "options.json"), "new options");

                Assert.AreEqual(1, DataFolderMigration.CopyAcross(oldFolder, newFolder), "only the log: options.json already exists");
                Assert.AreEqual("new options", File.ReadAllText(Path.Combine(newFolder, "options.json")));
                Assert.AreEqual("log", File.ReadAllText(Path.Combine(newFolder, "logs", "a.log")));
                Assert.IsTrue(File.Exists(Path.Combine(oldFolder, "options.json")), "copied, not moved");

                File.WriteAllText(Path.Combine(oldFolder, "late.txt"), "later");
                Assert.AreEqual(0, DataFolderMigration.CopyAcross(oldFolder, newFolder), "only the first launch copies");
                Assert.AreEqual(0, DataFolderMigration.CopyAcross(Path.Combine(temp, "missing"), newFolder));
            }
            finally
            {
                Directory.Delete(temp, true);
            }
        }

        // ---------- light cantrip toggle ----------

        [Test]
        public void LightCantrip_IsOffUntilToggled_AndOnlyForThoseWhoKnowIt()
        {
            var sorcerer = Member("build.quickstart-sorcerer"); // angelic: the light cantrip
            Assert.IsTrue(Lighting.KnowsLightCantrip(sorcerer));
            Assert.IsNull(Lighting.HeldLight(sorcerer), "not forced on");

            sorcerer.LightOrbOn = true;
            Assert.AreSame(Lighting.LightOrb, Lighting.HeldLight(sorcerer));
            Assert.AreEqual(20, Lighting.HeldLight(sorcerer).LightBrightFeet);

            var fighter = Member("build.quickstart-fighter");
            fighter.LightOrbOn = true;
            Assert.IsFalse(Lighting.KnowsLightCantrip(fighter));
            Assert.IsNull(Lighting.HeldLight(fighter), "the toggle does nothing without the cantrip");
        }

        [Test]
        public void LightCantripToggle_IsSaved_AndOlderSavesKeepTheOrbUp()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.quickstart-sorcerer").Clone());
            var header = new SaveHeader { Name = "light", Kind = SaveKind.Manual, SavedAtUtc = new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc) };
            var scene = new SceneState { Scene = "Test_Movement" };

            var off = SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(SaveWriter.Write(party, new LootPile(), header, scene, "test"))), Registry);
            Assert.IsFalse(off.Party.Members[0].LightOrbOn);

            party.Members[0].LightOrbOn = true;
            var on = SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(SaveWriter.Write(party, new LootPile(), header, scene, "test"))), Registry);
            Assert.IsTrue(on.Party.Members[0].LightOrbOn);

            var old = SaveWriter.Write(party, new LootPile(), header, scene, "test");
            foreach (var property in old.Descendants().OfType<Newtonsoft.Json.Linq.JProperty>().Where(p => p.Name == "lightOrb").ToList())
            {
                property.Remove();
            }

            var older = SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(old)), Registry);
            Assert.IsTrue(older.Party.Members[0].LightOrbOn, "older saves always had the orb up");
        }

        // ---------- Knock ----------

        /// <summary>Vance with knock in a rank 2 slot (a wizard reaches rank 2 at level 3).</summary>
        private static PartyMember VanceWithKnock(int level)
        {
            var vance = Member("build.vance", level);
            var slot = vance.Spells.Prepared.Slots.ToList().FindIndex(s => s.Rank == 2 && s.Label == null);
            Assert.GreaterOrEqual(slot, 0, "a rank 2 slot");
            vance.Spells.Prepared.Prepare(slot, Locks.KnockSpellId, 2);
            return vance;
        }

        [Test]
        public void Knock_IsOfferedOnlyWithAReadySlot_AndSpendsIt()
        {
            var vance = VanceWithKnock(3);
            var lockState = new LockState("good");
            Assert.IsNotNull(Locks.KnockOption(vance));

            var message = Locks.CastKnock(vance, lockState, Settings, new ScriptedDiceRoller(2));

            StringAssert.Contains("casts knock", message);
            Assert.IsTrue(lockState.Knocked);
            Assert.IsNull(Locks.KnockOption(vance), "the slot is spent");
            StringAssert.Contains("can't cast knock", Locks.CastKnock(vance, new LockState("good"), Settings, new ScriptedDiceRoller(10)));
            Assert.IsNull(Locks.KnockOption(Member("build.quickstart-fighter")), "no knock, no button");
        }

        [Test]
        public void Knock_GivesPlusFourStatus_ToPickALockAndForceOpen()
        {
            var rogue = Member("build.quickstart-rogue");
            foreach (var tools in Settings.LockpickItems.Take(1))
            {
                Assert.IsTrue(rogue.Inventory.Grid.TryAdd(new InventoryItem(Registry.Get<ItemData>(tools))));
            }

            var thievery = rogue.Character.GetStatistic(Locks.ThieveryId).Modifier;
            // A simple lock (DC 20): a roll of 10 fails without a critical failure, so the picks survive both tries.
            var plain = new LockState("simple");
            var knocked = new LockState("simple") { Knocked = true };

            var plainMessage = Locks.PickALock(rogue, plain, Settings, new ScriptedDiceRoller(10));
            var knockedMessage = Locks.PickALock(rogue, knocked, Settings, new ScriptedDiceRoller(10));

            StringAssert.Contains($"Thievery {10 + thievery} vs DC 20", plainMessage);
            StringAssert.Contains($"Thievery {10 + thievery + Locks.KnockBonus} vs DC 20", knockedMessage);

            var forceMessage = Locks.ForceOpen(rogue, new LockState("superior") { Knocked = true }, Settings, new ScriptedDiceRoller(10));
            var athletics = rogue.Character.GetStatistic(Locks.AthleticsId).Modifier;
            StringAssert.Contains($"Athletics {10 + athletics + Locks.NoCrowbarPenalty + Locks.KnockBonus} vs DC 40", forceMessage);
        }

        [TestCase(3)]
        [TestCase(20)]
        public void KnocksOwnCheck_AddsTheCastersLevel_EvenUntrained(int level)
        {
            var vance = VanceWithKnock(level);
            var rank = vance.Character.Proficiencies[Locks.ThieveryId];
            var thievery = vance.Character.GetStatistic(Locks.ThieveryId).Modifier;
            var expected = 10 + thievery + Locks.KnockBonus + (rank == ProficiencyRank.Untrained ? level : 0);
            var lockState = new LockState("superior");

            var message = Locks.CastKnock(vance, lockState, Settings, new ScriptedDiceRoller(10));

            StringAssert.Contains($"Thievery {expected} vs DC 40", message);
        }

        [Test]
        public void KnocksCheck_CountsLikePickALock_AndCanOpenThePoorLock()
        {
            var vance = VanceWithKnock(3);
            var lockState = new LockState("poor"); // DC 15, 2 successes

            var message = Locks.CastKnock(vance, lockState, Settings, new ScriptedDiceRoller(20));

            Assert.IsTrue(lockState.IsOpen, message + " (a natural 20 is a critical success: two successes)");
            StringAssert.Contains("springs open", message);
        }

        // ---------- turn-order names ----------

        [TestCase("Hollow Banner Cutthroat", 2, "Cutthroat 2")]
        [TestCase("Blackwood Man-at-Arms", 1, "Man-at-Arms 1")]
        [TestCase("Giant Rat", 3, "Giant Rat 3")]
        [TestCase("Bone Sentry", 1, "Bone Sentry 1")] // Z-2: names up to 14 letters are kept whole
        [TestCase("Tunnel Rat", 1, "Tunnel Rat 1")]
        public void SeveralOfOneKind_GetShortNumberedTileNames(string name, int number, string expected)
        {
            Assert.AreEqual(expected, TurnOrderNames.Numbered(name, number));
            Assert.LessOrEqual(TurnOrderNames.Numbered(name, number).Length, 14, "fits a turn-order tile");
        }
    }
}
