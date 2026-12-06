using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Spells;
using Crpg.Rules.Conditions;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>B-5: spell effects added in pass 2 (concealment, invisibility, fortune, Sanctuary, Command, resistances, Strike effects).</summary>
    public class SpellEffectsPass2Tests
    {
        private const string Fighter = "build.quickstart-fighter";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        /// <summary>Puts a spell's effect on targets as if cast by <paramref name="caster"/> (nothing spent, no reactions).</summary>
        private static void Affect(Encounter encounter, Combatant caster, string spellId, params Combatant[] targets)
        {
            var spell = Registry.Get<SpellData>(spellId);
            var option = new SpellCastOption(SpellSourceKind.Cantrip, spell, System.Math.Max(1, spell.Rank)) { Dc = 17 };
            SpellResolver.Affect(encounter, caster, option, targets, "test");
        }

        [Test]
        public void Blur_ConcealsTheTarget()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, foe, fighter);
            Affect(encounter, fighter, "spell.blur", fighter);

            Assert.AreEqual(5, Encounter.TargetConcealmentDc(foe, fighter));
            dice.Enqueue(4); // the DC 5 flat check fails
            var outcome = encounter.Perform(new StrikeAction(foe.MeleeWeapon), ActionTarget.For(fighter));
            StringAssert.Contains("goes astray", outcome.Summary);
        }

        [Test]
        public void Invisibility_HidesTheTarget_UntilItAttacks_AndSeeTheUnseenSoftensIt()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            Affect(encounter, fighter, "spell.invisibility", fighter);

            Assert.AreEqual(11, Encounter.TargetConcealmentDc(foe, fighter));
            Assert.IsTrue(encounter.IsUnseenBy(fighter, foe), "the foe is off-guard to it");
            Affect(encounter, foe, "spell.see-the-unseen", foe);
            Assert.AreEqual(5, Encounter.TargetConcealmentDc(foe, fighter), "seen as concealed");

            dice.Enqueue(1, 1); // a miss is still hostile
            encounter.Perform(new StrikeAction(fighter.MeleeWeapon), ActionTarget.For(foe));
            Assert.IsFalse(fighter.Creature.Conditions.Has(ConditionCatalog.Invisible));
        }

        [Test]
        public void Sanctuary_AFailedWillSaveWastesTheAttack_ForTheWholeTurn()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, foe, fighter);
            Affect(encounter, fighter, "spell.sanctuary", fighter);

            dice.Enqueue(2); // Will +4 + 2 = 6 vs DC 17: failure
            var first = encounter.Perform(new StrikeAction(foe.MeleeWeapon), ActionTarget.For(fighter));
            StringAssert.Contains("can't bring itself", first.Summary);
            var second = encounter.Perform(new StrikeAction(foe.MeleeWeapon), ActionTarget.For(fighter));
            StringAssert.Contains("can't bring itself", second.Summary);
            Assert.AreEqual(0, dice.Remaining, "no second save this turn");
            Assert.AreEqual(fighter.Creature.MaxHitPoints, fighter.Creature.HitPoints);
        }

        [Test]
        public void SureStrike_RollsTwice_KeepsTheBetter()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            Affect(encounter, fighter, "spell.sure-strike", fighter);

            dice.Enqueue(2, 15, 4); // 2 misses, 15 hits; d8 damage 4
            encounter.Perform(new StrikeAction(fighter.MeleeWeapon), ActionTarget.For(foe));

            Assert.Less(foe.Creature.HitPoints, foe.Creature.MaxHitPoints);
            Assert.IsFalse(fighter.Effects.Any(e => e.Kind == CombatEffectKind.Fortune), "used up");
        }

        [Test]
        public void Command_DropsProne_AndCostsAnActionNextTurn()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            dice.Enqueue(5); // Will +4 + 5 = 9 vs 17: failure
            Affect(encounter, fighter, "spell.command", foe);

            Assert.IsTrue(foe.Creature.Conditions.Has(ConditionCatalog.Prone));
            encounter.EndTurn();
            Assert.AreEqual(foe, encounter.Active);
            Assert.AreEqual(2, foe.Creature.Turn.ActionsRemaining);
        }

        [Test]
        public void ResistEnergy_AndOakenResilience_ComeAndGo()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            Affect(encounter, fighter, "spell.resist-energy", fighter);
            Affect(encounter, fighter, "spell.oaken-resilience", fighter);

            var defenses = fighter.Creature.Defenses;
            Assert.AreEqual(5, defenses.ResistanceTo("fire"), "no foe deals energy: fire");
            Assert.AreEqual(2, defenses.ResistanceTo("piercing"));
            Assert.AreEqual(3, defenses.WeaknessTo("fire"));

            foreach (var effect in fighter.Effects.ToList())
            {
                CombatEffects.Remove(fighter, effect);
            }

            Assert.AreEqual(0, defenses.ResistanceTo("fire"));
            Assert.AreEqual(0, defenses.WeaknessTo("fire"));
        }

        [Test]
        public void RunicWeapon_GivesAnItemBonusAndASecondDie()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            var strike = new StrikeAction(fighter.MeleeWeapon);
            var before = strike.Preview(encounter, fighter, foe).Attack.Modifier;
            Affect(encounter, fighter, "spell.runic-weapon", fighter);

            Assert.AreEqual(before + 1, strike.Preview(encounter, fighter, foe).Attack.Modifier);
            dice.Enqueue(15, 1, 1); // hit; two d8s at 1
            encounter.Perform(strike, ActionTarget.For(foe));
            StringAssert.Contains("1d8 (1) + 1d8 (1)", string.Join(" ", encounter.Log.Entries.Last().Details));
        }

        [Test]
        public void IllOmen_FailedSave_MakesTheNextAttackRollTwiceTakingTheWorse()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = Party(Fighter, 0, 0);
            var foe = Enemy(0, 5);
            var encounter = StartWithFirstActing(dice, null, foe, fighter);
            dice.Enqueue(5); // Will failure
            Affect(encounter, fighter, "spell.ill-omen", foe);

            dice.Enqueue(19, 2); // 19 would hit; 2 misses
            encounter.Perform(new StrikeAction(foe.MeleeWeapon), ActionTarget.For(fighter));

            Assert.AreEqual(fighter.Creature.MaxHitPoints, fighter.Creature.HitPoints);
            Assert.IsFalse(foe.Effects.Any(e => e.Kind == CombatEffectKind.Misfortune));
        }

        // ---- lingering areas ----

        /// <summary>Casts a spell from Vance at a point (no slot needed: the option is treated as a cantrip).</summary>
        private static void CastAt(Encounter encounter, Combatant caster, string spellId, float x, float z, int actions = 0)
        {
            var spell = Registry.Get<SpellData>(spellId);
            var option = new SpellCastOption(SpellSourceKind.Cantrip, spell, System.Math.Max(1, spell.Rank)) { Dc = 17 };
            SpellResolver.Cast(encounter, caster, option, actions > 0 ? actions : spell.CastActions.First(), ActionTarget.At(new Crpg.Game.Movement.GroundPoint(x, z)));
        }

        [Test]
        public void MudPit_MakesWalkingThroughItCostDouble_ButNotForFliers()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var foe = Enemy(0, 40);
            var encounter = StartWithFirstActing(dice, null, vance, foe);
            CastAt(encounter, vance, "spell.mud-pit", 0, 20);

            var to = new Crpg.Game.Movement.GroundPoint(0, 10);
            var feet = StrideAction.PathFeet(encounter, foe, to);
            Assert.AreEqual(30f + 25f, feet, 1.5f, "25 of the 30 feet are inside the 15-foot burst (z 35 down to 10)");
            foe.Creature.FlySpeed = 30;
            Assert.AreEqual(30f, StrideAction.PathFeet(encounter, foe, to), 0.5f);
        }

        [Test]
        public void Grease_KnocksDownThoseInItWhenCast()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var foe = Enemy(0, 20);
            var encounter = StartWithFirstActing(dice, null, vance, foe);

            dice.Enqueue(2); // Reflex +10 + 2 = 12 vs 17: failure
            CastAt(encounter, vance, "spell.grease", 0, 20);

            Assert.IsTrue(foe.Creature.Conditions.Has(ConditionCatalog.Prone));
            Assert.AreEqual(1, encounter.Zones.Count);
        }

        [Test]
        public void Mist_ConcealsThoseInside_AndDarknessHidesThemFromNormalEyes()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var foe = Enemy(0, 40);
            var encounter = StartWithFirstActing(dice, null, vance, foe);
            CastAt(encounter, vance, "spell.mist", 0, 40);
            Assert.AreEqual(5, Crpg.Game.Combat.Spells.SpellZones.TargetingDc(encounter, vance, foe));

            encounter.Zones.Clear();
            CastAt(encounter, vance, "spell.darkness", 0, 40);
            vance.Vision = Crpg.Game.Exploration.Vision.Normal;
            Assert.AreEqual(11, Crpg.Game.Combat.Spells.SpellZones.TargetingDc(encounter, vance, foe));
            vance.Vision = Crpg.Game.Exploration.Vision.Darkvision;
            Assert.AreEqual(0, Crpg.Game.Combat.Spells.SpellZones.TargetingDc(encounter, vance, foe));
        }

        // ---- summoning ----

        [Test]
        public void SummonCandidates_FollowTheRankLevelTable()
        {
            var summon = Registry.Get<SpellData>("spell.summon-animal").Effect.Summon;
            Assert.IsTrue(Crpg.Game.Combat.Ai.Minions.Candidates(Registry, summon, 1).All(c => c.Level <= -1 && c.Traits.Contains("trait.animal")));
            Assert.IsTrue(Crpg.Game.Combat.Ai.Minions.Candidates(Registry, summon, 2).Any(c => c.Level == 1), "rank 2 reaches level 1");
            Assert.AreEqual(15, Crpg.Game.Combat.Ai.Minions.MaxLevel(10));
            var undead = Registry.Get<SpellData>("spell.summon-undead").Effect.Summon;
            Assert.AreEqual("creature.bone-sentry", Crpg.Game.Combat.Ai.Minions.Candidates(Registry, undead, 1).First().Id);
        }

        [Test]
        public void SummonAnimal_CallsAnAllyThatActsAtOnce_AndAgainOnSustain_ThenVanishesWhenTheSpellEnds()
        {
            var vance = Party("build.vance", 0, 0);
            var foe = Enemy(0, 30);
            var encounter = new Encounter(new[] { vance, foe }, new FakeTerrain(), new RandomDiceRoller(7)) { Registry = Registry };
            encounter.Start("test");
            if (encounter.Active != vance)
            {
                encounter.EndTurn();
            }

            Assume.That(encounter.Active, Is.EqualTo(vance));
            var joined = 0;
            encounter.CombatantJoined += c => joined++;
            CastAt(encounter, vance, "spell.summon-animal", 0, 10);

            var minion = encounter.Combatants.Single(c => c.SummonedBy == vance);
            Assert.AreEqual(1, joined);
            Assert.AreEqual(CombatSide.Allies, minion.Side);
            Assert.AreEqual(vance, encounter.Active, "still the caster's turn");
            Assert.Less(Crpg.Game.Movement.GroundPoint.Distance(minion.Position, foe.Position), 25f, "it moved toward the foe");
            Assert.IsFalse(encounter.Order.Contains(minion), "no turn of its own");

            var sustain = SustainSpellAction.For(vance).Single();
            var before = minion.Position;
            Assert.IsNotNull(encounter.Perform(sustain, ActionTarget.None));
            Assert.IsTrue(foe.Creature.HitPoints < foe.Creature.MaxHitPoints || minion.Position.Z != before.Z || minion.Creature.Turn.ActionsRemaining == 0, "it acted again");

            CombatEffects.Remove(vance, minion.SummonHolder);
            encounter.Perform(CombatActions.Stride, ActionTarget.At(new Crpg.Game.Movement.GroundPoint(-5, 0)));
            Assert.IsTrue(minion.IsBanished);
        }

        // ---- counteracting and other combat spells ----

        [Test]
        public void Counteract_RankLimitsFollowTheDegree()
        {
            Assert.IsTrue(Counteract.Succeeds(Crpg.Rules.Checks.DegreeOfSuccess.CriticalSuccess, 1, 4));
            Assert.IsFalse(Counteract.Succeeds(Crpg.Rules.Checks.DegreeOfSuccess.CriticalSuccess, 1, 5));
            Assert.IsTrue(Counteract.Succeeds(Crpg.Rules.Checks.DegreeOfSuccess.Success, 1, 2));
            Assert.IsFalse(Counteract.Succeeds(Crpg.Rules.Checks.DegreeOfSuccess.Failure, 2, 2));
            Assert.IsTrue(Counteract.Succeeds(Crpg.Rules.Checks.DegreeOfSuccess.Failure, 2, 1));
            Assert.IsFalse(Counteract.Succeeds(Crpg.Rules.Checks.DegreeOfSuccess.CriticalFailure, 10, 0));
            Assert.AreEqual(15, Counteract.LevelDc(1));
            Assert.AreEqual(40, Counteract.LevelDc(20));
            Assert.AreEqual(1, Counteract.RankOfLevel(1));
            Assert.AreEqual(10, Counteract.RankOfLevel(20));
        }

        [Test]
        public void SoundBody_CounteractsSickened()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var fighter = Party(Fighter, 5, 0);
            var foe = Enemy(0, 30);
            var encounter = StartWithFirstActing(dice, null, vance, fighter, foe);
            fighter.Creature.Conditions.SetValue(ConditionCatalog.Sickened, 1);

            dice.Enqueue(20);
            Affect(encounter, vance, "spell.sound-body", fighter);
            Assert.AreEqual(0, fighter.Creature.Conditions.ValueOf(ConditionCatalog.Sickened));
        }

        [Test]
        public void DispelMagic_EndsAFoesSpellOnAFoe()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var foe = Enemy(0, 30);
            var encounter = StartWithFirstActing(dice, null, vance, foe);
            Affect(encounter, foe, "spell.blur", foe);
            Assume.That(Encounter.TargetConcealmentDc(vance, foe), Is.EqualTo(5));

            dice.Enqueue(20);
            Affect(encounter, vance, "spell.dispel-magic", foe);
            Assert.AreEqual(0, Encounter.TargetConcealmentDc(vance, foe));
        }

        [Test]
        public void JealousHex_HitsTheHighestAttribute_UntilASaveAtTheCastersTurn()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var foe = Enemy(0, 30);
            var encounter = StartWithFirstActing(dice, null, vance, foe);
            var condition = SpellWards.ConditionForHighestAttribute(foe.Creature);

            dice.Enqueue(1); // critical failure
            Affect(encounter, vance, "spell.jealous-hex", foe);
            Assert.AreEqual(2, foe.Creature.Conditions.ValueOf(condition));

            dice.Enqueue(20);
            SpellWards.StartOfTurn(encounter, vance);
            Assert.AreEqual(0, foe.Creature.Conditions.ValueOf(condition));
        }

        [Test]
        public void SpiritLink_MovesHitPointsFromTheCaster()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var fighter = Party(Fighter, 5, 0);
            var encounter = StartWithFirstActing(dice, null, vance, fighter, Enemy(0, 60));
            fighter.Creature.TakeDamage(Crpg.Rules.Damage.DamageRollResult.Flat(5, "slashing"));
            var vanceBefore = vance.Creature.HitPoints;
            var fighterBefore = fighter.Creature.HitPoints;

            Affect(encounter, vance, "spell.spirit-link", fighter);
            Assert.AreEqual(fighterBefore + 2, fighter.Creature.HitPoints);
            Assert.AreEqual(vanceBefore - 2, vance.Creature.HitPoints);

            SpellWards.StartOfTurn(encounter, vance);
            Assert.AreEqual(fighterBefore + 4, fighter.Creature.HitPoints, "again at the caster's turn");
        }

        [Test]
        public void TelekineticManeuver_TripsAStandingFoe()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var foe = Enemy(0, 30);
            var encounter = StartWithFirstActing(dice, null, vance, foe);

            dice.Enqueue(20, 3); // critical success, then the 1d6 fall
            Affect(encounter, vance, "spell.telekinetic-maneuver", foe);
            Assert.IsTrue(foe.Creature.Conditions.Has(ConditionCatalog.Prone));
        }

        [Test]
        public void HealersBlessing_AndAngelicHalo_AddToHeal()
        {
            var dice = new ScriptedDiceRoller();
            var vance = Party("build.vance", 0, 0);
            var fighter = Party(Fighter, 5, 0);
            var encounter = StartWithFirstActing(dice, null, vance, fighter, Enemy(0, 60));
            var heal = Registry.Get<SpellData>(SpellWards.HealSpellId);

            Affect(encounter, vance, "spell.healers-blessing", fighter);
            Assert.AreEqual(2, SpellWards.ExtraHealing(encounter, heal, 1, fighter));
            Affect(encounter, vance, "spell.angelic-halo", vance);
            Assert.AreEqual(2 + 2 * 2, SpellWards.ExtraHealing(encounter, heal, 2, fighter), "halo: double heal's rank");
        }
    }
}
