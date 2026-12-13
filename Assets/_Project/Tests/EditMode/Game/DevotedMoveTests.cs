using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Reactions;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Movement;
using Crpg.Game.Party;
using Crpg.Game.Spells;
using Crpg.Rules.Conditions;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>U-1: the companions' Devoted moves (Stand Behind Me, Got You, The Exact Figure), at levels 1 and 20.</summary>
    public class DevotedMoveTests
    {
        private const string Fighter = "build.quickstart-fighter";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static Combatant AtLevel(string buildId, int level, float x, float z, int order = 0)
        {
            var build = Registry.Get<BuildData>(buildId).Clone();
            build.Level = level;
            var combatant = CombatantFactory.FromBuild(CharacterFactory.Create(build, Registry), Registry, order);
            combatant.Position = new GroundPoint(x, z);
            return combatant;
        }

        /// <summary>Starts with the ally first (high-level heroes out-roll the cutthroat), then ends turns until it's the enemy's.</summary>
        private static Encounter EnemyTurn(ScriptedDiceRoller dice, Combatant enemy, Combatant ally, Combatant companion)
        {
            var encounter = StartWithFirstActing(dice, null, ally, companion, enemy);
            while (encounter.Active != enemy)
            {
                encounter.EndTurn();
            }

            return encounter;
        }

        [TestCase(1, 3)]
        [TestCase(20, 22)]
        public void StandBehindMe_AllyResists2PlusLevel_AndWrenStepsUp(int level, int resistance)
        {
            var dice = new ScriptedDiceRoller();
            var enemy = Enemy(0, 15);
            var ally = AtLevel(Fighter, level, 0, 10, 1);
            var wren = AtLevel("build.wren-ashby", level, 0, 0, 2);
            wren.Feats.Add(DevotedMoves.StandBehindMeFeatId);
            ally.DisabledReactions.Add(CombatReactions.ReactiveStrike.Id);
            var encounter = EnemyTurn(dice, enemy, ally, wren);
            var before = ally.Creature.HitPoints;

            // The cutthroat's Strike is about to deal 16 piercing and 3 fire (a level-20 hero's AC is out of its reach, so
            // the trigger is raised as the Strike raises it).
            var damage = new DamageRollResult(new[] { new DamageAmount("piercing", 16, 16), new DamageAmount("fire", 3, 3) }, new DiceRollResult[0], Crpg.Rules.Modifiers.ModifierBreakdown.Empty, false);
            var trigger = encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.StrikeDamage, enemy, ally) { Damage = damage });

            Assert.AreEqual(System.Math.Max(0, 16 - resistance), trigger.Damage.Amounts[0].Amount, "resistance to all damage applies to each type");
            Assert.AreEqual(System.Math.Max(0, 3 - resistance), trigger.Damage.Amounts[1].Amount);
            Assert.AreEqual(before, ally.Creature.HitPoints);
            Assert.AreEqual(5f, wren.Position.Z, 0.6f, "Wren Strides up beside the ally");
            Assert.IsTrue(wren.FightUses.Contains(DevotedMoves.StandBehindMeFeatId));

            // Once per fight: the next round, it doesn't come again.
            wren.Creature.Turn.StartTurn();
            Assert.IsFalse(CombatReactions.StandBehindMe.CanReact(encounter, wren, new ReactionTrigger(ReactionTriggerKind.StrikeDamage, enemy, ally) { Damage = null }));
            Assert.AreEqual(resistance, StandBehindMeReaction.Resistance(level));
        }

        [Test]
        public void StandBehindMe_NotWithoutTheFeat_NorBeyond15Feet()
        {
            var dice = new ScriptedDiceRoller();
            var enemy = Enemy(0, 35);
            var ally = AtLevel(Fighter, 1, 0, 30, 1);
            var wren = AtLevel("build.wren-ashby", 1, 0, 0, 2);
            var encounter = StartWithFirstActing(dice, null, enemy, ally, wren);
            var trigger = new ReactionTrigger(ReactionTriggerKind.StrikeDamage, enemy, ally);
            Assert.IsFalse(CombatReactions.For(wren).Contains(CombatReactions.StandBehindMe), "only at Devoted");
            wren.Feats.Add(DevotedMoves.StandBehindMeFeatId);
            Assert.IsFalse(CombatReactions.StandBehindMe.CanReact(encounter, wren, trigger), "30 feet away");
        }

        [TestCase(1)]
        [TestCase(20)]
        public void GotYou_AllyStaysUpAt1Hp_WoundedRises_OncePerDay(int level)
        {
            var dice = new ScriptedDiceRoller();
            var enemy = Enemy(0, 25);
            var ally = AtLevel(Fighter, level, 0, 20, 1);
            var tobs = AtLevel("build.tobs", level, 0, 0, 2);
            tobs.Feats.Add(DevotedMoves.GotYouFeatId);
            ally.DisabledReactions.Add(CombatReactions.ReactiveStrike.Id);
            var encounter = EnemyTurn(dice, enemy, ally, tobs);
            ally.Creature.SetHitPoints(1);

            ally.Creature.TakeDamage(5);

            Assert.AreEqual(1, ally.Creature.HitPoints);
            Assert.AreEqual(0, ally.Creature.Conditions.ValueOf(ConditionCatalog.Dying));
            Assert.AreEqual(1, ally.Creature.Conditions.ValueOf(ConditionCatalog.Wounded));
            Assert.AreEqual(15f, tobs.Position.Z, 0.6f, "Tobs is at the ally's side");
            Assert.IsTrue(tobs.DailyUses.Contains(DevotedMoves.GotYouFeatId), "used for the day");

            tobs.Creature.Turn.StartTurn();
            ally.Creature.SetHitPoints(0);
            Assert.IsFalse(CombatReactions.GotYou.CanReact(encounter, tobs, new ReactionTrigger(ReactionTriggerKind.AllyFalling, ally, ally)), "once per day");
        }

        [TestCase(1)]
        [TestCase(20)]
        public void ExactFigure_TargetsTakeMinus2ToTheSave_OncePerFight(int level)
        {
            var dice = new ScriptedDiceRoller();
            var vance = AtLevel("build.vance", level, 0, 0);
            var enemy = Enemy(0, 20, 1);
            var encounter = StartWithFirstActing(dice, null, vance, enemy);
            vance.Feats.Add(DevotedMoves.ExactFigureFeatId);
            var daze = new SpellCastOption(SpellSourceKind.Cantrip, Registry.Get<SpellData>("spell.daze"), 1) { Dc = 20 };

            dice.Enqueue(1, 1, 1, 1);
            SpellResolver.Cast(encounter, vance, daze, 2, ActionTarget.For(enemy));
            var first = string.Join("\n", encounter.Log.Entries.Select(e => e.ToString()));
            StringAssert.Contains("The Exact Figure", first);
            Assert.IsTrue(vance.FightUses.Contains(DevotedMoves.ExactFigureFeatId));

            var count = encounter.Log.Entries.Count;
            SpellResolver.Cast(encounter, vance, daze, 2, ActionTarget.For(enemy));
            var second = string.Join("\n", encounter.Log.Entries.Skip(count).Select(e => e.ToString()));
            StringAssert.DoesNotContain("The Exact Figure", second, "once per fight");
        }

        [Test]
        public void DevotedApproval_BringsTheMoveIntoFights()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.hero").Clone());
            var wren = party.Add(Registry.Get<BuildData>("build.wren-ashby").Clone());
            Assert.IsNull(wren.DevotedFeatId);

            party.Standing.Set("companion.wren-ashby", 60, "test");
            Assert.AreEqual(DevotedMoves.StandBehindMeFeatId, wren.DevotedFeatId);
            var combatant = CombatantFactory.FromBuild(wren.Built, Registry, 0);
            wren.JoinFight(combatant);
            Assert.IsTrue(CombatReactions.For(combatant).Contains(CombatReactions.StandBehindMe));

            party.Standing.Set("companion.wren-ashby", 40, "test");
            Assert.IsNull(wren.DevotedFeatId, "Loyal isn't enough");
        }

        [TestCase("companion.wren-ashby", "feat.devoted-stand-behind-me")]
        [TestCase("companion.tobias-underhill", "feat.devoted-got-you")]
        [TestCase("companion.aurelian-vance", "feat.devoted-exact-figure")]
        public void Companions_NameTheirDevotedMove(string companionId, string featId)
        {
            Assert.AreEqual(featId, Registry.Get<CompanionData>(companionId).DevotedAbilityId);
            Assert.AreEqual(FeatType.Story, Registry.Get<FeatData>(featId).FeatType);
        }
    }
}
