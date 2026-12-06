using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;

namespace Crpg.Game.Story
{
    /// <summary>One flag change, as raised by <see cref="StoryFlags.Changed"/>. Bool flags use 0 and 1.</summary>
    public sealed class FlagChange
    {
        public FlagChange(string id, int oldValue, int newValue)
        {
            Id = id;
            OldValue = oldValue;
            NewValue = newValue;
        }

        public string Id { get; }

        public int OldValue { get; }

        public int NewValue { get; }
    }

    /// <summary>
    /// The global story flag store (architecture rule 7, decision F-1). Every flag is declared in data with a type and
    /// a default; any pack can read or write any declared flag. Unknown IDs and type mismatches throw so typos fail
    /// loudly. Values saved for flags whose pack isn't loaded are kept as they were and written back on the next save.
    /// </summary>
    public sealed class StoryFlags
    {
        private readonly ContentRegistry _registry;
        private readonly Dictionary<string, int> _values = new Dictionary<string, int>();
        private readonly Dictionary<string, object> _undeclared = new Dictionary<string, object>();

        public StoryFlags(ContentRegistry registry)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        public event Action<FlagChange> Changed;

        /// <summary>Every declared flag, for debug tools.</summary>
        public IEnumerable<FlagData> Declared => _registry.OfType<FlagData>();

        /// <summary>Saved values for flags no loaded pack declares, kept untouched.</summary>
        public IReadOnlyDictionary<string, object> Undeclared => _undeclared;

        public bool IsDeclared(string id) => id != null && _registry.TryGet<FlagData>(id, out _);

        public bool GetBool(string id) => Value(Flag(id, FlagType.Bool)) != 0;

        public int GetInt(string id) => Value(Flag(id, FlagType.Int));

        public void Set(string id, bool value) => Store(Flag(id, FlagType.Bool), value ? 1 : 0);

        public void Set(string id, int value) => Store(Flag(id, FlagType.Int), value);

        public void Increment(string id, int by = 1) => Set(id, GetInt(id) + by);

        /// <summary>True once the flag holds something other than its default.</summary>
        public bool IsSet(string id)
        {
            var flag = Flag(id, null);
            return Value(flag) != flag.DefaultValue;
        }

        /// <summary>Values to save: declared flags that differ from their default (bool or int), then the kept undeclared ones.</summary>
        public IDictionary<string, object> Export()
        {
            var result = new Dictionary<string, object>();
            foreach (var pair in _values.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                var flag = _registry.Get<FlagData>(pair.Key);
                if (pair.Value != flag.DefaultValue)
                {
                    result[pair.Key] = flag.Type == FlagType.Bool ? (object)(pair.Value != 0) : pair.Value;
                }
            }

            foreach (var pair in _undeclared)
            {
                result[pair.Key] = pair.Value;
            }

            return result;
        }

        /// <summary>Replaces every value with saved ones. Values for flags no loaded pack declares are kept aside; a value of the wrong type throws.</summary>
        public void Import(IDictionary<string, object> saved)
        {
            _values.Clear();
            _undeclared.Clear();
            foreach (var pair in saved ?? new Dictionary<string, object>())
            {
                if (!_registry.TryGet<FlagData>(pair.Key, out var flag))
                {
                    _undeclared[pair.Key] = pair.Value;
                    continue;
                }

                switch (pair.Value)
                {
                    case bool b when flag.Type == FlagType.Bool:
                        _values[pair.Key] = b ? 1 : 0;
                        break;
                    case int i when flag.Type == FlagType.Int:
                        _values[pair.Key] = i;
                        break;
                    case long l when flag.Type == FlagType.Int:
                        _values[pair.Key] = checked((int)l);
                        break;
                    default:
                        throw new InvalidOperationException($"Saved value \"{pair.Value}\" doesn't fit {flag.Type.ToString().ToLowerInvariant()} flag {pair.Key}.");
                }
            }
        }

        private FlagData Flag(string id, FlagType? expected)
        {
            if (id == null || !_registry.TryGet<FlagData>(id, out var flag))
            {
                throw new ArgumentException($"\"{id}\" isn't a declared flag (add it to Data/Flags).", nameof(id));
            }

            if (expected.HasValue && flag.Type != expected.Value)
            {
                throw new InvalidOperationException($"{id} is a {flag.Type.ToString().ToLowerInvariant()} flag, not {expected.Value.ToString().ToLowerInvariant()}.");
            }

            return flag;
        }

        private int Value(FlagData flag) => _values.TryGetValue(flag.Id, out var value) ? value : flag.DefaultValue;

        private void Store(FlagData flag, int value)
        {
            var old = Value(flag);
            _values[flag.Id] = value;
            if (old != value)
            {
                Changed?.Invoke(new FlagChange(flag.Id, old, value));
            }
        }
    }
}
