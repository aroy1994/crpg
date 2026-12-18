using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>Character creation rules (Player Core): boosts, the +4 cap, skills, feat slots and prerequisites.</summary>
    public class CharacterCreationTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        /// <summary>A human fighter with every step filled in: Str ends at +4, the most a level-1 character can have.</summary>
        internal static CharacterDraft HumanFighter()
        {
            var draft = new CharacterDraft(Registry);
            draft.SetAncestry("ancestry.human");
            draft.HeritageId = "heritage.versatile-human";
            draft.SetBackground("background.guard");
            draft.SetClass("class.fighter");
            draft.AncestryFreeBoosts.AddRange(new[] { CoreAttribute.Strength, CoreAttribute.Constitution });
            draft.BackgroundBoost = CoreAttribute.Strength;
            draft.BackgroundFreeBoost = CoreAttribute.Dexterity;
            draft.KeyAttribute = CoreAttribute.Strength;
            draft.FreeBoosts.AddRange(new[] { CoreAttribute.Strength, CoreAttribute.Dexterity, CoreAttribute.Constitution, CoreAttribute.Wisdom });
            draft.ClassOneOfSkill = "skill.athletics";
            draft.FreeSkills.AddRange(new[] { "skill.medicine", "skill.survival", "skill.acrobatics" });
            for (var i = 0; i < draft.FeatSlots.Count; i++)
            {
                draft.SetFeat(i, draft.FeatOptions(i).First(f => !draft.Feats.Contains(f.Id) && f.Choice == null).Id);
            }

            draft.Name = "Test Hero";
            return draft;
        }

        [Test]
        public void HumanFighter_IsValid_AndBuildsLikeAnyBuild()
        {
            var draft = HumanFighter();
            foreach (var step in draft.Steps)
            {
                CollectionAssert.IsEmpty(draft.Problems(step), step.ToString());
            }

            var attributes = draft.Attributes();
            Assert.AreEqual(4, attributes[CoreAttribute.Strength]);
            Assert.AreEqual(2, attributes[CoreAttribute.Dexterity]);
            Assert.AreEqual(2, attributes[CoreAttribute.Constitution]);
            Assert.AreEqual(1, attributes[CoreAttribute.Wisdom]);

            var built = CharacterFactory.Create(draft.ToBuild("build.player"), Registry);
            Assert.AreEqual(8 + (10 + 2), built.Character.MaxHitPoints, "human 8 + fighter 10 + Con 2");
            Assert.AreEqual(ProficiencyRank.Trained, built.Character.Proficiencies["skill.medicine"]);
            Assert.AreEqual(ProficiencyRank.Trained, built.Character.Proficiencies["skill.intimidation"], "guard background");
            Assert.IsTrue(built.HasFeat("feat.quick-coercion"), "the background's skill feat is automatic");
            Assert.AreEqual(4, built.Feats.Count(f => draft.Feats.Contains(f) || f == "feat.quick-coercion"));
        }

        [Test]
        public void Preview_WorksBeforeBoostsAreDone()
        {
            var draft = new CharacterDraft(Registry);
            Assert.IsNull(draft.Preview());
            draft.SetAncestry("ancestry.dwarf");
            draft.HeritageId = "heritage.rock-dwarf";
            draft.SetBackground("background.miner");
            draft.SetClass("class.fighter");
            var preview = draft.Preview();
            Assert.IsNotNull(preview);
            Assert.AreEqual(1, preview.Character.Attributes[CoreAttribute.Constitution], "dwarf's fixed Con boost counts already");
            Assert.AreEqual(-1, preview.Character.Attributes[CoreAttribute.Charisma], "and its Cha flaw");
        }

        [Test]
        public void Boosts_MustBeDifferentAttributes_AndComplete()
        {
            var draft = HumanFighter();
            draft.AncestryFreeBoosts[1] = CoreAttribute.Strength;
            Assert.That(draft.Problems(CreationStep.Boosts), Has.Some.Contains("different attributes"));

            draft = HumanFighter();
            draft.FreeBoosts.RemoveAt(3);
            Assert.That(draft.Problems(CreationStep.Boosts), Has.Some.Contains("four free boosts"));

            draft = HumanFighter();
            draft.BackgroundFreeBoost = CoreAttribute.Strength;
            Assert.That(draft.Problems(CreationStep.Boosts), Has.Some.Contains("different attributes"));

            draft = HumanFighter();
            draft.KeyAttribute = CoreAttribute.Wisdom;
            Assert.That(draft.Problems(CreationStep.Boosts), Has.Some.Contains("key attribute"));
        }

        [Test]
        public void TwoFreeBoostsOption_DropsTheAncestrysBoostsAndFlaw()
        {
            var draft = new CharacterDraft(Registry);
            draft.SetAncestry("ancestry.dwarf");
            Assert.AreEqual(1, draft.AncestryFreeBoostCount);
            Assert.AreEqual(2, draft.AncestryFixedBoosts.Count());
            draft.AncestryTwoFree = true;
            Assert.AreEqual(2, draft.AncestryFreeBoostCount);
            CollectionAssert.IsEmpty(draft.AncestryFixedBoosts);
            draft.AncestryFreeBoosts.AddRange(new[] { CoreAttribute.Charisma, CoreAttribute.Dexterity });
            Assert.AreEqual(1, draft.Attributes()[CoreAttribute.Charisma], "no flaw with the two-free option");
        }

        [Test]
        public void StartingModifier_IsCappedAtPlusFour()
        {
            Assert.AreEqual(4, CharacterDraft.MaxStartingModifier);
            var draft = HumanFighter();
            Assert.AreEqual(4, draft.Attributes()[CoreAttribute.Strength]);
            CollectionAssert.IsEmpty(draft.Problems(CreationStep.Boosts), "+4 from four sources is allowed");
        }

        [Test]
        public void SkillCount_IsClassExtrasPlusIntelligence()
        {
            var draft = HumanFighter();
            Assert.AreEqual(3, draft.FreeSkillCount, "fighter 3 + Int 0");
            draft.FreeBoosts[3] = CoreAttribute.Intelligence;
            Assert.AreEqual(4, draft.FreeSkillCount, "Int +1 adds one");
            Assert.That(draft.Problems(CreationStep.Skills), Has.Some.Contains("Choose 4 skill"));
        }

        [Test]
        public void DoubledTraining_GivesAnotherPick()
        {
            var draft = new CharacterDraft(Registry);
            draft.SetAncestry("ancestry.human");
            draft.SetBackground("background.acolyte");
            draft.SetClass("class.cleric");
            var before = draft.FreeSkillCount;
            Assert.IsTrue(Registry.Get<ClassData>("class.cleric").SkillTraining.Trained.Contains("skill.religion"));
            Assert.IsTrue(Registry.Get<BackgroundData>("background.acolyte").TrainedSkills.Contains("skill.religion"));
            Assert.AreEqual(Registry.Get<ClassData>("class.cleric").SkillTraining.AdditionalSkills + 1, before, "Religion from both: one extra pick");
        }

        [Test]
        public void FreeSkills_CantRepeatTraining()
        {
            var draft = HumanFighter();
            draft.FreeSkills[0] = "skill.intimidation";
            Assert.That(draft.Problems(CreationStep.Skills), Has.Some.Contains("aren't already trained"));
        }

        [Test]
        public void FeatPrerequisites_AreChecked()
        {
            var draft = HumanFighter();
            var generalSlot = draft.FeatSlots.ToList().FindIndex(s => s.Type == FeatRules.GeneralSlot);
            Assert.GreaterOrEqual(generalSlot, 0, "versatile human gives a general feat slot");

            draft.SetFeat(generalSlot, "feat.battle-medicine");
            CollectionAssert.IsEmpty(draft.Problems(CreationStep.Feats), "trained in Medicine");
            Assert.IsTrue(draft.FeatOptions(generalSlot).Any(f => f.Id == "feat.battle-medicine"));

            draft.FreeSkills[0] = "skill.stealth";
            Assert.That(draft.Problems(CreationStep.Feats), Has.Some.Contains("Battle Medicine needs"));
            Assert.IsFalse(draft.FeatOptions(generalSlot).Any(f => f.Id == "feat.battle-medicine"));
        }

        [Test]
        public void FeatSlots_TakeOnlyTheirOwnFeats()
        {
            var draft = HumanFighter();
            var slots = draft.FeatSlots;
            for (var i = 0; i < slots.Count; i++)
            {
                foreach (var feat in draft.FeatOptions(i))
                {
                    Assert.LessOrEqual(feat.Level, 1, feat.Id);
                    if (slots[i].Type == FeatRules.AncestrySlot)
                    {
                        Assert.Contains("trait.human", feat.Traits, feat.Id);
                    }

                    if (slots[i].Type == FeatRules.ClassSlot)
                    {
                        Assert.Contains("trait.fighter", feat.Traits, feat.Id);
                    }
                }
            }
        }

        [Test]
        public void HalfElf_CanTakeElfAncestryFeats()
        {
            var draft = HumanFighter();
            draft.HeritageId = "heritage.half-elf";
            var ancestrySlot = draft.FeatSlots.ToList().FindIndex(s => s.Type == FeatRules.AncestrySlot);
            var options = draft.FeatOptions(ancestrySlot).ToList();
            Assert.IsTrue(options.Any(f => f.Traits.Contains("trait.elf")));
            Assert.IsTrue(options.Any(f => f.Traits.Contains("trait.human")));
        }

        [Test]
        public void Options_HideLegacyAndCompanionOnlyContent()
        {
            var draft = new CharacterDraft(Registry);
            draft.SetAncestry("ancestry.halfling");
            Assert.IsFalse(draft.HeritageOptions.Any(h => h.Id == "heritage.observant-halfling"));
            Assert.IsFalse(draft.ClassOptions.Any(c => c.Id == "class.wizard"), "wizard is a companion class");
            CollectionAssert.AreEquivalent(new[] { "class.alchemist", "class.barbarian", "class.bard", "class.champion", "class.cleric", "class.druid", "class.fighter", "class.investigator", "class.monk", "class.oracle", "class.ranger", "class.rogue", "class.sorcerer", "class.swashbuckler", "class.witch", "class.kineticist", "class.animist", "class.exemplar", "class.guardian", "class.thaumaturge", "class.commander", "class.magus", "class.psychic", "class.inventor" }, draft.ClassOptions.Select(c => c.Id));
        }

        [Test]
        public void SkilledHuman_TrainsTheChosenSkill_ExpertAtFive()
        {
            var draft = HumanFighter();
            draft.HeritageId = "heritage.skilled-human";
            Assert.That(draft.Problems(CreationStep.Heritage), Has.Some.Contains("choose the skill"));
            draft.HeritageSkill = "skill.crafting";
            CollectionAssert.IsEmpty(draft.Problems(CreationStep.Heritage));

            var build = draft.ToBuild("build.player");
            Assert.AreEqual(ProficiencyRank.Trained, CharacterFactory.Create(build, Registry).Character.Proficiencies["skill.crafting"]);
            build.Level = 5;
            Assert.AreEqual(ProficiencyRank.Expert, CharacterFactory.Create(build, Registry).Character.Proficiencies["skill.crafting"]);
        }

        [Test]
        public void Cleric_NeedsASaint_AndGetsItsSkill()
        {
            var draft = new CharacterDraft(Registry);
            draft.SetAncestry("ancestry.human");
            draft.HeritageId = "heritage.skilled-human";
            draft.SetBackground("background.guard");
            draft.SetClass("class.cleric");
            foreach (var choice in draft.SubclassChoices)
            {
                draft.Subclasses[choice.Key] = draft.SubclassOptions(choice.Key).First().Id;
            }

            Assert.That(draft.Problems(CreationStep.Class), Has.Some.Contains("saint"));
            draft.SaintId = "saint.aldric";
            CollectionAssert.IsEmpty(draft.Problems(CreationStep.Class));
            Assert.Contains("skill.athletics", draft.TrainedSkills.ToList(), "St. Aldric's divine skill");
        }

        [Test]
        public void WizardDraft_FillsASpellbook_AndRoundTripsVance()
        {
            var registry = TestContent.Loaded.Registry;
            var vance = registry.Get<BuildData>("build.vance");
            var draft = CharacterDraft.FromBuild(vance.Clone(), registry);

            Assert.IsTrue(draft.ChoosesSpells);
            Assert.AreEqual(10, draft.SpellsToChoose(true));
            Assert.AreEqual(5, draft.SpellsToChoose(false));
            Assert.AreEqual(2, draft.CurriculumToChoose);
            Assert.AreEqual(2, draft.CurriculumSpells.Count);
            Assert.IsFalse(draft.Problems(CreationStep.Spells).Any(), string.Join("; ", draft.Problems(CreationStep.Spells)));
            CollectionAssert.AreEquivalent(vance.Spells, draft.ToBuild("build.test").Spells);

            draft.CurriculumSpells.RemoveAt(0);
            StringAssert.Contains("curriculum", string.Join("; ", draft.Problems(CreationStep.Spells)));
        }
    }
}
