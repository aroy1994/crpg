using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>P-3: the character creation fixes that live in the draft's rules.</summary>
    public class CreationPlaytestFixTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static readonly string[] Ancestries = { "ancestry.human", "ancestry.dwarf", "ancestry.elf", "ancestry.halfling" };

        private static readonly string[] Classes = { "class.fighter", "class.rogue", "class.cleric", "class.sorcerer" };

        private static CharacterDraft Draft(string ancestry, string cls)
        {
            var draft = new CharacterDraft(Registry);
            draft.SetAncestry(ancestry);
            draft.HeritageId = draft.HeritageOptions.First().Id;
            draft.SetBackground("background.guard");
            draft.SetClass(cls);
            foreach (var choice in draft.SubclassChoices.ToList())
            {
                draft.Subclasses[choice.Key] = draft.SubclassOptions(choice.Key).First().Id;
            }

            if (draft.IsCleric)
            {
                draft.SaintId = draft.SaintOptions.First().Id;
            }

            return draft;
        }

        [Test]
        public void FeatsTheGameCantRunYet_AreHiddenInCreation()
        {
            foreach (var ancestry in Ancestries)
            {
                foreach (var cls in Classes)
                {
                    var draft = Draft(ancestry, cls);
                    for (var slot = 0; slot < draft.FeatSlots.Count; slot++)
                    {
                        var options = draft.FeatOptions(slot).ToList();
                        Assert.IsFalse(options.Any(f => f.NeedsEngineSupport), $"{ancestry} {cls} slot {slot}: {string.Join(", ", options.Where(f => f.NeedsEngineSupport).Select(f => f.Name))}");
                        Assert.IsNotEmpty(options, $"{ancestry} {cls}: slot {slot} ({draft.FeatSlots[slot].Type}) still has something to pick");
                    }
                }
            }
        }

        [Test]
        public void TheLevel1AncestryFeat_IsHeadedWithTheAncestry_NotTheClass()
        {
            var draft = Draft("ancestry.human", "class.cleric");
            var ancestrySlot = draft.FeatSlots.First(s => s.Type == "ancestry");
            Assert.AreEqual("Human", ancestrySlot.Source);
        }

        [Test]
        public void EveryPlayableAncestry_HasSettingNames()
        {
            foreach (var id in Ancestries)
            {
                var names = Registry.Get<AncestryData>(id).SampleNames;
                Assert.GreaterOrEqual(names.Count, 6, id);
                Assert.AreEqual(names.Count, names.Distinct().Count(), id + ": no repeats");
            }
        }
    }
}
