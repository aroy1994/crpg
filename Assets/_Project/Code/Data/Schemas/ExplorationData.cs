using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// A place the party explores (M7): its scene, default light, and whether and how safely the party can rest there.
    /// </summary>
    public sealed class AreaData : ContentItem
    {
        /// <summary>The Unity scene name the area is in.</summary>
        public string Scene { get; set; }

        /// <summary>Light where no light zone or light source says otherwise: "bright", "dim" or "darkness".</summary>
        public string Light { get; set; } = Lights.Bright;

        public bool RestAllowed { get; set; } = true;

        /// <summary>
        /// Z-4: what the player is told when resting isn't allowed here, for a place where "it isn't safe" would read
        /// oddly (an infirmary full of the wounded). Empty: the usual line.
        /// </summary>
        public string RestRefusal { get; set; }

        /// <summary>Z-4 (D5): under the open sky, so its light follows the time of day (bright by day is dim by night).</summary>
        public bool Outdoors { get; set; }

        /// <summary>A town: the inquisitor's people notice a visible Mark here (M5 suspicion).</summary>
        public bool Town { get; set; }

        /// <summary>Chance (0–1) that a rest here is interrupted by one of <see cref="InterruptEncounters"/>.</summary>
        public double RestInterruptChance { get; set; }

        /// <summary>Encounters that can interrupt a rest (one is picked at random).</summary>
        public List<string> InterruptEncounters { get; set; } = new List<string>();

        /// <summary>Side content level range, for the 4-8 "dangerous for your level" warning when entering.</summary>
        public int? MinLevel { get; set; }

        public int? MaxLevel { get; set; }

        /// <summary>U-6: the area's music by day (audio.music.*), and from dusk to dawn if different. Empty is silence.</summary>
        public string Music { get; set; }

        public string MusicDusk { get; set; }

        /// <summary>U-6: the ambience loop under the music (audio.ambience.*).</summary>
        public string Ambience { get; set; }

        /// <summary>FF-9: the ambience at night (the soundscape settings' night hours), if different; empty keeps the day one.</summary>
        public string AmbienceNight { get; set; }

        /// <summary>FF-9: the music at night, if different from dusk's; it plays quieter (the soundscape settings).</summary>
        public string MusicNight { get; set; }

        /// <summary>
        /// BB-3: what the ground is, for footsteps: "stone", "wood" or "dirt" (dirt covers grass); DD-11 adds "mud", "straw", "cobble" and "mine". Empty:
        /// dirt under the open sky, stone under a roof.
        /// </summary>
        public string Surface { get; set; }

        /// <summary>
        /// EE-1: how the area takes part in free travel (where it is on the travel map, where travel arrives, and the
        /// story locks). Null: not a place the travel map knows.
        /// </summary>
        public AreaTravelData Travel { get; set; }

        /// <summary>QB-9 adds grass, gravel, water and leaves (found underfoot from the painted ground and the rivers).</summary>
        public static readonly IReadOnlyCollection<string> Surfaces = new[] { "stone", "wood", "dirt", "mud", "straw", "cobble", "mine", "grass", "gravel", "water", "leaves" };

        public override IEnumerable<string> CheckFields()
        {
            if (!string.IsNullOrEmpty(Surface) && !Surfaces.Contains(Surface))
            {
                yield return $"surface \"{Surface}\" must be one of {string.Join(", ", Surfaces)}";
            }

            if (!Lights.All.Contains(Light))
            {
                yield return $"light \"{Light}\" must be bright, dim or darkness";
            }

            if (RestInterruptChance < 0 || RestInterruptChance > 1)
            {
                yield return "restInterruptChance must be between 0 and 1";
            }

            if (RestInterruptChance > 0 && InterruptEncounters.Count == 0)
            {
                yield return "a rest interrupt chance needs at least one interruptEncounters entry";
            }

            if (MinLevel.HasValue && MaxLevel.HasValue && MaxLevel < MinLevel)
            {
                yield return "maxLevel must be at least minLevel";
            }

            if (Travel != null)
            {
                foreach (var problem in Travel.Check())
                {
                    yield return "travel: " + problem;
                }
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var id in InterruptEncounters)
            {
                yield return new ContentReference("interruptEncounters", id, typeof(EncounterData));
            }

            if (Travel != null)
            {
                foreach (var id in Travel.VisitedFlags.Concat(new[] { Travel.OpenFlag, Travel.ClosedFlag }).Where(id => !string.IsNullOrEmpty(id)))
                {
                    yield return new ContentReference("travel", id, typeof(FlagData));
                }
            }

            foreach (var (field, id) in new[] { ("music", Music), ("musicDusk", MusicDusk), ("ambience", Ambience), ("ambienceNight", AmbienceNight), ("musicNight", MusicNight) })
            {
                if (!string.IsNullOrEmpty(id))
                {
                    yield return new ContentReference(field, id, typeof(AudioCueData));
                }
            }
        }
    }

    /// <summary>
    /// EE-1: an area's part in free travel. Every lock is data here, never code: an area can be closed for good (the
    /// opening's one-time prologue), closed once a flag is set, or not yet open until a flag is set.
    /// </summary>
    public sealed class AreaTravelData
    {
        /// <summary>The atlas place (atlas.world places[].id) the area's marker stands on. Areas can share a place.</summary>
        public string Place { get; set; }

        /// <summary>False: the area is known to the travel map (for the distance from it) but isn't a destination.</summary>
        public bool Destination { get; set; } = true;

        /// <summary>The spawn point in the area's scene where travel arrives.</summary>
        public string Spawn { get; set; }

        /// <summary>
        /// Minutes below (or beyond) the place's marker, such as down the mine: travel between two areas at the same
        /// place takes the difference, and from elsewhere it adds this.
        /// </summary>
        public int DepthMinutes { get; set; }

        /// <summary>Old saves (from before visited areas were saved) count the area as visited if any of these is set.</summary>
        public List<string> VisitedFlags { get; set; } = new List<string>();

        /// <summary>Not open to travel until this flag is set (empty: open once visited).</summary>
        public string OpenFlag { get; set; }

        /// <summary>Shown while <see cref="OpenFlag"/> isn't set.</summary>
        public string OpenReason { get; set; }

        /// <summary>Never a travel destination (a one-time place such as the prologue).</summary>
        public bool Closed { get; set; }

        /// <summary>Closed to travel once this flag is set (empty: never).</summary>
        public string ClosedFlag { get; set; }

        /// <summary>Shown when the area is closed.</summary>
        public string ClosedReason { get; set; }

        public IEnumerable<string> Check()
        {
            if (string.IsNullOrEmpty(Place))
            {
                yield return "place is required";
            }

            if (Destination && !Closed && string.IsNullOrEmpty(Spawn))
            {
                yield return "a destination needs a spawn";
            }

            if (DepthMinutes < 0)
            {
                yield return "depthMinutes can't be negative";
            }

            if (!string.IsNullOrEmpty(OpenFlag) && string.IsNullOrEmpty(OpenReason))
            {
                yield return "openFlag needs an openReason";
            }

            if ((Closed || !string.IsNullOrEmpty(ClosedFlag)) && string.IsNullOrEmpty(ClosedReason))
            {
                yield return "a closed area needs a closedReason";
            }
        }
    }

    public static class Lights
    {
        public const string Bright = "bright";
        public const string Dim = "dim";
        public const string Darkness = "darkness";

        public static readonly IReadOnlyCollection<string> All = new[] { Bright, Dim, Darkness };
    }

    /// <summary>
    /// A simple hazard (GM Core): how hard it is to notice and to disable, what sets it off and what it does. Complex
    /// hazards (with their own turns) aren't supported yet.
    /// </summary>
    public sealed class TrapData : ContentItem
    {
        public int Level { get; set; }

        /// <summary>The Perception DC to notice it (its Stealth DC).</summary>
        public int StealthDc { get; set; }

        /// <summary>Proficiency needed to notice it at all: "untrained" (anyone) or "trained" and up.</summary>
        public string NoticeProficiency { get; set; } = "untrained";

        public string DisableSkill { get; set; } = "skill.thievery";

        public int DisableDc { get; set; }

        public string DisableProficiency { get; set; } = "untrained";

        /// <summary>What sets it off, in words ("a creature steps on the trapdoor").</summary>
        [JsonProperty(Required = Required.Always)]
        public string Trigger { get; set; }

        /// <summary>"enter" (stepping on it) or "interact" (touching the thing it guards).</summary>
        public string TriggerKind { get; set; } = TriggerEnter;

        /// <summary>A Strike against the triggering creature's AC; null for effects without an attack roll.</summary>
        public int? AttackBonus { get; set; }

        /// <summary>A save the triggering creature makes instead ("fortitude", "reflex", "will"); null for none.</summary>
        public string Save { get; set; }

        public int SaveDc { get; set; }

        /// <summary>Damage dice ("2d6+6") or a fixed amount ("10").</summary>
        [JsonProperty(Required = Required.Always)]
        public string Damage { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string DamageType { get; set; }

        /// <summary>A condition the victim gets when the trap hits (optional), with its value.</summary>
        public string ConditionId { get; set; }

        public int ConditionValue { get; set; } = 1;

        /// <summary>An affliction a hit (or failed save) exposes the victim to, like a poisoned needle's poison (optional).</summary>
        public string Affliction { get; set; }

        /// <summary>Parts of the effect the engine doesn't apply yet (poisons...).</summary>
        public bool NeedsEngineSupport { get; set; }

        public const string TriggerEnter = "enter";
        public const string TriggerInteract = "interact";

        public static readonly IReadOnlyCollection<string> Proficiencies = new[] { "untrained", "trained", "expert", "master", "legendary" };

        public override IEnumerable<string> CheckFields()
        {
            if (StealthDc <= 0 || DisableDc <= 0)
            {
                yield return "stealthDc and disableDc must be above 0";
            }

            if (!Proficiencies.Contains(NoticeProficiency) || !Proficiencies.Contains(DisableProficiency))
            {
                yield return "noticeProficiency and disableProficiency must be untrained, trained, expert, master or legendary";
            }

            if (!Known.IsSkill(DisableSkill))
            {
                yield return $"disableSkill \"{DisableSkill}\" is not a skill";
            }

            if (TriggerKind != TriggerEnter && TriggerKind != TriggerInteract)
            {
                yield return "triggerKind must be enter or interact";
            }

            if (AttackBonus.HasValue && Save != null)
            {
                yield return "a trap has an attack or a save, not both";
            }

            if (Save != null && (!new[] { "fortitude", "reflex", "will" }.Contains(Save) || SaveDc <= 0))
            {
                yield return "save must be fortitude, reflex or will, with a saveDc";
            }

            if (!Known.IsDice(Damage) && !int.TryParse(Damage, out _))
            {
                yield return $"damage \"{Damage}\" is not dice or a number";
            }

            if (!Known.IsDamageType(DamageType))
            {
                yield return $"unknown damageType \"{DamageType}\"";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            if (ConditionId != null)
            {
                yield return new ContentReference("conditionId", ConditionId, typeof(ConditionData));
            }

            if (Affliction != null)
            {
                yield return new ContentReference("affliction", Affliction, typeof(AfflictionData));
            }
        }
    }

    /// <summary>Exploration numbers (M7): lock grades (Player Core) and the supplies switch.</summary>
    public sealed class ExplorationSettingsData
    {
        public List<LockGradeData> Locks { get; set; } = new List<LockGradeData>();

        /// <summary>Resting uses up rations and supplies. Off: the PM default is no supplies.</summary>
        public bool UseSupplies { get; set; }

        /// <summary>Items that count as thieves' tools for Pick a Lock.</summary>
        public List<string> LockpickItems { get; set; } = new List<string>();

        /// <summary>For each thieves' toolkit, the replacement picks that fix it when its picks break (Player Core).</summary>
        public Dictionary<string, string> ReplacementPicks { get; set; } = new Dictionary<string, string>();

        /// <summary>Repair toolkits: needed to Repair broken picks with Crafting.</summary>
        public List<string> RepairItems { get; set; } = new List<string>();

        /// <summary>Crafting DC to Repair broken picks: the DC to Craft a thieves' toolkit (level 0).</summary>
        public int PicksRepairDc { get; set; } = 14;

        /// <summary>How long a Repair takes (Player Core: 10 minutes).</summary>
        public int RepairMinutes { get; set; } = 10;

        /// <summary>Items that count as a crowbar for Force Open (no −2 penalty).</summary>
        public List<string> CrowbarItems { get; set; } = new List<string>();

        /// <summary>How close (feet) a searching character must come to a hidden thing for the secret check.</summary>
        public int SearchRangeFeet { get; set; } = 30;

        /// <summary>
        /// V-1: game minutes that pass per real minute while exploring (not in fights, conversations or menus), so the
        /// town's day goes round. 0 stops the clock between rests and story events.
        /// </summary>
        public double ClockMinutesPerRealMinute { get; set; } = 6;

        /// <summary>
        /// Z-4 (D5): an outdoor area that is bright by day counts as dim light at night (a moonlit night, Player Core),
        /// so the area box shows the true light. Off: night is only a look, and the rules' light never changes.
        /// </summary>
        public bool NightIsDim { get; set; } = true;
    }

    public sealed class LockGradeData
    {
        [JsonProperty(Required = Required.Always)]
        public string Grade { get; set; }

        /// <summary>Thievery DC to Pick it (also used for Force Open, which has no DC of its own in the rules).</summary>
        public int Dc { get; set; }

        /// <summary>Pick a Lock successes needed to open it.</summary>
        public int Successes { get; set; }
    }
}
