using Crpg.Game.Combat;
using Crpg.Rules.Checks;
using Crpg.Rules.Statistics;

namespace Crpg.Unity.Combat
{
    /// <summary>A hero point question the combat HUD shows while the engine step waits for the answer.</summary>
    public sealed class HeroPointPrompt
    {
        public HeroPointPrompt(Combatant who, bool heroicRecovery, string text, string yes, string no)
        {
            Who = who;
            IsHeroicRecovery = heroicRecovery;
            Text = text;
            Yes = yes;
            No = no;
        }

        public Combatant Who { get; }

        public bool IsHeroicRecovery { get; }

        public string Text { get; }

        public string Yes { get; }

        public string No { get; }

        public static HeroPointPrompt ForReroll(Combatant who, StatisticValue statistic, CheckResult result) =>
            ForReroll(who, statistic, statistic == null ? "a flat check" : null, result);

        /// <summary>Z-2 (R5-11): a flat check's question names the check and reads "failure", never "critical failure".</summary>
        public static HeroPointPrompt ForFlatReroll(Combatant who, string what, CheckResult result) => ForReroll(who, null, what ?? "a flat check", result);

        private static HeroPointPrompt ForReroll(Combatant who, StatisticValue statistic, string flatCheck, CheckResult result)
        {
            // Z-2 (R5-11): the line says AC for an attack and DC for everything else (HeroPointDice.RollLine).
            var text = HeroPointDice.RollLine(who.Name, statistic, flatCheck, result) + "\n"
                + $"Spend 1 of {who.HeroPoints.Current} hero point{Plural(who.HeroPoints.Current)} to reroll? The second roll stands.";
            return new HeroPointPrompt(who, false, text, "Reroll (1 Hero Point)", "Keep");
        }

        public static HeroPointPrompt ForFeatReroll(Combatant who, string feat, StatisticValue statistic, CheckResult result)
        {
            var text = HeroPointDice.RollLine(who.Name, statistic, statistic == null ? "a flat check" : null, result) + "\n"
                + $"Use {feat} (once a day) to reroll? The second roll stands.";
            return new HeroPointPrompt(who, false, text, $"Reroll ({feat})", "Keep");
        }

        public static HeroPointPrompt ForAssurance(Combatant who, StatisticValue statistic, CheckResult assured)
        {
            var text = $"{who.Name} can take Assurance on {Describe(statistic?.Id)}: a sure {assured.Total} vs DC {assured.Dc}, {CombatLog.DescribeDegree(assured.Degree)}.\n"
                + "Take it, or roll instead?";
            return new HeroPointPrompt(who, false, text, $"Assurance ({assured.Total})", "Roll");
        }

        /// <summary>4c-2: the Mark offers Cold Surge on a hit (once a fight).</summary>
        public static HeroPointPrompt ForColdSurge(Combatant who, Combatant target, bool forbidden)
        {
            var text = $"The cold in {who.Name}'s hand stirs as the blow lands on {target.Name}.\n"
                + $"Let it surge? +{ColdSurge.Dice} void damage, and the Mark grows."
                + (forbidden ? " [Anathema] Your saint forbids the Mark's bargains." : string.Empty);
            return new HeroPointPrompt(who, false, text, "Let it surge (the Mark)", "Hold it back");
        }

        public static HeroPointPrompt ForHeroicRecovery(Combatant who, int dyingWouldBe)
        {
            var n = who.HeroPoints.Current;
            var text = $"{who.Name} is about to be dying {dyingWouldBe}.\n"
                + $"Spend {(n == 1 ? "your only hero point" : $"all {n} hero points")} on Heroic Recovery? {who.Name} stops dying and is stable at 0 HP (still unconscious).";
            return new HeroPointPrompt(who, true, text, "Heroic Recovery", "No");
        }

        /// <summary>"skill.athletics" → "Athletics", "attack.Longsword" → "the Longsword attack", "fortitude" → "Fortitude".</summary>
        private static string Describe(string id) => HeroPointDice.CheckName(id);

        private static string Plural(int n) => n == 1 ? string.Empty : "s";
    }

    /// <summary>Asks the player through the HUD, pausing the engine step until they answer.</summary>
    public sealed class PromptedHeroPointChoices : IHeroPointChoices
    {
        private readonly EngineStepper _stepper;

        public PromptedHeroPointChoices(EngineStepper stepper)
        {
            _stepper = stepper;
        }

        public bool Reroll(Combatant who, StatisticValue statistic, CheckResult result) => _stepper.Ask(HeroPointPrompt.ForReroll(who, statistic, result));

        public bool HeroicRecovery(Combatant who, int dyingWouldBe) => _stepper.Ask(HeroPointPrompt.ForHeroicRecovery(who, dyingWouldBe));

        public bool FeatReroll(Combatant who, string feat, StatisticValue statistic, CheckResult result) => _stepper.Ask(HeroPointPrompt.ForFeatReroll(who, feat, statistic, result));

        public bool UseAssurance(Combatant who, StatisticValue statistic, CheckResult assured) => _stepper.Ask(HeroPointPrompt.ForAssurance(who, statistic, assured));

        public bool RerollFlat(Combatant who, string what, CheckResult result) => _stepper.Ask(HeroPointPrompt.ForFlatReroll(who, what, result));
    }
}
