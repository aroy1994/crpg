using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat
{
    /// <summary>
    /// Initiative is a Perception check (plus anything aimed at initiative, like Incredible Initiative). Ties go to enemies before the party (the default PF2e tie rule), then to the
    /// higher Perception modifier, then to the creature's fixed order on its side.
    /// </summary>
    public static class Initiative
    {
        public static IReadOnlyList<Combatant> Roll(IEnumerable<Combatant> combatants, IDiceRoller roller)
        {
            var list = combatants.ToList();
            foreach (var combatant in list)
            {
                // Exploration activities can swap the skill (Avoid Notice: Stealth) and add bonuses (Scout: +1).
                var statistic = combatant.InitiativeStatistic == null
                    ? combatant.Creature.Initiative(combatant.InitiativeModifiers)
                    : combatant.Creature.GetStatistic(combatant.InitiativeStatistic, combatant.InitiativeModifiers);
                combatant.InitiativeRoll = statistic.Roll(roller, 0);
            }

            return Order(list);
        }

        public static IReadOnlyList<Combatant> Order(IEnumerable<Combatant> combatants)
        {
            return combatants
                .OrderByDescending(c => c.Initiative)
                .ThenBy(c => c.Side == CombatSide.Enemies ? 0 : 1)
                .ThenByDescending(c => Perception(c).Modifier)
                .ThenBy(c => c.Order)
                .ToList();
        }

        private static StatisticValue Perception(Combatant combatant) => combatant.Creature.GetStatistic(StandardStatistics.Perception);
    }
}
