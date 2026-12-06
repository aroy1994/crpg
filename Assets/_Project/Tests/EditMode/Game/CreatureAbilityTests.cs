using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Ai;
using Crpg.Game.Movement;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>B-4: creature abilities from stat-block data (hardness, immunities, incorporeal, auras, death bursts, special actions, AI use).</summary>
    public class CreatureAbilityTests
    {
        private const string Fighter = "build.quickstart-fighter";
        private const string Cleric = "build.quickstart-cleric";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static Combatant Creature(string id, float x, float z, int order = 1, CombatSide side = CombatSide.Enemies)
        {
            var full = "creature." + id;
            var combatant = CombatantFactory.FromCreature(Registry.Get<CreatureData>(full), $"{full}#{order}", order, side, Registry);
            combatant.Position = new GroundPoint(x, z);
            return combatant;
        }

        /// <summary>A fight with the given dice already queued after initiative (the first combatant rolls 20, the rest 1).</summary>
        private static Encounter Start(ScriptedDiceRoller dice, params Combatant[] combatants)
        {
            var encounter = new Encounter(combatants, new FakeTerrain(), dice);
            encounter.Start("test");
            Assert.AreEqual(combatants[0], encounter.Active);
            return encounter;
        }

        private static ScriptedDiceRoller Initiative(int count, params int[] after)
        {
            return new ScriptedDiceRoller(new[] { 20 }.Concat(Enumerable.Repeat(1, count - 1)).Concat(after).ToArray());
        }

        private static DamageRollResult Slashing(int dieRoll, int bonus, bool critical = false)
        {
            var roll = new DamageRoll(DiceExpression.Parse("1d6"), DamageTypes.Slashing, new[] { new Modifier("test", bonus, ModifierType.Untyped) });
            return roll.Roll(new ScriptedDiceRoller(dieRoll), critical);
        }

        // ---- hardness and broken armor (animated armor: Hardness 9, AC 13 once broken) ----

        [Test]
        public void Hardness_ComesOffEveryHit()
        {
            var armor = Creature("vigil-armor", 0, 0);
            var taken = armor.Creature.TakeDamage(Slashing(3, 9));

            Assert.AreEqual(9, taken.Hardness);
            Assert.AreEqual(armor.Creature.MaxHitPoints - 3, armor.Creature.HitPoints);
            Assert.IsFalse(armor.Creature.ArmorBroken);
        }

        [Test]
        public void ArmorBreaks_OnACriticalHit_AndItsArmorClassDrops()
        {
            var armor = Creature("vigil-armor", 0, 0);
            var before = armor.Creature.ArmorClass().Dc;
            var taken = armor.Creature.TakeDamage(Slashing(3, 3, critical: true));

            Assert.IsTrue(taken.ArmorBroke);
            Assert.AreEqual(17, before);
            Assert.AreEqual(13, armor.Creature.ArmorClass().Dc);
        }

        // ---- immunities ----

        [Test]
        public void Construct_IgnoresConditionsItIsImmuneTo()
        {
            var armor = Creature("vigil-armor", 0, 0);
            armor.Creature.Conditions.Add("condition.sickened", 2);
            armor.Creature.Conditions.Add("condition.frightened", 1);

            Assert.IsFalse(armor.Creature.Conditions.Has("condition.sickened"));
            Assert.IsTrue(armor.Creature.Conditions.Has("condition.frightened"), "not immune to fear");
        }

        [Test]
        public void Ooze_IsImmuneToPrecision()
        {
            Assert.IsTrue(Creature("sump-ooze", 0, 0).Creature.Defenses.IsImmuneToPrecision);
            Assert.IsFalse(Creature("giant-rat", 0, 0).Creature.Defenses.IsImmuneToPrecision);
        }

        // ---- incorporeal ----

        [Test]
        public void Incorporeal_ResistsAllButForce_AndDoublesAgainstNonMagical()
        {
            var ghost = Creature("vigil-warden", 0, 0).Creature.Defenses;

            Assert.AreEqual(5, ghost.ResistanceTo(DamageTypes.Slashing, nonMagical: false));
            Assert.AreEqual(10, ghost.ResistanceTo(DamageTypes.Slashing, nonMagical: true));
            Assert.AreEqual(0, ghost.ResistanceTo("force", nonMagical: true));
        }

        [Test]
        public void Ghost_FliesWithNoLandSpeed()
        {
            var ghost = Creature("vigil-warden", 0, 0);

            Assert.AreEqual(0, ghost.Creature.Speed);
            Assert.AreEqual(25, ghost.Creature.MoveSpeed);
        }

        [Test]
        public void Incorporeal_CantBeGrappled()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var ghost = Creature("vigil-warden", 0, 5);
            var encounter = StartWithFirstActing(dice, null, fighter, ghost);
            fighter.HeldWeaponIds.Clear();

            StringAssert.Contains("no body", CombatActions.Grapple.WhyNot(encounter, fighter, ActionTarget.For(ghost)));
        }

        // ---- Bravery from a granted feature ----

        [Test]
        public void Bravery_LowersFrightened()
        {
            var sergeant = Creature("hollow-banner-sergeant", 0, 0);
            sergeant.Creature.Conditions.Add("condition.frightened", 2);

            Assert.AreEqual(1, sergeant.Creature.Conditions.ValueOf("condition.frightened"));
            Assert.IsNotNull(sergeant.Shield, "its shield comes from the stat block");
            Assert.IsTrue(sergeant.Feats.Contains(SuddenChargeAction.FeatId));
        }

        // ---- turn start: Sloth and auras ----

        [Test]
        public void Sloth_RollsItsActions_CappedAtThree()
        {
            var pusk = Creature("touched-sluggard", 0, 5, 0);
            var fighter = Party(Fighter, 0, 0, 1);
            Start(Initiative(2, 1), pusk, fighter);

            Assert.AreEqual(1, pusk.Creature.Turn.ActionsRemaining);
        }

        [Test]
        public void RevoltingStench_SickensAFoeStartingItsTurnInside()
        {
            var bogwid = Creature("breach-brood-horror", 0, 5, 0);
            var fighter = Party(Fighter, 0, 0, 1);
            var dice = Initiative(2);
            var encounter = Start(dice, bogwid, fighter);

            dice.Enqueue(1, 1, 1, 1); // a natural 1 on the Fortitude save
            encounter.EndTurn();

            Assert.AreEqual(fighter, encounter.Active);
            Assert.AreEqual(2, fighter.Creature.Conditions.ValueOf("condition.sickened"), "critical failure");
        }

        [Test]
        public void BurstingDeath_HitsEveryoneAround()
        {
            var fighter = Party(Fighter, 0, 0, 0);
            var wretch = Creature("touched-wretch", 0, 5);
            var dice = Initiative(2);
            var encounter = Start(dice, fighter, wretch);
            var hp = fighter.Creature.HitPoints;

            dice.Enqueue(1, 1, 1, 1); // save 1 (critical failure); 2d6 acid at 1s, doubled
            wretch.Creature.TakeDamage(wretch.Creature.MaxHitPoints);
            CreatureHooks.AfterAction(encounter, fighter);

            Assert.AreEqual(hp - 4, fighter.Creature.HitPoints);
            Assert.AreEqual(2, fighter.Creature.Conditions.ValueOf("condition.sickened"));
            Assert.IsTrue(wretch.Abilities.DeathTriggered);
        }

        // ---- special actions ----

        [Test]
        public void Grab_RightAfterAHit()
        {
            var statue = Creature("vigil-stone-guardian", 0, 5, 0);
            var fighter = Party(Fighter, 0, 0, 1);
            var dice = Initiative(2);
            var encounter = Start(dice, statue, fighter);
            var grab = CreatureActions.For(encounter, statue).OfType<GrabAction>().Single();
            Assert.IsNotNull(grab.WhyNot(encounter, statue, ActionTarget.For(fighter)), "not before a hit");

            dice.Enqueue(20, 1, 1); // the fist crits
            encounter.Perform(new StrikeAction(statue.MeleeWeapon), ActionTarget.For(fighter));
            Assert.IsNull(grab.WhyNot(encounter, statue, ActionTarget.For(fighter)));

            encounter.Perform(grab, ActionTarget.For(fighter));
            Assert.IsTrue(fighter.Creature.Conditions.Has("condition.grabbed"));
        }

        [Test]
        public void FrenziedSlashes_ThreeStrikes_ThenClumsy()
        {
            var pusk = Creature("touched-sluggard", 0, 5, 0);
            var fighter = Party(Fighter, 0, 0, 1);
            var dice = Initiative(2, 4); // Sloth: 4, capped at 3
            var encounter = Start(dice, pusk, fighter);
            var frenzy = CreatureActions.For(encounter, pusk).OfType<CreatureStrikeAction>().Single(a => a.Name == "Frenzied Slashes");

            dice.Enqueue(1, 1, 1); // three misses
            Assert.IsNotNull(encounter.Perform(frenzy, ActionTarget.For(fighter)));

            Assert.AreEqual(0, pusk.Creature.Turn.ActionsRemaining);
            Assert.AreEqual(0, dice.Remaining, "three attack rolls");
            Assert.AreEqual(2, pusk.Creature.Conditions.ValueOf("condition.clumsy"));
        }

        [Test]
        public void HuntPrey_MarksTheTarget()
        {
            var hunter = Creature("grey-company-veteran", 0, 5, 0);
            var fighter = Party(Fighter, 0, 0, 1);
            var encounter = Start(Initiative(2), hunter, fighter);
            var hunt = CreatureActions.For(encounter, hunter).OfType<HuntPreyAction>().Single();

            encounter.Perform(hunt, ActionTarget.For(fighter));

            Assert.AreEqual(fighter, hunter.Abilities.Prey);
            Assert.IsNotNull(hunt.WhyNot(encounter, hunter, ActionTarget.For(fighter)), "already its prey");
        }

        // ---- the AI uses them ----

        [Test]
        public void Ai_OozeUsesFilthWave_OnTwoFoes()
        {
            var ooze = Creature("sump-ooze", 0, 5, 0);
            var fighter = Party(Fighter, 0, 0, 1);
            var cleric = Party(Cleric, 5, 5, 2);
            var encounter = Start(Initiative(3), ooze, fighter, cleric);

            var decision = new SimpleEnemyBrain().Decide(encounter, ooze);

            Assert.AreEqual("Filth Wave", decision.Action?.Name, decision.Reason);
        }

        [Test]
        public void Ai_WarpriestHealsAHurtAlly()
        {
            var rook = Creature("rook", 0, 20, 0);
            var thug = Creature("hollow-banner-thug", 5, 20, 1);
            var fighter = Party(Fighter, 0, 0, 2);
            var encounter = Start(Initiative(3), rook, thug, fighter);
            thug.Creature.TakeDamage(thug.Creature.MaxHitPoints - 3);

            var decision = new SimpleEnemyBrain().Decide(encounter, rook);

            StringAssert.StartsWith("heals", decision.Reason);
        }

        [Test]
        public void Ai_GrabsAfterAHit()
        {
            var statue = Creature("vigil-stone-guardian", 0, 5, 0);
            var fighter = Party(Fighter, 0, 0, 1);
            var dice = Initiative(2);
            var encounter = Start(dice, statue, fighter);
            dice.Enqueue(20, 1, 1);
            encounter.Perform(new StrikeAction(statue.MeleeWeapon), ActionTarget.For(fighter));

            var decision = new SimpleEnemyBrain().Decide(encounter, statue);

            Assert.IsInstanceOf<GrabAction>(decision.Action, decision.Reason);
        }
    }
}
