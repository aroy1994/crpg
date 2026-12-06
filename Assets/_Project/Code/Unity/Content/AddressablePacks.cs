using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.ResourceLocations;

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
            foreach (var manifestLocation in Locations(ManifestLabel))
            {
                var manifest = PackManifest.Parse(Text(manifestLocation));
                var prefix = manifest.Id + "/";
                var files = Locations(ContentLabel(manifest.Id))
                    .Where(l => l.PrimaryKey.StartsWith(prefix) && !l.PrimaryKey.EndsWith("/" + PackManifest.FileName))
                    .Select(l => new PackFile(l.PrimaryKey.Substring(prefix.Length), Text(l)))
                    .ToList();
                yield return new PackSource(manifest, files, "addressables:" + manifest.Id);
            }
        }

        private static IEnumerable<IResourceLocation> Locations(string label)
        {
            var handle = Addressables.LoadResourceLocationsAsync(label, typeof(TextAsset));
            var locations = handle.WaitForCompletion();
            var result = locations == null ? new List<IResourceLocation>() : locations.GroupBy(l => l.PrimaryKey).Select(g => g.First()).OrderBy(l => l.PrimaryKey).ToList();
            Addressables.Release(handle);
            return result;
        }

        private static string Text(IResourceLocation location)
        {
            var handle = Addressables.LoadAssetAsync<TextAsset>(location);
            var text = handle.WaitForCompletion().text;
            Addressables.Release(handle);
            return text;
        }
    }
}
