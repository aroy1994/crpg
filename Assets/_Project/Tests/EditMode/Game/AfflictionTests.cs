using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Exploration;
using Crpg.Game.Movement;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Rules.Afflictions;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>Afflictions (Player Core): stages, saves, onset, maximum duration, virulent, repeat doses, and where they come from.</summary>
    public class AfflictionTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static AfflictionDefinition Get(string id) => AfflictionCatalog.Find(id) ?? throw new AssertionException("missing " + id);

        /// <summary>A creature whose Fortitude modifier is exactly this, so a die face gives a known total.</summary>
        private static StatBlockCreature Victim(int level, int fortitude = 0, int hp = 200)
        {
            return new StatBlockCreature("victim", level, 15, hp).With(StandardStatistics.Fortitude, fortitude);
        }

        [Test]
        public void Content_AllAfflictionsLoad_AndNumbersMatchTheRemaster()
        {
            Assert.GreaterOrEqual(AfflictionCatalog.All.Count(), 11);
            var venom = Get("affliction.giant-centipede-venom");
            Assert.AreEqual(17, venom.Dc);
            Assert.AreEqual(3, venom.HighestStage);
            Assert.AreEqual(36, venom.MaximumDuration.Value.MaxSeconds, "6 rounds");
            Assert.AreEqual(19, Get("affliction.lock-needle-poison").Dc);
            Assert.AreEqual(5, Get("affliction.putrid-plague").HighestStage);
            Assert.IsTrue(Get("affliction.putrid-plague").Stage(5).Dead);
            Assert.AreEqual("affliction.giant-centipede-venom", ((ConsumableData)Registry.Get<ItemData>("item.giant-centipede-venom")).Affliction);
        }

        [TestCase(1)]
        [TestCase(20)]
        public void InitialSave_SuccessResists_FailureStage1_CriticalFailureStage2(int level)
        {
            var venom = Get("affliction.black-adder-venom"); // DC 18
            var resists = Victim(level);
            resists.Afflictions.Expose(venom, new ScriptedDiceRoller(18));
            Assert.AreEqual(0, resists.Afflictions.Active.Count);

            var fails = Victim(level);
            fails.Afflictions.Expose(venom, new ScriptedDiceRoller(10, 3)); // save 10; stage 1 deals 1d4 (3)
            Assert.AreEqual(1, fails.Afflictions.Find(venom.Id).Stage);
            Assert.AreEqual(197, fails.HitPoints);

            var fumbles = Victim(level);
            fumbles.Afflictions.Expose(venom, new ScriptedDiceRoller(5, 4)); // 5 is 13 under: critical failure; stage 2 deals 1d6 (4)
            Assert.AreEqual(2, fumbles.Afflictions.Find(venom.Id).Stage);
        }

        [Test]
        public void Stages_SaveAtTheEndOfEachInterval_UpAndDown_AndConditionsLastAsLongAsTheStage()
        {
            var venom = Get("affliction.giant-centipede-venom"); // DC 17; stage 2 fatigued, stage 3 clumsy 1 + fatigued
            var victim = Victim(1);
            var dice = new ScriptedDiceRoller(10, 1);
            victim.Afflictions.Expose(venom, dice);
            Assert.IsFalse(victim.Conditions.Has(ConditionCatalog.Fatigued));

            dice.Enqueue(10, 1); // fails: stage 2
            victim.Afflictions.Advance(GameTime.SecondsPerRound, dice);
            Assert.IsTrue(victim.Conditions.Has(ConditionCatalog.Fatigued));

            dice.Enqueue(10, 1); // fails again: stage 3
            victim.Afflictions.Advance(GameTime.SecondsPerRound, dice);
            Assert.AreEqual(1, victim.Conditions.ValueOf(ConditionCatalog.Clumsy));

            dice.Enqueue(18, 1); // 18 - 1 (fatigued's status penalty to saves) = 17: succeeds, back to stage 2, clumsy goes
            victim.Afflictions.Advance(GameTime.SecondsPerRound, dice);
            Assert.AreEqual(2, victim.Afflictions.Find(venom.Id).Stage);
            Assert.IsFalse(victim.Conditions.Has(ConditionCatalog.Clumsy));
            Assert.IsTrue(victim.Conditions.Has(ConditionCatalog.Fatigued));

            dice.Enqueue(20); // natural 20: critical success from stage 2, cured
            victim.Afflictions.Advance(GameTime.SecondsPerRound, dice);
            Assert.AreEqual(0, victim.Afflictions.Active.Count);
            Assert.IsFalse(victim.Conditions.Has(ConditionCatalog.Fatigued));
        }

        [Test]
        public void HighestStage_RepeatsOnAFailure()
        {
            var venom = Get("affliction.black-adder-venom");
            var victim = Victim(1);
            var dice = new ScriptedDiceRoller(5, 4); // critical failure: stage 2
            victim.Afflictions.Expose(venom, dice);
            dice.Enqueue(5, 8); // critical failure: would be stage 4, stays at 3 (1d8: 8)
            victim.Afflictions.Advance(GameTime.SecondsPerRound, dice);
            Assert.AreEqual(3, victim.Afflictions.Find(venom.Id).Stage);
            var hp = victim.HitPoints;
            dice.Enqueue(10, 6); // fails at the top: stage 3 again, its damage again
            victim.Afflictions.Advance(GameTime.SecondsPerRound, dice);
            Assert.AreEqual(hp - 6, victim.HitPoints);
        }

        [Test]
        public void MaximumDuration_EndsIt()
        {
            var venom = Get("affliction.black-adder-venom"); // 3 rounds
            var victim = Victim(1);
            var dice = new ScriptedDiceRoller(10, 1);
            victim.Afflictions.Expose(venom, dice);
            dice.Enqueue(10, 1, 10, 1); // two failed saves...
            victim.Afflictions.Advance(GameTime.SecondsPerRound * 3, dice); // ...then the third round runs out
            Assert.AreEqual(0, victim.Afflictions.Active.Count);
        }

        [Test]
        public void Onset_DelaysTheFirstStage_AndTheMaximumDurationCountsFromItsEnd()
        {
            var plague = new AfflictionDefinition("affliction.test-onset", "Slow Toxin", AfflictionKind.Poison, 1, StandardStatistics.Fortitude, 18,
                new[] { new AfflictionStage(GameTime.Parse("1 minute"), DiceExpression.Parse("1d4")) },
                onset: GameTime.Parse("10 minutes"), maximumDuration: GameTime.Parse("5 minutes"));
            var victim = Victim(1);
            var dice = new ScriptedDiceRoller(10);
            victim.Afflictions.Expose(plague, dice);
            Assert.IsTrue(victim.Afflictions.Find(plague.Id).InOnset);
            Assert.AreEqual(200, victim.HitPoints);

            dice.Enqueue(2); // onset ends: stage 1 damage
            victim.Afflictions.Advance(600, dice);
            Assert.AreEqual(198, victim.HitPoints);
            Assert.AreEqual(1, victim.Afflictions.Find(plague.Id).Stage);

            dice.Enqueue(Enumerable.Repeat(new[] { 10, 1 }, 5).SelectMany(x => x).ToArray());
            victim.Afflictions.Advance(300, dice);
            Assert.AreEqual(0, victim.Afflictions.Active.Count, "5 minutes after the onset it's over");
        }

        [Test]
        public void Virulent_NeedsTwoSuccessesInARow_AndACriticalDropsOnlyOne()
        {
            var virulent = new AfflictionDefinition("affliction.test-virulent", "Wasting Rot", AfflictionKind.Disease, 1, StandardStatistics.Fortitude, 15,
                Enumerable.Range(1, 3).Select(_ => new AfflictionStage(GameTime.Parse("1 day"))), virulent: true);
            var victim = Victim(1);
            var dice = new ScriptedDiceRoller(4); // critical failure: stage 2
            victim.Afflictions.Expose(virulent, dice);
            dice.Enqueue(15); // one success: no change
            victim.Afflictions.Advance(86400, dice);
            Assert.AreEqual(2, victim.Afflictions.Find(virulent.Id).Stage);
            dice.Enqueue(15); // second in a row: down 1
            victim.Afflictions.Advance(86400, dice);
            Assert.AreEqual(1, victim.Afflictions.Find(virulent.Id).Stage);
            dice.Enqueue(5); // critical failure: up 2
            victim.Afflictions.Advance(86400, dice);
            Assert.AreEqual(3, victim.Afflictions.Find(virulent.Id).Stage);
            dice.Enqueue(20); // critical success: only 1
            victim.Afflictions.Advance(86400, dice);
            Assert.AreEqual(2, victim.Afflictions.Find(virulent.Id).Stage);
        }

        [Test]
        public void SecondDose_RaisesAPoison_ButNotADisease()
        {
            var venom = Get("affliction.black-adder-venom");
            var victim = Victim(1);
            var dice = new ScriptedDiceRoller(10, 1, 10, 3);
            victim.Afflictions.Expose(venom, dice);
            victim.Afflictions.Expose(venom, dice);
            Assert.AreEqual(2, victim.Afflictions.Find(venom.Id).Stage);

            var plague = Get("affliction.putrid-plague");
            dice.Enqueue(5, 1); // stage 1 is "1d4 hours" long
            victim.Afflictions.Expose(plague, dice);
            var stage = victim.Afflictions.Find(plague.Id).Stage;
            StringAssert.Contains("already", victim.Afflictions.Expose(plague, dice));
            Assert.AreEqual(stage, victim.Afflictions.Find(plague.Id).Stage);
        }

        [Test]
        public void DeadStage_Kills()
        {
            var plague = Get("affliction.putrid-plague");
            var victim = Victim(1);
            var dice = new ScriptedDiceRoller(10, 1);
            victim.Afflictions.Expose(plague, dice);
            for (var stage = 2; stage <= 5; stage++)
            {
                dice.Enqueue(5); // critical failure each time: +2
                victim.Afflictions.Advance(victim.Afflictions.Find(plague.Id).StageLengthSeconds, dice);
                if (victim.IsDead)
                {
                    break;
                }
            }

            Assert.IsTrue(victim.IsDead);
        }

        [Test]
        public void VenomousStrike_ExposesWhoItHits()
        {
            var spider = CombatantFactory.FromCreature(Registry.Get<CreatureData>("creature.hunting-spider"), "spider", 0);
            Assert.AreSame(Get("affliction.hunting-spider-venom"), spider.MeleeWeapon.Affliction);
            var hero = Hero("build.quickstart-fighter", 0, 5);
            spider.Position = new GroundPoint(0, 0);
            var dice = new ScriptedDiceRoller();
            var encounter = StartWithFirstActing(dice, null, spider, hero);
            dice.Enqueue(20, 6, 1, 3); // critical hit, fangs damage, the Fortitude save critically fails, stage 2 damage
            encounter.Perform(CombatActions.StrikesFor(spider)[0], ActionTarget.For(hero));
            Assert.IsNotNull(hero.Creature.Afflictions.Find("affliction.hunting-spider-venom"));
            Assert.IsTrue(hero.Creature.Conditions.Has(ConditionCatalog.OffGuard));
        }

        [Test]
        public void InjuryPoison_CoatsAWeapon_AMissKeepsIt_AHitSpendsIt()
        {
            var hero = Hero("build.quickstart-fighter", 0, 0);
            var enemy = Enemy(0, 5, 1);
            var item = (ConsumableData)Registry.Get<ItemData>("item.black-adder-venom");
            hero.Pack.Add(item);
            var dice = new ScriptedDiceRoller();
            var encounter = StartWithFirstActing(dice, null, hero, enemy);
            var apply = CombatActions.For(hero).OfType<ApplyPoisonAction>().Single();
            encounter.Perform(apply, ActionTarget.None);
            Assert.AreEqual(1, hero.Creature.Turn.ActionsRemaining, "2 actions");
            var weapon = ApplyPoisonAction.WeaponFor(hero);
            Assert.IsNotNull(weapon.Coating);
            Assert.AreEqual(0, hero.Pack.Count(item.Id));

            dice.Enqueue(2); // a plain miss: the poison stays
            encounter.Perform(new StrikeAction(weapon), ActionTarget.For(enemy));
            Assert.IsNotNull(weapon.Coating);

            encounter.EndTurn();
            encounter.EndTurn();
            dice.Enqueue(19, 4, 4, 1); // hit (longsword 1d8 → 4, maybe extra dice), then the save fails
            var outcome = encounter.Perform(new StrikeAction(weapon), ActionTarget.For(enemy));
            Assert.IsTrue(outcome.Strike.Degree.IsSuccess());
            Assert.IsNull(weapon.Coating);
        }

        [Test]
        public void Spell_SaveIsTheInitialSave_AndLaterSavesUseTheSpellDc()
        {
            var venom = Get("affliction.spider-venom");
            Assert.AreEqual(0, venom.Dc, "set by the caster");
            var victim = Victim(1);
            var dice = new ScriptedDiceRoller(1, 2);
            victim.Afflictions.Afflict(venom, DegreeOfSuccess.Failure, dice, dc: 21);
            Assert.AreEqual(21, victim.Afflictions.Find(venom.Id).Dc);
            Assert.AreEqual(1, victim.Conditions.ValueOf(ConditionCatalog.Enfeebled));
            Assert.AreEqual("affliction.spider-venom", Registry.Get<SpellData>("spell.spider-sting").Effect.Affliction);
        }

        [Test]
        public void PoisonedLock_NeedleExposesTheVictim()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.quickstart-rogue").Clone());
            var rogue = party.Members[0].Character;
            var trap = HiddenThing.ForTrap("test-lock", Registry.Get<TrapData>("trap.poisoned-lock"));
            var lines = HiddenThings.Spring(trap, "Rogue", rogue, new ScriptedDiceRoller(19, 2, 3, 3));
            Assert.IsNotNull(rogue.Afflictions.Find("affliction.lock-needle-poison"), string.Join("\n", lines));
        }

        [Test]
        public void PartyAfflictions_FollowTheClock_SurviveASave_AndSettleAfterAFight()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.quickstart-fighter").Clone());
            var member = party.Members[0];
            var dice = new ScriptedDiceRoller(1, 1);
            member.Character.Afflictions.Expose(Get("affliction.giant-centipede-venom"), dice);
            Assert.IsTrue(PartyAfflictions.AnyShortOnes(party));

            var save = SaveWriter.Write(party, null, new SaveHeader(), new SceneState(), "test");
            var loaded = SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(save)), Registry).Party;
            var restored = loaded.Members[0].Character.Afflictions.Find("affliction.giant-centipede-venom");
            Assert.AreEqual(2, restored.Stage);
            Assert.AreEqual(17, restored.Dc);

            using (new PartyAfflictions(party, new ScriptedDiceRoller(Enumerable.Repeat(new[] { 20, 1 }, 10).SelectMany(x => x).ToArray()), null))
            {
                var waited = PartyAfflictions.SettleShortOnes(party);
                Assert.Greater(waited, 0);
                Assert.AreEqual(0, member.Character.Afflictions.Active.Count);
            }
        }

        private static Combatant Hero(string build, float x, float z)
        {
            var combatant = CombatantFactory.FromBuild(CharacterFactory.Create(Registry.Get<BuildData>(build).Clone(), Registry), Registry, 0);
            combatant.Position = new GroundPoint(x, z);
            combatant.Shield = null;
            return combatant;
        }
    }
}
