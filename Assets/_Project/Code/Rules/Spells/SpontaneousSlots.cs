using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Rules.Spells
{
    /// <summary>
    /// A spontaneous caster's day (Player Core 2): a number of slots per rank and a repertoire of known spells; any
    /// spell known at a rank can be cast with any slot of that rank.
    /// </summary>
    public sealed class SpontaneousSlots
    {
        private readonly int[] _total = new int[SpellRanks.Max + 1];
        private readonly int[] _used = new int[SpellRanks.Max + 1];

        /// <param name="slotsPerRank">Slots for ranks 1, 2, 3… in order.</param>
        public SpontaneousSlots(IEnumerable<int> slotsPerRank)
        {
            var rank = 1;
            foreach (var count in slotsPerRank ?? throw new ArgumentNullException(nameof(slotsPerRank)))
            {
                if (rank > SpellRanks.Max)
                {
                    throw new ArgumentException("More than 10 ranks of slots.", nameof(slotsPerRank));
                }

                _total[rank++] = Math.Max(0, count);
            }
        }

        public int Total(int rank) => InRange(rank) ? _total[rank] : 0;

        public int Remaining(int rank) => InRange(rank) ? _total[rank] - _used[rank] : 0;

        public int HighestRank => Enumerable.Range(1, SpellRanks.Max).LastOrDefault(r => _total[r] > 0);

        public void Spend(int rank)
        {
            if (Remaining(rank) <= 0)
            {
                throw new InvalidOperationException($"No rank {rank} slots left.");
            }

            _used[rank]++;
        }

        public void Restore(int rank)
        {
            if (InRange(rank) && _used[rank] > 0)
            {
                _used[rank]--;
            }
        }

        public void Refresh() => Array.Clear(_used, 0, _used.Length);

        /// <summary>Puts back how many slots of a rank were used (loading a game).</summary>
        public void SetUsed(int rank, int used)
        {
            if (InRange(rank))
            {
                _used[rank] = Math.Max(0, Math.Min(_total[rank], used));
            }
        }

        public int Used(int rank) => InRange(rank) ? _used[rank] : 0;

        private static bool InRange(int rank) => rank >= 1 && rank <= SpellRanks.Max;
    }

    /// <summary>
    /// The spells a spontaneous caster knows, at the ranks they learned them. A signature spell can be cast at any
    /// rank from its lowest up without learning each heightened version (Player Core 2); any other spell only at
    /// the ranks it was learned at.
    /// </summary>
    public sealed class Repertoire
    {
        private readonly Dictionary<string, SortedSet<int>> _known = new Dictionary<string, SortedSet<int>>();
        private readonly Dictionary<string, int> _baseRank = new Dictionary<string, int>();

        public ISet<string> Signature { get; } = new HashSet<string>();

        public IEnumerable<string> Spells => _known.Keys;

        /// <summary>Learns a spell at a rank (its own rank or higher; 0 for a cantrip).</summary>
        public void Learn(string spellId, int baseRank, int atRank)
        {
            if (atRank < baseRank)
            {
                throw new ArgumentException($"A rank {baseRank} spell can't be learned at rank {atRank}.", nameof(atRank));
            }

            if (!_known.TryGetValue(spellId, out var ranks))
            {
                _known[spellId] = ranks = new SortedSet<int>();
                _baseRank[spellId] = baseRank;
            }

            ranks.Add(atRank);
        }

        public bool Knows(string spellId) => _known.ContainsKey(spellId);

        public IEnumerable<int> KnownRanks(string spellId) => _known.TryGetValue(spellId, out var r) ? r : Enumerable.Empty<int>();

        public bool CanCastAt(string spellId, int castRank)
        {
            if (!_known.TryGetValue(spellId, out var ranks))
            {
                return false;
            }

            if (_baseRank[spellId] == 0)
            {
                return true;
            }

            if (ranks.Contains(castRank))
            {
                return true;
            }

            // A signature spell can be heightened freely, and a signature spell learned high can also go down to its lowest rank.
            return Signature.Contains(spellId) && castRank >= _baseRank[spellId];
        }
    }
}
