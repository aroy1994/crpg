using System.Linq;

namespace Crpg.Game.Combat
{
    /// <summary>
    /// Z-2 (R5-15): the action bar's "MAP next" readout. It shows the multiple attack penalty the next attack would
    /// really take with the weapon in hand: "0" before the first attack, then "−5" and "−10", or "−4 agile" and
    /// "−8 agile" when that weapon is agile. It used to print both numbers whatever was held.
    /// </summary>
    public static class AttackPenaltyText
    {
        /// <summary>A real minus sign, as the rest of the HUD's numbers use.</summary>
        private const string Minus = "−";

        /// <summary>The weapon the readout is about: the first one in hand, or the first carried when nothing is known to be held.</summary>
        public static CombatWeapon WeaponInHand(Combatant actor)
        {
            return actor.HeldWeapons.FirstOrDefault() ?? actor.Weapons.FirstOrDefault();
        }

        public static string Next(Combatant actor)
        {
            var weapon = WeaponInHand(actor);
            var agile = weapon != null && weapon.IsAgile;
            var penalty = actor.Creature.Turn.NextAttackPenalty(agile);
            if (penalty == null || penalty.Value == 0)
            {
                return "0";
            }

            return $"{Minus}{System.Math.Abs(penalty.Value)}{(agile ? " agile" : string.Empty)}";
        }
    }
}
