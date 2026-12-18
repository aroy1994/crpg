using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// FF-7: a look a place takes on with the story or the calendar: mourning cloth after the blast, the burying, the
    /// graves flowered, Rook's posters, Blackwood's men in the Diggings, the Grey Company in the square on the Night
    /// Before, the town glad or sullen after the council, frost late in Leaffall, Corvin's Night. The editor builds each
    /// state's props and people into the scene (hidden); the game shows them while the state is on and hides the scene
    /// objects it names. Every condition given must hold.
    /// </summary>
    public class TownStateData : ContentItem
    {
        public static readonly IReadOnlyCollection<string> StageLetters = NoticeData.Stages;

        public string Scene { get; set; }

        /// <summary>Why the place looks this way (for the reactivity map; draft).</summary>
        public string Why { get; set; }

        /// <summary>The story stages ("A" to "E") it shows in; empty for any.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Stages { get; set; } = new List<string>();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> AllFlags { get; set; } = new List<string>();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> AnyFlags { get; set; } = new List<string>();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> NotFlags { get; set; } = new List<string>();

        /// <summary>The party's day (1 is 3 Leaffall) it starts on, or 0.</summary>
        public int FromDay { get; set; }

        /// <summary>The last day it shows, or 0 for no end.</summary>
        public int ToDay { get; set; }

        /// <summary>Weekdays it shows on ("Marasday"); empty for every day.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Weekdays { get; set; } = new List<string>();

        /// <summary>The hour it starts (0 to 23), or null for all day.</summary>
        public int? FromHour { get; set; }

        /// <summary>The hour it ends (1 to 24; may wrap past midnight).</summary>
        public int? ToHour { get; set; }

        /// <summary>Props set out while it's on (built by the editor, like DD-7's set dressing).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<VignetteData> Vignettes { get; set; } = new List<VignetteData>();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<WearData> Wear { get; set; } = new List<WearData>();

        /// <summary>People standing about while it's on (figures from the character table, no words of their own).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<StatePersonData> People { get; set; } = new List<StatePersonData>();

        /// <summary>Scene objects (by name) hidden while it's on.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Hide { get; set; } = new List<string>();

        public override IEnumerable<ContentReference> References()
        {
            foreach (var reference in base.References())
            {
                yield return reference;
            }

            foreach (var flag in AllFlags.Concat(AnyFlags).Concat(NotFlags))
            {
                yield return new ContentReference("flags", flag, typeof(FlagData));
            }
        }

        public override IEnumerable<string> CheckFields() => CheckState();

        protected IEnumerable<string> CheckState()
        {
            if (string.IsNullOrWhiteSpace(Scene))
            {
                yield return "a town state needs a scene";
            }

            if (string.IsNullOrWhiteSpace(Why))
            {
                yield return "a town state needs a why";
            }

            foreach (var s in Stages.Where(s => !StageLetters.Contains(s)))
            {
                yield return $"stage \"{s}\": A to E";
            }

            if (FromHour is int from && (from < 0 || from > 23) || ToHour is int to && (to < 1 || to > 24) || (FromHour == null) != (ToHour == null))
            {
                yield return "fromHour (0-23) and toHour (1-24) go together";
            }

            if (Vignettes.Count == 0 && Wear.Count == 0 && People.Count == 0 && Hide.Count == 0)
            {
                yield return "a town state shows or hides something";
            }

            foreach (var v in Vignettes.Where(v => v.At == null || v.At.Count != 2 || v.Pieces.Count == 0
                || v.Pieces.Any(p => string.IsNullOrWhiteSpace(p.Model) || !p.Model.Contains("/") || p.Offset == null || p.Offset.Count != 2)))
            {
                yield return $"{v.Id}: at [x, z] and pieces with a model \"set/name\" and an offset [x, z]";
            }

            foreach (var w in Wear.Where(w => !DressingSetData.WearKinds.Contains(w.Kind) || w.At == null || w.At.Count != 2 || w.Size == null || w.Size.Count != 2))
            {
                yield return $"wear \"{w.Kind}\": kind must be {string.Join(", ", DressingSetData.WearKinds)}, with at [x, z] and size [w, l]";
            }

            foreach (var p in People.Where(p => string.IsNullOrWhiteSpace(p.Model) || p.At == null || p.At.Count != 2))
            {
                yield return $"person \"{p.Name}\": needs a model and at [x, z]";
            }
        }
    }

    public sealed class StatePersonData
    {
        /// <summary>The figure's name in the scene ("Blackwood man by the shacks").</summary>
        public string Name { get; set; }

        /// <summary>A character table slug ("blackwood-man-at-arms").</summary>
        public string Model { get; set; }

        /// <summary>A character table tint ("company-grey"), or null.</summary>
        public string Tint { get; set; }

        public List<float> At { get; set; }

        public float Yaw { get; set; }
    }
}
