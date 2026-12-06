using System;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Spells;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>M4 step 5: scrolls, wands and staves (GM Core), spellshapes (Reach and Widen Spell), Cantrip Expansion.</summary>
    public class ItemCastingTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static (PartyState party, PartyMember member) Member(string buildId)
        {
            var party = new PartyState(Registry);
            return (party, party.Add(Registry.Get<BuildData>(buildId).Clone()));
        }

        private static InventoryItem Give(PartyMember member, string itemId, string spellId = null, int quantity = 1)
        {
            var item = new InventoryItem(Registry.Get<ItemData>(itemId), quantity) { Spell = spellId == null ? null : Registry.Get<SpellData>(spellId) };
            Assert.IsTrue(member.Inventory.Grid.TryAdd(item));
            return member.Inventory.Grid.Items.First(i => i.StacksWith(item));
        }

        private static SpellCastOption Option(PartyMember member, SpellSourceKind kind, string spellId) =>
            member.Spells.CastOptions().FirstOrDefault(o => o.Kind == kind && o.Spell.Id == spellId);

        [Test]
        public void Scroll_CastsAtItsRank_OnlyFromTheCastersList_AndIsUsedUp()
        {
            var (_, cleric) = Member("build.quickstart-cleric");
            Give(cleric, "item.1st-rank-scroll", SpellIds.Heal, 2);
            Give(cleric, "item.1st-rank-scroll", "spell.breathe-fire");

            var heal = Option(cleric, SpellSourceKind.Scroll, SpellIds.Heal);
            Assert.IsNotNull(heal);
            Assert.AreEqual(1, heal.Rank);
            Assert.IsNull(Option(cleric, SpellSourceKind.Scroll, "spell.breathe-fire"), "Breathe fire isn't on the divine list.");

            var patient = cleric;
            patient.Character.TakeDamage(5, false);
            OutOfCombatCasting.Cast(cleric, heal, patient, new ScriptedDiceRoller(4));
            Assert.AreEqual(1, cleric.Inventory.Grid.Items.Single(i => i.Spell?.Id == SpellIds.Heal).Quantity);
        }

        [Test]
        public void ScrollsReadInAFight_LeaveTheInventoryWhenItEnds()
        {
            var (_, cleric) = Member("build.quickstart-cleric");
            Give(cleric, "item.1st-rank-scroll", SpellIds.Heal);
            var combatant = CombatTestKit.Party("build.quickstart-cleric", 0, 0);
            cleric.JoinFight(combatant);

            cleric.Spells.Spend(Option(cleric, SpellSourceKind.Scroll, SpellIds.Heal));
            Assert.IsNull(Option(cleric, SpellSourceKind.Scroll, SpellIds.Heal), "A read scroll can't be read again.");
            Assert.IsTrue(cleric.Inventory.Grid.Items.Any(i => i.Spell?.Id == SpellIds.Heal), "Still carried until the fight ends.");

            cleric.LeaveFight(combatant);
            Assert.IsFalse(cleric.Inventory.Grid.Items.Any(i => i.Spell?.Id == SpellIds.Heal));
        }

        [Test]
        public void Scrolls_WithDifferentSpells_DontStack()
        {
            var (_, cleric) = Member("build.quickstart-cleric");
            Give(cleric, "item.1st-rank-scroll", SpellIds.Heal);
            Give(cleric, "item.1st-rank-scroll", "spell.bless");
            Give(cleric, "item.1st-rank-scroll", SpellIds.Heal);
            Assert.AreEqual(2, cleric.Inventory.Grid.Items.Count(i => ItemCasting.IsScroll(i)));
            Assert.AreEqual(2, cleric.Inventory.Grid.Items.Single(i => i.Spell?.Id == SpellIds.Heal).Quantity);
        }

        [Test]
        public void Wand_WorksOncePerDay_AndRechargesOnRest()
        {
            var (party, vance) = Member("build.vance");
            Give(vance, "item.magic-wand-1st-rank-spell", "spell.sleep");
            var wand = Option(vance, SpellSourceKind.Wand, "spell.sleep");
            Assert.IsTrue(wand.Usable);

            vance.Spells.Spend(wand);
            Assert.IsFalse(Option(vance, SpellSourceKind.Wand, "spell.sleep").Usable);

            PartyCare.Rest(party);
            Assert.IsTrue(Option(vance, SpellSourceKind.Wand, "spell.sleep").Usable);
        }

        [Test]
        public void Staff_GetsChargesEqualToTheHighestSlot_CantripsAreFree()
        {
            var (party, vance) = Member("build.vance");
            var staff = Give(vance, "item.staff-of-fire");
            PartyCare.Rest(party);
            Assert.AreEqual(1, staff.Charges, "A level 1 wizard's highest slot is rank 1.");

            var ignition = Option(vance, SpellSourceKind.Staff, "spell.ignition");
            Assert.AreEqual(vance.Spells.CantripRank, ignition.Rank);
            Assert.AreEqual(0, ignition.Charges);

            vance.Spells.Spend(Option(vance, SpellSourceKind.Staff, "spell.breathe-fire"));
            Assert.AreEqual(0, staff.Charges);
            Assert.IsFalse(Option(vance, SpellSourceKind.Staff, "spell.breathe-fire").Usable);
            Assert.IsTrue(Option(vance, SpellSourceKind.Staff, "spell.ignition").Usable);
        }

        [Test]
        public void Staff_NeedsASpellOnTheCastersList()
        {
            var (party, cleric) = Member("build.quickstart-cleric");
            var staff = Give(cleric, "item.staff-of-fire");
            PartyCare.Rest(party);
            Assert.AreEqual(0, staff.Charges, "Ignition and breathe fire are arcane/primal, not divine.");
            Assert.IsNull(cleric.Spells.PreparedStaff);
        }

        [Test]
        public void ReachSpell_Adds30Feet_AndTurnsTouchInto30Feet()
        {
            var arc = Registry.Get<SpellData>("spell.electric-arc");
            var plain = new SpellCastOption(SpellSourceKind.Cantrip, arc, 1);
            Assert.AreEqual(60, SpellNumbers.For(plain.WithSpellshape(SpellshapeIds.Reach), 2).RangeFeet);

            var touch = Registry.OfType<SpellData>().First(s => s.Effect != null && !s.Effect.Narrative && s.CastActions.Count > 0 && string.Equals(s.Range, "touch", StringComparison.OrdinalIgnoreCase) && !s.Effect.ByActions.Any());
            var reached = SpellNumbers.For(new SpellCastOption(SpellSourceKind.Cantrip, touch, 1).WithSpellshape(SpellshapeIds.Reach), touch.CastActions.Max());
            Assert.AreEqual(30, SpellResolver.RangeFeet(touch, reached));
        }

        [Test]
        public void WidenSpell_GrowsBurstsConesAndLines_ButNotSmallBurstsOrSpellsWithADuration()
        {
            int Widened(string id)
            {
                var spell = Registry.Get<SpellData>(id);
                return SpellNumbers.For(new SpellCastOption(SpellSourceKind.PreparedSlot, spell, Math.Max(1, spell.Rank)).WithSpellshape(SpellshapeIds.Widen), spell.CastActions.Max()).Area.SizeFeet;
            }

            Assert.AreEqual(20, Widened("spell.breathe-fire"), "15-foot cone +5");
            Assert.AreEqual(15, Widened("spell.noise-blast"), "10-foot burst +5");
            Assert.AreEqual(40, Widened("spell.grim-tendrils"), "30-foot line +10");
            Assert.AreEqual(5, Widened("spell.sleep"), "a 5-foot burst can't be widened");
            Assert.AreEqual(15, Widened("spell.dizzying-colors"), "has a duration");
            Assert.AreEqual(15, Registry.Get<SpellData>("spell.breathe-fire").Area.SizeFeet, "the spell data itself is untouched");
        }

        [Test]
        public void Spellshapes_CostAnAction_AndOnlyApplyWhenTheFeatsAllowThem()
        {
            var sorcerer = CombatTestKit.Party("build.quickstart-sorcerer", 0, 0);
            var shaped = CastSpellAction.For(sorcerer, new[] { SpellshapeIds.Widen });
            var cone = shaped.FirstOrDefault(a => a.Numbers.Area?.Shape == "cone");
            if (cone != null)
            {
                Assert.AreEqual(cone.Actions + 1, cone.Cost(null, sorcerer, default));
                StringAssert.Contains("+Widen", cone.Name);
            }

            Assert.IsTrue(shaped.Where(a => !Spellshapes.Fits(a.Spell, SpellNumbers.For(a.Spell, a.Option.Rank, a.Actions), SpellshapeIds.Widen)).All(a => a.Option.Spellshapes.Count == 0));
        }

        [Test]
        public void WandOfWidening_CastsItsSpellWidened()
        {
            var (_, vance) = Member("build.vance");
            Give(vance, "item.wand-of-widening-1st-rank-spell", "spell.breathe-fire");
            var wand = Option(vance, SpellSourceKind.Wand, "spell.breathe-fire");
            CollectionAssert.AreEqual(new[] { SpellshapeIds.Widen }, wand.Spellshapes);
            var action = new CastSpellAction(wand, 2);
            Assert.AreEqual(3, action.Cost(null, null, default), "A 2-action spell takes 3 actions from the wand.");
            Assert.AreEqual(20, action.Numbers.Area.SizeFeet);
        }

        [Test]
        public void CantripExpansion_PreparedCastersPrepareTwoMore_SpontaneousOnesLearnTheirPicks()
        {
            BuiltCharacter With(string buildId, params string[] picks)
            {
                var build = Registry.Get<BuildData>(buildId).Clone();
                build.Feats.Add("feat.cantrip-expansion");
                if (picks.Length > 0)
                {
                    build.FeatChoices.Add(new BuildFeatChoiceData { Feat = "feat.cantrip-expansion", Values = picks.ToList() });
                }

                return CharacterFactory.Create(build, Registry);
            }

            var plainCleric = new Spellcaster(CharacterFactory.Create(Registry.Get<BuildData>("build.quickstart-cleric"), Registry), Registry);
            var cleric = new Spellcaster(With("build.quickstart-cleric"), Registry);
            Assert.AreEqual(plainCleric.CantripCount + 2, cleric.CantripCount);

            var sorcerer = new Spellcaster(With("build.quickstart-sorcerer", "spell.daze", "spell.shield"), Registry);
            Assert.IsTrue(sorcerer.Cantrips().Contains("spell.daze"));
            Assert.IsTrue(sorcerer.Cantrips().Contains("spell.shield"));
        }
    }
}
