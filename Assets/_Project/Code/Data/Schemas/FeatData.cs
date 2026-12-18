using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Statistics;
using Newtonsoft.Json;

namespace Crpg.Data
{
    public enum FeatType
    {
        Ancestry,
        Class,
        General,
        Skill,

        /// <summary>
        /// T-4: given by the story, never picked at level up (the Mark's gifts, a rite's blessing). Kept in
        /// <see cref="BuildData.StoryFeats"/>.
        /// </summary>
        Story,
    }

    public sealed class FeatData : ContentItem
    {
        /// <summary>A-4: rules for saves against effects with certain traits (Forlorn, Unwavering Mien).</summary>
        public List<SaveRuleData> SaveRules { get; set; } = new List<SaveRuleData>();

        /// <summary>BB-7: changes to the owner's castings of certain spells (Healing Hands, Sap Life, Panic the Dead).</summary>
        public List<FeatSpellRuleData> SpellRules { get; set; } = new List<FeatSpellRuleData>();

        /// <summary>HH-1: an action this feat adds whose rules are data (a stance, a rage-like state, a one-turn boost).</summary>
        public FeatActionData ActionRules { get; set; }

        /// <summary>HH-1 (G5): a reaction whose trigger and effect are data.</summary>
        public FeatReactionData Reaction { get; set; }

        /// <summary>HH-2: feats this feat gives outright (each without a choice of its own), e.g. Hobnobber.</summary>
        public List<string> GrantsFeats { get; set; } = new List<string>();

        /// <summary>HH-2: vision the feat gives ("low-light" or "darkvision"), kept only if better than the hero's.</summary>
        public string Vision { get; set; }

        /// <summary>HH-2: a hero who already has low-light vision gets darkvision instead (Adapted Eyes-style feats).</summary>
        public bool VisionUpgrade { get; set; }

        /// <summary>BB-7: a Strike this feat adds to the action bar, with what it does on a hit (Combat Grab, Brutish Shove).</summary>
        public FeatStrikeData Strike { get; set; }

        /// <summary>A-3: difficult terrain this lets its owner ignore (null for none).</summary>
        public TerrainIgnoreData IgnoresDifficultTerrain { get; set; }

        [JsonProperty(Required = Required.Always)]
        public int Level { get; set; }

        [JsonProperty(Required = Required.Always)]
        public FeatType FeatType { get; set; }

        /// <summary>"1", "2", "3", "free", "reaction", or a range like "1-3"; null for a passive feat.</summary>
        public string Actions { get; set; }

        public string Trigger { get; set; }

        public string Frequency { get; set; }

        /// <summary>What must be true to use it (holding a shield, being in a stance...), in our words.</summary>
        public string Requirements { get; set; }

        /// <summary>What a character needs before taking it. All must be met.</summary>
        public List<FeatPrerequisite> Prerequisites { get; set; } = new List<FeatPrerequisite>();

        /// <summary>The parts of the feat the engine applies by itself. Empty when it's all text for now.</summary>
        public List<FeatEffect> Effects { get; set; } = new List<FeatEffect>();

        /// <summary>
        /// True when the description has rules the engine doesn't apply yet (new actions, reactions, spell changes...).
        /// Lets us find and implement them later.
        /// </summary>
        public bool NeedsEngineSupport { get; set; }

        /// <summary>Can be taken more than once (usually choosing something different each time).</summary>
        public bool Repeatable { get; set; }

        /// <summary>Something the player picks when taking the feat (a skill, a save, a feat...); null for none.</summary>
        public FeatChoiceData Choice { get; set; }

        /// <summary>The focus spell this feat grants (each one also adds a Focus Point, up to 3).</summary>
        public FocusSpellGrantData FocusSpell { get; set; }

        /// <summary>Extra cantrips (Cantrip Expansion): a prepared caster prepares this many more; a spontaneous one picks them (choice kind cantrip).</summary>
        public int ExtraCantrips { get; set; }

        public override IEnumerable<string> CheckFields()
        {
            if (Level < 1 || Level > 20)
            {
                yield return "level must be 1 to 20";
            }

            if (Vision != null && (Vision == "normal" || !Known.Visions.Contains(Vision)))
            {
                yield return "vision must be low-light or darkvision";
            }

            if (Actions != null && !Known.ActionCosts.Contains(Actions))
            {
                yield return $"actions \"{Actions}\" must be one of {string.Join(", ", Known.ActionCosts)}";
            }

            if (Actions == "reaction" && Checks.IsBlank(Trigger))
            {
                yield return "a reaction needs a trigger";
            }

            foreach (var problem in Prerequisites.SelectMany(p => p.Problems()))
            {
                yield return "prerequisite: " + problem;
            }

            foreach (var problem in Effects.SelectMany(e => e.Problems()))
            {
                yield return "effect: " + problem;
            }

            foreach (var problem in ActionRules?.Problems() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in Reaction?.Problems() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            if (ActionRules != null && (Actions == null || Actions == "reaction"))
            {
                yield return "actionRules needs actions of 1, 2, 3 or free";
            }

            if (Effects.Any(e => e.FromChoice) && Choice == null)
            {
                yield return "an effect uses the choice, but the feat has no choice";
            }

            foreach (var problem in FocusSpell?.Problems() ?? Enumerable.Empty<string>())
            {
                yield return problem;
            }

            foreach (var problem in Choice?.Problems() ?? Enumerable.Empty<string>())
            {
                yield return "choice: " + problem;
            }

            foreach (var problem in SpellRules.SelectMany(r => r.Problems()))
            {
                yield return "spellRules: " + problem;
            }

            if (Strike != null && Actions != "1")
            {
                yield return "a feat with a strike must cost 1 action";
            }
        }

        public override IEnumerable<ContentReference> References()
        {
            return base.References().Concat(Prerequisites.SelectMany(p => p.References())).Concat(SpellRules.SelectMany(r => r.References()))
                .Concat(ActionRules?.References() ?? Enumerable.Empty<ContentReference>())
                .Concat(GrantsFeats.Select(f => new ContentReference("grantsFeats", f, typeof(FeatData))))
                .Concat(FocusSpell?.Spell != null ? new[] { new ContentReference("focusSpell.spell", FocusSpell.Spell, typeof(SpellData)) } : Enumerable.Empty<ContentReference>());
        }
    }

    /// <summary>
    /// One prerequisite. Exactly one kind is set: a feat, a proficiency rank, an attribute minimum, a class feature,
    /// a heritage, a subclass, a list of alternatives (any one will do), or plain text when it can't be checked yet.
    /// </summary>
    public sealed class FeatPrerequisite
    {
        public string Feat { get; set; }

        /// <summary>A proficiency key: "skill.athletics", "perception", "fortitude"...</summary>
        public string Proficiency { get; set; }

        public ProficiencyRank? Rank { get; set; }

        /// <summary>"strength", "dexterity"... with <see cref="Minimum"/> as the modifier needed.</summary>
        public string Attribute { get; set; }

        public int? Minimum { get; set; }

        public string ClassFeature { get; set; }

        public string Heritage { get; set; }

        public string Subclass { get; set; }

        public List<FeatPrerequisite> AnyOf { get; set; }

        public string Text { get; set; }

        private int KindsSet => new object[] { Feat, Proficiency, Attribute, ClassFeature, Heritage, Subclass, AnyOf, Text }.Count(v => v != null);

        public IEnumerable<string> Problems()
        {
            if (KindsSet != 1)
            {
                yield return "set exactly one of feat, proficiency, attribute, classFeature, heritage, subclass, anyOf, text";
                yield break;
            }

            if (Proficiency != null && Rank == null)
            {
                yield return $"proficiency {Proficiency} needs a rank";
            }

            if (Attribute != null && (Minimum == null || !Enum.TryParse<CoreAttribute>(Attribute, true, out _)))
            {
                yield return $"attribute \"{Attribute}\" needs a real attribute name and a minimum";
            }

            if (AnyOf != null)
            {
                if (AnyOf.Count < 2)
                {
                    yield return "anyOf needs at least two alternatives";
                }

                foreach (var problem in AnyOf.SelectMany(a => a.Problems()))
                {
                    yield return problem;
                }
            }

            if (Text != null && Checks.IsBlank(Text))
            {
                yield return "text is blank";
            }
        }

        public IEnumerable<ContentReference> References()
        {
            if (Feat != null)
            {
                yield return new ContentReference("prerequisites.feat", Feat, typeof(FeatData));
            }

            if (ClassFeature != null)
            {
                yield return new ContentReference("prerequisites.classFeature", ClassFeature, typeof(ClassFeatureData));
            }

            if (Heritage != null)
            {
                yield return new ContentReference("prerequisites.heritage", Heritage, typeof(HeritageData));
            }

            if (Subclass != null)
            {
                yield return new ContentReference("prerequisites.subclass", Subclass, typeof(SubclassData));
            }

            foreach (var reference in (AnyOf ?? new List<FeatPrerequisite>()).SelectMany(a => a.References()))
            {
                yield return reference;
            }
        }
    }

    public enum FeatEffectType
    {
        /// <summary>A constant bonus or penalty to statistics, chosen by tag or statistic ID.</summary>
        Modifier,

        /// <summary>Raise a proficiency to at least a rank (becoming trained in a skill, expert in Perception...).</summary>
        Proficiency,

        /// <summary>Extra maximum HP: a flat amount plus an amount per level.</summary>
        HitPoints,

        /// <summary>A change to Speed in feet.</summary>
        Speed,

        /// <summary>Raises both Bulk limits (encumbered and maximum) by the value.</summary>
        BulkLimit,

        /// <summary>Weapon familiarity with the weapon IDs and weapon traits in Targets (martial counts as simple...).</summary>
        WeaponFamiliarity,

        /// <summary>Changes the DC of recovery checks by the value (Toughness: -1).</summary>
        RecoveryCheckDc,

        /// <summary>Raises the dying value that kills by the value (Diehard: 1).</summary>
        DeathThreshold,

        /// <summary>Frightened drops by the value at the end of each turn instead of by 1 (Dwarven Doughtiness: 2).</summary>
        FrightenedRecovery,

        /// <summary>Ignore armor's Speed penalty, and take the value off other Speed penalties (Unburdened Iron: 5).</summary>
        UnburdenedSpeed,

        /// <summary>Trained in the next armor category (light, then medium, then heavy); expert from level 13 (Armor Proficiency).</summary>
        NextArmorTraining,

        /// <summary>Trained in martial weapons; expert from level 11 (Weapon Proficiency).</summary>
        MartialWeaponTraining,

        /// <summary>A-4: successful saves against an ongoing poison or disease lower its stage further (Fast Recovery).</summary>
        FastAfflictionRecovery,

        /// <summary>BB-7: untrained skill checks add part of the level as their proficiency bonus (Untrained Improvisation).</summary>
        UntrainedImprovisation,
    }

    public enum FeatChoiceKind
    {
        /// <summary>A skill (Skill Training, Natural Skill).</summary>
        Skill,

        /// <summary>A Lore skill (Additional Lore).</summary>
        Lore,

        /// <summary>Fortitude, Reflex, Will or Perception (Canny Acumen).</summary>
        Save,

        /// <summary>A weapon, by content ID (Weapon Proficiency's advanced weapon, Unconventional Weaponry).</summary>
        Weapon,

        /// <summary>Another feat the character gains (General Training, Natural Ambition, Ancestral Paragon).</summary>
        Feat,

        /// <summary>An ancestry whose ancestry feats become available (Adopted Ancestry).</summary>
        Ancestry,

        /// <summary>One of the saint's domains, by content ID (Domain Initiate, Advanced Domain).</summary>
        Domain,

        /// <summary>A cantrip from the character's tradition list (Cantrip Expansion for a spontaneous caster).</summary>
        Cantrip,

        /// <summary>HH-1 (G3): an animal companion type (the druid's and ranger's Animal Companion feats).</summary>
        AnimalCompanion,
    }

    /// <summary>What a feat asks the player to pick, and which options are allowed.</summary>
    public sealed class FeatChoiceData
    {
        [JsonProperty(Required = Required.Always)]
        public FeatChoiceKind Kind { get; set; }

        /// <summary>How many different picks (Natural Skill: 2).</summary>
        public int Count { get; set; } = 1;

        /// <summary>Skill and Lore: only skills the character isn't trained in yet.</summary>
        public bool Untrained { get; set; }

        /// <summary>HH-2, Skill: only these skills (Lizardfolk Lore: Nature or Occultism); empty for any.</summary>
        public List<string> Options { get; set; } = new List<string>();

        /// <summary>Feat: the slot the granted feat must fit ("general", "class", "ancestry").</summary>
        public string FeatSlot { get; set; }

        /// <summary>Feat: highest level of feat allowed.</summary>
        public int MaxFeatLevel { get; set; } = 1;

        /// <summary>Weapon: allowed categories ("simple", "martial", "advanced"); empty for any.</summary>
        public List<string> WeaponCategories { get; set; } = new List<string>();

        /// <summary>Weapon: only weapons with an ancestry's trait (Unconventional Weaponry).</summary>
        public bool AncestryWeapon { get; set; }

        /// <summary>Optional only while this proficiency is below trained (Weapon Proficiency's advanced weapon).</summary>
        public string RequiredWhenTrainedIn { get; set; }

        public IEnumerable<string> Problems()
        {
            if (Count < 1)
            {
                yield return "count must be at least 1";
            }

            if (Kind == FeatChoiceKind.Feat && Checks.IsBlank(FeatSlot))
            {
                yield return "a feat choice needs a featSlot";
            }
        }
    }

    /// <summary>A rule change the engine applies by itself when a character has the feat.</summary>
    public sealed class FeatEffect
    {
        /// <summary>
        /// Apply to each value the player picked (the feat's choice) instead of to Key or Targets: a skill, save,
        /// Lore or weapon ID.
        /// </summary>
        public bool FromChoice { get; set; }

        /// <summary>Only from this character level (Canny Acumen's master rank at 17th).</summary>
        public int MinLevel { get; set; }

        /// <summary>
        /// BB-7: only while the character meets all of these (Intimidating Prowess's bigger bonus at Strength +5 and
        /// master Intimidation). Attribute and proficiency requirements only.
        /// </summary>
        public List<FeatPrerequisite> Requires { get; set; } = new List<FeatPrerequisite>();

        [JsonProperty(Required = Required.Always)]
        public FeatEffectType Type { get; set; }

        /// <summary>Modifier value, flat HP, or Speed change.</summary>
        public int Value { get; set; }

        /// <summary>For HitPoints: extra HP per character level.</summary>
        public int PerLevel { get; set; }

        /// <summary>For Modifier: circumstance, status, item or untyped.</summary>
        public ModifierTypeName BonusType { get; set; } = ModifierTypeName.Untyped;

        /// <summary>For Modifier: statistic tags or IDs it applies to ("will", "initiative", "skill.medicine"...).</summary>
        public List<string> Targets { get; set; } = new List<string>();

        /// <summary>For Proficiency: the key ("skill.athletics", "perception", "weapon.martial"...).</summary>
        public string Key { get; set; }

        public ProficiencyRank Rank { get; set; } = ProficiencyRank.Trained;

        public IEnumerable<string> Problems()
        {
            foreach (var problem in Requires.SelectMany(r => r.Problems()))
            {
                yield return "requires: " + problem;
            }

            if (Requires.Any(r => r.Attribute == null && r.Proficiency == null))
            {
                yield return "requires: only attribute and proficiency requirements are supported";
            }

            switch (Type)
            {
                case FeatEffectType.Modifier:
                    if (Value == 0 || Targets.Count == 0)
                    {
                        yield return "a modifier needs a non-zero value and at least one target";
                    }

                    break;
                case FeatEffectType.Proficiency:
                    if (Checks.IsBlank(Key) && !FromChoice)
                    {
                        yield return "a proficiency effect needs a key";
                    }

                    break;
                case FeatEffectType.HitPoints:
                    if (Value == 0 && PerLevel == 0)
                    {
                        yield return "a hit point effect needs a value or perLevel";
                    }

                    break;
                case FeatEffectType.WeaponFamiliarity:
                    if (Targets.Count == 0 && !FromChoice)
                    {
                        yield return "weapon familiarity needs weapon IDs or traits in targets";
                    }

                    break;
                case FeatEffectType.Speed:
                case FeatEffectType.BulkLimit:
                case FeatEffectType.RecoveryCheckDc:
                case FeatEffectType.DeathThreshold:
                case FeatEffectType.FrightenedRecovery:
                    if (Value == 0)
                    {
                        yield return $"a {Type} effect needs a value";
                    }

                    break;
            }
        }
    }

    /// <summary>
    /// BB-7: how a feat changes its owner's castings of the listed spells. Each part is optional, so one feat can carry
    /// one rule (Healing Hands: bigger dice) or several.
    /// </summary>
    public sealed class FeatSpellRuleData
    {
        /// <summary>The spells it applies to, by content ID.</summary>
        public List<string> Spells { get; set; } = new List<string>();

        /// <summary>The spell's healing dice use this many sides instead (Healing Hands and Harming Hands: 10).</summary>
        public int HealingDieSides { get; set; }

        /// <summary>
        /// When the casting damaged at least one living creature, the caster regains HP equal to the spell's rank, once
        /// per casting; a caster who isn't living gains nothing (Sap Life).
        /// </summary>
        public bool CasterHealsRankOnDamage { get; set; }

        /// <summary>
        /// When the casting heals a single creature, one more living ally in the spell's range regains HP equal to the
        /// spell's rank (Communal Healing).
        /// </summary>
        public bool AnotherHealsRank { get; set; }

        /// <summary>What also happens to creatures the spell harmed, by the degree of their save (Panic the Dead).</summary>
        public List<SpellOutcomeData> HarmedOutcomes { get; set; } = new List<SpellOutcomeData>();

        public IEnumerable<string> Problems()
        {
            if (Spells.Count == 0)
            {
                yield return "needs at least one spell";
            }

            if (HealingDieSides != 0 && HealingDieSides < 2)
            {
                yield return "healingDieSides must be a die size";
            }

            if (HealingDieSides == 0 && !CasterHealsRankOnDamage && !AnotherHealsRank && HarmedOutcomes.Count == 0)
            {
                yield return "the rule changes nothing";
            }

            foreach (var problem in HarmedOutcomes.SelectMany(o => o.Problems()))
            {
                yield return problem;
            }
        }

        public IEnumerable<ContentReference> References()
        {
            foreach (var spell in Spells)
            {
                yield return new ContentReference("spellRules.spells", spell, typeof(SpellData));
            }

            foreach (var condition in HarmedOutcomes.Where(o => o.Condition != null))
            {
                yield return new ContentReference("spellRules.harmedOutcomes", condition.Condition, typeof(ConditionData));
            }
        }
    }

    /// <summary>
    /// BB-7: a melee Strike a feat adds (1 action), with its requirements and what it does besides the Strike's own
    /// damage. Each feat's numbers stay in its data; the engine only knows the parts.
    /// </summary>
    public sealed class FeatStrikeData
    {
        /// <summary>Press: usable only after another attack this turn.</summary>
        public bool Press { get; set; }

        /// <summary>Needs a free hand, with the target inside that hand's reach (5 feet).</summary>
        public bool NeedsFreeHand { get; set; }

        /// <summary>Needs a melee weapon held in two hands.</summary>
        public bool NeedsTwoHandedWeapon { get; set; }

        /// <summary>On a hit the target is grabbed until the end of the attacker's next turn or until it Escapes.</summary>
        public bool GrabOnHit { get; set; }

        /// <summary>On a hit, a target the attacker's size or smaller is Shoved 5 feet (10 on a critical hit), with no check.</summary>
        public bool ShoveOnHit { get; set; }

        /// <summary>On a hit, a target the attacker's size or smaller is off-guard until the end of the attacker's turn.</summary>
        public bool OffGuardOnHit { get; set; }

        /// <summary>On a failure (not a critical failure) the target is off-guard until the end of the attacker's turn.</summary>
        public bool OffGuardOnFailure { get; set; }
    }

    /// <summary>Bonus types as written in data (the engine's Base type isn't allowed for content).</summary>
    public enum ModifierTypeName
    {
        Untyped,
        Circumstance,
        Status,
        Item,
    }

    /// <summary>
    /// Which focus spell a feat grants: from the domain the player picked for this feat (cleric), or from the
    /// character's subclass (a sorcerer's bloodline, a wizard's school).
    /// </summary>
    public sealed class FocusSpellGrantData
    {
        public const string FromDomain = "domain";
        public const string FromSubclass = "subclass";

        /// <summary>HH-3: a named focus spell (Cackle, Lingering Composition), given in <see cref="Spell"/>.</summary>
        public const string FromSpell = "spell";
        public const string Initial = "initial";
        public const string Advanced = "advanced";
        public const string Greater = "greater";

        [JsonProperty(Required = Required.Always)]
        public string From { get; set; }

        public string Which { get; set; }

        /// <summary>For <see cref="FromSpell"/>: the focus spell's ID.</summary>
        public string Spell { get; set; }

        public IEnumerable<string> Problems()
        {
            if (From != FromDomain && From != FromSubclass && From != FromSpell)
            {
                yield return "focusSpell.from must be \"domain\", \"subclass\" or \"spell\"";
            }

            if (From == FromSpell)
            {
                if (string.IsNullOrEmpty(Spell))
                {
                    yield return "focusSpell.spell is needed when from is \"spell\"";
                }

                yield break;
            }

            if (Which != Initial && Which != Advanced && Which != Greater)
            {
                yield return "focusSpell.which must be \"initial\", \"advanced\" or \"greater\"";
            }
        }
    }
}
