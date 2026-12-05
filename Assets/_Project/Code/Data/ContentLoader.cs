using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace Crpg.Data
{
    public sealed class ContentLoadResult
    {
        public ContentLoadResult(ContentRegistry registry, IReadOnlyList<ContentProblem> problems)
        {
            Registry = registry;
            Problems = problems;
        }

        public ContentRegistry Registry { get; }

        public IReadOnlyList<ContentProblem> Problems { get; }

        public bool IsValid => Problems.Count == 0;
    }

    /// <summary>
    /// Reads content JSON from a data folder (one subfolder per type, one file per item) without Unity, and
    /// validates it. Bad files are reported, not thrown, so one load shows every problem at once.
    /// </summary>
    public static class ContentLoader
    {
        /// <summary>
        /// JSON conventions: camelCase names, enums as camelCase strings, and unknown fields are an error so a
        /// misspelt field name can't be silently ignored.
        /// </summary>
        public static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new CamelCaseNamingStrategy() },
            Converters = new List<JsonConverter> { new StringEnumConverter(new CamelCaseNamingStrategy()) { AllowIntegerValues = false } },
            MissingMemberHandling = MissingMemberHandling.Error,
        };

        private static readonly JsonSerializer Serializer = JsonSerializer.Create(Settings);

        public static ContentLoadResult LoadFolder(string dataRoot)
        {
            var registry = new ContentRegistry();
            var problems = new List<ContentProblem>();
            if (!Directory.Exists(dataRoot))
            {
                problems.Add(new ContentProblem(dataRoot, null, "data folder not found"));
                return new ContentLoadResult(registry, problems);
            }

            foreach (var type in ContentTypes.All)
            {
                var folder = Path.Combine(dataRoot, type.Folder);
                if (!Directory.Exists(folder))
                {
                    continue;
                }

                foreach (var path in Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
                {
                    var relative = RelativePath(dataRoot, path);
                    var item = LoadFile(path, relative, type, problems);
                    if (item == null)
                    {
                        continue;
                    }

                    var duplicate = registry.TryAdd(item);
                    if (duplicate != null)
                    {
                        problems.Add(duplicate);
                    }
                }
            }

            problems.AddRange(registry.CheckReferences());
            return new ContentLoadResult(registry, problems);
        }

        /// <summary>Parses one item from JSON text for the given content type. Throws on bad JSON.</summary>
        public static ContentItem Parse(string json, ContentType type)
        {
            var obj = JObject.Parse(json);
            var clrType = type.ClrType == typeof(ItemData) ? ItemData.ClrTypeFor(obj) : type.ClrType;
            return (ContentItem)obj.ToObject(clrType, Serializer);
        }

        /// <summary>Loads a file and runs the per-item checks. Returns null if it couldn't be read at all.</summary>
        private static ContentItem LoadFile(string path, string relative, ContentType type, List<ContentProblem> problems)
        {
            ContentItem item;
            try
            {
                item = Parse(File.ReadAllText(path), type);
            }
            catch (Exception ex) when (ex is JsonException || ex is ArgumentException || ex is InvalidOperationException)
            {
                problems.Add(new ContentProblem(relative, null, ex.Message));
                return null;
            }

            item.SourceFile = relative;
            try
            {
                foreach (var message in CheckCommon(item, type, Path.GetFileNameWithoutExtension(path)))
                {
                    problems.Add(new ContentProblem(relative, item.Id, message));
                }
            }
            catch (NullReferenceException)
            {
                // Optional lists and objects default to empty, so this only happens when a file writes null for one.
                problems.Add(new ContentProblem(relative, item.Id, "a list or object field is null; leave it out or use [] / {} instead"));
                return null;
            }

            return item;
        }

        private static IEnumerable<string> CheckCommon(ContentItem item, ContentType type, string fileName)
        {
            if (item.SchemaVersion != ContentTypes.CurrentSchemaVersion)
            {
                yield return $"schemaVersion is {item.SchemaVersion}, expected {ContentTypes.CurrentSchemaVersion}";
            }

            if (!Known.IsId(item.Id))
            {
                yield return $"ID \"{item.Id}\" isn't in the form type.lowercase-hyphenated-name";
            }
            else if (!item.Id.StartsWith(type.Prefix + ".", StringComparison.Ordinal))
            {
                yield return $"ID \"{item.Id}\" is in {type.Folder}/ but doesn't start with \"{type.Prefix}.\"";
            }

            if (fileName != item.Id)
            {
                yield return $"file name should match the ID (\"{item.Id}.json\")";
            }

            if (Checks.IsBlank(item.Pack) || !Known.IsId("pack." + item.Pack))
            {
                yield return $"pack \"{item.Pack}\" must be a lowercase name such as \"base\"";
            }

            if (Checks.IsBlank(item.Name))
            {
                yield return "name is blank";
            }

            if (Checks.IsBlank(item.Description))
            {
                yield return "description is blank";
            }

            foreach (var message in Checks.Duplicates(item.Traits, "trait"))
            {
                yield return message;
            }

            foreach (var message in item.CheckFields())
            {
                yield return message;
            }
        }

        private static string RelativePath(string root, string path)
        {
            var fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var fullPath = Path.GetFullPath(path);
            var relative = fullPath.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase) ? fullPath.Substring(fullRoot.Length) : fullPath;
            return relative.Replace('\\', '/');
        }
    }
}
