using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Reactions;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Movement;
using Crpg.Game.Spells;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Creatures;
using Crpg.Rules.Damage;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// BB-7: rules content for levels 1–3. Reaction spells, Concordant Choir, Aid and Cooperative Nature, the cleric's
    /// heal and harm feats, Untrained Improvisation, the ancestry Lore feats, Combat Grab and Brutish Shove,
    /// Intimidating Prowess and Warpriest's Armor. Each rule is checked at level 1 and level 20.
    /// </summary>
    public class RulesContentBB7Tests
    {
        private const string Fighter = "build.quickstart-fighter";
        private const string Cleric = "build.quickstart-cleric";
        private const string Wren = "build.wren-ashby";
        private const string Heal = "spell.heal";
        private const string Harm = "spell.harm";
        private const string Intimidation = "skill.intimidation";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static BuildData BuildAt(string buildId, int level)
        {
            var build = Registry.Get<BuildData>(buildId).Clone();
            build.Level = level;
            return build;
        }

        private static Combatant PartyAtLevel(string buildId, int level, float x, float z, System.Action<BuildData> change = null)
        {
            var build = BuildAt(buildId, level);
            change?.Invoke(build);
            var combatant = CombatantFactory.FromBuild(CharacterFactory.Create(build, Registry), Registry, 0);
            combatant.Position = new GroundPoint(x, z);
            return combatant;
        }

        /// <summary>A way to cast a spell that spends nothing, at the rank given.</summary>
        private static SpellCastOption Free(string spellId, int rank) => new SpellCastOption(SpellSourceKind.Cantrip, Registry.Get<SpellData>(spellId), rank) { Dc = 20 };

        private static void GiveSpellRules(Combatant combatant, string featId) => combatant.SpellRules.AddRange(Registry.Get<FeatData>(featId).SpellRules);

        private static int FocusRank(int level) => (level + 1) / 2;

        // ---------- Counts and flags ----------

        [TestCase("feat.cooperative-nature")]
        [TestCase("feat.dwarven-lore")]
        [TestCase("feat.elven-lore")]
        [TestCase("feat.halfling-lore")]
        [TestCase("feat.healing-hands")]
        [TestCase("feat.harming-hands")]
        [TestCase("feat.sap-life")]
        [TestCase("feat.communal-healing")]
        [TestCase("feat.panic-the-dead")]
        [TestCase("feat.untrained-improvisation")]
        [TestCase("feat.combat-grab")]
        [TestCase("feat.brutish-shove")]
        [TestCase("feat.intimidating-prowess")]
        [TestCase("feat.warpriests-armor")]
        public void Feats_AreNoLongerFlagged(string id)
        {
            Assert.IsFalse(Registry.Get<FeatData>(id).NeedsEngineSupport);
        }

        [TestCase("spell.protectors-sacrifice")]
        [TestCase("spell.blood-vendetta")]
        [TestCase("spell.schadenfreude")]
        [TestCase("spell.concordant-choir")]
        public void Spells_AreNoLongerFlagged_AndHaveAnEffect(string id)
        {
            var spell = Registry.Get<SpellData>(id);
            Assert.IsFalse(spell.NeedsEngineSupport);
            Assert.IsNotNull(spell.Effect);
            Assert.IsEmpty(spell.CheckFields().ToList());
        }

        [Test]
        public void NothingASheetOrShopCarries_IsBrokenByTheNewData()
        {
            Assert.IsEmpty(TestContent.Loaded.Problems.Select(p => p.ToString()).ToList(), "the content loads with no problems");
        }

        // ---------- Untrained Improvisation ----------

        [TestCase(1, 0)]
        [TestCase(3, 1)]
        [TestCase(4, 2)]
        [TestCase(5, 4)]
        [TestCase(6, 5)]
        [TestCase(7, 7)]
        [TestCase(20, 20)]
        public void UntrainedImprovisation_BonusByLevel(int level, int expected)
        {
            Assert.AreEqual(expected, Proficiency.UntrainedImprovisationBonus(level));
        }

        [TestCase(3)]
        [TestCase(20)]
        public void UntrainedImprovisation_AddsToUntrainedSkillsOnly(int level)
        {
            var plain = CharacterFactory.Create(BuildAt(Fighter, level), Registry).Character;
            var improviser = CharacterFactory.Create(BuildAt(Fighter, level), Registry).Character;
            FeatEffects.Apply(improviser, Registry.Get<FeatData>("feat.untrained-improvisation"));

            var untrained = StandardStatistics.Skills.First(s => !s.Tags.Contains(StatTags.Lore) && plain.Proficiencies[s.ProficiencyKey] == ProficiencyRank.Untrained).Id;
            var trained = StandardStatistics.Skills.First(s => plain.Proficiencies[s.ProficiencyKey] >= ProficiencyRank.Trained).Id;
            Assert.AreEqual(plain.GetStatistic(untrained).Modifier + Proficiency.UntrainedImprovisationBonus(level), improviser.GetStatistic(untrained).Modifier);
            Assert.AreEqual(plain.GetStatistic(trained).Modifier, improviser.GetStatistic(trained).Modifier, "a trained skill is unchanged");
            Assert.AreEqual(plain.GetStatistic(StandardStatistics.Will).Modifier, improviser.GetStatistic(StandardStatistics.Will).Modifier, "saves are unchanged");
        }

        // ---------- Dwarven, Elven and Halfling Lore ----------

        [TestCase(1, ProficiencyRank.Trained)]
        [TestCase(3, ProficiencyRank.Expert)]
        [TestCase(7, ProficiencyRank.Master)]
        [TestCase(20, ProficiencyRank.Legendary)]
        public void DwarvenLore_OnTheQuickStartFighter_TrainsItsSkillsAndDwarfLore(int level, ProficiencyRank lore)
        {
            var fighter = CharacterFactory.Create(BuildAt(Fighter, level), Registry).Character;
            Assert.GreaterOrEqual(fighter.Proficiencies["skill.crafting"], ProficiencyRank.Trained);
            Assert.GreaterOrEqual(fighter.Proficiencies["skill.religion"], ProficiencyRank.Trained);
            Assert.AreEqual(lore, fighter.Proficiencies["skill.lore.dwarf"]);
        }

        [TestCase("feat.elven-lore", "skill.arcana", "skill.nature", "skill.lore.elf")]
        [TestCase("feat.halfling-lore", "skill.acrobatics", "skill.stealth", "skill.lore.halfling")]
        public void AncestryLore_TrainsTwoSkillsAndTheLore(string featId, string first, string second, string lore)
        {
            foreach (var level in new[] { 1, 20 })
            {
                var character = CharacterFactory.Create(BuildAt(Cleric, level), Registry).Character;
                FeatEffects.Apply(character, Registry.Get<FeatData>(featId));
                Assert.GreaterOrEqual(character.Proficiencies[first], ProficiencyRank.Trained);
                Assert.GreaterOrEqual(character.Proficiencies[second], ProficiencyRank.Trained);
                Assert.AreEqual(level == 1 ? ProficiencyRank.Trained : ProficiencyRank.Legendary, character.Proficiencies[lore]);
            }
        }

        // ---------- Aid and Cooperative Nature ----------

        [TestCase(DegreeOfSuccess.CriticalSuccess, ProficiencyRank.Trained, 2)]
        [TestCase(DegreeOfSuccess.CriticalSuccess, ProficiencyRank.Expert, 2)]
        [TestCase(DegreeOfSuccess.CriticalSuccess, ProficiencyRank.Master, 3)]
        [TestCase(DegreeOfSuccess.CriticalSuccess, ProficiencyRank.Legendary, 4)]
        [TestCase(DegreeOfSuccess.Success, ProficiencyRank.Legendary, 1)]
        [TestCase(DegreeOfSuccess.Failure, ProficiencyRank.Legendary, 0)]
        [TestCase(DegreeOfSuccess.CriticalFailure, ProficiencyRank.Trained, -1)]
        public void Aid_BonusByDegreeAndRank(DegreeOfSuccess degree, ProficiencyRank rank, int expected)
        {
            Assert.AreEqual(expected, AidAction.Bonus(degree, rank));
        }

        [Test]
        public void Aid_AtLevel1_CooperativeNatureTurnsANearMissIntoHelp_AndTheBonusIsUsedOnce()
        {
            var dice = new ScriptedDiceRoller();
            var wren = Party(Wren, 0, 0);
            var ally = Party(Fighter, 5, 0, 1);
            var foe = Enemy(5, 5, 2);
            var encounter = StartWithFirstActing(dice, null, wren, ally, foe);
            Assert.AreEqual(4, wren.Creature.ConstantModifiers.Single(m => m.Targets.Contains(AidAction.AidTag)).Value, "Cooperative Nature: +4 to Aid");
            Assert.IsFalse(ally.Creature.ConstantModifiers.Any(m => m.Targets.Contains(AidAction.AidTag)));

            // The lowest roll that reaches DC 15 only because of the +4.
            var attack = wren.Creature.AttackRoll(wren.HeldWeapons.First().Profile).Modifier;
            var roll = AidAction.Dc - attack - 4;
            Assert.That(roll, Is.InRange(2, 19), "the test needs a roll that isn't a natural 1 or 20");
            dice.Enqueue(roll);
            var outcome = encounter.Perform(CombatActions.Aid, ActionTarget.For(ally));

            StringAssert.Contains("+1", outcome.Summary);
            Assert.AreEqual(0, wren.Creature.Turn.ReactionsRemaining, "Aid commits the reaction");
            var aid = ally.Effects.Single(e => e.Name == "Aid");
            Assert.AreEqual(1, aid.Bonus.Value);
            Assert.IsNotNull(encounter.Perform(CombatActions.Aid, ActionTarget.For(ally), out var whyNot) == null ? whyNot : null, "no second Aid without a reaction");

            // The ally's next attack roll carries the bonus and uses it up.
            encounter.EndTurn();
            if (encounter.Active != ally)
            {
                encounter.EndTurn();
            }

            Assert.AreEqual(ally, encounter.Active);
            dice.Enqueue(2);
            encounter.Perform(new StrikeAction(ally.MeleeWeapon), ActionTarget.For(foe));
            StringAssert.Contains("Aid (", string.Join(" | ", encounter.Log.Entries.Select(e => e.ToString())), "the bonus shows in the attack's breakdown");
            Assert.IsFalse(ally.Effects.Any(e => e.Name == "Aid"), "used up by that attack");
        }

        [Test]
        public void Aid_AtLevel20_ALegendaryHelperGivesPlus4OnACritical_AndACriticalFailureHinders()
        {
            var dice = new ScriptedDiceRoller();
            var wren = PartyAtLevel(Wren, 20, 0, 0);
            var ally = PartyAtLevel(Fighter, 20, 5, 0);
            var encounter = StartWithFirstActing(dice, null, wren, ally, Enemy(5, 60, 2));
            Assert.AreEqual(ProficiencyRank.Legendary, ((Character)wren.Creature).WeaponRank(wren.HeldWeapons.First().Profile));

            dice.Enqueue(10);
            encounter.Perform(CombatActions.Aid, ActionTarget.For(ally));
            Assert.AreEqual(4, ally.Effects.Single(e => e.Name == "Aid").Bonus.Value);

            // Too far away: nothing happens, nothing is spent.
            var far = PartyAtLevel(Fighter, 20, 0, 0);
            var farAlly = PartyAtLevel(Wren, 20, 60, 0);
            var second = StartWithFirstActing(new ScriptedDiceRoller(), null, far, farAlly, Enemy(5, 90, 2));
            Assert.AreEqual("Too far away to help.", CombatActions.Aid.WhyNot(second, far, ActionTarget.For(farAlly)));
            Assert.AreEqual(-1, AidAction.Bonus(DegreeOfSuccess.CriticalFailure, ProficiencyRank.Legendary));
        }

        // ---------- Healing Hands, Harming Hands, Sap Life, Communal Healing, Panic the Dead ----------

        [Test]
        public void HealingDice_UseTheFeatsBiggerDie_OnlyForItsSpell()
        {
            var hands = Registry.Get<FeatData>("feat.healing-hands").SpellRules;
            Assert.AreEqual("3d10", SpellResolver.HealingDice(new DiceExpression(3, 8), hands).ToString());
            Assert.AreEqual("3d8", SpellResolver.HealingDice(new DiceExpression(3, 8), new List<FeatSpellRuleData>()).ToString());
            Assert.AreEqual(Heal, hands.Single().Spells.Single());
            Assert.AreEqual(Harm, Registry.Get<FeatData>("feat.harming-hands").SpellRules.Single().Spells.Single());
        }

        [TestCase(1)]
        [TestCase(20)]
        public void HealingHands_HealRollsD10s(int level)
        {
            var rank = FocusRank(level);
            var dice = new ScriptedDiceRoller();
            var cleric = PartyAtLevel(Cleric, level, 0, 0);
            var patient = PartyAtLevel(Fighter, level, 5, 0);
            var encounter = StartWithFirstActing(dice, null, cleric, patient, Enemy(0, 90, 2));
            GiveSpellRules(cleric, "feat.healing-hands");
            patient.Creature.SetHitPoints(1);
            var missing = patient.Creature.MaxHitPoints - 1;

            // Every die shows a 10, which only a d10 can.
            dice.Enqueue(Enumerable.Repeat(10, rank).ToArray());
            SpellResolver.Cast(encounter, cleric, Free(Heal, rank), 1, ActionTarget.For(patient));

            Assert.AreEqual(1 + System.Math.Min(missing, 10 * rank), patient.Creature.HitPoints);
            Assert.AreEqual(0, dice.Remaining);
        }

        [TestCase(1)]
        [TestCase(20)]
        public void HarmingHands_AndSapLife_HarmRollsD10s_AndTheCasterRegainsTheRank(int level)
        {
            var rank = FocusRank(level);
            var dice = new ScriptedDiceRoller();
            var cleric = PartyAtLevel(Cleric, level, 0, 0);
            var foe = Enemy(0, 5, 1);
            var encounter = StartWithFirstActing(dice, null, cleric, foe);
            GiveSpellRules(cleric, "feat.harming-hands");
            GiveSpellRules(cleric, "feat.sap-life");
            cleric.Creature.SetHitPoints(1);
            var before = foe.Creature.HitPoints;

            // Fortitude +7 with a 12 fails against DC 20; then the harm dice, every one a 10.
            dice.Enqueue(12);
            dice.Enqueue(Enumerable.Repeat(10, rank).ToArray());
            SpellResolver.Cast(encounter, cleric, Free(Harm, rank), 1, ActionTarget.For(foe));

            Assert.AreEqual(System.Math.Max(0, before - (10 * rank)), foe.Creature.HitPoints, "harm deals its d10s once");
            Assert.AreEqual(1 + rank, cleric.Creature.HitPoints, "Sap Life: the spell's rank in HP");
            Assert.AreEqual(0, dice.Remaining);
        }

        [Test]
        public void SapLife_GivesNothing_WhenNoLivingCreatureWasDamaged()
        {
            var dice = new ScriptedDiceRoller();
            var cleric = Party(Cleric, 0, 0);
            var foe = Enemy(0, 5, 1);
            var encounter = StartWithFirstActing(dice, null, cleric, foe);
            GiveSpellRules(cleric, "feat.sap-life");
            cleric.Creature.SetHitPoints(1);

            dice.Enqueue(20, 4); // a natural 20 on the save: critical success, no damage
            SpellResolver.Cast(encounter, cleric, Free(Harm, 1), 1, ActionTarget.For(foe));

            Assert.AreEqual(1, cleric.Creature.HitPoints);
        }

        [TestCase(1)]
        [TestCase(20)]
        public void CommunalHealing_ASecondLivingAllyRegainsTheRank_OnlyForASingleTargetHeal(int level)
        {
            var rank = FocusRank(level);
            var dice = new ScriptedDiceRoller();
            var cleric = PartyAtLevel(Cleric, level, 0, 0);
            var patient = PartyAtLevel(Fighter, level, 5, 0);
            var encounter = StartWithFirstActing(dice, null, cleric, patient, Enemy(0, 90, 2));
            GiveSpellRules(cleric, "feat.communal-healing");
            patient.Creature.SetHitPoints(1);
            cleric.Creature.SetHitPoints(1);

            dice.Enqueue(Enumerable.Repeat(1, rank).ToArray());
            SpellResolver.Cast(encounter, cleric, Free(Heal, rank), 2, ActionTarget.For(patient));
            Assert.AreEqual(System.Math.Min(cleric.Creature.MaxHitPoints, 1 + rank), cleric.Creature.HitPoints, "the cleric is the other wounded ally in range");

            // The 3-action burst heals everyone itself, so nobody gets the extra.
            patient.Creature.SetHitPoints(1);
            cleric.Creature.SetHitPoints(1);
            dice.Enqueue(Enumerable.Repeat(1, rank).ToArray());
            SpellResolver.Cast(encounter, cleric, Free(Heal, rank), 3, ActionTarget.None);
            Assert.AreEqual(System.Math.Min(cleric.Creature.MaxHitPoints, 1 + rank), cleric.Creature.HitPoints);
        }

        [TestCase(1)]
        [TestCase(20)]
        public void PanicTheDead_UndeadThatFailTheSaveAreFrightened_AndFleeOnACriticalFailure(int level)
        {
            var rank = FocusRank(level);
            var dice = new ScriptedDiceRoller();
            var cleric = PartyAtLevel(Cleric, level, 0, 0);
            var failing = Enemy(0, 5, 1);
            var critFailing = Enemy(5, 0, 2);
            var saving = Enemy(-5, 0, 3);
            foreach (var undead in new[] { failing, critFailing, saving })
            {
                undead.Creature.HarmedByVitality = true;
                undead.Creature.SetHitPoints(undead.Creature.MaxHitPoints);
            }

            var encounter = StartWithFirstActing(dice, null, cleric, failing, critFailing, saving);
            GiveSpellRules(cleric, "feat.panic-the-dead");

            // Heal against undead is a basic Fortitude save (+7 against DC 20): 12 fails, 2 critically fails, 13 succeeds.
            // Damage dice are all 1s so nobody is destroyed at rank 1.
            Cast(12);
            void Cast(int save)
            {
                dice.Enqueue(save);
                dice.Enqueue(Enumerable.Repeat(1, rank).ToArray());
            }

            SpellResolver.Cast(encounter, cleric, Free(Heal, rank), 1, ActionTarget.For(failing));
            Assert.AreEqual(1, failing.Creature.Conditions.ValueOf(ConditionCatalog.Frightened));
            Assert.IsFalse(failing.Creature.Conditions.Has("condition.fleeing"));

            Cast(2);
            SpellResolver.Cast(encounter, cleric, Free(Heal, rank), 1, ActionTarget.For(critFailing));
            if (!critFailing.Creature.IsDead)
            {
                Assert.AreEqual(1, critFailing.Creature.Conditions.ValueOf(ConditionCatalog.Frightened));
                Assert.IsTrue(critFailing.Creature.Conditions.Has("condition.fleeing"), "fleeing until the cleric's next turn");
            }

            Cast(13);
            SpellResolver.Cast(encounter, cleric, Free(Heal, rank), 1, ActionTarget.For(saving));
            Assert.AreEqual(0, saving.Creature.Conditions.ValueOf(ConditionCatalog.Frightened), "a successful save: no fear");
        }

        // ---------- Concordant Choir ----------

        [TestCase(1, "1d4", "2d4")]
        [TestCase(2, "2d4", "4d4")]
        [TestCase(10, "10d4", "20d4")]
        public void ConcordantChoir_DiceAndShapeByActions(int rank, string oneAction, string moreActions)
        {
            var spell = Registry.Get<SpellData>("spell.concordant-choir");
            var one = SpellNumbers.For(spell, rank, 1);
            var two = SpellNumbers.For(spell, rank, 2);
            var three = SpellNumbers.For(spell, rank, 3);

            Assert.AreEqual(oneAction, one.Damage.Single().Dice.ToString());
            Assert.IsNull(one.Area, "one target");
            Assert.AreEqual(30, one.RangeFeet);
            Assert.AreEqual(moreActions, two.Damage.Single().Dice.ToString());
            Assert.AreEqual("burst", two.Area.Shape);
            Assert.AreEqual(10, two.Area.SizeFeet);
            Assert.AreEqual(moreActions, three.Damage.Single().Dice.ToString());
            Assert.AreEqual("emanation", three.Area.Shape);
            Assert.AreEqual(30, three.Area.SizeFeet);
            Assert.AreEqual("sonic", one.Damage.Single().Type);
            Assert.AreEqual("basic fortitude", three.Defense);
        }

        [Test]
        public void ConcordantChoir_ThreeActions_HitsEveryoneAroundTheCasterButNotTheCaster()
        {
            var dice = new ScriptedDiceRoller();
            var cleric = Party(Cleric, 0, 0);
            var ally = Party(Fighter, 10, 0, 1);
            var foe = Enemy(0, 20, 2);
            var farFoe = Enemy(0, 60, 3);
            var encounter = StartWithFirstActing(dice, null, cleric, ally, foe, farFoe);
            cleric.DisabledReactions.Add("reaction.spell:spell.protectors-sacrifice"); // so the cleric's HP only shows the spell
            var clericBefore = cleric.Creature.HitPoints;
            var allyBefore = ally.Creature.HitPoints;
            var foeBefore = foe.Creature.HitPoints;

            // Saves first as each creature is resolved, damage (2d4 = 3 + 3) rolled once with the first.
            dice.Enqueue(2, 3, 3, 2);
            SpellResolver.Cast(encounter, cleric, Free("spell.concordant-choir", 1), 3, ActionTarget.None);

            Assert.AreEqual(clericBefore, cleric.Creature.HitPoints);
            Assert.Less(ally.Creature.HitPoints, allyBefore, "allies in the emanation are hit too");
            Assert.Less(foe.Creature.HitPoints, foeBefore);
            Assert.AreEqual(farFoe.Creature.MaxHitPoints, farFoe.Creature.HitPoints, "outside 30 feet");
        }

        // ---------- Reaction spells ----------

        [TestCase(1, 3)]
        [TestCase(3, 6)]
        [TestCase(20, 30)]
        public void ProtectorsSacrifice_MovesThreePerRankFromTheAllyToTheCaster(int level, int moved)
        {
            var dice = new ScriptedDiceRoller();
            var cleric = PartyAtLevel(Cleric, level, 0, 0);
            var ally = PartyAtLevel(Fighter, level, 10, 0);
            var foe = Enemy(10, 5, 2);
            var encounter = StartWithFirstActing(dice, null, cleric, ally, foe);
            var reaction = CombatReactions.For(cleric).OfType<SpellReaction>().Single();
            Assert.AreEqual("reaction.spell:spell.protectors-sacrifice", reaction.Id);
            var clericBefore = cleric.Creature.HitPoints;
            var focusBefore = cleric.Caster.Focus.Current;

            var incoming = moved + 4;
            var trigger = encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Damage, foe, ally) { Damage = DamageRollResult.Flat(incoming, DamageTypes.Slashing) });

            Assert.AreEqual(4, trigger.Damage.Total, "the ally takes the rest");
            Assert.AreEqual(clericBefore - moved, cleric.Creature.HitPoints);
            Assert.AreEqual(focusBefore - 1, cleric.Caster.Focus.Current, "a Focus Point");
            Assert.AreEqual(0, cleric.Creature.Turn.ReactionsRemaining);
            Assert.IsEmpty(CombatReactions.For(cleric).OfType<SpellReaction>().ToList(), "no Focus Point left, so it isn't on offer");
        }

        [Test]
        public void ProtectorsSacrifice_AnswersARealStrike_ButNotASmallHit_NorAnEnemysPain_NorWhenSwitchedOff()
        {
            var dice = new ScriptedDiceRoller();
            var cleric = Party(Cleric, 0, 0);
            var ally = Party(Fighter, 10, 0, 1);
            var foe = Enemy(10, 5, 2);
            var encounter = StartWithFirstActing(dice, null, foe, cleric, ally);
            var clericBefore = cleric.Creature.HitPoints;
            var allyBefore = ally.Creature.HitPoints;

            // Small or misdirected damage: nothing.
            Assert.AreEqual(2, encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Damage, foe, ally) { Damage = DamageRollResult.Flat(2, DamageTypes.Fire) }).Damage.Total);
            Assert.AreEqual(9, encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Damage, ally, foe) { Damage = DamageRollResult.Flat(9, DamageTypes.Fire) }).Damage.Total);
            cleric.DisabledReactions.Add("reaction.spell:spell.protectors-sacrifice");
            Assert.AreEqual(9, encounter.RaiseReactions(new ReactionTrigger(ReactionTriggerKind.Damage, foe, ally) { Damage = DamageRollResult.Flat(9, DamageTypes.Fire) }).Damage.Total);
            cleric.DisabledReactions.Clear();
            Assert.AreEqual(clericBefore, cleric.Creature.HitPoints);

            // The cutthroat's shortsword just hits (no critical): 1d6 (6) + 2 = 8 piercing, of which the cleric takes 3.
            var roll = ally.Creature.ArmorClass().Dc - foe.Creature.AttackRoll(foe.MeleeWeapon.Profile).Modifier;
            Assert.That(roll, Is.InRange(2, 19));
            dice.Enqueue(roll, 6);
            encounter.Perform(new StrikeAction(foe.MeleeWeapon), ActionTarget.For(ally));

            Assert.AreEqual(clericBefore - 3, cleric.Creature.HitPoints);
            Assert.AreEqual(allyBefore - 5, ally.Creature.HitPoints);
        }

        [TestCase(2, DegreeOfSuccess.Failure, "2d6", 1)]
        [TestCase(2, DegreeOfSuccess.Success, "1d6", 0)]
        [TestCase(2, DegreeOfSuccess.CriticalFailure, "4d6", 1)]
        [TestCase(2, DegreeOfSuccess.CriticalSuccess, null, 0)]
        [TestCase(10, DegreeOfSuccess.Failure, "10d6", 1)]
        [TestCase(10, DegreeOfSuccess.Success, "5d6", 0)]
        public void BloodVendetta_BleedAndWeaknessBySave(int rank, DegreeOfSuccess save, string bleed, int weakness)
        {
            var dice = new ScriptedDiceRoller();
            var caster = Party(Cleric, 0, 0);
            var foe = Enemy(0, 5, 1);
            var encounter = StartWithFirstActing(dice, null, foe, caster);
            var option = Free("spell.blood-vendetta", rank);
            option.ForcedDegree = save;
            var reaction = new SpellReaction(option);

            var cut = new ReactionTrigger(ReactionTriggerKind.DamagedBy, foe, caster) { Damage = DamageRollResult.Flat(5, DamageTypes.Slashing) };
            var bruise = new ReactionTrigger(ReactionTriggerKind.DamagedBy, foe, caster) { Damage = DamageRollResult.Flat(5, DamageTypes.Bludgeoning) };
            Assert.IsTrue(reaction.CanReact(encounter, caster, cut));
            Assert.IsFalse(reaction.CanReact(encounter, caster, bruise), "only piercing or slashing");
            Assert.IsFalse(reaction.CanReact(encounter, caster, new ReactionTrigger(ReactionTriggerKind.DamagedBy, foe, foe) { Damage = cut.Damage }), "only the one who was hurt");

            dice.Enqueue(10); // the Will save's die (its degree is set by the test)
            reaction.React(encounter, caster, cut);

            var persistent = foe.Creature.Conditions.PersistentDamage.SingleOrDefault();
            Assert.AreEqual(bleed, persistent?.PersistentDamage.ToString());
            if (bleed != null)
            {
                Assert.AreEqual(DamageTypes.Bleed, persistent.DamageType);
            }

            Assert.AreEqual(weakness, foe.Creature.Defenses.WeaknessTo(DamageTypes.Piercing));
            Assert.AreEqual(weakness, foe.Creature.Defenses.WeaknessTo(DamageTypes.Slashing), "both weaknesses stay");
        }

        [TestCase(DegreeOfSuccess.Success, 0, 0, -1)]
        [TestCase(DegreeOfSuccess.Failure, 1, 0, 0)]
        [TestCase(DegreeOfSuccess.CriticalFailure, 2, 1, 0)]
        [TestCase(DegreeOfSuccess.CriticalSuccess, 0, 0, 0)]
        public void Schadenfreude_BySave(DegreeOfSuccess save, int stupefied, int stunned, int willPenalty)
        {
            foreach (var rank in new[] { 1, 10 })
            {
                var dice = new ScriptedDiceRoller();
                var caster = Party(Cleric, 0, 0);
                var foe = Enemy(0, 20, 1);
                var encounter = StartWithFirstActing(dice, null, foe, caster);
                var option = Free("spell.schadenfreude", rank);
                option.ForcedDegree = save;
                var reaction = new SpellReaction(option);
                var will = foe.Creature.GetStatistic(StandardStatistics.Will).Modifier;

                var trigger = new ReactionTrigger(ReactionTriggerKind.CriticalFailedSave, foe, caster);
                Assert.IsTrue(reaction.CanReact(encounter, caster, trigger));
                dice.Enqueue(10);
                reaction.React(encounter, caster, trigger);

                Assert.AreEqual(stupefied, foe.Creature.Conditions.ValueOf(ConditionCatalog.Stupefied));
                Assert.AreEqual(stunned, foe.Creature.Conditions.ValueOf(ConditionCatalog.Stunned));
                if (stupefied == 0)
                {
                    Assert.AreEqual(will + willPenalty, foe.Creature.GetStatistic(StandardStatistics.Will).Modifier);
                }
            }
        }

        [Test]
        public void Schadenfreude_IsSetOff_ByACriticallyFailedSaveAgainstAFoesSpell()
        {
            var dice = new ScriptedDiceRoller();
            var cleric = Party(Cleric, 0, 0);
            var foe = Enemy(0, 20, 1);
            var encounter = StartWithFirstActing(dice, null, foe, cleric);
            var plan = cleric.Caster.NextPreparation.Clone();
            plan.Slots[0] = "spell.schadenfreude";
            Assert.IsEmpty(cleric.Caster.PrepareDaily(plan).ToList());
            Assert.IsTrue(CombatReactions.For(cleric).OfType<SpellReaction>().Any(r => r.Id == "reaction.spell:spell.schadenfreude"));

            // The cleric rolls a natural 1 against the foe's Fear; then the foe's Will save against Schadenfreude fails.
            dice.Enqueue(1, 2);
            var fear = new SpellCastOption(SpellSourceKind.Cantrip, Registry.Get<SpellData>("spell.fear"), 1) { Dc = 30 };
            SpellResolver.Affect(encounter, foe, fear, new[] { cleric }, "test");

            Assert.Greater(foe.Creature.Conditions.ValueOf(ConditionCatalog.Stupefied), 0);
            Assert.IsFalse(CombatReactions.For(cleric).OfType<SpellReaction>().Any(r => r.Id == "reaction.spell:spell.schadenfreude"), "the slot is spent");
        }

        // ---------- Combat Grab and Brutish Shove ----------

        private static Combatant FighterWith(int level, string featId, string weapon, bool shield)
        {
            var fighter = PartyAtLevel(Fighter, level, 0, 0, build =>
            {
                build.Weapons = new List<string> { weapon };
                if (!shield)
                {
                    build.Shield = null;
                }

                build.Feats.Add(featId);
            });
            return fighter;
        }

        [TestCase(2)]
        [TestCase(20)]
        public void CombatGrab_APressStrikeWithAFreeHand_GrabsOnAHit(int level)
        {
            var dice = new ScriptedDiceRoller();
            var fighter = FighterWith(level, "feat.combat-grab", "item.longsword", shield: false);
            var foe = Enemy(0, 5, 1);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            var grab = CombatActions.For(fighter).OfType<FeatDataStrikeAction>().Single();
            Assert.AreEqual("Combat Grab", grab.Name);
            Assert.AreEqual("action.combat-grab:item.longsword", grab.Id);
            Assert.AreEqual("Press: only after an attack this turn.", grab.WhyNot(encounter, fighter, ActionTarget.For(foe)));

            fighter.Creature.Turn.RecordAttack();    // an earlier attack this turn
            Assert.IsNull(grab.WhyNot(encounter, fighter, ActionTarget.For(foe)));
            var actionsBefore = fighter.Creature.Turn.ActionsRemaining;
            dice.Enqueue(19, 1, 1, 1, 1, 1, 1);      // the press Strike hits; low damage dice
            encounter.Perform(grab, ActionTarget.For(foe));

            Assert.AreEqual(actionsBefore - 1, fighter.Creature.Turn.ActionsRemaining, "one action");
            Assert.Less(foe.Creature.HitPoints, foe.Creature.MaxHitPoints);
            if (!foe.Creature.IsDead)
            {
                Assert.IsTrue(foe.Creature.Conditions.Has(ConditionCatalog.Grabbed));
                Assert.IsTrue(Grapples.IsHeldBy(foe, fighter));
            }
        }

        [Test]
        public void CombatGrab_NeedsAFreeHand_AndAMissGrabsNothing()
        {
            var dice = new ScriptedDiceRoller();
            var shielded = FighterWith(2, "feat.combat-grab", "item.longsword", shield: true);
            var foe = Enemy(0, 5, 1);
            var encounter = StartWithFirstActing(dice, null, shielded, foe);
            shielded.Creature.Turn.RecordAttack();
            var grab = CombatActions.For(shielded).OfType<FeatDataStrikeAction>().Single();
            Assert.AreEqual("Needs a free hand.", grab.WhyNot(encounter, shielded, ActionTarget.For(foe)));

            var free = FighterWith(2, "feat.combat-grab", "item.longsword", shield: false);
            var second = StartWithFirstActing(dice, null, free, foe);
            free.Creature.Turn.RecordAttack();
            dice.Enqueue(2);
            second.Perform(CombatActions.For(free).OfType<FeatDataStrikeAction>().Single(), ActionTarget.For(foe));
            Assert.IsFalse(foe.Creature.Conditions.Has(ConditionCatalog.Grabbed));
        }

        [TestCase(2)]
        [TestCase(20)]
        public void BrutishShove_ATwoHandedPressStrike_ShovesAndUnbalancesOnAHit(int level)
        {
            var dice = new ScriptedDiceRoller();
            var fighter = FighterWith(level, "feat.brutish-shove", "item.greatsword", shield: false);
            var foe = Enemy(0, 5, 1);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            var shove = CombatActions.For(fighter).OfType<FeatDataStrikeAction>().Single();
            fighter.Creature.Turn.RecordAttack();
            foe.Creature.SetHitPoints(foe.Creature.MaxHitPoints);

            // A failure (not a critical failure): the target is off-guard to the end of the fighter's turn, nothing else.
            var attack = fighter.Creature.AttackRoll(fighter.MeleeWeapon.Profile).Modifier;
            var ac = foe.Creature.ArmorClass().Dc;
            var missBy = ac - attack + 5 - 1;        // with the second attack's −5, one short of the AC
            if (missBy >= 2 && missBy <= 19)
            {
                dice.Enqueue(missBy);
                encounter.Perform(shove, ActionTarget.For(foe));
                Assert.IsTrue(foe.Effects.Any(e => e.Kind == CombatEffectKind.OffGuard && e.Name == "Brutish Shove"));
                Assert.AreEqual(5f, foe.Position.Z, 0.01f, "not moved by a miss");
                encounter.EndTurn();
                Assert.IsFalse(foe.Effects.Any(e => e.Name == "Brutish Shove"), "it ends with the fighter's turn");
                return;
            }

            // At level 20 the fighter can't merely fail against this foe: a hit shoves it 5 feet (10 on a critical).
            dice.Enqueue(Enumerable.Repeat(1, 12).Prepend(10).ToArray());
            encounter.Perform(shove, ActionTarget.For(foe));
            if (!foe.Creature.IsDead)
            {
                Assert.Greater(foe.Position.Z, 5f);
            }
        }

        [Test]
        public void BrutishShove_OnAHit_PushesFiveFeet_AndNeedsATwoHandedWeapon()
        {
            var dice = new ScriptedDiceRoller();
            var fighter = FighterWith(2, "feat.brutish-shove", "item.greatsword", shield: false);
            var foe = Enemy(0, 5, 1);
            var encounter = StartWithFirstActing(dice, null, fighter, foe);
            foe.Creature.SetHitPoints(foe.Creature.MaxHitPoints);
            fighter.Creature.Turn.RecordAttack();

            // The lowest roll that hits with the −5: a hit, not a critical. A greatsword's 1d12 shows a 1.
            var roll = foe.Creature.ArmorClass().Dc - fighter.Creature.AttackRoll(fighter.MeleeWeapon.Profile).Modifier + 5;
            Assert.That(roll, Is.InRange(2, 19));
            dice.Enqueue(roll, 1);
            encounter.Perform(CombatActions.For(fighter).OfType<FeatDataStrikeAction>().Single(), ActionTarget.For(foe));

            Assert.IsFalse(foe.Creature.IsDead);
            Assert.AreEqual(10f, foe.Position.Z, 0.01f, "Shoved 5 feet straight back");
            Assert.IsTrue(foe.Effects.Any(e => e.Kind == CombatEffectKind.OffGuard && e.Name == "Brutish Shove"));
            Assert.IsNotNull(fighter.PendingStride, "the fighter may follow");

            // With a one-handed sword the feat's Strike isn't offered at all.
            var swordsman = FighterWith(2, "feat.brutish-shove", "item.longsword", shield: false);
            Assert.IsEmpty(CombatActions.For(swordsman).OfType<FeatDataStrikeAction>().ToList());
        }

        // ---------- Intimidating Prowess and Warpriest's Armor ----------

        [Test]
        public void IntimidatingProwess_PlusOne_OrPlusTwoWithStrengthFiveAndMasterIntimidation()
        {
            var feat = Registry.Get<FeatData>("feat.intimidating-prowess");
            var novice = CharacterFactory.Create(BuildAt(Fighter, 1), Registry).Character;
            var before = novice.GetStatistic(Intimidation).Modifier;
            FeatEffects.Apply(novice, feat);
            Assert.AreEqual(before + 1, novice.GetStatistic(Intimidation).Modifier);

            var veteran = CharacterFactory.Create(BuildAt(Fighter, 20), Registry).Character;
            veteran.Proficiencies.RaiseTo(Intimidation, ProficiencyRank.Master);
            while (veteran.Attributes[CoreAttribute.Strength] < 5)
            {
                veteran.Attributes.Boost(CoreAttribute.Strength);
            }

            var veteranBefore = veteran.GetStatistic(Intimidation).Modifier;
            FeatEffects.Apply(veteran, feat);
            Assert.AreEqual(veteranBefore + 2, veteran.GetStatistic(Intimidation).Modifier, "circumstance bonuses don't stack: the +2 replaces the +1");

            // Master without the Strength (or the other way round) stays at +1.
            var strongOnly = CharacterFactory.Create(BuildAt(Fighter, 20), Registry).Character;
            while (strongOnly.Attributes[CoreAttribute.Strength] < 5)
            {
                strongOnly.Attributes.Boost(CoreAttribute.Strength);
            }

            var strongBefore = strongOnly.GetStatistic(Intimidation).Modifier;
            FeatEffects.Apply(strongOnly, feat);
            Assert.AreEqual(strongBefore + 1, strongOnly.GetStatistic(Intimidation).Modifier);
        }

        [TestCase(2, ProficiencyRank.Trained)]
        [TestCase(12, ProficiencyRank.Trained)]
        [TestCase(13, ProficiencyRank.Expert)]
        [TestCase(20, ProficiencyRank.Expert)]
        public void WarpriestsArmor_HeavyArmorFollowsMediumArmor(int level, ProficiencyRank expected)
        {
            var character = CharacterFactory.Create(BuildAt(Cleric, level), Registry).Character;
            Assert.AreEqual(ProficiencyRank.Untrained, character.Proficiencies[ProficiencyKeys.HeavyArmor]);
            FeatEffects.Apply(character, Registry.Get<FeatData>("feat.warpriests-armor"));
            Assert.AreEqual(expected, character.Proficiencies[ProficiencyKeys.HeavyArmor]);
        }
    }
}
