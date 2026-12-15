using Crpg.Data;

namespace Crpg.Game.Audio
{
    /// <summary>
    /// BB-3: what someone sounds like when a blow lands. A creature's data names its own cue (a rat squeals, an ooze
    /// squelches, a ghost breathes cold); the party's own characters grunt. No cue: no sound. Nothing here is gory.
    /// </summary>
    public static class CreatureSounds
    {
        /// <param name="contentId">The creature's ID (for a party member, their build's: not looked up).</param>
        /// <param name="inParty">True for the party's own characters.</param>
        public static string WhenHit(ContentRegistry registry, string contentId, bool inParty)
        {
            if (inParty)
            {
                return AudioIds.CreatureHuman;
            }

            return registry != null && contentId != null && registry.TryGet<CreatureData>(contentId, out var creature) && !string.IsNullOrEmpty(creature.Sound)
                ? creature.Sound
                : null;
        }
    }
}
