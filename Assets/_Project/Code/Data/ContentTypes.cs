using System;
using System.Collections.Generic;
using System.Linq;

namespace Crpg.Data
{
    /// <summary>A kind of content: the folder its files live in, its ID prefix and its C# class.</summary>
    public sealed class ContentType
    {
        public ContentType(string folder, string prefix, Type clrType)
        {
            Folder = folder;
            Prefix = prefix;
            ClrType = clrType;
        }

        /// <summary>Folder under the data root, e.g. "Classes".</summary>
        public string Folder { get; }

        /// <summary>ID prefix before the first dot, e.g. "class".</summary>
        public string Prefix { get; }

        /// <summary>C# class (abstract for items, whose concrete class comes from "itemType").</summary>
        public Type ClrType { get; }
    }

    public static class ContentTypes
    {
        /// <summary>The schema version this build reads. Older files will need migrations when it goes up.</summary>
        public const int CurrentSchemaVersion = 1;

        public static readonly IReadOnlyList<ContentType> All = new[]
        {
            new ContentType("Traits", "trait", typeof(TraitData)),
            new ContentType("Conditions", "condition", typeof(ConditionData)),
            new ContentType("Classes", "class", typeof(ClassData)),
            new ContentType("ClassFeatures", "feature", typeof(ClassFeatureData)),
            new ContentType("Subclasses", "subclass", typeof(SubclassData)),
            new ContentType("Ancestries", "ancestry", typeof(AncestryData)),
            new ContentType("Heritages", "heritage", typeof(HeritageData)),
            new ContentType("Backgrounds", "background", typeof(BackgroundData)),
            new ContentType("Feats", "feat", typeof(FeatData)),
            new ContentType("Spells", "spell", typeof(SpellData)),
            new ContentType("Items", "item", typeof(ItemData)),
            new ContentType("Creatures", "creature", typeof(CreatureData)),
            new ContentType("Encounters", "encounter", typeof(EncounterData)),
            new ContentType("Domains", "domain", typeof(DomainData)),
            new ContentType("Saints", "saint", typeof(SaintData)),
            new ContentType("Factions", "faction", typeof(FactionData)),
            new ContentType("Companions", "companion", typeof(CompanionData)),
            new ContentType("Individuals", "individual", typeof(IndividualData)),
            new ContentType("Settings", "settings", typeof(SettingsData)),
            new ContentType("Areas", "area", typeof(AreaData)),
            new ContentType("Audio", "audio", typeof(AudioCueData)),
            new ContentType("Routines", "routine", typeof(RoutineData)),
            new ContentType("Schedules", "schedule", typeof(ScheduleData)),
            new ContentType("People", "person", typeof(PersonData)),
            new ContentType("UseSpots", "usespots", typeof(UseSpotSetData)),
            new ContentType("Topics", "topics", typeof(TopicSetData)),
            new ContentType("Activities", "activities", typeof(ActivitySetData)),
            new ContentType("Notices", "notice", typeof(NoticeData)),
            new ContentType("Barks", "bark", typeof(BarkData)),
            new ContentType("BarkPairs", "barkpair", typeof(BarkPairData)),
            new ContentType("Dressing", "dressing", typeof(DressingSetData)),
            new ContentType("TownStates", "townstate", typeof(TownStateData)),
            new ContentType("FoundStories", "found", typeof(FoundStoryData)),
            new ContentType("Interiors", "interiors", typeof(InteriorSetData)),
            new ContentType("Events", "event", typeof(TownEventData)),
            new ContentType("CombatProps", "combatprops", typeof(CombatPropSetData)),
            new ContentType("Animals", "animals", typeof(AnimalSetData)),
            new ContentType("AnimalCompanions", "animal-companion", typeof(AnimalCompanionData)),
            new ContentType("Portraits", "portrait", typeof(PortraitData)),
            new ContentType("Traps", "trap", typeof(TrapData)),
            new ContentType("Afflictions", "affliction", typeof(AfflictionData)),
            new ContentType("Quests", "quest", typeof(QuestData)),
            new ContentType("Dreams", "dream", typeof(DreamData)),
            new ContentType("Banter", "banter", typeof(BanterData)),
            new ContentType("Flags", "flag", typeof(FlagData)),
            new ContentType("Builds", "build", typeof(BuildData)),
            new ContentType("Merchants", "merchant", typeof(MerchantData)),
            new ContentType("Hints", "hint", typeof(HintData)),
            new ContentType("Tips", "tip", typeof(TipData)),

            // QB-8: the loading screen's lore lines.
            new ContentType("LoreLines", "loreline", typeof(LoreLineData)),
            new ContentType("Actions", "action", typeof(ActionData)),
            new ContentType("Readables", "readable", typeof(ReadableData)),
            new ContentType("Books", "book", typeof(BookData)),
            new ContentType("Maps", "map", typeof(MapData)),
            new ContentType("Bodies", "body", typeof(HeroBodyData)),

            // HH-9 to HH-11: the character generator's pieces and each ancestry's profile.
            new ContentType("Looks", "look", typeof(LookData)),
            new ContentType("Appearances", "appearance", typeof(AppearanceProfileData)),
            new ContentType("Atlases", "atlas", typeof(AtlasData)),
            new ContentType("WorldObjects", "worldobjects", typeof(WorldObjectSetData)),
            new ContentType("Examines", "examines", typeof(ExamineSetData)),

            // DD-12: holdings (H-A). Structures are never "build.*" (that's character builds).
            new ContentType("Holdings", "holding", typeof(HoldingData)),
            new ContentType("Tenures", "tenure", typeof(TenureData)),
            new ContentType("Seats", "seat", typeof(SeatData)),
            new ContentType("Structures", "structure", typeof(StructureData)),
            new ContentType("Sites", "site", typeof(SiteData)),
            new ContentType("Matters", "matter", typeof(MatterData)),
            new ContentType("Projects", "project", typeof(ProjectData)),
            new ContentType("Errands", "errand", typeof(ErrandData)),

            // GG-E: hand-written Encyclopedia pages (core rules and the world).
            new ContentType("Encyclopedia", "ency", typeof(EncyclopediaEntryData)),
        };

        public static ContentType ForPrefix(string prefix)
        {
            return All.FirstOrDefault(t => t.Prefix == prefix);
        }

        public static ContentType ForClrType(Type type)
        {
            return All.FirstOrDefault(t => t.ClrType.IsAssignableFrom(type));
        }
    }
}
