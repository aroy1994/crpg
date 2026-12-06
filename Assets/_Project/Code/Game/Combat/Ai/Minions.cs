using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Movement;
using Crpg.Game.Spells;

namespace Crpg.Game.Combat.Ai
{
    /// <summary>
    /// Summoned creatures (Player Core, summoned and minion traits): a summoning spell calls a creature of the right
    /// kind and level onto the caster's side. It has no turn of its own: it uses 2 actions right after the spell is cast
    /// and again each time the caster Sustains the spell, chosen by the creature AI. It is banished when it drops to 0
    /// HP, when the spell ends, or when its summoner falls.
    /// </summary>
    public static class Minions
    {
        /// <summary>Remaster summoning: the highest creature level for each spell rank (rank 1: −1 ... rank 10: 15).</summary>
        public static readonly int[] MaxLevelByRank = { -1, 1, 2, 3, 5, 7, 9, 11, 13, 15 };

        public const int MinionActions = 2;

        public static int MaxLevel(int rank) => MaxLevelByRank[System.Math.Max(1, System.Math.Min(rank, MaxLevelByRank.Length)) - 1];

        /// <summary>The creatures a summoning spell can call at this rank: any of its traits, level within the limit; strongest first.</summary>
        public static IEnumerable<CreatureData> Candidates(ContentRegistry registry, SpellSummonData summon, int rank)
        {
            var max = MaxLevel(rank);
            return registry.OfType<CreatureData>()
                .Where(c => c.Level <= max && c.Traits.Any(t => summon.Traits.Contains(t)) && !c.Traits.Contains(UniqueTrait))
                .OrderByDescending(c => c.Level).ThenByDescending(c => c.HitPoints).ThenBy(c => c.Id);
        }

        public const string UniqueTrait = "trait.unique";

        /// <summary>Calls the creature, sets it down at the spot, and lets it act once.</summary>
        public static Combatant Summon(Encounter encounter, Combatant caster, SpellCastOption option, GroundPoint spot, int rounds)
        {
            var registry = encounter.Registry;
            var data = registry == null ? null : Candidates(registry, option.Spell.Effect.Summon, option.Rank).FirstOrDefault();
            if (data == null)
            {
                encounter.Log.Add($"{option.Spell.Name} finds nothing to answer the call.");
                return null;
            }

            var number = encounter.Combatants.Count(c => c.SummonedBy != null) + 1;
            var side = caster.Side == CombatSide.Enemies ? CombatSide.Enemies : CombatSide.Allies;
            var minion = CombatantFactory.FromCreature(data, $"{data.Id}#summoned{number}", 1000 + number, side, registry);
            minion.Position = spot;
            minion.SummonedBy = caster;

            var holder = new CombatEffect(option.Spell.Name, CombatEffectKind.Summoning, caster) { SpellId = option.Spell.Id };
            if (option.Spell.Sustained)
            {
                holder.UntilEndOfTurn(encounter, caster, next: true);
                var active = new Spells.ActiveSpell(option.Spell, option.Rank);
                active.Effects.Add((caster, holder));
                caster.ActiveSpells.Add(active);
            }
            else
            {
                holder.ForRounds(caster, rounds);
            }

            encounter.AddEffect(caster, holder);
            minion.SummonHolder = holder;
            encounter.Join(minion);
            encounter.Log.Add($"{caster.Name}'s {option.Spell.Name} calls a {data.Name}.");
            Act(encounter, minion);
            return minion;
        }

        /// <summary>The minion takes its 2 actions now (after the summoning, and on each Sustain).</summary>
        public static void Act(Encounter encounter, Combatant minion)
        {
            if (minion == null || minion.IsRemoved || !encounter.IsActive)
            {
                return;
            }

            var brain = new SimpleEnemyBrain();
            encounter.ActAs(minion, () =>
            {
                var report = minion.Creature.StartTurn(encounter.Roller);
                minion.Creature.Turn.LoseActions(TurnStateActionsPerTurn - MinionActions);
                for (var step = 0; step < 4 && encounter.IsActive && minion.CanFight && minion.Creature.Turn.ActionsRemaining > 0; step++)
                {
                    var decision = brain.Decide(encounter, minion);
                    if (decision.EndsTurn || encounter.Perform(decision.Action, decision.Target, out _) == null)
                    {
                        break;
                    }
                }

                minion.Creature.EndTurn(encounter.Roller);
            });
        }

        private const int TurnStateActionsPerTurn = Rules.Actions.TurnState.ActionsPerTurn;

        /// <summary>Sustaining a summoning spell: its creature acts again.</summary>
        public static void Sustained(Encounter encounter, Combatant caster, string spellId)
        {
            foreach (var minion in encounter.Combatants.Where(c => c.SummonedBy == caster && !c.IsRemoved && c.SummonHolder?.SpellId == spellId).ToList())
            {
                Act(encounter, minion);
            }
        }

        /// <summary>After any action: summoned creatures whose spell ended, whose summoner fell, or who dropped, go away.</summary>
        public static void Banish(Encounter encounter)
        {
            foreach (var minion in encounter.Combatants.Where(c => c.SummonedBy != null && !c.IsBanished).ToList())
            {
                var over = minion.SummonHolder == null || !minion.SummonedBy.Effects.Contains(minion.SummonHolder);
                if (over || minion.SummonedBy.IsRemoved || minion.Creature.HitPoints == 0)
                {
                    minion.IsBanished = true;
                    if (minion.SummonHolder != null)
                    {
                        CombatEffects.Remove(minion.SummonedBy, minion.SummonHolder);
                    }

                    encounter.Log.Add($"{minion.Name} vanishes.");
                }
            }
        }
    }
}
