using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Checks;
using Crpg.Rules.Modifiers;

namespace Crpg.Game.Combat
{
    /// <summary>
    /// A-4: saves that know their effect's traits. Feats and elixirs carry <see cref="SaveRuleData"/>: a bonus against
    /// effects with a trait (Antidote against poison), a success that counts as a critical success (Forlorn against
    /// emotion), a degree better (Unwavering Mien against sleep), or shorter mental effects (Unwavering Mien).
    /// </summary>
    public static class SaveTraits
    {
        public const string MentalTrait = "trait.mental";

        public static ModifierType ModifierTypeOf(string type) =>
            type == "item" ? ModifierType.Item : type == "status" ? ModifierType.Status : type == "untyped" ? ModifierType.Untyped : ModifierType.Circumstance;

        /// <summary>The creature's rules: its feats' and the elixirs it has drunk.</summary>
        public static IEnumerable<SaveRuleData> RulesFor(Combatant combatant) =>
            combatant.SaveRules.Concat(combatant.Buffs?.SaveRules ?? Enumerable.Empty<SaveRuleData>());

        private static IEnumerable<SaveRuleData> Matching(Combatant combatant, string save, IReadOnlyCollection<string> traits, string spellId) =>
            RulesFor(combatant).Where(r => r.Traits.Any(traits.Contains) && (r.Save == null || r.Save == save) && (r.Spells.Count == 0 || r.Spells.Contains(spellId)));

        /// <summary>Bonuses to this save against an effect with these traits.</summary>
        public static IEnumerable<Modifier> Modifiers(Combatant combatant, string save, IReadOnlyCollection<string> traits, string spellId = null) =>
            Matching(combatant, save, traits, spellId).Where(r => r.Bonus != 0)
                .Select(r => new Modifier($"against {string.Join("/", r.Traits.Where(traits.Contains).Select(t => t.Replace("trait.", string.Empty)))}", r.Bonus, ModifierTypeOf(r.BonusType)));

        /// <summary>The degree after the rules that improve it: a degree better first, then success becoming critical success.</summary>
        public static DegreeOfSuccess Adjust(Combatant combatant, string save, IReadOnlyCollection<string> traits, DegreeOfSuccess degree, string spellId = null)
        {
            var rules = Matching(combatant, save, traits, spellId).ToList();
            var step = rules.Select(r => r.DegreeStep).DefaultIfEmpty(0).Max();
            var adjusted = (DegreeOfSuccess)Math.Min((int)DegreeOfSuccess.CriticalSuccess, (int)degree + step);
            return adjusted == DegreeOfSuccess.Success && rules.Any(r => r.SuccessIsCritical) ? DegreeOfSuccess.CriticalSuccess : adjusted;
        }

        /// <summary>How many rounds a mental effect lasts on this creature (Unwavering Mien: 1 less, if it would last 2 or more).</summary>
        public static int MentalRounds(Combatant combatant, IReadOnlyCollection<string> traits, int rounds)
        {
            if (rounds < 2 || !traits.Contains(MentalTrait))
            {
                return rounds;
            }

            var less = RulesFor(combatant).Select(r => r.MentalDurationReduction).DefaultIfEmpty(0).Max();
            return Math.Max(1, rounds - less);
        }
    }
}
