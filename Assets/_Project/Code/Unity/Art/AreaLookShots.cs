using Crpg.Game.Exploration;
using Crpg.Unity.World;
using UnityEngine;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// CC-2: for screenshot tests. Puts the open scene at a time of day (and, if named, one of its area looks) at
    /// once, with no fade, and holds it there until <see cref="Release"/>. The party clock is not moved, so nothing
    /// else in the game changes hour (routines stay where they are); windows and night lamps do follow.
    /// <code>
    /// AreaLookShots.Show(LookTime.Night);               // the scene's current look, at night
    /// AreaLookShots.Show(LookTime.Dusk, "diggings");    // Silverdell as the Diggings, at dusk
    /// yield return null;                                // one frame for the exploration controller to pick it up
    /// </code>
    /// Look names: old-dell, diggings, road, mine-upper, mine-deep, breach, chapel, gate, title, studio.
    /// </summary>
    public static class AreaLookShots
    {
        /// <summary>The open scene's director, or null in a scene without area looks.</summary>
        public static AreaLookDirector Director => Object.FindAnyObjectByType<AreaLookDirector>();

        /// <summary>
        /// False when the scene has no director or no look of that name. A scene on the old lighting still gets the
        /// hour (through TimeOfDayLighting), so one test can photograph both.
        /// </summary>
        public static bool Show(LookTime time, string lookId = null)
        {
            var director = Director;
            if (director != null && director.isActiveAndEnabled)
            {
                return director.Hold(time, lookId);
            }

            var old = Object.FindAnyObjectByType<TimeOfDayLighting>();
            if (old != null)
            {
                old.ClockOverride = AreaLookBlend.ClockMinutesFor(time);
                old.Apply(old.ClockOverride.Value);
            }

            return false;
        }

        /// <summary>Back to the party clock and the party's area.</summary>
        public static void Release()
        {
            var director = Director;
            if (director != null)
            {
                director.Release();
            }

            var old = Object.FindAnyObjectByType<TimeOfDayLighting>();
            if (old != null)
            {
                old.ClockOverride = null;
            }
        }
    }
}
