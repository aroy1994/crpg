using Crpg.Data;

namespace Crpg.Game.Sneaking
{
    /// <summary>What one of an encounter's figures is doing at an hour (GG-2).</summary>
    public enum RoutineActivity
    {
        Stand,
        Patrol,
        Eat,
        Watch,
        Sleep,
        Wander,
    }

    /// <summary>
    /// GG-2: the plain rules of an enemy group's day. Figures are numbered in the order the scene lists them: the first
    /// <see cref="EncounterRoutineData.Patrollers"/> walk the patrol by day; at night the first
    /// <see cref="EncounterRoutineData.Watch"/> keep watch and the rest sleep.
    /// </summary>
    public static class EncounterRoutines
    {
        /// <summary>Whether an hour falls in a span that may wrap past midnight (from 22 to 6, say).</summary>
        public static bool InSpan(double hour, int from, int to) =>
            from == to ? false : from < to ? hour >= from && hour < to : hour >= from || hour < to;

        public static RoutineActivity At(EncounterRoutineData routine, int figure, double hour)
        {
            if (routine == null)
            {
                return RoutineActivity.Stand;
            }

            if (routine.Kind == EncounterRoutineData.Wander)
            {
                return RoutineActivity.Wander;
            }

            if (routine.Kind == EncounterRoutineData.Post)
            {
                return RoutineActivity.Stand;
            }

            if (InSpan(hour, routine.SleepFrom, routine.SleepTo))
            {
                if (figure < routine.Watch)
                {
                    return routine.Patrol.Count >= 2 && figure < routine.Patrollers ? RoutineActivity.Patrol : RoutineActivity.Watch;
                }

                return RoutineActivity.Sleep;
            }

            foreach (var meal in routine.MealHours)
            {
                if (routine.Fire != null && InSpan(hour, meal, (meal + 1) % 24) && figure >= routine.Patrollers)
                {
                    return RoutineActivity.Eat;
                }
            }

            return figure < routine.Patrollers && routine.Patrol.Count >= 2 ? RoutineActivity.Patrol : RoutineActivity.Stand;
        }

        /// <summary>
        /// The DC a sleeper's Perception check must beat to wake (Player Core, Unconscious: a sleeper rolls Perception
        /// against the noise, or against the Stealth DC of anyone being quiet). Ruling for the noise of someone not
        /// trying to be quiet: the settings' walking and running DCs.
        /// </summary>
        public static int WakeDc(StealthSettingsData settings, Gait gait, int stealthDc) =>
            gait == Gait.Sneak || gait == Gait.Still ? stealthDc : gait == Gait.Run ? settings.RunNoiseDc : settings.WalkNoiseDc;
    }
}
