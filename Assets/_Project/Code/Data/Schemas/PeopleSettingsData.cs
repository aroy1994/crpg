using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// FF-2: the numbers behind the townsfolk's lives: the week, their needs, how they meet each other, how they react
    /// to the party and the world, and what they remember. All here so they can be tuned without code.
    /// </summary>
    public sealed class PeopleSettingsData
    {
        /// <summary>The week, in order (calendar canon; one day per recognised saint).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Weekdays { get; set; } = new List<string>
        {
            "Aldricsday", "Marasday", "Corvinsday", "Wendelsday", "Isoldesday", "Gerardsday", "Hildesday",
        };

        /// <summary>The weekday of the party's day 1 (3 Leaffall 812): a Marasday (owner, 2026-12-18).</summary>
        public string FirstWeekday { get; set; } = "Marasday";

        // ---- FF-17: how often a townsperson looks at their day (seconds); spread out so they don't all think on one frame ----

        /// <summary>Within <see cref="NearMetres"/> of the party (they may be watched walking).</summary>
        public float CheckSecondsNear { get; set; } = 1f;

        /// <summary>Farther off, out of sight.</summary>
        public float CheckSecondsFar { get; set; } = 3f;

        public float NearMetres { get; set; } = 40f;

        // ---- Needs (0 = met, 1 = pressing), per hour ----

        /// <summary>How fast hunger, tiredness, the wish to pray and the wish for company rise each waking hour.</summary>
        public double HungerPerHour { get; set; } = 0.14;

        public double TirednessPerHour { get; set; } = 0.06;

        public double FaithPerHour { get; set; } = 0.02;

        public double CompanyPerHour { get; set; } = 0.05;

        /// <summary>A need past this sends a person to see to it in their free time (a walk, an evening at home).</summary>
        public double NeedPressing { get; set; } = 0.6;

        /// <summary>The devout feel the want of prayer this much faster; the gossip the want of company.</summary>
        public double DevoutFaithScale { get; set; } = 3;

        public double GossipCompanyScale { get; set; } = 2;

        /// <summary>A drinker goes to the tavern from this hour on a free evening; a miner without a shift, from this one.</summary>
        public int DrinkerTavernFrom { get; set; } = 19;

        public int IdleMinerTavernFrom { get; set; } = 14;

        /// <summary>The evening bell: the devout go to the chapel steps in this hour on a free evening.</summary>
        public int EveningBellHour { get; set; } = 18;

        /// <summary>The grieving visit the graveyard on this weekday, in this hour.</summary>
        public string GraveDay { get; set; } = "Corvinsday";

        public int GraveHour { get; set; } = 10;

        /// <summary>While this flag is unset the mine is shut and its miners have no shift (empty: shut all release).</summary>
        public string MineOpenFlag { get; set; } = "";

        // ---- Meetings between townsfolk ----

        /// <summary>Two townsfolk this close say something to each other (once per pair per this many game minutes).</summary>
        public float MeetRange { get; set; } = 3.5f;

        public int MeetAgainMinutes { get; set; } = 120;

        /// <summary>Rivals who meet argue for this many seconds; the watch moves drunks on from this hour.</summary>
        public float ArgueSeconds { get; set; } = 6f;

        public int MoveDrunksFrom { get; set; } = 23;

        // ---- Reactions ----

        /// <summary>A fight this close sends townsfolk indoors; a body this close makes them step away.</summary>
        public float FleeFightRange { get; set; } = 30f;

        public float BodyRange { get; set; } = 6f;

        /// <summary>Standing (individual or faction) at or past these is warm or cold.</summary>
        public int WarmStanding { get; set; } = 10;

        public int ColdStanding { get; set; } = -10;

        /// <summary>The Mark stage (0 Faint, 1 Spreading...) at which people cross themselves and step away.</summary>
        public int FearMarkStage { get; set; } = 1;

        /// <summary>This flag set means the party sold the Lady's valley to Blackwood: some spit at their feet.</summary>
        public string SoldOutFlag { get; set; } = "flag.m7-proof-blackwood";

        /// <summary>FF-7: an int flag with the day the party was last seen stealing; word of it goes round for <see cref="ThiefWordDays"/>.</summary>
        public string ThiefDayFlag { get; set; } = "flag.theft-seen-day";

        public int ThiefWordDays { get; set; } = 7;

        /// <summary>FF-7: what the wary say to a known thief (draft).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> WaryLines { get; set; } = new List<string>();

        /// <summary>FF-7: a share of what one of a household remembers warms or cools the rest (0.5: half).</summary>
        public double HouseholdShare { get; set; } = 0.5;

        // ---- Memory ----

        /// <summary>What a remembered thing does to a person's prices (a factor) and greeting (warm or cold).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<MemoryEffectData> Memories { get; set; } = new List<MemoryEffectData>
        {
            new MemoryEffectData { Id = "helped", PriceFactor = 0.9, Warmth = 1, Words = "You helped them." },
            new MemoryEffectData { Id = "saved-kin", PriceFactor = 0.8, Warmth = 2, Words = "You saved their kin in the mine." },
            new MemoryEffectData { Id = "stole", PriceFactor = 1.25, Warmth = -2, Words = "They know you stole from them." },
            new MemoryEffectData { Id = "rude", PriceFactor = 1.1, Warmth = -1, Words = "You were rude to them." },
        };

        /// <summary>What the story makes townsfolk remember: when the flag is set, the person remembers.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<StoryMemoryData> RememberWhen { get; set; } = new List<StoryMemoryData>();

        public IEnumerable<string> Check()
        {
            foreach (var when in RememberWhen.Where(w => w == null || string.IsNullOrWhiteSpace(w.Flag) || string.IsNullOrWhiteSpace(w.Person) || Memory(w.Memory) == null))
            {
                yield return $"people: rememberWhen {when?.Flag} needs a flag, a person and a known memory";
            }

            if (Weekdays.Count != 7 || Weekdays.Distinct().Count() != 7)
            {
                yield return "people: the week has seven different days";
            }

            if (!Weekdays.Contains(FirstWeekday) || !Weekdays.Contains(GraveDay))
            {
                yield return "people: firstWeekday and graveDay must be weekdays";
            }

            if (NeedPressing <= 0 || NeedPressing > 1)
            {
                yield return "people: needPressing is between 0 and 1";
            }

            foreach (var memory in Memories.Where(m => m == null || string.IsNullOrWhiteSpace(m.Id) || m.PriceFactor <= 0))
            {
                yield return $"people: memory {memory?.Id} needs an id and a price factor above 0";
            }
        }

        /// <summary>
        /// The effect of a memory: an exact id, or (FF-3) the effect whose <see cref="MemoryEffectData.Suffix"/> ends the id,
        /// so each favour's own memory (mem.pip-coombs.lucky-stone-kind) still warms the greeting.
        /// </summary>
        public MemoryEffectData Memory(string id) =>
            Memories.FirstOrDefault(m => m.Id == id)
            ?? (string.IsNullOrEmpty(id) ? null : Memories.FirstOrDefault(m => !string.IsNullOrEmpty(m.Suffix) && id.EndsWith(m.Suffix, System.StringComparison.Ordinal)));
    }

    public sealed class StoryMemoryData
    {
        public string Flag { get; set; }

        public string Person { get; set; }

        public string Memory { get; set; }
    }

    public sealed class MemoryEffectData
    {
        public string Id { get; set; }

        public double PriceFactor { get; set; } = 1;

        /// <summary>Added to the greeting's warmth (2 or more: warm; -2 or less: cold).</summary>
        public int Warmth { get; set; }

        /// <summary>The journal's line for it.</summary>
        public string Words { get; set; }

        /// <summary>FF-3: memory ids ending with this share the effect (favours' "-kind" and "-selfish").</summary>
        public string Suffix { get; set; }

        /// <summary>FF-7: what they say when they meet the party and this is what they remember most (draft).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Lines { get; set; } = new List<string>();
    }
}
