using System.Collections.Generic;
using Crpg.Game.Combat.Actions;
using Crpg.Rules.Checks;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat
{
    /// <summary>
    /// Whether an enemy that can see toward a party member notices them, decided by Perception and Stealth instead of
    /// by distance alone: someone Avoiding Notice rolls Stealth against the enemy's Perception DC; someone the darkness
    /// hides from the enemy is noticed only if its Perception check beats their Stealth DC; anyone else in plain view
    /// is noticed. Each pair rolls once (secretly) and keeps the result until <see cref="Clear"/>.
    /// </summary>
    public sealed class Noticing
    {
        private readonly Dictionary<(Combatant enemy, Combatant member, bool sneaking, bool dark), bool> _results = new Dictionary<(Combatant, Combatant, bool, bool), bool>();

        public bool Notices(Combatant enemy, Combatant member, bool avoidingNotice, bool hiddenByDarkness, IDiceRoller roller)
        {
            var key = (enemy, member, avoidingNotice, hiddenByDarkness);
            if (_results.TryGetValue(key, out var known))
            {
                return known;
            }

            bool noticed;
            if (avoidingNotice)
            {
                var stealth = member.Creature.GetStatistic(Stealth.StealthId);
                noticed = !Stealth.Resolve(roller.Roll(20), stealth, enemy.Creature.GetStatistic(StandardStatistics.Perception).Dc, 0).IsSuccess();
            }
            else if (hiddenByDarkness)
            {
                var perception = enemy.Creature.GetStatistic(StandardStatistics.Perception);
                noticed = Stealth.Resolve(roller.Roll(20), perception, member.Creature.GetStatistic(Stealth.StealthId).Dc, 0).IsSuccess();
            }
            else
            {
                noticed = true;
            }

            _results[key] = noticed;
            return noticed;
        }

        /// <summary>Forgets every result (a new area, or after a fight), so the next approach rolls again.</summary>
        public void Clear() => _results.Clear();
    }
}
