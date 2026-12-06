using System.Collections.Generic;
using System.Linq;

namespace Crpg.Game.Combat
{
    /// <summary>When a fight starts on its own: an enemy notices a party member it has line of sight to, within view distance.</summary>
    public static class CombatTrigger
    {
        /// <summary>How far a figure can be noticed at all in these scenes, in feet; within it, Perception and Stealth decide (<see cref="Noticing"/>).</summary>
        public const float DefaultSightRangeFeet = 60f;

        /// <summary>The first enemy that sees a party member, and who it sees; null if nobody is spotted.</summary>
        public static (Combatant enemy, Combatant spotted)? FindSighting(IEnumerable<Combatant> enemies, IEnumerable<Combatant> party, ICombatTerrain terrain, float rangeFeet = DefaultSightRangeFeet,
            System.Func<Combatant, Combatant, bool> notices = null)
        {
            var members = party.Where(p => p.CanFight).ToList();
            foreach (var enemy in enemies.Where(e => e.CanFight))
            {
                var spotted = members
                    .Where(p => CombatGeometry.Distance(enemy, p) <= rangeFeet && terrain.HasLineOfSight(enemy.Position, p.Position))
                    .Where(p => notices == null || notices(enemy, p))
                    .OrderBy(p => CombatGeometry.Distance(enemy, p))
                    .FirstOrDefault();
                if (spotted != null)
                {
                    return (enemy, spotted);
                }
            }

            return null;
        }
    }
}
