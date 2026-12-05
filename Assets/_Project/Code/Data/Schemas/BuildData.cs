using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Statistics;
using Newtonsoft.Json;

namespace Crpg.Data
{
    /// <summary>
    /// A ready-made character: every choice a player makes at creation, recorded as data (quick-start characters,
    /// companions, test parties). <see cref="CharacterFactory"/> turns it into an engine character.
    /// </summary>
    public sealed class BuildData : ContentItem
    {
        [JsonProperty(Required = Required.Always)]
        public string AncestryId { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string HeritageId { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string BackgroundId { get; set; }

        [JsonProperty(Required = Required.Always)]
        public string ClassId { get; set; }

        /// <summary>One subclass for each of the class's subclass choices (racket, doctrine, bloodline…).</summary>
        public List<string> SubclassIds { get; set; } = new List<string>();

        /// <summary>The companion this build is for, if any.</summary>
        public string CompanionId { get; set; }

        public int Level { get; set; } = 1;

        [JsonProperty(Required = Required.Always)]
        public BuildBoostsData Boosts { get; set; }

        /// <summary>Skills trained by the player's own choices (class extras, heritage); class, background and subclass skills are added automatically.</summary>
        public List<string> TrainedSkills { get; set; } = new List<string>();

        /// <summary>Feats chosen for the build's feat slots (granted feats come from class data).</summary>
        public List<string> Feats { get; set; } = new List<string>();

        public List<string> Weapons { get; set; } = new List<string>();

        public string Armor { get; set; }

        public string Shield { get; set; }

        public List<string> Gear { get; set; } = new List<string>();

        public override IEnumerable<string> CheckFields()
        {
            if (Level < 1 || Level > 20)
            {
                yield return "level must be 1 to 20";
            }

            if (Boosts.Free.Count != 4 || Boosts.Free.Distinct().Count() != 4)
            {
                yield return "boosts.free needs four different attributes";
            }

            foreach (var m in Checks.Each(TrainedSkills, Known.IsSkill, s => $"trainedSkills: \"{s}\" is not a skill"))
            {
                yield return m;
            }

            foreach (var m in Checks.Duplicates(TrainedSkills, "trainedSkills"))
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

            yield return new ContentReference("ancestryId", AncestryId, typeof(AncestryData));
            yield return new ContentReference("heritageId", HeritageId, typeof(HeritageData));
            yield return new ContentReference("backgroundId", BackgroundId, typeof(BackgroundData));
            yield return new ContentReference("classId", ClassId, typeof(ClassData));
            foreach (var id in SubclassIds)
            {
                yield return new ContentReference("subclassIds", id, typeof(SubclassData));
            }

            if (CompanionId != null)
            {
                yield return new ContentReference("companionId", CompanionId, typeof(CompanionData));
            }

            foreach (var id in Feats)
            {
                yield return new ContentReference("feats", id, typeof(FeatData));
            }

            foreach (var id in Weapons)
            {
                yield return new ContentReference("weapons", id, typeof(WeaponData));
            }

            if (Armor != null)
            {
                yield return new ContentReference("armor", Armor, typeof(ArmorData));
            }

            if (Shield != null)
            {
                yield return new ContentReference("shield", Shield, typeof(ShieldData));
            }

            foreach (var id in Gear)
            {
                yield return new ContentReference("gear", id, typeof(ItemData));
            }
        }
    }

    /// <summary>The attribute boosts chosen at creation (all at once, as the rules do it).</summary>
    public sealed class BuildBoostsData
    {
        /// <summary>The ancestry's free boosts, in order.</summary>
        public List<CoreAttribute> Ancestry { get; set; } = new List<CoreAttribute>();

        /// <summary>True to take the "two free boosts, no flaw" option instead of the ancestry's listed boosts.</summary>
        public bool AncestryTwoFree { get; set; }

        [JsonProperty(Required = Required.Always)]
        public CoreAttribute Background { get; set; }

        public CoreAttribute? BackgroundFree { get; set; }

        /// <summary>The class's key attribute (one of its options, or the subclass's).</summary>
        [JsonProperty(Required = Required.Always)]
        public CoreAttribute Key { get; set; }

        /// <summary>The four free boosts every character gets at 1st level.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<CoreAttribute> Free { get; set; }
    }
}
