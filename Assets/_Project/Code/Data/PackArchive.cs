using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// B-2: a pack's content files in one text, for player builds. A build reads each pack as its manifest plus one
    /// archive through Addressables (thousands of separate small assets were far too slow to load). The editor writes
    /// the archives when it updates the Addressables groups; play mode still reads the pack folders directly.
    /// </summary>
    public static class PackArchive
    {
        /// <summary>The archive's path inside its pack (its Addressables address is "pack.id/" + this).</summary>
        public const string FileName = "content.archive.json";

        public const int FormatVersion = 1;

        public static string Write(IEnumerable<PackFile> files)
        {
            var archive = new Archive
            {
                Format = FormatVersion,
                Files = files.Select(f => new ArchivedFile { Path = f.RelativePath, Text = f.Text }).ToList(),
            };
            return JsonConvert.SerializeObject(archive, Formatting.None);
        }

        public static IReadOnlyList<PackFile> Read(string text)
        {
            var archive = JsonConvert.DeserializeObject<Archive>(text);
            if (archive == null || archive.Format != FormatVersion)
            {
                throw new JsonException($"unreadable pack archive (format {archive?.Format}, expected {FormatVersion})");
            }

            return archive.Files.Select(f => new PackFile(f.Path, f.Text)).ToList();
        }

        private sealed class Archive
        {
            [JsonProperty("format")]
            public int Format { get; set; }

            [JsonProperty("files")]
            public List<ArchivedFile> Files { get; set; } = new List<ArchivedFile>();
        }

        private sealed class ArchivedFile
        {
            [JsonProperty("path")]
            public string Path { get; set; }

            [JsonProperty("text")]
            public string Text { get; set; }
        }
    }
}
