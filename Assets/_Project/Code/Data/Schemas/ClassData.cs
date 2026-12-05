using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Progression;
using Crpg.Rules.Statistics;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>A class: HP, key attribute, starting skills, its features and its level 1–20 progression.</summary>
    public sealed class ClassData : ContentItem
    {
        /// <summary>First release a player can pick it in; null for NPC-only.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public int? PlayerSelectableFrom { get; set; }

        /// <summary>HP per level (before Constitution).</summary>
        [JsonProperty(Required = Required.Always)]
        public int HitPoints { get; set; }

        /// <summary>The player picks one as the key attribute.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<CoreAttribute> KeyAttributeOptions { get; set; }

        public SkillTrainingData SkillTraining { get; set; } = new SkillTrainingData();

        /// <summary>Class features, defined here and referenced by ID from <see cref="Levels"/>.</summary>
        public List<ClassFeatureData> Features { get; set; } = new List<ClassFeatureData>();

        [JsonProperty(Required = Required.Always)]
        public List<ClassLevelData> Levels { get; set; }

        public ClassProgression ToProgression()
        {
            return new ClassProgression(Id, Levels.Select(l => new LevelGains(
                l.Level,
                l.Proficiencies.ToDictionary(p => p.Key, p => p.Rank),
                l.Features,
                l.FeatSlots)));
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

            foreach (var m in Checks.Each(SkillTraining.TrainedOneOf, Known.IsSkill, s => $"skillTraining: \"{s}\" is not a skill"))
            {
                yield return m;
            }

            var featureIds = new HashSet<string>(Features.Select(f => f.Id));
            foreach (var m in Checks.Duplicates(Features.Select(f => f.Id), "feature"))
            {
                yield return m;
            }

            foreach (var feature in Features)
            {
                if (!Known.IsId(feature.Id) || !feature.Id.StartsWith("feature.", System.StringComparison.Ordinal))
                {
                    yield return $"feature ID \"{feature.Id}\" must look like feature.<class>.<name>";
                }

                if (Checks.IsBlank(feature.Name) || Checks.IsBlank(feature.Description))
                {
                    yield return $"feature \"{feature.Id}\" needs a name and description";
                }
            }

            foreach (var m in Checks.Duplicates(Levels.Select(l => l.Level.ToString()), "level"))
            {
                yield return m;
            }

            foreach (var level in Levels)
            {
                var where = $"level {level.Level}";
                if (level.Level < 1 || level.Level > 20)
                {
                    yield return $"{where}: levels run 1 to 20";
                }

                foreach (var m in Checks.Each(level.Proficiencies, p => Known.IsProficiencyKey(p.Key), p => $"{where}: unknown proficiency \"{p.Key}\""))
                {
                    yield return m;
                }

                foreach (var m in Checks.Duplicates(level.Proficiencies.Select(p => p.Key), $"{where}: proficiency"))
                {
                    yield return m;
                }

                foreach (var m in Checks.Each(level.Features, featureIds.Contains, f => $"{where}: feature \"{f}\" isn't defined in this class's features"))
                {
                    yield return m;
                }

                foreach (var m in Checks.Each(level.FeatSlots, Known.FeatSlotTypes.Contains, s => $"{where}: unknown feat slot type \"{s}\""))
                {
                    yield return m;
                }
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            foreach (var level in Levels ?? new List<ClassLevelData>())
            {
                foreach (var feat in level.GrantedFeats)
                {
                    yield return new ContentReference($"levels[{level.Level}].grantedFeats", feat, typeof(FeatData));
                }
            }
        }
    }

    public sealed class SkillTrainingData
    {
        /// <summary>The player becomes trained in one of these.</summary>
        public List<string> TrainedOneOf { get; set; } = new List<string>();

        /// <summary>Further skills of the player's choice (plus Intelligence, if <see cref="AddIntelligence"/>).</summary>
        public int AdditionalSkills { get; set; }

        public bool AddIntelligence { get; set; } = true;
    }

    public sealed class ClassFeatureData
    {
        [JsonProperty(Required = Required.Always)]
        public string Id { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Description { get; set; }
    }

    public sealed class ClassLevelData
    {
        [JsonProperty(Required = Required.Always)]
        public int Level { get; set; }

        public List<ProficiencyGrantData> Proficiencies { get; set; } = new List<ProficiencyGrantData>();

        /// <summary>IDs of this class's features gained at this level.</summary>
        public List<string> Features { get; set; } = new List<string>();

        /// <summary>Feat slots gained: "ancestry", "class", "general" or "skill".</summary>
        public List<string> FeatSlots { get; set; } = new List<string>();

        /// <summary>Specific feats granted outright (e.g. a class that starts with a shield feat).</summary>
        public List<string> GrantedFeats { get; set; } = new List<string>();
    }

    public sealed class ProficiencyGrantData
    {
        /// <summary>Statistic ID or proficiency key, e.g. "perception", "weapon.martial", "armor.light".</summary>
        [JsonProperty(Required = Required.Always)]
        public string Key { get; set; }

        [JsonProperty(Required = Required.Always)]
        public ProficiencyRank Rank { get; set; }
    }
}
