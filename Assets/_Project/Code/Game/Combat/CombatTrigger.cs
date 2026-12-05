using System.Collections.Generic;
using System.Linq;

namespace Crpg.Game.Combat
{
    /// <summary>When a fight starts on its own: an enemy can see a party member within its sight range.</summary>
    public static class CombatTrigger
    {
        /// <summary>How far enemies notice the party, in feet (a simple stand-in for Perception and Stealth).</summary>
        public const float DefaultSightRangeFeet = 60f;

        /// <summary>The first enemy that sees a party member, and who it sees; null if nobody is spotted.</summary>
        public static (Combatant enemy, Combatant spotted)? FindSighting(IEnumerable<Combatant> enemies, IEnumerable<Combatant> party, ICombatTerrain terrain, float rangeFeet = DefaultSightRangeFeet)
        {
            var members = party.Where(p => p.CanFight).ToList();
            foreach (var enemy in enemies.Where(e => e.CanFight))
            {
                var spotted = members
                    .Where(p => CombatGeometry.Distance(enemy, p) <= rangeFeet && terrain.HasLineOfSight(enemy.Position, p.Position))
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
