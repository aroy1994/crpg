using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Crpg.Data;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using Debug = UnityEngine.Debug;

namespace Crpg.Unity.Content
{
    /// <summary>
    /// Finds the installed content packs in a player build through Addressables (4-10). Each pack is an Addressables
    /// group (see the CRPG → Content Packs editor menu): its pack.json carries the <see cref="ManifestLabel"/> label and
    /// every content file the pack's own label; addresses are "pack.id/Folder/file.json", so the path inside the pack
    /// is the address after the pack ID.
    /// </summary>
    public static class AddressablePacks
    {
        public const string ManifestLabel = "crpg-pack";

        public static string ContentLabel(string packId) => $"crpg-pack-content:{packId}";

        public static string Address(string packId, string relativePath) => $"{packId}/{relativePath.Replace('\\', '/')}";

        public static IEnumerable<PackSource> Load()
        {
            var timer = Stopwatch.StartNew();
            Addressables.InitializeAsync().WaitForCompletion();

            // B-2: every handle stays open until the end. Releasing one unloads its bundle in the background, and
            // waiting on a new load from a bundle that's still unloading never finishes.
            var handles = new List<AsyncOperationHandle>();
            var packs = new List<PackSource>();
            try
            {
                foreach (var (_, manifestText) in Texts(Locations(ManifestLabel, handles), handles))
                {
                    var manifest = PackManifest.Parse(manifestText);
                    var prefix = manifest.Id + "/";
                    // A pack's content comes as one archive (PackArchive); thousands of separate assets were far too slow.
                    var archive = Locations(ContentLabel(manifest.Id), handles).Where(l => l.PrimaryKey == prefix + PackArchive.FileName).ToList();
                    var files = Texts(archive, handles).SelectMany(t => PackArchive.Read(t.text)).ToList();
                    packs.Add(new PackSource(manifest, files, "addressables:" + manifest.Id));
                }
            }
            finally
            {
                foreach (var handle in handles)
                {
                    Addressables.Release(handle);
                }
            }

            Debug.Log($"Content packs read from Addressables in {timer.ElapsedMilliseconds} ms: {string.Join(", ", packs.Select(p => $"{p.Manifest.Id} ({p.Files.Count} files)"))}");
            return packs;
        }

        private static List<IResourceLocation> Locations(string label, List<AsyncOperationHandle> handles)
        {
            var handle = Addressables.LoadResourceLocationsAsync(label, typeof(TextAsset));
            handles.Add(handle);
            var locations = handle.WaitForCompletion();
            return locations == null ? new List<IResourceLocation>() : locations.GroupBy(l => l.PrimaryKey).Select(g => g.First()).OrderBy(l => l.PrimaryKey).ToList();
        }

        /// <summary>The texts at these locations, in the order given.</summary>
        private static List<(IResourceLocation location, string text)> Texts(IList<IResourceLocation> locations, List<AsyncOperationHandle> handles)
        {
            if (locations.Count == 0)
            {
                return new List<(IResourceLocation, string)>();
            }

            var handle = Addressables.LoadAssetsAsync<TextAsset>(locations, null);
            handles.Add(handle);
            var assets = handle.WaitForCompletion();
            return locations.Select((l, i) => (l, assets[i].text)).ToList();
        }
    }
}
