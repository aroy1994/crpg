using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Game.Trade
{
    /// <summary>
    /// GG-5 to GG-7: what the party has done to the valley's trade: what each shop has sold since its last restock,
    /// coin held at the bank and any loan. Saved with the party.
    /// </summary>
    public sealed class TradeLedger
    {
        private readonly Dictionary<string, int> _sold = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _restocked = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>Copper held by the bank.</summary>
        public int Banked { get; set; }

        /// <summary>Copper owed on a loan (with its charge), and the day it's due (0: no loan).</summary>
        public int Owed { get; set; }

        public int DueDay { get; set; }

        /// <summary>Loans not repaid in time (each cost standing with the bank once).</summary>
        public int Missed { get; set; }

        public static string Key(string merchant, string item) => merchant + "|" + item;

        public int Sold(string merchant, string item) => _sold.TryGetValue(Key(merchant, item), out var n) ? n : 0;

        public void AddSold(string merchant, string item, int count = 1) => _sold[Key(merchant, item)] = Sold(merchant, item) + count;

        public int RestockedOn(string merchant) => _restocked.TryGetValue(merchant, out var day) ? day : 0;

        /// <summary>Back to full stock: forgets what this shop sold.</summary>
        public void Restock(string merchant, int day)
        {
            foreach (var key in _sold.Keys.Where(k => k.StartsWith(merchant + "|", StringComparison.Ordinal)).ToList())
            {
                _sold.Remove(key);
            }

            _restocked[merchant] = day;
        }

        public TradeState Export() => new TradeState
        {
            Sold = _sold.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => new TradeCount { Key = p.Key, Count = p.Value }).ToList(),
            Restocked = _restocked.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => new TradeCount { Key = p.Key, Count = p.Value }).ToList(),
            Banked = Banked,
            Owed = Owed,
            DueDay = DueDay,
            Missed = Missed,
        };

        public void Import(TradeState state)
        {
            _sold.Clear();
            _restocked.Clear();
            Banked = Owed = DueDay = Missed = 0;
            if (state == null)
            {
                return; // saves from before GG-5: full shops, nothing banked
            }

            foreach (var c in state.Sold ?? new List<TradeCount>())
            {
                _sold[c.Key ?? string.Empty] = c.Count;
            }

            foreach (var c in state.Restocked ?? new List<TradeCount>())
            {
                _restocked[c.Key ?? string.Empty] = c.Count;
            }

            Banked = state.Banked;
            Owed = state.Owed;
            DueDay = state.DueDay;
            Missed = state.Missed;
        }
    }

    /// <summary>The trade ledger as saved (lists, not maps: saves camel-case map keys).</summary>
    public sealed class TradeState
    {
        public List<TradeCount> Sold { get; set; } = new List<TradeCount>();

        public List<TradeCount> Restocked { get; set; } = new List<TradeCount>();

        public int Banked { get; set; }

        public int Owed { get; set; }

        public int DueDay { get; set; }

        public int Missed { get; set; }
    }

    public sealed class TradeCount
    {
        public string Key { get; set; }

        public int Count { get; set; }
    }
}
