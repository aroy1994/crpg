using System;
using System.Linq;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Crpg.Game.Settings;

namespace Crpg.Game.Combat
{
    /// <summary>Who decides whether to spend hero points: the player through a prompt, or a test.</summary>
    public interface IHeroPointChoices
    {
        /// <summary>The character just rolled this check (a failure, or a success when the option is on): spend 1 hero point to reroll it? The statistic is null for flat checks.</summary>
        bool Reroll(Combatant who, StatisticValue statistic, CheckResult result);

        /// <summary>The character's dying value would rise to this: spend every hero point on Heroic Recovery?</summary>
        bool HeroicRecovery(Combatant who, int dyingWouldBe);

        /// <summary>Use a feat's reroll (Halfling Luck) on this failed check? The new result stands.</summary>
        bool FeatReroll(Combatant who, string feat, StatisticValue statistic, CheckResult result) => true;

        /// <summary>Take Assurance's fixed result (shown with its degree) instead of rolling?</summary>
        bool UseAssurance(Combatant who, StatisticValue statistic, CheckResult assured) => true;

        /// <summary>
        /// Z-2: the same question as <see cref="Reroll"/> for a flat check, with a few words for what it was
        /// ("the flat check to target") so the prompt can say so. Asks <see cref="Reroll"/> unless overridden.
        /// </summary>
        bool RerollFlat(Combatant who, string what, CheckResult result) => Reroll(who, null, result);
    }

    /// <summary>
    /// The fight's dice, with hero points (Player Core) added. After a party member fails or critically fails a check
    /// (an attack roll, a save, a skill check), it asks whether to spend 1 hero point to reroll; the second result
    /// stands, whatever it is. A hero point reroll is a fortune effect and only one can apply to a check; no other
    /// fortune effects exist in the engine yet, so nothing else needs to be checked. Flat checks (the recovery check,
    /// targeting a hidden foe) are offered too: the Remaster says "reroll a check" and a flat check is a check. With
    /// <see cref="GameplayOptions.HeroPointRerollOnSuccess"/> on, a plain success is offered as well (never a critical).
    /// Z-2 (R5-11, owner decision D4): a roll that carries a multiple attack penalty (a second or third attack) is never
    /// offered; a hero point is too dear for a swing at long odds. That is this game's choice about when to ask, not a
    /// Pathfinder rule.
    /// </summary>
    public sealed class HeroPointDice : IDiceRoller, ICheckReviewer, IFlatCheckReviewer
    {
        private readonly Encounter _encounter;
        private readonly IHeroPointChoices _choices;

        private HeroPointDice(IDiceRoller inner, Encounter encounter, IHeroPointChoices choices)
        {
            Inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _encounter = encounter;
            _choices = choices;
        }

        public IDiceRoller Inner { get; }

        public int Roll(int sides) => Inner.Roll(sides);

        /// <summary>
        /// Puts hero points into a fight: wraps its dice, and lets each party member with hero points use Heroic
        /// Recovery when their dying value would rise.
        /// </summary>
        public static void Attach(Encounter encounter, IHeroPointChoices choices)
        {
            if (!(encounter.Roller is HeroPointDice))
            {
                encounter.Roller = new HeroPointDice(encounter.Roller, encounter, choices);
            }

            foreach (var member in encounter.Combatants.Where(c => c.HeroPoints != null))
            {
                var combatant = member;
                member.Creature.DyingWouldIncrease = (creature, value) => OfferHeroicRecovery(encounter, combatant, value, choices);
            }
        }

        /// <summary>Takes hero points out of a fight (its creatures outlive it).</summary>
        public static void Detach(Encounter encounter)
        {
            foreach (var member in encounter.Combatants)
            {
                member.Creature.DyingWouldIncrease = null;
            }

            if (encounter.Roller is HeroPointDice dice)
            {
                encounter.Roller = dice.Inner;
            }
        }

        /// <summary>Whether a result is worth offering a reroll for: failures, and successes when the option is on.</summary>
        /// <summary>Asks whether to take Assurance (the player through the prompt, if this fight has one).</summary>
        public static bool AskAssurance(Encounter encounter, Combatant who, StatisticValue statistic, CheckResult assured)
        {
            return !(encounter.Roller is HeroPointDice dice) || !who.IsPlayerControlled || dice._choices.UseAssurance(who, statistic, assured);
        }

        public static bool Offers(DegreeOfSuccess degree)
        {
            return !degree.IsSuccess() || (degree == DegreeOfSuccess.Success && GameplayOptions.HeroPointRerollOnSuccess);
        }

        /// <summary>
        /// Z-2 (R5-11): whether a hero point reroll is offered for this roll: the degree is worth it (<see cref="Offers(DegreeOfSuccess)"/>)
        /// and the roll took no multiple attack penalty. So saving throws, skill checks, flat checks and a turn's
        /// first attack are offered; an attack at −5 or −10 (−4 or −8 agile) never is.
        /// </summary>
        public static bool OffersHeroPoint(CheckResult result)
        {
            return result != null && Offers(result.Degree) && !HasMultipleAttackPenalty(result);
        }

        /// <summary>True when the roll's modifiers include a multiple attack penalty (it was a second or later attack).</summary>
        public static bool HasMultipleAttackPenalty(CheckResult result)
        {
            return result != null && result.Breakdown.Entries.Any(e => e.Modifier.Source == Rules.Actions.MultipleAttackPenalty.Source && e.Modifier.Value < 0);
        }

        public CheckResult Review(StatisticValue statistic, CheckResult result, Func<CheckResult> reroll)
        {
            return statistic.Owner == null ? result : Offer(statistic.Owner, statistic, null, result, reroll);
        }

        public CheckResult ReviewFlat(Creature owner, string what, CheckResult result, Func<CheckResult> reroll)
        {
            return Offer(owner, null, what ?? "a flat check", result, reroll);
        }

        /// <summary>P-2 fix 14: an attack roll is against an AC, every other check against a DC.</summary>
        public static string Against(StatisticValue statistic) => statistic != null && statistic.Tags.Contains(StatTags.Attack) ? "AC" : "DC";

        /// <summary>
        /// Z-2 (R5-11): how a roll's result reads in a prompt or the log. A flat check either passes or fails, so a low
        /// roll reads "failure", never "critical failure". The recovery check is the one flat check whose critical
        /// results do something (dying moves by 2), so it keeps all four.
        /// </summary>
        public static string DescribeOutcome(string flatCheck, DegreeOfSuccess degree)
        {
            return flatCheck != null && flatCheck != Creature.RecoveryCheckName ? CombatLog.DescribeFlatDegree(degree) : CombatLog.DescribeDegree(degree);
        }

        /// <summary>"skill.athletics" → "Athletics", "attack.Longsword" → "the Longsword attack", "fortitude" → "Fortitude".</summary>
        public static string CheckName(string statisticId)
        {
            if (string.IsNullOrEmpty(statisticId))
            {
                return "the check";
            }

            const string attack = "attack.";
            if (statisticId.StartsWith(attack, StringComparison.Ordinal))
            {
                return $"the {statisticId.Substring(attack.Length)} attack";
            }

            const string skill = "skill.";
            var name = statisticId.StartsWith(skill, StringComparison.Ordinal) ? statisticId.Substring(skill.Length) : statisticId;
            return System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name.Replace('-', ' '));
        }

        /// <summary>
        /// The first line of a reroll question: "Kira rolled 4 on the Longsword attack: 11 vs AC 16, failure." An attack
        /// names AC, everything else DC; a flat check (no statistic) is named by <paramref name="flatCheck"/>.
        /// </summary>
        public static string RollLine(string who, StatisticValue statistic, string flatCheck, CheckResult result)
        {
            var isFlat = statistic == null && flatCheck != null;
            var what = isFlat ? flatCheck : CheckName(statistic?.Id);
            return $"{who} rolled {result.NaturalRoll} on {what}: {result.Total} vs {Against(statistic)} {result.Dc}, {DescribeOutcome(isFlat ? flatCheck : null, result.Degree)}.";
        }

        /// <param name="flatCheck">What the flat check was for ("the flat check to target"); null for a check with a statistic.</param>
        private CheckResult Offer(Creature owner, StatisticValue statistic, string flatCheck, CheckResult result, Func<CheckResult> reroll)
        {
            if (!Offers(result.Degree))
            {
                return result;
            }

            var who = _encounter.Combatants.FirstOrDefault(c => c.Creature == owner);
            string Outcome(CheckResult roll) => DescribeOutcome(flatCheck, roll.Degree);

            // Halfling Luck first: it's free once a day, and as a fortune effect it rules out a hero point on the same check.
            if (FeatRolls.CanUseLuck(who, statistic, result) && _choices.FeatReroll(who, "Halfling Luck", statistic, result))
            {
                who.DailyUses.Add(FeatRolls.HalflingLuckFeatId);
                var lucky = reroll();
                _encounter.Log.Add($"{who.Name} uses Halfling Luck to reroll: {Outcome(lucky)}.",
                    $"First roll: d20 ({result.NaturalRoll}) = {result.Total} vs {Against(statistic)} {result.Dc}: {Outcome(result)}",
                    $"Reroll: d20 ({lucky.NaturalRoll}) = {lucky.Total} vs {Against(statistic)} {lucky.Dc}: {Outcome(lucky)}");
                _encounter.Log.Float(who, "Halfling Luck!");
                return lucky;
            }

            // Z-2 (R5-11): never ask about an attack made at a multiple attack penalty.
            var points = who?.HeroPoints;
            if (points == null || !points.CanOffer || !OffersHeroPoint(result))
            {
                return result;
            }

            var spend = statistic == null && flatCheck != null ? _choices.RerollFlat(who, flatCheck, result) : _choices.Reroll(who, statistic, result);
            if (!spend || !points.SpendOne())
            {
                return result;
            }

            var second = reroll();
            _encounter.Log.Add(
                $"{who.Name} spends a hero point to reroll: {Outcome(second)}.",
                $"First roll: d20 ({result.NaturalRoll}) = {result.Total} vs {Against(statistic)} {result.Dc}: {Outcome(result)}",
                $"Reroll: d20 ({second.NaturalRoll}) = {second.Total} vs {Against(statistic)} {second.Dc}: {Outcome(second)}",
                $"Hero points left: {points.Current}");
            _encounter.Log.Float(who, "Hero point!");
            return second;
        }

        private static bool OfferHeroicRecovery(Encounter encounter, Combatant who, int dyingWouldBe, IHeroPointChoices choices)
        {
            var points = who.HeroPoints;
            if (points == null || !points.CanOffer || !choices.HeroicRecovery(who, dyingWouldBe))
            {
                return false;
            }

            var spent = points.SpendAll();
            encounter.Log.Add($"{who.Name} spends {spent} hero point{(spent == 1 ? string.Empty : "s")} on Heroic Recovery: no longer dying, stable at 0 HP.");
            encounter.Log.Float(who, "Heroic Recovery!");
            return true;
        }
    }
}
