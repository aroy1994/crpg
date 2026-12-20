using System.Collections.Generic;

namespace Crpg.Game.Fx
{
    /// <summary>
    /// Batch 16: when each live effect object is due back in its pool (the pooled stand-in for a timed Destroy). One
    /// time per object: scheduling it again moves its time, and cancelling takes it off (a bolt's trailing sparks go
    /// back with the bolt, not on their own clock).
    /// </summary>
    public sealed class ReturnSchedule<T> where T : class
    {
        private readonly Dictionary<T, float> _due = new Dictionary<T, float>();

        public int Count => _due.Count;

        public bool IsScheduled(T item) => item != null && _due.ContainsKey(item);

        public void Add(T item, float dueTime)
        {
            if (item != null)
            {
                _due[item] = dueTime;
            }
        }

        public bool Cancel(T item) => item != null && _due.Remove(item);

        /// <summary>Moves every object due by <paramref name="now"/> into <paramref name="into"/>; returns how many.</summary>
        public int Collect(float now, List<T> into)
        {
            var start = into.Count;
            foreach (var pair in _due)
            {
                if (pair.Value <= now)
                {
                    into.Add(pair.Key);
                }
            }

            for (var i = start; i < into.Count; i++)
            {
                _due.Remove(into[i]);
            }

            return into.Count - start;
        }
    }
}
