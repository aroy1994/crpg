using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// FF-15: a day in the town's calendar: market day (Wendelsday), the burying, a dice night, a Grey Company drill, a
    /// Compact moot, a wedding feast (a village celebration only), Wendel's Day. It is a town state (its days, hours,
    /// flags and dressing) that also moves people (gatherings), changes the music near it, cheapens food, lets its
    /// barks be said (bark sets that require <see cref="OnFlag"/>) and may bring a pickpocket.
    /// </summary>
    public sealed class TownEventData : TownStateData
    {
        /// <summary>A bool flag the game keeps set while the event is on (bark sets and Yarn can ask it).</summary>
        public string OnFlag { get; set; }

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<GatheringData> Gatherings { get; set; } = new List<GatheringData>();

        /// <summary>The music cue near the event (null: the area's own).</summary>
        public string Music { get; set; }

        /// <summary>The areas where its music plays; empty for the whole scene.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> MusicAreas { get; set; } = new List<string>();

        /// <summary>Food prices while it's on (1 for unchanged; 0.8 is a fifth off).</summary>
        public double FoodPrice { get; set; } = 1;

        /// <summary>Item ids (or id prefixes ending in "-") counted as food.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> FoodItems { get; set; } = new List<string>();

        /// <summary>A pickpocket works the crowd (null: none).</summary>
        public PickpocketData Pickpocket { get; set; }

        public override IEnumerable<string> CheckFields()
        {
            // An event may only move people (the burying's dressing is its own town state).
            foreach (var problem in CheckState().Where(p => Gatherings.Count == 0 || !p.Contains("shows or hides something")))
            {
                yield return problem;
            }

            if (string.IsNullOrWhiteSpace(OnFlag))
            {
                yield return "an event needs its on-flag";
            }

            foreach (var gathering in Gatherings.Where(g => g.Who.Count == 0 || g.Spots.Count == 0 || string.IsNullOrWhiteSpace(g.Where)))
            {
                yield return "a gathering needs who, spots and where";
            }

            if (FoodPrice <= 0)
            {
                yield return "food price is a factor above 0";
            }

            if (Pickpocket != null && (Pickpocket.AreaIds.Count == 0 || Pickpocket.StealPercent <= 0 || Pickpocket.StealPercent > 100))
            {
                yield return "a pickpocket needs areas and a steal percent (1-100)";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var reference in base.References())
            {
                yield return reference;
            }

            yield return new ContentReference("onFlag", OnFlag, typeof(FlagData));
            foreach (var area in MusicAreas.Concat(Pickpocket?.AreaIds ?? new List<string>()))
            {
                yield return new ContentReference("areas", area, typeof(AreaData));
            }

            if (Pickpocket != null && !string.IsNullOrEmpty(Pickpocket.CaughtFlag))
            {
                yield return new ContentReference("caughtFlag", Pickpocket.CaughtFlag, typeof(FlagData));
            }
        }
    }

    /// <summary>Who goes where while the event is on.</summary>
    public sealed class GatheringData
    {
        /// <summary>"all", a person id, "tag:devout" (a person's tag) or "role:miner" (a word in their role).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Who { get; set; } = new List<string>();

        /// <summary>Routine spot ids; each person takes one by their own seed.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Spots { get; set; } = new List<string>();

        /// <summary>The journal's words: "at the market".</summary>
        public string Where { get; set; }

        /// <summary>A routine task there (talk, call, kneel, carry...).</summary>
        public string Task { get; set; } = "talk";

        /// <summary>Hours within the event's (null: all of them).</summary>
        public int? FromHour { get; set; }

        public int? ToHour { get; set; }

        /// <summary>It overrides work too (a funeral, a drill); otherwise only free time and meals.</summary>
        public bool OverWork { get; set; }
    }

    /// <summary>
    /// A pickpocket in the crowd. They try once a day when the party is in one of the areas: a Steal (Thievery
    /// against the target's Perception DC, PF2e Remaster). Success takes a share of the purse; failure means they're
    /// caught in the act.
    /// </summary>
    public sealed class PickpocketData
    {
        public string Name { get; set; } = "a pickpocket";

        public int Thievery { get; set; } = 7;

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> AreaIds { get; set; } = new List<string>();

        /// <summary>The share of the purse taken (percent), up to <see cref="MaxCopper"/>.</summary>
        public int StealPercent { get; set; } = 10;

        public int MaxCopper { get; set; } = 300;

        /// <summary>An int flag holding the day of the last try (one try a day).</summary>
        public string DayFlag { get; set; }

        /// <summary>Set (bool) when the party catches them; they don't try again.</summary>
        public string CaughtFlag { get; set; }

        public string RobbedLine { get; set; } = "Your purse feels lighter. {name} is gone into the crowd with {coins}.";

        public string CaughtLine { get; set; } = "{who} catches {name}'s hand in the purse. They twist free and run, empty-handed.";
    }
}
