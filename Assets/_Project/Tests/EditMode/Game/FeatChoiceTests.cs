using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Rules.Statistics;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>4-11 group 2: feats that ask for a pick (skills, saves, Lore, weapons, ancestries, other feats).</summary>
    public class FeatChoiceTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static BuildData Fighter() => Registry.Get<BuildData>("build.quickstart-fighter").Clone();

        private static BuildData Cleric() => Registry.Get<BuildData>("build.quickstart-cleric").Clone();

        private static Crpg.Rules.Creatures.Character Build(BuildData build) => CharacterFactory.Create(build, Registry).Character;

        private static void Take(BuildData build, string featId, params string[] values)
        {
            build.Feats.Add(featId);
            build.FeatChoices.Add(new BuildFeatChoiceData { Feat = featId, Values = values.ToList() });
        }

        [Test]
        public void SkillTraining_TrainsThePickedSkill()
        {
            var build = Fighter();
            Assert.AreEqual(ProficiencyRank.Untrained, Build(build).Proficiencies["skill.arcana"]);
            Take(build, "feat.skill-training", "skill.arcana");
            Assert.AreEqual(ProficiencyRank.Trained, Build(build).Proficiencies["skill.arcana"]);
        }

        [Test]
        public void SkillTraining_TakenTwice_TrainsBothPicks()
        {
            var build = Fighter();
            Take(build, "feat.skill-training", "skill.arcana");
            Take(build, "feat.skill-training", "skill.occultism");
            var hero = Build(build);
            Assert.AreEqual(ProficiencyRank.Trained, hero.Proficiencies["skill.arcana"]);
            Assert.AreEqual(ProficiencyRank.Trained, hero.Proficiencies["skill.occultism"]);
        }

        [TestCase(1, ProficiencyRank.Expert)]
        [TestCase(17, ProficiencyRank.Master)]
        public void CannyAcumen_MakesThePickedSaveExpert_MasterAt17(int level, ProficiencyRank expected)
        {
            var build = Cleric();
            Take(build, "feat.canny-acumen", "reflex");
            build.Level = level;
            Assert.AreEqual(expected, Build(build).Proficiencies["reflex"]);
        }

        [TestCase(1, ProficiencyRank.Trained)]
        [TestCase(3, ProficiencyRank.Expert)]
        [TestCase(7, ProficiencyRank.Master)]
        [TestCase(20, ProficiencyRank.Legendary)]
        public void AdditionalLore_TrainsTheLore_AndRaisesItAt3_7_15(int level, ProficiencyRank expected)
        {
            var lore = FeatChoiceRules.LoreSkills(Registry).First();
            var build = Fighter();
            Take(build, "feat.additional-lore", lore);
            build.Level = level;
            Assert.AreEqual(expected, Build(build).Proficiencies[lore]);
        }

        [Test]
        public void GeneralTraining_GrantsThePickedFeat_WithItsOwnChoice()
        {
            var build = Cleric();
            build.Feats.Add("feat.general-training");
            build.FeatChoices.Add(new BuildFeatChoiceData { Feat = "feat.general-training", Values = { "feat.canny-acumen" } });
            build.FeatChoices.Add(new BuildFeatChoiceData { Feat = "feat.canny-acumen", Values = { "will" } });

            var built = CharacterFactory.Create(build, Registry);
            Assert.IsTrue(built.HasFeat("feat.canny-acumen"), "the granted feat counts as taken");
            Assert.AreEqual(ProficiencyRank.Expert, built.Character.Proficiencies["will"]);
            CollectionAssert.AreEqual(new[] { "will" }, built.ChosenFor("feat.canny-acumen").ToList());
        }

        [Test]
        public void AdoptedAncestry_OpensThatAncestrysFeats()
        {
            var build = Cleric();
            Take(build, "feat.adopted-ancestry", "ancestry.dwarf");
            var built = CharacterFactory.Create(build, Registry);
            var context = FeatRules.ContextFor(built, Registry, built.Feats);
            var options = FeatRules.Options(Registry, FeatRules.AncestrySlot, context).Select(f => f.Id).ToList();
            CollectionAssert.Contains(options, "feat.dwarven-weapon-familiarity");
        }

        [Test]
        public void WeaponProficiency_TrainsMartial_ThenAnAdvancedWeapon()
        {
            var cleric = Cleric();
            cleric.Feats.Add("feat.weapon-proficiency");
            Assert.AreEqual(ProficiencyRank.Trained, Build(cleric).Proficiencies[ProficiencyKeys.MartialWeapons]);

            var fighter = Fighter();
            fighter.Level = 3;
            fighter.LevelUps.Add(new BuildLevelUpData { Level = 2 });
            fighter.LevelUps.Add(new BuildLevelUpData { Level = 3, Feats = { "feat.weapon-proficiency" }, FeatChoices = { new BuildFeatChoiceData { Feat = "feat.weapon-proficiency", Values = { "item.dwarven-waraxe" } } } });
            var hero = Build(fighter);
            var waraxe = Registry.Get<WeaponData>("item.dwarven-waraxe").ToWeaponProfile();
            Assert.AreEqual(ProficiencyRank.Trained, hero.Proficiencies["item.dwarven-waraxe"]);
            Assert.GreaterOrEqual(hero.WeaponRank(waraxe), ProficiencyRank.Trained);
        }

        [Test]
        public void Draft_RequiresThePick_AndSavesIt()
        {
            var draft = CharacterCreationTests.HumanFighter();
            var slot = draft.FeatSlots.Select((s, i) => (s, i)).First(x => x.s.Type == FeatRules.AncestrySlot).i;
            draft.SetFeat(slot, "feat.natural-ambition");
            Assert.IsTrue(draft.Problems(CreationStep.Feats).Any(p => p.Contains("Natural Ambition")), "needs its class feat");

            var options = draft.ChoiceOptions(slot, false, out var required);
            Assert.AreEqual(1, required);
            CollectionAssert.Contains(options, "feat.sudden-charge");
            var other = draft.FeatAt(draft.FeatSlots.Select((s, i) => (s, i)).First(x => x.s.Type == FeatRules.ClassSlot).i);
            var pick = options.First(o => o != other);
            draft.FeatPicks.For(slot).Add(pick);
            CollectionAssert.IsEmpty(draft.Problems(CreationStep.Feats));

            var build = draft.ToBuild("build.test");
            Assert.AreEqual(pick, build.FeatChoices.Single(c => c.Feat == "feat.natural-ambition").Values.Single());
            Assert.IsTrue(CharacterFactory.Create(build, Registry).HasFeat(pick));

            // Read back for a respec: the pick comes with it.
            var again = CharacterDraft.FromBuild(build, Registry);
            CollectionAssert.AreEqual(new[] { pick }, again.FeatPicks.For(slot));
        }

        [Test]
        public void Draft_ChangingTheFeat_ForgetsThePick()
        {
            var draft = CharacterCreationTests.HumanFighter();
            var slot = draft.FeatSlots.Select((s, i) => (s, i)).First(x => x.s.Type == FeatRules.AncestrySlot).i;
            draft.SetFeat(slot, "feat.natural-skill");
            draft.FeatPicks.For(slot).AddRange(new[] { "skill.arcana", "skill.nature" });
            draft.SetFeat(slot, "feat.natural-ambition");
            CollectionAssert.IsEmpty(draft.FeatPicks.For(slot));
        }

        [Test]
        public void LevelUp_SkillTrainingPick_IsRequired_AndRecorded()
        {
            var build = Registry.Get<BuildData>("build.quickstart-rogue").Clone();
            build.Level = 2;
            build.LevelUps.Add(new BuildLevelUpData { Level = 2, Feats = { "feat.mobility", "feat.quick-jump" }, SkillIncreases = { "skill.acrobatics" } });
            var plan = new LevelUpPlan(build, Registry) { HideUnsupported = false };
            var generalSlot = plan.FeatSlots.ToList().IndexOf(FeatRules.GeneralSlot);
            Assert.GreaterOrEqual(generalSlot, 0, "level 3 has a general feat");
            plan.SkillIncreases.Add(plan.SkillIncreaseOptions.First());
            for (var i = 0; i < plan.FeatSlots.Count; i++)
            {
                if (i != generalSlot)
                {
                    plan.SetFeat(i, plan.FeatOptions(i).First(f => f.Choice == null).Id);
                }
            }

            plan.SetFeat(generalSlot, "feat.skill-training");
            Assert.IsFalse(plan.IsValid);

            var options = plan.ChoiceOptions(generalSlot, false, out _);
            plan.FeatPicks.For(generalSlot).Add(options.First());
            CollectionAssert.IsEmpty(plan.Problems());
            var after = plan.Apply();
            Assert.AreEqual(options.First(), after.LevelUps.Last().FeatChoices.Single().Values.Single());
            Assert.AreEqual(ProficiencyRank.Trained, CharacterFactory.Create(after, Registry).Character.Proficiencies[options.First()]);
        }

        [Test]
        public void ClericDraft_AsksForTheDomainOfTheirGrantedDomainInitiate()
        {
            var build = TestContent.Loaded.Registry.Get<BuildData>("build.quickstart-cleric").Clone();
            build.FeatChoices.RemoveAll(c => c.Feat == "feat.domain-initiate");
            var draft = CharacterDraft.FromBuild(build, TestContent.Loaded.Registry);

            var (feat, options, required) = draft.AutomaticChoices().Single(c => c.feat.Id == "feat.domain-initiate");
            Assert.AreEqual(1, required);
            CollectionAssert.AreEquivalent(TestContent.Loaded.Registry.Get<SaintData>(build.SaintId).Domains, options);
            Assert.IsTrue(draft.Problems(CreationStep.Feats).Any());

            draft.PicksForAutomatic(feat.Id).Add(options[0]);
            Assert.IsFalse(draft.Problems(CreationStep.Feats).Any(), string.Join("; ", draft.Problems(CreationStep.Feats)));
            var rebuilt = draft.ToBuild("build.test");
            Assert.AreEqual(options[0], rebuilt.FeatChoices.Single(c => c.Feat == "feat.domain-initiate").Values.Single());
            Assert.AreEqual(options[0], CharacterDraft.FromBuild(rebuilt, TestContent.Loaded.Registry).PicksForAutomatic(feat.Id).Single());
        }
    }
}
