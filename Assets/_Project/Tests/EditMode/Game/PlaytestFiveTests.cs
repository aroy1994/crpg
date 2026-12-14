using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Rules.Encounters;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>Z-1: the plain-C# side of the fifth playtest's "fix before anyone else plays" list.</summary>
    public class PlaytestFiveTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static PartyState NewParty()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.quickstart-fighter").Clone());
            return party;
        }

        [Test]
        public void ABeatenEncounter_IsNotAvailableAgain()
        {
            var encounter = Registry.OfType<EncounterData>().First(e => IsOpen(e));
            var party = NewParty();
            Assert.IsTrue(EncounterPlanner.IsAvailable(encounter, party.Flags, party.BeatenEncounters));
            party.BeatenEncounters.Add(encounter.Id);
            Assert.IsFalse(EncounterPlanner.IsAvailable(encounter, party.Flags, party.BeatenEncounters), "a won fight stays won");
        }

        [Test]
        public void BeatenEncounters_AreSavedAndLoaded()
        {
            var encounter = Registry.OfType<EncounterData>().First();
            var party = NewParty();
            party.BeatenEncounters.Add(encounter.Id);
            var file = SaveWriter.Write(party, new LootPile(), new SaveHeader { Name = "t" }, new SceneState(), "test");
            var loaded = SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(file)), Registry);
            CollectionAssert.AreEquivalent(new[] { encounter.Id }, loaded.Party.BeatenEncounters);
        }

        [Test]
        public void StoryDifficulty_MakesEveryEnemyOneStepWeaker()
        {
            // R5-7: checked on every encounter in the data (the mine's cutthroats among them), for a lone level 1 hero.
            foreach (var encounter in Registry.OfType<EncounterData>())
            {
                var normal = EncounterPlanner.Plan(encounter, Registry, 1, 1, Difficulty.Normal);
                var story = EncounterPlanner.Plan(encounter, Registry, 1, 1, Difficulty.Story);
                Assert.AreEqual(normal.Creatures.Count, story.Creatures.Count, encounter.Id);
                for (var i = 0; i < normal.Creatures.Count; i++)
                {
                    var creature = story.Creatures[i];
                    if (!creature.IsEnemy)
                    {
                        continue;
                    }

                    Assert.AreEqual(CreatureAdjustment.Step(normal.Creatures[i].Final, -1), creature.Final, $"{encounter.Id}: {creature.CreatureId}");
                    var plain = Registry.Get<CreatureData>(creature.CreatureId);
                    if (creature.Final == Adjustment.Weak)
                    {
                        Assert.Less(CreatureAdjuster.Adjusted(plain, creature.Final).ArmorClass, plain.ArmorClass, $"{encounter.Id}: a weak {creature.CreatureId} is easier to hit");
                    }
                }
            }
        }

        [Test]
        public void EveryQuestObjective_SaysWhereToGo()
        {
            foreach (var quest in Registry.OfType<QuestData>().Where(q => q.Pack == "base" && !q.Id.StartsWith("quest.test-")))
            {
                foreach (var objective in quest.Stages.SelectMany(s => s.Objectives))
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(objective.Where), $"{quest.Id} / {objective.Id} has no \"where\" line");
                }
            }
        }

        private static bool IsOpen(EncounterData encounter) => encounter.RequiresFlags.Count == 0 && encounter.RequiresNotFlags.Count == 0;

        /// <summary>
        /// One unclosed brace in the stylesheet leaves every rule after it (in practice the whole interface) unstyled,
        /// and nothing else fails. It happened once while merging two branches' rules.
        /// </summary>
        [Test]
        public void TheStylesheet_HasBalancedBraces_AndNoNestedRules()
        {
            var path = System.IO.Path.Combine(UnityEngine.Application.dataPath, "_Project", "UI", "Styles", "crpg.uss");
            var depth = 0;
            var line = 1;
            foreach (var c in System.IO.File.ReadAllText(path))
            {
                if (c == '\n')
                {
                    line++;
                }
                else if (c == '{')
                {
                    depth++;
                    Assert.LessOrEqual(depth, 1, $"crpg.uss line {line}: a rule opens inside another (a missing closing brace above?)");
                }
                else if (c == '}')
                {
                    depth--;
                    Assert.GreaterOrEqual(depth, 0, $"crpg.uss line {line}: a closing brace with nothing open");
                }
            }

            Assert.AreEqual(0, depth, "crpg.uss ends with a rule still open");
        }
    }
}
