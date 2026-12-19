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

        /// <summary>
        /// T-4: feats the story gave this character (the Mark's gifts, a rite's blessing), not taken in a slot. Saved with
        /// the build; older saves have none.
        /// </summary>
        public List<string> StoryFeats { get; set; } = new List<string>();

        public List<string> Weapons { get; set; } = new List<string>();

        public string Armor { get; set; }

        public string Shield { get; set; }

        public List<string> Gear { get; set; } = new List<string>();

        /// <summary>Which of the gear is worn (invested): a worn magic item's constant bonuses apply only then.</summary>
        public List<string> Worn { get; set; } = new List<string>();

        /// <summary>The cleric's saint (gives the divine skill and favored weapon).</summary>
        public string SaintId { get; set; }

        /// <summary>The weapon group a fighter picks at Fighter Weapon Mastery (level 5), e.g. "sword".</summary>
        public string WeaponGroup { get; set; }

        /// <summary>The skill picked for a heritage that trains one (Skilled Human).</summary>
        public string HeritageSkill { get; set; }

        /// <summary>
        /// Spells chosen at creation: a sorcerer's repertoire or a wizard's spellbook (each at its own rank). Prepared
        /// casters choose what to prepare each day instead (see the party member's preparation).
        /// </summary>
        public List<string> Spells { get; set; } = new List<string>();

        /// <summary>The subclass variant picked, by name (a draconic exemplar's tradition, an elemental influence).</summary>
        public string SubclassVariant { get; set; }

        /// <summary>A prepared caster's first preparation (cantrips, then spells in slot order); later days reuse the last one.</summary>
        public BuildPreparationData Prepared { get; set; }

        /// <summary>A spontaneous caster's signature spells (one per rank, from level 3).</summary>
        public List<string> SignatureSpells { get; set; } = new List<string>();

        /// <summary>What was picked for level-1 feats that ask for a choice, in the order the feats are listed.</summary>
        public List<BuildFeatChoiceData> FeatChoices { get; set; } = new List<BuildFeatChoiceData>();

        /// <summary>Choices made at each level after 1st, in level order.</summary>
        public List<BuildLevelUpData> LevelUps { get; set; } = new List<BuildLevelUpData>();

        public BuildAppearanceData Appearance { get; set; }

        /// <summary>A portrait ID ("portrait.…") or a custom image as "file:" plus its path.</summary>
        public string Portrait { get; set; }

        /// <summary>
        /// HH-12: languages picked at creation on top of the ancestry's own (Intelligence extras, a human's extra one), by
        /// language data ID. Builds and saves from before HH-12 have none.
        /// </summary>
        public List<string> Languages { get; set; } = new List<string>();

        /// <summary>HH-12: pronouns as the player wrote or picked them ("she/her"); null if not given. No rules effect.</summary>
        public string Pronouns { get; set; }

        /// <summary>HH-12: age in years; null if not given. No rules effect (Player Core, step 10).</summary>
        public int? Age { get; set; }

        /// <summary>HH-12: the voice set's ID (see CreationCatalog.Voices until HH-11's voice sets); null for none.</summary>
        public string Voice { get; set; }

        /// <summary>A deep copy (through JSON, so it always matches what a save would hold).</summary>
        public BuildData Clone()
        {
            return JsonConvert.DeserializeObject<BuildData>(ToJson(), ContentLoader.Settings);
        }

        /// <summary>The build as JSON, using content IDs only (the "export character" debug button; part of saves later).</summary>
        public string ToJson()
        {
            return JsonConvert.SerializeObject(this, Formatting.Indented, ContentLoader.Settings);
        }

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

            if (HeritageSkill != null && !Known.IsSkill(HeritageSkill))
            {
                yield return $"heritageSkill: \"{HeritageSkill}\" is not a skill";
            }

            for (var i = 0; i < LevelUps.Count; i++)
            {
                if (LevelUps[i].Level != i + 2 || LevelUps[i].Level > Level)
                {
                    yield return $"levelUps must run 2, 3, 4… up to the build's level (entry {i + 1} is level {LevelUps[i].Level})";
                    break;
                }
            }

            foreach (var m in LevelUps.SelectMany(l => Checks.Each(l.SkillIncreases, Known.IsSkill, s => $"levelUps: \"{s}\" is not a skill")))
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

            foreach (var id in Feats.Concat(LevelUps.SelectMany(l => l.Feats)))
            {
                yield return new ContentReference("feats", id, typeof(FeatData));
            }

            foreach (var choice in LevelUps.SelectMany(l => l.FeatureChoices))
            {
                yield return new ContentReference("levelUps.featureChoices", choice.Feat, typeof(ClassFeatureData));
            }

            foreach (var choice in FeatChoices.Concat(LevelUps.SelectMany(l => l.FeatChoices)))
            {
                yield return new ContentReference("featChoices", choice.Feat, typeof(FeatData));
            }

            if (SaintId != null)
            {
                yield return new ContentReference("saintId", SaintId, typeof(SaintData));
            }

            var prepared = Prepared == null ? Enumerable.Empty<string>() : Prepared.Cantrips.Concat(Prepared.Slots).Where(s => s != null);
            foreach (var id in Spells.Concat(SignatureSpells).Concat(LevelUps.SelectMany(l => l.Spells)).Concat(prepared))
            {
                yield return new ContentReference("spells", id, typeof(SpellData));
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

            foreach (var spec in Gear)
            {
                yield return new ContentReference("gear", ItemSpec.ItemId(spec), typeof(ItemData));
                if (ItemSpec.SpellId(spec) != null)
                {
                    yield return new ContentReference("gear spell", ItemSpec.SpellId(spec), typeof(SpellData));
                }
            }

            foreach (var id in Worn)
            {
                yield return new ContentReference("worn", id, typeof(ItemData));
            }
        }
    }

    /// <summary>Spells a prepared caster starts with: cantrips, then one spell per slot in slot order (null leaves a slot empty).</summary>
    public sealed class BuildPreparationData
    {
        public List<string> Cantrips { get; set; } = new List<string>();

        public List<string> Slots { get; set; } = new List<string>();
    }

    /// <summary>What the player chose when reaching one level.</summary>
    public sealed class BuildLevelUpData
    {
        [JsonProperty(Required = Required.Always)]
        public int Level { get; set; }

        /// <summary>Feats for the level's feat slots, in the class data's slot order.</summary>
        public List<string> Feats { get; set; } = new List<string>();

        public List<string> SkillIncreases { get; set; } = new List<string>();

        /// <summary>Attribute boosts (levels 5, 10, 15, 20: four different attributes).</summary>
        public List<CoreAttribute> AttributeBoosts { get; set; } = new List<CoreAttribute>();

        /// <summary>Picks for this level's feats that ask for a choice.</summary>
        public List<BuildFeatChoiceData> FeatChoices { get; set; } = new List<BuildFeatChoiceData>();

        /// <summary>Spells learned at this level: repertoire additions (sorcerer) or spellbook additions (wizard).</summary>
        public List<string> Spells { get; set; } = new List<string>();

        /// <summary>Picks for class features gained at this level that ask for one (Feat holds the feature's ID).</summary>
        public List<BuildFeatChoiceData> FeatureChoices { get; set; } = new List<BuildFeatChoiceData>();
    }

    /// <summary>
    /// What was picked for one feat: skill, save, Lore, weapon or ancestry IDs, or the ID of the feat it grants. A
    /// granted feat that asks for its own choice gets its own entry after this one.
    /// </summary>
    public sealed class BuildFeatChoiceData
    {
        [JsonProperty(Required = Required.Always)]
        public string Feat { get; set; }

        public List<string> Values { get; set; } = new List<string>();
    }

    /// <summary>Appearance preset IDs and colors (hex "#rrggbb"); real models replace the placeholder later.</summary>
    public sealed class BuildAppearanceData
    {
        public string Body { get; set; }

        public string Head { get; set; }

        public string Hair { get; set; }

        public string SkinColor { get; set; }

        public string HairColor { get; set; }

        public string EyeColor { get; set; }

        public string ClothingColor { get; set; }

        /// <summary>
        /// BB-5: for a model body ("body.model.*", <see cref="HeroBodyData"/>): which of its clothes tints is worn, by
        /// the tint's ID; null or empty is the model's own colors. Builds and saves from before BB-5 have none.
        /// </summary>
        public string ClothingTint { get; set; }

        /// <summary>
        /// HH-13: the generated (UMA) look; when the UMA library is built, it is what the hero is shown as. Null in builds
        /// and saves from before HH-13 (the save migration gives them a default look by ancestry).
        /// </summary>
        public AppearanceLookData Look { get; set; }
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

        /// <summary>
        /// HH-12: Player Core's optional voluntary flaws, taken with the ancestry's boosts: each lowers one attribute by 1
        /// and gives nothing back. At most one flaw per attribute (none on an attribute the ancestry already flaws).
        /// </summary>
        public List<CoreAttribute> VoluntaryFlaws { get; set; } = new List<CoreAttribute>();
    }
}
