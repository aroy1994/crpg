using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Creatures;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Data
{
    /// <summary>The five first-release classes, levelled 1 → 20 through the engine.</summary>
    public class ClassContentTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private const ProficiencyRank T = ProficiencyRank.Trained;
        private const ProficiencyRank E = ProficiencyRank.Expert;
        private const ProficiencyRank M = ProficiencyRank.Master;
        private const ProficiencyRank L = ProficiencyRank.Legendary;

        private static Character LevelTo20(string classId, params string[] subclassIds)
        {
            var data = Registry.Get<ClassData>(classId);
            var subclasses = subclassIds.Select(id => Registry.Get<SubclassData>(id)).ToArray();
            var hero = new Character(data.Name, 1, AttributeSet.Zero(), 8, data.HitPoints, data.KeyAttributeOptions[0]);
            hero.SetProgression(data.ToProgression(subclasses));
            while (hero.Level < Character.MaxLevel)
            {
                hero.GainLevel();
            }

            return hero;
        }

        private static void AssertRanks(Character hero, params (string key, ProficiencyRank rank)[] expected)
        {
            foreach (var (key, rank) in expected)
            {
                Assert.AreEqual(rank, hero.Proficiencies[key], $"{hero.Name} level 20: {key}");
            }
        }

        private static void AssertSlots(Character hero, int ancestry, int classFeats, int general, int skill)
        {
            var counts = hero.FeatSlots.GroupBy(s => s).ToDictionary(g => g.Key, g => g.Count());
            int Count(string type) => counts.TryGetValue(type, out var n) ? n : 0;
            Assert.AreEqual(ancestry, Count("ancestry"), "ancestry feats");
            Assert.AreEqual(classFeats, Count("class"), "class feats");
            Assert.AreEqual(general, Count("general"), "general feats");
            Assert.AreEqual(skill, Count("skill"), "skill feats");
        }

        [Test]
        public void Fighter_1To20()
        {
            var hero = LevelTo20("class.fighter");

            AssertRanks(hero,
                ("perception", M), ("fortitude", M), ("reflex", M), ("will", E),
                ("weapon.simple", L), ("weapon.martial", L), ("weapon.unarmed", L), ("weapon.advanced", M),
                ("weapon.chosen-group", L), ("weapon.chosen-group.advanced", L),
                ("armor.light", M), ("armor.medium", M), ("armor.heavy", M), ("armor.unarmored", M),
                ("class-dc", M));
            AssertSlots(hero, 5, 11, 5, 10);
            Assert.AreEqual(16, hero.PendingAttributeBoosts);
            Assert.AreEqual(9, hero.PendingSkillIncreases);
            Assert.AreEqual(8 + (10 * 20), hero.MaxHitPoints);
        }

        [Test]
        public void Rogue_1To20_AsRuffian()
        {
            var hero = LevelTo20("class.rogue", "subclass.rogue.ruffian");

            AssertRanks(hero,
                ("perception", L), ("fortitude", E), ("reflex", L), ("will", M),
                ("weapon.simple", M), ("weapon.martial", M), ("weapon.unarmed", M),
                ("armor.light", M), ("armor.unarmored", M), ("armor.medium", M), ("armor.heavy", ProficiencyRank.Untrained),
                ("class-dc", M));
            AssertSlots(hero, 5, 11, 5, 20);
            Assert.AreEqual(19, hero.PendingSkillIncreases, "A skill increase at every level from 2nd.");
        }

        [Test]
        public void Rogue_Thief_HasNoMediumArmor()
        {
            var hero = LevelTo20("class.rogue", "subclass.rogue.thief");

            Assert.AreEqual(ProficiencyRank.Untrained, hero.Proficiencies["armor.medium"]);
        }

        [Test]
        public void Cleric_1To20_Cloistered()
        {
            var hero = LevelTo20("class.cleric", "subclass.cleric.cloistered");

            AssertRanks(hero,
                ("perception", E), ("fortitude", E), ("reflex", E), ("will", M),
                ("spellcasting", L), ("weapon.simple", E), ("weapon.unarmed", E), ("weapon.deity-favored", E),
                ("weapon.martial", ProficiencyRank.Untrained), ("armor.unarmored", E), ("armor.light", ProficiencyRank.Untrained));
            AssertSlots(hero, 5, 10, 5, 10);
        }

        [Test]
        public void Cleric_1To20_Warpriest()
        {
            var hero = LevelTo20("class.cleric", "subclass.cleric.warpriest");

            AssertRanks(hero,
                ("fortitude", M), ("will", M), ("spellcasting", M),
                ("weapon.martial", E), ("weapon.deity-favored", M), ("armor.light", E), ("armor.medium", E), ("armor.heavy", ProficiencyRank.Untrained));
        }

        [TestCase("class.sorcerer", "subclass.sorcerer.draconic")]
        [TestCase("class.wizard", "subclass.wizard.battle-magic", "subclass.wizard.spell-blending")]
        public void ArcaneAndBloodlineCasters_1To20(string classId, params string[] subclasses)
        {
            var hero = LevelTo20(classId, subclasses);

            AssertRanks(hero,
                ("perception", E), ("fortitude", E), ("reflex", E), ("will", M),
                ("spellcasting", L), ("weapon.simple", E), ("weapon.unarmed", E), ("armor.unarmored", E), ("class-dc", T),
                ("armor.light", ProficiencyRank.Untrained));
            AssertSlots(hero, 5, 10, 5, 10);
            Assert.AreEqual(16, hero.PendingAttributeBoosts);
        }

        [Test]
        public void SpellSlots_FollowTheTables()
        {
            var wizard = Registry.Get<ClassData>("class.wizard").Spellcasting;
            var sorcerer = Registry.Get<ClassData>("class.sorcerer").Spellcasting;
            var cleric = Registry.Get<ClassData>("class.cleric").Spellcasting;

            Assert.AreEqual(2, wizard.SlotsAt(1, 1));
            Assert.AreEqual(0, wizard.SlotsAt(1, 2));
            Assert.AreEqual(2, wizard.SlotsAt(9, 5));
            Assert.AreEqual(3, wizard.SlotsAt(10, 5));
            Assert.AreEqual(1, wizard.SlotsAt(19, 10));
            Assert.AreEqual(3, sorcerer.SlotsAt(1, 1));
            Assert.AreEqual(4, sorcerer.SlotsAt(20, 9));
            Assert.AreEqual(3, sorcerer.Repertoire.Single(r => r.Level == 1).Ranks[0], "Repertoire grows with the slots: 2 chosen spells plus the bloodline spell.");
            Assert.IsNull(sorcerer.Tradition, "Bloodlines set the sorcerer's tradition.");
            Assert.AreEqual(4, cleric.ExtraSlots.First(e => e.Name == "divine font").Count);
        }

        [Test]
        public void PlayerSelectableFrom_MatchesReleaseOne()
        {
            foreach (var id in new[] { "class.fighter", "class.rogue", "class.cleric", "class.sorcerer" })
            {
                Assert.AreEqual(1, Registry.Get<ClassData>(id).PlayerSelectableFrom, id);
            }

            Assert.IsNull(Registry.Get<ClassData>("class.wizard").PlayerSelectableFrom, "Wizard is companion/NPC only in release 1.");
        }

        [Test]
        public void EverySubclass_AnswersAChoiceItsClassMakes_AndEveryChoiceHasOptions()
        {
            var subclasses = Registry.OfType<SubclassData>().ToList();
            foreach (var subclass in subclasses)
            {
                var owner = Registry.Get<ClassData>(subclass.ClassId);
                Assert.IsTrue(owner.SubclassChoices.Any(c => c.Key == subclass.Choice), $"{subclass.Id}: {owner.Id} has no \"{subclass.Choice}\" choice");
            }

            foreach (var cls in Registry.OfType<ClassData>())
            {
                foreach (var choice in cls.SubclassChoices)
                {
                    Assert.IsTrue(subclasses.Any(s => s.ClassId == cls.Id && s.Choice == choice.Key), $"{cls.Id}: no options for {choice.Key}");
                }
            }

            Assert.AreEqual(10, subclasses.Count(s => s.Choice == "bloodline"));
            var draconic = Registry.Get<SubclassData>("subclass.sorcerer.draconic");
            Assert.IsNull(draconic.Tradition, "A draconic sorcerer's dragon sets the tradition.");
            Assert.AreEqual(4, draconic.TrainedOneOf.Count);
            Assert.IsTrue(subclasses.Where(s => s.Choice == "bloodline" && s != draconic).All(s => s.Tradition != null), "Every other bloodline sets a tradition.");
        }

        [Test]
        public void EveryClassFeature_IsUsedByItsOwnClass()
        {
            // Features come from the class's own levels or from its subclasses' levels (a champion's cause reaction).
            var used = new HashSet<string>(Registry.OfType<ClassData>().SelectMany(c => c.Levels.SelectMany(l => l.Features.Select(f => c.Id + "|" + f)))
                .Concat(Registry.OfType<SubclassData>().SelectMany(s => s.Levels.SelectMany(l => l.Features.Select(f => s.ClassId + "|" + f)))));

            // HH-5: a commander's tactics (folio) and an exemplar's keepsakes (ikons) are picked, not granted at a level; the picks are engine work (engine-gaps.md).
            foreach (var feature in Registry.OfType<ClassFeatureData>().Where(f => f.GrantedByFeat == null || !Registry.TryGet<FeatData>(f.GrantedByFeat, out _))
                .Where(f => f.Traits == null || !f.Traits.Contains("trait.tactic") && !f.Traits.Contains("trait.ikon")))
            {
                Assert.IsTrue(used.Contains(feature.ClassId + "|" + feature.Id), $"{feature.Id} isn't granted by {feature.ClassId}");
            }
        }
    }
}
