using System.Linq;
using Crpg.Data;
using Crpg.Rules.Creatures;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Data
{
    /// <summary>The M2 test party, built from data through the real creation rules. Numbers worked out by hand from Player Core.</summary>
    public class BuildContentTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static BuiltCharacter Build(string id) => CharacterFactory.Create(Registry.Get<BuildData>(id), Registry);

        private static int Attack(BuiltCharacter built, string weaponId)
        {
            var weapon = built.Weapons.Single(w => w.Id == weaponId).ToWeaponProfile();
            return built.Character.AttackRoll(weapon).Modifier;
        }

        [TestCase("build.hero", 21, 18, 25, 6, 4, 2, 2)]   // 20 + Toughness
        [TestCase("build.wren-ashby", 20, 18, 25, 7, 4, 1, 2)]
        [TestCase("build.tobs", 16, 18, 25, 7, -1, 4, 2)]
        [TestCase("build.vance", 16, 15, 25, 4, 0, 2, 1)]  // 15 + Toughness
        public void Build_HasExpectedLevelOneNumbers(string id, int hp, int ac, int speed, int perception, int str, int dex, int con)
        {
            var hero = Build(id).Character;

            Assert.AreEqual(1, hero.Level);
            Assert.AreEqual(hp, hero.MaxHitPoints, "HP");
            Assert.AreEqual(ac, hero.ArmorClass().Dc, "AC");
            Assert.AreEqual(speed, hero.Speed, "Speed");
            Assert.AreEqual(perception, hero.GetStatistic(StandardStatistics.Perception).Modifier, "Perception");
            Assert.AreEqual(str, hero.Attributes[CoreAttribute.Strength], "Str");
            Assert.AreEqual(dex, hero.Attributes[CoreAttribute.Dexterity], "Dex");
            Assert.AreEqual(con, hero.Attributes[CoreAttribute.Constitution], "Con");
        }

        [Test]
        public void Attacks_UseTheRightAttributeAndProficiency()
        {
            Assert.AreEqual(9, Attack(Build("build.hero"), "item.greatsword"), "expert +5, Str +4");
            Assert.AreEqual(9, Attack(Build("build.wren-ashby"), "item.longsword"));
            Assert.AreEqual(7, Attack(Build("build.tobs"), "item.shortsword"), "trained +3, finesse Dex +4");
            Assert.AreEqual(7, Attack(Build("build.tobs"), "item.shortbow"));
            Assert.AreEqual(5, Attack(Build("build.vance"), "item.crossbow"), "trained +3, Dex +2");
            Assert.AreEqual(5, Attack(Build("build.vance"), "item.dagger"), "finesse uses Dex");
        }

        [Test]
        public void Thief_AddsDexterityToFinesseMeleeDamage()
        {
            var tobs = Build("build.tobs");
            var shortsword = tobs.Weapons.Single(w => w.Id == "item.shortsword").ToWeaponProfile();

            Assert.AreEqual(4, tobs.Character.WeaponDamage(shortsword).Modifiers.Total);
            Assert.AreEqual(0, Build("build.vance").Character.WeaponDamage(Registry.Get<WeaponData>("item.dagger").ToWeaponProfile()).Modifiers.Total);
        }

        [Test]
        public void Builds_GetSkillsFeatsAndGear()
        {
            var wren = Build("build.wren-ashby");
            Assert.AreEqual(ProficiencyRank.Trained, wren.Character.Proficiencies["skill.medicine"]);
            Assert.AreEqual(ProficiencyRank.Trained, wren.Character.Proficiencies["skill.intimidation"], "from the Guard background");
            Assert.IsTrue(wren.HasFeat("feat.shield-block"), "granted by the fighter class");
            Assert.IsTrue(wren.HasFeat("feat.quick-coercion"), "from the Guard background");
            Assert.IsTrue(wren.HasGear("item.healers-toolkit"));
            Assert.AreEqual(2, wren.Shield.AcBonus);

            var tobs = Build("build.tobs");
            Assert.AreEqual(ProficiencyRank.Trained, tobs.Character.Proficiencies["skill.thievery"]);
            Assert.AreEqual(ProficiencyRank.Trained, tobs.Character.Proficiencies["skill.stealth"]);
        }

        [Test]
        public void ObservantHalfling_IsKeptButHiddenFromCreation()
        {
            Assert.IsFalse(Registry.Get<HeritageData>("heritage.observant-halfling").IsPlayerSelectable);
            Assert.IsTrue(Registry.Get<HeritageData>("heritage.gutsy-halfling").IsPlayerSelectable);
        }
    }
}
