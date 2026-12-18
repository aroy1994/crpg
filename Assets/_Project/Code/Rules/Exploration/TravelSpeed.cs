using System;

namespace Crpg.Rules.Exploration
{
    /// <summary>
    /// EE-1: overland travel pace in exploration mode. On flat, clear ground a creature covers a tenth of its Speed in
    /// miles each hour (25 feet: 2.5 miles an hour, 20 miles in an 8-hour day), checked against the Remaster's
    /// travel speed table (Player Core, exploration mode).
    /// </summary>
    public static class TravelSpeed
    {
        public static double MilesPerHour(int speedFeet) => Math.Max(0, speedFeet) / 10.0;

        /// <summary>Whole minutes to walk this far (rounded up); a group moves at its slowest member's Speed.</summary>
        public static int Minutes(double miles, int speedFeet)
        {
            if (miles <= 0)
            {
                return 0;
            }

            var mph = MilesPerHour(speedFeet);
            if (mph <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(speedFeet), "A creature with no Speed can't travel.");
            }

            return (int)Math.Ceiling(miles / mph * 60.0 - 1e-9);
        }
    }
}
