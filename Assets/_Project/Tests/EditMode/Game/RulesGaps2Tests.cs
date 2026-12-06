using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Movement;
using Crpg.Game.Spells;
using Crpg.Rules.Conditions;
using Crpg.Rules.Dice;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>A-3: Delay, difficult and greater difficult terrain, fleeing and paralyzed, and the counteracting spells that end them.</summary>
    public class RulesGaps2Tests
    {
        private const string Fighter = "build.quickstart-fighter";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static Combatant PartyAtLevel(string buildId, int level, float x, float z)
        {
            var build = Registry.Get<BuildData>(buildId).Clone();
            build.Level = level;
            var combatant = CombatantFactory.FromBuild(CharacterFactory.Create(build, Registry), Registry, 0);
            combatant.Position = new GroundPoint(x, z);
            return combatant;
        }

        private static StrikeAction AnyStrike(Combatant c) => new StrikeAction(c.Weapons.First());

        // ---------- Delay ----------

        [Test]
        public void Delay_StepsOutAndReturnsAfterTheChosenTurn_MovingItsPlaceThere()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var first = Enemy(0, 60, 1);
            var second = Enemy(5, 60, 2);
            var encounter = StartWithFirstActing(dice, null, fighter, first, second);
            var afterFighter = encounter.Order[1];
            var last = encounter.Order[2];

            Assert.IsTrue(encounter.Delay(out var why), why);
            Assert.IsTrue(fighter.IsDelaying);
            Assert.AreSame(afterFighter, encounter.Active);
            CollectionAssert.Contains(encounter.Delaying.ToList(), fighter);

            Assert.IsNull(encounter.ReturnAfterThisTurn(fighter));
            encounter.EndTurn();

            Assert.AreSame(fighter, encounter.Active, "back after the turn that ended");
            Assert.IsFalse(fighter.IsDelaying);
            Assert.AreEqual(3, fighter.Creature.Turn.ActionsRemaining, "the delayed turn's actions");
            CollectionAssert.AreEqual(new[] { afterFighter, fighter, last }, encounter.Order.ToArray(), "its place moves for good");
            Assert.IsNotNull(encounter.WhyCantDelay(fighter), "no second Delay in the same turn");

            encounter.EndTurn();
            Assert.AreSame(last, encounter.Active);
        }

        [Test]
        public void Delay_OnlyBeforeActing_AndNeverWhileFleeing()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 60, 1);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            fighter.Creature.Conditions.Add(ConditionCatalog.Fleeing);
            StringAssert.Contains("fleeing", encounter.WhyCantDelay(fighter));
            fighter.Creature.Conditions.Remove(ConditionCatalog.Fleeing);

            Assert.IsNotNull(encounter.Perform(CombatActions.Stride, ActionTarget.At(new GroundPoint(0, 5))));
            StringAssert.Contains("first thing", encounter.WhyCantDelay(fighter));
            Assert.IsFalse(encounter.Delay(out _));
        }

        [Test]
        public void Delay_AWholeRoundGoesBy_TheDelayedTurnIsLost()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 60, 1);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);

            encounter.Delay(out _);
            encounter.EndTurn(); // the foe's turn ends; the fighter didn't ask to come back

            Assert.AreSame(fighter, encounter.Active, "its own place comes round: a normal new turn");
            Assert.AreEqual(2, encounter.Round);
            Assert.IsFalse(fighter.IsDelaying);
            Assert.IsTrue(encounter.Log.Entries.Any(e => e.Summary.Contains("delayed turn is lost")));
        }

        [Test]
        public void Delay_PersistentDamageHappensAtOnce_AndNotAgainAtTheEndOfTheReturnedTurn()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 60, 1);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            fighter.Creature.Conditions.AddPersistentDamage(DiceExpression.Parse("1d6"), "fire");
            var hp = fighter.Creature.HitPoints;

            dice.Enqueue(4, 2); // 4 fire, then the flat check fails (2 vs DC 15): it keeps burning
            encounter.Delay(out _);
            Assert.AreEqual(hp - 4, fighter.Creature.HitPoints);

            encounter.ReturnAfterThisTurn(fighter);
            encounter.EndTurn();
            Assume.That(encounter.Active, Is.SameAs(fighter));
            encounter.EndTurn();
            Assert.AreEqual(hp - 4, fighter.Creature.HitPoints, "no second burn this round");
        }

        [Test]
        public void Delaying_CreaturesUseNoReactions()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5, 1);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            encounter.Delay(out _);
            var reactions = fighter.Creature.Turn.ReactionsRemaining;

            // The foe walks away from the fighter (Reactive Strike would trigger if it weren't delaying).
            encounter.Perform(CombatActions.Stride, ActionTarget.At(new GroundPoint(0, 25)));

            Assert.AreEqual(reactions, fighter.Creature.Turn.ReactionsRemaining);
        }

        // ---------- difficult terrain ----------

        [TestCase(TerrainDifficulty.Difficult, 10f, 2)]
        [TestCase(TerrainDifficulty.Greater, 20f, 2)]
        public void TerrainArea_AddsToTheStridesCost(TerrainDifficulty difficulty, float extra, int actions)
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 80, 1);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            encounter.TerrainAreas.Add(TerrainArea.Rectangle("rubble", difficulty, new GroundPoint(0, 10), 20, 10));

            Assert.AreEqual(extra, DifficultTerrain.ExtraFeet(encounter, fighter, fighter.Position, new GroundPoint(0, 20)), 0.6f);
            Assert.AreEqual(actions, CombatActions.Stride.Cost(encounter, fighter, ActionTarget.At(new GroundPoint(0, 20))), "20 ft plus the terrain is more than one 20/25 ft Stride");
            Assert.AreEqual(0f, DifficultTerrain.ExtraFeet(encounter, fighter, new GroundPoint(20, 0), new GroundPoint(20, 20)), 0.01f, "going round it");
        }

        [Test]
        public void NoStepping_IntoDifficultTerrain()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 80, 1);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            encounter.TerrainAreas.Add(TerrainArea.Circle("mud", TerrainDifficulty.Difficult, new GroundPoint(0, 8), 4));

            StringAssert.Contains("difficult terrain", CombatActions.Step.WhyNot(encounter, fighter, ActionTarget.At(new GroundPoint(0, 5))));
            Assert.IsNull(CombatActions.Step.WhyNot(encounter, fighter, ActionTarget.At(new GroundPoint(-5, 0))));
        }

        [Test]
        public void FliersAndGhosts_PassOverGroundTerrain_ButNotAWeb()
        {
            var dice = new ScriptedDiceRoller();
            var flier = Party(Fighter, 0, 0);
            flier.Creature.FlySpeed = 30;
            var foe = Enemy(0, 80, 1);
            var encounter = StartWithFirstActing(dice, null, flier, foe);
            encounter.TerrainAreas.Add(TerrainArea.Rectangle("rubble", TerrainDifficulty.Greater, new GroundPoint(0, 10), 20, 10));
            Assert.AreEqual(0f, DifficultTerrain.ExtraFeet(encounter, flier, flier.Position, new GroundPoint(0, 20)));

            encounter.TerrainAreas.Add(TerrainArea.Rectangle("web", TerrainDifficulty.Difficult, new GroundPoint(0, 10), 20, 10, hindersFliers: true));
            Assert.AreEqual(10f, DifficultTerrain.ExtraFeet(encounter, flier, flier.Position, new GroundPoint(0, 20)), 0.6f);

            var ghost = CombatantFactory.FromCreature(Registry.Get<CreatureData>("creature.vigil-warden"), "ghost", 2, CombatSide.Enemies, Registry);
            ghost.Position = new GroundPoint(0, 0);
            Assume.That(ghost.IsIncorporeal);
            Assert.AreEqual(TerrainDifficulty.Difficult, DifficultTerrain.At(encounter, ghost, new GroundPoint(0, 8)), "the web, not the rubble");
            encounter.TerrainAreas.RemoveAt(1);
            Assert.AreEqual(TerrainDifficulty.None, DifficultTerrain.At(encounter, ghost, new GroundPoint(0, 8)));
        }

        [Test]
        public void IgnoringDifficultTerrain_StillPaysForGreater_UnlessItSaysSo()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 80, 1);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            encounter.TerrainAreas.Add(TerrainArea.Rectangle("thorns", TerrainDifficulty.Greater, new GroundPoint(0, 10), 20, 10, tags: new[] { "plants" }));

            fighter.TerrainIgnores.Add(new TerrainIgnoreData());
            Assert.AreEqual(TerrainDifficulty.Difficult, DifficultTerrain.At(encounter, fighter, new GroundPoint(0, 10)));

            fighter.TerrainIgnores.Add(new TerrainIgnoreData { Greater = true });
            Assert.AreEqual(TerrainDifficulty.None, DifficultTerrain.At(encounter, fighter, new GroundPoint(0, 10)));
        }

        [Test]
        public void TaggedIgnores_OnlyCoverTheirKindOfTerrain()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 80, 1);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            encounter.TerrainAreas.Add(TerrainArea.Circle("undergrowth", TerrainDifficulty.Difficult, new GroundPoint(0, 10), 4, new[] { "plants" }));
            encounter.TerrainAreas.Add(TerrainArea.Circle("mud", TerrainDifficulty.Difficult, new GroundPoint(20, 10), 4, new[] { "mud" }));
            fighter.TerrainIgnores.AddRange(DifficultTerrain.IgnoresFrom(Registry, new[] { "heritage.wildwood-halfling" }));

            Assert.AreEqual(TerrainDifficulty.None, DifficultTerrain.At(encounter, fighter, new GroundPoint(0, 10)));
            Assert.AreEqual(TerrainDifficulty.Difficult, DifficultTerrain.At(encounter, fighter, new GroundPoint(20, 10)));
        }

        [Test]
        public void LightStep_OnlyWhenStridingOrStepping()
        {
            var ignore = DifficultTerrain.IgnoresFrom(Registry, new[] { "feat.light-step" }).Single();
            Assert.IsTrue(ignore.StrideAndStepOnly);

            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 80, 1);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            encounter.TerrainAreas.Add(TerrainArea.Circle("rubble", TerrainDifficulty.Difficult, new GroundPoint(0, 5), 3));
            fighter.TerrainIgnores.Add(ignore);

            Assert.IsNull(CombatActions.Step.WhyNot(encounter, fighter, ActionTarget.At(new GroundPoint(0, 5))));
            Assert.AreEqual(TerrainDifficulty.Difficult, DifficultTerrain.At(encounter, fighter, new GroundPoint(0, 5), striding: false));
        }

        [Test]
        public void TurnedRectangle_FollowsItsYaw()
        {
            var area = TerrainArea.Rectangle("ditch", TerrainDifficulty.Difficult, new GroundPoint(0, 0), 40, 4, yawDegrees: 90);
            Assert.IsTrue(area.Contains(new GroundPoint(0, 15)), "turned a quarter: the long side runs along z");
            Assert.IsFalse(area.Contains(new GroundPoint(15, 0)));
        }

        [Test]
        public void GreaseOrWebZones_CountAsTerrainToo()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var foe = Enemy(0, 80, 1);
            var encounter = StartWithFirstActing(dice, null, vance, foe);
            var web = Registry.Get<SpellData>("spell.web");
            Assert.IsTrue(web.Effect.Zone.HindersFliers);
            Assert.Contains("plants", Registry.Get<SpellData>("spell.entangling-flora").Effect.Zone.TerrainTags);
            var option = new SpellCastOption(SpellSourceKind.Cantrip, Registry.Get<SpellData>("spell.mud-pit"), 1) { Dc = 17 };
            SpellResolver.Cast(encounter, vance, option, option.Spell.CastActions.First(), ActionTarget.At(new GroundPoint(0, 20)));

            Assert.Greater(DifficultTerrain.ExtraFeet(encounter, vance, new GroundPoint(0, 0), new GroundPoint(0, 40)), 5f);
        }

        // ---------- fleeing and paralyzed ----------

        [TestCase(1)]
        [TestCase(20)]
        public void Fleeing_AllowsOnlyGettingAway(int level)
        {
            var dice = new ScriptedDiceRoller();
            var fighter = PartyAtLevel(Fighter, level, 0, 0);
            var foe = Enemy(0, 5, 1);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            fighter.Creature.Conditions.Add(ConditionCatalog.Fleeing);

            StringAssert.Contains("fleeing", Encounter.ConditionBlock(AnyStrike(fighter), fighter));
            StringAssert.Contains("fleeing", Encounter.ConditionBlock(CombatActions.Demoralize, fighter));
            Assert.IsNull(Encounter.ConditionBlock(CombatActions.Stride, fighter));
            Assert.IsNull(Encounter.ConditionBlock(CombatActions.Step, fighter));
            Assert.IsNull(Encounter.ConditionBlock(CombatActions.Escape, fighter));
            Assert.IsNull(encounter.Perform(AnyStrike(fighter), ActionTarget.For(foe), out var why));
            StringAssert.Contains("fleeing", why);
        }

        [TestCase(1)]
        [TestCase(20)]
        public void Paralyzed_IsOffGuard_AndCanOnlyThink(int level)
        {
            var dice = new ScriptedDiceRoller();
            var fighter = PartyAtLevel(Fighter, level, 0, 0);
            var foe = Enemy(0, 5, 1);
            StartWithFirstActing(dice, null, fighter, foe);
            fighter.Creature.Conditions.Add(ConditionCatalog.Paralyzed);

            Assert.IsTrue(fighter.Creature.Conditions.IsAffectedBy(ConditionCatalog.OffGuard));
            Assert.AreEqual(0, fighter.Creature.MaxMovementFeet);
            Assert.IsNull(Encounter.ConditionBlock(CombatActions.RecallKnowledge, fighter));
            StringAssert.Contains("paralyzed", Encounter.ConditionBlock(AnyStrike(fighter), fighter));
            StringAssert.Contains("paralyzed", Encounter.ConditionBlock(CombatActions.Stride, fighter));
            StringAssert.Contains("paralyzed", Encounter.ConditionBlock(CombatActions.Seek, fighter));
        }

        [Test]
        public void ParalyzedOrFleeingEnemies_DontFight()
        {
            var dice = new ScriptedDiceRoller();
            var foe = Enemy(0, 5, 1);
            var fighter = Party(Fighter, 0, 0);
            var encounter = StartWithFirstActing(dice, null, foe, fighter);
            var brain = new Crpg.Game.Combat.Ai.SimpleEnemyBrain();

            foe.Creature.Conditions.Add(ConditionCatalog.Paralyzed);
            Assert.IsTrue(brain.Decide(encounter, foe).EndsTurn);

            foe.Creature.Conditions.Remove(ConditionCatalog.Paralyzed);
            foe.Creature.Conditions.Add(ConditionCatalog.Fleeing);
            var decision = brain.Decide(encounter, foe);
            Assert.AreSame(CombatActions.Stride, decision.Action);
            Assert.IsFalse(foe.IsFleeing, "a fear spell doesn't make it leave the fight for good");
        }

        // ---------- Clear Mind, Sure Footing ----------

        private static void Cast(Encounter encounter, Combatant caster, string spellId, int rank, Combatant target)
        {
            var option = new SpellCastOption(SpellSourceKind.Cantrip, Registry.Get<SpellData>(spellId), rank) { Dc = 17 };
            SpellResolver.Affect(encounter, caster, option, new[] { target }, "test");
        }

        [TestCase(1, 2)]
        [TestCase(20, 10)]
        public void ClearMind_EndsFleeing(int level, int rank)
        {
            var dice = new ScriptedDiceRoller();
            var vance = PartyAtLevel("build.vance", level, 0, 0);
            var fighter = Party(Fighter, 5, 0);
            var foe = Enemy(0, 30, 1);
            var encounter = StartWithFirstActing(dice, null, vance, fighter, foe);
            fighter.Creature.Conditions.Add(ConditionCatalog.Fleeing);

            dice.Enqueue(20);
            Cast(encounter, vance, "spell.clear-mind", rank, fighter);

            Assert.IsFalse(fighter.Creature.Conditions.Has(ConditionCatalog.Fleeing));
        }

        [TestCase(1, 2)]
        [TestCase(20, 10)]
        public void SureFooting_EndsParalyzed(int level, int rank)
        {
            var dice = new ScriptedDiceRoller();
            var vance = PartyAtLevel("build.vance", level, 0, 0);
            var fighter = Party(Fighter, 5, 0);
            var foe = Enemy(0, 30, 1);
            var encounter = StartWithFirstActing(dice, null, vance, fighter, foe);
            fighter.Creature.Conditions.Add(ConditionCatalog.Paralyzed);

            dice.Enqueue(20);
            Cast(encounter, vance, "spell.sure-footing", rank, fighter);

            Assert.IsFalse(fighter.Creature.Conditions.Has(ConditionCatalog.Paralyzed));
        }

        [Test]
        public void ClearMind_Heightened_AddsSlowedButNotAtSecondRank()
        {
            var dice = new ScriptedDiceRoller();
            var vance = PartyAtLevel("build.vance", 20, 0, 0);
            var fighter = Party(Fighter, 5, 0);
            var foe = Enemy(0, 30, 1);
            var encounter = StartWithFirstActing(dice, null, vance, fighter, foe);

            fighter.Creature.Conditions.SetValue(ConditionCatalog.Slowed, 1);
            Cast(encounter, vance, "spell.clear-mind", 2, fighter);
            Assert.AreEqual(1, fighter.Creature.Conditions.ValueOf(ConditionCatalog.Slowed), "not on the 2nd-rank list");

            dice.Enqueue(20);
            Cast(encounter, vance, "spell.clear-mind", 4, fighter);
            Assert.AreEqual(0, fighter.Creature.Conditions.ValueOf(ConditionCatalog.Slowed));
        }

        [Test]
        public void ANearMiss_SuppressesTheConditionUntilTheCastersNextTurn_WithItsDurationPaused()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var fighter = Party(Fighter, 5, 0);
            var foe = Enemy(0, 30, 1);
            var encounter = StartWithFirstActing(dice, null, vance, fighter, foe);

            // A 3rd-rank fear effect (DC 30) holds frightened 2 for 2 of the foe's turns.
            var fear = new CombatEffect("Fear", CombatEffectKind.Condition, foe, 2) { ConditionId = ConditionCatalog.Frightened, SpellRank = 3, Dc = 30 }.ForRounds(foe, 2);
            encounter.AddEffect(fighter, fear);
            Assume.That(fighter.Creature.Conditions.ValueOf(ConditionCatalog.Frightened), Is.EqualTo(2));

            dice.Enqueue(15); // a failure (not by 10): it ends only effects below rank 2, but rank 3 - 2 would have worked
            Cast(encounter, vance, "spell.clear-mind", 2, fighter);

            Assert.AreEqual(0, fighter.Creature.Conditions.ValueOf(ConditionCatalog.Frightened), "suppressed");
            Assert.IsTrue(fighter.Effects.Any(e => e.Kind == CombatEffectKind.Suppression));
            CombatEffects.Tick(encounter.Combatants, foe, atStart: false); // the foe's turn ends: the paused duration doesn't count
            CombatEffects.Tick(encounter.Combatants, vance, atStart: true);

            Assert.AreEqual(2, fighter.Creature.Conditions.ValueOf(ConditionCatalog.Frightened), "back at the caster's next turn");
            Assert.AreEqual(2, fear.TurnsLeft);
            Assert.IsFalse(fighter.Effects.Any(e => e.Kind == CombatEffectKind.Suppression));
        }
        // ---------- spells the new rules unlock ----------

        [Test]
        public void Fear_CriticalFailure_AlsoMakesItFlee()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var foe = Enemy(0, 20, 1);
            var encounter = StartWithFirstActing(dice, null, vance, foe);

            dice.Enqueue(1); // the Will save: a natural 1
            Cast(encounter, vance, "spell.fear", 1, foe);

            Assert.AreEqual(3, foe.Creature.Conditions.ValueOf(ConditionCatalog.Frightened));
            Assert.IsTrue(foe.Creature.Conditions.Has(ConditionCatalog.Fleeing));
        }

        [Test]
        public void AgileFeet_IgnoresDifficultTerrain_WhileItLasts()
        {
            var dice = new ScriptedDiceRoller();
            var cleric = Party("build.quickstart-cleric", 0, 0);
            var foe = Enemy(0, 80, 1);
            var encounter = StartWithFirstActing(dice, null, cleric, foe);
            encounter.TerrainAreas.Add(TerrainArea.Circle("rubble", TerrainDifficulty.Difficult, new GroundPoint(0, 10), 4));
            Assume.That(DifficultTerrain.At(encounter, cleric, new GroundPoint(0, 10)), Is.EqualTo(TerrainDifficulty.Difficult));

            Cast(encounter, cleric, "spell.agile-feet", 1, cleric);

            Assert.AreEqual(TerrainDifficulty.None, DifficultTerrain.At(encounter, cleric, new GroundPoint(0, 10)));
        }

        [TestCase(1)]
        [TestCase(20)]
        public void UnimpededStride_EndsMagicalHolds_ThenAFreeStrideIgnoringTerrain(int level)
        {
            var dice = new ScriptedDiceRoller();
            var cleric = PartyAtLevel("build.quickstart-cleric", level, 0, 0);
            var foe = Enemy(0, 80, 1);
            var encounter = StartWithFirstActing(dice, null, cleric, foe);
            var web = new CombatEffect("Web", CombatEffectKind.Condition, foe) { ConditionId = ConditionCatalog.Immobilized, SpellId = "spell.web", SpellRank = 1 }.ForRounds(foe, 1);
            encounter.AddEffect(cleric, web);
            encounter.TerrainAreas.Add(TerrainArea.Rectangle("rubble", TerrainDifficulty.Difficult, new GroundPoint(0, 10), 20, 10));
            cleric.Creature.StatusSpeedPenalty = 10;

            Cast(encounter, cleric, "spell.unimpeded-stride", 1, cleric);

            Assert.IsFalse(cleric.Creature.Conditions.IsImmobilized, "the web lets go");
            Assert.IsNotNull(cleric.PendingStride);
            Assert.AreEqual(cleric.Creature.BaseSpeed, cleric.PendingStride.MaxFeet, "Speed penalties don't count");
            CollectionAssert.Contains(CombatActions.For(cleric).ToList(), CombatActions.GrantedStride);
            Assert.AreEqual(0f, DifficultTerrain.ExtraFeet(encounter, cleric, cleric.Position, new GroundPoint(0, 20)), 0.01f);

            var to = new GroundPoint(0, 20);
            Assert.IsNotNull(encounter.Perform(CombatActions.GrantedStride, ActionTarget.At(to), out var why), why);
            Assert.AreEqual(to, cleric.Position);
            Assert.IsNull(cleric.PendingStride);
            Assert.AreEqual(10f, DifficultTerrain.ExtraFeet(encounter, cleric, new GroundPoint(0, 0), new GroundPoint(0, 20)), 0.6f, "only during that Stride");
        }
    }
}
