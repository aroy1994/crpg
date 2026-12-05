using System.IO;
using Crpg.Data;
using UnityEngine;

namespace Crpg.Unity.Content
{
    /// <summary>
    /// Loads the content data once for play mode. For now it reads the JSON straight from the project folder,
    /// which works in the editor; shipping builds will load content packs through Addressables (a later task).
    /// </summary>
    public static class ContentSource
    {
        private static ContentLoadResult _loaded;

        public static string DataRoot => Path.Combine(Application.dataPath, "_Project", "Data");

        public static ContentRegistry Registry
        {
            get
            {
                if (_loaded == null)
                {
                    _loaded = ContentLoader.LoadFolder(DataRoot);
                    foreach (var problem in _loaded.Problems)
                    {
                        Debug.LogWarning($"Content problem: {problem}");
                    }
                }

                return _loaded.Registry;
            }
        }
    }
}
