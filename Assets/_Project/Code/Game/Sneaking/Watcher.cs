using System;
using Crpg.Data;
using Crpg.Game.Movement;

namespace Crpg.Game.Sneaking
{
    /// <summary>GG-0: how much a watcher (an enemy or a townsperson) suspects, outside a fight.</summary>
    public enum AlertState
    {
        Unaware,

        /// <summary>It heard something and turns toward it.</summary>
        Suspicious,

        /// <summary>It knows someone is about and goes to look (a sneaker it half-saw is hidden from it).</summary>
        Searching,

        /// <summary>It has seen someone: enemies start the fight, townsfolk call out.</summary>
        Alert,
    }

    /// <summary>The strongest sign a watcher picked up in one look about.</summary>
    public enum Sign
    {
        None,

        /// <summary>Steps it heard.</summary>
        Heard,

        /// <summary>A sneaker it half-saw: its Stealth failed (hidden, Player Core Sneak).</summary>
        Glimpsed,

        /// <summary>Someone it plainly saw (not sneaking, or the Stealth check critically failed).</summary>
        Spotted,
    }

    /// <summary>
    /// GG-0: one watcher's awareness, as plain state. Each look about reports the strongest sign it picked up; signs
    /// raise the state (heard: suspicious, heard again soon or half-seen: searching, seen: alert) and time without a
    /// sign lowers it again. A watcher that gives up a search stays wary for a while (it looks about more widely).
    /// </summary>
    public sealed class Watcher
    {
        private readonly StealthSettingsData _settings;
        private double _lastSign = double.NegativeInfinity;
        private double _waryUntil = double.NegativeInfinity;
        private double _searchSince = double.NegativeInfinity;

        public Watcher(StealthSettingsData settings)
        {
            _settings = settings ?? new StealthSettingsData();
        }

        public AlertState State { get; private set; }

        /// <summary>Where the last sign came from (where a searcher goes to look).</summary>
        public GroundPoint? Clue { get; private set; }

        /// <summary>It looks about with the wider view: searching, alert, or lately given up a search.</summary>
        public bool Wary(double now) => State >= AlertState.Searching || now < _waryUntil;

        /// <summary>The state changed (old, new). A change back to unaware from searching is giving up.</summary>
        public event Action<AlertState, AlertState> Changed;

        /// <summary>One look about at time <paramref name="now"/> (seconds), with the strongest sign it picked up and where.</summary>
        public void Look(double now, Sign sign, GroundPoint? where)
        {
            if (sign != Sign.None)
            {
                var sinceLast = now - _lastSign;
                _lastSign = now;
                Clue = where ?? Clue;
                // Signs that keep coming well into a search pin the figure down (it knows where they are: hidden).
                if (State == AlertState.Searching && now - _searchSince >= _settings.PinDownSeconds)
                {
                    Become(AlertState.Alert);
                    return;
                }

                switch (sign)
                {
                    case Sign.Spotted:
                        Become(AlertState.Alert);
                        return;
                    case Sign.Glimpsed:
                        if (State < AlertState.Searching)
                        {
                            Become(AlertState.Searching);
                        }

                        return;
                    default:
                        if (State == AlertState.Unaware)
                        {
                            Become(AlertState.Suspicious);
                        }
                        else if (State == AlertState.Suspicious && sinceLast <= _settings.SecondSignSeconds)
                        {
                            Become(AlertState.Searching);
                        }

                        return;
                }
            }

            var quiet = now - _lastSign;
            switch (State)
            {
                case AlertState.Suspicious when quiet > _settings.SuspiciousSeconds:
                    Become(AlertState.Unaware);
                    break;
                case AlertState.Searching when quiet > _settings.SearchSeconds:
                    _waryUntil = now + _settings.WarySeconds;
                    Become(AlertState.Unaware);
                    break;
                case AlertState.Alert when quiet > _settings.AlertSeconds:
                    Become(AlertState.Searching);
                    break;
            }
        }

        /// <summary>Back to unaware at once (a new area, the fight over, woken from a reset).</summary>
        public void Reset()
        {
            _lastSign = double.NegativeInfinity;
            _waryUntil = double.NegativeInfinity;
            Clue = null;
            Become(AlertState.Unaware);
        }

        /// <summary>Sets the state directly (a sleeper woken, a fight heard, a save restored), with where to look.</summary>
        public void Force(AlertState state, double now, GroundPoint? clue = null)
        {
            _lastSign = now;
            Clue = clue ?? Clue;
            Become(state);
        }

        private void Become(AlertState state)
        {
            if (state == State)
            {
                return;
            }

            var old = State;
            State = state;
            if (state == AlertState.Searching)
            {
                _searchSince = _lastSign;
            }

            Changed?.Invoke(old, state);
        }
    }
}
