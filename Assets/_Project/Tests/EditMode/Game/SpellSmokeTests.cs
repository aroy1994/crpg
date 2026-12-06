using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Spells;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// B-5: every spell the engine runs (not flagged, not narrative) can be cast in a fight with real dice, at its own
    /// rank, on a sensible target. Catches data the resolver can't handle rather than checking each spell's numbers.
    /// </summary>
    public class SpellSmokeTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static IEnumerable<string> WorkingSpells() => TestContent.Loaded.Registry.OfType<SpellData>()
            .Where(s => !s.NeedsEngineSupport && s.Effect != null && !s.Effect.Narrative)
            .Select(s => s.Id).OrderBy(id => id);

        [Test]
        public void ManySpellsWork()
        {
            Assert.GreaterOrEqual(WorkingSpells().Count(), 100);
        }

        [TestCaseSource(nameof(WorkingSpells))]
        public void Casts(string id)
        {
            var spell = Registry.Get<SpellData>(id);
            var caster = Party("build.vance", 0, 0);
            var ally = Party("build.quickstart-fighter", 5, 0);
            var foe = Enemy(0, 15);
            var encounter = new Encounter(new[] { caster, ally, foe }, new FakeTerrain(), new RandomDiceRoller(id.GetHashCode())) { Registry = Registry };
            encounter.Start("smoke");
            while (encounter.Active != caster)
            {
                encounter.EndTurn();
            }

            ally.Creature.TakeDamage(Crpg.Rules.Damage.DamageRollResult.Flat(3, "slashing"));
            var effect = spell.Effect;
            if (effect.OnlyCreatures == SpellEffectData.OwnMinion)
            {
                var summon = new SpellCastOption(SpellSourceKind.Cantrip, Registry.Get<SpellData>("spell.summon-animal"), 1) { Dc = 17 };
                SpellResolver.Cast(encounter, caster, summon, 3, ActionTarget.At(new Crpg.Game.Movement.GroundPoint(5, 5)));
            }

            var minion = encounter.Combatants.FirstOrDefault(c => c.SummonedBy == caster && !c.IsRemoved);
            var target = effect.OnlyCreatures == SpellEffectData.OwnMinion ? ActionTarget.For(minion)
                : effect.Summon != null || effect.Zone != null || spell.Area != null ? ActionTarget.At(foe.Position)
                : effect.Target == SpellEffectData.Ally ? ActionTarget.For(ally)
                : effect.Target == "self" ? ActionTarget.For(caster)
                : ActionTarget.For(foe);
            var actions = spell.CastActions.Count > 0 ? spell.CastActions.Max() : 2;
            var option = new SpellCastOption(SpellSourceKind.Cantrip, spell, System.Math.Max(1, spell.Rank)) { Dc = 17 };

            var outcome = SpellResolver.Cast(encounter, caster, option, actions, target);
            Assert.IsNotNull(outcome);
            Assert.IsFalse(string.IsNullOrEmpty(outcome.Summary));
        }
    }
}
