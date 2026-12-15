using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Ai;
using Crpg.Game.Exploration;
using Crpg.Game.Movement;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.Rules.Dice;
using Crpg.Rules.Encounters;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// BB-2, "The Night Before" (docs/systems/batch-10.md): the raid comes on the right rest, ally groups come only when
    /// earned, the raid is severe for four at level 3 and eases with each ally group, a lost witness costs one point of
    /// proof, the captain survives, and both ends of the sell path. The real scripts are played through the Yarn runner.
    /// </summary>
    public class NightBeforeTests
    {
        private const string Inn = "area.lucky-strike";
        private const string Wren = "companion.wren-ashby";
        private const string Tobs = "companion.tobias-underhill";
        private const string Harrow = "creature.edwin-harrow";
        private const string StandIn = "creature.hired-captain";
        private const string HiredSword = "creature.hired-sword";
        private const string Thug = "creature.hollow-banner-thug";
        private const string Archer = "creature.hollow-banner-archer";
        private const string Badge = "item.dropped-raven-badge";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static NightBeforeSettingsData Settings => NightBefore.Settings(Registry);

        private static EncounterData Encounter => Registry.Get<EncounterData>(Settings.EncounterId);

        [TearDown]
        public void PutEverythingDown()
        {
            Readables.Close();
            StoryEnding.Close();
        }

        /// <summary>The hero back from the Breach with M7 begun and the given bool flags set.</summary>
        private static PartyState BeforeTheCouncil(params string[] flags) => With(YarnRun.NewParty(), flags);

        private static PartyState With(PartyState party, params string[] flags)
        {
            foreach (var flag in new[] { "flag.m6-done", "flag.m7-started" }.Concat(flags))
            {
                party.Flags.Set(flag, true);
            }

            return party;
        }

        private static int Friendly(PartyState party) => party.Standing.Settings.Words.First(w => w.Reputation == "Friendly").Min;

        private static YarnRun PlayTheCouncil(PartyState party, string choice = "Give it to Lady Thorne") =>
            new YarnRun(party, choice, "Cold. Nothing more.", "Say nothing").Play("M7_Council");

        // ---- When it comes ----

        [Test]
        public void TheRiders_ComeOnTheFirstRestInSilverdell_OnceTheCouncilIsCalled_AndBeforeItBegins()
        {
            var early = YarnRun.NewParty();
            Assert.IsFalse(NightBefore.IsDue(early, Inn), "not before the party has the evidence");

            var party = BeforeTheCouncil();
            Assert.IsFalse(NightBefore.IsDue(party, "area.silverdell-mine"), "not for a rest somewhere else");
            Assert.IsFalse(NightBefore.IsDue(party, null), "not for a rest nowhere in particular");
            Assert.IsTrue(NightBefore.IsDue(party, Inn));
            Assert.IsTrue(NightBefore.IsDue(party, "area.grey-company-camp"));
            Assert.IsFalse(NightBefore.IsPending(party));

            NightBefore.Start(party);
            Assert.IsFalse(NightBefore.IsDue(party, Inn), "they come once");
            Assert.IsTrue(NightBefore.IsPending(party), "until it is settled the scene is owed (a load plays it again)");

            NightBefore.Record(party, new string[0]);
            Assert.IsFalse(NightBefore.IsPending(party));
            Assert.IsFalse(NightBefore.IsDue(party, Inn));

            Assert.IsFalse(NightBefore.IsDue(BeforeTheCouncil("flag.m7-council-begun"), Inn), "not once the council has begun");
        }

        [Test]
        public void EveryAreaAndNodeTheSettingsName_Exists()
        {
            Assert.IsTrue(YarnRun.NodeExists(Settings.StartNode), Settings.StartNode);
            Assert.IsTrue(YarnRun.NodeExists("NightBefore_After"));
            foreach (var area in Settings.Areas)
            {
                Assert.IsTrue(Registry.Get<AreaData>(area).RestAllowed, area + " is somewhere the party can rest");
            }
        }

        [Test]
        public void TheSceneIsPlayedAtNight()
        {
            var noon = 12 * 60;
            Assert.AreEqual(13 * 60, NightBefore.MinutesToNight(noon, 1), "from noon to one in the morning");
            Assert.AreEqual(0, NightBefore.MinutesToNight(23 * 60, 1), "already night: the clock stays");

            var party = BeforeTheCouncil();
            party.Clock.Advance(TimeOfDay.MinutesUntilHour(party.Clock.Minutes, 9));
            NightBefore.Begin(party);
            Assert.AreEqual(DayPhase.Night, TimeOfDay.Phase(party.Clock.Minutes));
        }

        // ---- Who stands with the party ----

        [Test]
        public void NoAllyGroupComes_UnlessEarned()
        {
            var roster = NightBefore.Roster(BeforeTheCouncil());
            CollectionAssert.IsEmpty(roster.AllyGroups);
            CollectionAssert.AreEquivalent(new[] { "chest" }, roster.Targets.Select(t => t.Id), "only the chest is always there");
        }

        [Test]
        public void TheGreyCompany_ComesForS4DoneWell_OrACaptainHaleWhoIsFriendly()
        {
            Assert.IsTrue(NightBefore.Roster(BeforeTheCouncil("flag.s4-scattered")).HasAllyGroup("grey-company"));
            Assert.IsTrue(NightBefore.Roster(BeforeTheCouncil("flag.s4-recruited")).HasAllyGroup("grey-company"));
            Assert.IsFalse(NightBefore.Roster(BeforeTheCouncil("flag.s4-wiped-out")).HasAllyGroup("grey-company"), "S4 ended in blood isn't done well");

            var party = BeforeTheCouncil();
            party.Standing.Set("individual.captain-hale", Friendly(party) - 1, "test");
            Assert.IsFalse(NightBefore.Roster(party).HasAllyGroup("grey-company"));
            party.Standing.Set("individual.captain-hale", Friendly(party), "test");
            CollectionAssert.AreEqual(new[] { "grey-company" }, NightBefore.Roster(party).AllyGroups.Select(g => g.Id));
        }

        [Test]
        public void TheCompactMiners_ComeIfAtLeastOneTrappedMinerWasSaved()
        {
            var party = BeforeTheCouncil();
            Assert.IsFalse(NightBefore.Roster(party).HasAllyGroup("compact-miners"));
            party.Flags.Set("flag.m3-miners-saved", 2);
            CollectionAssert.AreEqual(new[] { "compact-miners" }, NightBefore.Roster(party).AllyGroups.Select(g => g.Id));
        }

        [Test]
        public void TheTownWatch_ComesIfLadyThorneIsFriendly()
        {
            var party = BeforeTheCouncil();
            party.Standing.Set("individual.elinor-thorne", Friendly(party) - 1, "test");
            Assert.IsFalse(NightBefore.Roster(party).HasAllyGroup("town-watch"));
            party.Standing.Set("individual.elinor-thorne", Friendly(party), "test");
            CollectionAssert.AreEqual(new[] { "town-watch" }, NightBefore.Roster(party).AllyGroups.Select(g => g.Id));
        }

        [Test]
        public void BeaHollowaysBand_ComesOnlyIfRecruitedInS4()
        {
            Assert.IsFalse(NightBefore.Roster(BeforeTheCouncil("flag.s4-scattered")).HasAllyGroup("holloway-band"));
            Assert.IsTrue(NightBefore.Roster(BeforeTheCouncil("flag.s4-recruited")).HasAllyGroup("holloway-band"));
        }

        [Test]
        public void Beginning_SetsAFlagForEachGroupThatCame_AndOnlyThose()
        {
            var party = BeforeTheCouncil("flag.s4-recruited");
            var roster = NightBefore.Begin(party);
            foreach (var group in Settings.AllyGroups)
            {
                Assert.AreEqual(roster.HasAllyGroup(group.Id), party.Flags.GetBool(group.PresentFlag), group.Id);
            }

            Assert.IsTrue(party.Flags.GetBool("flag.night-before-ally-holloway-band"));
            Assert.IsFalse(party.Flags.GetBool("flag.night-before-ally-town-watch"));
        }

        [Test]
        public void AlliesInTheEncounter_AreOnTheAllySide_GiveNoXp_AndShareNoCreatureWithTheRaiders()
        {
            var enemies = Encounter.Creatures.Where(c => c.IsEnemy).Select(c => c.CreatureId).ToList();
            foreach (var group in Settings.AllyGroups)
            {
                foreach (var id in group.Creatures.Distinct())
                {
                    var entry = Encounter.Creatures.Single(c => c.CreatureId == id);
                    Assert.AreEqual(EncounterSides.Ally, entry.Side, id);
                    Assert.AreEqual(group.Creatures.Count(c => c == id), entry.Count, id + ": one figure for each");
                    CollectionAssert.DoesNotContain(enemies, id, "a figure's side goes by its creature, so no creature is on both");
                }
            }

            var plan = EncounterPlanner.Plan(Encounter, Registry, 3, 4, Difficulty.Normal);
            Assert.IsTrue(plan.Creatures.Where(c => !c.IsEnemy).All(c => c.Final == Adjustment.Normal), "allies come as written");
        }

        // ---- Who can be taken ----

        [Test]
        public void EachSecuredWitness_StandsAtTheDoor_AndOnlyThose()
        {
            var party = BeforeTheCouncil("flag.m5-vettel-custody", "flag.s1-tarrow-confessed", "flag.s4-recruited");
            party.Flags.Set("flag.m3-miners-saved", 4);
            CollectionAssert.AreEquivalent(new[] { "vettel", "tarrow", "holloway", "miner", "chest" }, NightBefore.Roster(party).Targets.Select(t => t.Id));
        }

        [Test]
        public void Tobs_StandsAsAWitness_OnlyWhileHeWaitsAtCamp()
        {
            // In the party he fights beside the hero, and nobody carries him off.
            var fighting = With(YarnRun.NewParty(("build.tobs", 0)), "flag.m5-tobs-witness");
            Assert.IsFalse(NightBefore.Roster(fighting).HasTarget("tobs"));

            var waiting = BeforeTheCouncil("flag.m5-tobs-witness");
            waiting.AddToCamp(Registry.Get<BuildData>("build.tobs").Clone());
            Assert.IsTrue(NightBefore.Roster(waiting).HasTarget("tobs"));

            // Never recruited (or gone for good): he isn't in town to take, and his point isn't touched.
            Assert.IsFalse(NightBefore.Roster(BeforeTheCouncil("flag.m5-tobs-witness")).HasTarget("tobs"));
        }

        // ---- The XP budget (GM Core: severe is 120 XP for four; checked on the Archives of Nethys) ----

        [Test]
        public void TheRaid_IsSevereForFourAtLevelThree_CountedFromTheCreaturesLevels()
        {
            Assert.AreEqual(3, Encounter.MinLevel);
            Assert.AreEqual("severe", Encounter.Threat);
            Assert.AreEqual(4, Registry.Get<CreatureData>(Harrow).Level);

            var roster = NightBefore.EnemyRoster(Settings, Encounter, 0);
            CollectionAssert.AreEquivalent(new[] { Harrow, HiredSword, Thug, Archer }, roster.Enemies);
            var xp = NightBefore.Xp(Registry, Encounter, roster.Enemies);
            Assert.AreEqual(60 + 20 + 20 + 20, xp, "the captain a level above the party, three hirelings two below");
            Assert.AreEqual(EncounterBudget.For(Threat.Severe, 4), xp);
            Assert.AreEqual(Threat.Severe, EncounterBudget.ThreatOf(xp, 4));
        }

        [TestCase(0, 120)]
        [TestCase(1, 100)]
        [TestCase(2, 80)]
        [TestCase(3, 80)]
        [TestCase(4, 80)]
        public void EachAllyGroup_SendsOneRaiderAway_DownToAModerateFight(int allyGroups, int expectedXp)
        {
            foreach (var leaderGone in new[] { false, true })
            {
                var roster = NightBefore.EnemyRoster(Settings, Encounter, allyGroups, leaderGone);
                var xp = NightBefore.Xp(Registry, Encounter, roster.Enemies);
                Assert.AreEqual(expectedXp, xp, $"{allyGroups} ally groups, stand-in {leaderGone}");
                Assert.AreEqual(leaderGone ? StandIn : Harrow, roster.LeaderId);
                Assert.AreEqual(1, roster.Enemies.Count(e => e == Harrow || e == StandIn), "one captain, never both");
                CollectionAssert.Contains(roster.Enemies, HiredSword, "there is always someone to go for the witnesses");
                Assert.GreaterOrEqual(xp, EncounterBudget.For(Threat.Moderate, 4));
                Assert.AreEqual(Encounter.Creatures.Where(c => c.IsEnemy).Sum(c => c.Count), roster.Enemies.Count + roster.AbsentEnemies.Count, "every figure is either in or away");
            }
        }

        [Test]
        public void TheRostersXp_FollowsTheAlliesTheGameEarned()
        {
            Assert.AreEqual(120, NightBefore.Roster(BeforeTheCouncil()).Xp);
            Assert.AreEqual(Threat.Severe, NightBefore.Roster(BeforeTheCouncil()).Threat);

            var two = BeforeTheCouncil("flag.s4-recruited"); // the Grey Company and Holloway's band
            Assert.AreEqual(2, NightBefore.Roster(two).AllyGroups.Count);
            Assert.AreEqual(80, NightBefore.Roster(two).Xp);
            Assert.AreEqual(Threat.Moderate, NightBefore.Roster(two).Threat);
        }

        [TestCase("flag.c1-justice")]
        [TestCase("flag.c1-duel")]
        [TestCase("flag.c1-harrow-escaped")]
        public void IfC1AlreadyDealtWithHarrow_AHiredCaptainLeadsInstead(string flag)
        {
            var roster = NightBefore.Roster(BeforeTheCouncil(flag));
            Assert.AreEqual(StandIn, roster.LeaderId);
            CollectionAssert.DoesNotContain(roster.Enemies, Harrow);
            Assert.AreEqual(120, roster.Xp, "the stand-in is written elite: the same weight as Harrow");
        }

        [Test]
        public void TheHirelings_AreNewCreatures_WithNoBlackwoodOnThem()
        {
            foreach (var id in new[] { HiredSword, StandIn })
            {
                var creature = Registry.Get<CreatureData>(id);
                Assert.IsNull(creature.FactionId, id + " answers to no house anyone can name");
                StringAssert.DoesNotContain("Blackwood", creature.Name + creature.Description, id);
                StringAssert.DoesNotContain("raven", (creature.Name + creature.Description).ToLowerInvariant(), id);
            }

            // The man-at-arms numbers, as the brief asks, on a new permanent ID.
            var sword = Registry.Get<CreatureData>(HiredSword);
            var manAtArms = Registry.Get<CreatureData>("creature.blackwood-man-at-arms");
            Assert.AreEqual(manAtArms.Level, sword.Level);
            Assert.AreEqual(manAtArms.ArmorClass, sword.ArmorClass);
            Assert.AreEqual(manAtArms.HitPoints, sword.HitPoints);
            Assert.AreEqual(manAtArms.Strikes[0].AttackBonus, sword.Strikes[0].AttackBonus);
            Assert.AreEqual(manAtArms.Strikes[0].Damage, sword.Strikes[0].Damage);
        }

        [Test]
        public void AWrittenWeakCreature_IsPlannedWeak_AndTheDifficultySettingStillMovesIt()
        {
            var normal = EncounterPlanner.Plan(Encounter, Registry, 3, 4, Difficulty.Normal);
            Assert.AreEqual(Adjustment.Weak, normal.Creatures.Single(c => c.CreatureId == HiredSword).Final);
            Assert.AreEqual(Adjustment.Normal, normal.Creatures.Single(c => c.CreatureId == Harrow).Final);
            Assert.AreEqual(1, normal.ExperienceLevel(normal.Creatures.Single(c => c.CreatureId == HiredSword), Registry));

            var hard = EncounterPlanner.Plan(Encounter, Registry, 3, 4, Difficulty.Hard);
            Assert.AreEqual(Adjustment.Normal, hard.Creatures.Single(c => c.CreatureId == HiredSword).Final);
            Assert.AreEqual(Adjustment.Elite, hard.Creatures.Single(c => c.CreatureId == Harrow).Final);
        }

        // ---- The raid's rule ----

        private static Combatant Raider(string creatureId, float x, float z, int order = 0)
        {
            var combatant = CombatantFactory.FromCreature(Registry.Get<CreatureData>(creatureId), $"{creatureId}#{order}", order);
            combatant.Position = new GroundPoint(x, z);
            return combatant;
        }

        private static RaidTargets OneWitness(float x, float z, out RaidTarget witness)
        {
            witness = new RaidTarget("tarrow", "Jem Tarrow", new GroundPoint(x, z));
            return new RaidTargets(new[] { witness }, Settings.TakeFeet, Settings.GuardFeet);
        }

        [Test]
        public void ARaiderWhoEndsItsTurnBesideAnUnguardedWitness_TakesThem_AndLeavesTheFight()
        {
            var raider = Raider(HiredSword, 0, 5);
            var other = Raider(Thug, 60, 60, 1);
            var hero = CombatTestKit.Party("build.hero", 0, 40);
            var targets = OneWitness(0, 0, out var witness);
            var encounter = CombatTestKit.StartWithFirstActing(new ScriptedDiceRoller(), null, raider, other, hero);
            targets.Attach(encounter);

            encounter.EndTurn();

            Assert.IsTrue(witness.Taken);
            Assert.AreSame(raider, witness.TakenBy);
            Assert.IsTrue(raider.HasFled, "the raider is gone with them");
            Assert.IsFalse(raider.Creature.IsDead);
            Assert.AreEqual(EncounterState.Active, encounter.State, "the fight goes on against the rest");
            Assert.IsTrue(encounter.Log.Entries.Any(e => e.Summary.Contains("Jem Tarrow")), "the log says who was taken");
            CollectionAssert.AreEqual(new[] { "tarrow" }, targets.Taken.Select(t => t.Id));
        }

        [Test]
        public void AWitnessWithSomeoneOfYoursWithinTenFeet_CantBeTaken()
        {
            var raider = Raider(HiredSword, 0, 5);
            var other = Raider(Thug, 60, 60, 1);
            var hero = CombatTestKit.Party("build.hero", 10, 0);
            var targets = OneWitness(0, 0, out var witness);
            var encounter = CombatTestKit.StartWithFirstActing(new ScriptedDiceRoller(), null, raider, other, hero);
            targets.Attach(encounter);
            Assert.IsTrue(targets.IsGuarded(witness, encounter));

            encounter.EndTurn();

            Assert.IsFalse(witness.Taken);
            Assert.IsFalse(raider.HasFled);

            // An ally guards as well as a party member does.
            var ally = CombatantFactory.FromCreature(Registry.Get<CreatureData>("creature.grey-company-veteran"), "ally#0", 2, CombatSide.Allies);
            ally.Position = new GroundPoint(0, -8);
            var heroFar = CombatTestKit.Party("build.hero", 0, 80);
            var second = CombatTestKit.StartWithFirstActing(new ScriptedDiceRoller(), null, Raider(HiredSword, 0, 5), heroFar, ally);
            var guarded = OneWitness(0, 0, out var kept);
            Assert.IsTrue(guarded.IsGuarded(kept, second));
        }

        [Test]
        public void ARaiderOutOfReach_OrOffItsFeet_TakesNobody_AndTheCaptainNeverCarries()
        {
            var far = Raider(HiredSword, 0, 20);
            var hero = CombatTestKit.Party("build.hero", 0, 80);
            var targets = OneWitness(0, 0, out var witness);
            var encounter = CombatTestKit.StartWithFirstActing(new ScriptedDiceRoller(), null, far, Raider(Thug, 60, 60, 1), hero);
            Assert.IsNull(targets.AfterTurn(encounter, far), "20 feet away is not beside");

            var captain = Raider(Harrow, 0, 5, 2);
            captain.EscapesDeath = true;
            Assert.IsNull(targets.AfterTurn(encounter, captain), "the captain gives the orders");
            Assert.IsNull(targets.AfterTurn(encounter, hero), "nobody on the party's side takes a witness");
            Assert.IsFalse(witness.Taken);
        }

        [Test]
        public void ASnatcher_WalksToTheNearestUnguardedWitness_ThenEndsItsTurnToTakeThem()
        {
            var raider = Raider(HiredSword, 0, 60);
            var hero = CombatTestKit.Party("build.hero", 80, 60);
            var targets = OneWitness(0, 0, out var witness);
            var encounter = CombatTestKit.StartWithFirstActing(new ScriptedDiceRoller(), null, raider, Raider(Thug, 90, 90, 1), hero);
            targets.Attach(encounter);
            var brain = new RaidBrain(new SimpleEnemyBrain(), targets, Settings.SnatcherIds);

            var first = brain.Decide(encounter, raider);
            Assert.IsInstanceOf<StrideAction>(first.Action, "it goes for the witness, not for the hero");
            Assert.Less(GroundPoint.Distance(first.Target.Point.Value, witness.Position), 60f - raider.Creature.MoveSpeed + 1f);

            raider.Position = new GroundPoint(0, 5);
            var beside = brain.Decide(encounter, raider);
            Assert.IsNull(beside.Action, "beside the witness it ends its turn");
            encounter.EndTurn();
            Assert.IsTrue(witness.Taken);
        }

        [Test]
        public void WithEveryWitnessGuarded_OrForANonSnatcher_TheRaidersJustFight()
        {
            var raider = Raider(HiredSword, 0, 30);
            var hero = CombatTestKit.Party("build.hero", 0, 5);
            var targets = OneWitness(0, 0, out _);
            var encounter = CombatTestKit.StartWithFirstActing(new ScriptedDiceRoller(), null, raider, Raider(Archer, 5, 60, 1), hero);
            var plain = new SimpleEnemyBrain();
            var brain = new RaidBrain(plain, targets, Settings.SnatcherIds);

            var guarded = brain.Decide(encounter, raider);
            var plainly = plain.Decide(encounter, raider);
            Assert.AreEqual(plainly.Action?.GetType(), guarded.Action?.GetType(), "nothing to snatch: the plain brain decides");

            // The archer isn't a snatcher even with a witness left alone.
            hero.Position = new GroundPoint(0, 200);
            var archer = encounter.Combatants.Single(c => c.StatBlock?.Id == Archer);
            Assert.AreEqual(plain.Decide(encounter, archer).Reason, brain.Decide(encounter, archer).Reason);
        }

        // ---- Harrow survives ----

        [Test]
        public void TheCaptain_IsDrivenOffNotKilled_EvenByAKillingBlow_AndTheFightIsStillWon()
        {
            var harrow = Raider(Harrow, 0, 5);
            harrow.EscapesDeath = true;
            var hero = CombatTestKit.Party("build.hero", 0, 0);
            var encounter = CombatTestKit.StartWithFirstActing(new ScriptedDiceRoller(), null, hero, harrow);

            // Far more than twice his Hit Points: massive damage would kill anyone else outright.
            var taken = harrow.Creature.TakeDamage(harrow.Creature.MaxHitPoints * 5, critical: true);

            Assert.IsFalse(taken.Killed);
            Assert.IsFalse(harrow.Creature.IsDead, "he must live to see C1 and the council");
            Assert.AreEqual(1, harrow.Creature.HitPoints);
            Assert.IsFalse(harrow.Creature.IsDying, "not dying either");
            Assert.IsTrue(harrow.HasFled, "he is out of the fight");
            Assert.IsFalse(harrow.CanFight);

            encounter.EndTurn();
            Assert.AreEqual(EncounterState.Victory, encounter.State, "driving him off wins it");
        }

        [Test]
        public void AnyoneElse_StillFallsAsBefore()
        {
            var sword = Raider(HiredSword, 0, 5);
            var hero = CombatTestKit.Party("build.hero", 0, 0);
            CombatTestKit.StartWithFirstActing(new ScriptedDiceRoller(), null, hero, sword);
            Assert.IsFalse(sword.EscapesDeath);

            sword.Creature.TakeDamage(sword.Creature.MaxHitPoints * 5);

            Assert.IsTrue(sword.Creature.IsDead);
            Assert.IsFalse(sword.HasFled);
        }

        // ---- What a loss costs ----

        [Test]
        public void LosingAWitness_LowersTheProofStrengthByOne()
        {
            string[] sources = { "flag.m5-vettel-custody", "flag.s1-tarrow-confessed", "flag.s4-recruited" };

            var kept = BeforeTheCouncil(sources);
            NightBefore.Record(kept, new string[0]);
            PlayTheCouncil(kept);
            Assert.AreEqual(3, kept.Flags.GetInt("flag.m7-proof-strength"));
            Assert.AreEqual(0, kept.Flags.GetInt(NightBefore.WitnessesLostFlag));

            var lostOne = BeforeTheCouncil(sources);
            NightBefore.Record(lostOne, new[] { "tarrow" });
            Assert.AreEqual(1, lostOne.Flags.GetInt(NightBefore.WitnessesLostFlag));
            Assert.AreEqual(1, NightBefore.ProofLost(lostOne));
            var run = PlayTheCouncil(lostOne);
            Assert.AreEqual(2, lostOne.Flags.GetInt("flag.m7-proof-strength"), run.Transcript);

            var lostTwo = BeforeTheCouncil(sources);
            NightBefore.Record(lostTwo, new[] { "tarrow", "vettel" });
            Assert.AreEqual(2, lostTwo.Flags.GetInt(NightBefore.WitnessesLostFlag));
            var thin = PlayTheCouncil(lostTwo);
            Assert.AreEqual(1, lostTwo.Flags.GetInt("flag.m7-proof-strength"));
            Assert.IsTrue(lostTwo.Flags.GetBool("flag.m7-proof-thin"), "three sources less two is thin proof\n" + thin.Transcript);
            Assert.IsFalse(thin.Said("Mags Vettel, in irons"), "a witness who was taken doesn't stand at the council");
            Assert.IsTrue(PlayTheCouncil(BeforeTheCouncil(sources)).Said("Mags Vettel, in irons"));
        }

        [Test]
        public void FourSourcesLessOne_IsNoLongerStrongProof()
        {
            string[] sources = { "flag.m5-vettel-custody", "flag.s1-tarrow-confessed", "flag.s4-recruited", "flag.s2-ledger-taken" };
            var whole = BeforeTheCouncil(sources);
            PlayTheCouncil(whole);
            Assert.IsTrue(whole.Flags.GetBool("flag.m7-proof-strong"));

            var less = BeforeTheCouncil(sources);
            NightBefore.Record(less, new[] { "holloway" });
            PlayTheCouncil(less);
            Assert.IsFalse(less.Flags.GetBool("flag.m7-proof-strong"));
            Assert.AreEqual(3, less.Flags.GetInt("flag.m7-proof-strength"));
        }

        [Test]
        public void TheChestCarriedOff_CostsPennsLedgerPoint_AndIsNotAWitness()
        {
            var withLedger = BeforeTheCouncil("flag.s2-ledger-taken", "flag.m5-vettel-custody");
            NightBefore.Record(withLedger, new[] { "chest" });
            Assert.IsTrue(withLedger.Flags.GetBool("flag.night-before-chest-lost"));
            Assert.AreEqual(0, withLedger.Flags.GetInt(NightBefore.WitnessesLostFlag), "the chest isn't counted as a witness");
            Assert.AreEqual(1, NightBefore.ProofLost(withLedger));
            PlayTheCouncil(withLedger);
            Assert.AreEqual(1, withLedger.Flags.GetInt("flag.m7-proof-strength"));

            // With no ledger in it, the chest held nothing that counted.
            var without = BeforeTheCouncil("flag.m5-vettel-custody");
            NightBefore.Record(without, new[] { "chest" });
            Assert.AreEqual(0, NightBefore.ProofLost(without));
            PlayTheCouncil(without);
            Assert.AreEqual(1, without.Flags.GetInt("flag.m7-proof-strength"));
        }

        [Test]
        public void RecordingTwice_CountsEachWitnessOnce_AndUnknownNamesAreIgnored()
        {
            var party = BeforeTheCouncil("flag.s1-tarrow-confessed");
            NightBefore.Record(party, new[] { "tarrow", "nobody" });
            NightBefore.Record(party, new[] { "tarrow" });
            Assert.AreEqual(1, party.Flags.GetInt(NightBefore.WitnessesLostFlag));
            Assert.IsTrue(NightBefore.WasTaken(party, "tarrow"));
            Assert.IsFalse(NightBefore.WasTaken(party, "vettel"));
            Assert.IsFalse(NightBefore.WasTaken(party, "nobody"));
        }

        [Test]
        public void TheEndScreen_SaysVettelWasTaken_NotThatSheLivedToTalk()
        {
            var party = BeforeTheCouncil("flag.m5-vettel-custody");
            CollectionAssert.Contains(StoryEnding.Summarize(party).ToList(), "Mags Vettel lived to talk.");
            NightBefore.Record(party, new[] { "vettel" });
            var lines = StoryEnding.Summarize(party).ToList();
            CollectionAssert.DoesNotContain(lines, "Mags Vettel lived to talk.");
            Assert.IsTrue(lines.Any(l => l.Contains("Vettel was taken")));
        }

        // ---- The scene ----

        [Test]
        public void TheScene_OpensWithTheRiders_AnAutosave_AndTheFight()
        {
            var party = BeforeTheCouncil("flag.s4-recruited");
            var run = new YarnRun(party, "Hold the yard").Play("NightBefore_Start");

            Assert.IsTrue(run.Said("Riders on the Ravensmoor road. No lanterns."), run.Transcript);
            var save = run.Commands.FindIndex(c => c.StartsWith("autosave"));
            var begin = run.Commands.IndexOf("night_before_begin");
            var fight = run.Commands.IndexOf("night_before_fight");
            Assert.That(save, Is.GreaterThanOrEqualTo(0).And.LessThan(begin), "the autosave comes before anything changes");
            Assert.Less(begin, fight);
            Assert.IsTrue(run.Ran("move_party night-before.yard"));
            Assert.IsTrue(run.Said("Bea Holloway's old band"), "the allies who came are seen arriving");
            Assert.IsFalse(run.Said("Watch is here"), "and nobody who didn't");
            Assert.IsFalse(party.Flags.GetBool(NightBefore.SoldFlag));
            Assert.IsFalse(party.Flags.GetBool(NightBefore.DoneFlag), "not settled until the fight is won");
            Assert.IsTrue(NightBefore.IsPending(party));
        }

        [Test]
        public void WithNoAllies_TheSceneSaysSo()
        {
            var run = new YarnRun(BeforeTheCouncil(), "Hold the yard").Play("NightBefore_Start");
            Assert.IsTrue(run.Said("nobody else's"), run.Transcript);
        }

        [Test]
        public void AfterTheFight_TheDroppedBadgeIsFound_AndWrenRemarksIfSheIsThere()
        {
            var withWren = With(YarnRun.NewParty(("build.wren-ashby", 0)));
            NightBefore.Record(withWren, new string[0]);
            var run = new YarnRun(withWren).Play("NightBefore_After");
            Assert.IsTrue(run.Ran("give_item " + Badge), run.Transcript);
            Assert.IsTrue(withWren.Members.Any(m => m.Inventory.AllItems.Any(i => i.Item.Id == Badge)));
            Assert.IsTrue(run.Lines.Any(l => l.StartsWith("Wren:") && l.Contains("plain coats")), run.Transcript);
            Assert.IsFalse(run.Lines.Any(l => l.StartsWith("Lady Thorne:") && l.Contains("raven")));
            Assert.IsTrue(run.Said("Everyone is still there"));

            var alone = BeforeTheCouncil("flag.s1-tarrow-confessed");
            NightBefore.Record(alone, new[] { "tarrow" });
            var second = new YarnRun(alone).Play("NightBefore_After");
            Assert.IsTrue(second.Lines.Any(l => l.StartsWith("Lady Thorne:") && l.Contains("raven")), "without Wren, Lady Thorne remarks\n" + second.Transcript);
            Assert.IsTrue(second.Said("Jem Tarrow is gone"));

            // The badge is a small thing to read, and it is found once.
            var item = Registry.Get<ItemData>(Badge);
            StringAssert.Contains("silver raven", Registry.Get<ReadableData>(item.Readable).Text);
            var again = new YarnRun(alone).Play("NightBefore_After");
            Assert.IsFalse(again.Ran("give_item " + Badge));
        }

        // ---- The sell path ----

        [Test]
        public void OpeningTheDoor_MeansNoFight_EveryWitnessTaken_AndTheCouncilOnlyConfirmsTheSale()
        {
            var party = With(YarnRun.NewParty(("build.wren-ashby", 0)), "flag.m5-vettel-custody", "flag.s1-tarrow-confessed", "flag.s2-ledger-taken");
            var night = new YarnRun(party, "Go down to the yard door", "Open the door").Play("NightBefore_Start");

            Assert.IsFalse(night.Ran("night_before_fight"), "no fight\n" + night.Transcript);
            Assert.IsTrue(party.Flags.GetBool(NightBefore.SoldFlag));
            Assert.IsTrue(party.Flags.GetBool(NightBefore.DoneFlag));
            Assert.IsFalse(party.Flags.GetBool(NightBefore.FoughtFlag));
            Assert.AreEqual(2, party.Flags.GetInt(NightBefore.WitnessesLostFlag), "both witnesses went with them");
            Assert.IsTrue(party.Flags.GetBool("flag.night-before-chest-lost"));
            Assert.IsTrue(night.Lines.Any(l => l.StartsWith("Wren:")), "Wren sees it");
            Assert.IsTrue(party.Members.Any(m => m.Build.CompanionId == Wren), "her answer comes at the council, by the rules M7 already has");

            // The council: no choice is offered; the proof goes to Blackwood, paid for as it stood.
            var council = PlayTheCouncil(party, "Give it to Lady Thorne");
            CollectionAssert.Contains(council.Nodes, "M7_NightSold", council.Transcript);
            CollectionAssert.DoesNotContain(council.Nodes, "M7_Decide");
            Assert.IsTrue(party.Flags.GetBool("flag.m7-proof-blackwood"));
            Assert.IsFalse(party.Flags.GetBool("flag.m7-proof-thorne"));
            Assert.AreEqual(3, party.Flags.GetInt("flag.m7-proof-strength"), "Blackwood bought all three sources");
            Assert.IsFalse(council.Said("Mags Vettel, in irons"), "but nobody taken stands on the green");

            // Wren, per M7's existing rule: at Neutral or better she leaves; she doesn't fight.
            Assert.IsTrue(party.Flags.GetBool("flag.m7-wren-left"));
            Assert.IsFalse(party.Members.Any(m => m.Build.CompanionId == Wren));
        }

        [Test]
        public void AfterTheDoorIsOpened_AWrenWhoDistrustsThePlayer_TurnsOnThemAtTheCouncil()
        {
            var party = With(YarnRun.NewParty(("build.wren-ashby", -30)));
            new YarnRun(party, "Go down to the yard door", "Open the door").Play("NightBefore_Start");
            var council = PlayTheCouncil(party);
            Assert.IsTrue(party.Flags.GetBool("flag.m7-wren-turns"), council.Transcript);
            Assert.IsTrue(council.Ran("fight encounter.m7-wren"));
        }

        [Test]
        public void ChangingYourMindAtTheDoor_RunsTheFight_AndTheSaleIsOff()
        {
            var party = BeforeTheCouncil("flag.m5-vettel-custody");
            var night = new YarnRun(party, "Go down to the yard door", "Change your mind").Play("NightBefore_Start");

            Assert.IsTrue(night.Ran("night_before_fight"), night.Transcript);
            Assert.IsTrue(party.Flags.GetBool(NightBefore.SaleOffFlag));
            Assert.IsFalse(party.Flags.GetBool(NightBefore.SoldFlag));
            Assert.AreEqual(0, party.Flags.GetInt(NightBefore.WitnessesLostFlag), "nobody is taken by a closed door");

            // Won without loss: the council is the ordinary one, with the whole proof.
            NightBefore.Record(party, new string[0]);
            var council = PlayTheCouncil(party);
            CollectionAssert.Contains(council.Nodes, "M7_Decide");
            CollectionAssert.DoesNotContain(council.Nodes, "M7_NightSold");
            Assert.IsTrue(party.Flags.GetBool("flag.m7-proof-thorne"));
            Assert.AreEqual(1, party.Flags.GetInt("flag.m7-proof-strength"));
        }

        [Test]
        public void APlayerWhoTookVanesPurse_IsCalledByName_AndCanStillHoldTheYard()
        {
            var bribed = new YarnRun(BeforeTheCouncil("flag.m4-vane-bribe-taken"), "Hold the yard").Play("NightBefore_Start");
            Assert.IsTrue(bribed.Said("They think this door is already open"), bribed.Transcript);
            Assert.IsTrue(bribed.Ran("night_before_fight"));
            Assert.IsFalse(new YarnRun(BeforeTheCouncil(), "Hold the yard").Play("NightBefore_Start").Said("already open"));
        }

        [Test]
        public void WithHarrowAlreadyDealtWith_NobodyAtTheDoorNamesHim()
        {
            var run = new YarnRun(BeforeTheCouncil("flag.c1-justice"), "Go down to the yard door", "Change your mind").Play("NightBefore_Start");
            Assert.IsFalse(run.Said("Harrow"), run.Transcript);
            Assert.IsTrue(run.Said("grey old soldier in a plain brown coat"), "a hired captain stands there instead");

            var met = new YarnRun(BeforeTheCouncil(), "Go down to the yard door", "Change your mind").Play("NightBefore_Start");
            Assert.IsTrue(met.Lines.Any(l => l.StartsWith("Captain Harrow:")));
        }
    }
}
