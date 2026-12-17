using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// DD-1: what the player sees for each language. The data IDs ("common", "dwarven"...) never change; only the name
    /// shown does (W20: Westerish, Holdspeech, Elvish, Homespeech, Sanctic).
    /// </summary>
    public sealed class LanguageSettingsData
    {
        public List<LanguageNameData> Languages { get; set; } = new List<LanguageNameData>();

        public IEnumerable<string> Check()
        {
            foreach (var language in Languages)
            {
                if (language == null || string.IsNullOrWhiteSpace(language.Id) || string.IsNullOrWhiteSpace(language.Name))
                {
                    yield return "every language needs an id and a name";
                }
            }

            foreach (var twice in Languages.Where(l => l?.Id != null).GroupBy(l => l.Id).Where(g => g.Count() > 1))
            {
                yield return $"language {twice.Key} is listed twice";
            }
        }
    }

    public sealed class LanguageNameData
    {
        /// <summary>The data ID used in ancestry and creature files ("common").</summary>
        public string Id { get; set; }

        /// <summary>The in-world name the player sees ("Westerish").</summary>
        public string Name { get; set; }

        /// <summary>A short line for the tooltip ("the common tongue").</summary>
        public string Note { get; set; }
    }

    /// <summary>
    /// Batch 12 ("A lived-in world"): every number for looting bodies, pickups and containers, theft, weather and
    /// townsfolk life, in one settings file (settings.world-life) so the owner can tune them without code.
    /// </summary>
    public sealed class WorldLifeSettingsData
    {
        public IEnumerable<string> Check()
        {
            yield break;
        }
    }
}
