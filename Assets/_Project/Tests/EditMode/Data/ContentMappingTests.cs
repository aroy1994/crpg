using System.Linq;
using Crpg.Data;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Damage;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Data
{
    /// <summary>The sample content turns into the right rules-engine objects.</summary>
    public class ContentMappingTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        [Test]
        public void Conditions_ComeFromJson()
        {
            Assert.AreEqual(28, ConditionCatalog.All.Count());
            var frightened = ConditionCatalog.Get(ConditionCatalog.Frightened);
            Assert.AreEqual(ConditionEnding.DecreasesAtEndOfTurn, frightened.Ending);
            Assert.AreEqual(-1, frightened.Modifiers.Single().AmountPerValue);
            CollectionAssert.AreEqual(new[] { ConditionCatalog.OffGuard }, ConditionCatalog.Get(ConditionCatalog.Prone).Implies);
            Assert.AreEqual(5, ConditionCatalog.Get(ConditionCatalog.Grabbed).ManipulateFlatCheckDc);
            Assert.AreEqual(11, ConditionCatalog.Get(ConditionCatalog.Blinded).TargetingFlatCheckDc);
            Assert.IsTrue(ConditionCatalog.Get(ConditionCatalog.Restrained).BlocksAttackAndManipulate);
        }

        [Test]
        public void FighterData_GivesALevel1CharacterTheRightStatistics()
        {
            var fighter = Registry.Get<ClassData>("class.fighter");
            var human = Registry.Get<AncestryData>("ancestry.human");
            var hero = new Character("Test Fighter", 1, new AttributeSet(4, 2, 2, 0, 1, 0), human.HitPoints, fighter.HitPoints, fighter.KeyAttributeOptions[0]);

            hero.SetProgression(fighter.ToProgression());

            Assert.AreEqual(1 + 5, hero.GetStatistic(StandardStatistics.Perception).Modifier, "Expert Perception: Wis 1 + 5.");
            Assert.AreEqual(1 + 3, hero.GetStatistic(StandardStatistics.Will).Modifier, "Trained Will.");
            Assert.AreEqual(8 + 10 + 2, hero.MaxHitPoints);
            CollectionAssert.AreEqual(new[] { "ancestry", "class" }, hero.FeatSlots);

            var longsword = Registry.Get<WeaponData>("item.longsword").ToWeaponProfile();
            Assert.AreEqual(4 + 5, hero.AttackRoll(longsword).Modifier, "Expert martial weapons: Str 4 + 5.");

            hero.Armor = Registry.Get<ArmorData>("item.leather-armor").ToArmorProfile();
            Assert.AreEqual(10 + 2 + 3 + 1, hero.ArmorClass().Dc, "Trained light armor, Dex 2, leather +1.");

            hero.GainLevel();
            CollectionAssert.AreEqual(new[] { "ancestry", "class", "class", "skill" }, hero.FeatSlots);
        }

        [Test]
        public void CutthroatData_BuildsTheStatBlock()
        {
            var data = Registry.Get<CreatureData>("creature.hollow-banner-cutthroat");
            var cutthroat = data.ToStatBlockCreature();
            var shortsword = data.Strikes.Single(s => s.Name == "shortsword").ToWeaponProfile();

            Assert.AreEqual(1, cutthroat.Level);
            Assert.AreEqual(16, cutthroat.ArmorClass().Dc);
            Assert.AreEqual(19, cutthroat.MaxHitPoints);
            Assert.AreEqual(10, cutthroat.GetStatistic(StandardStatistics.Reflex).Modifier);
            Assert.AreEqual(7, cutthroat.GetStatistic(StandardStatistics.SkillId("stealth")).Modifier);
            Assert.AreEqual(9, cutthroat.AttackRoll(shortsword).Modifier);
            Assert.IsTrue(shortsword.IsAgile && shortsword.IsFinesse);
            Assert.AreEqual(DamageTypes.Piercing, shortsword.DamageType);
            Assert.IsFalse(cutthroat.UsesDyingRules);
        }

        [Test]
        public void WorldContent_LinksTogether()
        {
            var wren = Registry.Get<CompanionData>("companion.wren-ashby");
            var company = Registry.Get<FactionData>(wren.FactionId);
            var aldric = Registry.Get<SaintData>("saint.aldric");

            Assert.AreEqual("The Grey Company", company.Name);
            Assert.AreEqual("faction.grey-company", Registry.Get<FactionData>(company.Rivals.Single()).Rivals.Single());
            Assert.AreEqual("class.fighter", Registry.Get<ClassData>(wren.ClassId).Id);
            Assert.AreEqual("Longsword", Registry.Get<WeaponData>(aldric.FavoredWeapon).Name);
            Assert.IsTrue(aldric.Draft);
        }
    }
}
