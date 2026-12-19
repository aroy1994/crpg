using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crpg.Unity.Art
{
    /// <summary>
    /// MQ-7 / MQ-13: the Meshy animal prefabs, by name, so data can name one as "meshy-animals/&lt;name&gt;" (an animal
    /// companion's figure, a town dog, a cat in a vignette) and the game can find it while it runs. The prefabs live
    /// outside Resources (Art/Generated/Meshy/Animals/Prefabs); this one asset in Resources points at them. Written by
    /// the editor's MeshyAnimalImport; an empty or missing library just means "no model yet".
    /// </summary>
    [CreateAssetMenu(menuName = "CRPG/Meshy Animal Library")]
    public sealed class MeshyAnimalLibrary : ScriptableObject
    {
        /// <summary>The "set" part of a model key that means a Meshy animal prefab.</summary>
        public const string Set = "meshy-animals";

        /// <summary>Where the asset sits under a Resources folder.</summary>
        public const string ResourcePath = "MeshyAnimals/MeshyAnimalLibrary";

        [Serializable]
        public sealed class Entry
        {
            public string name;
            public GameObject prefab;

            /// <summary>
            /// Playtest 2026-12-19 #2: the degrees about Y the import turned the prefab's "Model" child by, so the
            /// animal's head points along the prefab root's +Z (the way the game moves it). Kept here as a record.
            /// </summary>
            public float turn;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        private static MeshyAnimalLibrary _loaded;
        private static bool _looked;

        public IReadOnlyList<Entry> Entries => entries;

        public static string Key(string name) => Set + "/" + name;

        /// <summary>True for "meshy-animals/&lt;name&gt;".</summary>
        public static bool IsKey(string model) => !string.IsNullOrEmpty(model) && model.StartsWith(Set + "/", StringComparison.Ordinal);

        /// <summary>The name in a key ("meshy-animals/dog" is "dog"), or null when it isn't one.</summary>
        public static string NameOf(string model) => IsKey(model) ? model.Substring(Set.Length + 1) : null;

        /// <summary>The prefab a key names, or null (not a Meshy animal key, or not imported on this computer yet).</summary>
        public static GameObject Find(string model)
        {
            var name = NameOf(model);
            if (name == null)
            {
                return null;
            }

            if (!_looked)
            {
                _loaded = Resources.Load<MeshyAnimalLibrary>(ResourcePath);
                _looked = true;
            }

            return _loaded != null ? _loaded.Get(name) : null;
        }

        public GameObject Get(string name)
        {
            foreach (var entry in entries)
            {
                if (entry.name == name && entry.prefab != null)
                {
                    return entry.prefab;
                }
            }

            return null;
        }

        /// <summary>Used by the importer: replaces the whole list.</summary>
        public void SetAll(IEnumerable<Entry> all)
        {
            entries = new List<Entry>(all);
        }
    }
}
