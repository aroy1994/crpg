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
    }

    /// <summary>
    /// The fight's dice, with hero points (Player Core) added. After a party member fails or critically fails a check
    /// (an attack roll, a save, a skill check), it asks whether to spend 1 hero point to reroll; the second result
    /// stands, whatever it is. A hero point reroll is a fortune effect and only one can apply to a check; no other
    /// fortune effects exist in the engine yet, so nothing else needs to be checked. Flat checks (the recovery check,
    /// targeting a hidden foe) are offered too: the Remaster says "reroll a check" and a flat check is a check. With
    /// <see cref="GameplayOptions.HeroPointRerollOnSuccess"/> on, a plain success is offered as well (never a critical).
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

        public CheckResult Review(StatisticValue statistic, CheckResult result, Func<CheckResult> reroll)
        {
            return statistic.Owner == null ? result : Offer(statistic.Owner, statistic, result, reroll);
        }

        public CheckResult ReviewFlat(Creature owner, string what, CheckResult result, Func<CheckResult> reroll)
        {
            return Offer(owner, null, result, reroll);
        }

        /// <summary>P-2 fix 14: an attack roll is against an AC, every other check against a DC.</summary>
        private static string Against(StatisticValue statistic) => statistic != null && statistic.Tags.Contains(StatTags.Attack) ? "AC" : "DC";

        private CheckResult Offer(Creature owner, StatisticValue statistic, CheckResult result, Func<CheckResult> reroll)
        {
            if (!Offers(result.Degree))
            {
                return result;
            }

            var who = _encounter.Combatants.FirstOrDefault(c => c.Creature == owner);

            // Halfling Luck first: it's free once a day, and as a fortune effect it rules out a hero point on the same check.
            if (FeatRolls.CanUseLuck(who, statistic, result) && _choices.FeatReroll(who, "Halfling Luck", statistic, result))
            {
                who.DailyUses.Add(FeatRolls.HalflingLuckFeatId);
                var lucky = reroll();
                _encounter.Log.Add($"{who.Name} uses Halfling Luck to reroll: {CombatLog.DescribeDegree(lucky.Degree)}.",
                    $"First roll: d20 ({result.NaturalRoll}) = {result.Total} vs {Against(statistic)} {result.Dc}: {CombatLog.DescribeDegree(result.Degree)}",
                    $"Reroll: d20 ({lucky.NaturalRoll}) = {lucky.Total} vs {Against(statistic)} {lucky.Dc}: {CombatLog.DescribeDegree(lucky.Degree)}");
                _encounter.Log.Float(who, "Halfling Luck!");
                return lucky;
            }

            var points = who?.HeroPoints;
            if (points == null || !points.CanOffer || !_choices.Reroll(who, statistic, result) || !points.SpendOne())
            {
                return result;
            }

            var second = reroll();
            _encounter.Log.Add(
                $"{who.Name} spends a hero point to reroll: {CombatLog.DescribeDegree(second.Degree)}.",
                $"First roll: d20 ({result.NaturalRoll}) = {result.Total} vs {Against(statistic)} {result.Dc}: {CombatLog.DescribeDegree(result.Degree)}",
                $"Reroll: d20 ({second.NaturalRoll}) = {second.Total} vs {Against(statistic)} {second.Dc}: {CombatLog.DescribeDegree(second.Degree)}",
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
