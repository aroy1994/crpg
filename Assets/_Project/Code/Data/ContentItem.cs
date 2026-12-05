using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// Fields every content file has. Required fields fail loading if missing; <see cref="CheckFields"/> adds
    /// each type's own rules, and <see cref="References"/> lists the IDs it points at so the registry can
    /// report broken links.
    /// </summary>
    public abstract class ContentItem
    {
        /// <summary>Permanent ID, e.g. "class.fighter". Never change or reuse one.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Id { get; set; }

        /// <summary>Format version of this file, so formats can change later with migrations.</summary>
        [JsonProperty(Required = Required.Always)]
        public int SchemaVersion { get; set; }

        /// <summary>Content pack this belongs to ("base" for the first release; DLC packs later).</summary>
        [JsonProperty(Required = Required.Always)]
        public string Pack { get; set; }

        /// <summary>Display name. Separate from the ID so text can change without breaking saves.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }

        /// <summary>Player-facing description, in our own words.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Description { get; set; }

        /// <summary>Trait IDs, e.g. "trait.agile".</summary>
        public List<string> Traits { get; set; } = new List<string>();

        /// <summary>File it was loaded from (relative to the data folder), for problem reports.</summary>
        [JsonIgnore]
        public string SourceFile { get; internal set; }

        /// <summary>Type-specific checks beyond required fields. Yields one message per problem.</summary>
        public virtual IEnumerable<string> CheckFields()
        {
            yield break;
        }

        /// <summary>Every content ID this item refers to.</summary>
        public virtual IEnumerable<ContentReference> References()
        {
            foreach (var trait in Traits ?? new List<string>())
            {
                yield return new ContentReference("traits", trait, typeof(TraitData));
            }
        }
    }

    /// <summary>A link from one content item to another, checked by the registry.</summary>
    public readonly struct ContentReference
    {
        public ContentReference(string field, string targetId, Type expectedType)
        {
            Field = field;
            TargetId = targetId;
            ExpectedType = expectedType;
        }

        public string Field { get; }

        public string TargetId { get; }

        /// <summary>The content type the target must be (or derive from).</summary>
        public Type ExpectedType { get; }
    }

    /// <summary>One thing wrong with the content, with the file it's in.</summary>
    public sealed class ContentProblem
    {
        public ContentProblem(string file, string id, string message)
        {
            File = file;
            Id = id;
            Message = message;
        }

        public string File { get; }

        public string Id { get; }

        public string Message { get; }

        public override string ToString()
        {
            var where = string.IsNullOrEmpty(File) ? Id : File;
            return string.IsNullOrEmpty(where) ? Message : $"{where}: {Message}";
        }
    }
}
