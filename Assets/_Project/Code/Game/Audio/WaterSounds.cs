using System.Linq;

namespace Crpg.Game.Audio
{
    /// <summary>
    /// QB-9: which running-water sound a body of water makes, read from its name the way the scene builders name it
    /// ("Silverrun Water", "Mill Race Water", "Clearspring Water", "Tailings Pond"). Rivers lap and flow; races, brooks
    /// and springs run fast and light over stones; still water (ponds, tailings, pools) makes no sound at all.
    /// </summary>
    public static class WaterSounds
    {
        private static readonly string[] Still = { "pond", "tailings", "pool", "cistern", "well", "puddle", "still" };
        private static readonly string[] Quick = { "race", "spring", "brook", "stream", "beck", "rill", "leat", "weir" };

        /// <summary>The place cue for water with this name, or null for still water.</summary>
        public static string CueFor(string waterName)
        {
            var name = (waterName ?? string.Empty).ToLowerInvariant();
            if (Still.Any(name.Contains))
            {
                return null;
            }

            return Quick.Any(name.Contains) ? AudioIds.PlaceStream : AudioIds.PlaceRiver;
        }
    }
}
