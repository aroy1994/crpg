using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Creatures;
using Crpg.Rules.Progression;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Rules
{
    public class ProgressionTests
    {
        private static readonly string Athletics = StandardStatistics.SkillId("athletics");

        // A made-up class progression for tests only (real class data arrives in 4-3).
        private static ClassProgression TestProgression()
        {
            LevelGains At(int level, params (string key, ProficiencyRank rank)[] ranks)
            {
                return new LevelGains(
                    level,
                    ranks.ToDictionary(r => r.key, r => r.rank),
                    features: new[] { $"feature.test-{level}" },
                    featSlots: new[] { "class" });
            }

            return new ClassProgression("class.test", new[]
            {
                At(1,
                    (StandardStatistics.Perception, ProficiencyRank.Trained),
                    (StandardStatistics.Fortitude, ProficiencyRank.Trained),
                    (StandardStatistics.Reflex, ProficiencyRank.Trained),
                    (StandardStatistics.Will, ProficiencyRank.Trained),
                    (Athletics, ProficiencyRank.Trained),
                    (StandardStatistics.ClassDc, ProficiencyRank.Trained),
                    (ProficiencyKeys.Unarmored, ProficiencyRank.Trained)),
                At(3, (StandardStatistics.Fortitude, ProficiencyRank.Expert)),
                At(5, (StandardStatistics.Perception, ProficiencyRank.Expert)),
                At(7, (Athletics, ProficiencyRank.Expert), (StandardStatistics.Reflex, ProficiencyRank.Expert)),
                At(9, (StandardStatistics.Fortitude, ProficiencyRank.Master), (StandardStatistics.ClassDc, ProficiencyRank.Expert)),
                At(11, (StandardStatistics.Will, ProficiencyRank.Expert), (ProficiencyKeys.Unarmored, ProficiencyRank.Expert)),
                At(13, (StandardStatistics.Perception, ProficiencyRank.Master)),
                At(15, (Athletics, ProficiencyRank.Master)),
                At(17, (StandardStatistics.Fortitude, ProficiencyRank.Legendary), (StandardStatistics.ClassDc, ProficiencyRank.Master)),
                At(19, (Athletics, ProficiencyRank.Legendary), (ProficiencyKeys.Unarmored, ProficiencyRank.Master)),
            });
        }

        /// <summary>The rank the test progression gives a key at a level, worked out independently of the engine.</summary>
        private static ProficiencyRank ExpectedRank(string key, int level)
        {
            var steps = new Dictionary<string, int[]>
            {
                // Levels at which the key reaches trained, expert, master, legendary.
                { StandardStatistics.Perception, new[] { 1, 5, 13 } },
                { StandardStatistics.Fortitude, new[] { 1, 3, 9, 17 } },
                { StandardStatistics.Reflex, new[] { 1, 7 } },
                { StandardStatistics.Will, new[] { 1, 11 } },
                { Athletics, new[] { 1, 7, 15, 19 } },
                { StandardStatistics.ClassDc, new[] { 1, 9, 17 } },
                { ProficiencyKeys.Unarmored, new[] { 1, 11, 19 } },
            };

            return (ProficiencyRank)steps[key].Count(l => l <= level);
        }

        private static Character MakeCharacter(int level = 1)
        {
            // Str +4, Dex +2, Con +2, Int 0, Wis +1, Cha 0; ancestry 8 HP, class 10 HP.
            var hero = new Character("Test Hero", level, new AttributeSet(4, 2, 2, 0, 1, 0), 8, 10, CoreAttribute.Strength);
            hero.SetProgression(TestProgression());
            return hero;
        }

        [Test]
        public void Experience_1000PerLevel_RemainderCarriesOver()
        {
            var hero = MakeCharacter();

            Assert.IsEmpty(hero.AddExperience(999));
            Assert.AreEqual(1, hero.Level);

            var levelUps = hero.AddExperience(1);
            Assert.AreEqual(1, levelUps.Count);
            Assert.AreEqual(2, hero.Level);
            Assert.AreEqual(0, hero.Experience);

            levelUps = hero.AddExperience(2500);
            Assert.AreEqual(2, levelUps.Count);
            Assert.AreEqual(4, hero.Level);
            Assert.AreEqual(500, hero.Experience);
        }

        [Test]
        public void Experience_StopsAtLevel20()
        {
            var hero = MakeCharacter(19);

            hero.AddExperience(1500);

            Assert.AreEqual(20, hero.Level);
            Assert.AreEqual(0, hero.Experience);
            Assert.IsEmpty(hero.AddExperience(5000));
            Assert.AreEqual(20, hero.Level);
            Assert.Throws<InvalidOperationException>(() => hero.GainLevel());
        }

        [Test]
        public void Experience_RejectsNegative()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MakeCharacter().AddExperience(-1));
        }

        [Test]
        public void Leveling1To20_UpdatesEveryProficiencyBasedStatistic()
        {
            var hero = MakeCharacter();
            var checks = new (string id, int attribute)[]
            {
                (StandardStatistics.Perception, 1),
                (StandardStatistics.Fortitude, 2),
                (StandardStatistics.Reflex, 2),
                (StandardStatistics.Will, 1),
                (Athletics, 4),
                (StandardStatistics.ClassDc, 4),
            };

            for (var level = 1; level <= 20; level++)
            {
                if (level > 1)
                {
                    hero.AddExperience(1000);
                }

                Assert.AreEqual(level, hero.Level);
                foreach (var (id, attribute) in checks)
                {
                    var expected = attribute + Proficiency.Bonus(ExpectedRank(id, level), level);
                    Assert.AreEqual(expected, hero.GetStatistic(id).Modifier, $"{id} at level {level}");
                }

                var expectedAc = 10 + 2 + Proficiency.Bonus(ExpectedRank(ProficiencyKeys.Unarmored, level), level);
                Assert.AreEqual(expectedAc, hero.ArmorClass().Dc, $"AC at level {level}");
                Assert.AreEqual(8 + (12 * level), hero.MaxHitPoints, $"Max HP at level {level}");
            }

            // Spot checks against hand-worked numbers.
            Assert.AreEqual(2 + 20 + 8, hero.GetStatistic(StandardStatistics.Fortitude).Modifier, "Legendary Fortitude at 20.");
            Assert.AreEqual(2 + 20 + 4, hero.GetStatistic(StandardStatistics.Reflex).Modifier, "Expert Reflex at 20 (Dex +2).");
            Assert.AreEqual(10 + 4 + 20 + 6, hero.GetStatistic(StandardStatistics.ClassDc).Dc, "Master class DC at 20.");
        }

        [Test]
        public void SetProgression_AtAHigherLevel_AppliesEveryEarlierLevel()
        {
            var hero = MakeCharacter(10);

            Assert.AreEqual(ProficiencyRank.Master, hero.Proficiencies[StandardStatistics.Fortitude]);
            Assert.AreEqual(ProficiencyRank.Expert, hero.Proficiencies[Athletics]);
            Assert.AreEqual(5, hero.Features.Count, "Gains at levels 1, 3, 5, 7 and 9.");
            Assert.AreEqual(5, hero.FeatSlots.Count, "One class feat slot at each of those levels.");
        }

        [Test]
        public void LevelUp_RaisesCurrentHpWithMax()
        {
            var hero = MakeCharacter();
            hero.TakeDamage(5); // 20 -> 15

            var levelUp = hero.GainLevel();

            Assert.AreEqual(12, levelUp.MaxHitPointsGained);
            Assert.AreEqual(32, hero.MaxHitPoints);
            Assert.AreEqual(27, hero.HitPoints);
        }

        [Test]
        public void LevelUp_ReportsTheGains()
        {
            var hero = MakeCharacter(2);

            var levelUp = hero.AddExperience(1000).Single();

            Assert.AreEqual(3, levelUp.NewLevel);
            Assert.AreEqual(ProficiencyRank.Expert, levelUp.Gains.Proficiencies[StandardStatistics.Fortitude]);
            CollectionAssert.Contains(hero.Features, "feature.test-3");
        }

        [Test]
        public void Proficiency_NeverDropsWhenDataRepeatsALowerRank()
        {
            var progression = new ClassProgression("class.test", new[]
            {
                new LevelGains(1, new Dictionary<string, ProficiencyRank> { { StandardStatistics.Will, ProficiencyRank.Expert } }),
                new LevelGains(2, new Dictionary<string, ProficiencyRank> { { StandardStatistics.Will, ProficiencyRank.Trained } }),
            });
            var hero = new Character("Test Hero", 2, new AttributeSet(0, 0, 0, 0, 0, 0), 8, 8, CoreAttribute.Strength);

            hero.SetProgression(progression);

            Assert.AreEqual(ProficiencyRank.Expert, hero.Proficiencies[StandardStatistics.Will]);
        }

        [Test]
        public void ClassProgression_RejectsBadData()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LevelGains(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LevelGains(21));
            Assert.Throws<ArgumentException>(() => new ClassProgression("class.test", new[] { new LevelGains(2), new LevelGains(2) }));
        }

        [Test]
        public void CharacterWithoutProgression_StillLevels()
        {
            var hero = new Character("Test Hero", 1, new AttributeSet(0, 0, 1, 0, 0, 0), 6, 8, CoreAttribute.Strength);

            hero.AddExperience(1000);

            Assert.AreEqual(2, hero.Level);
            Assert.AreEqual(6 + (9 * 2), hero.MaxHitPoints);
        }
    }
}
