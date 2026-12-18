using System;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Saves;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>P-1: the rules-side parts of the playtest fixes (starting kit, the fist, the save list).</summary>
    public class PlaytestFixTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static Combatant From(BuildData build, float x = 0f) =>
            new Combatant[] { CombatantFactory.FromBuild(CharacterFactory.Create(build, Registry), Registry, 0) }
                .Select(c => { c.Position = new Crpg.Game.Movement.GroundPoint(x, 0f); return c; }).Single();

        [Test]
        public void AHomeMadeCharacter_StartsWithItsClassKit_LikeTheQuickStartOne()
        {
            var build = CharacterCreationTests.HumanFighter().ToBuild("build.player");
            var quick = Registry.Get<BuildData>("build.quickstart-fighter");
            CollectionAssert.AreEqual(quick.Weapons, build.Weapons);
            Assert.AreEqual(quick.Armor, build.Armor);
            Assert.AreEqual(quick.Shield, build.Shield);
            CollectionAssert.AreEqual(quick.Gear, build.Gear);
            Assert.IsNotEmpty(build.Weapons);
        }

        [Test]
        public void EveryPlayableClass_NamesAStartingKitThatExists()
        {
            foreach (var cls in Registry.OfType<ClassData>().Where(c => GameRelease.IsSelectable(c.PlayerSelectableFrom) || c.StartingKit != null)) // HH-3: a class joins creation with its kit
            {
                Assert.IsFalse(string.IsNullOrEmpty(cls.StartingKit), cls.Id);
                Assert.IsTrue(Registry.TryGet<BuildData>(cls.StartingKit, out _), cls.Id + " -> " + cls.StartingKit);
            }
        }

        [Test]
        public void TheFist_IsAlwaysListed_AndNeedsAFreeHand()
        {
            var swordAndBoard = From(Registry.Get<BuildData>("build.quickstart-fighter").Clone());
            Assert.IsTrue(swordAndBoard.Weapons.Any(w => w.Id == CombatantFactory.FistId), "listed with a sword and shield");
            Assert.IsFalse(swordAndBoard.HeldWeaponIds.Contains(CombatantFactory.FistId), "never counted as held");
            Assert.IsFalse(swordAndBoard.HasFreeHand);

            var swordOnly = Registry.Get<BuildData>("build.quickstart-fighter").Clone();
            swordOnly.Shield = null;
            var duelist = From(swordOnly);
            Assert.IsTrue(duelist.HasFreeHand);
            Assert.AreEqual(1, duelist.HeldWeapons.Count(), "the sword alone is in hand");

            var rat = CombatantFactory.FromCreature(Registry.Get<CreatureData>("creature.giant-rat"), "rat", 1);
            rat.Position = new Crpg.Game.Movement.GroundPoint(5f, 0f);
            var encounter = new Encounter(new[] { swordAndBoard, rat }, new FakeTerrain(), new RandomDiceRoller());
            var fist = new StrikeAction(swordAndBoard.Weapons.Single(w => w.Id == CombatantFactory.FistId));
            StringAssert.Contains("free hand", fist.WhyNot(encounter, swordAndBoard, ActionTarget.For(rat)));

            var encounter2 = new Encounter(new[] { duelist, CombatantFactory.FromCreature(Registry.Get<CreatureData>("creature.giant-rat"), "rat2", 1) }, new FakeTerrain(), new RandomDiceRoller());
            var rat2 = encounter2.Combatants.Single(c => c.Id == "rat2");
            rat2.Position = new Crpg.Game.Movement.GroundPoint(5f, 0f);
            Assert.IsNull(new StrikeAction(duelist.Weapons.Single(w => w.Id == CombatantFactory.FistId)).WhyNot(encounter2, duelist, ActionTarget.For(rat2)));
        }

        [Test]
        public void TheSaveList_OnlyShowsSaveFiles()
        {
            var folder = Path.Combine(Path.GetTempPath(), "crpg-p1-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                File.WriteAllText(Path.Combine(folder, "options.json"), "{}");
                File.WriteAllText(Path.Combine(folder, "notes.json"), "{}");
                Assert.IsEmpty(new SaveSlots(folder, new SaveSettingsData()).List());
                Assert.IsTrue(SaveSlots.IsSaveFile("save-20261213-101010-000.json"));
                Assert.IsTrue(SaveSlots.IsSaveFile("autosave-2.json"));
                Assert.IsTrue(SaveSlots.IsSaveFile("quicksave.json"));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }
    }
}
