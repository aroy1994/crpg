using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Conditions;
using Crpg.Rules.Items;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Progression;
using Crpg.Rules.Statistics;

namespace Crpg.Rules.Creatures
{
    /// <summary>
    /// A player character or companion: statistics come from attribute modifiers, proficiency ranks and level.
    /// Which ancestry and class it has only matters through the numbers passed in (HP, key attribute, ranks),
    /// so the engine never needs to know their names.
    /// </summary>
    public sealed class Character : Creature
    {
        public const int MinLevel = 1;
        public const int MaxLevel = 20;

        public Character(string name, int level, AttributeSet attributes, int ancestryHitPoints, int classHitPoints, CoreAttribute keyAttribute)
            : base(name, ValidateLevel(level))
        {
            Attributes = attributes ?? throw new ArgumentNullException(nameof(attributes));
            AncestryHitPoints = ancestryHitPoints;
            ClassHitPoints = classHitPoints;
            KeyAttribute = keyAttribute;
        }

        public AttributeSet Attributes { get; }

        public override int AttributeModifier(CoreAttribute attribute) => Attributes[attribute];

        public ProficiencyTable Proficiencies { get; } = new ProficiencyTable();

        public int AncestryHitPoints { get; }

        /// <summary>Hit Points the class grants per level (before Constitution).</summary>
        public int ClassHitPoints { get; }

        public ArmorProfile Armor { get; set; } = ArmorProfile.None;

        /// <summary>Ancestry HP + (class HP + Constitution) × level.</summary>
        public override int BaseMaxHitPoints => AncestryHitPoints + BonusHitPoints + ((ClassHitPoints + Attributes[CoreAttribute.Constitution] + BonusHitPointsPerLevel) * Level);

        /// <summary>Extra max HP that doesn't grow with level (from feats or items).</summary>
        public int BonusHitPoints { get; set; }

        /// <summary>Extra max HP per level, e.g. Toughness's +1 per level.</summary>
        public int BonusHitPointsPerLevel { get; set; }

        public void SetLevel(int level)
        {
            Level = ValidateLevel(level);
        }

        /// <summary>The class's level-by-level gains (from content data). Null until a class is assigned.</summary>
        public ClassProgression Progression { get; private set; }

        /// <summary>XP toward the next level (0–999). Stays 0 at max level.</summary>
        public int Experience { get; private set; }

        public IReadOnlyList<string> Features => _features;

        /// <summary>Feat slots gained so far, by type, in the order gained.</summary>
        public IReadOnlyList<string> FeatSlots => _featSlots;

        /// <summary>Attribute boosts gained from levels but not yet assigned.</summary>
        public int PendingAttributeBoosts { get; private set; }

        /// <summary>Skill increases gained from levels but not yet spent.</summary>
        public int PendingSkillIncreases { get; private set; }

        /// <summary>Lowest level at which a skill increase may raise a skill to master.</summary>
        public const int MasterSkillLevel = 7;

        /// <summary>Lowest level at which a skill increase may raise a skill to legendary.</summary>
        public const int LegendarySkillLevel = 15;

        /// <summary>
        /// Assigns a set of level-up boosts. Each set must go to different attributes, so the player
        /// assigns all the boosts from one level together.
        /// </summary>
        public void ApplyAttributeBoosts(params CoreAttribute[] attributes)
        {
            if (attributes == null || attributes.Length == 0)
            {
                throw new ArgumentException("Choose at least one attribute to boost.", nameof(attributes));
            }

            if (attributes.Length > PendingAttributeBoosts)
            {
                throw new InvalidOperationException($"{Name} has {PendingAttributeBoosts} attribute boosts to assign, not {attributes.Length}.");
            }

            if (new HashSet<CoreAttribute>(attributes).Count != attributes.Length)
            {
                throw new ArgumentException("Boosts given together must go to different attributes.", nameof(attributes));
            }

            foreach (var attribute in attributes)
            {
                Attributes.Boost(attribute);
            }

            PendingAttributeBoosts -= attributes.Length;
        }

        /// <summary>Spends a skill increase: untrained → trained → expert, master from level 7, legendary from 15.</summary>
        public ProficiencyRank IncreaseSkill(string skillId)
        {
            if (string.IsNullOrEmpty(skillId) || !skillId.StartsWith("skill.", StringComparison.Ordinal))
            {
                throw new ArgumentException($"\"{skillId}\" is not a skill.", nameof(skillId));
            }

            if (PendingSkillIncreases <= 0)
            {
                throw new InvalidOperationException($"{Name} has no skill increases to spend.");
            }

            var next = Proficiencies[skillId] + 1;
            if (next > ProficiencyRank.Legendary
                || (next == ProficiencyRank.Master && Level < MasterSkillLevel)
                || (next == ProficiencyRank.Legendary && Level < LegendarySkillLevel))
            {
                throw new InvalidOperationException($"{Name} can't raise {skillId} to {Proficiency.Name(next)} at level {Level}.");
            }

            Proficiencies.RaiseTo(skillId, next);
            PendingSkillIncreases--;
            return next;
        }

        private readonly List<string> _features = new List<string>();
        private readonly List<string> _featSlots = new List<string>();

        /// <summary>Assigns the class progression and applies its gains for every level up to the current one.</summary>
        public void SetProgression(ClassProgression progression)
        {
            Progression = progression ?? throw new ArgumentNullException(nameof(progression));
            for (var level = MinLevel; level <= Level; level++)
            {
                Apply(progression.At(level));
            }
        }

        /// <summary>
        /// Adds XP. Every 1,000 gains a level, with the rest carried over. At max level XP is no longer
        /// tracked. Returns the levels gained (usually none or one).
        /// </summary>
        public IReadOnlyList<LevelUp> AddExperience(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "XP can't be negative.");
            }

            var levelUps = new List<LevelUp>();
            if (Level >= MaxLevel)
            {
                return levelUps;
            }

            Experience += amount;
            while (Experience >= ExperienceRules.PerLevel && Level < MaxLevel)
            {
                Experience -= ExperienceRules.PerLevel;
                levelUps.Add(GainLevel());
            }

            if (Level >= MaxLevel)
            {
                Experience = 0;
            }

            return levelUps;
        }

        /// <summary>Gains one level: raises level, applies the class's gains, and raises current HP with max HP.</summary>
        public LevelUp GainLevel()
        {
            if (Level >= MaxLevel)
            {
                throw new InvalidOperationException($"{Name} is already level {MaxLevel}.");
            }

            var maxBefore = MaxHitPoints;
            Level++;
            var gains = Progression?.At(Level) ?? new LevelGains(Level);
            Apply(gains);
            var gained = MaxHitPoints - maxBefore;
            RaiseHitPointsWithMax(gained);
            return new LevelUp(Level, gained, gains);
        }

        private void Apply(LevelGains gains)
        {
            foreach (var proficiency in gains.Proficiencies)
            {
                Proficiencies.RaiseTo(proficiency.Key, proficiency.Value);
            }

            _features.AddRange(gains.Features);
            _featSlots.AddRange(gains.FeatSlots);
            PendingAttributeBoosts += gains.AttributeBoosts;
            PendingSkillIncreases += gains.SkillIncreases;
        }

        protected override IEnumerable<Modifier> BaseModifiers(StatisticDefinition definition)
        {
            yield return AttributeModifier(definition.Attribute, Attributes[definition.Attribute]);
            yield return UntrainedImprovisation && definition.Tags.Contains(StatTags.Skill) && Proficiencies[definition.ProficiencyKey] == ProficiencyRank.Untrained
                ? new Modifier("untrained (improvising)", Proficiency.UntrainedImprovisationBonus(Level), ModifierType.Base)
                : ProficiencyModifier(definition.ProficiencyKey);
            if (ArmorCheckPenaltyApplies(definition))
            {
                yield return new Modifier($"armour check penalty ({Armor.Name})", Armor.CheckPenalty, ModifierType.Untyped);
            }
        }

        /// <summary>
        /// Armor hampers Strength- and Dexterity-based skill checks unless the wearer meets its Strength value.
        /// (Checks with the attack trait, like Shove, are exempt; the engine doesn't tag those yet.)
        /// </summary>
        private bool ArmorCheckPenaltyApplies(StatisticDefinition definition)
        {
            if (Armor.CheckPenalty == 0 || !definition.Tags.Contains(StatTags.Skill))
            {
                return false;
            }

            if (definition.Attribute != CoreAttribute.Strength && definition.Attribute != CoreAttribute.Dexterity)
            {
                return false;
            }

            return !Armor.StrengthRequirement.HasValue || Attributes[CoreAttribute.Strength] < Armor.StrengthRequirement.Value;
        }

        /// <summary>The Speed penalty of the armor worn (negative or 0); see <see cref="IgnoresArmorSpeedPenalty"/>.</summary>
        public int ArmorSpeedPenalty { get; set; }

        /// <summary>Unburdened Iron: armor doesn't slow the character.</summary>
        public bool IgnoresArmorSpeedPenalty { get; set; }

        /// <summary>Extra encumbered and maximum Bulk limits (Hefty Hauler gives 2).</summary>
        public int BulkLimitBonus { get; set; }

        public int EncumberedBulkLimit => BulkRules.EncumberedLimit(Attributes[CoreAttribute.Strength], BulkLimitBonus);

        public int MaximumBulkLimit => BulkRules.MaximumLimit(Attributes[CoreAttribute.Strength], BulkLimitBonus);

        /// <summary>Applies or clears the encumbered condition for what the character carries now.</summary>
        public EncumbranceLevel UpdateEncumbrance(Bulk carried)
        {
            var level = BulkRules.Level(carried, Attributes[CoreAttribute.Strength], BulkLimitBonus);
            if (level == EncumbranceLevel.Unencumbered)
            {
                Conditions.Remove(ConditionCatalog.Encumbered);
            }
            else if (!Conditions.Has(ConditionCatalog.Encumbered))
            {
                AddCondition(ConditionCatalog.Encumbered);
            }

            return level;
        }

        protected override IEnumerable<Modifier> ArmorClassBaseModifiers()
        {
            var dexterity = Attributes[CoreAttribute.Dexterity];
            if (Armor.DexterityCap.HasValue && dexterity > Armor.DexterityCap.Value)
            {
                yield return new Modifier($"Dexterity (capped at {Armor.DexterityCap.Value} by {Armor.Name})", Armor.DexterityCap.Value, ModifierType.Base);
            }
            else
            {
                yield return AttributeModifier(CoreAttribute.Dexterity, dexterity);
            }

            yield return ProficiencyModifier(Armor.ProficiencyKey);
            if (Armor.ItemBonus != 0)
            {
                yield return new Modifier(Armor.Name, Armor.ItemBonus, ModifierType.Item);
            }
        }

        /// <summary>
        /// Weapons (by ID) and weapon traits the character has familiarity with (Dwarven Weapon Familiarity...): for
        /// proficiency, martial ones count as simple and advanced ones as martial.
        /// </summary>
        public ISet<string> WeaponFamiliarities { get; } = new HashSet<string>();

        /// <summary>The favored weapon's content ID (a cleric's saint), ranked by <see cref="ProficiencyKeys.DeityFavoredWeapon"/>.</summary>
        public string FavoredWeaponId { get; set; }

        /// <summary>
        /// The weapon group a fighter chose at Fighter Weapon Mastery (e.g. "sword"). Simple, martial and unarmed weapons
        /// in it use <see cref="ProficiencyKeys.ChosenGroupWeapons"/>; advanced ones <see cref="ProficiencyKeys.ChosenGroupAdvancedWeapons"/>.
        /// </summary>
        public string ChosenWeaponGroup { get; set; }

        /// <summary>
        /// The best rank that applies to a weapon: its category, the category familiarity treats it as, or training
        /// in that one weapon (a proficiency keyed by its content ID, from Weapon Proficiency's advanced weapon).
        /// </summary>
        public ProficiencyRank WeaponRank(WeaponProfile weapon)
        {
            var rank = Proficiencies[weapon.ProficiencyKey];
            var familiar = (weapon.WeaponId != null && WeaponFamiliarities.Contains(weapon.WeaponId)) || weapon.Traits.Any(WeaponFamiliarities.Contains);
            if (familiar)
            {
                var easier = weapon.ProficiencyKey == ProficiencyKeys.MartialWeapons ? ProficiencyKeys.SimpleWeapons
                    : weapon.ProficiencyKey == ProficiencyKeys.AdvancedWeapons ? ProficiencyKeys.MartialWeapons : null;
                if (easier != null && Proficiencies[easier] > rank)
                {
                    rank = Proficiencies[easier];
                }
            }

            if (weapon.WeaponId != null && Proficiencies[weapon.WeaponId] > rank)
            {
                rank = Proficiencies[weapon.WeaponId];
            }

            if (weapon.WeaponId != null && weapon.WeaponId == FavoredWeaponId && Proficiencies[ProficiencyKeys.DeityFavoredWeapon] > rank)
            {
                rank = Proficiencies[ProficiencyKeys.DeityFavoredWeapon];
            }

            if (ChosenWeaponGroup != null && weapon.Group == ChosenWeaponGroup)
            {
                var groupKey = weapon.ProficiencyKey == ProficiencyKeys.AdvancedWeapons ? ProficiencyKeys.ChosenGroupAdvancedWeapons : ProficiencyKeys.ChosenGroupWeapons;
                if (Proficiencies[groupKey] > rank)
                {
                    rank = Proficiencies[groupKey];
                }
            }

            return rank;
        }

        protected override IEnumerable<Modifier> AttackBaseModifiers(WeaponProfile weapon, CoreAttribute attribute)
        {
            yield return AttributeModifier(attribute, Attributes[attribute]);
            var rank = WeaponRank(weapon);
            yield return new Modifier(Proficiency.Name(rank), Proficiency.Bonus(rank, Level), ModifierType.Base);
            if (weapon.ItemBonus != 0)
            {
                yield return new Modifier(weapon.Name, weapon.ItemBonus, ModifierType.Item);
            }
        }

        /// <summary>Melee damage adds Strength (even with finesse, which only changes the attack roll).</summary>
        protected override IEnumerable<Modifier> WeaponDamageBaseModifiers(WeaponProfile weapon)
        {
            if (!weapon.IsRanged)
            {
                var attribute = weapon.IsFinesse && DexterityToFinesseMeleeDamage ? CoreAttribute.Dexterity : CoreAttribute.Strength;
                yield return AttributeModifier(attribute, Attributes[attribute]);
            }
        }

        /// <summary>Untrained Improvisation: untrained skill checks add part of the level (see <see cref="Proficiency.UntrainedImprovisationBonus"/>).</summary>
        public bool UntrainedImprovisation { get; set; }

        /// <summary>Some class features (the thief racket) add Dexterity instead of Strength to finesse melee damage.</summary>
        public bool DexterityToFinesseMeleeDamage { get; set; }

        /// <summary>Finesse lets a melee weapon use Dexterity when it's higher than Strength.</summary>
        protected override CoreAttribute AttackAttribute(WeaponProfile weapon)
        {
            if (weapon.IsFinesse && !weapon.IsRanged && Attributes[CoreAttribute.Dexterity] > Attributes[CoreAttribute.Strength])
            {
                return CoreAttribute.Dexterity;
            }

            return base.AttackAttribute(weapon);
        }

        private static Modifier AttributeModifier(CoreAttribute attribute, int value)
        {
            return new Modifier(AttributeSet.Name(attribute), value, ModifierType.Base);
        }

        private Modifier ProficiencyModifier(string key)
        {
            var rank = Proficiencies[key];
            return new Modifier(Proficiency.Name(rank), Proficiency.Bonus(rank, Level), ModifierType.Base);
        }

        private static int ValidateLevel(int level)
        {
            if (level < MinLevel || level > MaxLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"Character level must be {MinLevel} to {MaxLevel}.");
            }

            return level;
        }
    }
}
