using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>
    /// B-9: what the combat HUD's tooltips say about an action: its traits and a short description, from the action's
    /// data (action.*), the feat that grants it (feat.*), or the spell it casts.
    /// </summary>
    public static class ActionInfo
    {
        /// <summary>The content item describing the action, or null.</summary>
        public static ContentItem Source(ContentRegistry registry, ICombatAction action)
        {
            if (registry == null || action == null)
            {
                return null;
            }

            if (action is Spells.CastSpellAction spell)
            {
                return spell.Spell;
            }

            // "action.strike:item.longsword" is described by action.strike.
            var id = action.Id.Split(':')[0];
            if (registry.TryGet<ContentItem>(id, out var data))
            {
                return data;
            }

            var feat = "feat." + id.Substring(id.IndexOf('.') + 1);
            return registry.TryGet<ContentItem>(feat, out var granted) ? granted : null;
        }

        /// <summary>Trait names, lower case as Player Core prints them ("attack", "move").</summary>
        public static IReadOnlyList<string> Traits(ContentRegistry registry, ICombatAction action)
        {
            var source = Source(registry, action);
            if (source == null)
            {
                return new string[0];
            }

            return source.Traits.Select(t => registry.TryGet<ContentItem>(t, out var trait) ? trait.Name : t.Replace("trait.", string.Empty)).ToList();
        }

        public static string Description(ContentRegistry registry, ICombatAction action) => Source(registry, action)?.Description;
    }
}
