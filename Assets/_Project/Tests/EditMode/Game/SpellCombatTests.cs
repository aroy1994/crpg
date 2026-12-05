using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Reactions;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Movement;
using Crpg.Game.Spells;
using Crpg.Rules.Conditions;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// Casting in combat (Player Core): spell attacks with the multiple attack penalty, saves with basic damage, area
    /// membership, manipulate drawing reactions, durations and Sustain. Vance: spell attack +7, spell DC 17.
    /// The cutthroat: AC 16, Reflex +10, Will +4, 19 HP.
    /// </summary>
    public class SpellCombatTests
    {
        private static CastSpellAction Cast(Combatant caster, string spellId, int actions = 0)
        {
            var option = caster.Caster.CastOptions().First(o => o.Spell.Id == spellId && o.Usable);
            return new CastSpellAction(option, actions > 0 ? actions : option.Spell.CastActions.First());
        }

        [Test]
        public void SpellAttack_HitsAgainstAc_AndTakesTheMultipleAttackPenalty()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var foe = Enemy(0, 20);
            var encounter = StartWithFirstActing(dice, null, vance, foe);
            Assert.AreEqual(7, vance.Creature.GetStatistic(StandardStatistics.SpellAttack).Modifier);

            dice.Enqueue(9, 3, 4); // 9 + 7 = 16 vs AC 16: a hit for 7
            Assert.IsNotNull(encounter.Perform(Cast(vance, "spell.telekinetic-projectile"), ActionTarget.For(foe)));
            Assert.AreEqual(12, foe.Creature.HitPoints);
            Assert.AreEqual(1, vance.Creature.Turn.AttacksThisTurn, "a spell attack counts toward the penalty");

            vance.Creature.Turn.StartTurn();
            vance.Creature.Turn.RecordAttack();
            dice.Enqueue(14); // 14 + 7 − 5 = 16: still a hit
            dice.Enqueue(1, 1);
            encounter.Perform(Cast(vance, "spell.telekinetic-projectile"), ActionTarget.For(foe));
            StringAssert.Contains("multiple attack penalty", encounter.Log.Entries.Last().ToString());
            Assert.AreEqual(10, foe.Creature.HitPoints);
        }

        [Test]
        public void Cone_HitsOnlyCreaturesInside_WithBasicReflexSaves()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var near = Enemy(0, 10, 1);
            var side = Enemy(3, 12, 2);
            var behind = Party("build.hero", 0, -5, 1);
            var encounter = StartWithFirstActing(dice, null, vance, near, side, behind);
            var breathe = Cast(vance, "spell.breathe-fire");
            CollectionAssert.AreEquivalent(new[] { near, side }, breathe.Preview(encounter, vance, ActionTarget.At(new GroundPoint(0, 15))));

            dice.Enqueue(2, 4, 5, 10); // near: 12 vs 17 failure (9 fire, full); side: 20 success (half: 4)
            encounter.Perform(breathe, ActionTarget.At(new GroundPoint(0, 15)));

            Assert.AreEqual(10, near.Creature.HitPoints);
            Assert.AreEqual(15, side.Creature.HitPoints);
            Assert.AreEqual(behind.Creature.MaxHitPoints, behind.Creature.HitPoints);
            var log = encounter.Log.Entries.Last().ToString();
            StringAssert.Contains("Reflex save", log);
            StringAssert.Contains("(halved)", log);
            Assert.IsTrue(encounter.Log.DrainFloating().Any(f => f.Text.StartsWith("Saved: 4 fire")));
        }

        [Test]
        public void FailedWillSave_Frightens_ByDegree()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var foe = Enemy(0, 20);
            var encounter = StartWithFirstActing(dice, null, vance, foe);

            dice.Enqueue(5); // 5 + 4 = 9 vs 17: failure (not 10 below)
            encounter.Perform(Cast(vance, "spell.fear"), ActionTarget.For(foe));

            Assert.AreEqual(2, foe.Creature.Conditions.ValueOf(ConditionCatalog.Frightened));
            Assert.IsTrue(vance.Caster.Prepared.Slots.Any(s => s.SpellId == "spell.fear" && s.Expended), "the slot is spent");
        }

        [Test]
        public void Manipulate_DrawsReactiveStrike_AndADisruptedSpellIsLost()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var guard = Enemy(0, 5);
            guard.Features.Add(ReactiveStrikeReaction.FeatureId);
            var encounter = StartWithFirstActing(dice, null, vance, guard);

            dice.Enqueue(20, 1); // critical Reactive Strike: disrupted
            encounter.Perform(Cast(vance, "spell.fear"), ActionTarget.For(guard));

            Assert.AreEqual(0, guard.Creature.Conditions.ValueOf(ConditionCatalog.Frightened));
            Assert.IsTrue(vance.Caster.Prepared.Slots.Any(s => s.SpellId == "spell.fear" && s.Expended), "a disrupted spell still spends its slot");
            StringAssert.Contains("disrupted", encounter.Log.Entries.Last().Summary);
        }

        [Test]
        public void Heal_TwoActions_ReachesThirtyFeet_AndAddsEight()
        {
            var dice = new ScriptedDiceRoller();
            var cleric = Party("build.quickstart-cleric", 0, 0);
            var hero = Party("build.hero", 0, 25, 1);
            var foe = Enemy(50, 50);
            var encounter = StartWithFirstActing(dice, null, cleric, hero, foe);
            hero.Creature.TakeDamage(15);

            Assert.IsNotNull(Cast(cleric, SpellIds.Heal, 1).WhyNot(encounter, cleric, ActionTarget.For(hero)), "1 action is touch");
            dice.Enqueue(5);
            encounter.Perform(Cast(cleric, SpellIds.Heal, 2), ActionTarget.For(hero));

            Assert.AreEqual(hero.Creature.MaxHitPoints - 2, hero.Creature.HitPoints, "1d8 (5) + 8 = 13 healed");
        }

        [Test]
        public void Bless_LastsAMinute_ForAlliesInTheEmanation()
        {
            var dice = new ScriptedDiceRoller();
            var cleric = Party("build.quickstart-cleric", 0, 0);
            var hero = Party("build.hero", 0, 10, 1);
            var far = Party("build.tobs", 0, 40, 2);
            var foe = Enemy(5, 5);
            var encounter = StartWithFirstActing(dice, null, cleric, hero, far, foe);
            var before = hero.Creature.GetStatistic(StandardStatistics.Perception).Modifier;

            cleric.Caster.Prepared.Prepare(0, "spell.bless", 1);
            encounter.Perform(Cast(cleric, "spell.bless"), ActionTarget.None);

            Assert.AreEqual(1, hero.Effects.Count(e => e.Kind == CombatEffectKind.Modifier));
            Assert.AreEqual(0, far.Effects.Count, "outside 15 feet");
            Assert.AreEqual(0, foe.Effects.Count, "allies only");
            Assert.AreEqual(10, hero.Effects.Single().TurnsLeft);
            Assert.AreEqual(before, hero.Creature.GetStatistic(StandardStatistics.Perception).Modifier, "attack rolls only");

            for (var round = 0; round < 10; round++)
            {
                CombatEffects.Tick(encounter.Combatants, hero, atStart: false);
            }

            Assert.AreEqual(0, hero.Effects.Count, "gone after 10 of the hero's turns");
            Assert.IsFalse(hero.Creature.ConstantModifiers.Any(m => m.Source == "Bless"), "and the bonus with it");
        }

        [Test]
        public void SustainedSpell_EndsUnlessSustained()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var foe = Enemy(0, 40);
            var encounter = StartWithFirstActing(dice, null, vance, foe);
            var spell = new SpellData
            {
                Id = "spell.test-ward",
                Name = "Test Ward",
                Rank = 1,
                CastActions = new List<int> { 1 },
                Sustained = true,
                Effect = new SpellEffectData { Target = SpellEffectData.Self, Bonuses = { new SpellBonusData { Targets = { "ac" }, Value = 1 } } },
            };
            var ac = vance.Creature.ArmorClass().Dc;

            encounter.Perform(new CastSpellAction(new SpellCastOption(SpellSourceKind.Cantrip, spell, 1), 1), ActionTarget.None);
            Assert.AreEqual(ac + 1, vance.Creature.ArmorClass().Dc);
            encounter.EndTurn(); // Vance's turn
            encounter.EndTurn(); // the cutthroat's
            Assert.AreEqual(ac + 1, vance.Creature.ArmorClass().Dc, "lasts until the end of Vance's next turn");

            var sustain = CombatActions.For(vance).OfType<SustainSpellAction>().Single();
            encounter.Perform(sustain, ActionTarget.None);
            encounter.EndTurn();
            encounter.EndTurn();
            Assert.AreEqual(ac + 1, vance.Creature.ArmorClass().Dc, "sustained");

            encounter.EndTurn(); // not sustained this time
            Assert.AreEqual(ac, vance.Creature.ArmorClass().Dc);
            Assert.IsFalse(CombatActions.For(vance).OfType<SustainSpellAction>().Any());
        }

        [Test]
        public void Areas_IncludeTheRightCreatures()
        {
            var origin = new GroundPoint(0, 0);
            var burst = new SpellArea(AreaShape.Burst, 10, origin, new GroundPoint(0, 30));
            Assert.IsTrue(burst.Contains(new GroundPoint(0, 40)));
            Assert.IsTrue(burst.Contains(new GroundPoint(7, 37)));
            Assert.IsFalse(burst.Contains(new GroundPoint(0, 41)));

            var cone = new SpellArea(AreaShape.Cone, 15, origin, new GroundPoint(0, 1));
            Assert.IsTrue(cone.Contains(new GroundPoint(10, 10)), "45° edge");
            Assert.IsFalse(cone.Contains(new GroundPoint(12, 5)), "outside the quarter circle");
            Assert.IsFalse(cone.Contains(new GroundPoint(0, 16)), "too far");
            Assert.IsFalse(cone.Contains(origin), "not the caster");

            var line = new SpellArea(AreaShape.Line, 60, origin, new GroundPoint(30, 0));
            Assert.IsTrue(line.Contains(new GroundPoint(55, 2.5f)));
            Assert.IsFalse(line.Contains(new GroundPoint(30, 4)), "5-foot-wide line");
            Assert.IsFalse(line.Contains(new GroundPoint(-5, 0)), "behind the caster");

            var emanation = new SpellArea(AreaShape.Emanation, 30, origin, origin);
            Assert.IsTrue(emanation.Contains(origin));
            Assert.IsTrue(emanation.Contains(new GroundPoint(30, 0)));
        }

        [Test]
        public void HeightenedSpells_AddTheirDice()
        {
            var registry = TestContent.Loaded.Registry;
            var breathe = registry.Get<SpellData>("spell.breathe-fire");

            Assert.AreEqual("2d6", SpellNumbers.For(breathe, 1, 2).Damage.Single().Dice.ToString());
            Assert.AreEqual("6d6", SpellNumbers.For(breathe, 3, 2).Damage.Single().Dice.ToString());
            Assert.AreEqual("20d6", SpellNumbers.For(breathe, 10, 2).Damage.Single().Dice.ToString());

            var barrage = registry.Get<SpellData>("spell.force-barrage");
            Assert.AreEqual(1, SpellNumbers.For(barrage, 1, 1).Instances);
            Assert.AreEqual(3, SpellNumbers.For(barrage, 2, 3).Instances, "rank 2 is not yet a +2 step");
            Assert.AreEqual(6, SpellNumbers.For(barrage, 3, 3).Instances, "rank 3: one more per action");

            var heal = registry.Get<SpellData>(SpellIds.Heal);
            var twoAction = SpellNumbers.For(heal, 3, 2);
            Assert.AreEqual("3d8", twoAction.Healing.ToString());
            Assert.AreEqual(24, twoAction.HealingBonus);
            Assert.AreEqual(0, SpellNumbers.For(heal, 3, 1).HealingBonus);
        }

        [Test]
        public void Cantrip_DamageHeightensWithLevel()
        {
            var registry = TestContent.Loaded.Registry;
            var projectile = registry.Get<SpellData>("spell.telekinetic-projectile");

            Assert.AreEqual("2d6", SpellNumbers.For(projectile, SpellRanksAt(1), 2).Damage.Single().Dice.ToString());
            Assert.AreEqual("11d6", SpellNumbers.For(projectile, SpellRanksAt(20), 2).Damage.Single().Dice.ToString());
        }

        [Test]
        public void EverySpellWithAnEffect_CanBeCastWithoutErrors()
        {
            var registry = TestContent.Loaded.Registry;
            var spells = registry.OfType<SpellData>().Where(s => s.Effect != null && s.CastActions.Count > 0).ToList();
            Assert.Greater(spells.Count, 60);
            foreach (var spell in spells)
            {
                foreach (var actions in spell.CastActions)
                {
                    foreach (var rank in new[] { System.Math.Max(1, spell.Rank), 3 })
                    {
                        var dice = new RandomDiceRoller(spell.Id.GetHashCode());
                        var vance = Party("build.vance", 0, 0);
                        var ally = Party("build.hero", 5, 0, 1);
                        var foe = Enemy(0, 10);
                        var encounter = new Encounter(new[] { vance, ally, foe }, new FakeTerrain(), dice);
                        encounter.Start("smoke");
                        var action = new CastSpellAction(new SpellCastOption(SpellSourceKind.Cantrip, spell, rank), actions);
                        var target = action.TargetKind == ActionTargetKind.Ally ? ActionTarget.For(ally)
                            : action.TargetKind == ActionTargetKind.None ? ActionTarget.None
                            : action.TargetKind == ActionTargetKind.Ground ? ActionTarget.At(foe.Position)
                            : ActionTarget.For(foe);
                        Assert.DoesNotThrow(() => action.Execute(encounter, vance, target), $"{spell.Id} with {actions} action(s) at rank {rank}");
                    }
                }
            }
        }

        private static int SpellRanksAt(int level) => Crpg.Rules.Spells.SpellRanks.AutoHeightened(level);
    }
}
