using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Sneaking
{
    /// <summary>GG-0: the stealth settings from the loaded content (defaults if none).</summary>
    public static class StealthRules
    {
        public static StealthSettingsData Settings(ContentRegistry registry) =>
            registry?.OfType<SettingsData>().Select(s => s.Stealth).FirstOrDefault(s => s != null) ?? new StealthSettingsData();
    }
}
