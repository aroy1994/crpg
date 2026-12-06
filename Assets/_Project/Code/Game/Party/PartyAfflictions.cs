using System;
using System.Linq;
using Crpg.Rules.Afflictions;
using Crpg.Rules.Dice;

namespace Crpg.Game.Party
{
    /// <summary>
    /// Moves party members' afflictions along with the party clock: whenever it advances (a round in a fight, a rest,
    /// treating wounds), each living member's poisons and diseases get that much time.
    /// </summary>
    public sealed class PartyAfflictions : IDisposable
    {
        /// <summary>Stages this short or shorter count as "still playing out" when a fight ends.</summary>
        public const long ShortStageSeconds = 60;

        /// <summary>The most time <see cref="SettleShortOnes"/> lets pass.</summary>
        public const long MaxSettleSeconds = 10 * 60;

        private readonly PartyState _party;
        private readonly IDiceRoller _roller;
        private readonly Action<string> _log;
        private long _lastSeconds;

        public PartyAfflictions(PartyState party, IDiceRoller roller, Action<string> log)
        {
            _party = party ?? throw new ArgumentNullException(nameof(party));
            _roller = roller;
            _log = log ?? (_ => { });
            _lastSeconds = party.Clock.Seconds;
            party.Clock.Advanced += OnAdvanced;
        }

        public PartyState Party => _party;

        public void Dispose()
        {
            _party.Clock.Advanced -= OnAdvanced;
        }

        private void OnAdvanced()
        {
            var elapsed = _party.Clock.Seconds - _lastSeconds;
            _lastSeconds = _party.Clock.Seconds;
            if (elapsed <= 0)
            {
                return;
            }

            foreach (var member in _party.Members.Where(m => !m.Character.IsDead))
            {
                foreach (var line in member.Character.Afflictions.Advance(elapsed, _roller))
                {
                    _log(line);
                }
            }
        }

        /// <summary>True while someone has a round- or minute-long stage (or onset) still running.</summary>
        public static bool AnyShortOnes(PartyState party)
        {
            return party.Members.Where(m => !m.Character.IsDead)
                .SelectMany(m => m.Character.Afflictions.Active)
                .Any(a => a.InOnset ? a.OnsetRemainingSeconds <= ShortStageSeconds : a.StageLengthSeconds <= ShortStageSeconds);
        }

        /// <summary>
        /// After a fight, lets the clock run a round at a time (up to 10 minutes) until no round- or minute-long stages
        /// are left, so a venom finishes its course instead of freezing while the party walks around (exploration
        /// doesn't move the clock). Returns the seconds that passed.
        /// </summary>
        public static long SettleShortOnes(PartyState party)
        {
            long waited = 0;
            while (waited < MaxSettleSeconds && AnyShortOnes(party))
            {
                party.Clock.AdvanceSeconds(GameTime.SecondsPerRound);
                waited += GameTime.SecondsPerRound;
            }

            return waited;
        }
    }
}
