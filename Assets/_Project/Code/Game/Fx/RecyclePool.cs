using System;
using System.Collections.Generic;

namespace Crpg.Game.Fx
{
    /// <summary>
    /// Batch 16: a stack of finished effect objects kept for the next one that needs them, so a long fight doesn't make
    /// and throw away a new object for every hit. Plain C# so the bookkeeping is testable; the Unity side decides what
    /// "make", "is still usable" and "throw away" mean.
    /// </summary>
    public sealed class RecyclePool<T> where T : class
    {
        private readonly Stack<T> _idle = new Stack<T>();
        private readonly HashSet<T> _idleSet = new HashSet<T>();
        private readonly Func<T> _create;
        private readonly Func<T, bool> _usable;

        /// <param name="create">Makes a new object when none is waiting.</param>
        /// <param name="maxIdle">How many finished objects are kept; any more are handed back to be thrown away, so one
        /// huge spell doesn't keep hundreds alive for the rest of the fight.</param>
        /// <param name="usable">False for a waiting object that has been destroyed from outside; it is dropped, not reused.</param>
        public RecyclePool(Func<T> create, int maxIdle, Func<T, bool> usable = null)
        {
            _create = create ?? throw new ArgumentNullException(nameof(create));
            MaxIdle = Math.Max(0, maxIdle);
            _usable = usable;
        }

        public int MaxIdle { get; }

        /// <summary>Objects waiting to be reused.</summary>
        public int Idle => _idle.Count;

        /// <summary>How many objects this pool has ever made.</summary>
        public int Created { get; private set; }

        /// <summary>How many times a waiting object was handed out again instead of a new one.</summary>
        public int Reused { get; private set; }

        public T Take()
        {
            while (_idle.Count > 0)
            {
                var item = _idle.Pop();
                _idleSet.Remove(item);
                if (_usable == null || _usable(item))
                {
                    Reused++;
                    return item;
                }
            }

            Created++;
            return _create();
        }

        /// <summary>
        /// Puts a finished object back. False when the pool is full (or the object is unusable): the caller throws it
        /// away. Returning an object that is already waiting is ignored, so it can never be handed out twice.
        /// </summary>
        public bool Return(T item)
        {
            if (item == null || (_usable != null && !_usable(item)))
            {
                return false;
            }

            if (_idleSet.Contains(item))
            {
                return true;
            }

            if (_idle.Count >= MaxIdle)
            {
                return false;
            }

            _idle.Push(item);
            _idleSet.Add(item);
            return true;
        }
    }
}
