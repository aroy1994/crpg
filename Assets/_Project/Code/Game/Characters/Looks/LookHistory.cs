using System.Collections.Generic;
using Crpg.Data;

namespace Crpg.Game.Characters.Looks
{
    /// <summary>
    /// HH-12 generator: Undo for the appearance step. Each change pushes the look as it was; a slider drag pushes once
    /// at the start of the drag, not on every step, so one Undo takes back one whole drag.
    /// </summary>
    public sealed class LookHistory
    {
        public const int Limit = 50;

        private readonly List<AppearanceLookData> _past = new List<AppearanceLookData>();

        public bool CanUndo => _past.Count > 0;

        public int Count => _past.Count;

        public void Push(AppearanceLookData before)
        {
            if (before == null)
            {
                return;
            }

            var copy = before.Clone();
            if (_past.Count > 0 && _past[_past.Count - 1].Key() == copy.Key())
            {
                return;
            }

            _past.Add(copy);
            if (_past.Count > Limit)
            {
                _past.RemoveAt(0);
            }
        }

        /// <summary>The look before the last change, or null when there is nothing to undo.</summary>
        public AppearanceLookData Undo()
        {
            if (_past.Count == 0)
            {
                return null;
            }

            var last = _past[_past.Count - 1];
            _past.RemoveAt(_past.Count - 1);
            return last;
        }

        public void Clear() => _past.Clear();
    }
}
