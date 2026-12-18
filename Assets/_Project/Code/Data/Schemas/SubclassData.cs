using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Statistics;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// One option of a class's subclass choice: a rogue racket, cleric doctrine, sorcerer bloodline, wizard school
    /// or arcane thesis. Its level gains merge into the class's (see <see cref="ClassData.ToProgression"/>).
    /// </summary>
    public sealed class SubclassData : ContentItem
    {
        [JsonProperty(Required = Required.Always)]
        public string ClassId { get; set; }

        /// <summary>Which of the class's <see cref="ClassData.SubclassChoices"/> this answers, e.g. "racket".</summary>
        [JsonProperty(Required = Required.Always)]
        public string Choice { get; set; }

        /// <summary>
        /// HH-12: another subclass that must be chosen before this one is offered (an inventor's armor modification needs
        /// the armor innovation); null when any character of the class may take it.
        /// </summary>
        public string RequiresSubclass { get; set; }

        /// <summary>An extra key attribute option this subclass allows (e.g. a ruffian may use Strength).</summary>
        public CoreAttribute? KeyAttributeOption { get; set; }

        /// <summary>Spell tradition the subclass sets (sorcerer bloodlines); null if it doesn't set one.</summary>
        public string Tradition { get; set; }

        public List<string> TrainedSkills { get; set; } = new List<string>();

        /// <summary>True when the subclass adds Dexterity instead of Strength to damage with finesse melee weapons (thief).</summary>
        public bool DexterityToFinesseMeleeDamage { get; set; }

        /// <summary>The player becomes trained in one of these.</summary>
        public List<string> TrainedOneOf { get; set; } = new List<string>();

        /// <summary>Spells granted at each rank (a bloodline's sorcerous gifts; rank 0 is the cantrip).</summary>
        public List<RankedSpellData> GrantedSpells { get; set; } = new List<RankedSpellData>();

        /// <summary>A wizard school's curriculum: the spells it teaches at each rank.</summary>
        public List<RankSpellsData> Curriculum { get; set; } = new List<RankSpellsData>();

        /// <summary>The initial focus spell (bloodline or school spell); advanced and greater come from feats.</summary>
        public string InitialFocusSpell { get; set; }

        public string AdvancedFocusSpell { get; set; }

        public string GreaterFocusSpell { get; set; }

        /// <summary>
        /// Versions picked when taking the subclass (a draconic bloodline's dragon, an elemental bloodline's element):
        /// each can set the tradition and replace some granted spells.
        /// </summary>
        public List<SubclassVariantData> Variants { get; set; } = new List<SubclassVariantData>();

        public List<ClassLevelData> Levels { get; set; } = new List<ClassLevelData>();

        /// <summary>
        /// Z-3 (D12): armor a new character with this subclass starts in, instead of the class kit's (a warpriest is
        /// trained in armor the class kit doesn't include). Null keeps the class kit's armor.
        /// </summary>
        public string StartingArmor { get; set; }

        /// <summary>Z-3 (D12): a shield a new character with this subclass starts with, instead of the class kit's. Null keeps the kit's.</summary>
        public string StartingShield { get; set; }

        public override IEnumerable<string> CheckFields()
        {
            if (Tradition != null && !Known.Traditions.Contains(Tradition))
            {
                yield return $"unknown tradition \"{Tradition}\"";
            }

            foreach (var m in Checks.Each(TrainedSkills.Concat(TrainedOneOf), Known.IsSkill, s => $"\"{s}\" is not a skill"))
            {
                yield return m;
            }

            foreach (var m in Checks.Duplicates(Levels.Select(l => l.Level.ToString()), "level"))
            {
                yield return m;
            }

            foreach (var m in Levels.SelectMany(l => l.Check()))
            {
                yield return m;
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            yield return new ContentReference("classId", ClassId, typeof(ClassData));
            if (RequiresSubclass != null)
            {
                yield return new ContentReference("requiresSubclass", RequiresSubclass, typeof(SubclassData));
            }

            if (StartingArmor != null)
            {
                yield return new ContentReference("startingArmor", StartingArmor, typeof(ArmorData));
            }

            if (StartingShield != null)
            {
                yield return new ContentReference("startingShield", StartingShield, typeof(ShieldData));
            }

            foreach (var r in Levels.SelectMany(l => l.References()))
            {
                yield return r;
            }

            var spells = GrantedSpells.Select(s => s.Spell)
                .Concat(Curriculum.SelectMany(c => c.Spells))
                .Concat(Variants.SelectMany(v => v.GrantedSpells.Select(s => s.Spell)))
                .Concat(new[] { InitialFocusSpell, AdvancedFocusSpell, GreaterFocusSpell }.Where(s => s != null));
            foreach (var id in spells)
            {
                yield return new ContentReference("spells", id, typeof(SpellData));
            }
        }
    }

    /// <summary>One version of a subclass (a dragon for a draconic sorcerer).</summary>
    public sealed class SubclassVariantData
    {
        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }

        /// <summary>The tradition this version sets, if the subclass leaves it open.</summary>
        public string Tradition { get; set; }

        /// <summary>A skill this version trains, if any.</summary>
        public string TrainedSkill { get; set; }

        /// <summary>A damage type this version uses (blood magic, breath), if any.</summary>
        public string DamageType { get; set; }

        /// <summary>Granted spells this version adds or replaces, by rank.</summary>
        public List<RankedSpellData> GrantedSpells { get; set; } = new List<RankedSpellData>();
    }

    public enum CastingType
    {
        Prepared,
        Spontaneous,
    }

    /// <summary>How a class casts spells, and its spell slots at every level.</summary>
    public sealed class SpellcastingData
    {
        [JsonProperty(Required = Required.Always)]
        public CastingType Type { get; set; }

        /// <summary>The class's tradition; null when a subclass sets it (sorcerer bloodlines).</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string Tradition { get; set; }

        [JsonProperty(Required = Required.Always)]
        public CoreAttribute Attribute { get; set; }

        /// <summary>One row per level 1–20: cantrips and slots per spell rank.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<SpellSlotRowData> Slots { get; set; }

        /// <summary>Spontaneous casters: spells known per rank, one row per level 1–20.</summary>
        public List<SpellSlotRowData> Repertoire { get; set; } = new List<SpellSlotRowData>();

        /// <summary>Slots on top of the table, e.g. a cleric's divine font or a wizard's curriculum slot.</summary>
        public List<ExtraSlotData> ExtraSlots { get; set; } = new List<ExtraSlotData>();

        /// <summary>Prepared from a spellbook (wizard) instead of the whole tradition list (cleric).</summary>
        public bool Spellbook { get; set; }

        /// <summary>Spellbook casters: what the spellbook holds at level 1 (the player picks these at creation).</summary>
        public SpellbookStartData SpellbookStart { get; set; }

        /// <summary>Spontaneous casters: the level signature spells start (one per spell rank); null for none.</summary>
        public int? SignatureSpellsFrom { get; set; }

        public const int MaxRank = 10;

        /// <summary>Slots at a spell rank (1–10) for a character of this level.</summary>
        public int SlotsAt(int level, int rank)
        {
            var row = Slots.Single(r => r.Level == level);
            return rank >= 1 && rank <= row.Ranks.Count ? row.Ranks[rank - 1] : 0;
        }

        /// <summary>The highest spell rank with slots at this level (0 if only cantrips).</summary>
        public int HighestRankAt(int level) => Slots.Single(r => r.Level == level).Ranks.Count;

        /// <summary>Spontaneous casters: spells known at a rank (0 = cantrips) at this level.</summary>
        public int RepertoireAt(int level, int rank)
        {
            var row = Repertoire.FirstOrDefault(r => r.Level == level);
            if (row == null)
            {
                return 0;
            }

            return rank == 0 ? row.Cantrips : rank <= row.Ranks.Count ? row.Ranks[rank - 1] : 0;
        }

        internal IEnumerable<string> Check()
        {
            if (Tradition != null && !Known.Traditions.Contains(Tradition))
            {
                yield return $"spellcasting: unknown tradition \"{Tradition}\"";
            }

            foreach (var m in CheckTable(Slots, "slots"))
            {
                yield return m;
            }

            if (Type == CastingType.Spontaneous)
            {
                foreach (var m in CheckTable(Repertoire, "repertoire"))
                {
                    yield return m;
                }
            }
            else if (Repertoire.Count > 0)
            {
                yield return "spellcasting: only spontaneous casters have a repertoire table";
            }

            foreach (var extra in ExtraSlots)
            {
                if (extra.Level < 1 || extra.Level > 20 || extra.Count <= 0 || Checks.IsBlank(extra.Name)
                    || (extra.Rank != ExtraSlotData.Highest && extra.Rank != ExtraSlotData.Each && extra.Rank != ExtraSlotData.Cantrip))
                {
                    yield return $"spellcasting: extra slot \"{extra.Name}\" needs a level 1–20, a count above 0 and rank \"highest\", \"each\" or \"cantrip\"";
                }

                if (extra.Only != null && extra.Only != ExtraSlotData.FromFont && extra.Only != ExtraSlotData.FromCurriculum)
                {
                    yield return $"spellcasting: extra slot \"{extra.Name}\" only must be \"font\" or \"curriculum\"";
                }
            }
        }

        private static IEnumerable<string> CheckTable(List<SpellSlotRowData> rows, string name)
        {
            var levels = rows.Select(r => r.Level).ToList();
            if (!levels.OrderBy(l => l).SequenceEqual(Enumerable.Range(1, 20)))
            {
                yield return $"spellcasting: {name} needs exactly one row for each level 1 to 20";
            }

            foreach (var row in rows)
            {
                if (row.Cantrips < 0 || row.Ranks.Count > MaxRank || row.Ranks.Any(n => n < 0))
                {
                    yield return $"spellcasting: {name} level {row.Level} has a negative count or more than {MaxRank} ranks";
                }
            }
        }
    }

    public sealed class SpellSlotRowData
    {
        [JsonProperty(Required = Required.Always)]
        public int Level { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int Cantrips { get; set; }

        /// <summary>Count at rank 1, rank 2… (shorter lists mean no slots at higher ranks).</summary>
        [JsonProperty(Required = Required.Always)]
        public List<int> Ranks { get; set; }
    }

    /// <summary>A new spellbook: cantrips and rank 1 spells of the player's choice, plus rank 1 spells from the school's curriculum.</summary>
    public sealed class SpellbookStartData
    {
        public int Cantrips { get; set; }

        public int Spells { get; set; }

        public int CurriculumSpells { get; set; }

        /// <summary>Spells added to the spellbook at each new level, of any rank the caster has slots for.</summary>
        public int SpellsPerLevel { get; set; }

        /// <summary>Curriculum spells added when slots of a new rank arrive.</summary>
        public int CurriculumSpellsPerNewRank { get; set; }
    }

    public sealed class ExtraSlotData
    {
        public const string Highest = "highest";
        public const string Each = "each";
        public const string Cantrip = "cantrip";

        /// <summary>What the slot may hold: "font" (the saint's heal or harm) or "curriculum" (the school's spells), or null for anything.</summary>
        public const string FromFont = "font";
        public const string FromCurriculum = "curriculum";

        /// <summary>Level this count starts at (a later entry with the same name replaces it).</summary>
        [JsonProperty(Required = Required.Always)]
        public int Level { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int Count { get; set; }

        /// <summary>"highest" (only the highest rank the character can cast), "each" (every rank they can cast) or "cantrip" (extra prepared cantrips).</summary>
        [JsonProperty(Required = Required.Always)]
        public string Rank { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }

        /// <summary>"font" or "curriculum" to limit what the slot holds; null for anything the caster could prepare.</summary>
        public string Only { get; set; }
    }
}
