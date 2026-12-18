using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// FF-A: the places in one scene where a body can sit, lean, lie, kneel, warm up or work: a bench, a chair, a bed,
    /// a fire, an anvil, a rail, a well, a grave. The editor finds them by the furniture in the scene and writes this
    /// file; the scene builder puts each in place (like world objects); townsfolk (and later the party) use them.
    /// </summary>
    public sealed class UseSpotSetData : ContentItem
    {
        public string Scene { get; set; }

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<UseSpotData> Spots { get; set; } = new List<UseSpotData>();

        public override IEnumerable<ContentReference> References() =>
            base.References().Concat(Spots.Where(s => s.User != null && s.User.StartsWith("person."))
                .Select(s => new ContentReference(s.Id + " user", s.User, typeof(PersonData))));

        public override IEnumerable<string> CheckFields()
        {
            if (string.IsNullOrWhiteSpace(Scene))
            {
                yield return "Scene: needed.";
            }

            foreach (var spot in Spots)
            {
                if (string.IsNullOrWhiteSpace(spot.Id) || !spot.Id.StartsWith("use."))
                {
                    yield return $"\"{spot.Id}\": a use spot id starts with \"use.\".";
                }

                if (!UseKinds.All.Contains(spot.Kind))
                {
                    yield return $"{spot.Id}: kind \"{spot.Kind}\" must be one of {string.Join(", ", UseKinds.All)}.";
                }

                if (spot.At == null || spot.At.Count != 3)
                {
                    yield return $"{spot.Id}: at needs x, y and z.";
                }

                if (spot.User != UseSpotData.Anyone && spot.User != UseSpotData.Party && (spot.User == null || !spot.User.StartsWith("person.")))
                {
                    yield return $"{spot.Id}: user must be \"anyone\", \"party\" or a person id.";
                }
            }

            foreach (var twice in Spots.GroupBy(s => s.Id).Where(g => g.Count() > 1))
            {
                yield return $"{twice.Key}: the same id twice.";
            }
        }
    }

    public sealed class UseSpotData
    {
        public const string Anyone = "anyone";
        public const string Party = "party";

        /// <summary>Permanent: "use.&lt;scene&gt;.&lt;kind&gt;-&lt;n&gt;".</summary>
        public string Id { get; set; }

        /// <summary>One of <see cref="UseKinds.All"/>.</summary>
        public string Kind { get; set; }

        /// <summary>Where the body stands (on the ground, x y z).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<float> At { get; set; } = new List<float>();

        /// <summary>The way the body faces, in degrees round from north.</summary>
        public float Yaw { get; set; }

        /// <summary>"anyone", "party" or a person id (the smith's anvil, a family's bed).</summary>
        public string User { get; set; } = Anyone;

        /// <summary>The furniture it was found on (for the owner's checks).</summary>
        public string From { get; set; }
    }

    /// <summary>The kinds of use spot, and what each lets a body do.</summary>
    public static class UseKinds
    {
        public const string Bench = "bench";
        public const string Chair = "chair";
        public const string Stool = "stool";
        public const string Pew = "pew";
        public const string Bed = "bed";
        public const string Bedroll = "bedroll";
        public const string Fire = "fire";
        public const string Anvil = "anvil";
        public const string Rail = "rail";
        public const string Well = "well";
        public const string Workbench = "workbench";
        public const string WashingStone = "washing-stone";
        public const string Grave = "grave";
        public const string Altar = "altar";
        public const string Steps = "steps";

        public static readonly IReadOnlyCollection<string> All = new[]
        {
            Bench, Chair, Stool, Pew, Bed, Bedroll, Fire, Anvil, Rail, Well, Workbench, WashingStone, Grave, Altar, Steps,
        };

        /// <summary>Seats: the body faces away from the furniture.</summary>
        public static readonly IReadOnlyCollection<string> Seats = new[] { Bench, Chair, Stool, Pew, Steps };
    }

    /// <summary>
    /// FF-A: the clips a body plays at each kind of use spot (enter, idle, exit), and every clip in the life list with
    /// the Mixamo words it's found by, its Animator state once imported, and the clip it borrows until then.
    /// </summary>
    public sealed class AnimationLifeData
    {
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<UsePoseData> Poses { get; set; } = new List<UsePoseData>();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<LifeClipData> Clips { get; set; } = new List<LifeClipData>();

        /// <summary>Townsfolk this far from the party (meters) stand idle instead of playing their spot's clips.</summary>
        public float FullAnimationRange { get; set; } = 40f;

        /// <summary>How far from their place a townsperson looks for a free spot to use (meters).</summary>
        public float SpotSearchRange { get; set; } = 6f;

        /// <summary>Seconds to turn and settle into a spot (no snapping).</summary>
        public float SettleSeconds { get; set; } = 0.6f;

        public UsePoseData Pose(string kind) => Poses.FirstOrDefault(p => p.Kind == kind);

        public LifeClipData Clip(string id) => Clips.FirstOrDefault(c => c.Id == id);

        public IEnumerable<string> Check()
        {
            foreach (var kind in UseKinds.All.Where(k => Pose(k) == null))
            {
                yield return $"animation: no pose for use spot kind {kind}";
            }

            foreach (var pose in Poses)
            {
                foreach (var clip in new[] { pose.Enter, pose.Idle, pose.Exit })
                {
                    if (string.IsNullOrEmpty(clip) || Clip(clip) == null)
                    {
                        yield return $"animation: {pose.Kind} needs a known clip, not \"{clip}\"";
                    }
                }
            }

            foreach (var clip in Clips.Where(c => string.IsNullOrEmpty(c.State) && string.IsNullOrEmpty(c.StandIn)))
            {
                yield return $"animation: {clip.Id} has neither a state nor a stand-in";
            }

            foreach (var twice in Clips.GroupBy(c => c.Id).Where(g => g.Count() > 1))
            {
                yield return $"animation: clip {twice.Key} twice";
            }
        }
    }

    public sealed class UsePoseData
    {
        public string Kind { get; set; }

        public string Enter { get; set; }

        public string Idle { get; set; }

        public string Exit { get; set; }

        /// <summary>What the activity there is called (for the journal and barks): "sitting", "at the anvil".</summary>
        public string Doing { get; set; }
    }

    public sealed class LifeClipData
    {
        /// <summary>"sit.chair.down", "work.hammer" ...</summary>
        public string Id { get; set; }

        /// <summary>The spec's group: sit, sleep, lean, work, carry, social, small, party, children.</summary>
        public string Group { get; set; }

        /// <summary>The Mixamo search words.</summary>
        public string Mixamo { get; set; }

        /// <summary>The Animator state once the clip is imported (empty until then).</summary>
        public string State { get; set; }

        /// <summary>
        /// Until then, what plays: "kneel", "pray", "talk", "idle" or "strike" (the old overhead swing). A stand-in is a
        /// stand-in: FF-17 wires the real clip.
        /// </summary>
        public string StandIn { get; set; }
    }
}
