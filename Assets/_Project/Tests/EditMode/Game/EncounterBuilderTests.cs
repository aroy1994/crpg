using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Party;
using Crpg.Rules.Dice;
using Crpg.Rules.Encounters;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>4-8: XP budgets, elite/weak adjustments, scaled encounters and the difficulty setting.</summary>
    public class EncounterBuilderTests
    {
        private const string Cutthroat = "creature.hollow-banner-cutthroat";
        private const string Bandits = "encounter.test-bandits";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static EncounterData TestBandits => Registry.Get<EncounterData>(Bandits);

        // ---- Budget ----

        [TestCase(Threat.Trivial, 4, 40)]
        [TestCase(Threat.Low, 4, 60)]
        [TestCase(Threat.Moderate, 4, 80)]
        [TestCase(Threat.Severe, 4, 120)]
        [TestCase(Threat.Extreme, 4, 160)]
        [TestCase(Threat.Trivial, 3, 30)]
        [TestCase(Threat.Low, 3, 40)]
        [TestCase(Threat.Moderate, 3, 60)]
        [TestCase(Threat.Severe, 3, 90)]
        [TestCase(Threat.Extreme, 3, 120)]
        [TestCase(Threat.Moderate, 5, 100)]
        public void Budget_ByThreatAndPartySize(Threat threat, int size, int budget)
        {
            Assert.AreEqual(budget, EncounterBudget.For(threat, size));
        }

        [TestCase(1, 1, 40)]
        [TestCase(1, 5, 160)]
        [TestCase(1, -3, 10)]
        [TestCase(20, 20, 40)]
        [TestCase(20, 16, 10)]
        [TestCase(20, 15, 0)]
        [TestCase(20, 24, 160)]
        [TestCase(20, 22, 80)]
        public void CreatureCost_ByLevelAgainstTheParty(int partyLevel, int creatureLevel, int xp)
        {
            Assert.AreEqual(xp, EncounterBudget.CreatureCost(creatureLevel, partyLevel));
        }

        [Test]
        public void ThreatOf_ReadsTheBudgetBack()
        {
            Assert.AreEqual(Threat.Moderate, EncounterBudget.ThreatOf(80, 4));
            Assert.AreEqual(Threat.Severe, EncounterBudget.ThreatOf(90, 3));
            Assert.AreEqual(Threat.Trivial, EncounterBudget.ThreatOf(30, 4));
        }

        // ---- Elite and weak ----

        [TestCase(-1, Adjustment.Elite, 1)]
        [TestCase(0, Adjustment.Elite, 2)]
        [TestCase(1, Adjustment.Elite, 2)]
        [TestCase(20, Adjustment.Elite, 21)]
        [TestCase(1, Adjustment.Weak, -1)]
        [TestCase(2, Adjustment.Weak, 1)]
        [TestCase(20, Adjustment.Weak, 19)]
        public void AdjustedLevel(int level, Adjustment adjustment, int expected)
        {
            Assert.AreEqual(expected, CreatureAdjustment.Level(level, adjustment));
        }

        [TestCase(1, Adjustment.Elite, 10)]
        [TestCase(4, Adjustment.Elite, 15)]
        [TestCase(5, Adjustment.Elite, 20)]
        [TestCase(20, Adjustment.Elite, 30)]
        [TestCase(2, Adjustment.Weak, -10)]
        [TestCase(5, Adjustment.Weak, -15)]
        [TestCase(20, Adjustment.Weak, -20)]
        [TestCase(21, Adjustment.Weak, -30)]
        public void HitPointChange(int level, Adjustment adjustment, int expected)
        {
            Assert.AreEqual(expected, CreatureAdjustment.HitPoints(level, adjustment));
        }

        [Test]
        public void EliteCutthroat_GetsTwoMoreOnEverything()
        {
            var normal = Registry.Get<CreatureData>(Cutthroat);
            var elite = CreatureAdjuster.Adjusted(normal, Adjustment.Elite);
            Assert.AreEqual(2, elite.Level);
            Assert.AreEqual(normal.ArmorClass + 2, elite.ArmorClass);
            Assert.AreEqual(normal.HitPoints + 10, elite.HitPoints);
            Assert.AreEqual(normal.Saves.Reflex + 2, elite.Saves.Reflex);
            Assert.AreEqual(normal.Perception + 2, elite.Perception);
            Assert.AreEqual(normal.Skills["skill.stealth"] + 2, elite.Skills["skill.stealth"]);
            Assert.AreEqual(normal.Strikes[0].AttackBonus + 2, elite.Strikes[0].AttackBonus);
            Assert.AreEqual("1d6+4", elite.Strikes[0].Damage);
            Assert.AreEqual("1d6+2", elite.Strikes[1].Damage);
            Assert.AreEqual(normal.Name, elite.Name, "Z-2: elite is a tag beside the name, not part of it");
            Assert.AreEqual("Elite", CreatureAdjuster.Tag(Adjustment.Elite));
            Assert.AreEqual(1, normal.Level, "the content itself is untouched");
        }

        [Test]
        public void WeakCutthroat_GetsTwoLess_AndDropsToLevelMinusOne()
        {
            var normal = Registry.Get<CreatureData>(Cutthroat);
            var weak = CreatureAdjuster.Adjusted(normal, Adjustment.Weak);
            Assert.AreEqual(-1, weak.Level);
            Assert.AreEqual(normal.HitPoints - 10, weak.HitPoints);
            Assert.AreEqual(normal.ArmorClass - 2, weak.ArmorClass);
            Assert.AreEqual("1d6", weak.Strikes[0].Damage);
            Assert.AreEqual("1d6-2", weak.Strikes[1].Damage);
        }

        [TestCase("1d6+2", 2, "1d6+4")]
        [TestCase("2d8", -2, "2d8-2")]
        [TestCase("1d4-1", 2, "1d4+1")]
        [TestCase("1d6+2", -2, "1d6")]
        public void DamageModifier(string damage, int delta, string expected)
        {
            Assert.AreEqual(expected, CreatureAdjuster.WithModifier(damage, delta));
        }

        // ---- Scaling ----

        [Test]
        public void TestBandits_AtLevel1_AreTheFourCutthroatsAsWritten()
        {
            var plan = EncounterPlanner.Plan(TestBandits, Registry, 1, 4, Difficulty.Normal);
            Assert.AreEqual(4, plan.Creatures.Count);
            Assert.IsTrue(plan.Creatures.All(c => c.Final == Adjustment.Normal));
            Assert.AreEqual(160, plan.Budget);
            Assert.AreEqual(160, plan.Xp);
            Assert.IsNull(plan.Warning);
        }

        [Test]
        public void ScalingUp_AddsAndStrengthens_ToMeetTheBudget()
        {
            var plan = EncounterPlanner.Plan(TestBandits, Registry, 2, 4, Difficulty.Normal);
            Assert.AreEqual(160, plan.Xp, "level 1 cutthroats are worth 30 each to a level 2 party");
            Assert.AreEqual(5, plan.Creatures.Count, "one more cutthroat first (adding is preferred)");
            Assert.AreEqual(1, plan.Creatures.Count(c => c.Adjustment == Adjustment.Elite));
        }

        [Test]
        public void ScalingDown_RemovesForASmallerParty()
        {
            var plan = EncounterPlanner.Plan(TestBandits, Registry, 1, 3, Difficulty.Normal);
            Assert.AreEqual(120, plan.Budget);
            Assert.AreEqual(120, plan.Xp);
            Assert.AreEqual(3, plan.Creatures.Count);
        }

        [Test]
        public void AboveTheMaximum_StaysBalancedForTheMaximum()
        {
            var atMax = EncounterPlanner.Plan(TestBandits, Registry, 3, 4, Difficulty.Normal);
            var above = EncounterPlanner.Plan(TestBandits, Registry, 20, 4, Difficulty.Normal);
            Assert.AreEqual(3, above.BalancedForLevel);
            Assert.AreEqual(Describe(atMax), Describe(above));
            Assert.LessOrEqual(above.Creatures.Count, EncounterPlanner.MaxCreatures);
            Assert.IsNull(above.Warning);
        }

        [Test]
        public void BelowTheMinimum_NoScalingDown_AndAWarning()
        {
            var encounter = Scaled(minLevel: 3, maxLevel: 5, Threat.Moderate);
            var atMin = EncounterPlanner.Plan(encounter, Registry, 3, 4, Difficulty.Normal);
            var below = EncounterPlanner.Plan(encounter, Registry, 1, 4, Difficulty.Normal);
            Assert.AreEqual(3, below.BalancedForLevel);
            Assert.AreEqual(Describe(atMin), Describe(below));
            Assert.AreEqual(EncounterPlan.DangerWarning, below.Warning);
            Assert.IsNull(atMin.Warning);
        }

        [Test]
        public void WithoutExtras_OnlyEliteOrWeakChange()
        {
            var encounter = Scaled(minLevel: 1, maxLevel: 5, Threat.Severe);
            encounter.AllowedExtras.Clear();
            var plan = EncounterPlanner.Plan(encounter, Registry, 1, 4, Difficulty.Normal);
            Assert.AreEqual(2, plan.Creatures.Count);
            Assert.IsTrue(plan.Creatures.All(c => c.Adjustment == Adjustment.Elite), "two elite cutthroats: 60 + 60 = the severe 120");
            Assert.AreEqual(120, plan.Xp);
        }

        [TestCase(1)]
        [TestCase(20)]
        public void FixedEncounters_NeverChange(int partyLevel)
        {
            var encounter = Scaled(minLevel: 1, maxLevel: 1, Threat.Low);
            encounter.LevelType = EncounterData.Fixed;
            var plan = EncounterPlanner.Plan(encounter, Registry, partyLevel, 4, Difficulty.Normal);
            Assert.AreEqual(2, plan.Creatures.Count);
            Assert.IsTrue(plan.Creatures.All(c => c.Adjustment == Adjustment.Normal));
            Assert.AreEqual(1, plan.BalancedForLevel);
        }

        // ---- Difficulty ----

        [TestCase(Difficulty.Story, Adjustment.Weak)]
        [TestCase(Difficulty.Normal, Adjustment.Normal)]
        [TestCase(Difficulty.Hard, Adjustment.Elite)]
        public void Difficulty_AdjustsEveryEnemy_ButNotTheXp(Difficulty difficulty, Adjustment expected)
        {
            var plan = EncounterPlanner.Plan(TestBandits, Registry, 1, 4, difficulty);
            Assert.IsTrue(plan.Creatures.All(c => c.Final == expected));
            Assert.AreEqual(160, plan.Xp);
            Assert.AreEqual(1, plan.ExperienceLevel(plan.Creatures[0], Registry), "XP counts the creature as scaled, not as the setting made it");
        }

        [Test]
        public void Difficulty_StacksWithScaling_WithinWeakToElite()
        {
            var plan = EncounterPlanner.Plan(TestBandits, Registry, 2, 4, Difficulty.Hard);
            Assert.IsTrue(plan.Creatures.All(c => c.Final == Adjustment.Elite), "elite stays elite on Hard");
            plan = EncounterPlanner.Plan(TestBandits, Registry, 2, 4, Difficulty.Story);
            Assert.AreEqual(1, plan.Creatures.Count(c => c.Final == Adjustment.Normal), "the scaled-up elite is normal on Story");
        }

        [Test]
        public void Difficulty_IsSaved()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.hero").Clone());
            party.Difficulty = Difficulty.Hard;
            var file = Crpg.Game.Saves.SaveWriter.Write(party, new Crpg.Game.Inventory.LootPile(), new Crpg.Game.Saves.SaveHeader { Name = "t" }, new Crpg.Game.Saves.SceneState(), "test");
            var loaded = Crpg.Game.Saves.SaveReader.Read(Crpg.Game.Saves.SaveFormat.Parse(Crpg.Game.Saves.SaveFormat.Text(file)), Registry);
            Assert.AreEqual(Difficulty.Hard, loaded.Party.Difficulty);
        }

        [Test]
        public void StoryFlagConditions()
        {
            var encounter = Scaled(1, 1, Threat.Low);
            encounter.RequiresFlags.Add("flag.test-gate-opened");
            var party = new PartyState(Registry);
            Assert.IsFalse(EncounterPlanner.IsAvailable(encounter, party.Flags));
            party.Flags.Set("flag.test-gate-opened", true);
            Assert.IsTrue(EncounterPlanner.IsAvailable(encounter, party.Flags));
        }

        [Test]
        public void EnemyXp_UsesTheScaledLevel_NotTheDifficultyLevel()
        {
            var hero = CombatTestKit.Party("build.quickstart-fighter", 0, 0, 0);
            var enemy = CombatantFactory.FromCreature(CreatureAdjuster.Adjusted(Registry.Get<CreatureData>(Cutthroat), Adjustment.Weak), "weak#0", 1);
            enemy.Position = new Crpg.Game.Movement.GroundPoint(0, 5);
            enemy.ExperienceLevel = 1;
            var dice = new ScriptedDiceRoller();
            var encounter = CombatTestKit.StartWithFirstActing(dice, null, hero, enemy);
            enemy.Creature.TakeDamage(enemy.Creature.HitPoints + 100);
            encounter.EndTurn();
            Assert.AreEqual(40, encounter.ExperienceAwarded);
        }

        private static EncounterData Scaled(int minLevel, int maxLevel, Threat threat)
        {
            return new EncounterData
            {
                Id = "encounter.test-in-code",
                Name = "test",
                Creatures = new List<EncounterCreatureData> { new EncounterCreatureData { CreatureId = Cutthroat, Count = 2 } },
                AllowedExtras = new List<string> { Cutthroat },
                LevelType = EncounterData.Scaled,
                MinLevel = minLevel,
                MaxLevel = maxLevel,
                Threat = threat.ToString().ToLowerInvariant(),
            };
        }

        private static string Describe(EncounterPlan plan) => string.Join(",", plan.Creatures.Select(c => $"{c.CreatureId}:{c.Adjustment}"));
    }
}
