using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Game.Inventory
{
    /// <summary>Where an item sits in a grid: its top-left cell.</summary>
    public readonly struct GridPosition : IEquatable<GridPosition>
    {
        public GridPosition(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }

        public int Y { get; }

        public bool Equals(GridPosition other) => X == other.X && Y == other.Y;

        public override bool Equals(object obj) => obj is GridPosition other && Equals(other);

        public override int GetHashCode() => (X * 397) ^ Y;

        public override string ToString() => $"({X},{Y})";
    }

    /// <summary>
    /// A backpack grid (owner decision: Diablo-style, no rotation). Items take gridWidth × gridHeight cells and can't
    /// overlap or hang off the edge. The grid limits space; Bulk limits weight separately.
    /// </summary>
    public sealed class InventoryGrid
    {
        public const int DefaultWidth = 10;
        public const int DefaultHeight = 6;

        private readonly Dictionary<InventoryItem, GridPosition> _positions = new Dictionary<InventoryItem, GridPosition>();

        public InventoryGrid(int width = DefaultWidth, int height = DefaultHeight)
        {
            if (width < 1 || height < 1)
            {
                throw new ArgumentOutOfRangeException(width < 1 ? nameof(width) : nameof(height));
            }

            Width = width;
            Height = height;
        }

        public int Width { get; }

        public int Height { get; }

        /// <summary>Items in reading order (top row first, left to right), so lists and saves come out the same every time.</summary>
        public IEnumerable<InventoryItem> Items => _positions.OrderBy(p => p.Value.Y).ThenBy(p => p.Value.X).Select(p => p.Key);

        public event Action Changed;

        public bool Contains(InventoryItem item) => _positions.ContainsKey(item);

        public GridPosition PositionOf(InventoryItem item) => _positions[item];

        /// <summary>The item covering a cell, or null.</summary>
        public InventoryItem ItemAt(int x, int y)
        {
            return _positions.FirstOrDefault(p => Covers(p.Key, p.Value, x, y)).Key;
        }

        /// <summary>True if the item fits at (x, y). <paramref name="ignore"/> is left out of the check (an item being moved).</summary>
        public bool CanPlace(InventoryItem item, int x, int y, InventoryItem ignore = null)
        {
            if (x < 0 || y < 0 || x + item.Width > Width || y + item.Height > Height)
            {
                return false;
            }

            foreach (var placed in _positions)
            {
                if (placed.Key == ignore || placed.Key == item)
                {
                    continue;
                }

                var p = placed.Value;
                var overlaps = x < p.X + placed.Key.Width && p.X < x + item.Width && y < p.Y + placed.Key.Height && p.Y < y + item.Height;
                if (overlaps)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Puts (or moves) an item at (x, y). False, with nothing changed, if it doesn't fit there.</summary>
        public bool TryPlace(InventoryItem item, int x, int y)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            if (!CanPlace(item, x, y, ignore: item))
            {
                return false;
            }

            _positions[item] = new GridPosition(x, y);
            Changed?.Invoke();
            return true;
        }

        /// <summary>The first free spot, scanning rows top to bottom, or null if there's no room.</summary>
        public GridPosition? FindSpace(InventoryItem item)
        {
            for (var y = 0; y <= Height - item.Height; y++)
            {
                for (var x = 0; x <= Width - item.Width; x++)
                {
                    if (CanPlace(item, x, y, ignore: item))
                    {
                        return new GridPosition(x, y);
                    }
                }
            }

            return null;
        }

        /// <summary>Adds an item where there's room. Consumables join an existing stack of the same item first.</summary>
        public bool TryAdd(InventoryItem item)
        {
            if (item.Item.Stacks())
            {
                var stack = _positions.Keys.FirstOrDefault(i => i.StacksWith(item));
                if (stack != null)
                {
                    stack.Quantity += item.Quantity;
                    Changed?.Invoke();
                    return true;
                }
            }

            var space = FindSpace(item);
            return space.HasValue && TryPlace(item, space.Value.X, space.Value.Y);
        }

        public bool Remove(InventoryItem item)
        {
            if (!_positions.Remove(item))
            {
                return false;
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Takes some of a stack out as its own item (the whole item if the count is all of it).</summary>
        public InventoryItem Split(InventoryItem item, int count)
        {
            if (!Contains(item) || count < 1 || count > item.Quantity)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            if (count == item.Quantity)
            {
                Remove(item);
                return item;
            }

            item.Quantity -= count;
            Changed?.Invoke();
            return new InventoryItem(item.Item, count) { Spell = item.Spell };
        }

        private static bool Covers(InventoryItem item, GridPosition p, int x, int y)
        {
            return x >= p.X && x < p.X + item.Width && y >= p.Y && y < p.Y + item.Height;
        }
    }
}
