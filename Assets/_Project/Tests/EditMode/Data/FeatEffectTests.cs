using Crpg.Data;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Data
{
    /// <summary>4-11 group 1: feats whose effects are always on (no choices, no actions).</summary>
    public class FeatEffectTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static Character Hero(int level, AttributeSet attributes = null)
        {
            var hero = new Character("Test", 1, attributes ?? AttributeSet.Zero(), 8, 10, CoreAttribute.Strength) { Speed = 25 };
            hero.SetLevel(level);
            return hero;
        }

        private static Character With(Character hero, params string[] featIds)
        {
            foreach (var id in featIds)
            {
                FeatEffects.Apply(hero, Registry.Get<FeatData>(id));
            }

            return hero;
        }

        [TestCase(1)]
        [TestCase(20)]
        public void Toughness_AddsLevelToHp_AndLowersTheRecoveryDc(int level)
        {
            var plain = Hero(level);
            var tough = With(Hero(level), "feat.toughness");
            Assert.AreEqual(plain.MaxHitPoints + level, tough.MaxHitPoints);

            tough.SetHitPoints(0);
            tough.GainDying(1);
            Assert.AreEqual(DyingRules.RecoveryCheckBaseDc + 1 - 1, tough.RecoveryCheckDc, "10 + dying 1 - 1");
        }

        [Test]
        public void Toughness_RecoveryCheckUsesTheLowerDc()
        {
            var hero = With(Hero(1), "feat.toughness");
            hero.SetHitPoints(0);
            hero.GainDying(1);

            // DC is 10 + 1 - 1 = 10: a natural 10 succeeds (dying 1 -> 0) where it would fail without the feat.
            var check = hero.RecoveryCheck(new ScriptedDiceRoller(10));
            Assert.AreEqual(10, check.Dc);
            Assert.IsFalse(hero.IsDying);
        }

        [TestCase(1)]
        [TestCase(20)]
        public void Diehard_DiesAtDying5(int level)
        {
            var hero = With(Hero(level), "feat.diehard");
            Assert.AreEqual(5, hero.DeathThreshold);
            hero.SetHitPoints(0);
            hero.GainDying(4);
            Assert.IsFalse(hero.IsDead, "dying 4 doesn't kill");
            hero.GainDying(1);
            Assert.IsTrue(hero.IsDead, "dying 5 does");

            var doomed = With(Hero(level), "feat.diehard");
            doomed.AddCondition(ConditionCatalog.Doomed, 1);
            Assert.AreEqual(4, doomed.DeathThreshold, "doomed still lowers it");
        }

        [Test]
        public void IncredibleInitiative_AddsTwoToInitiativeOnly()
        {
            var hero = With(Hero(1), "feat.incredible-initiative");
            var perception = hero.GetStatistic(StandardStatistics.Perception).Modifier;
            Assert.AreEqual(perception + 2, hero.Initiative().Modifier);
            Assert.AreEqual(perception, Hero(1).Initiative().Modifier, "without the feat initiative is just Perception");
        }

        [TestCase("feat.dwarven-weapon-familiarity", "item.warhammer")]
        [TestCase("feat.dwarven-weapon-familiarity", "item.battle-axe")]
        [TestCase("feat.elven-weapon-familiarity", "item.longbow")]
        [TestCase("feat.halfling-weapon-familiarity", "item.shortsword")]
        public void WeaponFamiliarity_LetsSimpleTrainingCover_ItsWeapons(string featId, string weaponId)
        {
            var weapon = Registry.Get<WeaponData>(weaponId).ToWeaponProfile();
            var cleric = Hero(1);
            cleric.Proficiencies.RaiseTo(ProficiencyKeys.SimpleWeapons, ProficiencyRank.Trained);
            Assert.AreEqual(ProficiencyRank.Trained, cleric.Proficiencies[ProficiencyKeys.SimpleWeapons]);

            var before = cleric.WeaponRank(weapon);
            With(cleric, featId);
            Assert.AreEqual(ProficiencyRank.Trained, cleric.WeaponRank(weapon), weaponId);
            Assert.Less(before, ProficiencyRank.Trained, "untrained without the feat");
        }

        [Test]
        public void WeaponFamiliarity_DoesntTouchOtherWeapons()
        {
            var cleric = With(Hero(1), "feat.dwarven-weapon-familiarity");
            cleric.Proficiencies.RaiseTo(ProficiencyKeys.SimpleWeapons, ProficiencyRank.Trained);
            Assert.AreEqual(ProficiencyRank.Untrained, cleric.WeaponRank(Registry.Get<WeaponData>("item.longsword").ToWeaponProfile()));
        }

        [Test]
        public void WeaponFamiliarity_AtLevel20_FollowsTheSimpleRank()
        {
            var hero = With(Hero(20), "feat.elven-weapon-familiarity");
            hero.Proficiencies.RaiseTo(ProficiencyKeys.SimpleWeapons, ProficiencyRank.Master);
            hero.Proficiencies.RaiseTo(ProficiencyKeys.MartialWeapons, ProficiencyRank.Trained);
            Assert.AreEqual(ProficiencyRank.Master, hero.WeaponRank(Registry.Get<WeaponData>("item.rapier").ToWeaponProfile()));
        }

        [Test]
        public void DwarvenDoughtiness_FrightenedDropsByTwo()
        {
            var hero = With(Hero(1), "feat.dwarven-doughtiness");
            hero.AddCondition(ConditionCatalog.Frightened, 3);
            hero.EndTurn(new ScriptedDiceRoller(10));
            Assert.AreEqual(1, hero.Conditions.ValueOf(ConditionCatalog.Frightened));

            var plain = Hero(1);
            plain.AddCondition(ConditionCatalog.Frightened, 3);
            plain.EndTurn(new ScriptedDiceRoller(10));
            Assert.AreEqual(2, plain.Conditions.ValueOf(ConditionCatalog.Frightened));
        }

        [Test]
        public void UnburdenedIron_IgnoresArmorSpeed_AndEasesOtherPenalties()
        {
            var build = Registry.Get<BuildData>("build.quickstart-fighter").Clone();
            build.Armor = "item.full-plate";
            var slowed = CharacterFactory.Create(build, Registry).Character;
            build.Feats.Add("feat.unburdened-iron");
            var dwarf = CharacterFactory.Create(build, Registry).Character;

            Assert.Less(slowed.Speed, 20, "full plate slows a dwarf");
            Assert.AreEqual(20, dwarf.Speed, "not with Unburdened Iron");

            dwarf.AddCondition(ConditionCatalog.Encumbered);
            Assert.AreEqual(15, dwarf.Speed, "encumbered: -10 ft, eased to -5 ft");
        }

        [TestCase(1, ProficiencyRank.Trained)]
        [TestCase(13, ProficiencyRank.Expert)]
        public void ArmorProficiency_TrainsTheNextCategory(int level, ProficiencyRank expected)
        {
            var wizard = Hero(level);
            wizard.Proficiencies.RaiseTo(ProficiencyKeys.Unarmored, ProficiencyRank.Trained);
            With(wizard, "feat.armor-proficiency");
            Assert.AreEqual(expected, wizard.Proficiencies[ProficiencyKeys.LightArmor]);
            Assert.AreEqual(ProficiencyRank.Untrained, wizard.Proficiencies[ProficiencyKeys.MediumArmor]);

            With(wizard, "feat.armor-proficiency");
            Assert.AreEqual(expected, wizard.Proficiencies[ProficiencyKeys.MediumArmor], "taken again: medium");
        }

        [Test]
        public void ArmorProficiency_TakenTwiceInABuild_AppliesTwice()
        {
            var build = Registry.Get<BuildData>("build.quickstart-sorcerer").Clone();
            build.Feats.Add("feat.armor-proficiency");
            build.Level = 3;
            build.LevelUps.Add(new BuildLevelUpData { Level = 3, Feats = { "feat.armor-proficiency" } });
            var sorcerer = CharacterFactory.Create(build, Registry).Character;
            Assert.AreEqual(ProficiencyRank.Trained, sorcerer.Proficiencies[ProficiencyKeys.LightArmor]);
            Assert.AreEqual(ProficiencyRank.Trained, sorcerer.Proficiencies[ProficiencyKeys.MediumArmor]);
        }
    }
}
