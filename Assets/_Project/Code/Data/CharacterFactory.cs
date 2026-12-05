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
        public BuiltCharacter(BuildData build, Character character, IReadOnlyList<WeaponData> weapons, ArmorData armor, ShieldData shield, IReadOnlyList<ItemData> gear, IReadOnlyList<string> feats)
        {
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

        public bool HasFeat(string featId) => Feats.Contains(featId);

        public bool HasGear(string itemId) => Gear.Any(g => g.Id == itemId);
    }

    /// <summary>
    /// Builds a character the way the rules do it: ancestry, background, class and free boosts; HP from ancestry and
    /// class; proficiencies from the class (and subclass) progression; trained skills; armor and its Speed penalty.
    /// </summary>
    public static class CharacterFactory
    {
        /// <summary>The Speed penalty from armor drops by this much when the wearer meets its Strength value.</summary>
        public const int StrengthSpeedPenaltyReduction = 5;

        public static BuiltCharacter Create(BuildData build, ContentRegistry registry)
        {
            if (build == null)
            {
                throw new ArgumentNullException(nameof(build));
            }

            var ancestry = registry.Get<AncestryData>(build.AncestryId);
            var background = registry.Get<BackgroundData>(build.BackgroundId);
            var classData = registry.Get<ClassData>(build.ClassId);
            var subclasses = build.SubclassIds.Select(registry.Get<SubclassData>).ToArray();

            var attributes = AttributeSet.Zero();
            ancestry.ApplyBoosts(attributes, build.Boosts.Ancestry, build.Boosts.AncestryTwoFree);
            background.ApplyBoosts(attributes, build.Boosts.Background, build.Boosts.BackgroundFree);
            var keyOptions = classData.KeyAttributeOptions.Concat(subclasses.Where(s => s.KeyAttributeOption.HasValue).Select(s => s.KeyAttributeOption.Value));
            if (!keyOptions.Contains(build.Boosts.Key))
            {
                throw new ArgumentException($"{build.Id}: {build.Boosts.Key} isn't a key attribute option for {classData.Name}.");
            }

            attributes.Boost(build.Boosts.Key);
            foreach (var free in build.Boosts.Free)
            {
                attributes.Boost(free);
            }

            var character = new Character(build.Name, 1, attributes, ancestry.HitPoints, classData.HitPoints, build.Boosts.Key);
            character.SetProgression(classData.ToProgression(subclasses));
            while (character.Level < build.Level)
            {
                character.GainLevel();
            }

            var skills = classData.SkillTraining.Trained
                .Concat(background.TrainedSkills)
                .Concat(subclasses.SelectMany(s => s.TrainedSkills))
                .Concat(build.TrainedSkills);
            if (background.LoreTopic != null)
            {
                skills = skills.Append(StandardStatistics.Lore(background.LoreTopic).Id);
            }

            foreach (var skill in skills.Distinct())
            {
                character.Proficiencies.RaiseTo(skill, ProficiencyRank.Trained);
            }

            var armor = build.Armor != null ? registry.Get<ArmorData>(build.Armor) : null;
            var speed = ancestry.Speed;
            if (armor != null)
            {
                character.Armor = armor.ToArmorProfile();
                var penalty = armor.SpeedPenalty;
                if (penalty < 0 && armor.Strength.HasValue && attributes[CoreAttribute.Strength] >= armor.Strength.Value)
                {
                    penalty = Math.Min(0, penalty + StrengthSpeedPenaltyReduction);
                }

                speed += penalty;
            }

            character.Speed = speed;
            character.DexterityToFinesseMeleeDamage = subclasses.Any(s => s.DexterityToFinesseMeleeDamage);

            var granted = classData.Levels.Concat(subclasses.SelectMany(s => s.Levels))
                .Where(l => l.Level <= build.Level)
                .SelectMany(l => l.GrantedFeats);

            var feats = build.Feats.Concat(granted).Concat(background.SkillFeat != null ? new[] { background.SkillFeat } : Array.Empty<string>()).Distinct().ToList();

            // Granted feats can name class features that aren't feat content; only real feats carry effects.
            foreach (var featId in feats)
            {
                if (registry.TryGet<FeatData>(featId, out var feat))
                {
                    FeatEffects.Apply(character, feat);
                }
            }

            return new BuiltCharacter(
                build,
                character,
                build.Weapons.Select(registry.Get<WeaponData>).ToList(),
                armor,
                build.Shield != null ? registry.Get<ShieldData>(build.Shield) : null,
                build.Gear.Select(registry.Get<ItemData>).ToList(),
                feats);
        }
    }
}
