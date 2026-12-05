using System;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Spells;
using Crpg.Rules.Spells;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>Each class's day of spells, built from class data and the test builds (Player Core / Player Core 2).</summary>
    public class SpellcasterTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        /// <summary>A caster from a test build, optionally at another level or with build changes (feats stay those of level 1).</summary>
        private static Spellcaster Caster(string buildId, int level = 1, Action<BuildData> change = null)
        {
            var built = CharacterFactory.Create(Registry.Get<BuildData>(buildId), Registry);
            var build = built.Build.Clone();
            build.Level = level;
            change?.Invoke(build);
            var wrapped = new BuiltCharacter(build, built.Character, built.Weapons, built.Armor, built.Shield, built.Gear, built.Feats, built.FeatChoices);
            var caster = new Spellcaster(wrapped, Registry);
            caster.CarryOver(null);
            return caster;
        }

        [Test]
        public void Cleric_HasTwoSlotsFourFontSlotsFiveCantripsAndADomainSpell()
        {
            var cleric = Caster("build.quickstart-cleric");

            Assert.IsTrue(cleric.IsPrepared);
            Assert.AreEqual("divine", cleric.Tradition);
            Assert.AreEqual(2, cleric.Prepared.Slots.Count(s => s.Label == null && s.Rank == 1));
            var font = cleric.Prepared.Slots.Where(s => s.Label == "divine font").ToList();
            Assert.AreEqual(4, font.Count);
            Assert.IsTrue(font.All(s => s.Rank == 1 && s.SpellId == SpellIds.Heal), "the default preparation fills the font with heal");
            Assert.AreEqual(5, cleric.CantripCount);
            Assert.AreEqual(5, cleric.Cantrips().Count());
            CollectionAssert.AreEqual(new[] { "spell.protectors-sacrifice" }, cleric.FocusSpells);
            Assert.AreEqual(1, cleric.Focus.Max);
        }

        [Test]
        public void Cleric_CanPrepareTheSaintsGrantedSpells_ButNotOtherTraditions()
        {
            var cleric = Caster("build.quickstart-cleric");
            var slot = cleric.Prepared.Slots.First(s => s.Label == null);
            var options = cleric.PreparableFor(slot).Select(s => s.Id).ToList();

            CollectionAssert.Contains(options, "spell.sure-strike", "Aldric grants Sure Strike");
            CollectionAssert.Contains(options, "spell.bless");
            CollectionAssert.DoesNotContain(options, "spell.force-barrage", "arcane only");
            CollectionAssert.DoesNotContain(options, "spell.see-the-unseen", "rank 2 doesn't fit a rank 1 slot");
        }

        [TestCase(5, 5, 3)]
        [TestCase(15, 6, 8)]
        [TestCase(20, 6, 10)]
        public void Cleric_FontGrowsAndStaysAtTheHighestRank(int level, int count, int rank)
        {
            var cleric = Caster("build.quickstart-cleric", level);
            var font = cleric.Prepared.Slots.Where(s => s.Label == "divine font").ToList();

            Assert.AreEqual(count, font.Count);
            Assert.IsTrue(font.All(s => s.Rank == rank));
            Assert.AreEqual(rank, cleric.CantripRank);
        }

        [Test]
        public void PreparedSlot_IsSpentWhenCast_AndRefreshedByDailyPreparations()
        {
            var cleric = Caster("build.quickstart-cleric");
            var heal = cleric.CastOptions().First(o => o.Kind == SpellSourceKind.PreparedSlot && o.Spell.Id == SpellIds.Heal);

            Assert.AreEqual(1, cleric.Spend(heal));
            Assert.IsFalse(cleric.CastOptions().Single(o => o.SlotIndex == heal.SlotIndex).Usable);

            cleric.PrepareDaily(cleric.LastPreparation);
            Assert.IsTrue(cleric.CastOptions().Single(o => o.SlotIndex == heal.SlotIndex).Usable);
        }

        [Test]
        public void Cantrips_CostNothingAndUseHalfLevel()
        {
            var cleric = Caster("build.quickstart-cleric", 7);
            var cantrip = cleric.CastOptions().First(o => o.Kind == SpellSourceKind.Cantrip);

            Assert.AreEqual(4, cantrip.Rank);
            cleric.Spend(cantrip);
            cleric.Spend(cantrip);
            Assert.IsTrue(cleric.CastOptions().First(o => o.Spell.Id == cantrip.Spell.Id).Usable);
        }

        [Test]
        public void FocusSpell_CostsAPoint_AndRefocusRestoresIt()
        {
            var cleric = Caster("build.quickstart-cleric");
            var focus = cleric.CastOptions().Single(o => o.Kind == SpellSourceKind.Focus);

            cleric.Spend(focus);
            Assert.IsFalse(cleric.CastOptions().Single(o => o.Kind == SpellSourceKind.Focus).Usable);
            Assert.IsTrue(cleric.Focus.Refocus());
            Assert.IsTrue(cleric.CastOptions().Single(o => o.Kind == SpellSourceKind.Focus).Usable);
        }

        [Test]
        public void Sorcerer_RepertoireHasBloodlineGifts_AndSlotsSpendByRank()
        {
            var sorcerer = Caster("build.quickstart-sorcerer");

            Assert.IsTrue(sorcerer.IsSpontaneous);
            Assert.AreEqual("divine", sorcerer.Tradition, "angelic bloodline");
            Assert.IsTrue(sorcerer.Repertoire.Knows("spell.light"), "angelic cantrip gift");
            Assert.IsTrue(sorcerer.Repertoire.Knows("spell.heal"), "angelic rank 1 gift");
            Assert.IsFalse(sorcerer.Repertoire.Knows("spell.spiritual-armament"), "rank 2 gift waits for rank 2 slots");
            CollectionAssert.AreEqual(new[] { "spell.angelic-halo" }, sorcerer.FocusSpells);

            var bless = sorcerer.CastOptions().Single(o => o.Spell.Id == "spell.bless");
            for (var i = 0; i < 3; i++)
            {
                sorcerer.Spend(sorcerer.CastOptions().First(o => o.Kind == SpellSourceKind.SpontaneousSlot && o.Rank == 1));
            }

            Assert.IsFalse(sorcerer.CastOptions().Single(o => o.Spell.Id == bless.Spell.Id).Usable, "three rank 1 slots, all spent");
        }

        [Test]
        public void Sorcerer_SignatureSpellsHeightenFreely_FromLevelThree()
        {
            var plain = Caster("build.quickstart-sorcerer", 3);
            Assert.IsFalse(plain.CastOptions().Any(o => o.Spell.Id == "spell.bless" && o.Rank == 2), "not signature");

            var signature = Caster("build.quickstart-sorcerer", 3, b => b.SignatureSpells.Add("spell.bless"));
            var bless = signature.CastOptions().Single(o => o.Spell.Id == "spell.bless" && o.Rank == 2);
            Assert.IsTrue(bless.IsHeightened);

            var tooEarly = Caster("build.quickstart-sorcerer", 2, b => b.SignatureSpells.Add("spell.bless"));
            Assert.IsFalse(tooEarly.Repertoire.Signature.Any(), "signature spells start at 3rd level");
        }

        [Test]
        public void Wizard_PreparesFromTheSpellbook_WithCurriculumSlots()
        {
            var vance = Caster("build.vance");

            Assert.IsNotNull(vance.Spellbook);
            Assert.AreEqual(6, vance.CantripCount, "5 + a curriculum cantrip");
            var curriculum = vance.Prepared.Slots.Single(s => s.Label == "curriculum");
            CollectionAssert.AreEquivalent(new[] { "spell.breathe-fire", "spell.force-barrage" }, vance.PreparableFor(curriculum).Select(s => s.Id), "curriculum spells in the spellbook");
            CollectionAssert.AreEquivalent(new[] { "spell.shield", "spell.telekinetic-projectile" }, vance.PreparableCantrips(5).Select(s => s.Id));
            CollectionAssert.DoesNotContain(vance.PreparableFor(vance.Prepared.Slots[0]).Select(s => s.Id), "spell.command", "not in his spellbook");
            Assert.IsTrue(vance.Prepared.Slots.All(s => s.SpellId != null), "the default preparation fills every slot");
            CollectionAssert.AreEqual(new[] { "spell.force-bolt" }, vance.FocusSpells);
        }

        [Test]
        public void Wizard_SpellSubstitution_SwapsAnUnspentSlot()
        {
            var vance = Caster("build.vance");
            var index = vance.Prepared.Slots.ToList().FindIndex(s => s.Label == null);

            Assert.IsNull(vance.Substitute(index, "spell.grease"));
            Assert.AreEqual("spell.grease", vance.Prepared.Slots[index].SpellId);
            Assert.AreEqual("spell.grease", vance.LastPreparation.Slots[index], "kept for tomorrow");

            var blender = Caster("build.vance", 1, b => b.SubclassIds[1] = WizardTheses.SpellBlending);
            Assert.IsNotNull(blender.Substitute(index, "spell.grease"), "needs the thesis");
        }

        [Test]
        public void Wizard_SpellBlending_TradesSlots()
        {
            var vance = Caster("build.vance", 5, b => b.SubclassIds[1] = WizardTheses.SpellBlending);
            var prep = new SpellPreparation { Blends = { new SpellBlend { FromRank = 1, ToRank = 3 }, new SpellBlend { FromRank = 2, ToRank = 0 } } };

            var problems = vance.PrepareDaily(prep);

            CollectionAssert.IsEmpty(problems);
            Assert.AreEqual(1, vance.Prepared.Slots.Count(s => s.Label == null && s.Rank == 1), "3 rank 1 slots, 2 traded");
            Assert.AreEqual(2, vance.Prepared.Slots.Count(s => s.Label == null && s.Rank == 2), "3 rank 2 slots, 1 traded for cantrips");
            Assert.AreEqual(1, vance.Prepared.Slots.Count(s => s.Label == "blended slot" && s.Rank == 3));
            Assert.AreEqual(8, vance.CantripCount, "5 + curriculum + 2 from the trade");
        }

        [TestCase(1, 4, "two ranks higher at most")]
        [TestCase(3, 3, "must go up")]
        public void Wizard_SpellBlending_RejectsBadTrades(int from, int to, string why)
        {
            var vance = Caster("build.vance", 5, b => b.SubclassIds[1] = WizardTheses.SpellBlending);

            Assert.IsNotEmpty(vance.PrepareDaily(new SpellPreparation { Blends = { new SpellBlend { FromRank = from, ToRank = to } } }), why);
        }

        [Test]
        public void Rebuild_KeepsSpentSlotsAndFocusPoints()
        {
            var cleric = Caster("build.quickstart-cleric");
            var slot = cleric.CastOptions().First(o => o.Kind == SpellSourceKind.PreparedSlot);
            cleric.Spend(slot);
            cleric.Spend(cleric.CastOptions().Single(o => o.Kind == SpellSourceKind.Focus));

            var built = CharacterFactory.Create(Registry.Get<BuildData>("build.quickstart-cleric"), Registry);
            var rebuilt = new Spellcaster(built, Registry);
            rebuilt.CarryOver(cleric);

            Assert.IsTrue(rebuilt.Prepared.Slots[slot.SlotIndex].Expended);
            Assert.AreEqual(0, rebuilt.Focus.Current);
        }

        [Test]
        public void NonCaster_HasNoSlotsOrFocus()
        {
            var fighter = Caster("build.hero");

            Assert.IsFalse(fighter.IsCaster);
            Assert.IsFalse(fighter.Focus.HasPool);
            CollectionAssert.IsEmpty(fighter.CastOptions());
        }

        /// <summary>M4 test content: every caster the player can start with or meet can cast something useful in a fight.</summary>
        [TestCase("build.quickstart-cleric", "spell.divine-lance", "spell.heal")]
        [TestCase("build.quickstart-sorcerer", "spell.divine-lance", "spell.heal")]
        [TestCase("build.vance", "spell.telekinetic-projectile", "spell.breathe-fire")]
        public void QuickStartCasters_HaveWorkingCombatSpells(string buildId, string cantripId, string slotSpellId)
        {
            var caster = Caster(buildId);
            var options = caster.CastOptions().ToList();
            var cantrip = options.FirstOrDefault(o => o.Spell.Id == cantripId && o.Kind == SpellSourceKind.Cantrip);
            Assert.IsNotNull(cantrip, cantripId);
            Assert.IsNotNull(cantrip.Spell.Effect, "the cantrip runs in combat");
            var slotted = options.FirstOrDefault(o => o.Spell.Id == slotSpellId && o.Kind != SpellSourceKind.Cantrip && o.Usable);
            Assert.IsNotNull(slotted, slotSpellId);
            Assert.IsNotNull(slotted.Spell.Effect);
            Assert.IsTrue(options.Where(o => o.Kind != SpellSourceKind.Focus).All(o => o.Spell != null));
        }

        [Test]
        public void QuickStartCleric_HasAWorkingDomainFocusSpell()
        {
            var caster = Caster("build.quickstart-cleric");
            var focus = caster.CastOptions().Single(o => o.Kind == SpellSourceKind.Focus);
            Assert.AreEqual("spell.protectors-sacrifice", focus.Spell.Id);
            Assert.IsTrue(focus.Usable);
        }
    }
}
