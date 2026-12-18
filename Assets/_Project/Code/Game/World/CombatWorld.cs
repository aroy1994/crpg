using System.Linq;
using Crpg.Data;

namespace Crpg.Game.World
{
    /// <summary>FF-16: the settings for weather and things in a fight.</summary>
    public static class CombatWorld
    {
        public static CombatWorldSettingsData Settings(ContentRegistry registry) =>
            registry?.OfType<SettingsData>().Select(s => s.CombatWorld).FirstOrDefault(s => s != null) ?? new CombatWorldSettingsData();
    }
}
