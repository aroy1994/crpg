using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// FF-4: the places in one scene where there is something to do: a herb patch, a rabbit run, a fishing pool, a
    /// shrine, the job board, the memorial, the tavern's dice table. The editor puts each in the scene (Crpg > World >
    /// Place Activity Spots, and the rebuild); clicking one starts its Yarn node. What each pays and every DC live in
    /// <see cref="ActivitySettingsData"/>, so the numbers can change without touching the scene.
    /// </summary>
    public sealed class ActivitySetData : ContentItem
    {
        public string Scene { get; set; }

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<ActivitySpotData> Spots { get; set; } = new List<ActivitySpotData>();

        public ActivitySpotData Spot(string id) => Spots.FirstOrDefault(s => s.Id == id);

        public override IEnumerable<ContentReference> References() =>
            base.References()
                .Concat(Spots.SelectMany(s => s.Finds.Select(f => new ContentReference(s.Id + " finds", f, typeof(ItemData)))))
                .Concat(Spots.Where(s => !string.IsNullOrEmpty(s.Saint)).Select(s => new ContentReference(s.Id + " saint", s.Saint, typeof(SaintData))));

        public override IEnumerable<string> CheckFields()
        {
            if (string.IsNullOrWhiteSpace(Scene))
            {
                yield return "Scene: needed.";
            }

            foreach (var spot in Spots)
            {
                if (string.IsNullOrWhiteSpace(spot.Id) || !spot.Id.StartsWith("act."))
                {
                    yield return $"\"{spot.Id}\": an activity spot id starts with \"act.\".";
                }

                if (!ActivityKinds.All.Contains(spot.Kind))
                {
                    yield return $"{spot.Id}: kind \"{spot.Kind}\" must be one of {string.Join(", ", ActivityKinds.All)}.";
                }

                if (string.IsNullOrWhiteSpace(spot.Name) || string.IsNullOrWhiteSpace(spot.Node))
                {
                    yield return $"{spot.Id}: needs a name and a Yarn node.";
                }

                if ((spot.Kind == ActivityKinds.Herbs || spot.Kind == ActivityKinds.Game) && spot.Finds.Count == 0)
                {
                    yield return $"{spot.Id}: a {spot.Kind} spot needs something to find.";
                }

                if (spot.Kind == ActivityKinds.Fish && !ActivityKinds.Waters.Contains(spot.Water))
                {
                    yield return $"{spot.Id}: water must be one of {string.Join(", ", ActivityKinds.Waters)}.";
                }

                if (spot.Kind == ActivityKinds.Shrine && string.IsNullOrWhiteSpace(spot.Saint))
                {
                    yield return $"{spot.Id}: a shrine needs its saint.";
                }
            }

            foreach (var twice in Spots.GroupBy(s => s.Id).Where(g => g.Count() > 1))
            {
                yield return $"{twice.Key}: the same id twice.";
            }
        }
    }

    public static class ActivityKinds
    {
        public const string Herbs = "herbs";
        public const string Game = "game";
        public const string Fish = "fish";
        public const string Stones = "stones";
        public const string Shrine = "shrine";
        public const string Candles = "candles";
        public const string Bell = "bell";
        public const string Memorial = "memorial";
        public const string Board = "board";
        public const string Dice = "dice";
        public const string Wrestle = "wrestle";
        public const string Fiddler = "fiddler";
        public const string Counter = "counter";

        /// <summary>FF-5: a food stall, a fire to cook at, and a bunk to sleep in.</summary>
        public const string Stall = "stall";
        public const string Cook = "cook";
        public const string Bunk = "bunk";

        /// <summary>FF-6: the town well to drink from, and a book on a shelf.</summary>
        public const string Well = "well";
        public const string Book = "book";

        /// <summary>Owner, 2026-12-18: the chapel's offering box, where the tithe is paid.</summary>
        public const string Offering = "offering";

        public static readonly IReadOnlyCollection<string> All = new[] { Herbs, Game, Fish, Stones, Shrine, Candles, Bell, Memorial, Board, Dice, Wrestle, Fiddler, Counter, Stall, Cook, Bunk, Well, Book, Offering };

        /// <summary>The Silverrun above the mine, its Deep Pool, the grey water below the mine, and the Clearspring.</summary>
        public const string Above = "above";
        public const string DeepPool = "deep-pool";
        public const string Below = "below";
        public const string Clearspring = "clearspring";

        public static readonly IReadOnlyCollection<string> Waters = new[] { Above, DeepPool, Below, Clearspring };
    }

    public sealed class ActivitySpotData
    {
        /// <summary>Permanent: "act.&lt;scene&gt;.&lt;what&gt;". Saves remember which were used today by it.</summary>
        public string Id { get; set; }

        public string Kind { get; set; }

        /// <summary>What it's called under the pointer ("Hedge by the orchard").</summary>
        public string Name { get; set; }

        /// <summary>The Yarn node clicking it starts.</summary>
        public string Node { get; set; }

        /// <summary>Where it stands (world x and z; the placer finds the ground).</summary>
        public float X { get; set; }

        public float Z { get; set; }

        public float Yaw { get; set; }

        /// <summary>A piece of the scene's prop set to stand there (empty: an existing landmark is enough).</summary>
        public string Model { get; set; }

        /// <summary>Herbs: what grows here; game: what runs here (item ids).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Finds { get; set; } = new List<string>();

        /// <summary>Fishing: which water (<see cref="ActivityKinds.Waters"/>).</summary>
        public string Water { get; set; }

        /// <summary>Shrines: the saint.</summary>
        public string Saint { get; set; }
    }

    /// <summary>FF-4: every number for the valley's activities (docs/world/dell-valley-numbers.md sections 4–9).</summary>
    public sealed class ActivitySettingsData
    {
        /// <summary>How many times a day each patch, run, pool or stone heap can be worked.</summary>
        public int UsesPerDay { get; set; } = 1;

        /// <summary>Knowing what a herb is for (Medicine or Nature).</summary>
        public int KnowDc { get; set; } = 15;

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<HerbSettingData> Herbs { get; set; } = new List<HerbSettingData>();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<GameSettingData> Game { get; set; } = new List<GameSettingData>();

        /// <summary>Small game's AC: one hit takes it.</summary>
        public int SmallGameAc { get; set; } = 13;

        public int HuntMinutes { get; set; } = 60;

        public int GatherMinutes { get; set; } = 30;

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<FishSettingData> Fish { get; set; } = new List<FishSettingData>();

        /// <summary>One cast, in game minutes.</summary>
        public int CastMinutes { get; set; } = 10;

        /// <summary>What the grey water gives.</summary>
        public string BootItem { get; set; }

        /// <summary>A stone carried from the mine, for the memorial.</summary>
        public string StoneItem { get; set; }

        public DiceSettingData Dice { get; set; } = new DiceSettingData();

        public WrestleSettingData Wrestle { get; set; } = new WrestleSettingData();

        public FiddlerSettingData Fiddler { get; set; } = new FiddlerSettingData();

        public JobBoardSettingData Jobs { get; set; } = new JobBoardSettingData();

        public MemorialSettingData Memorial { get; set; } = new MemorialSettingData();

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<BlessingSettingData> Blessings { get; set; } = new List<BlessingSettingData>();

        public int CandleCopper { get; set; } = 1;

        /// <summary>
        /// The tithe (owner, 2026-12-18): its price is this cost of living (settings.economy), paid once a day at the
        /// offering box, and it raises standing with this faction by this much.
        /// </summary>
        public string TitheLiving { get; set; } = "living.tithe";

        public string TitheFaction { get; set; } = "faction.church";

        public int TitheStanding { get; set; } = 1;

        /// <summary>The hours the chapel bell is rung (dawn shift and the evening bell).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<int> BellHours { get; set; } = new List<int>();

        /// <summary>A bed at the Lucky Strike, and the hour you wake.</summary>
        public int BedCopper { get; set; } = 10;

        public int WakeHour { get; set; } = 7;

        /// <summary>Night, for the fiddler (from this hour until <see cref="NightEnds"/>).</summary>
        public int NightStarts { get; set; } = 19;

        public int NightEnds { get; set; } = 5;

        /// <summary>
        /// The yardstick "none is a better income than the story": the story's coin over the first release's days
        /// (copper), against which the best a party could earn from every activity in the same days is tested.
        /// </summary>
        public int StoryIncomeCopper { get; set; }

        /// <summary>The days that yardstick covers.</summary>
        public int StoryDays { get; set; }

        public HerbSettingData Herb(string item) => Herbs.FirstOrDefault(h => h.Item == item);

        public GameSettingData Animal(string item) => Game.FirstOrDefault(g => g.Item == item);

        public BlessingSettingData Blessing(string saint) => Blessings.FirstOrDefault(b => b.Saint == saint);

        public IEnumerable<string> Check()
        {
            if (UsesPerDay < 1 || KnowDc <= 0 || SmallGameAc <= 0 || CastMinutes <= 0)
            {
                yield return "activities: uses, DCs, AC and minutes must be positive.";
            }

            foreach (var herb in Herbs.Where(h => h.Dc <= 0 || h.PriceCopper < 0 || string.IsNullOrWhiteSpace(h.Use)))
            {
                yield return $"activities: herb {herb.Item} needs a DC, a price and a use.";
            }

            foreach (var job in Jobs.Jobs.Where(j => j.PayCopper > Jobs.MaxPayCopper))
            {
                yield return $"activities: {job.Id} pays more than the board's most ({Jobs.MaxPayCopper} cp).";
            }

            foreach (var job in Jobs.Jobs.Where(j => string.IsNullOrWhiteSpace(j.Id) || !j.Id.StartsWith("job.")))
            {
                yield return $"activities: \"{job.Id}\": a job id starts with \"job.\".";
            }

            if (Dice.Stakes.Any(s => s > Dice.MaxStakeCopper))
            {
                yield return "activities: a dice stake is above the most.";
            }

            if (Jobs.MinShown < 1 || Jobs.MaxShown < Jobs.MinShown || Jobs.RefreshDays < 1)
            {
                yield return "activities: the job board shows at least one job and refreshes every day or more.";
            }
        }
    }

    public sealed class HerbSettingData
    {
        public string Item { get; set; }

        public int Dc { get; set; } = 15;

        /// <summary>What Goodwife Pike pays for one.</summary>
        public int PriceCopper { get; set; } = 1;

        /// <summary>What it's for, in Pike's words (shown once you know).</summary>
        public string Use { get; set; }
    }

    public sealed class GameSettingData
    {
        public string Item { get; set; }

        public int TrackDc { get; set; } = 15;

        public int PriceCopper { get; set; }
    }

    public sealed class FishSettingData
    {
        public string Item { get; set; }

        /// <summary>The Survival result a cast needs; 0: bait, caught without a check.</summary>
        public int Dc { get; set; }

        public int PriceCopper { get; set; }

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Waters { get; set; } = new List<string>();

        /// <summary>The rare one: shows on a natural 20 and must be landed with Athletics.</summary>
        public bool Rare { get; set; }

        public int LandDc { get; set; }

        /// <summary>Set when the rare one is landed.</summary>
        public string LandedFlag { get; set; }
    }

    public sealed class DiceSettingData
    {
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<int> Stakes { get; set; } = new List<int>();

        public int MaxStakeCopper { get; set; } = 5;

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<OpponentSettingData> Opponents { get; set; } = new List<OpponentSettingData>();

        /// <summary>Thrown out until morning when caught (the next <see cref="ActivitySettingsData.WakeHour"/>).</summary>
        public string CaughtFlag { get; set; }

        /// <summary>Approval when caught cheating, or when the cheat wins: [companion id] = amount.</summary>
        public Dictionary<string, int> CheatApproval { get; set; } = new Dictionary<string, int>();

        /// <summary>FF-7: a round won for at least this much sets <see cref="BigWinFlag"/> (a companion remarks on it).</summary>
        public int BigWinCopper { get; set; } = 5;

        public string BigWinFlag { get; set; }
    }

    public sealed class OpponentSettingData
    {
        public string Person { get; set; }

        /// <summary>Their Perception DC (dice) or Athletics DC (arm-wrestling).</summary>
        public int Dc { get; set; }

        /// <summary>A memory to set when they're beaten (arm-wrestling) or caught out (dice).</summary>
        public string Memory { get; set; }
    }

    public sealed class WrestleSettingData
    {
        public int StakeCopper { get; set; } = 10;

        /// <summary>Best of this many.</summary>
        public int Rounds { get; set; } = 3;

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<OpponentSettingData> Opponents { get; set; } = new List<OpponentSettingData>();
    }

    public sealed class FiddlerSettingData
    {
        public int RequestCopper { get; set; } = 1;

        public int SilenceCopper { get; set; } = 2;
    }

    public sealed class JobBoardSettingData
    {
        public int RefreshDays { get; set; } = 3;

        public int MinShown { get; set; } = 2;

        public int MaxShown { get; set; } = 3;

        public int MaxPayCopper { get; set; } = 30;

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<JobSettingData> Jobs { get; set; } = new List<JobSettingData>();

        public JobSettingData Job(string id) => Jobs.FirstOrDefault(j => j.Id == id);
    }

    public sealed class JobSettingData
    {
        /// <summary>Permanent: "job.&lt;what&gt;".</summary>
        public string Id { get; set; }

        /// <summary>The notice as pinned up.</summary>
        public string Notice { get; set; }

        /// <summary>The skill the work is checked with (empty: a fight, or no check).</summary>
        public string Skill { get; set; }

        public int Dc { get; set; } = 15;

        public int PayCopper { get; set; }

        /// <summary>How long it takes (game minutes).</summary>
        public int Minutes { get; set; } = 240;

        /// <summary>A fight instead of a check.</summary>
        public string Encounter { get; set; }

        /// <summary>Shown only once all these flags are set.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Requires { get; set; } = new List<string>();

        /// <summary>Set when it's done (a memory or a story flag).</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> Sets { get; set; } = new List<string>();
    }

    public sealed class MemorialSettingData
    {
        public int ContributionCopper { get; set; } = 1;

        /// <summary>Contributions that bring the cut stone (stage 2) early.</summary>
        public int StoneAfter { get; set; } = 10;

        /// <summary>The flags that move it on: [stage] = any of these flags.</summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<MemorialStageData> Stages { get; set; } = new List<MemorialStageData>();
    }

    public sealed class MemorialStageData
    {
        public int Stage { get; set; }

        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> AnyFlags { get; set; } = new List<string>();
    }

    public sealed class BlessingSettingData
    {
        /// <summary>Permanent: "blessing.&lt;saint&gt;" (shown in the doc; the effect is <see cref="Item"/>).</summary>
        public string Id { get; set; }

        public string Saint { get; set; }

        /// <summary>The effect, as an elixir-like item the character "takes" (its modifiers and duration).</summary>
        public string Item { get; set; }

        /// <summary>Left on the ledge (St. Gerard's penny).</summary>
        public int OfferingCopper { get; set; }

        /// <summary>St. Mara's: Hit Points equal to the character's level, at once.</summary>
        public bool HealsLevel { get; set; }
    }
}
