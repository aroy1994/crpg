using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Exploration;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Rules.Conditions;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;
using static Crpg.Tests.EditMode.Game.CombatTestKit;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>M7: exploration activities, light and vision, locks, hidden things and traps, and resting.</summary>
    public class ExplorationTests
    {
        private const string Fighter = "build.quickstart-fighter"; // dwarf: darkvision
        private const string Rogue = "build.quickstart-rogue"; // woodland elf: low-light vision
        private const string Sorcerer = "build.quickstart-sorcerer"; // twilight halfling: low-light from the heritage
        private const string Cleric = "build.quickstart-cleric"; // human: normal vision

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static ExplorationSettingsData Settings => Registry.Get<SettingsData>("settings.exploration").Exploration;

        private static PartyState PartyOf(params string[] builds) => PartyAt(1, builds);

        private static PartyState PartyAt(int level, params string[] builds)
        {
            var party = new PartyState(Registry);
            foreach (var id in builds)
            {
                var build = Registry.Get<BuildData>(id).Clone();
                build.Level = level;
                party.Add(build);
            }

            return party;
        }

        private static InventoryItem Give(PartyMember member, string itemId)
        {
            var item = new InventoryItem(Registry.Get<ItemData>(itemId));
            Assert.IsTrue(member.Inventory.Grid.TryAdd(item), $"room for {itemId}");
            return item;
        }

        // ---- Light and vision ----

        [Test]
        public void ATorch_LightsBrightThenDim_ThenDarkness()
        {
            var torch = Registry.Get<ItemData>("item.torch");
            Assert.AreEqual(20, torch.LightBrightFeet);
            Assert.AreEqual(40, torch.LightDimFeet);
            LightLevel At(double feet) => Lighting.At(LightLevel.Darkness, new[] { new LightSource(feet, torch.LightBrightFeet, torch.LightDimFeet) });
            Assert.AreEqual(LightLevel.Bright, At(20));
            Assert.AreEqual(LightLevel.Dim, At(21));
            Assert.AreEqual(LightLevel.Dim, At(40));
            Assert.AreEqual(LightLevel.Darkness, At(41));
            Assert.AreEqual(LightLevel.Bright, Lighting.At(LightLevel.Bright, new LightSource[0]), "a light source never darkens a place");
        }

        [TestCase(Vision.Normal, LightLevel.Bright, Visibility.Observed, 0)]
        [TestCase(Vision.Normal, LightLevel.Dim, Visibility.Concealed, 5)]
        [TestCase(Vision.Normal, LightLevel.Darkness, Visibility.Hidden, 11)]
        [TestCase(Vision.LowLight, LightLevel.Dim, Visibility.Observed, 0)]
        [TestCase(Vision.LowLight, LightLevel.Darkness, Visibility.Hidden, 11)]
        [TestCase(Vision.Darkvision, LightLevel.Darkness, Visibility.Observed, 0)]
        public void LightAndVision_DecideConcealment(Vision vision, LightLevel light, Visibility expected, int flatCheck)
        {
            var seen = Lighting.Perceive(vision, light);
            Assert.AreEqual(expected, seen);
            Assert.AreEqual(flatCheck, Lighting.FlatCheckDc(seen));
        }

        [Test]
        public void LightReadout_ShowsThePlacesOwnLight_ThenWhoCarriesWhat()
        {
            Assert.AreEqual("Darkness · Wren carries a torch", Lighting.Describe(LightLevel.Darkness, new[] { ("Wren", "Torch") }));
            Assert.AreEqual("Dim light · Tobs carries an everburning torch, Wren carries a torch",
                Lighting.Describe(LightLevel.Dim, new[] { ("Tobs", "Everburning Torch"), ("Wren", "Torch") }));
            Assert.AreEqual("Bright light · no light carried", Lighting.Describe(LightLevel.Bright, new (string, string)[0]));
        }

        [Test]
        public void Vision_ComesFromAncestry_OrABetterHeritage()
        {
            var party = PartyOf(Fighter, Rogue, Sorcerer, Cleric);
            var visions = party.Members.Select(m => Lighting.VisionOf(m, Registry)).ToArray();
            CollectionAssert.AreEqual(new[] { Vision.Darkvision, Vision.LowLight, Vision.LowLight, Vision.Normal }, visions);
        }

        [Test]
        public void ATorch_IsHeldInTheOffHand_AndCountsAsTheMembersLight()
        {
            var member = PartyOf(Cleric).Members[0];
            Assert.IsNull(Lighting.HeldLight(member));
            var torch = Give(member, "item.torch");
            Assert.IsNull(member.Inventory.TryEquip(torch, EquipSlot.OffHand));
            Assert.AreEqual("item.torch", Lighting.HeldLight(member).Id);
        }

        [Test]
        public void InTheDark_AStrikeNeedsTheHiddenFlatCheck()
        {
            var fighter = Party(Fighter, 0, 0);
            var enemy = Enemy(0, 5, 1);
            var dice = new ScriptedDiceRoller();
            var encounter = StartWithFirstActing(dice, null, fighter, enemy);
            encounter.SightFlatCheckDc = (actor, target) => Lighting.FlatCheckDc(Lighting.Perceive(Vision.Normal, LightLevel.Darkness));
            var hp = enemy.Creature.HitPoints;

            dice.Enqueue(10); // fails the DC 11 flat check
            Assert.IsNotNull(encounter.Perform(new StrikeAction(fighter.MeleeWeapon), ActionTarget.For(enemy)));
            Assert.AreEqual(hp, enemy.Creature.HitPoints);
            StringAssert.Contains("can't make out", string.Join(" | ", encounter.Log.Entries.Select(e => e.Summary)));
        }

        // ---- Exploration activities ----

        [Test]
        public void Scout_GivesEveryone1_AndAvoidNotice_RollsStealth()
        {
            var party = PartyOf(Fighter, Rogue);
            party.Members[0].Activity = ExplorationActivity.Scout;
            party.Members[1].Activity = ExplorationActivity.AvoidNotice;
            var fighter = CombatantFactory.FromBuild(party.Members[0].Built, Registry, 0);
            var rogue = CombatantFactory.FromBuild(party.Members[1].Built, Registry, 1);
            var enemy = Enemy(0, 30, 2);
            var dice = new ScriptedDiceRoller(10, 10, 10);
            var encounter = new Encounter(new[] { fighter, rogue, enemy }, new FakeTerrain(), dice);

            ExplorationActivities.PrepareInitiative(party, encounter.Combatants);
            encounter.Start("test");

            var perception = fighter.Creature.GetStatistic(StandardStatistics.Perception).Modifier;
            var stealth = rogue.Creature.GetStatistic(ExplorationActivities.StealthId).Modifier;
            Assert.AreEqual(10 + perception + 1, fighter.Initiative, "Scout: +1 circumstance");
            Assert.AreEqual(10 + stealth + 1, rogue.Initiative, "Avoid Notice rolls Stealth, and the scout's +1 applies to the whole party");
            Assert.AreEqual(10 + enemy.Creature.GetStatistic(StandardStatistics.Perception).Modifier, enemy.Initiative, "enemies get nothing");
        }

        [TestCase(ProficiencyRank.Trained, 0)]
        [TestCase(ProficiencyRank.Expert, 2)]
        [TestCase(ProficiencyRank.Master, 3)]
        [TestCase(ProficiencyRank.Legendary, 4)]
        public void FollowTheExpert_BonusByTheExpertsRank(ProficiencyRank expertRank, int bonus)
        {
            var party = PartyOf(Rogue, Cleric);
            var expert = party.Members[0];
            var follower = party.Members[1];
            expert.Character.Proficiencies.RaiseTo(ExplorationActivities.StealthId, expertRank);
            var modifiers = ExplorationActivities.FollowBonus(follower, expert).ToList();
            Assert.AreEqual(bonus, modifiers.Where(m => m.Type == Crpg.Rules.Modifiers.ModifierType.Circumstance).Sum(m => m.Value));
        }

        [TestCase(1)]
        [TestCase(20)]
        public void FollowTheExpert_AnUntrainedFollowerAddsTheirLevel(int level)
        {
            var party = PartyAt(level, Rogue, Fighter);
            var expert = party.Members[0];
            var follower = party.Members[1];
            expert.Character.Proficiencies.RaiseTo(ExplorationActivities.StealthId, ProficiencyRank.Expert);
            Assume.That(follower.Character.Proficiencies[ExplorationActivities.StealthId], Is.EqualTo(ProficiencyRank.Untrained));
            var modifiers = ExplorationActivities.FollowBonus(follower, expert).ToList();
            Assert.AreEqual(level + 2, modifiers.Sum(m => m.Value));
        }

        [Test]
        public void Defend_RaisesTheShieldBeforeTheFirstTurn_AndNeedsAShield()
        {
            var party = PartyOf(Cleric);
            var member = party.Members[0];
            member.Activity = ExplorationActivity.Defend;
            var combatant = CombatantFactory.FromBuild(member.Built, Registry, 0);
            if (combatant.ShieldBonus <= 0)
            {
                StringAssert.Contains("shield", ExplorationActivities.WhyNot(member, ExplorationActivity.Defend));
                var shield = Give(member, "item.wooden-shield");
                Assert.IsNull(member.Inventory.TryEquip(shield, EquipSlot.OffHand));
                combatant = CombatantFactory.FromBuild(member.Built, Registry, 0);
            }

            Assert.IsNull(ExplorationActivities.WhyNot(member, ExplorationActivity.Defend));
            Assume.That(combatant.ShieldBonus, Is.GreaterThan(0));
            var encounter = new Encounter(new[] { combatant, Enemy(0, 30, 1) }, new FakeTerrain(), new ScriptedDiceRoller(1, 20, 5, 5, 5, 5, 5, 5));
            encounter.BeforeFirstTurn = e => ExplorationActivities.RaiseDefendingShields(party, e.Combatants).ToList();
            var raisedBeforeTurns = false;
            encounter.TurnStarted += _ => raisedBeforeTurns |= combatant.ShieldRaised;
            encounter.Start("test");
            Assert.IsTrue(raisedBeforeTurns, "the shield was up when the first turn (the enemy's) began");
        }

        [Test]
        public void DetectMagic_NeedsTheCantrip()
        {
            var party = PartyOf(Fighter);
            StringAssert.Contains("detect magic", ExplorationActivities.WhyNot(party.Members[0], ExplorationActivity.DetectMagic));
            CollectionAssert.DoesNotContain(ExplorationActivities.Available(party.Members[0]).ToList(), ExplorationActivity.DetectMagic);
        }

        // ---- Locks ----

        [Test]
        public void LockGrades_MatchPlayerCore()
        {
            var expected = new[] { ("poor", 15, 2), ("simple", 20, 3), ("average", 25, 4), ("good", 30, 5), ("superior", 40, 6) };
            CollectionAssert.AreEqual(expected, Settings.Locks.Select(l => (l.Grade, l.Dc, l.Successes)).ToArray());
        }

        [Test]
        public void PickALock_NeedsThievesTools()
        {
            var rogue = PartyOf(Cleric).Members[0];
            StringAssert.Contains("thieves' tools", Locks.WhyCantPick(rogue, new LockState("simple"), Settings));
        }

        [Test]
        public void PickALock_CriticalSuccessCountsTwice_ThenASuccessOpensASimpleLock()
        {
            var rogue = PartyOf(Rogue).Members[0];
            Give(rogue, "item.thieves-toolkit");
            var lockState = new LockState("simple");
            var dice = new ScriptedDiceRoller(20);
            StringAssert.Contains("progress", Locks.PickALock(rogue, lockState, Settings, dice));
            Assert.AreEqual(2, lockState.Progress);

            var modifier = rogue.Character.GetStatistic(Locks.ThieveryId).Modifier;
            dice.Enqueue(System.Math.Max(2, 20 - modifier)); // exactly the DC: a success
            Locks.PickALock(rogue, lockState, Settings, dice);
            Assert.IsTrue(lockState.IsOpen);
        }

        [Test]
        public void PickALock_CriticalFailureBreaksThePicks_AndRestDoesNotFixThem()
        {
            var party = PartyOf(Rogue);
            var rogue = party.Members[0];
            Give(rogue, "item.thieves-toolkit");
            var lockState = new LockState("average");
            StringAssert.Contains("breaks", Locks.PickALock(rogue, lockState, Settings, new ScriptedDiceRoller(1)));
            Assert.IsTrue(rogue.BrokenPicks);
            Assert.IsNotNull(Locks.WhyCantPick(rogue, lockState, Settings));

            PartyCare.Rest(party);
            Assert.IsTrue(rogue.BrokenPicks, "picks are fixed by replacing or Repairing them, not by sleeping");
        }

        [Test]
        public void BrokenPicks_ReplacementPicksFixThem_AndAreUsedUp()
        {
            var party = PartyOf(Rogue);
            var rogue = party.Members[0];
            Give(rogue, "item.thieves-toolkit");
            rogue.BrokenPicks = true;
            Assert.IsNull(Locks.ReplacementPicksFor(rogue, Settings));
            StringAssert.Contains("no replacement picks", Locks.ReplacePicks(rogue, Settings));

            // Infiltrator picks don't fit a plain toolkit.
            Give(rogue, "item.thieves-toolkit-infiltrator-picks");
            Assert.IsNull(Locks.ReplacementPicksFor(rogue, Settings));

            Give(rogue, "item.thieves-toolkit-replacement-picks");
            Locks.ReplacePicks(rogue, Settings);
            Assert.IsFalse(rogue.BrokenPicks);
            Assert.IsFalse(rogue.Inventory.AllItems.Any(i => i.Item.Id == "item.thieves-toolkit-replacement-picks"));
            Assert.IsNull(Locks.WhyCantPick(rogue, new LockState("average"), Settings));
        }

        [Test]
        public void BrokenPicks_RepairNeedsARepairToolkit_AndACraftingSuccess()
        {
            var party = PartyOf(Rogue);
            var rogue = party.Members[0];
            Give(rogue, "item.thieves-toolkit");
            rogue.BrokenPicks = true;
            StringAssert.Contains("repair toolkit", Locks.WhyCantRepairPicks(rogue, Settings));

            Give(rogue, "item.repair-toolkit");
            var crafting = rogue.Character.GetStatistic(Locks.CraftingId).Modifier;
            var failDie = Enumerable.Range(2, 18).First(d => d + crafting < Settings.PicksRepairDc);
            Locks.RepairPicks(rogue, Settings, new ScriptedDiceRoller(failDie));
            Assert.IsTrue(rogue.BrokenPicks);

            var passDie = Enumerable.Range(2, 18).First(d => d + crafting >= Settings.PicksRepairDc);
            StringAssert.Contains("repairs", Locks.RepairPicks(rogue, Settings, new ScriptedDiceRoller(passDie)));
            Assert.IsFalse(rogue.BrokenPicks);
            Assert.AreEqual(14, Settings.PicksRepairDc, "the DC to Craft a level 0 item");
        }

        [Test]
        public void Fatigued_BlocksTravelActivities_PenalizesAcAndSaves_AndRestClearsIt()
        {
            var party = PartyOf(Fighter);
            var member = party.Members[0];
            var c = member.Character;
            var ac = c.ArmorClass().Dc;
            var will = c.GetStatistic(StandardStatistics.Will).Modifier;
            member.Activity = ExplorationActivity.Scout;
            c.Conditions.Add(ConditionCatalog.Fatigued);

            Assert.AreEqual(ac - 1, c.ArmorClass().Dc);
            Assert.AreEqual(will - 1, c.GetStatistic(StandardStatistics.Will).Modifier);
            Assert.AreEqual(ExplorationActivity.None, ExplorationActivities.Effective(member));
            StringAssert.Contains("fatigued", ExplorationActivities.WhyNot(member, ExplorationActivity.Search));
            Assert.AreEqual(new[] { ExplorationActivity.None }, ExplorationActivities.Available(member).ToArray());

            PartyCare.Rest(party);
            Assert.IsFalse(c.Conditions.Has(ConditionCatalog.Fatigued));
            Assert.AreEqual(ExplorationActivity.Scout, ExplorationActivities.Effective(member));
        }

        [Test]
        public void ForceOpen_WithoutACrowbar_Takes2_AndACriticalFailureJamsIt()
        {
            var fighter = PartyOf(Fighter).Members[0];
            var lockState = new LockState("simple");
            var athletics = fighter.Character.GetStatistic(Locks.AthleticsId).Modifier;
            var dc = Locks.GradeOf(lockState, Settings).Dc;

            // A roll that would just make it with a crowbar fails without one.
            var justEnough = dc - athletics;
            Assume.That(justEnough, Is.InRange(3, 19));
            StringAssert.Contains("can't force", Locks.ForceOpen(fighter, lockState, Settings, new ScriptedDiceRoller(justEnough)));
            Give(fighter, "item.crowbar");
            StringAssert.Contains("breaks it open", Locks.ForceOpen(fighter, lockState, Settings, new ScriptedDiceRoller(justEnough)));
            Assert.IsTrue(lockState.IsOpen && lockState.Broken);

            var other = new LockState("good");
            Locks.ForceOpen(fighter, other, Settings, new ScriptedDiceRoller(1));
            Assert.IsTrue(other.Jammed);
        }

        [Test]
        public void TheKey_OpensItsLock()
        {
            var party = PartyOf(Cleric, Fighter);
            var lockState = new LockState("good", "item.cellar-key");
            Assert.IsNull(Locks.UseKey(party, lockState, Registry));
            Give(party.Members[1], "item.cellar-key");
            StringAssert.Contains("Cellar Key", Locks.UseKey(party, lockState, Registry));
            Assert.IsTrue(lockState.IsOpen);
        }

        // ---- Hidden things and traps ----

        [Test]
        public void SecretChecks_OnlyForSearchers_WhoCanSeeThere()
        {
            var party = PartyOf(Cleric, Fighter);
            var human = party.Members[0];
            var dwarf = party.Members[1];
            var door = new HiddenThing("door", HiddenKind.SecretDoor, 15);

            Assert.IsFalse(HiddenThings.GetsCheck(human, door, Vision.Normal, LightLevel.Bright), "not searching");
            human.Activity = ExplorationActivity.Search;
            dwarf.Activity = ExplorationActivity.Search;
            Assert.IsTrue(HiddenThings.GetsCheck(human, door, Vision.Normal, LightLevel.Bright));
            Assert.IsFalse(HiddenThings.GetsCheck(human, door, Vision.Normal, LightLevel.Darkness), "can't search what you can't see");
            Assert.IsTrue(HiddenThings.GetsCheck(dwarf, door, Vision.Darkvision, LightLevel.Darkness));

            Assert.IsNotNull(HiddenThings.SecretCheck(dwarf, door, new ScriptedDiceRoller(20)));
            Assert.IsTrue(door.Found);
            Assert.IsFalse(HiddenThings.GetsCheck(human, door, Vision.Normal, LightLevel.Bright), "already found");
        }

        [Test]
        public void ASecretCheck_IsMadeOncePerCharacter()
        {
            var member = PartyOf(Cleric).Members[0];
            member.Activity = ExplorationActivity.Search;
            var cache = new HiddenThing("cache", HiddenKind.Cache, 30);
            Assert.IsNull(HiddenThings.SecretCheck(member, cache, new ScriptedDiceRoller(2)));
            Assert.IsFalse(HiddenThings.GetsCheck(member, cache, Vision.Normal, LightLevel.Bright));
        }

        [Test]
        public void ATrapWithNoMinimumRank_CanBeNoticedWithoutSearching_ButATrainedOneCant()
        {
            var member = PartyOf(Cleric).Members[0];
            var pit = HiddenThing.ForTrap("pit", Registry.Get<TrapData>("trap.hidden-pit"));
            var spears = HiddenThing.ForTrap("spears", Registry.Get<TrapData>("trap.spear-launcher"));
            Assert.IsTrue(HiddenThings.GetsCheck(member, pit, Vision.Normal, LightLevel.Bright));
            Assert.IsFalse(HiddenThings.GetsCheck(member, spears, Vision.Normal, LightLevel.Bright));
            Assert.AreEqual(ProficiencyRank.Trained, spears.NoticeRank);
            Assert.AreEqual(20, spears.Dc);
        }

        [Test]
        public void DisablingATrap_NeedsTheRank_AndSuccessDisablesIt()
        {
            var party = PartyOf(Rogue);
            var rogue = party.Members[0];
            var spears = HiddenThing.ForTrap("spears", Registry.Get<TrapData>("trap.spear-launcher"));
            spears.Found = true;
            Assume.That(rogue.Character.Proficiencies[HiddenThings.ThieveryId], Is.GreaterThanOrEqualTo(ProficiencyRank.Trained));
            Assert.AreSame(rogue, HiddenThings.BestDisabler(party, spears));
            HiddenThings.Disable(rogue, spears, new ScriptedDiceRoller(20));
            Assert.IsTrue(spears.Disabled);
        }

        [Test]
        public void ACriticalFailureToDisable_SetsTheTrapOff()
        {
            var rogue = PartyOf(Rogue).Members[0];
            var spears = HiddenThing.ForTrap("spears", Registry.Get<TrapData>("trap.spear-launcher"));
            spears.Found = true;
            var hp = rogue.Character.HitPoints;
            var lines = HiddenThings.Disable(rogue, spears, new ScriptedDiceRoller(1, 20, 1, 1));
            StringAssert.Contains("sets off", lines[0]);
            StringAssert.Contains("for 16 piercing", string.Join(" | ", lines), "a natural 20 Strike crits: (1 + 1 + 6) doubled");
            Assert.Less(rogue.Character.HitPoints, hp);
        }

        [Test]
        public void AHiddenPit_Deals10AndLeavesYouProne()
        {
            var fighter = PartyOf(Fighter).Members[0];
            var pit = HiddenThing.ForTrap("pit", Registry.Get<TrapData>("trap.hidden-pit"));
            var hp = fighter.Character.HitPoints;
            HiddenThings.Spring(pit, fighter.Name, fighter.Character, new ScriptedDiceRoller());
            Assert.AreEqual(hp - 10, fighter.Character.HitPoints);
            Assert.IsTrue(fighter.Character.Conditions.Has(ConditionCatalog.Prone));
            Assert.IsTrue(pit.Found, "a trap that goes off is no secret any more");
        }

        // ---- Resting ----

        [Test]
        public void Rest_NotWithEnemiesAbout_NorWhereItsForbidden()
        {
            var party = PartyOf(Cleric);
            var area = new AreaData { Id = "area.test", Name = "Nest", RestAllowed = false };
            Assert.IsNotNull(Resting.Rest(party, null, hostilesAware: true, inCombat: false, new ScriptedDiceRoller()).WhyNot);
            Assert.IsNotNull(Resting.Rest(party, null, false, inCombat: true, new ScriptedDiceRoller()).WhyNot);
            StringAssert.Contains("Nest", Resting.Rest(party, area, false, false, new ScriptedDiceRoller()).WhyNot);
        }

        [Test]
        public void Rest_InTheCellar_CanBeInterrupted_ByOneOfItsEncounters()
        {
            var party = PartyOf(Cleric);
            var cellar = Registry.Get<AreaData>("area.test-cellar");
            party.Members[0].Character.TakeDamage(5);
            var hp = party.Members[0].Character.HitPoints;

            var interrupted = Resting.Rest(party, cellar, false, false, new ScriptedDiceRoller(30, 1));
            Assert.IsFalse(interrupted.Completed);
            Assert.AreEqual("encounter.test-cellar-rats", interrupted.InterruptedBy);
            Assert.AreEqual(hp, party.Members[0].Character.HitPoints, "an interrupted rest heals nothing");

            var rested = Resting.Rest(party, cellar, false, false, new ScriptedDiceRoller(31));
            Assert.IsTrue(rested.Completed);
            Assert.Greater(party.Members[0].Character.HitPoints, hp);
        }

        [TestCase(1)]
        [TestCase(20)]
        public void ACompletedRest_HealsConTimesLevel(int level)
        {
            var party = PartyAt(level, Fighter);
            var c = party.Members[0].Character;
            c.TakeDamage(c.MaxHitPoints - 1);
            var outcome = Resting.Rest(party, Registry.Get<AreaData>("area.test-grounds"), false, false, new ScriptedDiceRoller());
            Assert.IsTrue(outcome.Completed);
            var con = System.Math.Max(1, c.Attributes[CoreAttribute.Constitution]);
            Assert.AreEqual(System.Math.Min(c.MaxHitPoints, 1 + (con * level)), c.HitPoints);
        }

        // ---- Saves ----

        [Test]
        public void Activities_AndBrokenPicks_AreSaved()
        {
            var party = PartyOf(Rogue, Cleric);
            party.Members[0].Activity = ExplorationActivity.AvoidNotice;
            party.Members[0].BrokenPicks = true;
            var save = SaveWriter.Write(party, new LootPile(), new SaveHeader { Name = "m7" }, new SceneState(), "test");
            var back = SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(save)), Registry).Party;
            Assert.AreEqual(ExplorationActivity.AvoidNotice, back.Members[0].Activity);
            Assert.IsTrue(back.Members[0].BrokenPicks);
            Assert.AreEqual(ExplorationActivity.None, back.Members[1].Activity);
        }
    }
}
