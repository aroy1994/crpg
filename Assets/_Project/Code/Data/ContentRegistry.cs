using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>
    /// All loaded content, by permanent ID. Refuses duplicate IDs and reports references to content that
    /// doesn't exist (or exists but is the wrong type).
    /// </summary>
    public sealed class ContentRegistry
    {
        private readonly Dictionary<string, ContentItem> _items = new Dictionary<string, ContentItem>();

        // FF-17: OfType sorted every item on every call; the game asks for its settings many times a frame (each
        // townsperson's day, the weather, the light), which showed as hitches. The lists are kept until content changes.
        private readonly Dictionary<Type, object> _byType = new Dictionary<Type, object>();

        public IReadOnlyCollection<ContentItem> All => _items.Values;

        public int Count => _items.Count;

        private readonly List<PackManifest> _packs = new List<PackManifest>();

        /// <summary>The packs the content came from, in load order (4-10).</summary>
        public IReadOnlyList<PackManifest> Packs => _packs;

        internal void AddPack(PackManifest manifest) => _packs.Add(manifest);

        /// <summary>A pack's deliberate override of an item from a pack it requires.</summary>
        internal void Replace(ContentItem item)
        {
            _items[item.Id] = item;
            _byType.Clear();
        }

        /// <summary>Adds an item. Returns a problem (and doesn't add it) if the ID is already taken.</summary>
        public ContentProblem TryAdd(ContentItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            if (_items.TryGetValue(item.Id, out var existing))
            {
                return new ContentProblem(item.SourceFile, item.Id, $"duplicate ID \"{item.Id}\" (already defined in {existing.SourceFile ?? "code"})");
            }

            _items.Add(item.Id, item);
            _byType.Clear();
            return null;
        }

        public bool Contains(string id) => id != null && _items.ContainsKey(id);

        public bool TryGet<T>(string id, out T item)
            where T : ContentItem
        {
            if (id != null && _items.TryGetValue(id, out var found) && found is T typed)
            {
                item = typed;
                return true;
            }

            item = null;
            return false;
        }

        public T Get<T>(string id)
            where T : ContentItem
        {
            if (TryGet<T>(id, out var item))
            {
                return item;
            }

            throw new KeyNotFoundException(Contains(id)
                ? $"\"{id}\" is not a {typeof(T).Name}."
                : $"No content with ID \"{id}\".");
        }

        public IEnumerable<T> OfType<T>()
            where T : ContentItem
        {
            if (!_byType.TryGetValue(typeof(T), out var cached))
            {
                cached = _items.Values.OfType<T>().OrderBy(i => i.Id, StringComparer.Ordinal).ToArray();
                _byType[typeof(T)] = cached;
            }

            return (T[])cached;
        }

        /// <summary>Every broken or wrong-type reference across all content.</summary>
        public IReadOnlyList<ContentProblem> CheckReferences()
        {
            var problems = new List<ContentProblem>();
            foreach (var item in _items.Values.OrderBy(i => i.Id, StringComparer.Ordinal))
            {
                foreach (var reference in item.References())
                {
                    if (string.IsNullOrEmpty(reference.TargetId))
                    {
                        problems.Add(new ContentProblem(item.SourceFile, item.Id, $"{reference.Field}: empty reference"));
                        continue;
                    }

                    if (!_items.TryGetValue(reference.TargetId, out var target))
                    {
                        problems.Add(new ContentProblem(item.SourceFile, item.Id, $"{reference.Field}: broken reference to \"{reference.TargetId}\""));
                        continue;
                    }

                    if (reference.ExpectedType != null && !reference.ExpectedType.IsInstanceOfType(target))
                    {
                        problems.Add(new ContentProblem(item.SourceFile, item.Id,
                            $"{reference.Field}: \"{reference.TargetId}\" is a {target.GetType().Name}, expected {reference.ExpectedType.Name}"));
                    }
                }
            }

            return problems;
        }
    }
}
