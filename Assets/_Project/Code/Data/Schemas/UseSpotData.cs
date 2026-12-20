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

                if (spot.Seat != null && spot.Seat.Count != 3)
                {
                    yield return $"{spot.Id}: seat needs x, y and z.";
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

        /// <summary>
        /// QB-10: for a seat on furniture (bench, chair, stool, pew), the middle of where the body sits (x y z), so the
        /// sitter's hips are drawn over it; null for every other spot (and for steps, where the stand point is the seat).
        /// </summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<float> Seat { get; set; }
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

        /// <summary>FF-8: the small life layered over standing figures (looking about, hunching in rain, warming hands).</summary>
        public IdleLifeData Idle { get; set; } = new IdleLifeData();

        /// <summary>
        /// QB-7: places many people go at once (the tavern of an evening): each comer gets a seat or a patch of floor of
        /// their own, up to a cap; the rest go to the overflow place, or home.
        /// </summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<CrowdPlaceData> Gatherings { get; set; } = new List<CrowdPlaceData>();

        public CrowdPlaceData Gathering(string spot) => spot == null ? null : Gatherings.FirstOrDefault(g => g.Spot == spot);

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
                foreach (var clip in new[] { pose.Enter, pose.Idle, pose.Exit }.Concat(pose.Variants))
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

            foreach (var gathering in Gatherings)
            {
                if (string.IsNullOrWhiteSpace(gathering.Spot) || gathering.Cap < 1 || gathering.Reach <= 0f || gathering.Spacing < 0.5f)
                {
                    yield return $"animation: gathering \"{gathering.Spot}\" needs a spot, a cap of at least 1, a reach and a spacing of at least 0.5 m";
                }

                if (gathering.SeatKinds.Any(k => !UseKinds.All.Contains(k)))
                {
                    yield return $"animation: gathering {gathering.Spot} names an unknown seat kind";
                }

                if (gathering.Overflow == gathering.Spot && gathering.Spot != null)
                {
                    yield return $"animation: gathering {gathering.Spot} overflows into itself";
                }
            }
        }
    }

    /// <summary>
    /// QB-7: a place many people go at once (data, so its numbers can be tuned): the routine spot it is, how many it holds,
    /// how far round it people may sit or stand, how far apart they stand, which use spots count as its seats, and where
    /// the rest go when it's full.
    /// </summary>
    public sealed class CrowdPlaceData
    {
        /// <summary>The routine spot's id ("silverdell.lucky-strike").</summary>
        public string Spot { get; set; }

        /// <summary>The most people in it at once (seated and standing together).</summary>
        public int Cap { get; set; } = 12;

        /// <summary>Seats and standing room are found within this distance of the spot (meters).</summary>
        public float Reach { get; set; } = 4.5f;

        /// <summary>Standing people keep at least this far apart (meters), and this far from a seat.</summary>
        public float Spacing { get; set; } = 1.0f;

        /// <summary>The use spots that are its seats.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> SeatKinds { get; set; } = new List<string> { UseKinds.Bench, UseKinds.Chair, UseKinds.Stool, UseKinds.Fire };

        /// <summary>Where those who find it full go instead (another routine spot), or null: home.</summary>
        public string Overflow { get; set; }
    }

    /// <summary>
    /// FF-8: small movements laid over any standing figure's clip, so a crowd never stands stock still: the head turns
    /// to someone or something nearby, the weight shifts, shoulders hunch in rain, hands go out to a fire.
    /// </summary>
    public sealed class IdleLifeData
    {
        /// <summary>Only figures this near the camera's view point get the small life (meters).</summary>
        public float Range { get; set; } = 30f;

        /// <summary>Someone or something this near is worth a look (meters).</summary>
        public float LookRange { get; set; } = 6f;

        /// <summary>Seconds between choosing something new to look at (a random time in this range).</summary>
        public float LookEveryMin { get; set; } = 3f;

        public float LookEveryMax { get; set; } = 8f;

        /// <summary>The head turns at most this far from straight ahead (degrees).</summary>
        public float LookMaxYaw { get; set; } = 60f;

        /// <summary>Weight shift: how far the hips sway (meters) and how long one sway takes (seconds).</summary>
        public float SwayMeters { get; set; } = 0.015f;

        public float SwaySeconds { get; set; } = 6f;

        /// <summary>In full rain the back bends this far forward and the head drops this far (degrees).</summary>
        public float RainHunch { get; set; } = 10f;

        public float RainHeadDown { get; set; } = 8f;

        /// <summary>Within this distance of a fire a standing figure faces it and holds its hands out (meters).</summary>
        public float FireRange { get; set; } = 2.6f;

        /// <summary>Hands out to the fire: upper arms and forearms lift this far forward (degrees).</summary>
        public float FireUpperArm { get; set; } = 35f;

        public float FireForearm { get; set; } = 45f;

        /// <summary>How fast the small life blends in and out (per second).</summary>
        public float Blend { get; set; } = 2.5f;

        /// <summary>FF-8 footprints: how long a print takes to fade (seconds), how far apart (meters), and how many at most.</summary>
        public float PrintSeconds { get; set; } = 40f;

        public float PrintStep { get; set; } = 0.7f;

        public int MaxPrints { get; set; } = 160;

        /// <summary>Prints show once the ground is at least this wet (0 to 1) or frost lies.</summary>
        public float PrintWetness { get; set; } = 0.25f;

        /// <summary>QB-7: only figures this near the middle of the view turn their heads and eyes to look (meters).</summary>
        public float DetailRange { get; set; } = 16f;

        /// <summary>QB-7: one breath takes this long (seconds), and the chest rises this far with it (degrees).</summary>
        public float BreathSeconds { get; set; } = 4.5f;

        public float BreathDegrees { get; set; } = 1.4f;

        /// <summary>QB-7: each figure holds its head tilted its own way, up to this far (degrees).</summary>
        public float PostureDegrees { get; set; } = 3f;

        /// <summary>QB-7: seconds between a still figure's small fidgets (looking down, a stretch, a weight shift, a glance back).</summary>
        public float FidgetEveryMin { get; set; } = 9f;

        public float FidgetEveryMax { get; set; } = 22f;
    }

    public sealed class UsePoseData
    {
        public string Kind { get; set; }

        public string Enter { get; set; }

        public string Idle { get; set; }

        public string Exit { get; set; }

        /// <summary>What the activity there is called (for the journal and barks): "sitting", "at the anvil".</summary>
        public string Doing { get; set; }

        /// <summary>QB-7: seconds to blend from standing into the enter clip, and from the clip back to standing.</summary>
        public float EnterFade { get; set; } = 0.45f;

        public float ExitFade { get; set; } = 0.4f;

        /// <summary>QB-7: someone leaving waits this long at most for the exit clip (getting up) before they walk off.</summary>
        public float ExitSeconds { get; set; } = 1.6f;

        /// <summary>
        /// FF-A: other idle clips for variety (drinking, talking, laughing at a tavern table). Each body that uses a spot
        /// of this kind keeps one, picked by who they are and which spot; empty means always <see cref="Idle"/>.
        /// </summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Variants { get; set; } = new List<string>();

        /// <summary>The idle clip for one body at one spot (stable, so a sitter doesn't change clip each time they settle).</summary>
        public string IdleFor(string who, string spotId)
        {
            if (Variants == null || Variants.Count == 0)
            {
                return Idle;
            }

            unchecked
            {
                var hash = 17;
                foreach (var c in (who ?? string.Empty) + "|" + (spotId ?? string.Empty))
                {
                    hash = (hash * 31) + c;
                }

                return Variants[(hash & 0x7fffffff) % Variants.Count];
            }
        }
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
