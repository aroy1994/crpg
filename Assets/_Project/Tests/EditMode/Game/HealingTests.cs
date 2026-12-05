using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Healing;
using Crpg.Game.Inventory;
using Crpg.Game.Movement;
using Crpg.Game.Party;
using Crpg.Rules.Checks;
using Crpg.Rules.Conditions;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>4-11 group 5: Treat Wounds, Battle Medicine, resting, potions and elixirs, the party clock.</summary>
    public class HealingTests
    {
        private const string Potion = "item.minor-healing-potion";
        private const string Elixir = "item.elixir-of-life-minor";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        /// <summary>The hero (Medicine trained, healer's toolkit) and a hurt companion.</summary>
        private static PartyState Party(params string[] heroFeats)
        {
            var party = new PartyState(Registry);
            var hero = Registry.Get<BuildData>("build.hero").Clone();
            hero.Feats.AddRange(heroFeats);
            party.Add(hero);
            party.Add(Registry.Get<BuildData>("build.wren-ashby").Clone());
            return party;
        }

        private static int DieFor(StatisticValue stat, int dc, DegreeOfSuccess wanted)
        {
            foreach (var die in Enumerable.Range(2, 18).Concat(new[] { 20, 1 }))
            {
                if (Check.Resolve(die, stat.Breakdown.Applied, dc).Degree == wanted)
                {
                    return die;
                }
            }

            throw new System.InvalidOperationException($"No die gives {wanted}.");
        }

        private static int MedicineDie(PartyMember healer, int dc, DegreeOfSuccess wanted) => DieFor(healer.Character.GetStatistic(Medicine.MedicineSkill), dc, wanted);

        // ---- The Treat Wounds roll ----

        [TestCase(DegreeOfSuccess.CriticalSuccess, 4, 20)]
        [TestCase(DegreeOfSuccess.Success, 2, 10)]
        [TestCase(DegreeOfSuccess.Failure, 0, 0)]
        public void TreatWounds_TrainedDc15_2d8OnASuccess_4d8OnACritical(DegreeOfSuccess degree, int dice, int expected)
        {
            var party = Party();
            var healer = party.Members[0];
            var tier = Medicine.Tiers[0];
            var roller = new ScriptedDiceRoller(MedicineDie(healer, 15, degree));
            roller.Enqueue(Enumerable.Repeat(5, dice).ToArray());
            var result = Medicine.Roll(roller, healer.Character, Medicine.MedicineSkill, tier);
            Assert.AreEqual(degree, result.Check.Degree);
            Assert.AreEqual(expected, result.Healing);
        }

        [Test]
        public void TreatWounds_CriticalFailure_Deals1d8()
        {
            var party = Party();
            var healer = party.Members[0];
            var result = Medicine.Roll(new ScriptedDiceRoller(1, 6), healer.Character, Medicine.MedicineSkill, Medicine.Tiers[0]);
            Assert.AreEqual(DegreeOfSuccess.CriticalFailure, result.Check.Degree);
            Assert.AreEqual(6, result.Damage);
        }

        [Test]
        public void TreatWounds_AFullHourDoublesTheHealing()
        {
            var party = Party();
            var healer = party.Members[0];
            var roller = new ScriptedDiceRoller(MedicineDie(healer, 15, DegreeOfSuccess.Success), 3, 4);
            Assert.AreEqual(14, Medicine.Roll(roller, healer.Character, Medicine.MedicineSkill, Medicine.Tiers[0], fullHour: true).Healing);
        }

        [TestCase(1, 1)]
        [TestCase(20, 4)]
        public void Tiers_FollowTheRank_ExpertDc20Plus10_UpToLegendaryDc40Plus50(int level, int tiers)
        {
            var build = Registry.Get<BuildData>("build.hero").Clone();
            build.Level = level;
            var character = Crpg.Data.CharacterFactory.Create(build, Registry).Character;
            if (level == 20)
            {
                character.Proficiencies[Medicine.MedicineSkill] = ProficiencyRank.Legendary;
            }

            var available = Medicine.TiersFor(character, Medicine.MedicineSkill);
            Assert.AreEqual(tiers, available.Count);
            Assert.AreEqual(15, available[0].Dc);
            if (tiers == 4)
            {
                CollectionAssert.AreEqual(new[] { 15, 20, 30, 40 }, available.Select(t => t.Dc));
                CollectionAssert.AreEqual(new[] { 0, 10, 30, 50 }, available.Select(t => t.Bonus));
                Assert.Greater(Medicine.BestTier(character, Medicine.MedicineSkill).Dc, 15, "a level 20 legendary healer aims higher");
            }
        }

        // ---- Treat Wounds on the party ----

        [Test]
        public void PartyTreatWounds_HealsTheMostHurt_EndsWounded_ThenImmuneForAnHour()
        {
            var party = Party();
            var healer = party.Members[0];
            var wren = party.Members[1];
            wren.Character.TakeDamage(10);
            wren.Character.Conditions.SetValue(ConditionCatalog.Wounded, 1);

            var lines = PartyCare.TreatWounds(party, healer, new ScriptedDiceRoller(MedicineDie(healer, 15, DegreeOfSuccess.Success), 3, 4));
            StringAssert.Contains("regains 7 HP", lines.Single());
            Assert.AreEqual(0, wren.Character.Conditions.ValueOf(ConditionCatalog.Wounded));
            Assert.AreEqual(10, party.Clock.Minutes);
            Assert.IsNotNull(PartyCare.WhyNotPatient(party, wren), "immune for an hour from the start");
            party.Clock.Advance(49);
            Assert.IsNotNull(PartyCare.WhyNotPatient(party, wren));
            party.Clock.Advance(1);
            Assert.IsNull(PartyCare.WhyNotPatient(party, wren));
        }

        [Test]
        public void ContinualRecovery_ImmunityIsOnly10Minutes()
        {
            var party = Party(Medicine.ContinualRecoveryFeatId);
            var healer = party.Members[0];
            var wren = party.Members[1];
            wren.Character.TakeDamage(15);
            PartyCare.TreatWounds(party, healer, new ScriptedDiceRoller(MedicineDie(healer, 15, DegreeOfSuccess.Success), 1, 1));
            Assert.IsNull(PartyCare.WhyNotPatient(party, wren));
        }

        [Test]
        public void WardMedic_TreatsTwoAtExpert_OneAtTrained()
        {
            var party = Party(Medicine.WardMedicFeatId);
            var healer = party.Members[0];
            healer.Character.TakeDamage(5);
            party.Members[1].Character.TakeDamage(5);
            var feats = healer.Built.Feats.ToList();
            Assert.AreEqual(1, Medicine.MaxPatients(healer.Character, Medicine.MedicineSkill, feats));
            healer.Character.Proficiencies[Medicine.MedicineSkill] = ProficiencyRank.Expert;
            Assert.AreEqual(2, Medicine.MaxPatients(healer.Character, Medicine.MedicineSkill, feats));

            var die = MedicineDie(healer, Medicine.BestTier(healer.Character, Medicine.MedicineSkill).Dc, DegreeOfSuccess.Failure);
            Assert.AreEqual(2, PartyCare.TreatWounds(party, healer, new ScriptedDiceRoller(die, die)).Count);
        }

        [Test]
        public void NaturalMedicine_UsesNatureWhenItsBetter()
        {
            var party = Party(Medicine.NaturalMedicineFeatId);
            var healer = party.Members[0].Character;
            healer.Proficiencies[Medicine.NatureSkill] = ProficiencyRank.Master;
            Assert.AreEqual(Medicine.NatureSkill, Medicine.SkillFor(healer, party.Members[0].Built.Feats.ToList()));
            Assert.AreEqual(Medicine.MedicineSkill, Medicine.SkillFor(healer, new string[0]));
        }

        [Test]
        public void TreatWounds_NeedsAToolkit()
        {
            var party = Party();
            var healer = party.Members[0];
            foreach (var kit in PartyCare.Consumables(healer).ToList())
            {
                healer.Inventory.Remove(kit);
            }

            var toolkit = healer.Inventory.Grid.Items.Concat(healer.Inventory.Equipment.Worn).First(i => i.ItemId == Medicine.HealersToolkitId);
            healer.Inventory.Remove(toolkit);
            Assert.IsNotNull(PartyCare.WhyNotHealer(healer));
        }

        // ---- Rest ----

        [Test]
        public void Rest_ConTimesLevel_OncePerDay_AndFullHpEndsWounded()
        {
            var party = Party();
            var wren = party.Members[1];
            var con = System.Math.Max(1, wren.Character.Attributes[CoreAttribute.Constitution]);
            var hero = party.Members[0];
            wren.Character.TakeDamage(con * wren.Level + 3);
            hero.Character.Conditions.SetValue(ConditionCatalog.Drained, 2);

            PartyCare.Rest(party);
            Assert.AreEqual(wren.Character.MaxHitPoints - 3, wren.Character.HitPoints);
            Assert.AreEqual(1, hero.Character.Conditions.ValueOf(ConditionCatalog.Drained), "drained drops by 1");
            Assert.AreEqual(PartyCare.RestMinutes, party.Clock.Minutes);

            var before = wren.Character.HitPoints;
            StringAssert.Contains("less than a day", PartyCare.Rest(party).Single());
            Assert.AreEqual(before, wren.Character.HitPoints);

            party.Clock.Advance(PartyClock.MinutesPerDay - PartyCare.RestMinutes);
            wren.Character.Heal(2); // one short of full: the rest tops it up
            wren.Character.Conditions.SetValue(ConditionCatalog.Wounded, 1);
            PartyCare.Rest(party);
            Assert.AreEqual(wren.Character.MaxHitPoints, wren.Character.HitPoints);
            Assert.AreEqual(0, wren.Character.Conditions.ValueOf(ConditionCatalog.Wounded));
        }

        // ---- Potions and elixirs ----

        [TestCase(Potion, 1, 8, 6)]
        [TestCase(Elixir, 1, 6, 4)]
        public void HealingItem_OutOfCombat_HealsAndIsUsedUp(string itemId, int count, int sides, int roll)
        {
            var party = Party();
            var hero = party.Members[0];
            var wren = party.Members[1];
            hero.Inventory.Grid.TryAdd(new InventoryItem(Registry.Get<ItemData>(itemId), 2));
            wren.Character.TakeDamage(10);
            var item = PartyCare.HealingItems(hero).Single(i => i.ItemId == itemId);

            var line = PartyCare.UseHealingItem(hero, item, wren, new ScriptedDiceRoller(roll));
            StringAssert.Contains($"{roll} HP", line);
            Assert.AreEqual(1, PartyCare.HealingItems(hero).Single(i => i.ItemId == itemId).Quantity);
        }

        [Test]
        public void HealingItem_InCombat_TwoActions_SelfOrAdjacentAlly_AndTheInventoryCatchesUp()
        {
            var party = Party();
            var hero = party.Members[0];
            var wren = party.Members[1];
            hero.Inventory.Grid.TryAdd(new InventoryItem(Registry.Get<ItemData>(Potion), 1));
            var heroInFight = CombatantFactory.FromBuild(hero.Built, Registry, 0);
            hero.JoinFight(heroInFight, party.Clock);
            heroInFight.Position = new GroundPoint(0, 0);
            var wrenInFight = CombatantFactory.FromBuild(wren.Built, Registry, 1);
            wrenInFight.Position = new GroundPoint(0, 5);
            var far = Enemy(0, 60);
            var encounter = StartWithFirstActing(new ScriptedDiceRoller(), null, heroInFight, wrenInFight, far);
            wren.Character.TakeDamage(10);

            var drink = CombatActions.For(heroInFight).OfType<UseHealingItemAction>().Single();
            Assert.AreEqual(2, drink.Cost(encounter, heroInFight, ActionTarget.For(wrenInFight)));
            wrenInFight.Position = new GroundPoint(0, 20);
            Assert.IsNotNull(drink.WhyNot(encounter, heroInFight, ActionTarget.For(wrenInFight)), "not adjacent");
            wrenInFight.Position = new GroundPoint(0, 5);

            ((ScriptedDiceRoller)encounter.Roller).Enqueue(7);
            encounter.Perform(drink, ActionTarget.For(wrenInFight));
            Assert.AreEqual(wren.Character.MaxHitPoints - 3, wren.Character.HitPoints);
            Assert.AreEqual(1, heroInFight.Creature.Turn.ActionsRemaining);
            Assert.IsEmpty(CombatActions.For(heroInFight).OfType<UseHealingItemAction>(), "that was the only one");

            hero.LeaveFight(heroInFight, party.Clock);
            Assert.IsEmpty(PartyCare.HealingItems(hero));
        }

        [Test]
        public void HealingItem_DisruptedByReactiveStrike_IsNotUsedUp()
        {
            var party = Party();
            var wren = party.Members[1];
            wren.Inventory.Grid.TryAdd(new InventoryItem(Registry.Get<ItemData>(Potion), 1));
            var wrenInFight = CombatantFactory.FromBuild(wren.Built, Registry, 0);
            wren.JoinFight(wrenInFight);
            wrenInFight.Position = new GroundPoint(0, 0);
            var guard = Enemy(0, 5);
            guard.Features.Add(Crpg.Game.Combat.Reactions.ReactiveStrikeReaction.FeatureId);
            var dice = new ScriptedDiceRoller();
            var encounter = StartWithFirstActing(dice, null, wrenInFight, guard);

            dice.Enqueue(20, 1); // Reactive Strike crits: disrupted
            encounter.Perform(CombatActions.For(wrenInFight).OfType<UseHealingItemAction>().Single(), ActionTarget.For(wrenInFight));
            Assert.AreEqual(1, wrenInFight.Pack.Count(Potion));
        }

        // ---- Battle Medicine ----

        [Test]
        public void BattleMedicine_OneAction_KeepsWounded_OncePerDayPerHealer_EvenAcrossFights()
        {
            var party = Party(Medicine.BattleMedicineFeatId);
            var hero = party.Members[0];
            var wren = party.Members[1];
            wren.Character.TakeDamage(12);
            wren.Character.Conditions.SetValue(ConditionCatalog.Wounded, 1);

            var heroInFight = CombatantFactory.FromBuild(hero.Built, Registry, 0);
            var wrenInFight = CombatantFactory.FromBuild(wren.Built, Registry, 1);
            hero.JoinFight(heroInFight, party.Clock);
            wren.JoinFight(wrenInFight, party.Clock);
            heroInFight.Position = new GroundPoint(0, 0);
            wrenInFight.Position = new GroundPoint(5, 0);
            var dice = new ScriptedDiceRoller();
            var encounter = StartWithFirstActing(dice, null, heroInFight, wrenInFight, Enemy(0, 60));
            Assert.Contains(CombatActions.BattleMedicine, CombatActions.For(heroInFight).ToList());

            dice.Enqueue(MedicineDie(hero, 15, DegreeOfSuccess.Success), 4, 4);
            encounter.Perform(CombatActions.BattleMedicine, ActionTarget.For(wrenInFight));
            Assert.AreEqual(wren.Character.MaxHitPoints - 4, wren.Character.HitPoints);
            Assert.AreEqual(1, wren.Character.Conditions.ValueOf(ConditionCatalog.Wounded), "Battle Medicine leaves wounded");
            Assert.AreEqual(2, heroInFight.Creature.Turn.ActionsRemaining);
            Assert.IsNotNull(CombatActions.BattleMedicine.WhyNot(encounter, heroInFight, ActionTarget.For(wrenInFight)));
            wren.LeaveFight(wrenInFight, party.Clock);

            var next = CombatantFactory.FromBuild(wren.Built, Registry, 1);
            wren.JoinFight(next, party.Clock);
            Assert.IsTrue(next.BattleMedicineFrom.Contains(heroInFight.Id), "still immune in the next fight");
            party.Clock.Advance(PartyClock.MinutesPerDay);
            var tomorrow = CombatantFactory.FromBuild(wren.Built, Registry, 1);
            wren.JoinFight(tomorrow, party.Clock);
            Assert.IsEmpty(tomorrow.BattleMedicineFrom);
            Assert.IsNull(PartyCare.WhyNotPatient(party, wren), "it doesn't count as Treat Wounds");
        }
    }
}
