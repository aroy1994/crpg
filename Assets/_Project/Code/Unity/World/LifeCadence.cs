using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-17: when a townsperson next looks at their day. Everyone used to check on the same frame once a second, which
    /// showed as a hitch every second in Silverdell; now each waits a jittered time, so they soon fall out of step, and those far from the party
    /// check less often (settings: people, CheckSeconds*).
    /// </summary>
    public static class LifeCadence
    {
        private static Crpg.Unity.Movement.PartyController _party;

        /// <summary>When something everyone must answer at once happened (a fight declared for all): everyone checks then.</summary>
        public static float WokenAt { get; private set; } = -1f;

        public static void Wake() => WokenAt = Time.time;

        public static float Next(Vector3 at)
        {
            var settings = PeopleBook.Settings;
            if (_party == null)
            {
                _party = Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>();
            }

            var leader = _party != null ? _party.Leader : null;
            var near = leader == null || (leader.transform.position - at).sqrMagnitude < settings.NearMetres * settings.NearMetres;
            var seconds = near ? settings.CheckSecondsNear : settings.CheckSecondsFar;
            // A little jitter keeps them from drifting back into step.
            return Time.time + (seconds * Random.Range(0.9f, 1.1f));
        }
    }
}
