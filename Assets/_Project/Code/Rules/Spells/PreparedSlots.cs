using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Rules.Spells
{
    /// <summary>One slot of a prepared caster: a rank, the spell put in it today, and whether it has been cast.</summary>
    public sealed class PreparedSlot
    {
        public PreparedSlot(int rank, string label = null, IReadOnlyCollection<string> onlySpells = null)
        {
            if (rank < 1 || rank > SpellRanks.Max)
            {
                throw new ArgumentOutOfRangeException(nameof(rank), rank, "A spell slot is rank 1 to 10.");
            }

            Rank = rank;
            Label = label;
            OnlySpells = onlySpells;
        }

        public int Rank { get; }

        /// <summary>What kind of extra slot this is ("divine font", "curriculum"), or null for an ordinary slot.</summary>
        public string Label { get; }

        /// <summary>The only spells this slot may hold (a divine font: heal or harm), or null for any.</summary>
        public IReadOnlyCollection<string> OnlySpells { get; }

        public string SpellId { get; internal set; }

        public bool Expended { get; internal set; }

        /// <summary>Prepared and not yet cast today.</summary>
        public bool IsReady => SpellId != null && !Expended;

        public bool Allows(string spellId) => OnlySpells == null || OnlySpells.Contains(spellId);
    }

    /// <summary>
    /// A prepared caster's day (Player Core): spells go into slots during daily preparations, each slot is spent
    /// when its spell is cast, and a spell prepared in a higher slot is heightened to that slot's rank.
    /// </summary>
    public sealed class PreparedSlots
    {
        private readonly List<PreparedSlot> _slots;

        public PreparedSlots(IEnumerable<PreparedSlot> slots)
        {
            _slots = slots?.OrderBy(s => s.Rank).ToList() ?? throw new ArgumentNullException(nameof(slots));
        }

        public IReadOnlyList<PreparedSlot> Slots => _slots;

        public IEnumerable<PreparedSlot> AtRank(int rank) => _slots.Where(s => s.Rank == rank);

        /// <summary>Why a spell of <paramref name="spellRank"/> can't go into the slot, or null when it can.</summary>
        public string CannotPrepare(int slotIndex, string spellId, int spellRank)
        {
            var slot = _slots[slotIndex];
            if (spellRank < 1)
            {
                return "Cantrips aren't prepared in spell slots.";
            }

            if (spellRank > slot.Rank)
            {
                return $"A rank {spellRank} spell doesn't fit a rank {slot.Rank} slot.";
            }

            return slot.Allows(spellId) ? null : $"This {slot.Label ?? "slot"} holds only {string.Join(" or ", slot.OnlySpells)}.";
        }

        public void Prepare(int slotIndex, string spellId, int spellRank)
        {
            var problem = CannotPrepare(slotIndex, spellId, spellRank);
            if (problem != null)
            {
                throw new InvalidOperationException(problem);
            }

            _slots[slotIndex].SpellId = spellId;
            _slots[slotIndex].Expended = false;
        }

        public void Clear(int slotIndex)
        {
            _slots[slotIndex].SpellId = null;
            _slots[slotIndex].Expended = false;
        }

        /// <summary>Casting from a slot spends it; returns the rank the spell is cast at (the slot's).</summary>
        public int Expend(int slotIndex)
        {
            var slot = _slots[slotIndex];
            if (!slot.IsReady)
            {
                throw new InvalidOperationException("That slot has nothing ready to cast.");
            }

            slot.Expended = true;
            return slot.Rank;
        }

        /// <summary>Undoes a spent slot (a wizard's Drain Bonded Item, or a cancelled cast).</summary>
        public void Restore(int slotIndex) => _slots[slotIndex].Expended = false;

        /// <summary>Daily preparations: every slot is ready again (the spells in them may then be changed).</summary>
        public void Refresh()
        {
            foreach (var slot in _slots)
            {
                slot.Expended = false;
            }
        }

        public int Ready(int rank) => AtRank(rank).Count(s => s.IsReady);
    }
}
