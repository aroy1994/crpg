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

            PackSource source;
            try
            {
                source = PackSource.FromFolder(dataRoot);
            }
            catch (JsonException ex)
            {
                problems.Add(new ContentProblem(Path.Combine(dataRoot, PackManifest.FileName), null, ex.Message));
                return new ContentLoadResult(registry, problems);
            }

            return LoadPacks(new[] { source });
        }

        /// <summary>
        /// 4-10: loads every pack into one registry, each after the packs it requires. Two packs defining the same ID
        /// is an error unless the later pack lists the ID under "overrides"; a pack whose requirements aren't
        /// installed is skipped with a problem. Content in a pack must name that pack in its "pack" field.
        /// </summary>
        public static ContentLoadResult LoadPacks(IEnumerable<PackSource> sources)
        {
            var registry = new ContentRegistry();
            var problems = new List<ContentProblem>();
            foreach (var source in InLoadOrder(sources.ToList(), problems))
            {
                var manifest = source.Manifest;
                registry.AddPack(manifest);
                var prefix = manifest.Id == PackManifest.BaseId ? string.Empty : manifest.ShortName + "/";
                var overridden = new HashSet<string>();
                foreach (var file in source.Files)
                {
                    var relative = prefix + file.RelativePath;
                    var folder = file.RelativePath.Split('/')[0];
                    var type = ContentTypes.All.FirstOrDefault(t => t.Folder == folder);
                    if (type == null)
                    {
                        problems.Add(new ContentProblem(relative, null, $"\"{folder}\" isn't a content folder"));
                        continue;
                    }

                    var item = LoadText(file.Text, relative, Path.GetFileNameWithoutExtension(file.RelativePath), type, problems);
                    if (item == null)
                    {
                        continue;
                    }

                    if (item.Pack != manifest.ShortName)
                    {
                        problems.Add(new ContentProblem(relative, item.Id, $"pack \"{item.Pack}\" doesn't match the pack the file is in (\"{manifest.ShortName}\")"));
                    }

                    registry.TryGet<ContentItem>(item.Id, out var existing);
                    if (existing != null && existing.Pack != item.Pack && manifest.Overrides.Contains(item.Id))
                    {
                        registry.Replace(item);
                        overridden.Add(item.Id);
                        continue;
                    }

                    var duplicate = registry.TryAdd(item);
                    if (duplicate != null)
                    {
                        problems.Add(existing != null && existing.Pack != item.Pack
                            ? new ContentProblem(relative, item.Id, $"\"{item.Id}\" is defined by both pack {existing.Pack} and pack {item.Pack}; list it under overrides in {manifest.Id}'s pack.json to replace it on purpose")
                            : duplicate);
                    }
                }

                foreach (var id in manifest.Overrides.Where(id => !overridden.Contains(id)))
                {
                    problems.Add(new ContentProblem(source.Origin, id, $"{manifest.Id} overrides \"{id}\", but it doesn't replace anything from a pack it requires"));
                }
            }

            problems.AddRange(registry.CheckReferences());
            return new ContentLoadResult(registry, problems);
        }

        /// <summary>Packs ordered so each comes after the packs it requires (the base pack first).</summary>
        private static IEnumerable<PackSource> InLoadOrder(List<PackSource> sources, List<ContentProblem> problems)
        {
            var remaining = new List<PackSource>();
            foreach (var source in sources)
            {
                var manifestProblems = source.Manifest.Check().ToList();
                if (manifestProblems.Count > 0)
                {
                    problems.AddRange(manifestProblems.Select(m => new ContentProblem(source.Origin, source.Manifest.Id, m)));
                }
                else if (remaining.Any(r => r.Manifest.Id == source.Manifest.Id))
                {
                    problems.Add(new ContentProblem(source.Origin, source.Manifest.Id, $"pack {source.Manifest.Id} is installed twice; only the first is loaded"));
                }
                else
                {
                    remaining.Add(source);
                }
            }

            var loaded = new HashSet<string>();
            while (remaining.Count > 0)
            {
                var next = remaining
                    .Where(s => s.Manifest.Requires.All(loaded.Contains))
                    .OrderBy(s => s.Manifest.Id == PackManifest.BaseId ? 0 : 1)
                    .ThenBy(s => s.Manifest.Id, StringComparer.Ordinal)
                    .FirstOrDefault();
                if (next == null)
                {
                    foreach (var stuck in remaining)
                    {
                        var missing = string.Join(", ", stuck.Manifest.Requires.Where(r => !loaded.Contains(r)));
                        problems.Add(new ContentProblem(stuck.Origin, stuck.Manifest.Id, $"pack {stuck.Manifest.Id} needs {missing}, which isn't installed (or the packs require each other); it wasn't loaded"));
                    }

                    yield break;
                }

                remaining.Remove(next);
                loaded.Add(next.Manifest.Id);
                yield return next;
            }
        }

        /// <summary>Parses one item from JSON text for the given content type. Throws on bad JSON.</summary>
        public static ContentItem Parse(string json, ContentType type)
        {
            var obj = JObject.Parse(json);
            var clrType = type.ClrType == typeof(ItemData) ? ItemData.ClrTypeFor(obj) : type.ClrType;
            return (ContentItem)obj.ToObject(clrType, Serializer);
        }

        /// <summary>Loads a file and runs the per-item checks. Returns null if it couldn't be read at all.</summary>
        private static ContentItem LoadText(string text, string relative, string fileName, ContentType type, List<ContentProblem> problems)
        {
            ContentItem item;
            try
            {
                item = Parse(text, type);
            }
            catch (Exception ex) when (ex is JsonException || ex is ArgumentException || ex is InvalidOperationException)
            {
                problems.Add(new ContentProblem(relative, null, ex.Message));
                return null;
            }

            item.SourceFile = relative;
            try
            {
                foreach (var message in CheckCommon(item, type, fileName))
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
    }
}
