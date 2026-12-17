using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using UnityEngine;

namespace Crpg.Unity.Content
{
    /// <summary>
    /// Loads every installed content pack into one registry, once, and fills the engine's condition catalog from it
    /// (4-10). In the editor the packs are read straight from their folders (Assets/_Project/Data is pack.base, and each
    /// Assets/_Project/Packs/*/Data with a pack.json is another), so play mode never needs an Addressables build. In a
    /// player build they come from Addressables (<see cref="AddressablePacks"/>). Engine code never assumes which packs
    /// exist.
    /// </summary>
    public static class ContentSource
    {
        /// <summary>Editor setting: packs left out of play mode, by ID, comma-separated.</summary>
        public const string ExcludedPacksPref = "CRPG.ExcludedPacks";

        /// <summary>The test DLC is left out of play mode unless the setting includes it.</summary>
        public const string DefaultExcludedPacks = "pack.test-dlc";

        /// <summary>DD-12: release 2's pack (the holdings sample for now), off in play mode unless its setting is on.</summary>
        public const string Release2Id = "pack.release2";

        public const string IncludeRelease2Pref = "CRPG.IncludeRelease2InPlayMode";

        private static ContentLoadResult _loaded;

        public static string DataRoot => Path.Combine(Application.dataPath, "_Project", "Data");

        public static string PacksRoot => Path.Combine(Application.dataPath, "_Project", "Packs");

        /// <summary>Tests set this to choose packs without touching the editor setting; null uses the setting.</summary>
        public static ISet<string> ExcludedPacksOverride { get; set; }

        public static ContentRegistry Registry
        {
            get
            {
                if (_loaded == null)
                {
                    _loaded = Load();
                    foreach (var problem in _loaded.Problems)
                    {
                        Debug.LogWarning($"Content problem: {problem}");
                    }

                    Debug.Log($"Content packs: {string.Join(", ", _loaded.Registry.Packs.Select(p => $"{p.DisplayName} {p.Version}"))}");

                    // Conditions are content: the engine's catalog (prone, dying, off-guard…) is filled from the data.
                    ConditionContent.LoadIntoCatalog(_loaded.Registry);
                }

                return _loaded.Registry;
            }
        }

        /// <summary>The packs left out of play mode (editor only; a build has exactly the packs it was built with).</summary>
        public static ISet<string> ExcludedPacks
        {
            get
            {
                if (ExcludedPacksOverride != null)
                {
                    return ExcludedPacksOverride;
                }
#if UNITY_EDITOR
                var setting = UnityEditor.EditorPrefs.GetString(ExcludedPacksPref, DefaultExcludedPacks);
                var excluded = new HashSet<string>(setting.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0));

                // DD-12: the release-2 pack has its own switch, off unless turned on, so a machine whose setting already
                // includes the test DLC doesn't pick it up by accident.
                excluded.Remove(Release2Id);
                if (!UnityEditor.EditorPrefs.GetBool(IncludeRelease2Pref, false))
                {
                    excluded.Add(Release2Id);
                }

                return excluded;
#else
                return new HashSet<string>();
#endif
            }
        }

        /// <summary>Forgets the loaded content; the next use loads the packs again (after changing which are included).</summary>
        public static void Reload() => _loaded = null;

        /// <summary>The pack folders in the project, whether or not they're included.</summary>
        public static IEnumerable<string> PackFolders() => PackSource.FindPackFolders(DataRoot, PacksRoot);

        private static ContentLoadResult Load()
        {
#if UNITY_EDITOR
            var excluded = ExcludedPacks;
            var sources = PackFolders().Select(PackSource.FromFolder).Where(s => !excluded.Contains(s.Manifest.Id));
            return ContentLoader.LoadPacks(sources);
#else
            return ContentLoader.LoadPacks(AddressablePacks.Load());
#endif
        }
    }
}
