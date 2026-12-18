using System;
using System.Collections.Generic;

namespace Crpg.Data
{
    /// <summary>
    /// HH-1 (G5): a reaction a feat or class feature gives, set in data. When one of its triggers happens to the right
    /// creature, it can Strike the triggering foe, give resistance against the triggering damage, or add AC against
    /// the triggering attack. Retributive Strike, Glimpse of Redemption and their kin use it.
    /// </summary>
    public sealed class FeatReactionData
    {
        public const string Self = "self";
        public const string Ally = "ally";
        public const string SelfOrAlly = "selfOrAlly";
        public const string Any = "any";

        /// <summary>Trigger kinds by name, as in the engine's ReactionTriggerKind (move, manipulate, rangedAttack, targeted, hitByMelee, physicalDamage, reducedFoeToZero, damagedBy, strikeDamage, allyFalling, damage, criticalFailedSave).</summary>
        public List<string> Triggers { get; set; } = new List<string>();

        /// <summary>Whom the trigger must concern: the reactor ("self"), another ally ("ally"), either, or anyone.</summary>
        public string Target { get; set; } = Any;

        /// <summary>For an ally target: how far from the reactor it may be (0 = any distance).</summary>
        public int RangeFeet { get; set; }

        /// <summary>The triggering creature must be within the reactor's melee reach.</summary>
        public bool ActorInReach { get; set; }

        /// <summary>Make a melee Strike at the triggering creature (no multiple attack penalty), if it's in reach.</summary>
        public bool Strike { get; set; }

        /// <summary>Resistance to all of the triggering damage: flat + perLevel × the reactor's level.</summary>
        public int ResistanceFlat { get; set; }

        public int ResistancePerLevel { get; set; }

        /// <summary>A circumstance bonus to AC against the triggering attack.</summary>
        public int ArmorClassBonus { get; set; }

        public bool OncePerFight { get; set; }

        /// <summary>G2: a counted resource the reaction spends (one use).</summary>
        public string Costs { get; set; }

        public IEnumerable<string> Problems()
        {
            if (Triggers.Count == 0)
            {
                yield return "reaction.triggers needs at least one trigger";
            }

            if (Target != Self && Target != Ally && Target != SelfOrAlly && Target != Any)
            {
                yield return "reaction.target must be self, ally, selfOrAlly or any";
            }

            if (!Strike && ResistanceFlat == 0 && ResistancePerLevel == 0 && ArmorClassBonus == 0)
            {
                yield return "reaction needs an effect (strike, resistance or armorClassBonus)";
            }
        }
    }

    /// <summary>
    /// HH-1 (G2): a counted resource a class feature gives (versatile vials, a pool of uses), refilled each day or each
    /// fight. Actions and reactions spend it through <c>costs</c>.
    /// </summary>
    public sealed class ResourcePoolData
    {
        public const string Day = "day";
        public const string Fight = "fight";

        public string Id { get; set; }

        public string Name { get; set; }

        /// <summary>How many uses: the count from the highest row at or below the character's level.</summary>
        public List<ResourceCountData> Counts { get; set; } = new List<ResourceCountData>();

        /// <summary>An attribute modifier added to the count (for pools that grow with Intelligence and the like), or null.</summary>
        public string AddAttribute { get; set; }

        public string Refill { get; set; } = Day;

        public IEnumerable<string> Problems()
        {
            if (string.IsNullOrEmpty(Id) || !Id.StartsWith("resource.", StringComparison.Ordinal))
            {
                yield return "resource.id must start with \"resource.\"";
            }

            if (Counts.Count == 0)
            {
                yield return "resource.counts needs at least one row";
            }

            if (Refill != Day && Refill != Fight)
            {
                yield return "resource.refill must be day or fight";
            }
        }
    }

    public sealed class ResourceCountData
    {
        public int Level { get; set; } = 1;

        public int Count { get; set; }
    }
}
