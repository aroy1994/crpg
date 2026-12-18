using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Game.Lore
{
    /// <summary>
    /// GG-E: what the party's Encyclopedia remembers: pages in the order they were found, which are still unread
    /// (a dot until opened), and what the party has recalled about each kind of creature. Saved with the party.
    /// Which pages are open at all is worked out from flags and the party's state, so older saves need no migration.
    /// </summary>
    public sealed class EncyclopediaLedger
    {
        private readonly List<string> _found = new List<string>();
        private readonly HashSet<string> _unread = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<string>> _facts = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        private readonly HashSet<string> _foes = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>False until the first look: everything open by then counts as already read.</summary>
        public bool Started { get; private set; }

        /// <summary>Newest first.</summary>
        public IReadOnlyList<string> RecentlyFound => Enumerable.Reverse(_found).ToList();

        public bool IsFound(string pageId) => _found.Contains(pageId);

        public bool IsUnread(string pageId) => _unread.Contains(pageId);

        public int UnreadCount => _unread.Count;

        /// <summary>Records pages open now; ones not seen before are new (unread) unless this is the first look.</summary>
        public void Notice(IEnumerable<string> openPageIds)
        {
            foreach (var id in openPageIds.Where(id => !_found.Contains(id)))
            {
                _found.Add(id);
                if (Started)
                {
                    _unread.Add(id);
                }
            }

            Started = true;
        }

        public void MarkRead(string pageId) => _unread.Remove(pageId);

        /// <summary>A creature the party has faced (its page opens).</summary>
        public void Faced(string creatureId)
        {
            if (!string.IsNullOrEmpty(creatureId))
            {
                _foes.Add(creatureId);
            }
        }

        public bool HasFaced(string creatureId) => _foes.Contains(creatureId);

        /// <summary>What Recall Knowledge told the party about a creature (true or not: what they believe).</summary>
        public void Recalled(string creatureId, IEnumerable<string> facts)
        {
            if (string.IsNullOrEmpty(creatureId))
            {
                return;
            }

            Faced(creatureId);
            if (!_facts.TryGetValue(creatureId, out var list))
            {
                _facts[creatureId] = list = new List<string>();
            }

            foreach (var fact in facts.Where(f => !string.IsNullOrEmpty(f) && !list.Contains(f)))
            {
                list.Add(fact);
            }
        }

        public IReadOnlyList<string> FactsAbout(string creatureId) =>
            _facts.TryGetValue(creatureId ?? string.Empty, out var list) ? list : (IReadOnlyList<string>)Array.Empty<string>();

        public EncyclopediaState Export() => new EncyclopediaState
        {
            Started = Started,
            Found = _found.ToList(),
            Unread = _unread.OrderBy(u => u, StringComparer.Ordinal).ToList(),
            Foes = _foes.OrderBy(u => u, StringComparer.Ordinal).ToList(),
            Facts = _facts.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => new EncyclopediaFacts { Creature = p.Key, Facts = p.Value.ToList() }).ToList(),
        };

        public void Import(EncyclopediaState state)
        {
            _found.Clear();
            _unread.Clear();
            _facts.Clear();
            _foes.Clear();
            Started = false;
            if (state == null)
            {
                return; // saves from before GG-E: the first look counts everything open as read
            }

            Started = state.Started;
            _found.AddRange(state.Found ?? new List<string>());
            _unread.UnionWith(state.Unread ?? new List<string>());
            _foes.UnionWith(state.Foes ?? new List<string>());
            foreach (var f in state.Facts ?? new List<EncyclopediaFacts>())
            {
                _facts[f.Creature ?? string.Empty] = f.Facts ?? new List<string>();
            }
        }
    }

    public sealed class EncyclopediaState
    {
        public bool Started { get; set; }

        public List<string> Found { get; set; } = new List<string>();

        public List<string> Unread { get; set; } = new List<string>();

        public List<string> Foes { get; set; } = new List<string>();

        public List<EncyclopediaFacts> Facts { get; set; } = new List<EncyclopediaFacts>();
    }

    public sealed class EncyclopediaFacts
    {
        public string Creature { get; set; }

        public List<string> Facts { get; set; } = new List<string>();
    }
}
