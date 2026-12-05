using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Inventory;
using Crpg.Game.Movement;
using Crpg.Game.Party;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Dice;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>4-11 group 6: alchemical bombs, elixirs and mutagens, ammunition, and worn items' constant bonuses.</summary>
    public class ItemEffectTests
    {
        private const string AlchemistsFire = "item.alchemists-fire-lesser";
        private const string FrostVial = "item.frost-vial-lesser";
        private const string GhostCharge = "item.ghost-charge-lesser";
        private const string Juggernaut = "item.juggernaut-mutagen-lesser";
        private const string Quicksilver = "item.quicksilver-mutagen-lesser";
        private const string Cheetah = "item.cheetahs-elixir-lesser";
        private const string Arrows = "item.arrows";
        private const string HealersGloves = "item.healers-gloves";
        private const string ExpandedToolkit = "item.healers-toolkit-expanded";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static ConsumableData Item(string id) => Registry.Get<ConsumableData>(id);

        /// <summary>The hero holding <paramref name="count"/> of a bomb, 30 ft from a cutthroat.</summary>
        private static (Encounter Encounter, ScriptedDiceRoller Dice, Combatant Thrower, Combatant Foe) BombFight(string bombId, int count = 1, string[] feats = null, Combatant neighbor = null)
        {
            var build = Registry.Get<BuildData>("build.hero").Clone();
            build.Feats.AddRange(feats ?? new string[0]);
            var thrower = CombatantFactory.FromBuild(CharacterFactory.Create(build, Registry), Registry, 0);
            thrower.Position = new GroundPoint(0, 0);
            thrower.Pack.Add(Item(bombId), count);
            var foe = Enemy(0, 30, 1);
            var dice = new ScriptedDiceRoller();
            var all = neighbor == null ? new[] { thrower, foe } : new[] { thrower, foe, neighbor };
            return (StartWithFirstActing(dice, null, all), dice, thrower, foe);
        }

        private static BombStrikeAction Bomb(Combatant thrower, string bombId) =>
            CombatActions.For(thrower).OfType<BombStrikeAction>().Single(a => a.Item.Id == bombId);

        private static int AttackDie(Encounter encounter, StrikeAction strike, Combatant actor, Combatant foe, DegreeOfSuccess wanted)
        {
            var preview = strike.Preview(encounter, actor, foe);
            foreach (var die in Enumerable.Range(2, 18).Concat(new[] { 20, 1 }))
            {
                if (Check.Resolve(die, preview.Attack.Breakdown.Applied, preview.ArmorClass.Dc).Degree == wanted)
                {
                    return die;
                }
            }

            throw new System.InvalidOperationException($"No die gives {wanted}.");
        }

        private static int Lost(Combatant c) => c.Creature.MaxHitPoints - c.Creature.HitPoints;

        // ---- Bombs ----

        [Test]
        public void Bomb_TwoActions_Hit_DamagePlusSplash_PersistentDamage_SplashesNeighbors_UsesTheBomb()
        {
            var neighbor = Enemy(5, 30, 2);
            var (encounter, dice, thrower, foe) = BombFight(AlchemistsFire, neighbor: neighbor);
            var bomb = Bomb(thrower, AlchemistsFire);
            Assert.AreEqual(2, bomb.Cost(encounter, thrower, ActionTarget.For(foe)));
            Assert.AreEqual(20, bomb.Weapon.RangeIncrementFeet);

            dice.Enqueue(AttackDie(encounter, bomb, thrower, foe, DegreeOfSuccess.Success), 5);
            encounter.Perform(bomb, ActionTarget.For(foe));

            Assert.AreEqual(5 + 1, Lost(foe), "1d8 + 1 splash, no Strength");
            Assert.AreEqual(1, Lost(neighbor), "splash only");
            Assert.AreEqual("fire", foe.Creature.Conditions.PersistentDamage.Single().DamageType);
            Assert.AreEqual(0, thrower.Pack.Count(AlchemistsFire));
            Assert.AreEqual(1, thrower.Creature.Turn.ActionsRemaining);
            Assert.IsEmpty(CombatActions.For(thrower).OfType<BombStrikeAction>(), "no bombs left");
        }

        [Test]
        public void Bomb_Critical_DoublesDamageAndPersistent_NotSplash()
        {
            var (encounter, dice, thrower, foe) = BombFight(AlchemistsFire);
            var bomb = Bomb(thrower, AlchemistsFire);
            dice.Enqueue(AttackDie(encounter, bomb, thrower, foe, DegreeOfSuccess.CriticalSuccess), 5);
            encounter.Perform(bomb, ActionTarget.For(foe));

            Assert.AreEqual((5 * 2) + 1, Lost(foe));
            Assert.AreEqual(2, foe.Creature.Conditions.PersistentDamage.Single().PersistentDamage.Modifier);
        }

        [Test]
        public void Bomb_Failure_SplashesTheTargetOnly_CriticalFailureNothing()
        {
            var neighbor = Enemy(5, 30, 2);
            var (encounter, dice, thrower, foe) = BombFight(AlchemistsFire, 2, neighbor: neighbor);
            var bomb = Bomb(thrower, AlchemistsFire);

            dice.Enqueue(AttackDie(encounter, bomb, thrower, foe, DegreeOfSuccess.Failure));
            encounter.Perform(bomb, ActionTarget.For(foe));
            Assert.AreEqual(1, Lost(foe));
            Assert.AreEqual(0, Lost(neighbor));
            Assert.IsEmpty(foe.Creature.Conditions.PersistentDamage);

            thrower.Creature.Turn.StartTurn();
            dice.Enqueue(1);
            encounter.Perform(Bomb(thrower, AlchemistsFire), ActionTarget.For(foe));
            Assert.AreEqual(1, Lost(foe), "a critical failure misses entirely");
        }

        [Test]
        public void FrostVial_SlowsTheTarget_UntilTheEndOfItsNextTurn()
        {
            var (encounter, dice, thrower, foe) = BombFight(FrostVial);
            var speed = foe.Creature.Speed;
            var bomb = Bomb(thrower, FrostVial);
            dice.Enqueue(AttackDie(encounter, bomb, thrower, foe, DegreeOfSuccess.Success), 3);
            encounter.Perform(bomb, ActionTarget.For(foe));
            Assert.AreEqual(speed - 5, foe.Creature.Speed);

            encounter.EndTurn();
            Assert.AreEqual(foe, encounter.Active);
            Assert.AreEqual(speed - 5, foe.Creature.Speed, "still slowed during its turn");
            encounter.EndTurn();
            Assert.AreEqual(speed, foe.Creature.Speed);
        }

        [Test]
        public void GhostCharge_HarmsOnlyUndead_SoALivingFoeIsntEnfeebled()
        {
            var (encounter, dice, thrower, foe) = BombFight(GhostCharge);
            var bomb = Bomb(thrower, GhostCharge);
            dice.Enqueue(AttackDie(encounter, bomb, thrower, foe, DegreeOfSuccess.Success), 6);
            encounter.Perform(bomb, ActionTarget.For(foe));
            Assert.AreEqual(0, Lost(foe));
            Assert.IsFalse(foe.Creature.Conditions.Has(ConditionCatalog.Enfeebled));
        }

        [Test]
        public void StrongArm_AddsTenFeetToTheRangeIncrement()
        {
            var (_, _, thrower, _) = BombFight(AlchemistsFire, 1, new[] { BombStrikeAction.StrongArmFeatId });
            Assert.AreEqual(30, Bomb(thrower, AlchemistsFire).Weapon.RangeIncrementFeet);
        }

        [Test]
        public void EveryBombHasValidData()
        {
            var bombs = Registry.All.OfType<ConsumableData>().Where(c => c.Bomb != null).ToList();
            Assert.GreaterOrEqual(bombs.Count, 19);
            foreach (var bomb in bombs)
            {
                CollectionAssert.IsEmpty(bomb.CheckFields(), bomb.Id);
                Assert.IsFalse(bomb.NeedsEngineSupport && bomb.Level <= 4 && bomb.Bomb.Effect?.Kind != "deafen" && bomb.Bomb.Effect?.Kind != "glue", bomb.Id);
            }
        }

        // ---- Ammunition ----

        [Test]
        public void Ammunition_EachShotUsesOne_OpenBundlesCarryOver_NoneLeftNoShot()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.tobs").Clone());
            var tobs = party.Members[0];
            Assert.AreEqual(2, tobs.Inventory.AllItems.Where(i => i.ItemId == Arrows).Sum(i => i.Quantity), "starts with two bundles");

            var archer = CombatantFactory.FromBuild(tobs.Built, Registry, 0);
            tobs.JoinFight(archer, party.Clock);
            archer.Position = new GroundPoint(0, 0);
            var foe = Enemy(0, 30, 1);
            var dice = new ScriptedDiceRoller();
            var encounter = StartWithFirstActing(dice, null, archer, foe);
            Assert.AreEqual(20, archer.Pack.Count(Arrows));

            var shot = CombatActions.For(archer).OfType<StrikeAction>().First(s => s.Weapon.AmmunitionId == Arrows);
            dice.Enqueue(1);
            encounter.Perform(shot, ActionTarget.For(foe));
            Assert.AreEqual(19, archer.Pack.Count(Arrows), "a miss still uses the arrow");

            tobs.LeaveFight(archer, party.Clock);
            Assert.AreEqual(1, tobs.Inventory.AllItems.Where(i => i.ItemId == Arrows).Sum(i => i.Quantity), "one bundle opened");
            Assert.AreEqual(9, tobs.LooseUses[Arrows]);

            var again = CombatantFactory.FromBuild(tobs.Built, Registry, 0);
            tobs.JoinFight(again, party.Clock);
            Assert.AreEqual(19, again.Pack.Count(Arrows));

            again.Pack = new CombatPack();
            again.Position = new GroundPoint(0, 0);
            var empty = StartWithFirstActing(new ScriptedDiceRoller(), null, again, Enemy(0, 30, 1));
            var noArrows = CombatActions.For(again).OfType<StrikeAction>().First(s => s.Weapon.AmmunitionId == Arrows);
            Assert.AreEqual("No ammunition left.", noArrows.WhyNot(empty, again, ActionTarget.For(empty.Combatants[1])));
        }

        // ---- Elixirs and mutagens ----

        private static PartyMember Drinker(out PartyState party, params string[] items)
        {
            party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.hero").Clone());
            var member = party.Members[0];
            foreach (var id in items)
            {
                member.Inventory.Grid.TryAdd(new InventoryItem(Registry.Get<ItemData>(id), 1));
            }

            return member;
        }

        private static InventoryItem Carried(PartyMember member, string id) => member.Inventory.AllItems.First(i => i.ItemId == id);

        [Test]
        public void JuggernautMutagen_FortitudeUp_WillAndPerceptionDown_TempHp_EndsAfterAMinute()
        {
            var member = Drinker(out var party, Juggernaut);
            var c = member.Character;
            var (fort, will, perception) = (c.GetStatistic("fortitude").Modifier, c.GetStatistic("will").Modifier, c.GetStatistic("perception").Modifier);

            PartyCare.UseElixir(party, member, Carried(member, Juggernaut));
            Assert.AreEqual(fort + 1, member.Character.GetStatistic("fortitude").Modifier);
            Assert.AreEqual(will - 2, member.Character.GetStatistic("will").Modifier);
            Assert.AreEqual(perception - 2, member.Character.GetStatistic("perception").Modifier);
            Assert.AreEqual(5, member.Character.TemporaryHitPoints);
            Assert.IsFalse(member.Inventory.AllItems.Any(i => i.ItemId == Juggernaut), "drunk");

            party.Clock.Advance(1);
            Assert.AreEqual(fort, member.Character.GetStatistic("fortitude").Modifier);
            Assert.AreEqual(will, member.Character.GetStatistic("will").Modifier);
            Assert.AreEqual(0, member.Character.TemporaryHitPoints);
        }

        [Test]
        public void QuicksilverMutagen_DexAttacksAndSpeedUp_ButNotAc_CostsTwoHpPerLevel()
        {
            var member = Drinker(out var party, Quicksilver);
            var c = member.Character;
            var (speed, ac, reflex, fort) = (c.Speed, c.ArmorClass().Modifier, c.GetStatistic("reflex").Modifier, c.GetStatistic("fortitude").Modifier);
            var hp = c.HitPoints;

            PartyCare.UseElixir(party, member, Carried(member, Quicksilver));
            Assert.AreEqual(speed + 5, c.Speed);
            Assert.AreEqual(ac, c.ArmorClass().Modifier, "Dexterity-based attacks only, not AC");
            Assert.AreEqual(reflex + 1, c.GetStatistic("reflex").Modifier);
            Assert.AreEqual(fort - 2, c.GetStatistic("fortitude").Modifier);
            Assert.AreEqual(hp - (2 * c.Level), c.HitPoints);
        }

        [Test]
        public void Elixir_LastsThroughAnEquipmentChange()
        {
            var member = Drinker(out var party, Cheetah, HealersGloves);
            var speed = member.Character.Speed;
            PartyCare.UseElixir(party, member, Carried(member, Cheetah));
            Assert.AreEqual(speed + 5, member.Character.Speed);

            Assert.IsNull(member.Inventory.TryEquip(Carried(member, HealersGloves), EquipSlot.Worn));
            Assert.AreEqual(speed + 5, member.Character.Speed, "the rebuilt character keeps the elixir");
        }

        [Test]
        public void Elixir_InCombat_TwoActions_RoundsMoveTheClock()
        {
            var member = Drinker(out var party, Cheetah);
            var drinker = CombatantFactory.FromBuild(member.Built, Registry, 0);
            member.JoinFight(drinker, party.Clock);
            drinker.Position = new GroundPoint(0, 0);
            var dice = new ScriptedDiceRoller();
            var encounter = StartWithFirstActing(dice, null, drinker, Enemy(0, 60, 1));
            encounter.Now = () => party.Clock.Seconds;
            encounter.RoundStarted += _ => party.Clock.AdvanceSeconds(Crpg.Rules.Actions.TurnState.SecondsPerRound);
            var speed = member.Character.Speed;

            var drink = CombatActions.For(drinker).OfType<UseHealingItemAction>().Single(a => a.Item.Id == Cheetah);
            Assert.AreEqual(2, drink.Cost(encounter, drinker, ActionTarget.For(drinker)));
            encounter.Perform(drink, ActionTarget.For(drinker));
            Assert.AreEqual(speed + 5, member.Character.Speed);

            for (var turn = 0; turn < 20; turn++)
            {
                encounter.EndTurn();
            }

            Assert.AreEqual(speed, member.Character.Speed, "ten rounds is a minute");
        }

        // ---- Worn and carried items ----

        [Test]
        public void HealersGloves_GiveMedicine_OnlyWhenWorn()
        {
            var member = Drinker(out _, HealersGloves);
            var medicine = member.Character.GetStatistic("skill.medicine").Modifier;
            member.Replace(member.Build);
            Assert.AreEqual(medicine, member.Character.GetStatistic("skill.medicine").Modifier, "in the pack: no bonus");

            Assert.IsNull(member.Inventory.TryEquip(Carried(member, HealersGloves), EquipSlot.Worn));
            Assert.AreEqual(medicine + 1, member.Character.GetStatistic("skill.medicine").Modifier);
        }

        [Test]
        public void ExpandedHealersToolkit_GivesMedicine_WhenCarried()
        {
            var member = Drinker(out _);
            var medicine = member.Character.GetStatistic("skill.medicine").Modifier;
            member.Inventory.Grid.TryAdd(new InventoryItem(Registry.Get<ItemData>(ExpandedToolkit)));
            member.Replace(member.Build);
            Assert.AreEqual(medicine + 1, member.Character.GetStatistic("skill.medicine").Modifier);
        }
    }
}
