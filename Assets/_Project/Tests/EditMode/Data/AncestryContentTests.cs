using System;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Creatures;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Data
{
    /// <summary>The four first-release ancestries, their heritages, and the backgrounds.</summary>
    public class AncestryContentTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private const CoreAttribute Str = CoreAttribute.Strength;
        private const CoreAttribute Dex = CoreAttribute.Dexterity;
        private const CoreAttribute Con = CoreAttribute.Constitution;
        private const CoreAttribute Int = CoreAttribute.Intelligence;
        private const CoreAttribute Wis = CoreAttribute.Wisdom;
        private const CoreAttribute Cha = CoreAttribute.Charisma;

        /// <summary>A level-1 fighter of the given ancestry, with only ancestry boosts applied.</summary>
        private static Character Fighter(string ancestryId, params CoreAttribute[] freeBoosts)
        {
            var ancestry = Registry.Get<AncestryData>(ancestryId);
            var fighter = Registry.Get<ClassData>("class.fighter");
            var attributes = AttributeSet.Zero();
            ancestry.ApplyBoosts(attributes, freeBoosts);
            return new Character(ancestry.Name, 1, attributes, ancestry.HitPoints, fighter.HitPoints, Str) { Speed = ancestry.Speed };
        }

        private static void AssertAttributes(Character hero, int str, int dex, int con, int @int, int wis, int cha)
        {
            var a = hero.Attributes;
            CollectionAssert.AreEqual(new[] { str, dex, con, @int, wis, cha }, new[] { a[Str], a[Dex], a[Con], a[Int], a[Wis], a[Cha] }, hero.Name);
        }

        [Test]
        public void Human_TwoFreeBoosts()
        {
            var hero = Fighter("ancestry.human", Str, Con);

            AssertAttributes(hero, 1, 0, 1, 0, 0, 0);
            Assert.AreEqual(8 + 10 + 1, hero.MaxHitPoints);
            Assert.AreEqual(25, hero.Speed);
        }

        [Test]
        public void Dwarf_ConWisFree_CharismaFlaw()
        {
            var hero = Fighter("ancestry.dwarf", Str);

            AssertAttributes(hero, 1, 0, 1, 0, 1, -1);
            Assert.AreEqual(10 + 10 + 1, hero.MaxHitPoints);
            Assert.AreEqual(20, hero.Speed);
            Assert.AreEqual("darkvision", Registry.Get<AncestryData>("ancestry.dwarf").Vision);
        }

        [Test]
        public void Elf_DexIntFree_ConstitutionFlaw()
        {
            var hero = Fighter("ancestry.elf", Str);

            AssertAttributes(hero, 1, 1, -1, 1, 0, 0);
            Assert.AreEqual(6 + 10 - 1, hero.MaxHitPoints);
            Assert.AreEqual(30, hero.Speed);
        }

        [Test]
        public void Halfling_DexWisFree_StrengthFlaw_Small()
        {
            var hero = Fighter("ancestry.halfling", Con);

            AssertAttributes(hero, -1, 1, 1, 0, 1, 0);
            Assert.AreEqual(6 + 10 + 1, hero.MaxHitPoints);
            Assert.AreEqual(25, hero.Speed);
            Assert.AreEqual("small", Registry.Get<AncestryData>("ancestry.halfling").Size);
        }

        [Test]
        public void AnyAncestry_CanTakeTwoFreeBoostsInstead()
        {
            var attributes = AttributeSet.Zero();

            Registry.Get<AncestryData>("ancestry.elf").ApplyBoosts(attributes, new[] { Str, Con }, twoFreeBoostsInstead: true);

            Assert.AreEqual(1, attributes[Con], "No flaw with the two-free-boost option.");
            Assert.AreEqual(0, attributes[Dex]);
        }

        [Test]
        public void AncestryBoosts_MustGoToDifferentAttributes_AndMatchTheFreeCount()
        {
            var dwarf = Registry.Get<AncestryData>("ancestry.dwarf");

            Assert.Throws<ArgumentException>(() => dwarf.ApplyBoosts(AttributeSet.Zero(), new[] { Con }));
            Assert.Throws<ArgumentException>(() => dwarf.ApplyBoosts(AttributeSet.Zero(), new[] { Str, Dex }));
        }

        [Test]
        public void Backgrounds_AddTwoBoosts()
        {
            var miner = Registry.Get<BackgroundData>("background.miner");
            var attributes = AttributeSet.Zero();

            miner.ApplyBoosts(attributes, Str, Con);

            Assert.AreEqual(1, attributes[Str]);
            Assert.AreEqual(1, attributes[Con]);
            Assert.Throws<ArgumentException>(() => miner.ApplyBoosts(AttributeSet.Zero(), Cha, Con), "Miner can't boost Charisma from its options.");
            Assert.Throws<ArgumentException>(() => miner.ApplyBoosts(AttributeSet.Zero(), Str, Str));
        }

        [Test]
        public void AllFourAncestries_ArePlayerSelectable_WithHeritages()
        {
            foreach (var id in new[] { "ancestry.human", "ancestry.dwarf", "ancestry.elf", "ancestry.halfling" })
            {
                Assert.AreEqual(1, Registry.Get<AncestryData>(id).PlayerSelectableFrom, id);
                Assert.GreaterOrEqual(Registry.OfType<HeritageData>().Count(h => h.AncestryId == id), 2, id);
            }

            Assert.AreEqual("low-light", Registry.Get<HeritageData>("heritage.half-elf").Vision);
            CollectionAssert.Contains(Registry.Get<HeritageData>("heritage.half-orc").Traits, "trait.orc");
        }

        [Test]
        public void EveryBackground_HasALoreAndASkillFeat()
        {
            var backgrounds = Registry.OfType<BackgroundData>().ToList();

            Assert.GreaterOrEqual(backgrounds.Count, 40, "the first ten plus HH-2's thirty Remaster backgrounds");
            foreach (var background in backgrounds)
            {
                Assert.IsNotNull(background.LoreTopic, background.Id);
                Assert.AreEqual(FeatType.Skill, Registry.Get<FeatData>(background.SkillFeat).FeatType, background.Id);
                Assert.AreEqual(2, background.AttributeBoostOptions.Count, background.Id);
            }
        }
    }
}
