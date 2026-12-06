using System.Collections.Generic;
using System.Linq;

namespace Crpg.Rules.Afflictions
{
    /// <summary>Every affliction the loaded content defines, by ID (filled when content loads, like the condition catalog).</summary>
    public static class AfflictionCatalog
    {
        private static Dictionary<string, AfflictionDefinition> _definitions = new Dictionary<string, AfflictionDefinition>();

        public static IEnumerable<AfflictionDefinition> All => _definitions.Values;

        public static void Load(IEnumerable<AfflictionDefinition> definitions)
        {
            _definitions = definitions.ToDictionary(d => d.Id);
        }

        /// <summary>The affliction with this ID, or null (an unknown ID, or none given).</summary>
        public static AfflictionDefinition Find(string id)
        {
            return id != null && _definitions.TryGetValue(id, out var definition) ? definition : null;
        }
    }
}
