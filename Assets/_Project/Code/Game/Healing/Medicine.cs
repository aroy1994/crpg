using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Healing
{
    /// <summary>One row of the Treat Wounds table: the rank needed, its DC and the extra Hit Points it adds.</summary>
    public sealed class TreatWoundsTier
    {
        public TreatWoundsTier(ProficiencyRank rank, int dc, int bonus)
        {
            Rank = rank;
            Dc = dc;
            Bonus = bonus;
        }

        public ProficiencyRank Rank { get; }

        public int Dc { get; }

        public int Bonus { get; }

        public override string ToString() => Bonus > 0 ? $"DC {Dc} (+{Bonus} HP)" : $"DC {Dc}";
    }

    /// <summary>The roll and what it does to the patient.</summary>
    public sealed class MedicineResult
    {
        public MedicineResult(CheckResult check, int healing, int damage)
        {
            Check = check;
            Healing = healing;
            Damage = damage;
        }

        public CheckResult Check { get; }

        /// <summary>HP rolled to restore (before the patient's maximum caps it).</summary>
        public int Healing { get; }

        /// <summary>Damage from a critical failure.</summary>
        public int Damage { get; }
    }

    /// <summary>
    /// Treat Wounds and Battle Medicine (Player Core). Medicine against DC 15 (or, at higher ranks, 20/30/40 for +10/+30/
    /// +50 HP): success 2d8, critical success 4d8, critical failure 1d8 damage. Treating for a full hour doubles the
    /// healing. Treat Wounds also ends the wounded condition; Battle Medicine doesn't.
    /// </summary>
    public static class Medicine
    {
        public const string MedicineSkill = "skill.medicine";
        public const string NatureSkill = "skill.nature";
        public const string HealersToolkitId = "item.healers-toolkit";
        public const string ExpandedHealersToolkitId = "item.healers-toolkit-expanded";
        public const string BattleMedicineFeatId = "feat.battle-medicine";
        public const string ContinualRecoveryFeatId = "feat.continual-recovery";
        public const string WardMedicFeatId = "feat.ward-medic";
        public const string NaturalMedicineFeatId = "feat.natural-medicine";

        public const int TreatWoundsMinutes = 10;
        public const int FullHourMinutes = 60;
        public const int ImmunityMinutes = 60;
        public const int ContinualRecoveryImmunityMinutes = 10;
        public const int BattleMedicineImmunityMinutes = 24 * 60;

        public static readonly IReadOnlyList<TreatWoundsTier> Tiers = new[]
        {
            new TreatWoundsTier(ProficiencyRank.Trained, 15, 0),
            new TreatWoundsTier(ProficiencyRank.Expert, 20, 10),
            new TreatWoundsTier(ProficiencyRank.Master, 30, 30),
            new TreatWoundsTier(ProficiencyRank.Legendary, 40, 50),
        };

        private static readonly DiceExpression SuccessDice = new DiceExpression(2, 8);
        private static readonly DiceExpression CriticalDice = new DiceExpression(4, 8);
        private static readonly DiceExpression CriticalFailureDamage = new DiceExpression(1, 8);

        public static bool HasToolkit(IEnumerable<string> itemIds) => itemIds.Any(id => id == HealersToolkitId || id == ExpandedHealersToolkitId);

        /// <summary>The skill this healer treats wounds with: Medicine, or Nature with Natural Medicine if that's better.</summary>
        public static string SkillFor(Character healer, ICollection<string> feats)
        {
            if (!feats.Contains(NaturalMedicineFeatId))
            {
                return MedicineSkill;
            }

            return healer.GetStatistic(NatureSkill).Modifier > healer.GetStatistic(MedicineSkill).Modifier ? NatureSkill : MedicineSkill;
        }

        /// <summary>The tiers this healer may choose (trained or better in the skill).</summary>
        public static IReadOnlyList<TreatWoundsTier> TiersFor(Character healer, string skill)
        {
            var rank = healer.Proficiencies[skill];
            return Tiers.Where(t => rank >= t.Rank).ToList();
        }

        /// <summary>The tier with the best average result for this healer (a higher DC heals more but fails more).</summary>
        public static TreatWoundsTier BestTier(Character healer, string skill)
        {
            var stat = healer.GetStatistic(skill);
            return TiersFor(healer, skill).OrderByDescending(t => ExpectedHealing(stat, t)).FirstOrDefault();
        }

        public static double ExpectedHealing(StatisticValue stat, TreatWoundsTier tier)
        {
            var total = 0.0;
            for (var die = 1; die <= Check.DieSides; die++)
            {
                switch (Check.Resolve(die, stat.Breakdown.Applied, tier.Dc).Degree)
                {
                    case DegreeOfSuccess.CriticalSuccess:
                        total += 18 + tier.Bonus;
                        break;
                    case DegreeOfSuccess.Success:
                        total += 9 + tier.Bonus;
                        break;
                    case DegreeOfSuccess.CriticalFailure:
                        total -= 4.5;
                        break;
                }
            }

            return total / Check.DieSides;
        }

        /// <summary>Rolls the check and the healing (or the damage on a critical failure).</summary>
        public static MedicineResult Roll(IDiceRoller roller, Character healer, string skill, TreatWoundsTier tier, bool fullHour = false)
        {
            var check = healer.GetStatistic(skill).Roll(roller, tier.Dc);
            switch (check.Degree)
            {
                case DegreeOfSuccess.CriticalSuccess:
                case DegreeOfSuccess.Success:
                    var dice = check.Degree == DegreeOfSuccess.CriticalSuccess ? CriticalDice : SuccessDice;
                    var healing = dice.Roll(roller).Total + tier.Bonus;
                    return new MedicineResult(check, fullHour ? healing * 2 : healing, 0);
                case DegreeOfSuccess.CriticalFailure:
                    return new MedicineResult(check, 0, CriticalFailureDamage.Roll(roller).Total);
                default:
                    return new MedicineResult(check, 0, 0);
            }
        }

        /// <summary>Applies a result. Returns HP restored (positive) or lost (negative).</summary>
        public static int Apply(MedicineResult result, Creature patient, bool endsWounded)
        {
            if (result.Damage > 0)
            {
                return -patient.TakeDamage(result.Damage).Amount;
            }

            if (!result.Check.Degree.IsSuccess())
            {
                return 0;
            }

            var restored = patient.Heal(result.Healing);
            if (endsWounded)
            {
                patient.Conditions.Remove(ConditionCatalog.Wounded);
            }

            return restored;
        }

        /// <summary>How many patients one Treat Wounds can cover: 1, or with Ward Medic 2/4/8 at expert/master/legendary.</summary>
        public static int MaxPatients(Character healer, string skill, ICollection<string> feats)
        {
            if (!feats.Contains(WardMedicFeatId))
            {
                return 1;
            }

            switch (healer.Proficiencies[skill])
            {
                case ProficiencyRank.Legendary:
                    return 8;
                case ProficiencyRank.Master:
                    return 4;
                case ProficiencyRank.Expert:
                    return 2;
                default:
                    return 1;
            }
        }

        /// <summary>Minutes a patient is immune to more Treat Wounds afterwards (counting from the start of the treatment).</summary>
        public static int ImmunityFor(ICollection<string> healerFeats) => healerFeats.Contains(ContinualRecoveryFeatId) ? ContinualRecoveryImmunityMinutes : ImmunityMinutes;
    }
}
