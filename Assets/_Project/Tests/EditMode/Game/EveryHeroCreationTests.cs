using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>HH-2: every ancestry, heritage and background the player can pick makes a valid level-1 hero.</summary>
    public class EveryHeroCreationTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        /// <summary>The human fighter from <see cref="CharacterCreationTests"/>, moved to another ancestry and heritage.</summary>
        private static CharacterDraft FighterOf(string ancestryId, string heritageId)
        {
            var draft = CharacterCreationTests.HumanFighter();
            draft.SetAncestry(ancestryId);
            draft.HeritageId = heritageId;
            if (draft.Heritage.TrainsChosenSkill)
            {
                draft.HeritageSkill = "skill.arcana";
            }

            // Player Core's alternative: two free ancestry boosts and no flaw, so one boost plan fits every ancestry.
            draft.AncestryTwoFree = true;
            draft.AncestryFreeBoosts.Clear(); // SetAncestry keeps them when the ancestry is unchanged (human)
            draft.AncestryFreeBoosts.AddRange(new[] { CoreAttribute.Strength, CoreAttribute.Constitution });
            for (var i = 0; i < draft.FeatSlots.Count; i++)
            {
                var options = draft.FeatOptions(i).Where(f => !draft.Feats.Contains(f.Id)).ToList();
                var option = options.FirstOrDefault(f => f.Choice == null) ?? options.FirstOrDefault(f => f.Choice.Kind == FeatChoiceKind.Skill);
                if (option != null)
                {
                    draft.SetFeat(i, option.Id);
                    if (option.Choice != null)
                    {
                        // A skill pick (Lizardfolk Lore: Nature or Occultism).
                        draft.FeatPicks.For(i).AddRange(draft.ChoiceOptions(i, false, out var required).Take(required));
                    }
                }
            }

            return draft;
        }

        [Test]
        public void EveryAncestryAndHeritage_MakesAValidLevel1Hero()
        {
            var failures = new List<string>();
            var draft = new CharacterDraft(Registry);
            var count = 0;
            foreach (var ancestry in draft.AncestryOptions.ToList())
            {
                draft.SetAncestry(ancestry.Id);
                var heritages = draft.HeritageOptions.ToList();
                if (heritages.Count(h => h.AncestryId == ancestry.Id) == 0)
                {
                    failures.Add($"{ancestry.Id}: no heritages of its own");
                }

                foreach (var heritage in heritages)
                {
                    count++;
                    var hero = FighterOf(ancestry.Id, heritage.Id);
                    foreach (var step in new[] { CreationStep.Ancestry, CreationStep.Heritage, CreationStep.Boosts, CreationStep.Feats })
                    {
                        if (!hero.Steps.Contains(step))
                        {
                            continue;
                        }

                        foreach (var problem in hero.Problems(step))
                        {
                            failures.Add($"{ancestry.Id} / {heritage.Id}, {step}: {problem}");
                        }
                    }

                    try
                    {
                        var built = CharacterFactory.Create(hero.ToBuild("build.player"), Registry);
                        var expected = (heritage.HitPoints ?? ancestry.HitPoints) + 10 + built.Character.Attributes[CoreAttribute.Constitution];
                        if (built.Character.MaxHitPoints != expected)
                        {
                            failures.Add($"{heritage.Id}: {built.Character.MaxHitPoints} HP, expected {expected}");
                        }
                    }
                    catch (System.Exception e)
                    {
                        failures.Add($"{ancestry.Id} / {heritage.Id}: {e.GetType().Name} {e.Message}");
                    }
                }
            }

            Assert.Greater(count, 100, "every-hero: 15+ ancestries with their heritages");
            CollectionAssert.IsEmpty(failures, string.Join("\n", failures));
        }

        [Test]
        public void EveryBackground_MakesAValidLevel1Hero()
        {
            var failures = new List<string>();
            var backgrounds = new CharacterDraft(Registry).BackgroundOptions.ToList();
            Assert.GreaterOrEqual(backgrounds.Count, 30, "HH-2 adds 30 Remaster backgrounds");
            foreach (var background in backgrounds)
            {
                var hero = CharacterCreationTests.HumanFighter();
                hero.SetBackground(background.Id);
                hero.BackgroundBoost = background.AttributeBoostOptions.First();
                hero.BackgroundFreeBoost = new[] { CoreAttribute.Intelligence, CoreAttribute.Charisma }.First(a => a != hero.BackgroundBoost);
                hero.BackgroundOneOfSkill = background.TrainedOneOf.FirstOrDefault();
                foreach (var problem in hero.Problems(CreationStep.Boosts))
                {
                    failures.Add($"{background.Id}: {problem}");
                }

                try
                {
                    var built = CharacterFactory.Create(hero.ToBuild("build.player"), Registry);
                    foreach (var skill in background.TrainedSkills)
                    {
                        if (built.Character.Proficiencies[skill] < ProficiencyRank.Trained)
                        {
                            failures.Add($"{background.Id}: {skill} isn't trained");
                        }
                    }
                }
                catch (System.Exception e)
                {
                    failures.Add($"{background.Id}: {e.GetType().Name} {e.Message}");
                }
            }

            CollectionAssert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}
