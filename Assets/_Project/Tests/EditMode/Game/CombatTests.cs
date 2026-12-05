using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Movement;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Dice;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    public class CombatTests
    {
        private static StrikeAction StrikeWith(Combatant c, string weaponId) => new StrikeAction(c.Weapons.Single(w => w.Id == weaponId));

        // ---- Initiative ----

        [Test]
        public void Initiative_HighestFirst_EnemiesWinTies_ThenHigherPerception()
        {
            var hero = Party("build.hero", 0, 0, 0);          // Perception +6
            var wren = Party("build.wren-ashby", 5, 0, 1);    // Perception +7
            var vance = Party("build.vance", 10, 0, 3);       // Perception +4
            var enemy = Enemy(50, 0);                         // Perception +7

            // Rolls in list order: hero 8 (14), wren 9 (16), vance 15 (19), enemy 7 (14).
            var order = Initiative.Roll(new[] { hero, wren, vance, enemy }, new ScriptedDiceRoller(8, 9, 15, 7));

            CollectionAssert.AreEqual(new[] { vance, wren, enemy, hero }, order);
        }

        [Test]
        public void Initiative_PartyTie_GoesToHigherPerception()
        {
            var hero = Party("build.hero", 0, 0, 0);       // +6
            var wren = Party("build.wren-ashby", 5, 0, 1); // +7

            var order = Initiative.Roll(new[] { hero, wren }, new ScriptedDiceRoller(10, 9)); // both 16

            CollectionAssert.AreEqual(new[] { wren, hero }, order);
        }

        // ---- Stride ----

        [TestCase(0f, 25, 0)]
        [TestCase(20f, 25, 1)]
        [TestCase(25f, 25, 1)]
        [TestCase(26f, 25, 2)]
        [TestCase(50f, 25, 2)]
        [TestCase(75f, 25, 3)]
        [TestCase(80f, 25, 4)]
        [TestCase(30f, 20, 2)]
        public void Stride_CostsOneActionPerSpeedOfPath(float pathFeet, int speed, int strides)
        {
            Assert.AreEqual(strides, StrideAction.StridesFor(pathFeet, speed));
        }

        [Test]
        public void Stride_IsMeasuredAlongThePath_AndLimitedByActionsLeft()
        {
            var terrain = new FakeTerrain();
            var hero = Party("build.hero", 0, 0);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), terrain, hero, Enemy(200, 200));

            Assert.AreEqual(2, CombatActions.Stride.Cost(encounter, hero, ActionTarget.At(new GroundPoint(0, 40))));
            Assert.IsNull(CombatActions.Stride.WhyNot(encounter, hero, ActionTarget.At(new GroundPoint(0, 75))));
            Assert.IsNotNull(CombatActions.Stride.WhyNot(encounter, hero, ActionTarget.At(new GroundPoint(0, 76))), "4 Strides is too far");

            encounter.Perform(CombatActions.Stride, ActionTarget.At(new GroundPoint(0, 40)));

            Assert.AreEqual(1, hero.Creature.Turn.ActionsRemaining);
            Assert.AreEqual(new GroundPoint(0, 40), hero.Position);
            Assert.IsNotNull(CombatActions.Step.WhyNot(encounter, hero, ActionTarget.At(new GroundPoint(0, 50))), "Step is only 5 ft");
            Assert.IsNull(CombatActions.Step.WhyNot(encounter, hero, ActionTarget.At(new GroundPoint(0, 45))));
        }

        // ---- Flanking ----

        [TestCase(0f, -5f, true, TestName = "Flanking_OppositeSides")]
        [TestCase(5f, -5f, false, TestName = "Flanking_NotWithAdjacentSides_135Degrees")]
        [TestCase(-5f, -5f, false, TestName = "Flanking_NotWithOtherAdjacentSides")]
        [TestCase(0f, -10f, false, TestName = "Flanking_NeedsAllyInReach")]
        public void Flanking_Geometry(float allyX, float allyZ, bool expected)
        {
            var target = Enemy(0, 0);
            var hero = Party("build.hero", 0, 5);
            var wren = Party("build.wren-ashby", allyX, allyZ);

            Assert.AreEqual(expected, CombatGeometry.IsFlanking(hero, wren, target));
        }

        [Test]
        public void Flanking_CornerToCorner_Counts()
        {
            var target = Enemy(0, 0);
            Assert.IsTrue(CombatGeometry.IsFlanking(Party("build.hero", -5, 5), Party("build.wren-ashby", 5, -5), target));
        }

        [Test]
        public void Flanking_NeedsAnAllyWhoCanActWithAMeleeWeapon()
        {
            var target = Enemy(0, 0);
            var hero = Party("build.hero", 0, 5);
            var wren = Party("build.wren-ashby", 0, -5);
            wren.Creature.TakeDamage(wren.Creature.HitPoints);
            Assert.IsFalse(CombatGeometry.IsFlanking(hero, wren, target), "an unconscious ally doesn't flank");

            var archer = new Combatant("archer", Party("build.tobs", 0, 0).Creature, CombatSide.Party, new[] { Party("build.tobs", 0, 0).RangedWeapon }) { Position = new GroundPoint(0, -5) };
            Assert.IsFalse(CombatGeometry.IsFlanking(hero, archer, target), "a bow doesn't threaten in melee");
        }

        // ---- Cover and range ----

        [Test]
        public void Cover_FromWallsCreaturesAndTakingCover()
        {
            var terrain = new FakeTerrain();
            var archer = Enemy(0, 0);
            var target = Party("build.vance", 0, 30);
            var everyone = new[] { archer, target };

            Assert.AreEqual(CoverLevel.None, CombatGeometry.CoverAgainst(archer, target, everyone, terrain));

            var inTheWay = Party("build.hero", 0.5f, 15);
            Assert.AreEqual(CoverLevel.Lesser, CombatGeometry.CoverAgainst(archer, target, new[] { archer, target, inTheWay }, terrain), "a creature in the way");

            var target2 = Party("build.hero", 0, 5);
            var besideBoth = Party("build.wren-ashby", 2, 2.5f);
            Assert.AreEqual(CoverLevel.None, CombatGeometry.CoverAgainst(archer, target2, new[] { archer, target2, besideBoth }, terrain), "nothing fits between adjacent creatures");

            terrain.LowObstacles.Add((new GroundPoint(-5, 25), new GroundPoint(5, 25)));
            Assert.AreEqual(CoverLevel.Standard, CombatGeometry.CoverAgainst(archer, target, everyone, terrain), "a low wall in the way");

            target.TakingCover = true;
            Assert.AreEqual(CoverLevel.Greater, CombatGeometry.CoverAgainst(archer, target, everyone, terrain));

            terrain.LowObstacles.Clear();
            Assert.AreEqual(CoverLevel.Standard, CombatGeometry.CoverAgainst(archer, target, everyone, terrain), "Take Cover with nothing in the way gives standard");
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 4 }, new[] { CoverLevel.None, CoverLevel.Lesser, CoverLevel.Standard, CoverLevel.Greater }.Select(CombatGeometry.CoverBonus));
        }

        [TestCase(30f, 0)]
        [TestCase(60f, 0)]
        [TestCase(61f, -2)]
        [TestCase(120f, -2)]
        [TestCase(360f, -10)]
        public void RangeIncrements_TakeMinusTwoEach(float feet, int penalty)
        {
            var bow = Party("build.tobs", 0, 0).RangedWeapon;
            Assert.AreEqual(penalty, CombatGeometry.RangePenalty(feet, bow));
        }

        [Test]
        public void RangeIncrements_StopAfterTheSixth()
        {
            Assert.IsNull(CombatGeometry.RangePenalty(362f, Party("build.tobs", 0, 0).RangedWeapon));
        }

        // ---- Strike ----

        [Test]
        public void Strike_HitThenMultipleAttackPenaltyThenNatural20Crit()
        {
            var dice = new ScriptedDiceRoller();
            var hero = Party("build.hero", 0, 0);
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, hero, enemy);
            var strike = StrikeWith(hero, "item.greatsword");

            dice.Enqueue(10, 7); // 10 + 9 = 19 vs AC 16: hit; 1d12 = 7, +4 Strength
            var first = encounter.Perform(strike, ActionTarget.For(enemy)).Strike;
            Assert.AreEqual(DegreeOfSuccess.Success, first.Degree);
            Assert.AreEqual(11, first.Taken.Amount);
            Assert.AreEqual(8, enemy.Creature.HitPoints);

            dice.Enqueue(11); // 11 + 9 - 5 = 15 vs 16: miss
            var second = encounter.Perform(strike, ActionTarget.For(enemy)).Strike;
            Assert.AreEqual(DegreeOfSuccess.Failure, second.Degree);
            Assert.AreEqual(-5, second.Attack.Modifiers.Single(m => m.Source == "multiple attack penalty").Value);

            dice.Enqueue(20, 5); // 20 + 9 - 10 = 19: success, natural 20 makes it critical; (5 + 4) x 2 = 18
            var third = encounter.Perform(strike, ActionTarget.For(enemy)).Strike;
            Assert.AreEqual(DegreeOfSuccess.CriticalSuccess, third.Degree);
            Assert.AreEqual(18, third.Damage.Total);
            Assert.IsTrue(enemy.Creature.IsDead);
            Assert.AreEqual(EncounterState.Victory, encounter.State);
        }

        [Test]
        public void Strike_FlankedTargetIsOffGuard_AndSneakAttackAdds()
        {
            var dice = new ScriptedDiceRoller();
            var tobs = Party("build.tobs", 0, 5);
            var wren = Party("build.wren-ashby", 0, -5);
            var enemy = Enemy(0, 0);
            var encounter = StartWithFirstActing(dice, null, tobs, wren, enemy);

            dice.Enqueue(7, 3, 4); // 7 + 7 = 14 vs AC 16 - 2 = 14: hit; 1d6 = 3, sneak 1d6 = 4, +4 Dex (thief)
            var result = encounter.Perform(StrikeWith(tobs, "item.shortsword"), ActionTarget.For(enemy)).Strike;

            Assert.AreEqual(DegreeOfSuccess.Success, result.Degree);
            Assert.AreEqual(14, result.Attack.Dc, "AC 16 with -2 off-guard from flanking");
            Assert.AreEqual(11, result.Taken.Amount);
            StringAssert.Contains("off-guard (flanked)", encounter.Log.Entries.Last().ToString());
            StringAssert.Contains("Sneak attack", encounter.Log.Entries.Last().ToString());
        }

        [Test]
        public void Strike_DeadlyAddsADieAfterDoubling()
        {
            var dice = new ScriptedDiceRoller();
            var tobs = Party("build.tobs", 0, 0);
            var enemy = Enemy(0, 30);
            var encounter = StartWithFirstActing(dice, null, tobs, enemy);

            dice.Enqueue(20, 2, 7); // crit; 1d6 = 2, doubled 4; deadly d10 = 7
            var result = encounter.Perform(StrikeWith(tobs, "item.shortbow"), ActionTarget.For(enemy)).Strike;

            Assert.AreEqual(DegreeOfSuccess.CriticalSuccess, result.Degree);
            Assert.AreEqual(11, result.Taken.Amount);
            Assert.AreEqual(7, result.DeadlyRoll);
        }

        [Test]
        public void ViciousSwing_TwoActions_ExtraDie_CountsAsTwoAttacks_OncePerTurn()
        {
            var dice = new ScriptedDiceRoller();
            var hero = Party("build.hero", 0, 0);
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, hero, enemy);
            var swing = CombatActions.For(hero).OfType<ViciousSwingAction>().Single();

            dice.Enqueue(10, 6, 1); // 10 + 9 = 19: hit; 1d12 = 6, extra 1d12 = 1, +4 Strength
            var result = encounter.Perform(swing, ActionTarget.For(enemy)).Strike;

            Assert.AreEqual(11, result.Taken.Amount);
            Assert.AreEqual(1, hero.Creature.Turn.ActionsRemaining);
            Assert.AreEqual(-10, hero.Creature.Turn.NextAttackPenalty(false).Value);
            Assert.IsNotNull(swing.WhyNot(encounter, hero, ActionTarget.For(enemy)), "one flourish per turn");
        }

        [Test]
        public void Crossbow_NeedsReloadingAfterEachShot()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var enemy = Enemy(0, 40);
            var encounter = StartWithFirstActing(dice, null, vance, enemy);
            var shoot = StrikeWith(vance, "item.crossbow");

            Assert.AreEqual(1, shoot.Cost(encounter, vance, ActionTarget.For(enemy)));
            dice.Enqueue(2);
            encounter.Perform(shoot, ActionTarget.For(enemy));

            Assert.AreEqual(2, shoot.Cost(encounter, vance, ActionTarget.For(enemy)), "reload (1) + Strike (1)");
        }

        // ---- Shield, cover, first aid ----

        [Test]
        public void RaiseShield_AddsItsBonusUntilTheNextTurn()
        {
            var dice = new ScriptedDiceRoller();
            var wren = Party("build.wren-ashby", 0, 0);
            var enemy = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, wren, enemy);
            var stab = StrikeWith(enemy, "strike.shortsword");

            encounter.Perform(CombatActions.RaiseShield, ActionTarget.None);
            Assert.AreEqual(20, stab.Preview(encounter, enemy, wren).ArmorClass.Dc, "AC 18 + 2");
            Assert.IsNotNull(CombatActions.RaiseShield.WhyNot(encounter, wren, ActionTarget.None));

            encounter.EndTurn();   // enemy's turn
            encounter.EndTurn();   // back to Wren: the shield comes down
            Assert.AreEqual(18, stab.Preview(encounter, enemy, wren).ArmorClass.Dc);
            Assert.IsNotNull(CombatActions.RaiseShield.WhyNot(encounter, Party("build.vance", 0, 0), ActionTarget.None), "no shield, no Raise a Shield");
        }

        [Test]
        public void TakeCover_NeedsSomethingToHideBehind_AndEndsOnMoving()
        {
            var dice = new ScriptedDiceRoller();
            var terrain = new FakeTerrain();
            var vance = Party("build.vance", 0, 0);
            var enemy = Enemy(0, 40);
            var encounter = StartWithFirstActing(dice, terrain, vance, enemy);

            Assert.IsNotNull(CombatActions.TakeCover.WhyNot(encounter, vance, ActionTarget.None));
            terrain.CoverFeatures.Add(new GroundPoint(3, 0));
            encounter.Perform(CombatActions.TakeCover, ActionTarget.None);

            Assert.AreEqual(17, StrikeWith(enemy, "strike.shortbow").Preview(encounter, enemy, vance).ArmorClass.Dc, "AC 15 + 2 standard cover");
            encounter.Perform(CombatActions.Step, ActionTarget.At(new GroundPoint(-5, 0)));
            Assert.IsFalse(vance.TakingCover);
        }

        [Test]
        public void FirstAid_StabilizesADyingAlly()
        {
            var dice = new ScriptedDiceRoller();
            var wren = Party("build.wren-ashby", 0, 0);
            var vance = Party("build.vance", 5, 0);
            var encounter = StartWithFirstActing(dice, null, wren, vance, Enemy(100, 100));
            vance.Creature.TakeDamage(vance.Creature.HitPoints);
            Assert.IsTrue(vance.IsDying);
            Assert.AreEqual(15, AdministerFirstAidAction.DcFor(vance), "5 + (10 + dying 1 - 1 for Toughness)");

            dice.Enqueue(12); // 12 + 5 Medicine = 17 vs 15
            encounter.Perform(CombatActions.FirstAid, ActionTarget.For(vance));

            Assert.IsFalse(vance.IsDying);
            Assert.AreEqual(1, vance.Creature.Conditions.ValueOf(ConditionCatalog.Wounded));
            Assert.IsFalse(vance.Creature.CanAct, "stable but still unconscious");
            Assert.AreEqual(1, wren.Creature.Turn.ActionsRemaining);
        }

        // ---- Ending ----

        [Test]
        public void Victory_AwardsXpToEachPartyMember()
        {
            var dice = new ScriptedDiceRoller();
            var hero = Party("build.hero", 0, 0);
            var wren = Party("build.wren-ashby", 10, 0);
            var a = Enemy(0, 5, 0);
            var b = Enemy(50, 50, 1);
            var encounter = StartWithFirstActing(dice, null, hero, wren, a, b);

            a.Creature.TakeDamage(100);
            b.IsFleeing = true;
            encounter.CheckForEnd();
            Assert.AreEqual(EncounterState.Active, encounter.State, "b can still fight");

            b.Creature.TakeDamage(100);
            encounter.CheckForEnd();

            Assert.AreEqual(EncounterState.Victory, encounter.State);
            Assert.AreEqual(80, encounter.ExperienceAwarded, "two level-1 creatures against a level-1 party: 40 each");
            CollectionAssert.Contains(encounter.ExperienceEarners, wren);
        }

        [Test]
        public void Defeat_WhenTheWholePartyIsDown()
        {
            var dice = new ScriptedDiceRoller();
            var hero = Party("build.hero", 0, 0);
            var encounter = StartWithFirstActing(dice, null, hero, Enemy(0, 5));

            hero.Creature.TakeDamage(hero.Creature.HitPoints);
            encounter.CheckForEnd();

            Assert.AreEqual(EncounterState.Defeat, encounter.State);
        }

        [Test]
        public void DyingPartyMember_MakesARecoveryCheck_AndThenTheTurnPasses()
        {
            var dice = new ScriptedDiceRoller();
            var enemy = Enemy(0, 5);
            var hero = Party("build.hero", 0, 0);
            var vance = Party("build.vance", 10, 0); // lower Perception than the hero, so the hero goes next
            var encounter = StartWithFirstActing(dice, null, enemy, hero, vance);
            hero.Creature.TakeDamage(hero.Creature.HitPoints);

            dice.Enqueue(15); // recovery check vs DC 11: success, dying 1 -> 0
            encounter.EndTurn();

            Assert.AreEqual(vance, encounter.Active, "the unconscious hero's turn is skipped after the check");
            Assert.IsFalse(hero.IsDying);
            StringAssert.Contains("recovery check", string.Join("\n", encounter.Log.Entries.Select(e => e.Summary)));
        }

        [Test]
        public void Trigger_EnemySeesThePartyWithinRange()
        {
            var terrain = new FakeTerrain();
            var party = new[] { Party("build.hero", 0, 0) };

            Assert.IsNotNull(CombatTrigger.FindSighting(new[] { Enemy(0, 50) }, party, terrain));
            Assert.IsNull(CombatTrigger.FindSighting(new[] { Enemy(0, 70) }, party, terrain), "too far");

            terrain.Walls.Add((new GroundPoint(-10, 20), new GroundPoint(10, 20)));
            Assert.IsNull(CombatTrigger.FindSighting(new[] { Enemy(0, 50) }, party, terrain), "behind a wall");
        }
    }
}
