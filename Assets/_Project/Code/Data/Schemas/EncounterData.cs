using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Encounters;
using Newtonsoft.Json;
using EncounterThreat = Crpg.Rules.Encounters.Threat;

namespace Crpg.Data
{
    /// <summary>
    /// A fight as content (4-8): which creatures, how hard it's meant to be, and whether it grows with the party.
    /// A scaled encounter is rebalanced for the party's level (inside its range) when the scene builds it.
    /// </summary>
    public sealed class EncounterData : ContentItem
    {
        public const string Fixed = "fixed";
        public const string Scaled = "scaled";

        public List<EncounterCreatureData> Creatures { get; set; } = new List<EncounterCreatureData>();

        /// <summary>Creatures scaling may add, or take away if they're in the roster. Empty: only elite/weak.</summary>
        public List<string> AllowedExtras { get; set; } = new List<string>();

        /// <summary>"fixed" (never changes) or "scaled" (rebalanced between minLevel and maxLevel).</summary>
        [JsonProperty(Required = Required.Always)]
        public string LevelType { get; set; }

        /// <summary>The party level the roster is built for (fixed encounters), or the lowest level it's meant for.</summary>
        public int MinLevel { get; set; } = 1;

        /// <summary>Scaled encounters never grow past this party level.</summary>
        public int MaxLevel { get; set; } = 1;

        /// <summary>T-5: a story flag set when the party wins this fight (story triggers and Yarn read it), or null.</summary>
        public string VictoryFlag { get; set; }

        /// <summary>trivial, low, moderate, severe or extreme.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Threat { get; set; }

        /// <summary>
        /// Guideline kind for writers: story (moderate), boss (severe), side (low–moderate), filler (trivial). Optional.
        /// </summary>
        public string Kind { get; set; }

        /// <summary>Bool story flags that must all be set for the encounter to happen.</summary>
        public List<string> RequiresFlags { get; set; } = new List<string>();

        /// <summary>Bool story flags that must all be unset for the encounter to happen (e.g. "already cleared").</summary>
        public List<string> RequiresNotFlags { get; set; } = new List<string>();

        /// <summary>
        /// H-9 (owner): whether its creatures may Take Cover in the fight (the enemy brain's move when another Strike
        /// has poor odds). The opening's tutorial rats don't: rules-correct by the rubble, but a slog for a lone hero.
        /// </summary>
        public bool TakesCover { get; set; } = true;

        /// <summary>GG-2: what its creatures do before a fight (patrols, a watch, meals, sleep). Null: they stand where placed.</summary>
        public EncounterRoutineData Routine { get; set; }

        public static readonly IReadOnlyCollection<string> Kinds = new[] { "story", "boss", "side", "filler" };

        public static readonly IReadOnlyCollection<string> Placements = new[] { "front", "back", "flank", "any" };

        [JsonIgnore]
        public bool IsScaled => LevelType == Scaled;

        [JsonIgnore]
        public EncounterThreat ThreatLevel => ParseThreat(Threat);

        public static bool TryParseThreat(string text, out EncounterThreat threat)
        {
            foreach (EncounterThreat t in System.Enum.GetValues(typeof(EncounterThreat)))
            {
                if (t.ToString().ToLowerInvariant() == text)
                {
                    threat = t;
                    return true;
                }
            }

            threat = EncounterThreat.Moderate;
            return false;
        }

        private static EncounterThreat ParseThreat(string text) => TryParseThreat(text, out var threat) ? threat : EncounterThreat.Moderate;

        public override IEnumerable<string> CheckFields()
        {
            foreach (var problem in Routine?.Check() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            if (LevelType != Fixed && LevelType != Scaled)
            {
                yield return $"levelType \"{LevelType}\" must be fixed or scaled";
            }

            if (!TryParseThreat(Threat, out _))
            {
                yield return $"threat \"{Threat}\" must be trivial, low, moderate, severe or extreme";
            }

            if (Kind != null && !Kinds.Contains(Kind))
            {
                yield return $"kind \"{Kind}\" must be story, boss, side or filler";
            }

            if (Creatures.Count == 0)
            {
                yield return "an encounter needs at least one creature";
            }

            if (MinLevel < -1 || MaxLevel < MinLevel)
            {
                yield return "minLevel must be at least -1 and maxLevel at least minLevel";
            }

            foreach (var c in Creatures)
            {
                if (c.Count < 1)
                {
                    yield return $"creature \"{c.CreatureId}\": count must be at least 1";
                }

                if (c.Placement != null && !Placements.Contains(c.Placement))
                {
                    yield return $"creature \"{c.CreatureId}\": placement \"{c.Placement}\" must be front, back, flank or any";
                }

                if (c.Adjustment != null && c.Adjustment != EncounterCreatureData.Weak && c.Adjustment != EncounterCreatureData.Elite)
                {
                    yield return $"creature \"{c.CreatureId}\": adjustment \"{c.Adjustment}\" must be weak or elite";
                }

                if (c.Side != null && !EncounterSides.All.Contains(c.Side))
                {
                    yield return $"creature \"{c.CreatureId}\": side \"{c.Side}\" must be enemy, ally or neutral";
                }
            }

            if (Creatures.Count > 0 && !Creatures.Any(c => c.IsEnemy))
            {
                yield return "an encounter needs at least one enemy";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var c in Creatures)
            {
                yield return new ContentReference("creatures", c.CreatureId, typeof(CreatureData));
            }

            foreach (var id in AllowedExtras)
            {
                yield return new ContentReference("allowedExtras", id, typeof(CreatureData));
            }

            foreach (var id in RequiresFlags.Concat(RequiresNotFlags))
            {
                yield return new ContentReference("requiresFlags", id, typeof(FlagData));
            }
        }
    }

    public sealed class EncounterCreatureData
    {
        [JsonProperty(Required = Required.Always)]
        public string CreatureId { get; set; }

        public int Count { get; set; } = 1;

        /// <summary>A hint for scene placement: front, back, flank or any.</summary>
        public string Placement { get; set; }

        /// <summary>
        /// B-1: enemy (the default), ally (fights beside the party on its own AI turns) or neutral (stays out of the
        /// fight). Only enemies count toward the XP budget and give XP.
        /// </summary>
        public string Side { get; set; } = EncounterSides.Enemy;

        /// <summary>
        /// BB-2: "weak" or "elite" (Monster Core adjustments) for a creature written into the fight that way; empty
        /// for the stat block as it is. Scaling and the difficulty setting still move it from there.
        /// </summary>
        public string Adjustment { get; set; }

        public const string Weak = "weak";
        public const string Elite = "elite";

        [JsonIgnore]
        public bool IsEnemy => Side == null || Side == EncounterSides.Enemy;
    }

    /// <summary>The sides a creature in an encounter can be on (B-1).</summary>
    public static class EncounterSides
    {
        public const string Enemy = "enemy";
        public const string Ally = "ally";
        public const string Neutral = "neutral";

        public static readonly IReadOnlyCollection<string> All = new[] { Enemy, Ally, Neutral };
    }
}
