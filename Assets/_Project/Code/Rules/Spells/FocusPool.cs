using System;

namespace Crpg.Rules.Spells
{
    /// <summary>
    /// Focus Points (Player Core): one point per focus spell source, at most 3. Casting a focus spell costs 1;
    /// daily preparations refill the pool; Refocus (10 minutes) restores 1.
    /// </summary>
    public sealed class FocusPool
    {
        public const int Cap = 3;
        public const int RefocusMinutes = 10;

        private int _max;

        public FocusPool(int max = 0)
        {
            Max = max;
            Current = Max;
        }

        public int Max
        {
            get => _max;
            set
            {
                _max = Math.Max(0, Math.Min(Cap, value));
                Current = Math.Min(Current, _max);
            }
        }

        public int Current { get; private set; }

        public bool HasPool => Max > 0;

        public bool CanSpend => Current > 0;

        public void Spend()
        {
            if (!CanSpend)
            {
                throw new InvalidOperationException("No Focus Points left.");
            }

            Current--;
        }

        /// <summary>Refocus: restores 1 point. Returns false when there was nothing to restore.</summary>
        public bool Refocus()
        {
            if (Current >= Max)
            {
                return false;
            }

            Current++;
            return true;
        }

        public void Refill() => Current = Max;

        /// <summary>Puts back a saved value (clamped to the pool).</summary>
        public void Restore(int current) => Current = Math.Max(0, Math.Min(Max, current));
    }
}
