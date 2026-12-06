using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// A content pack's manifest (pack.json): the base game is one pack, each DLC another (rule 8, decision 1l).
    /// Content items name their pack by its short name ("base" for pack.base) in their "pack" field, and saves list
    /// packs by short name too.
    /// </summary>
    public sealed class PackManifest
    {
        public const string FileName = "pack.json";
        public const string BaseId = "pack.base";

        [JsonProperty(Required = Required.Always)]
        public string Id { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Version { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string DisplayName { get; set; }

        /// <summary>Packs that must be loaded first (a DLC requires pack.base).</summary>
        public List<string> Requires { get; set; } = new List<string>();

        /// <summary>Content IDs this pack deliberately replaces from a pack it requires.</summary>
        public List<string> Overrides { get; set; } = new List<string>();

        /// <summary>"pack.test-dlc" → "test-dlc": what content items and saves use.</summary>
        [JsonIgnore]
        public string ShortName => Id != null && Id.StartsWith("pack.", StringComparison.Ordinal) ? Id.Substring(5) : Id;

        public static PackManifest Base => new PackManifest { Id = BaseId, Version = "1", DisplayName = "Base game" };

        public static PackManifest Parse(string json) => JsonConvert.DeserializeObject<PackManifest>(json);

        public IEnumerable<string> Check()
        {
            if (!Known.IsId(Id) || !Id.StartsWith("pack.", StringComparison.Ordinal))
            {
                yield return $"pack ID \"{Id}\" must look like pack.lowercase-name";
            }

            if (string.IsNullOrWhiteSpace(Version) || string.IsNullOrWhiteSpace(DisplayName))
            {
                yield return "a pack needs a version and a displayName";
            }

            if (Requires.Contains(Id))
            {
                yield return "a pack can't require itself";
            }
        }
    }

    /// <summary>One content file of a pack: its path inside the pack's data (e.g. "Items/item.dagger.json") and text.</summary>
    public sealed class PackFile
    {
        public PackFile(string relativePath, string text)
        {
            RelativePath = relativePath.Replace('\\', '/');
            Text = text;
        }

        public string RelativePath { get; }

        public string Text { get; }
    }

    /// <summary>A pack ready to load: its manifest and files, from a folder (editor, tests) or Addressables (builds).</summary>
    public sealed class PackSource
    {
        public PackSource(PackManifest manifest, IEnumerable<PackFile> files, string origin)
        {
            Manifest = manifest;
            Files = files.ToList();
            Origin = origin;
        }

        public PackManifest Manifest { get; }

        public IReadOnlyList<PackFile> Files { get; }

        /// <summary>Where it came from, for problem messages.</summary>
        public string Origin { get; }

        /// <summary>A pack's data folder: pack.json at the top (pack.base if there is none) and one folder per content type.</summary>
        public static PackSource FromFolder(string dataRoot)
        {
            var manifestPath = Path.Combine(dataRoot, PackManifest.FileName);
            var manifest = File.Exists(manifestPath) ? PackManifest.Parse(File.ReadAllText(manifestPath)) : PackManifest.Base;
            var files = new List<PackFile>();
            foreach (var type in ContentTypes.All)
            {
                var folder = Path.Combine(dataRoot, type.Folder);
                if (!Directory.Exists(folder))
                {
                    continue;
                }

                foreach (var path in Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
                {
                    files.Add(new PackFile(RelativePath(dataRoot, path), File.ReadAllText(path)));
                }
            }

            return new PackSource(manifest, files, dataRoot);
        }

        /// <summary>Every folder under the search roots (and the roots themselves) that holds a pack.json.</summary>
        public static IEnumerable<string> FindPackFolders(params string[] searchRoots)
        {
            return searchRoots
                .Where(Directory.Exists)
                .SelectMany(root => Directory.GetFiles(root, PackManifest.FileName, SearchOption.AllDirectories))
                .Select(Path.GetDirectoryName)
                .Distinct()
                .OrderBy(p => p, StringComparer.Ordinal);
        }

        private static string RelativePath(string root, string path)
        {
            var fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return Path.GetFullPath(path).Substring(fullRoot.Length).Replace('\\', '/');
        }
    }
}
