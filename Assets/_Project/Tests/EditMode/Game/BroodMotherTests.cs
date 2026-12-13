using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Game.Combat;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>W-3: creature.breach-brood-horror shows as the brood-mother, with its renamed abilities, and no encounter in this release uses it.</summary>
    public class BroodMotherTests
    {
        private const string Id = "creature.breach-brood-horror";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static CreatureData Creature => Registry.Get<CreatureData>(Id);

        [Test]
        public void ItShowsAsTheBroodMother_WithAShortHudName()
        {
            Assert.AreEqual("the brood-mother", Creature.Name);
            Assert.AreEqual("brood-mother", TurnOrderNames.ShortBase(Creature.Name));
        }

        [Test]
        public void ALogLineStartingWithItsName_StartsWithACapital()
        {
            var log = new CombatLog();
            log.Add($"{Creature.Name} spits at Kira.", "the spit clings.");
            Assert.AreEqual("The brood-mother spits at Kira.", log.Entries[0].Summary);
            Assert.AreEqual("The spit clings.", log.Entries[0].Details[0]);
            Assert.AreEqual("Kira hits the brood-mother.", new CombatLogEntry("Kira hits the brood-mother.", null).Summary);
        }

        [Test]
        public void ItsAbilities_HaveTheirNewNames_AndTheOldOnesAreGone()
        {
            var names = Creature.Strikes.Select(s => s.Name).Concat(Creature.Abilities.Select(a => a.Name)).ToList();
            CollectionAssert.IsSubsetOf(new[] { "foreleg", "spit", "Rank Musk", "Clinging Brood", "Brood Fever" }, names);
            var text = string.Join(" ", names.Concat(new[] { Creature.Description }).Concat(Creature.Abilities.Select(a => a.Description))).ToLowerInvariant();
            foreach (var old in new[] { "tentacle", "larva", "larval", "stench", "brood horror" })
            {
                StringAssert.DoesNotContain(old, text, old);
            }
        }

        [Test]
        public void ItsText_KeepsToTheTeenRule()
        {
            var fever = Registry.Get<AfflictionData>("affliction.brood-fever");
            var text = string.Join(" ", new[] { Creature.Description, fever.Description }.Concat(Creature.Abilities.Select(a => a.Description))).ToLowerInvariant();
            Assert.IsFalse(Regex.IsMatch(text, @"\b(gore|gory|guts|entrails|innards|blood|bloody|flesh|devour|eat(s|en)?|corpse)\b"), text);
            StringAssert.Contains("forelegs", fever.Description);
        }

        [Test]
        public void NoEncounterInThisRelease_UsesIt()
        {
            var using_ = Registry.OfType<EncounterData>().Where(e => e.Creatures.Any(c => c.CreatureId == Id)).Select(e => e.Id).ToList();
            Assert.IsEmpty(using_, "the Breach's final fight uses creature.touched-horror");
            Assert.IsTrue(Registry.OfType<EncounterData>().Any(e => e.Creatures.Any(c => c.CreatureId == "creature.touched-horror")));
        }
    }
}
