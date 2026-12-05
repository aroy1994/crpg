using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;

namespace Crpg.Rules.Conditions
{
    /// <summary>
    /// The conditions the first release needs, defined as data. Task 4-3 can load these from content assets
    /// instead; the IDs here are permanent. Summaries are in our own words.
    /// </summary>
    public static class ConditionCatalog
    {
        public const string Frightened = "condition.frightened";
        public const string Sickened = "condition.sickened";
        public const string Clumsy = "condition.clumsy";
        public const string Enfeebled = "condition.enfeebled";
        public const string Drained = "condition.drained";
        public const string Stupefied = "condition.stupefied";
        public const string OffGuard = "condition.off-guard";
        public const string Prone = "condition.prone";
        public const string Grabbed = "condition.grabbed";
        public const string Restrained = "condition.restrained";
        public const string Slowed = "condition.slowed";
        public const string Quickened = "condition.quickened";
        public const string Stunned = "condition.stunned";
        public const string Dying = "condition.dying";
        public const string Wounded = "condition.wounded";
        public const string Unconscious = "condition.unconscious";
        public const string Doomed = "condition.doomed";
        public const string PersistentDamage = "condition.persistent-damage";

        private static readonly Dictionary<string, ConditionDefinition> Definitions = Build().ToDictionary(d => d.Id);

        public static IEnumerable<ConditionDefinition> All => Definitions.Values;

        public static ConditionDefinition Get(string id)
        {
            if (Definitions.TryGetValue(id, out var definition))
            {
                return definition;
            }

            throw new ArgumentException($"Unknown condition \"{id}\".", nameof(id));
        }

        private static IEnumerable<ConditionDefinition> Build()
        {
            const ModifierType status = ModifierType.Status;
            const ModifierType circumstance = ModifierType.Circumstance;

            // Fear: penalty to everything, fading by 1 each turn.
            yield return new ConditionDefinition(Frightened, "frightened", true,
                new[] { ConditionModifier.PerValue(status, -1) },
                ending: ConditionEnding.DecreasesAtEndOfTurn);

            // Nausea: penalty to everything; doesn't fade on its own.
            yield return new ConditionDefinition(Sickened, "sickened", true,
                new[] { ConditionModifier.PerValue(status, -1) });

            yield return new ConditionDefinition(Clumsy, "clumsy", true,
                new[] { ConditionModifier.PerValue(status, -1, StatTags.DexterityBased) });

            // Includes Strength-based damage rolls, which carry the str-based tag.
            yield return new ConditionDefinition(Enfeebled, "enfeebled", true,
                new[] { ConditionModifier.PerValue(status, -1, StatTags.StrengthBased) });

            yield return new ConditionDefinition(Drained, "drained", true,
                new[] { ConditionModifier.PerValue(status, -1, StatTags.ConstitutionBased) },
                ending: ConditionEnding.DecreasesAfterRest,
                maxHitPointsLostPerLevelPerValue: 1);

            yield return new ConditionDefinition(Stupefied, "stupefied", true,
                new[] { ConditionModifier.PerValue(status, -1, StatTags.IntelligenceBased, StatTags.WisdomBased, StatTags.CharismaBased) });

            yield return new ConditionDefinition(OffGuard, "off-guard", false,
                new[] { ConditionModifier.Fixed(circumstance, -2, StatTags.ArmorClass) });

            yield return new ConditionDefinition(Prone, "prone", false,
                new[] { ConditionModifier.Fixed(circumstance, -2, StatTags.Attack) },
                implies: new[] { OffGuard });

            yield return new ConditionDefinition(Grabbed, "grabbed", false,
                implies: new[] { OffGuard },
                immobilizes: true);

            yield return new ConditionDefinition(Restrained, "restrained", false,
                implies: new[] { OffGuard },
                immobilizes: true);

            yield return new ConditionDefinition(Slowed, "slowed", true,
                actionEffect: ConditionActionEffect.LoseActionsEqualToValue);

            yield return new ConditionDefinition(Quickened, "quickened", false,
                actionEffect: ConditionActionEffect.GainOneAction);

            yield return new ConditionDefinition(Stunned, "stunned", true,
                ending: ConditionEnding.ConsumedByLostActions,
                actionEffect: ConditionActionEffect.Stunned);

            yield return new ConditionDefinition(Dying, "dying", true,
                implies: new[] { Unconscious },
                ending: ConditionEnding.RecoveryCheck);

            yield return new ConditionDefinition(Wounded, "wounded", true);

            yield return new ConditionDefinition(Unconscious, "unconscious", false,
                new[] { ConditionModifier.Fixed(status, -4, StatTags.ArmorClass, StatTags.Perception, StatTags.Reflex) },
                implies: new[] { OffGuard },
                actionEffect: ConditionActionEffect.NoActions);

            // Lowers the dying value at which a creature dies.
            yield return new ConditionDefinition(Doomed, "doomed", true,
                ending: ConditionEnding.DecreasesAfterRest);

            // Value is not used; each instance carries its own damage dice and type.
            yield return new ConditionDefinition(PersistentDamage, "persistent damage", false,
                ending: ConditionEnding.FlatCheckAtEndOfTurn);
        }
    }
}
