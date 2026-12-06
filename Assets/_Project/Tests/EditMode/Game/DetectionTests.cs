using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Ai;
using Crpg.Game.Exploration;
using Crpg.Game.Movement;
using Crpg.Game.Party;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>Hidden and undetected in a fight (Player Core): Hide, Sneak, Seek, giving yourself away, Avoid Notice, noticing.</summary>
    public class DetectionTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static Combatant Hero(int level, float x, float z, string build = "build.quickstart-rogue")
        {
            var data = Registry.Get<BuildData>(build).Clone();
            data.Level = level;
            var combatant = CombatantFactory.FromBuild(CharacterFactory.Create(data, Registry), Registry, 0);
            combatant.Position = new GroundPoint(x, z);
            return combatant;
        }

        /// <summary>A fight in dim light everywhere: everyone is concealed from everyone, so anyone may try to Hide.</summary>
        private static (Encounter encounter, ScriptedDiceRoller dice) DimFight(params Combatant[] combatants)
        {
            var dice = new ScriptedDiceRoller();
            var encounter = StartWithFirstActing(dice, null, combatants);
            encounter.SightFlatCheckDc = (actor, target) => 0;
            return (encounter, dice);
        }

        private static void Conceal(Encounter encounter) => encounter.SightFlatCheckDc = (actor, target) => 5;

        [TestCase(1)]
        [TestCase(20)]
        public void Hide_NeedsCoverOrConcealment_ThenMakesYouHidden(int level)
        {
            var rogue = Hero(level, 0, 0);
            var enemy = Enemy(0, 20, 1);
            var (encounter, dice) = DimFight(rogue, enemy);
            StringAssert.Contains("No cover or concealment", CombatActions.Hide.WhyNot(encounter, rogue, ActionTarget.None));

            Conceal(encounter);
            dice.Enqueue(19); // beats a level 0 cutthroat's Perception DC at any level
            encounter.Perform(CombatActions.Hide, ActionTarget.None);
            Assert.AreEqual(Awareness.Hidden, encounter.Detection.Of(enemy, rogue));
            Assert.IsTrue(encounter.Detection.IsUnseenBy(rogue, enemy), "the enemy is off-guard to a hidden rogue");
        }

        [Test]
        public void Hidden_TargetNeedsAFlatCheck11_AndTheStrikeGetsOffGuard_ThenRevealsTheAttacker()
        {
            var rogue = Hero(1, 0, 0);
            var enemy = Enemy(0, 5, 1);
            var (encounter, dice) = DimFight(rogue, enemy);
            encounter.Detection.Set(enemy, rogue, Awareness.Hidden);
            var strike = CombatActions.StrikesFor(rogue).First(s => !s.Weapon.IsRanged);
            var preview = strike.Preview(encounter, rogue, enemy);
            Assert.IsTrue(preview.OffGuard);
            Assert.IsTrue(preview.ArmorClass.Breakdown.Applied.Any(m => m.Source == StrikeAction.UnseenSource));

            dice.Enqueue(10, 3, 3); // the Strike lands (AC is 2 lower: off-guard); weapon die and sneak attack die
            encounter.Perform(strike, ActionTarget.For(enemy));
            Assert.AreEqual(Awareness.Observed, encounter.Detection.Of(enemy, rogue), "a Strike gives you away once it's made");

            // Now the enemy hides from the rogue: the rogue needs a DC 11 flat check to target it.
            encounter.Detection.Set(rogue, enemy, Awareness.Hidden);
            Assert.AreEqual(Detection.HiddenFlatCheckDc, encounter.Detection.TargetingDc(rogue, enemy, out var wrong));
            Assert.IsFalse(wrong);
            dice.Enqueue(10); // flat check fails
            var outcome = encounter.Perform(strike, ActionTarget.For(enemy));
            StringAssert.Contains("can't make out", outcome.Summary);
        }

        [Test]
        public void MovingOrActing_GivesYouAway_ButStepDoesNot()
        {
            var rogue = Hero(1, 0, 0);
            var enemy = Enemy(0, 30, 1);
            var (encounter, _) = DimFight(rogue, enemy);
            Conceal(encounter);
            encounter.Detection.Set(enemy, rogue, Awareness.Hidden);
            encounter.Perform(CombatActions.Step, ActionTarget.At(new GroundPoint(5, 0)));
            Assert.AreEqual(Awareness.Hidden, encounter.Detection.Of(enemy, rogue));
            encounter.Perform(CombatActions.Stride, ActionTarget.At(new GroundPoint(15, 0)));
            Assert.AreEqual(Awareness.Observed, encounter.Detection.Of(enemy, rogue));
        }

        [Test]
        public void LosingConcealment_MakesYouObserved()
        {
            var rogue = Hero(1, 0, 0);
            var enemy = Enemy(0, 30, 1);
            var (encounter, _) = DimFight(rogue, enemy);
            encounter.Detection.Set(enemy, rogue, Awareness.Hidden);
            encounter.Perform(CombatActions.Step, ActionTarget.At(new GroundPoint(5, 0)));
            Assert.AreEqual(Awareness.Observed, encounter.Detection.Of(enemy, rogue), "no cover, no concealment");
        }

        [TestCase(1)]
        [TestCase(20)]
        public void Sneak_HalfSpeed_SuccessUndetected_AndGuessingTheOldSpotMisses(int level)
        {
            var rogue = Hero(level, 0, 0);
            var enemy = Enemy(0, 30, 1);
            var (encounter, dice) = DimFight(rogue, enemy);
            Conceal(encounter);
            encounter.Detection.Set(enemy, rogue, Awareness.Hidden);
            var half = SneakAction.MaxFeet(rogue);
            StringAssert.Contains("only goes", CombatActions.Sneak.WhyNot(encounter, rogue, ActionTarget.At(new GroundPoint(half + 5, 0))));

            dice.Enqueue(19);
            encounter.Perform(CombatActions.Sneak, ActionTarget.At(new GroundPoint(10, 0)));
            Assert.AreEqual(Awareness.Undetected, encounter.Detection.Of(enemy, rogue));
            Assert.AreEqual(10f, rogue.Position.X, 0.01f);

            // The enemy last knew the rogue at (0, 0): a guess there finds nothing.
            encounter.Detection.TargetingDc(enemy, rogue, out var wrongSpot);
            Assert.IsTrue(wrongSpot);
            Assert.IsFalse(new SimpleEnemyBrain().Decide(encounter, enemy).Target.Creature == rogue, "the AI won't target someone it can't find");
        }

        [Test]
        public void Seek_FindsHiddenCreaturesWithin30Feet()
        {
            var rogue = Hero(1, 0, 0);
            var enemy = Enemy(0, 20, 1);
            var far = Enemy(0, 60, 2);
            var (encounter, dice) = DimFight(rogue, enemy, far);
            encounter.Detection.Set(rogue, enemy, Awareness.Undetected);
            encounter.Detection.Set(rogue, far, Awareness.Hidden);
            Conceal(encounter);
            dice.Enqueue(15); // beats a cutthroat's Stealth DC but not by 10
            encounter.Perform(CombatActions.Seek, ActionTarget.None);
            Assert.AreEqual(Awareness.Hidden, encounter.Detection.Of(rogue, enemy), "success: undetected becomes hidden");
            Assert.AreEqual(Awareness.Hidden, encounter.Detection.Of(rogue, far), "out of range");
        }

        [Test]
        public void AvoidNotice_StealthInitiativeAgainstPerceptionDc_StartsUndetected()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.quickstart-rogue").Clone());
            var member = party.Members[0];
            member.Activity = ExplorationActivity.AvoidNotice;
            var rogue = CombatantFactory.FromBuild(member.Built, Registry, 0);
            rogue.Position = new GroundPoint(0, 0);
            var enemy = Enemy(0, 30, 1);
            var dice = new ScriptedDiceRoller(19, 1);
            var encounter = new Encounter(new[] { rogue, enemy }, new FakeTerrain(), dice) { SightFlatCheckDc = (a, t) => 5 };
            ExplorationActivities.PrepareInitiative(party, encounter.Combatants);
            encounter.Start("test");
            var lines = ExplorationActivities.ApplyAvoidNotice(party, encounter).ToList();
            Assert.AreEqual(Awareness.Undetected, encounter.Detection.Of(enemy, rogue), string.Join("\n", lines));
        }

        [Test]
        public void Noticing_UsesPerceptionAndStealth_OncePerPair()
        {
            var rogue = Hero(1, 0, 0);
            var enemy = Enemy(0, 30, 1);
            var noticing = new Noticing();
            Assert.IsTrue(noticing.Notices(enemy, rogue, false, false, new ScriptedDiceRoller()), "in plain view");
            Assert.IsFalse(noticing.Notices(enemy, rogue, true, false, new ScriptedDiceRoller(19)), "a good Stealth roll");
            Assert.IsFalse(noticing.Notices(enemy, rogue, true, false, new ScriptedDiceRoller()), "remembered: no new roll");
            Assert.IsTrue(noticing.Notices(enemy, rogue, false, true, new ScriptedDiceRoller(20)), "in darkness, the enemy's Perception check");
            noticing.Clear();
            Assert.IsTrue(noticing.Notices(enemy, rogue, true, false, new ScriptedDiceRoller(1)), "a new approach rolls again");
        }
    }
}
