using System;
using System.Collections.Generic;

namespace Crpg.Game.Party
{
    /// <summary>
    /// A simple clock for the party, in minutes since the adventure began. Resting, Treat Wounds and fights move it on;
    /// it's what healing immunities ("not again for an hour", "once a day") are measured against.
    /// </summary>
    public sealed class PartyClock
    {
        public const int MinutesPerDay = 24 * 60;

        private readonly Dictionary<string, long> _immuneUntil = new Dictionary<string, long>();

        public long Minutes { get; private set; }

        /// <summary>When the last 8-hour rest started (resting helps only once every 24 hours); null if never.</summary>
        public long? LastRestStarted { get; set; }

        public int Day => (int)(Minutes / MinutesPerDay) + 1;

        public void Advance(int minutes)
        {
            if (minutes < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(minutes));
            }

            Minutes += minutes;
        }

        /// <summary>Marks a creature immune to something (a healing kind, optionally from one healer) until a time.</summary>
        public void SetImmune(string what, string patient, long until, string from = null)
        {
            var key = Key(what, patient, from);
            _immuneUntil[key] = Math.Max(until, _immuneUntil.TryGetValue(key, out var old) ? old : 0);
        }

        public bool IsImmune(string what, string patient, string from = null)
        {
            return _immuneUntil.TryGetValue(Key(what, patient, from), out var until) && Minutes < until;
        }

        /// <summary>The sources a creature is still immune to something from (e.g. healers whose Battle Medicine it had).</summary>
        public IEnumerable<string> ImmuneFrom(string what, string patient)
        {
            var prefix = $"{what}|{patient}|";
            foreach (var pair in _immuneUntil)
            {
                if (pair.Key.StartsWith(prefix) && pair.Key.Length > prefix.Length && Minutes < pair.Value)
                {
                    yield return pair.Key.Substring(prefix.Length);
                }
            }
        }

        /// <summary>Minutes left on an immunity, 0 if none.</summary>
        public long ImmunityLeft(string what, string patient, string from = null)
        {
            return _immuneUntil.TryGetValue(Key(what, patient, from), out var until) ? Math.Max(0, until - Minutes) : 0;
        }

        public override string ToString() => $"Day {Day}, {Minutes % MinutesPerDay / 60:00}:{Minutes % 60:00}";

        private static string Key(string what, string patient, string from) => $"{what}|{patient}|{from}";
    }
}
