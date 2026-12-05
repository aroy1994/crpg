using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Statistics;
using Newtonsoft.Json;

namespace Crpg.Data
{
    public sealed class AncestryData : ContentItem
    {
        [JsonProperty(Required = Required.AllowNull)]
        public int? PlayerSelectableFrom { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int HitPoints { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Size { get; set; }

        /// <summary>Land Speed in feet.</summary>
        [JsonProperty(Required = Required.Always)]
        public int Speed { get; set; }

        /// <summary>Attribute names, or "free" for a boost the player chooses.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<string> AttributeBoosts { get; set; }

        public List<string> AttributeFlaws { get; set; } = new List<string>();

        public List<string> Languages { get; set; } = new List<string>();

        /// <summary>Extra languages equal to the Intelligence modifier.</summary>
        public bool AdditionalLanguagesFromIntelligence { get; set; } = true;

        public string Vision { get; set; } = "normal";

        public override IEnumerable<string> CheckFields()
        {
            if (HitPoints <= 0)
            {
                yield return "hitPoints must be above 0";
            }

            if (Speed <= 0)
            {
                yield return "speed must be above 0";
            }

            if (!Known.Sizes.Contains(Size))
            {
                yield return $"unknown size \"{Size}\"";
            }

            if (!Known.Visions.Contains(Vision))
            {
                yield return $"unknown vision \"{Vision}\"";
            }

            foreach (var m in Checks.Each(AttributeBoosts, b => b == "free" || Known.IsAttribute(b), b => $"attributeBoosts: \"{b}\" is not an attribute or \"free\""))
            {
                yield return m;
            }

            foreach (var m in Checks.Each(AttributeFlaws, Known.IsAttribute, f => $"attributeFlaws: \"{f}\" is not an attribute"))
            {
                yield return m;
            }
        }
    }

    public sealed class HeritageData : ContentItem
    {
        /// <summary>The ancestry this heritage belongs to; null for a versatile heritage any ancestry can take.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string AncestryId { get; set; }

        /// <summary>Extra feat slots the heritage gives (e.g. a general feat).</summary>
        public List<string> GrantedFeatSlots { get; set; } = new List<string>();

        public override IEnumerable<string> CheckFields()
        {
            return Checks.Each(GrantedFeatSlots, Known.FeatSlotTypes.Contains, s => $"grantedFeatSlots: unknown feat slot type \"{s}\"");
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            if (AncestryId != null)
            {
                yield return new ContentReference("ancestryId", AncestryId, typeof(AncestryData));
            }
        }
    }

    public sealed class BackgroundData : ContentItem
    {
        /// <summary>The player picks one of these for a boost.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<CoreAttribute> AttributeBoostOptions { get; set; }

        /// <summary>A second boost to any attribute.</summary>
        public bool FreeAttributeBoost { get; set; } = true;

        [JsonProperty(Required = Required.Always)]
        public List<string> TrainedSkills { get; set; }

        /// <summary>Lore topic the background trains, e.g. "mining" (becomes skill.lore.mining).</summary>
        public string LoreTopic { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string SkillFeat { get; set; }

        public override IEnumerable<string> CheckFields()
        {
            if (AttributeBoostOptions.Count == 0)
            {
                yield return "attributeBoostOptions needs at least one attribute";
            }

            foreach (var m in Checks.Each(TrainedSkills, Known.IsSkill, s => $"trainedSkills: \"{s}\" is not a skill"))
            {
                yield return m;
            }

            if (LoreTopic != null && !Known.IsId("lore." + LoreTopic))
            {
                yield return $"loreTopic \"{LoreTopic}\" must be lowercase-hyphenated";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            foreach (var r in base.References())
            {
                yield return r;
            }

            yield return new ContentReference("skillFeat", SkillFeat, typeof(FeatData));
        }
    }

    public enum FeatType
    {
        Ancestry,
        Class,
        General,
        Skill,
    }

    public sealed class FeatData : ContentItem
    {
        [JsonProperty(Required = Required.Always)]
        public int Level { get; set; }

        [JsonProperty(Required = Required.Always)]
        public FeatType FeatType { get; set; }

        /// <summary>"1", "2", "3", "free" or "reaction"; null for a passive feat.</summary>
        public string Actions { get; set; }

        public string Trigger { get; set; }

        public string Frequency { get; set; }

        /// <summary>Prerequisites, described in words for now (structured checks come with character building).</summary>
        public List<string> Prerequisites { get; set; } = new List<string>();

        public override IEnumerable<string> CheckFields()
        {
            if (Level < 1 || Level > 20)
            {
                yield return "level must be 1 to 20";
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
    }
}
