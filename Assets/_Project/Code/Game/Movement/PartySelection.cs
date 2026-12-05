using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Game.Movement
{
    /// <summary>
    /// Which party members are selected, by slot (0 is the main character, the leader). Kept apart from input
    /// handling so the rules for clicks, shift-clicks and box selection can be tested without Unity.
    /// </summary>
    public sealed class PartySelection
    {
        public const int LeaderSlot = 0;

        private readonly SortedSet<int> _selected = new SortedSet<int>();

        public PartySelection(int partySize)
        {
            if (partySize < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(partySize), "A party has at least one member.");
            }

            PartySize = partySize;
            _selected.Add(LeaderSlot);
        }

        public int PartySize { get; }

        /// <summary>Selected slots in ascending order (so formation slots are stable).</summary>
        public IReadOnlyList<int> Selected => _selected.ToList();

        public int Count => _selected.Count;

        public bool IsSelected(int slot) => _selected.Contains(slot);

        /// <summary>True when the main character is the only one selected; their orders bring the others along.</summary>
        public bool IsOnlyLeader => _selected.Count == 1 && _selected.Contains(LeaderSlot);

        /// <summary>The selected member shown in the readout and followed by the camera: the lowest slot selected.</summary>
        public int? Primary => _selected.Count == 0 ? (int?)null : _selected.Min;

        /// <summary>A plain click or a number key: this member only.</summary>
        public void SelectOnly(int slot)
        {
            Check(slot);
            _selected.Clear();
            _selected.Add(slot);
        }

        /// <summary>Shift-click: add the member, or remove them if already selected (never leaving nobody selected).</summary>
        public void Toggle(int slot)
        {
            Check(slot);
            if (_selected.Contains(slot))
            {
                if (_selected.Count > 1)
                {
                    _selected.Remove(slot);
                }
            }
            else
            {
                _selected.Add(slot);
            }
        }

        /// <summary>
        /// Box selection: replaces the selection with the members inside the box, or adds them when
        /// <paramref name="additive"/> (shift held). An empty box changes nothing.
        /// </summary>
        public void SelectBox(IEnumerable<int> slotsInBox, bool additive)
        {
            var slots = (slotsInBox ?? Enumerable.Empty<int>()).ToList();
            slots.ForEach(Check);
            if (slots.Count == 0)
            {
                return;
            }

            if (!additive)
            {
                _selected.Clear();
            }

            _selected.UnionWith(slots);
        }

        private void Check(int slot)
        {
            if (slot < 0 || slot >= PartySize)
            {
                throw new ArgumentOutOfRangeException(nameof(slot), slot, $"Party slots run 0 to {PartySize - 1}.");
            }
        }
    }
}
