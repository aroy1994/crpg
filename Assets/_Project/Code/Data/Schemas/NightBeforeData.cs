using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// BB-2: one thing a story rule can ask of the game so far: a bool flag (set, or with <see cref="Not"/> unset), an
    /// int flag of at least <see cref="AtLeast"/>, or a standing at a word or better ("Friendly"). Exactly one of
    /// <see cref="Flag"/>, <see cref="IntFlag"/> and <see cref="Standing"/> is given.
    /// </summary>
    public sealed class StoryConditionData
    {
        /// <summary>A bool flag that must be set (or unset, with <see cref="Not"/>).</summary>
        public string Flag { get; set; }

        public bool Not { get; set; }

        /// <summary>An int flag that must be at least <see cref="AtLeast"/>.</summary>
        public string IntFlag { get; set; }

        public int AtLeast { get; set; } = 1;

        /// <summary>A faction or individual whose standing must be <see cref="Word"/> or better.</summary>
        public string Standing { get; set; }

        /// <summary>A reputation word from the standing settings ("Friendly").</summary>
        public string Word { get; set; }

        [JsonIgnore]
        public bool IsWellFormed =>
            (Checks.IsBlank(Flag) ? 0 : 1) + (Checks.IsBlank(IntFlag) ? 0 : 1) + (Checks.IsBlank(Standing) ? 0 : 1) == 1
            && (Checks.IsBlank(Standing) || !Checks.IsBlank(Word));
    }

    /// <summary>
    /// BB-2, "The Night Before" (settings.night-before): Captain Harrow's raid on the evidence and the witnesses the
    /// night before the council. Who leads it, who stands with the party if earned, who and what the raiders are after
    /// and how each is lost. The fight's creatures and their numbers are the encounter's; this says which of them turn up.
    /// </summary>
    public sealed class NightBeforeSettingsData
    {
        [JsonProperty(Required = Required.Always)]
        public string EncounterId { get; set; }

        /// <summary>The Yarn node played when the night comes.</summary>
        [JsonProperty(Required = Required.Always)]
        public string StartNode { get; set; }

        /// <summary>Bool flags that must all be set before the night can come (the council is called).</summary>
        public List<string> RequiresFlags { get; set; } = new List<string>();

        /// <summary>Bool flags that must all be unset (the council hasn't begun).</summary>
        public List<string> RequiresNotFlags { get; set; } = new List<string>();

        /// <summary>The areas where a rest counts as a rest in Silverdell (empty: anywhere).</summary>
        public List<string> Areas { get; set; } = new List<string>();

        /// <summary>The hour (0–23) the clock is moved on to if the rest didn't end at night.</summary>
        public int NightHour { get; set; } = 1;

        /// <summary>The raid's captain. He can't be killed in this fight: at 0 Hit Points he is driven off instead.</summary>
        [JsonProperty(Required = Required.Always)]
        public string LeaderId { get; set; }

        /// <summary>If any of these holds the captain can't come (C1 already dealt with him); <see cref="StandInId"/> leads.</summary>
        public List<StoryConditionData> LeaderGoneIfAny { get; set; } = new List<StoryConditionData>();

        /// <summary>Who leads the raid when the captain can't. He escapes the same way.</summary>
        public string StandInId { get; set; }

        /// <summary>The raiders (creature IDs) who go for the witnesses and the chest when nobody guards them.</summary>
        public List<string> SnatcherIds { get; set; } = new List<string>();

        /// <summary>
        /// Raiders (creature IDs, in order) who stay away because of the party's allies: the first for the first ally
        /// group that comes, the second for the second, and no more after the list ends.
        /// </summary>
        public List<string> WithdrawnPerAllyGroup { get; set; } = new List<string>();

        public List<NightBeforeAllyGroupData> AllyGroups { get; set; } = new List<NightBeforeAllyGroupData>();

        /// <summary>The witnesses and the evidence chest.</summary>
        public List<NightBeforeTargetData> Targets { get; set; } = new List<NightBeforeTargetData>();

        /// <summary>A raider this close (feet, centre to centre) to a target at the end of its turn can take it.</summary>
        public float TakeFeet { get; set; } = 8f;

        /// <summary>A target with a standing party member or ally this close (feet) can't be taken.</summary>
        public float GuardFeet { get; set; } = 10f;

        /// <summary>The companion who speaks when she sees the captain, and what she says (once, at the fight's start).</summary>
        public string BarkCompanionId { get; set; }

        public string BarkLine { get; set; }

        /// <summary>What the party is told when the fight starts: how the witnesses are kept.</summary>
        public string RuleLine { get; set; }

        public IEnumerable<string> Check()
        {
            if (Checks.IsBlank(EncounterId) || Checks.IsBlank(StartNode) || Checks.IsBlank(LeaderId))
            {
                yield return "nightBefore needs an encounterId, a startNode and a leaderId";
            }

            if (NightHour < 0 || NightHour > 23)
            {
                yield return "nightBefore.nightHour must be 0 to 23";
            }

            if (TakeFeet <= 0f || GuardFeet <= 0f)
            {
                yield return "nightBefore needs takeFeet and guardFeet above 0";
            }

            if (LeaderGoneIfAny.Count > 0 && Checks.IsBlank(StandInId))
            {
                yield return "nightBefore.leaderGoneIfAny needs a standInId to lead instead";
            }

            if (AllyGroups.Any(g => g == null || Checks.IsBlank(g.Id) || Checks.IsBlank(g.Name) || Checks.IsBlank(g.PresentFlag) || g.Creatures.Count == 0 || g.EarnedByAny.Count == 0))
            {
                yield return "every nightBefore ally group needs an id, a name, a presentFlag, creatures and at least one earnedByAny condition";
            }

            if (Targets.Any(t => t == null || Checks.IsBlank(t.Id) || Checks.IsBlank(t.Name) || Checks.IsBlank(t.LostFlag) || (t.Kind != NightBeforeTargetData.Witness && t.Kind != NightBeforeTargetData.Chest)))
            {
                yield return "every nightBefore target needs an id, a name, a lostFlag and a kind of witness or chest";
            }

            foreach (var problem in Checks.Duplicates(AllyGroups.Where(g => g != null).Select(g => g.Id).Concat(Targets.Where(t => t != null).Select(t => t.Id)), "nightBefore id"))
            {
                yield return problem;
            }

            if (Conditions().Any(c => c == null || !c.IsWellFormed))
            {
                yield return "every nightBefore condition needs exactly one of flag, intFlag or standing (a standing needs a word)";
            }
        }

        public IEnumerable<StoryConditionData> Conditions() =>
            LeaderGoneIfAny
                .Concat(AllyGroups.Where(g => g != null).SelectMany(g => g.EarnedByAny))
                .Concat(Targets.Where(t => t != null).SelectMany(t => t.PresentIfAny.Concat(t.ProofIfAny)));

        public IEnumerable<ContentReference> References()
        {
            yield return new ContentReference("nightBefore.encounterId", EncounterId, typeof(EncounterData));
            yield return new ContentReference("nightBefore.leaderId", LeaderId, typeof(CreatureData));
            if (StandInId != null)
            {
                yield return new ContentReference("nightBefore.standInId", StandInId, typeof(CreatureData));
            }

            if (BarkCompanionId != null)
            {
                yield return new ContentReference("nightBefore.barkCompanionId", BarkCompanionId, typeof(CompanionData));
            }

            foreach (var flag in RequiresFlags.Concat(RequiresNotFlags))
            {
                yield return new ContentReference("nightBefore.requiresFlags", flag, typeof(FlagData));
            }

            foreach (var area in Areas)
            {
                yield return new ContentReference("nightBefore.areas", area, typeof(AreaData));
            }

            foreach (var creature in SnatcherIds.Concat(WithdrawnPerAllyGroup).Concat(AllyGroups.Where(g => g != null).SelectMany(g => g.Creatures)))
            {
                yield return new ContentReference("nightBefore.creatures", creature, typeof(CreatureData));
            }

            foreach (var group in AllyGroups.Where(g => g?.PresentFlag != null))
            {
                yield return new ContentReference("nightBefore.allyGroups.presentFlag", group.PresentFlag, typeof(FlagData));
            }

            foreach (var target in Targets.Where(t => t != null))
            {
                if (target.LostFlag != null)
                {
                    yield return new ContentReference("nightBefore.targets.lostFlag", target.LostFlag, typeof(FlagData));
                }

                if (target.WaitingCompanionId != null)
                {
                    yield return new ContentReference("nightBefore.targets.waitingCompanionId", target.WaitingCompanionId, typeof(CompanionData));
                }
            }

            foreach (var condition in Conditions().Where(c => c != null))
            {
                if (!Checks.IsBlank(condition.Flag))
                {
                    yield return new ContentReference("nightBefore.condition.flag", condition.Flag, typeof(FlagData));
                }

                if (!Checks.IsBlank(condition.IntFlag))
                {
                    yield return new ContentReference("nightBefore.condition.intFlag", condition.IntFlag, typeof(FlagData));
                }
            }
        }
    }

    /// <summary>People who stand with the party on the night, if the player earned it (side ally, AI-run, no XP).</summary>
    public sealed class NightBeforeAllyGroupData
    {
        [JsonProperty(Required = Required.Always)]
        public string Id { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }

        /// <summary>The group's creatures in the encounter (creature IDs; a creature listed twice comes twice).</summary>
        public List<string> Creatures { get; set; } = new List<string>();

        /// <summary>The group comes if any one of these holds.</summary>
        public List<StoryConditionData> EarnedByAny { get; set; } = new List<StoryConditionData>();

        /// <summary>The bool flag set when the group came (scripts and later chapters read it).</summary>
        [JsonProperty(Required = Required.Always)]
        public string PresentFlag { get; set; }
    }

    /// <summary>Something the raiders came for: a witness, or the evidence chest.</summary>
    public sealed class NightBeforeTargetData
    {
        public const string Witness = "witness";
        public const string Chest = "chest";

        [JsonProperty(Required = Required.Always)]
        public string Id { get; set; }

        /// <summary>The name in the fight's log ("Jem Tarrow", "the evidence chest").</summary>
        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Kind { get; set; }

        /// <summary>It stands in the fight if any one of these holds (empty: always).</summary>
        public List<StoryConditionData> PresentIfAny { get; set; } = new List<StoryConditionData>();

        /// <summary>
        /// A companion who is this witness: they stand here only while they wait at camp (in the party they fight, and
        /// can't be taken).
        /// </summary>
        public string WaitingCompanionId { get; set; }

        /// <summary>The bool flag set when the raiders take it.</summary>
        [JsonProperty(Required = Required.Always)]
        public string LostFlag { get; set; }

        /// <summary>
        /// Its loss costs one point of proof strength while any one of these holds (empty: the same as
        /// <see cref="PresentIfAny"/>). The chest is always there, but only Penn's ledger in it is a point of proof.
        /// </summary>
        public List<StoryConditionData> ProofIfAny { get; set; } = new List<StoryConditionData>();

        [JsonIgnore]
        public bool IsWitness => Kind == Witness;
    }
}
