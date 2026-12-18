using System;
using System.Collections.Generic;
using Crpg.Game.Spells;
using Crpg.Game.Story;
using Newtonsoft.Json.Linq;

namespace Crpg.Game.Saves
{
    public enum SaveKind
    {
        Manual,
        Quick,
        Auto,
    }

    /// <summary>
    /// One save file, as written to JSON. Everything refers to content by ID. Characters and items are kept as raw
    /// JSON here so that one the game can't read (content from a pack that isn't loaded) can be kept and written back.
    /// </summary>
    public sealed class SaveFile
    {
        public int SaveVersion { get; set; }

        public string GameVersion { get; set; }

        /// <summary>Content packs in use when saved.</summary>
        public List<PackState> Packs { get; set; } = new List<PackState>();

        public SaveHeader Header { get; set; } = new SaveHeader();

        public SceneState Scene { get; set; } = new SceneState();

        public ClockState Clock { get; set; } = new ClockState();

        /// <summary>The difficulty setting: "story", "normal" or "hard" (4-8; missing in older saves means normal).</summary>
        public string Difficulty { get; set; }

        /// <summary>Party members in order (the main character first); each is a <see cref="MemberState"/>.</summary>
        public List<JObject> Party { get; set; } = new List<JObject>();

        /// <summary>Characters waiting outside the party (none until companions can be swapped out).</summary>
        public List<JObject> Reserve { get; set; } = new List<JObject>();

        /// <summary>The shared stash; each is an <see cref="ItemState"/>.</summary>
        public List<JToken> Stash { get; set; } = new List<JToken>();

        public int Copper { get; set; }

        /// <summary>Loot left on the ground after a fight.</summary>
        public LootState Loot { get; set; } = new LootState();

        public StandingState Standing { get; set; } = new StandingState();

        /// <summary>Story flags that differ from their default: true/false or a whole number.</summary>
        public Dictionary<string, object> Flags { get; set; } = new Dictionary<string, object>();

        /// <summary>Z-1: the IDs of encounters already won (they stay beaten after a load).</summary>
        public List<string> BeatenEncounters { get; set; } = new List<string>();

        /// <summary>EE-1: the areas visited. Missing in older saves: the reader counts the areas their flags show (TravelPlanner.MarkVisitedFromFlags).</summary>
        public List<string> VisitedAreas { get; set; }

        /// <summary>Z-5: the texts found and the book rewards given (missing in older saves: an empty Library).</summary>
        public LibraryState Library { get; set; } = new LibraryState();

        /// <summary>DD-4: picked-up, searched and unlocked world objects and what's left in opened ones (none in older saves).</summary>
        public List<WorldObjectState> WorldObjects { get; set; } = new List<WorldObjectState>();

        /// <summary>DD-5: thefts seen and still to be noticed (missing in older saves: none).</summary>
        public Crpg.Game.Theft.TheftState Thefts { get; set; }

        /// <summary>GG-5: shops' stock, the bank and loans (null in older saves: full shops, nothing banked).</summary>
        public Crpg.Game.Trade.TradeState Trade { get; set; }

        /// <summary>GG-E: the Encyclopedia (null in older saves: pages open from flags already set).</summary>
        public Crpg.Game.Lore.EncyclopediaState Encyclopedia { get; set; }

        /// <summary>FF-2: whom the party has met and what townsfolk remember (missing in older saves: nobody met).</summary>
        public Crpg.Game.World.PeopleMemoryState People { get; set; }

        /// <summary>FF-4: the valley's activities (absent in older saves: everything starts fresh).</summary>
        public Crpg.Game.World.ActivityLogState Activities { get; set; }

        /// <summary>DD-8: a weather override ("rain"; null: the weather turns by itself, from the clock).</summary>
        public string WeatherOverride { get; set; }
        /// <summary>DD-12 (release 2): the player's holding; left out of the file when there is none, so older saves are unchanged.</summary>
        public JObject Holdings { get; set; }

        /// <summary>Quest state (filled from M5).</summary>
        public JObject Quests { get; set; } = new JObject();

        /// <summary>Dialogue state: Yarn variables (with Yarn's node visit counts) and check attempts.</summary>
        public JObject Dialogue { get; set; } = new JObject();
    }

    public sealed class PackState
    {
        public string Id { get; set; }

        public string Version { get; set; }
    }

    /// <summary>What the slot list shows without reading the whole save.</summary>
    public sealed class SaveHeader
    {
        /// <summary>The player's name for a manual save; "Quicksave" or "Autosave" otherwise.</summary>
        public string Name { get; set; }

        public SaveKind Kind { get; set; }

        public DateTime SavedAtUtc { get; set; }

        public double PlaySeconds { get; set; }

        public string Location { get; set; }

        public int PartyLevel { get; set; }

        /// <summary>
        /// Z-1 (D6): which game (one character's playthrough) the save belongs to. Each playthrough has its own autosave
        /// slots, so one game never rolls over another's. Saves from before format 2 get one from their hero's name.
        /// </summary>
        public string Playthrough { get; set; }
    }

    public sealed class SceneState
    {
        /// <summary>Unity scene name (Build Settings).</summary>
        public string Scene { get; set; }

        /// <summary>Location name for the slot list.</summary>
        public string Location { get; set; }

        public List<PositionState> Positions { get; set; } = new List<PositionState>();

        public CameraState Camera { get; set; }

        /// <summary>DD-3: the bodies lying in this scene and what's left on them (none in older saves).</summary>
        public List<BodyState> Bodies { get; set; } = new List<BodyState>();
    }

    /// <summary>DD-4: one world object's state. Items and Copper are written once it has been opened (null: as its data says).</summary>
    public sealed class WorldObjectState
    {
        public string Id { get; set; }

        public bool Stolen { get; set; }

        public bool Taken { get; set; }

        public bool Searched { get; set; }

        public bool Unlocked { get; set; }

        public List<JToken> Items { get; set; }

        public int Copper { get; set; }
    }

    /// <summary>DD-3: one body in the saved scene.</summary>
    public sealed class BodyState
    {
        public string Id { get; set; }

        public string Creature { get; set; }

        public string Name { get; set; }

        public float X { get; set; }

        public float Y { get; set; }

        public float Z { get; set; }

        public bool Searched { get; set; }

        public List<JToken> Items { get; set; } = new List<JToken>();

        public int Copper { get; set; }
    }

    public sealed class PositionState
    {
        public string BuildId { get; set; }

        public float X { get; set; }

        public float Y { get; set; }

        public float Z { get; set; }

        /// <summary>Facing, in degrees around the vertical axis.</summary>
        public float Yaw { get; set; }
    }

    public sealed class CameraState
    {
        public float X { get; set; }

        public float Y { get; set; }

        public float Z { get; set; }

        public float Zoom { get; set; }
    }

    public sealed class ClockState
    {
        public long Seconds { get; set; }

        public long? LastRestStarted { get; set; }

        /// <summary>Healing immunities: key ("what|patient|from") to the minute they end.</summary>
        public Dictionary<string, long> Immunities { get; set; } = new Dictionary<string, long>();
    }

    public sealed class LootState
    {
        public List<JToken> Items { get; set; } = new List<JToken>();

        public int Copper { get; set; }
    }

    /// <summary>One character: their build (every choice, by ID) and everything that happened to them since.</summary>
    public sealed class MemberState
    {
        public JObject Build { get; set; }

        public int Experience { get; set; }

        public int PendingRespecLevels { get; set; }

        /// <summary>HP lost (max HP is worked out again from the build).</summary>
        public int Damage { get; set; }

        public int TemporaryHitPoints { get; set; }

        public List<ConditionState> Conditions { get; set; } = new List<ConditionState>();

        public List<ElixirState> Elixirs { get; set; } = new List<ElixirState>();

        public List<string> DisabledReactions { get; set; } = new List<string>();
        /// <summary>Once-a-day abilities used since the last rest (B-6); missing in older saves means none.</summary>
        public List<string> DailyUses { get; set; } = new List<string>();

        /// <summary>Hero points (4-9). Missing in older saves: the member keeps the starting amount.</summary>
        public int? HeroPoints { get; set; }

        /// <summary>The "Ask to use hero points" toggle (4-9); missing means on.</summary>
        public bool? AskHeroPoints { get; set; }

        /// <summary>Waiting at camp rather than in the active party (M5).</summary>
        public bool AtCamp { get; set; }

        /// <summary>Exploration activity (M7), by name; missing means none.</summary>
        public string Activity { get; set; }

        /// <summary>Picks broken by a Pick a Lock critical failure (M7).</summary>
        public bool BrokenPicks { get; set; }

        /// <summary>
        /// The light cantrip toggle (A-2). Missing in older saves, which always had the orb up for anyone who knew the
        /// cantrip, so missing means on.
        /// </summary>
        public bool? LightOrb { get; set; }

        /// <summary>Poisons and diseases at work (B-3); missing in older saves means none.</summary>
        public List<AfflictionSave> Afflictions { get; set; } = new List<AfflictionSave>();

        /// <summary>Loose ammunition left from opened bundles, by item ID.</summary>
        public Dictionary<string, int> LooseUses { get; set; } = new Dictionary<string, int>();

        public SpellcasterState Spells { get; set; }

        /// <summary>Index in <see cref="Items"/> of the staff prepared today, if any.</summary>
        public int? PreparedStaff { get; set; }

        /// <summary>Grid and equipped items; each is an <see cref="ItemState"/>.</summary>
        public List<JToken> Items { get; set; } = new List<JToken>();

        /// <summary>Invested item IDs (the engine has no investing yet; kept for when it does).</summary>
        public List<string> Invested { get; set; } = new List<string>();
    }

    public sealed class ConditionState
    {
        public string Id { get; set; }

        public int Value { get; set; }
    }

    public sealed class ElixirState
    {
        public string Item { get; set; }

        public long EndsAtSecond { get; set; }
    }

    public sealed class ItemState
    {
        public const string Grid = "grid";

        public string Item { get; set; }

        /// <summary>The spell a scroll or wand holds.</summary>
        public string Spell { get; set; }

        public int Quantity { get; set; } = 1;

        public int Damage { get; set; }

        public int Charges { get; set; }

        public bool UsedToday { get; set; }

        /// <summary>"grid", or the equipment slot: "armor", "mainHand", "offHand", "worn". Null in the stash and loot.</summary>
        public string Slot { get; set; }

        public int X { get; set; }

        public int Y { get; set; }
    }

    /// <summary>One case of an affliction, by the affliction's content ID.</summary>
    public sealed class AfflictionSave
    {
        public string Id { get; set; }

        public int Dc { get; set; }

        public int Stage { get; set; }

        public int StageAfterOnset { get; set; }

        public long OnsetRemaining { get; set; }

        public long Elapsed { get; set; }

        public long InStage { get; set; }

        public long StageLength { get; set; }

        public int SuccessesInARow { get; set; }

        public bool Cleansed { get; set; }
    }
}
