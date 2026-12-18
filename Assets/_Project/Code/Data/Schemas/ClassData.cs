using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Dice;
using Crpg.Rules.Progression;
using Crpg.Rules.Statistics;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>A class: HP, key attribute, starting skills, its subclass choices, spellcasting and its level 1–20 progression.</summary>
    public sealed class ClassData : ContentItem
    {
        /// <summary>First release a player can pick it in; null for NPC-only.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public int? PlayerSelectableFrom { get; set; }

        /// <summary>HP per level (before Constitution).</summary>
        [JsonProperty(Required = Required.Always)]
        public int HitPoints { get; set; }

        /// <summary>The player picks one as the key attribute (a subclass can add another option).</summary>
        [JsonProperty(Required = Required.Always)]
        public List<CoreAttribute> KeyAttributeOptions { get; set; }

        public SkillTrainingData SkillTraining { get; set; } = new SkillTrainingData();

        /// <summary>Subclass choices the class makes, e.g. a rogue's racket at level 1.</summary>
        public List<SubclassChoiceData> SubclassChoices { get; set; } = new List<SubclassChoiceData>();

        /// <summary>Spell slots and how the class casts; null for classes that don't cast.</summary>
        public SpellcastingData Spellcasting { get; set; }

        /// <summary>
        /// P-1 (playtest fix 4): a build (build.*) whose weapons, armor, shield and gear a new character of this class
        /// starts with; the Quick Start character's kit, so made and ready-made characters start alike. Optional.
        /// </summary>
        public string StartingKit { get; set; }

        /// <summary>
        /// Z-3 (D12): a new character of this class swaps the kit's first weapon for their saint's favored weapon (a
        /// cleric), when that weapon is in the item data. The kit's own weapon is the fallback.
        /// </summary>
        public bool StartingKitUsesFavoredWeapon { get; set; }

        /// <summary>
        /// HH-1 (G12): the class follows a saint, chosen in creation (cleric; later the champion). A saint's anathema,
        /// its shrine blessings and its dialogue checks follow this flag instead of a class ID.
        /// </summary>
        public bool ChoosesSaint { get; set; }

        /// <summary>True if the class with this ID follows a saint (false for unknown IDs).</summary>
        public static bool FollowsSaint(ContentRegistry registry, string classId) =>
            classId != null && registry != null && registry.TryGet<ClassData>(classId, out var data) && data.ChoosesSaint;

        [JsonProperty(Required = Required.Always)]
        public List<ClassLevelData> Levels { get; set; }

        /// <summary>The class's progression with the chosen subclasses' gains merged in, level by level.</summary>
        public ClassProgression ToProgression(params SubclassData[] subclasses)
        {
            var all = Levels.Concat(subclasses.SelectMany(s => s.Levels));
            return new ClassProgression(Id, all.GroupBy(l => l.Level).Select(Merge));
        }

        private static LevelGains Merge(IGrouping<int, ClassLevelData> levels)
        {
            var proficiencies = new Dictionary<string, ProficiencyRank>();
            foreach (var grant in levels.SelectMany(l => l.Proficiencies))
            {
                if (!proficiencies.TryGetValue(grant.Key, out var rank) || grant.Rank > rank)
                {
                    proficiencies[grant.Key] = grant.Rank;
                }
            }

            return new LevelGains(
                levels.Key,
                proficiencies,
                levels.SelectMany(l => l.Features),
                levels.SelectMany(l => l.FeatSlots),
                levels.Sum(l => l.AttributeBoosts),
                levels.Sum(l => l.SkillIncreases));
        }

        public override IEnumerable<string> CheckFields()
        {
            if (HitPoints <= 0)
            {
                yield return "hitPoints must be above 0";
            }

            if (KeyAttributeOptions.Count == 0)
            {
                yield return "keyAttributeOptions needs at least one attribute";
            }

            foreach (var m in Checks.Each(SkillTraining.TrainedOneOf.Concat(SkillTraining.Trained), Known.IsSkill, s => $"skillTraining: \"{s}\" is not a skill"))
            {
                yield return m;
            }

            foreach (var m in Checks.Duplicates(SubclassChoices.Select(c => c.Key), "subclass choice"))
            {
                yield return m;
            }

            foreach (var choice in SubclassChoices)
            {
                if (!Known.IsId("x." + choice.Key) || Checks.IsBlank(choice.Name) || choice.Level < 1 || choice.Level > 20)
                {
                    yield return $"subclass choice \"{choice.Key}\" needs a lowercase-hyphenated key, a name and a level from 1 to 20";
                }
            }

            if (Spellcasting != null)
            {
                foreach (var m in Spellcasting.Check())
                {
                    yield return m;
                }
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

            foreach (var r in Levels.SelectMany(l => l.References()))
            {
                yield return r;
            }

            if (!string.IsNullOrEmpty(StartingKit))
            {
                yield return new ContentReference("startingKit", StartingKit, typeof(BuildData));
            }
        }
    }

    public sealed class SkillTrainingData
    {
        /// <summary>Skills the class always trains, e.g. Religion for a cleric.</summary>
        public List<string> Trained { get; set; } = new List<string>();

        /// <summary>The player becomes trained in one of these.</summary>
        public List<string> TrainedOneOf { get; set; } = new List<string>();

        /// <summary>Further skills of the player's choice (plus Intelligence, if <see cref="AddIntelligence"/>).</summary>
        public int AdditionalSkills { get; set; }

        public bool AddIntelligence { get; set; } = true;
    }

    public sealed class SubclassChoiceData
    {
        /// <summary>Matches <see cref="SubclassData.Choice"/>, e.g. "racket", "doctrine", "bloodline".</summary>
        [JsonProperty(Required = Required.Always)]
        public string Key { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }

        /// <summary>Level the choice is made at.</summary>
        [JsonProperty(Required = Required.Always)]
        public int Level { get; set; }
    }

    /// <summary>What a class or subclass gains at one level.</summary>
    public sealed class ClassLevelData
    {
        [JsonProperty(Required = Required.Always)]
        public int Level { get; set; }

        public List<ProficiencyGrantData> Proficiencies { get; set; } = new List<ProficiencyGrantData>();

        /// <summary>Class feature IDs (Data/ClassFeatures) gained at this level.</summary>
        public List<string> Features { get; set; } = new List<string>();

        /// <summary>Feat slots gained: "ancestry", "class", "general" or "skill".</summary>
        public List<string> FeatSlots { get; set; } = new List<string>();

        /// <summary>Specific feats granted outright (e.g. a class that starts with a shield feat).</summary>
        public List<string> GrantedFeats { get; set; } = new List<string>();

        /// <summary>Attribute boosts gained (4 at levels 5, 10, 15 and 20).</summary>
        public int AttributeBoosts { get; set; }

        /// <summary>Skill increases gained.</summary>
        public int SkillIncreases { get; set; }

        internal IEnumerable<string> Check()
        {
            var where = $"level {Level}";
            if (Level < 1 || Level > 20)
            {
                yield return $"{where}: levels run 1 to 20";
            }

            if (AttributeBoosts < 0 || SkillIncreases < 0)
            {
                yield return $"{where}: attributeBoosts and skillIncreases can't be negative";
            }

            foreach (var m in Checks.Each(Proficiencies, p => Known.IsProficiencyKey(p.Key), p => $"{where}: unknown proficiency \"{p.Key}\""))
            {
                yield return m;
            }

            foreach (var m in Checks.Duplicates(Proficiencies.Select(p => p.Key), $"{where}: proficiency"))
            {
                yield return m;
            }

            foreach (var m in Checks.Duplicates(Features, $"{where}: feature"))
            {
                yield return m;
            }

            foreach (var m in Checks.Each(FeatSlots, Known.FeatSlotTypes.Contains, s => $"{where}: unknown feat slot type \"{s}\""))
            {
                yield return m;
            }
        }

        internal IEnumerable<ContentReference> References()
        {
            foreach (var feature in Features)
            {
                yield return new ContentReference($"levels[{Level}].features", feature, typeof(ClassFeatureData));
            }

            foreach (var feat in GrantedFeats)
            {
                yield return new ContentReference($"levels[{Level}].grantedFeats", feat, typeof(FeatData));
            }
        }
    }

    public sealed class ProficiencyGrantData
    {
        /// <summary>Statistic ID or proficiency key, e.g. "perception", "weapon.martial", "armor.light".</summary>
        [JsonProperty(Required = Required.Always)]
        public string Key { get; set; }

        [JsonProperty(Required = Required.Always)]
        public ProficiencyRank Rank { get; set; }
    }

    /// <summary>
    /// A class feature (Reactive Strike, Sneak Attack, Divine Font…). Its own content item so feats, subclasses and
    /// later systems can refer to it by ID. What it does is described in words until features get structured effects.
    /// </summary>
    public sealed class ClassFeatureData : ContentItem
    {
        [JsonProperty(Required = Required.Always)]
        public string ClassId { get; set; }

        /// <summary>HH-3: a feature a class feat hands out rather than a class level (the witch's lessons, picked through Basic Lesson).</summary>
        public string GrantedByFeat { get; set; }

        /// <summary>HH-3: focus spells the feature gives (the bard's composition cantrips, a witch's lesson hex).</summary>
        public List<string> FocusSpells { get; set; } = new List<string>();

        /// <summary>Precision damage dice added against off-guard targets (sneak attack), e.g. "1d6"; null if none.</summary>
        public string PrecisionDiceVsOffGuard { get; set; }

        /// <summary>Levels at which <see cref="PrecisionDiceVsOffGuard"/> gains one more die.</summary>
        public List<int> PrecisionDiceIncreaseLevels { get; set; } = new List<int>();

        /// <summary>The precision dice at a given level, or null if the feature gives none.</summary>
        public DiceExpression PrecisionDiceAt(int level)
        {
            if (PrecisionDiceVsOffGuard == null)
            {
                return null;
            }

            var dice = DiceExpression.Parse(PrecisionDiceVsOffGuard);
            return new DiceExpression(dice.Count + PrecisionDiceIncreaseLevels.Count(l => l <= level), dice.Sides);
        }

        /// <summary>"1", "2", "3", "free" or "reaction" if the feature is an action; null if it's passive.</summary>
        public string Actions { get; set; }

        public string Trigger { get; set; }

        /// <summary>A pick the player makes when gaining the feature (a weapon group, a class feat); null for none.</summary>
        public FeatureChoiceData Choice { get; set; }

        /// <summary>HH-1: an action this feature adds whose rules are data (Rage, Hunt Prey...).</summary>
        public FeatActionData ActionRules { get; set; }

        /// <summary>HH-1 (G5): a reaction whose trigger and effect are data (Retributive Strike...).</summary>
        public FeatReactionData Reaction { get; set; }

        /// <summary>HH-1 (G2): a counted resource the feature gives (versatile vials...).</summary>
        public ResourcePoolData Resource { get; set; }

        public override IEnumerable<string> CheckFields()
        {
            if (Choice != null && Choice.Kind != FeatureChoiceData.WeaponGroup && Choice.Kind != FeatureChoiceData.ClassFeat)
            {
                yield return $"choice.kind \"{Choice.Kind}\" must be {FeatureChoiceData.WeaponGroup} or {FeatureChoiceData.ClassFeat}";
            }

            if (Choice?.Kind == FeatureChoiceData.ClassFeat && Choice.MaxFeatLevel < 1)
            {
                yield return "choice.maxFeatLevel must be 1 or more for a class-feat choice";
            }

            foreach (var problem in ActionRules?.Problems() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in (Reaction?.Problems() ?? Enumerable.Empty<string>()).Concat(Resource?.Problems() ?? Enumerable.Empty<string>()))
            {
                yield return problem;
            }

            if (Actions != null && !Known.ActionCosts.Contains(Actions))
            {
                yield return $"actions \"{Actions}\" must be 1, 2, 3, free or reaction";
            }

            if (Actions == "reaction" && Checks.IsBlank(Trigger))
            {
                yield return "a reaction needs a trigger";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var spell in FocusSpells)
            {
                yield return new ContentReference("focusSpells", spell, typeof(SpellData));
            }

            yield return new ContentReference("classId", ClassId, typeof(ClassData));
            foreach (var r in ActionRules?.References() ?? Enumerable.Empty<ContentReference>())
            {
                yield return r;
            }
        }
    }

    /// <summary>
    /// What a class feature asks the player to pick when it's gained: a weapon group (Fighter Weapon Mastery) or a class
    /// feat up to a level (Combat Flexibility). Recorded in the build's level-up entry under the feature's ID.
    /// </summary>
    public sealed class FeatureChoiceData
    {
        public const string WeaponGroup = "weapon-group";
        public const string ClassFeat = "class-feat";

        [JsonProperty(Required = Required.Always)]
        public string Kind { get; set; }

        /// <summary>Class feats only: the highest feat level allowed.</summary>
        public int MaxFeatLevel { get; set; }
    }
}
