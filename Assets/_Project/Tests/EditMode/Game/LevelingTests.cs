using System;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>Quick-start builds, level-up plans (levels 2, 3 and up to 20), XP and respec.</summary>
    public class LevelingTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static BuildData Build(string id) => Registry.Get<BuildData>(id).Clone();

        /// <summary>Fills a plan with the first legal choice for everything.</summary>
        internal static LevelUpPlan AutoFill(LevelUpPlan plan)
        {
            // Z-3: these tests walk every level to 20 to check the engine, so they pick from everything in the data,
            // including the feats and spells the release hides because their rules aren't automated yet.
            plan.HideUnsupported = false;
            var attributes = new[] { CoreAttribute.Strength, CoreAttribute.Dexterity, CoreAttribute.Constitution, CoreAttribute.Wisdom, CoreAttribute.Intelligence, CoreAttribute.Charisma };
            plan.AttributeBoosts.AddRange(attributes.Take(plan.AttributeBoostCount));
            for (var i = 0; i < plan.SkillIncreaseCount; i++)
            {
                plan.SkillIncreases.Add(plan.SkillIncreaseOptions.First());
            }

            for (var i = 0; i < plan.FeatSlots.Count; i++)
            {
                plan.SetFeat(i, plan.FeatOptions(i).First(f => f.Choice == null).Id);
            }

            foreach (var feature in plan.ChoiceFeatures)
            {
                plan.FeatureChoices[feature.Id] = plan.FeatureChoiceOptions(feature).First();
            }

            // New spells first; signature options include the spells just learned, so read the groups again after.
            var taken = new System.Collections.Generic.List<string>();
            foreach (var group in plan.SpellGroups.Where(g => !g.Signature))
            {
                var picks = plan.PicksFor(group.Key);
                picks.AddRange(group.Options.Select(s => s.Id).Where(id => !taken.Contains(id)).Take(group.Count));
                taken.AddRange(picks);
            }

            foreach (var group in plan.SpellGroups.Where(g => g.Signature))
            {
                plan.PicksFor(group.Key).AddRange(group.Options.Select(s => s.Id).Take(group.Count));
            }

            return plan;
        }

        [Test]
        public void FighterWeaponMastery_PicksTheGroup_AtLevel5()
        {
            var build = Build("build.quickstart-fighter");
            build.WeaponGroup = null;
            while (build.Level < 4)
            {
                build = AutoFill(new LevelUpPlan(build, Registry)).Apply();
            }

            var plan = AutoFill(new LevelUpPlan(build, Registry));
            var mastery = plan.ChoiceFeatures.Single();
            Assert.AreEqual("feature.fighter.fighter-weapon-mastery", mastery.Id);
            CollectionAssert.Contains(plan.FeatureChoiceOptions(mastery), "sword");
            plan.FeatureChoices[mastery.Id] = "sword";
            var built = CharacterFactory.Create(plan.Apply(), Registry);
            Assert.AreEqual("sword", built.Character.ChosenWeaponGroup);
        }

        [Test]
        public void CombatFlexibility_AddsAFighterFeatUpToLevel8_AtLevel9()
        {
            var build = Build("build.quickstart-fighter");
            while (build.Level < 8)
            {
                build = AutoFill(new LevelUpPlan(build, Registry)).Apply();
            }

            var plan = AutoFill(new LevelUpPlan(build, Registry));
            var flexibility = plan.ChoiceFeatures.Single(f => f.Id == "feature.fighter.combat-flexibility");
            var options = plan.FeatureChoiceOptions(flexibility);
            Assert.IsTrue(options.All(id => Registry.Get<FeatData>(id).Level <= 8));
            var built = CharacterFactory.Create(plan.Apply(), Registry);
            CollectionAssert.Contains(built.Feats, plan.FeatureChoices[flexibility.Id]);
        }

        [TestCase("build.quickstart-sorcerer")]
        [TestCase("build.vance")]
        public void Casters_LevelOneToTwenty_PickingSpellsEachLevel(string id)
        {
            var build = Build(id);
            var learned = build.Spells.Count;
            while (build.Level < 20)
            {
                var plan = AutoFill(new LevelUpPlan(build, Registry));
                CollectionAssert.IsEmpty(plan.Problems().ToList(), $"level {plan.NewLevel}");
                build = plan.Apply();
            }

            Assert.Greater(build.Spells.Count + build.LevelUps.Sum(l => l.Spells.Count), learned, "spells were learned while levelling");
            Assert.IsNotNull(CharacterFactory.Create(build, Registry));
        }

        [Test]
        public void Wizard_AddsTwoSpellbookSpells_EachLevel()
        {
            var plan = new LevelUpPlan(Build("build.vance"), Registry);
            var book = plan.SpellGroups.Single(g => g.Key == "spellbook");
            Assert.AreEqual(Math.Min(2, book.Options.Count), book.Count);
        }

        [TestCase("build.quickstart-fighter", 23)] // dwarf 10 + fighter 10 + Con 3
        [TestCase("build.quickstart-rogue", 14)]   // elf 6 + rogue 8 + Con 0
        [TestCase("build.quickstart-cleric", 18)]  // human 8 + cleric 8 + Con 2
        [TestCase("build.quickstart-sorcerer", 14)] // halfling 6 + sorcerer 6 + Con 2
        public void QuickStarts_FollowTheCreationRules(string id, int hitPoints)
        {
            var build = Registry.Get<BuildData>(id);
            var draft = CharacterDraft.FromBuild(build, Registry);
            foreach (var step in draft.Steps)
            {
                CollectionAssert.IsEmpty(draft.Problems(step), $"{id} {step}");
            }

            var character = CharacterFactory.Create(build, Registry).Character;
            Assert.AreEqual(hitPoints, character.MaxHitPoints);
            Assert.AreEqual(4, character.Attributes[character.KeyAttribute], "key attribute starts at +4");
        }

        // Player Core class tables: feat slots, skill increases at levels 2 and 3.
        [TestCase("build.quickstart-fighter", 2, "class,skill", 0)]
        [TestCase("build.quickstart-fighter", 3, "general", 1)]
        [TestCase("build.quickstart-rogue", 2, "class,skill", 1)]
        [TestCase("build.quickstart-rogue", 3, "general,skill", 1)]
        [TestCase("build.quickstart-cleric", 2, "class,skill", 0)]
        [TestCase("build.quickstart-cleric", 3, "general", 1)]
        [TestCase("build.quickstart-sorcerer", 2, "class,skill", 0)]
        [TestCase("build.quickstart-sorcerer", 3, "general", 1)]
        [TestCase("build.vance", 2, "class,skill", 0)]
        [TestCase("build.vance", 3, "general", 1)]
        public void LevelUp_GivesTheClassTablesGains(string id, int level, string slots, int skillIncreases)
        {
            var build = Build(id);
            while (build.Level < level - 1)
            {
                build = AutoFill(new LevelUpPlan(build, Registry)).Apply();
            }

            var plan = new LevelUpPlan(build, Registry);
            Assert.AreEqual(level, plan.NewLevel);
            Assert.AreEqual(slots, string.Join(",", plan.FeatSlots));
            Assert.AreEqual(skillIncreases, plan.SkillIncreaseCount);
            Assert.AreEqual(0, plan.AttributeBoostCount);

            var classHp = Registry.Get<ClassData>(build.ClassId).HitPoints;
            var con = plan.Before.Character.Attributes[CoreAttribute.Constitution];
            var perLevelBonus = plan.Before.Character.BonusHitPointsPerLevel;
            Assert.AreEqual(classHp + con + perLevelBonus, plan.HitPointGain);

            AutoFill(plan);
            CollectionAssert.IsEmpty(plan.Problems());
            var after = CharacterFactory.Create(plan.Apply(), Registry);
            Assert.AreEqual(level, after.Character.Level);
            Assert.AreEqual(plan.Before.Character.MaxHitPoints + plan.HitPointGain, after.Character.MaxHitPoints);
        }

        [Test]
        public void LevelUp_ChecksItsChoices()
        {
            var plan = new LevelUpPlan(Build("build.quickstart-rogue"), Registry);
            Assert.That(plan.Problems(), Has.Some.Contains("skill increase"));
            Assert.That(plan.Problems(), Has.Some.Contains("class feat"));

            plan.SkillIncreases.Add("skill.stealth");
            plan.SkillIncreases.Add("skill.stealth");
            Assert.That(plan.Problems(), Has.Some.Contains("can't be raised"), "trained → master at level 2 isn't allowed");
            Assert.Throws<InvalidOperationException>(() => plan.Apply());
        }

        [Test]
        public void LevelUp_DoesntChangeTheOriginalBuild()
        {
            var build = Build("build.quickstart-fighter");
            AutoFill(new LevelUpPlan(build, Registry)).Apply();
            Assert.AreEqual(1, build.Level);
            CollectionAssert.IsEmpty(build.LevelUps);
        }

        [Test]
        public void Fighter_LevelsOneToTwenty()
        {
            var build = Build("build.quickstart-fighter");
            var boostLevels = new System.Collections.Generic.List<int>();
            while (build.Level < 20)
            {
                var plan = AutoFill(new LevelUpPlan(build, Registry));
                if (plan.AttributeBoostCount > 0)
                {
                    boostLevels.Add(plan.NewLevel);
                    Assert.AreEqual(4, plan.AttributeBoostCount);
                }

                CollectionAssert.IsEmpty(plan.Problems(), $"level {plan.NewLevel}");
                build = plan.Apply();
            }

            CollectionAssert.AreEqual(new[] { 5, 10, 15, 20 }, boostLevels);
            var character = CharacterFactory.Create(build, Registry).Character;
            Assert.AreEqual(20, character.Level);
            Assert.AreEqual(19, build.LevelUps.Count);
            Assert.Throws<InvalidOperationException>(() => new LevelUpPlan(build, Registry));
        }

        [Test]
        public void Experience_UnlocksTheLevelUp_AndIsSpent()
        {
            var member = new PartyMember(Build("build.quickstart-cleric"), Registry);
            Assert.IsFalse(member.CanLevelUp);
            member.AddExperience(999);
            Assert.IsFalse(member.CanLevelUp);
            member.AddExperience(121);
            Assert.IsTrue(member.CanLevelUp);

            member.LevelUp(AutoFill(member.PlanLevelUp()));
            Assert.AreEqual(2, member.Level);
            Assert.AreEqual(120, member.Experience);
            Assert.IsFalse(member.CanLevelUp);
        }

        [Test]
        public void LevelUp_KeepsDamageTaken()
        {
            var member = new PartyMember(Build("build.quickstart-fighter"), Registry);
            member.Character.SetHitPoints(member.Character.MaxHitPoints - 7);
            member.AddExperience(1000);
            member.LevelUp(AutoFill(member.PlanLevelUp()));
            Assert.AreEqual(member.Character.MaxHitPoints - 7, member.Character.HitPoints);
        }

        [TestCase(1, 1000)]
        [TestCase(3, 3000)]
        [TestCase(20, 20000)]
        public void RespecFee_IsTenGoldPerLevel(int level, int copper)
        {
            Assert.AreEqual(copper, Respec.Fee(level));
        }

        [Test]
        public void Respec_KeepsLevelAndXp_ThenLevelsBackForFree()
        {
            var member = new PartyMember(Build("build.quickstart-fighter"), Registry);
            member.AddExperience(1000);
            member.LevelUp(AutoFill(member.PlanLevelUp()));
            member.AddExperience(500);
            var purse = new Purse(2500);

            var fresh = CharacterCreationTests.HumanFighter().ToBuild("build.temp");
            Assert.IsTrue(Respec.TryApply(member, fresh, purse));
            Assert.AreEqual(500, purse.Copper, "paid 20 gp for level 2");
            Assert.AreEqual("build.quickstart-fighter", member.Build.Id, "same character");
            Assert.AreEqual(1, member.Level);
            Assert.AreEqual(500, member.Experience);
            Assert.IsTrue(member.CanLevelUp);

            member.LevelUp(AutoFill(member.PlanLevelUp()));
            Assert.AreEqual(2, member.Level);
            Assert.AreEqual(500, member.Experience, "retaken levels cost no XP");
            Assert.IsFalse(member.CanLevelUp);
            Assert.AreEqual("ancestry.human", member.Build.AncestryId);
        }

        [Test]
        public void Respec_NeedsTheFee()
        {
            var member = new PartyMember(Build("build.quickstart-fighter"), Registry);
            var purse = new Purse(999);
            Assert.IsFalse(Respec.TryApply(member, CharacterCreationTests.HumanFighter().ToBuild("build.temp"), purse));
            Assert.AreEqual(999, purse.Copper);
            Assert.AreEqual("ancestry.dwarf", member.Build.AncestryId);
        }

        [Test]
        public void Casters_GetSpellAttackAndDc()
        {
            // Maren: Wis +4, trained in spellcasting at level 1 (+2 + level 1): attack +7, DC 17.
            var cleric = CharacterFactory.Create(Build("build.quickstart-cleric"), Registry).Character;
            Assert.AreEqual(7, cleric.GetStatistic(StandardStatistics.SpellAttack).Modifier);
            Assert.AreEqual(17, cleric.GetStatistic(StandardStatistics.SpellDc).Dc);
            var sorcerer = CharacterFactory.Create(Build("build.quickstart-sorcerer"), Registry).Character;
            Assert.AreEqual(CoreAttribute.Charisma, sorcerer.SpellcastingAttribute);
            Assert.IsNull(CharacterFactory.Create(Build("build.quickstart-fighter"), Registry).Character.SpellcastingAttribute);
        }

        [Test]
        public void ExportedBuild_RoundTrips()
        {
            var build = AutoFill(new LevelUpPlan(Build("build.quickstart-sorcerer"), Registry)).Apply();
            var json = build.ToJson();
            StringAssert.Contains("\"ancestryId\": \"ancestry.halfling\"", json);
            var copy = build.Clone();
            Assert.AreEqual(build.LevelUps[0].Feats, copy.LevelUps[0].Feats);
            Assert.AreEqual(CharacterFactory.Create(build, Registry).Character.MaxHitPoints, CharacterFactory.Create(copy, Registry).Character.MaxHitPoints);
        }
    }
}
