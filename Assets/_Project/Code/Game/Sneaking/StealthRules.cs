using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Sneaking
{
    /// <summary>GG-0: the stealth settings from the loaded content (defaults if none).</summary>
    public static class StealthRules
    {
        public static StealthSettingsData Settings(ContentRegistry registry) =>
            registry?.OfType<SettingsData>().Select(s => s.Stealth).FirstOrDefault(s => s != null) ?? new StealthSettingsData();

        /// <summary>
        /// H-16: whether a townsperson keeps watch on the party. Stealth is the party's Stealth against their Perception
        /// only while it is Sneaking or Avoiding Notice; someone walking openly down the street in daylight is just seen,
        /// with nothing to be suspicious of (no "Intruders!"). A person a stealth route is about (the inquisitor who
        /// catches a showing Mark at night) watches all the same.
        /// </summary>
        public static bool TownsfolkWatch(bool partySneaking, string personId, StealthSettingsData settings) =>
            partySneaking || (personId != null && settings != null && settings.Routes.Any(r => r.Kind == StealthRouteData.Avoid && r.Person == personId));
    }
}
