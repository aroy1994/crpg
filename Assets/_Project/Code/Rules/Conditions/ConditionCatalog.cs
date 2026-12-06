using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Rules.Conditions
{
    /// <summary>
    /// The condition definitions in play. They're content: loaded from JSON (Data/Conditions) at startup by
    /// Crpg.Data, so the engine has no condition rules written into code. The ID constants are permanent and
    /// let engine code refer to the conditions it has special handling for (dying, unconscious and so on).
    /// </summary>
    public static class ConditionCatalog
    {
        public const string Frightened = "condition.frightened";
        public const string Sickened = "condition.sickened";
        public const string Clumsy = "condition.clumsy";
        public const string Encumbered = "condition.encumbered";
        public const string Enfeebled = "condition.enfeebled";
        public const string Drained = "condition.drained";
        public const string Stupefied = "condition.stupefied";
        public const string OffGuard = "condition.off-guard";
        public const string Prone = "condition.prone";
        public const string Grabbed = "condition.grabbed";
        public const string Immobilized = "condition.immobilized";
        public const string Restrained = "condition.restrained";
        public const string Slowed = "condition.slowed";
        public const string Quickened = "condition.quickened";
        public const string Stunned = "condition.stunned";
        public const string Dying = "condition.dying";
        public const string Wounded = "condition.wounded";
        public const string Unconscious = "condition.unconscious";
        public const string Doomed = "condition.doomed";
        public const string PersistentDamage = "condition.persistent-damage";
        public const string Blinded = "condition.blinded";
        public const string Dazzled = "condition.dazzled";
        public const string Concealed = "condition.concealed";
        public const string Invisible = "condition.invisible";
        public const string Deafened = "condition.deafened";
        public const string Fascinated = "condition.fascinated";

        /// <summary>Worn out: -1 status to AC and saves, no exploration activities while traveling; a full rest clears it.</summary>
        public const string Fatigued = "condition.fatigued";

        /// <summary>Stunned for a length of time rather than by a value: no actions until it ends (Player Core).</summary>
        public const string StunnedTimed = "condition.stunned-timed";

        /// <summary>A-3: must spend every action getting away from the source; can't Delay or Ready.</summary>
        public const string Fleeing = "condition.fleeing";

        /// <summary>A-3: frozen in place; off-guard, and no actions but Recall Knowledge and purely mental ones.</summary>
        public const string Paralyzed = "condition.paralyzed";

        private static Dictionary<string, ConditionDefinition> _definitions = new Dictionary<string, ConditionDefinition>();

        public static IEnumerable<ConditionDefinition> All => _definitions.Values;

        public static bool IsLoaded => _definitions.Count > 0;

        /// <summary>Replaces the catalog with these definitions (normally everything in Data/Conditions).</summary>
        public static void Load(IEnumerable<ConditionDefinition> definitions)
        {
            if (definitions == null)
            {
                throw new ArgumentNullException(nameof(definitions));
            }

            var byId = new Dictionary<string, ConditionDefinition>();
            foreach (var definition in definitions)
            {
                if (byId.ContainsKey(definition.Id))
                {
                    throw new ArgumentException($"Condition \"{definition.Id}\" is defined twice.", nameof(definitions));
                }

                byId.Add(definition.Id, definition);
            }

            _definitions = byId;
        }

        public static ConditionDefinition Get(string id)
        {
            if (_definitions.TryGetValue(id, out var definition))
            {
                return definition;
            }

            throw new ArgumentException(IsLoaded
                ? $"Unknown condition \"{id}\"."
                : $"Unknown condition \"{id}\": no conditions are loaded yet (load Data/Conditions first).", nameof(id));
        }
    }
}
