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

        /// <summary>Extra languages of the player's choice on top of Intelligence (humans get 1).</summary>
        public int AdditionalLanguages { get; set; }

        /// <summary>Abilities every member of the ancestry has (e.g. a halfling's keen eyes), described in words.</summary>
        public List<AncestryFeatureData> Features { get; set; } = new List<AncestryFeatureData>();

        public const string FreeBoost = "free";

        /// <summary>
        /// Applies this ancestry's boosts and flaws. <paramref name="freeBoosts"/> fills its free boosts in order.
        /// With <paramref name="twoFreeBoostsInstead"/>, the ancestry's listed boosts and flaws are replaced by two
        /// free boosts (an option the rules give every ancestry).
        /// </summary>
        public void ApplyBoosts(AttributeSet attributes, IEnumerable<CoreAttribute> freeBoosts, bool twoFreeBoostsInstead = false)
        {
            var free = (freeBoosts ?? Enumerable.Empty<CoreAttribute>()).ToList();
            var boosts = twoFreeBoostsInstead
                ? free
                : AttributeBoosts.Where(b => b != FreeBoost).Select(Parse).Concat(free).ToList();
            var expectedFree = twoFreeBoostsInstead ? 2 : AttributeBoosts.Count(b => b == FreeBoost);
            if (free.Count != expectedFree)
            {
                throw new System.ArgumentException($"{Name} needs {expectedFree} free boosts, got {free.Count}.", nameof(freeBoosts));
            }

            if (boosts.Distinct().Count() != boosts.Count)
            {
                throw new System.ArgumentException($"{Name}'s boosts must go to different attributes.", nameof(freeBoosts));
            }

            foreach (var boost in boosts)
            {
                attributes.Boost(boost);
            }

            if (!twoFreeBoostsInstead)
            {
                foreach (var flaw in AttributeFlaws)
                {
                    attributes.Flaw(Parse(flaw));
                }
            }
        }

        private static CoreAttribute Parse(string name)
        {
            Known.TryParseAttribute(name, out var attribute);
            return attribute;
        }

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

            if (AdditionalLanguages < 0)
            {
                yield return "additionalLanguages can't be negative";
            }

            foreach (var feature in Features)
            {
                if (Checks.IsBlank(feature.Name) || Checks.IsBlank(feature.Description))
                {
                    yield return "every ancestry feature needs a name and description";
                }
            }
        }
    }

    public sealed class AncestryFeatureData
    {
        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string Description { get; set; }
    }

    public sealed class HeritageData : ContentItem
    {
        /// <summary>Legacy (pre-Remaster) heritage: kept so its ID stays valid, but not offered in character creation.</summary>
        public bool Legacy { get; set; }

        public bool IsPlayerSelectable => !Legacy;

        /// <summary>The ancestry this heritage belongs to; null for a versatile heritage any ancestry can take.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string AncestryId { get; set; }

        /// <summary>Extra feat slots the heritage gives (e.g. a general feat).</summary>
        /// <summary>Vision the heritage gives, if better than the ancestry's (e.g. "darkvision"); null to keep the ancestry's.</summary>
        public string Vision { get; set; }

        public List<string> GrantedFeatSlots { get; set; } = new List<string>();

        public override IEnumerable<string> CheckFields()
        {
            if (Vision != null && !Known.Visions.Contains(Vision))
            {
                yield return $"unknown vision \"{Vision}\"";
            }

            foreach (var m in Checks.Each(GrantedFeatSlots, Known.FeatSlotTypes.Contains, s => $"grantedFeatSlots: unknown feat slot type \"{s}\""))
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

        public List<string> TrainedSkills { get; set; } = new List<string>();

        /// <summary>The player becomes trained in one of these (e.g. a scholar's field of study).</summary>
        public List<string> TrainedOneOf { get; set; } = new List<string>();

        /// <summary>The skill a skill feat like Assurance applies to; null if the feat doesn't need one or the player picks.</summary>
        public string SkillFeatSkill { get; set; }

        /// <summary>Applies the background's two boosts: one from <see cref="AttributeBoostOptions"/>, one free.</summary>
        public void ApplyBoosts(AttributeSet attributes, CoreAttribute fromOptions, CoreAttribute? free)
        {
            if (!AttributeBoostOptions.Contains(fromOptions))
            {
                throw new System.ArgumentException($"{Name} can't boost {fromOptions}.", nameof(fromOptions));
            }

            if (FreeAttributeBoost != free.HasValue || free == fromOptions)
            {
                throw new System.ArgumentException($"{Name} needs one free boost to a different attribute.", nameof(free));
            }

            attributes.Boost(fromOptions);
            if (free.HasValue)
            {
                attributes.Boost(free.Value);
            }
        }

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

            foreach (var m in Checks.Each(TrainedOneOf, Known.IsSkill, s => $"trainedOneOf: \"{s}\" is not a skill"))
            {
                yield return m;
            }

            if (TrainedSkills.Count == 0 && TrainedOneOf.Count == 0)
            {
                yield return "a background trains at least one skill (trainedSkills or trainedOneOf)";
            }

            if (SkillFeatSkill != null && !Known.IsSkill(SkillFeatSkill))
            {
                yield return $"skillFeatSkill \"{SkillFeatSkill}\" is not a skill";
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
