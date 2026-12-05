using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Spells;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>M4 step 4: casting healing spells from the character sheet between fights, and Refocus.</summary>
    public class OutOfCombatCastingTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static (PartyState party, PartyMember cleric, PartyMember fighter) Party()
        {
            var party = new PartyState(Registry);
            var cleric = party.Add(Registry.Get<BuildData>("build.quickstart-cleric").Clone());
            var fighter = party.Add(Registry.Get<BuildData>("build.quickstart-fighter").Clone());
            return (party, cleric, fighter);
        }

        private static SpellCastOption Heal(PartyMember cleric) =>
            cleric.Spells.CastOptions().First(o => o.Spell.Id == SpellIds.Heal && o.Usable);

        [Test]
        public void Heal_UsesTheTwoActionVersion_AndSpendsTheSlot()
        {
            var (_, cleric, fighter) = Party();
            fighter.Character.TakeDamage(fighter.Character.MaxHitPoints - 1, false);
            var option = Heal(cleric);
            Assert.AreEqual(2, OutOfCombatCasting.BestActions(option));

            // 1d8 rolls 5, plus 8 for the 2-action version.
            var message = OutOfCombatCasting.Cast(cleric, option, fighter, new ScriptedDiceRoller(5));

            StringAssert.Contains("restores 13 HP", message);
            Assert.AreEqual(14, fighter.Character.HitPoints);
            Assert.IsFalse(cleric.Spells.CastOptions().Any(o => o.Kind == option.Kind && o.SlotIndex == option.SlotIndex && o.Usable));
        }

        [Test]
        public void Cantrips_AndAttackSpells_CantBeQuickCast()
        {
            var (_, cleric, _) = Party();
            var attacks = cleric.Spells.CastOptions().Where(o => o.Spell.Effect != null && o.Spell.Effect.Damage.Count > 0 && o.Spell.Effect.Healing == null);
            Assert.IsTrue(attacks.Any());
            Assert.IsTrue(attacks.All(o => !OutOfCombatCasting.CanQuickCast(o)));
        }

        [Test]
        public void Refocus_TakesTenMinutes_AndCapsAtTheMax()
        {
            var (party, cleric, _) = Party();
            var focus = cleric.Spells.Focus;
            Assert.IsTrue(focus.HasPool);
            focus.Spend();
            var before = party.Clock.Minutes;

            StringAssert.Contains("1/1", OutOfCombatCasting.Refocus(party, cleric));
            Assert.AreEqual(before + 10, party.Clock.Minutes);
            StringAssert.Contains("already full", OutOfCombatCasting.Refocus(party, cleric));
            Assert.AreEqual(before + 10, party.Clock.Minutes);
        }

        [Test]
        public void ChoosingAPreparation_AppliesAtOnce_UntilSomethingIsSpent()
        {
            var party = new PartyState(Registry);
            var vance = party.Add(Registry.Get<BuildData>("build.vance").Clone()).Spells;
            var prep = vance.LastPreparation.Clone();
            prep.Slots[0] = "spell.grease";

            Assert.IsEmpty(vance.ChoosePreparation(prep));
            Assert.AreEqual("spell.grease", vance.Prepared.Slots[0].SpellId);

            // Once a slot is cast, a new choice waits for the next rest.
            vance.Spend(vance.CastOptions().First(o => o.Kind == SpellSourceKind.PreparedSlot));
            var later = prep.Clone();
            later.Slots[0] = "spell.sure-strike";
            vance.ChoosePreparation(later);
            Assert.AreEqual("spell.grease", vance.Prepared.Slots[0].SpellId);
            Assert.AreEqual("spell.sure-strike", vance.NextPreparation.Slots[0]);

            PartyCare.Rest(party);
            Assert.AreEqual("spell.sure-strike", vance.Prepared.Slots[0].SpellId);
            Assert.IsNull(vance.Planned);
        }

        [Test]
        public void SlotsWith_PreviewsBlends_WithoutChangingToday()
        {
            var party = new PartyState(Registry);
            var build = Registry.Get<BuildData>("build.vance").Clone();
            build.SubclassIds[1] = WizardTheses.SpellBlending;
            var vance = party.Add(build).Spells;
            var cantrips = vance.CantripCount;
            var before = vance.Prepared.Slots.Count;

            var slots = vance.SlotsWith(new[] { new SpellBlend { FromRank = 1, ToRank = 0 } }, out var problems);

            Assert.IsEmpty(problems);
            Assert.AreEqual(before - 1, slots.Count);
            Assert.AreEqual(cantrips, vance.CantripCount);
            Assert.AreEqual(before, vance.Prepared.Slots.Count);
        }
    }
}
