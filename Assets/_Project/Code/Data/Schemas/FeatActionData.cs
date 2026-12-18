using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// HH-1 (G1): an action a feat or class feature adds to the action bar, whose rules are all data: it puts bonuses,
    /// conditions, temporary HP or extra Strike damage on its user (or an ally or foe) for a while. Covers stances,
    /// rage-like states and one-turn boosts (Rage, Hunt Prey, a monk stance) without new C# per feat.
    /// </summary>
    public sealed class FeatActionData
    {
        public const string Self = "self";
        public const string Ally = "ally";
        public const string Foe = "foe";

        public const string UntilEndOfTurn = "endOfTurn";
        public const string UntilStartOfNextTurn = "startOfNextTurn";
        public const string ForRounds = "rounds";
        public const string ForMinute = "minute";
        public const string ForFight = "fight";

        public static readonly IReadOnlyCollection<string> Targets = new[] { Self, Ally, Foe };

        public static readonly IReadOnlyCollection<string> Durations = new[] { UntilEndOfTurn, UntilStartOfNextTurn, ForRounds, ForMinute, ForFight };

        /// <summary>Who it's aimed at: self, ally or foe.</summary>
        public string Target { get; set; } = Self;

        /// <summary>Range to an ally or foe in feet (0: any distance it can see).</summary>
        public int RangeFeet { get; set; }

        /// <summary>A stance: taking it ends any other stance the user is in.</summary>
        public bool Stance { get; set; }

        /// <summary>How long its effects last (endOfTurn, startOfNextTurn, rounds, minute, fight).</summary>
        public string Duration { get; set; } = UntilEndOfTurn;

        /// <summary>For "rounds": how many of the user's turns.</summary>
        public int Rounds { get; set; }

        /// <summary>Usable once a turn.</summary>
        public bool OncePerTurn { get; set; }

        /// <summary>Usable once a fight.</summary>
        public bool OncePerFight { get; set; }

        /// <summary>Usable only while one of these states (feat or feature IDs) is on the user: "while raging".</summary>
        public List<string> RequiresState { get; set; } = new List<string>();

        /// <summary>Not usable while the user has one of these conditions (Rage can't start while fatigued).</summary>
        public List<string> BlockedByConditions { get; set; } = new List<string>();

        /// <summary>Not usable again until this many of the user's turns have passed since its state ended (0: no wait).</summary>
        public int CooldownRounds { get; set; }

        /// <summary>Bonuses and penalties to the target's statistics while it lasts (as a spell's).</summary>
        public List<SpellBonusData> Bonuses { get; set; } = new List<SpellBonusData>();

        /// <summary>Conditions held on the target while it lasts.</summary>
        public List<FeatActionConditionData> Conditions { get; set; } = new List<FeatActionConditionData>();

        /// <summary>Temporary HP: Fixed + level × PerLevel + the user's attribute modifier.</summary>
        public FeatActionTempHpData TempHp { get; set; }

        /// <summary>Extra damage on the target's Strikes while it lasts.</summary>
        public FeatActionDamageData StrikeDamage { get; set; }

        /// <summary>The log line ("{0}" is the user, "{1}" the target); null for "X uses Y."</summary>
        public string Log { get; set; }

        /// <summary>HH-1 (G2): a counted resource each use spends (one), or null.</summary>
        public string Costs { get; set; }

        public IEnumerable<string> Problems()
        {
            if (!Targets.Contains(Target))
            {
                yield return $"action.target \"{Target}\" must be one of {string.Join(", ", Targets)}";
            }

            if (!Durations.Contains(Duration))
            {
                yield return $"action.duration \"{Duration}\" must be one of {string.Join(", ", Durations)}";
            }

            if (Duration == ForRounds && Rounds < 1)
            {
                yield return "action.rounds must be 1 or more for a duration in rounds";
            }

            if (Stance && Target != Self)
            {
                yield return "a stance is always on its user (target self)";
            }

            foreach (var condition in Conditions.Where(c => string.IsNullOrWhiteSpace(c.Id) || !c.Id.StartsWith("condition.", System.StringComparison.Ordinal)))
            {
                yield return $"action.conditions: \"{condition.Id}\" must be a condition ID";
            }

            if (StrikeDamage != null && (StrikeDamage.Value == 0 && string.IsNullOrWhiteSpace(StrikeDamage.Dice)))
            {
                yield return "action.strikeDamage needs a value or dice";
            }

            if (Bonuses.Count == 0 && Conditions.Count == 0 && TempHp == null && StrikeDamage == null && !Stance)
            {
                yield return "action does nothing: give it bonuses, conditions, temporary HP, Strike damage, or make it a stance";
            }
        }

        public IEnumerable<ContentReference> References()
        {
            return BlockedByConditions.Select(c => new ContentReference("actionRules.blockedByConditions", c, typeof(ConditionData)))
                .Concat(Conditions.Select(c => new ContentReference("actionRules.conditions", c.Id, typeof(ConditionData))));
        }
    }

    public sealed class FeatActionConditionData
    {
        public string Id { get; set; }

        public int Value { get; set; } = 1;
    }

    public sealed class FeatActionTempHpData
    {
        public int Fixed { get; set; }

        public int PerLevel { get; set; }

        /// <summary>An attribute whose modifier is added ("constitution"), or null.</summary>
        public string Attribute { get; set; }
    }

    public sealed class FeatActionDamageData
    {
        /// <summary>A flat amount (Rage's +2).</summary>
        public int Value { get; set; }

        /// <summary>Dice instead, such as "1d6".</summary>
        public string Dice { get; set; }

        /// <summary>The damage type; null for the weapon's own.</summary>
        public string DamageType { get; set; }

        /// <summary>Melee Strikes only.</summary>
        public bool MeleeOnly { get; set; }

        /// <summary>"status", "circumstance" or "untyped": flat amounts of one type don't stack.</summary>
        public string Type { get; set; } = "status";
    }
}
