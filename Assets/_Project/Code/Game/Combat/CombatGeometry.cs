using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Movement;
using Crpg.Rules.Creatures;

namespace Crpg.Game.Combat
{
    public enum CoverLevel
    {
        None,
        Lesser,
        Standard,
        Greater,
    }

    /// <summary>
    /// The grid rules for reach, flanking, cover and range, translated to free movement. Every creature in M2 takes
    /// up a 5-foot space, so its center is 2.5 ft from its edge.
    /// </summary>
    public static class CombatGeometry
    {
        public const float SpaceFeet = 5f;
        public const float HalfSpace = SpaceFeet / 2f;

        /// <summary>Slack for positions that are a hair off after walking the NavMesh.</summary>
        public const float ToleranceFeet = 0.5f;

        /// <summary>Flanking needs the two flankers on opposite sides: the angle between them at the target must be over 135°.</summary>
        public const float FlankingMinAngleDegrees = 135f;

        public const int RangePenaltyPerIncrement = -2;
        public const int MaxRangeIncrements = 6;

        public static float Distance(Combatant a, Combatant b) => GroundPoint.Distance(a.Position, b.Position);

        /// <summary>
        /// A target is within reach when its center is no farther than the reach plus half a space. On a grid that's
        /// exactly the adjacent squares (straight 5 ft, diagonal ~7.1 ft) for 5-ft reach, and not a square farther.
        /// </summary>
        public static bool InReach(Combatant attacker, Combatant target, CombatWeapon weapon, float extraReachFeet = 0f)
        {
            return weapon != null && !weapon.IsRanged && InReach(attacker, target, weapon.ReachFeet + extraReachFeet);
        }

        /// <summary>
        /// Within this reach in feet (a free hand reaches 5 feet). Bigger creatures fill more space, so reach is measured
        /// from the edge of each one's space: every 5 feet of space beyond the usual 5 adds half that to the allowance.
        /// </summary>
        public static bool InReach(Combatant attacker, Combatant target, float reachFeet)
        {
            return Distance(attacker, target) <= reachFeet + HalfSpace + ExtraRadius(attacker) + ExtraRadius(target) + ToleranceFeet;
        }

        /// <summary>Half the creature's space, the distance from its center to its edge.</summary>
        public static float Radius(Combatant who) => CreatureSizes.SpaceFeet(who.Creature.Size) / 2f;

        /// <summary>How much farther than a Medium creature's the edge of this one's space is from its center.</summary>
        public static float ExtraRadius(Combatant who) => Radius(who) - HalfSpace;

        /// <summary>True if two creatures standing at these points would overlap.</summary>
        public static bool Overlaps(Combatant a, GroundPoint aAt, Combatant b, GroundPoint bAt)
        {
            return GroundPoint.Distance(aAt, bAt) < Radius(a) + Radius(b) - ToleranceFeet;
        }

        /// <summary>
        /// Flanking: attacker and ally are both able to act, both have a melee weapon with the target in reach, and
        /// are on opposite sides of it. On a grid "opposite" means the line between them crosses opposite sides or
        /// corners of the target's space; with free movement that's an angle over 135° at the target (north and south
        /// count, north and south-east, at exactly 135°, don't).
        /// </summary>
        public static bool IsFlanking(Combatant attacker, Combatant ally, Combatant target)
        {
            if (attacker == null || ally == null || target == null || attacker == ally || ally == target || !attacker.IsOnTeamOf(ally) || !attacker.IsFoeOf(target))
            {
                return false;
            }

            if (!attacker.CanFight || !ally.CanFight || !InReach(attacker, target, attacker.MeleeWeapon) || !InReach(ally, target, ally.MeleeWeapon))
            {
                return false;
            }

            return AngleAt(target.Position, attacker.Position, ally.Position) > FlankingMinAngleDegrees;
        }

        /// <summary>True if any ally of the attacker flanks the target with it.</summary>
        public static bool IsFlanked(Combatant target, Combatant attacker, IEnumerable<Combatant> everyone)
        {
            return everyone.Any(ally => IsFlanking(attacker, ally, target));
        }

        /// <summary>
        /// Cover from a line between centers: terrain or objects across it give standard cover; otherwise another
        /// creature in the way gives lesser cover. Taking Cover upgrades standard to greater, and gives standard
        /// cover when the target would have less.
        /// </summary>
        public static CoverLevel CoverAgainst(Combatant attacker, Combatant target, IEnumerable<Combatant> everyone, ICombatTerrain terrain)
        {
            var cover = CoverLevel.None;
            if (terrain.ObstructsLine(attacker.Position, target.Position))
            {
                cover = CoverLevel.Standard;
            }
            else if (everyone.Any(c => c != attacker && c != target && !c.IsRemoved && IsBetween(c.Position, attacker.Position, target.Position)))
            {
                cover = CoverLevel.Lesser;
            }

            if (target.TakingCover)
            {
                cover = cover == CoverLevel.Standard ? CoverLevel.Greater : CoverLevel.Standard;
            }

            return cover;
        }

        /// <summary>Circumstance bonus to AC: lesser +1, standard +2, greater +4.</summary>
        public static int CoverBonus(CoverLevel cover)
        {
            switch (cover)
            {
                case CoverLevel.Lesser: return 1;
                case CoverLevel.Standard: return 2;
                case CoverLevel.Greater: return 4;
                default: return 0;
            }
        }

        /// <summary>Which range increment the distance falls in (1 = no penalty); 0 if the weapon isn't ranged.</summary>
        public static int RangeIncrement(float distanceFeet, CombatWeapon weapon)
        {
            if (weapon?.RangeIncrementFeet == null)
            {
                return 0;
            }

            var feet = Math.Max(0f, distanceFeet - ToleranceFeet);
            return Math.Max(1, (int)Math.Ceiling(feet / weapon.RangeIncrementFeet.Value));
        }

        /// <summary>−2 for each increment past the first; null past the sixth increment, where the shot can't be made.</summary>
        public static int? RangePenalty(float distanceFeet, CombatWeapon weapon)
        {
            var increment = RangeIncrement(distanceFeet, weapon);
            if (increment > MaxRangeIncrements)
            {
                return null;
            }

            return increment <= 1 ? 0 : RangePenaltyPerIncrement * (increment - 1);
        }

        /// <summary>The angle in degrees at <paramref name="center"/> between the directions to a and b.</summary>
        public static float AngleAt(GroundPoint center, GroundPoint a, GroundPoint b)
        {
            var ax = a.X - center.X;
            var az = a.Z - center.Z;
            var bx = b.X - center.X;
            var bz = b.Z - center.Z;
            var lengths = Math.Sqrt((ax * ax) + (az * az)) * Math.Sqrt((bx * bx) + (bz * bz));
            if (lengths < 1e-6)
            {
                return 0f;
            }

            var cos = Math.Max(-1.0, Math.Min(1.0, ((ax * bx) + (az * bz)) / lengths));
            return (float)(Math.Acos(cos) * 180.0 / Math.PI);
        }

        /// <summary>The spot on the far side of the target from an ally: where to stand to flank with it.</summary>
        public static GroundPoint FlankingSpot(Combatant target, Combatant ally)
        {
            return Away(target.Position, ally.Position, SpaceFeet);
        }

        /// <summary>A point <paramref name="feet"/> from <paramref name="origin"/>, in the direction away from <paramref name="from"/>.</summary>
        public static GroundPoint Away(GroundPoint origin, GroundPoint from, float feet)
        {
            var dx = origin.X - from.X;
            var dz = origin.Z - from.Z;
            var length = (float)Math.Sqrt((dx * dx) + (dz * dz));
            if (length < 1e-4f)
            {
                return new GroundPoint(origin.X, origin.Z - feet);
            }

            return new GroundPoint(origin.X + (dx / length * feet), origin.Z + (dz / length * feet));
        }

        /// <summary>True if a creature at <paramref name="point"/> stands in the way of the line from a to b.</summary>
        private static bool IsBetween(GroundPoint point, GroundPoint a, GroundPoint b)
        {
            var abx = b.X - a.X;
            var abz = b.Z - a.Z;
            var lengthSquared = (abx * abx) + (abz * abz);
            if (lengthSquared < 1e-6f)
            {
                return false;
            }

            // A creature only stands "between" if it is about a full space from both ends of the line: on a grid it
            // must occupy a square between them, and nothing fits between adjacent (even diagonal) creatures.
            var length = (float)Math.Sqrt(lengthSquared);
            var t = (((point.X - a.X) * abx) + ((point.Z - a.Z) * abz)) / lengthSquared;
            if (t * length < SpaceFeet - ToleranceFeet || (1f - t) * length < SpaceFeet - ToleranceFeet)
            {
                return false;
            }

            var closest = new GroundPoint(a.X + (abx * t), a.Z + (abz * t));
            return GroundPoint.Distance(point, closest) < HalfSpace;
        }
    }
}
