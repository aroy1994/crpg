using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Creatures;
using Crpg.Rules.Statistics;

namespace Crpg.Data
{
    /// <summary>A character built from data, with the gear data the combat layer needs (traits, range, reload).</summary>
    public sealed class BuiltCharacter
    {
        public BuiltCharacter(BuildData build, Character character, IReadOnlyList<WeaponData> weapons, ArmorData armor, ShieldData shield, IReadOnlyList<ItemData> gear, IReadOnlyList<string> feats, IReadOnlyList<BuildFeatChoiceData> featChoices = null)
        {
            FeatChoices = featChoices ?? new List<BuildFeatChoiceData>();
            Build = build;
            Character = character;
            Weapons = weapons;
            Armor = armor;
            Shield = shield;
            Gear = gear;
            Feats = feats;
        }

        public BuildData Build { get; }

        public Character Character { get; }

        public IReadOnlyList<WeaponData> Weapons { get; }

        public ArmorData Armor { get; }

        public ShieldData Shield { get; }

        public IReadOnlyList<ItemData> Gear { get; }

        /// <summary>Chosen feats plus feats granted by class and subclass levels so far.</summary>
        public IReadOnlyList<string> Feats { get; }

        /// <summary>Every pick made for feats with a choice (including feats granted by other feats).</summary>
        public IReadOnlyList<BuildFeatChoiceData> FeatChoices { get; }

        /// <summary>All values picked for a feat (several entries if it was taken more than once).</summary>
        public IEnumerable<string> ChosenFor(string featId) => FeatChoices.Where(c => c.Feat == featId).SelectMany(c => c.Values);

        public bool HasFeat(string featId) => Feats.Contains(featId);

        public bool HasGear(string itemId) => Gear.Any(g => g.Id == itemId);
    }

    /// <summary>
    /// Builds a character the way the rules do it: ancestry, background, class and free boosts; HP from ancestry and
    /// class; proficiencies from the class (and subclass) progression; trained skills; armor and its Speed penalty.
    /// </summary>
    public static class CharacterFactory
    {
        /// <summary>Key attribute options: the class's, plus any a subclass adds.</summary>
        public static IEnumerable<CoreAttribute> KeyAttributeOptions(ClassData classData, IEnumerable<SubclassData> subclasses)
        {
            return classData.KeyAttributeOptions.Concat(subclasses.Where(s => s.KeyAttributeOption.HasValue).Select(s => s.KeyAttributeOption.Value)).Distinct();
        }

        private static AttributeSet Boosted(BuildData build, AncestryData ancestry, BackgroundData background, ClassData classData, SubclassData[] subclasses)
        {
            var attributes = AttributeSet.Zero();
            ancestry.ApplyBoosts(attributes, build.Boosts.Ancestry, build.Boosts.AncestryTwoFree);
            foreach (var flaw in (build.Boosts.VoluntaryFlaws ?? new List<CoreAttribute>()).Distinct())
            {
                // HH-12: Player Core's optional voluntary flaws come with the ancestry's boosts and flaws.
                attributes.Flaw(flaw);
            }

            background.ApplyBoosts(attributes, build.Boosts.Background, build.Boosts.BackgroundFree);
            if (!KeyAttributeOptions(classData, subclasses).Contains(build.Boosts.Key))
            {
                throw new ArgumentException($"{build.Id}: {build.Boosts.Key} isn't a key attribute option for {classData.Name}.");
            }

            attributes.Boost(build.Boosts.Key);
            foreach (var free in build.Boosts.Free)
            {
                attributes.Boost(free);
            }

            return attributes;
        }

        /// <summary>
        /// Skills a new character is trained in from their choices and sources: class, background (and its Lore),
        /// subclass, the cleric's saint, the heritage pick and the player's own picks.
        /// </summary>
        public static IEnumerable<string> StartingSkills(BuildData build, ClassData classData, BackgroundData background, IEnumerable<SubclassData> subclasses, SaintData saint)
        {
            var skills = classData.SkillTraining.Trained
                .Concat(background.TrainedSkills)
                .Concat(subclasses.SelectMany(s => s.TrainedSkills))
                .Concat(build.TrainedSkills);
            if (background.LoreTopic != null)
            {
                skills = skills.Append(StandardStatistics.Lore(background.LoreTopic).Id);
            }

            if (saint?.DivineSkill != null)
            {
                skills = skills.Append(saint.DivineSkill);
            }

            if (build.HeritageSkill != null)
            {
                skills = skills.Append(build.HeritageSkill);
            }

            return skills.Distinct();
        }

        /// <summary>The Speed penalty from armor drops by this much when the wearer meets its Strength value.</summary>
        public const int StrengthSpeedPenaltyReduction = 5;

        /// <param name="attributesOverride">
        /// For previews during creation: attributes worked out from the choices made so far, used instead of applying
        /// the build's (possibly unfinished) boosts.
        /// </param>
        public static BuiltCharacter Create(BuildData build, ContentRegistry registry, AttributeSet attributesOverride = null)
        {
            if (build == null)
            {
                throw new ArgumentNullException(nameof(build));
            }

            var ancestry = registry.Get<AncestryData>(build.AncestryId);
            var background = registry.Get<BackgroundData>(build.BackgroundId);
            var classData = registry.Get<ClassData>(build.ClassId);
            var subclasses = build.SubclassIds.Select(registry.Get<SubclassData>).ToArray();

            var attributes = attributesOverride ?? Boosted(build, ancestry, background, classData, subclasses);

            // HH-2: some heritages replace the ancestry's HP, Speed or size (Unbreakable Goblin, Ant Gnollkin).
            var heritageData = build.HeritageId != null && registry.TryGet<HeritageData>(build.HeritageId, out var h) ? h : null;
            var character = new Character(build.Name, 1, attributes, heritageData?.HitPoints ?? ancestry.HitPoints, classData.HitPoints, build.Boosts.Key);
            character.SetProgression(classData.ToProgression(subclasses));
            character.SpellcastingAttribute = classData.Spellcasting?.Attribute;

            var saint = build.SaintId != null ? registry.Get<SaintData>(build.SaintId) : null;
            character.FavoredWeaponId = saint?.FavoredWeapon;
            character.ChosenWeaponGroup = FeatureChoicesOfKind(build, registry, FeatureChoiceData.WeaponGroup).LastOrDefault() ?? build.WeaponGroup;
            foreach (var skill in StartingSkills(build, classData, background, subclasses, saint))
            {
                character.Proficiencies.RaiseTo(skill, ProficiencyRank.Trained);
            }

            var heritage = heritageData ?? registry.Get<HeritageData>(build.HeritageId);
            var levelUps = build.LevelUps.ToDictionary(l => l.Level);
            while (character.Level < build.Level)
            {
                character.GainLevel();
                if (levelUps.TryGetValue(character.Level, out var choices))
                {
                    if (choices.AttributeBoosts.Count > 0)
                    {
                        character.ApplyAttributeBoosts(choices.AttributeBoosts.ToArray());
                    }

                    foreach (var skill in choices.SkillIncreases)
                    {
                        character.IncreaseSkill(skill);
                    }
                }

                if (build.HeritageSkill != null && heritage.ChosenSkillExpertLevel == character.Level)
                {
                    character.Proficiencies.RaiseTo(build.HeritageSkill, ProficiencyRank.Expert);
                }
            }

            var armor = build.Armor != null ? registry.Get<ArmorData>(build.Armor) : null;
            var speed = heritageData?.Speed ?? ancestry.Speed;
            if (armor != null)
            {
                character.Armor = armor.ToArmorProfile();
                var penalty = armor.SpeedPenalty;
                if (penalty < 0 && armor.Strength.HasValue && attributes[CoreAttribute.Strength] >= armor.Strength.Value)
                {
                    penalty = Math.Min(0, penalty + StrengthSpeedPenaltyReduction);
                }

                character.ArmorSpeedPenalty = penalty;
                speed += penalty;
            }

            character.Speed = speed;
            character.Size = CreatureSizes.Parse(heritageData?.Size ?? ancestry.Size);
            character.DexterityToFinesseMeleeDamage = subclasses.Any(s => s.DexterityToFinesseMeleeDamage);

            var granted = classData.Levels.Concat(subclasses.SelectMany(s => s.Levels))
                .Where(l => l.Level <= build.Level)
                .SelectMany(l => l.GrantedFeats);

            // Each feat taken, with what was picked for it. Feats picked through another feat (General Training)
            // follow the feat that granted them.
            var instances = new List<(string Id, List<string> Values)>();
            // Picks left over after the chosen feats belong to granted feats (a cloistered cleric's Domain Initiate).
            var leftover = AddTaken(instances, build.Feats, build.FeatChoices, registry);
            foreach (var levelUp in build.LevelUps)
            {
                AddTaken(instances, levelUp.Feats, levelUp.FeatChoices, registry);
            }

            // Feats picked through a class feature (Combat Flexibility, Improved Flexibility).
            AddTaken(instances, FeatureChoicesOfKind(build, registry, FeatureChoiceData.ClassFeat), new List<BuildFeatChoiceData>(), registry);

            AddTaken(instances, granted.Concat(background.SkillFeat != null ? new[] { background.SkillFeat } : Array.Empty<string>()), leftover, registry);

            // T-4: feats the story gave (the Mark's gifts, a rite's blessing).
            AddTaken(instances, build.StoryFeats ?? new List<string>(), new List<BuildFeatChoiceData>(), registry);
            // HH-2: feats a feat grants outright (Hobnobber from Cat's Charm), followed through chains.
            for (var i = 0; i < instances.Count; i++)
            {
                if (registry.TryGet<FeatData>(instances[i].Id, out var granting))
                {
                    foreach (var grantedId in granting.GrantsFeats.Where(g => instances.All(x => x.Id != g)))
                    {
                        instances.Add((grantedId, null));
                    }
                }
            }

            var feats = instances.Select(i => i.Id).Distinct().ToList();

            // Granted feats can name class features that aren't feat content; only real feats carry effects. A
            // repeatable feat (Armor Proficiency) applies once per time it was taken; any other feat once.
            var applied = new HashSet<string>();
            foreach (var (id, values) in instances)
            {
                if (registry.TryGet<FeatData>(id, out var feat) && (feat.Repeatable || applied.Add(id)))
                {
                    FeatEffects.Apply(character, feat, values);
                }
            }

            ApplyItemModifiers(character, build, registry);

            if (character.IgnoresArmorSpeedPenalty)
            {
                character.BaseSpeed -= character.ArmorSpeedPenalty;
            }

            return new BuiltCharacter(
                build,
                character,
                build.Weapons.Select(registry.Get<WeaponData>).ToList(),
                armor,
                build.Shield != null ? registry.Get<ShieldData>(build.Shield) : null,
                build.Gear.Select(spec => registry.Get<ItemData>(ItemSpec.ItemId(spec))).ToList(),
                feats,
                instances.Where(i => i.Values != null).Select(i => new BuildFeatChoiceData { Feat = i.Id, Values = i.Values }).ToList());
        }

        /// <summary>
        /// Constant bonuses from items: worn ones (a magic item works only when invested) and carried tools. Each item
        /// counts once; two of the same item bonus don't stack anyway.
        /// </summary>
        private static void ApplyItemModifiers(Character character, BuildData build, ContentRegistry registry)
        {
            var worn = new HashSet<string>(build.Worn);
            foreach (var id in build.Gear.Select(ItemSpec.ItemId).Concat(build.Worn).Distinct())
            {
                var item = registry.Get<ItemData>(id);
                if (item.ModifiersWhen == ItemData.WhenCarried || worn.Contains(id))
                {
                    character.ConstantModifiers.AddRange(item.ConstantModifiers.Select(m => m.ToModifier(item.Name)));
                }
            }
        }

        /// <summary>
        /// Adds feats in order, matching each feat that asks for a choice to the next unused pick for it. A feat that
        /// grants a feat (General Training) adds the granted feat right after itself.
        /// </summary>
        /// <summary>Adds each feat with its pick; returns the picks no feat used.</summary>
        /// <summary>The values picked for class features of one choice kind, in level order, up to the build's level.</summary>
        private static IEnumerable<string> FeatureChoicesOfKind(BuildData build, ContentRegistry registry, string kind)
        {
            return build.LevelUps
                .Where(l => l.Level <= build.Level)
                .SelectMany(l => l.FeatureChoices)
                .Where(c => registry.TryGet<ClassFeatureData>(c.Feat, out var feature) && feature.Choice?.Kind == kind)
                .SelectMany(c => c.Values)
                .ToList();
        }

        private static List<BuildFeatChoiceData> AddTaken(List<(string Id, List<string> Values)> instances, IEnumerable<string> featIds, List<BuildFeatChoiceData> choices, ContentRegistry registry)
        {
            var unused = choices.ToList();
            void Add(string id, int depth)
            {
                registry.TryGet<FeatData>(id, out var feat);
                List<string> values = null;
                if (feat?.Choice != null)
                {
                    var pick = unused.FirstOrDefault(c => c.Feat == id);
                    if (pick != null)
                    {
                        unused.Remove(pick);
                        values = pick.Values.ToList();
                    }
                }

                instances.Add((id, values));
                if (feat?.Choice?.Kind == FeatChoiceKind.Feat && values != null && depth < 3)
                {
                    foreach (var grantedId in values)
                    {
                        Add(grantedId, depth + 1);
                    }
                }
            }

            foreach (var id in featIds)
            {
                Add(id, 0);
            }

            return unused;
        }
    }
}
