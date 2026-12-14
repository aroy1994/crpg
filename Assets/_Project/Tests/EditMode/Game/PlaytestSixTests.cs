using System.Linq;
using Crpg.Data;
using Crpg.Game.Exploration;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Game.Story;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// Z-4 (playtest 5, R5-19 to R5-26): hints that clear themselves, night light and the rest's fade, the new game's
    /// day count, time played, the quit question, and the reworked town conversations.
    /// </summary>
    public class PlaytestSixTests
    {
        private const string MainQuest = "quest.unwritten-door";

        /// <summary>The clock a new game starts on (GameSession.OpeningStartMinutes: day 1, 18:40).</summary>
        private const int NewGameMinutes = (18 * 60) + 40;

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static long At(int day, int hour, int minute = 0) => ((day - 1) * PartyClock.MinutesPerDay) + (hour * 60) + minute;

        private static PartyState Hired()
        {
            var party = YarnRun.NewParty();
            if (party.Quests.StatusOf(MainQuest) == QuestStatus.NotStarted)
            {
                party.Quests.Start(MainQuest);
            }

            party.Quests.SetStage(MainQuest, "leads");
            return party;
        }

        private static string[] Journal(PartyState party) => party.Quests.Progress(MainQuest).Entries.Select(e => e.Text).ToArray();

        // ---- 1. Hints (R5-19) ----

        [Test]
        public void AHint_ClearsWhenTheAreaChanges()
        {
            var hint = new HintLine();
            hint.Set("Head west through the tunnel.", "area.mine", 1);
            hint.AreaIs("area.mine");
            Assert.AreEqual("Head west through the tunnel.", hint.Shown(false));
            hint.AreaIs(null);
            Assert.IsFalse(hint.IsEmpty, "between areas nothing changes");
            hint.AreaIs("area.yard");
            Assert.IsTrue(hint.IsEmpty);
        }

        [Test]
        public void AHint_SetBeforeTheAreaIsKnown_BelongsToTheFirstAreaSeen()
        {
            var hint = new HintLine();
            hint.Set("Thorne Manor is on the west side.", null, 1);
            hint.AreaIs("area.chapel");
            hint.AreaIs("area.chapel");
            Assert.IsFalse(hint.IsEmpty);
            hint.AreaIs("area.old-dell");
            Assert.IsTrue(hint.IsEmpty);
        }

        [Test]
        public void AHint_ClearsWhenItsGoalIsDone_ButNotByTheConversationThatSetIt()
        {
            var hint = new HintLine();
            hint.Set("The ladder up is in the corner.", "area.mine", 7);
            hint.GoalDone(7);
            Assert.IsFalse(hint.IsEmpty, "the same conversation ticked an objective just before or after the hint");
            hint.GoalDone(0);
            Assert.IsTrue(hint.IsEmpty, "a quest moved on in the world");

            hint.Set("The mine gate is north-east.", "area.town", 7);
            hint.GoalDone(8);
            Assert.IsTrue(hint.IsEmpty, "a later conversation moved the quest on");
        }

        [Test]
        public void AnEnemyHint_ShowsOnlyWithAnEnemyInView_AndGoesWhenTheFightStarts()
        {
            var hint = new HintLine();
            hint.Set("A giant rat. Click it to start the fight.", "area.mine", 1, needsEnemy: true);
            Assert.AreEqual(string.Empty, hint.Shown(false), "no rat in view, no rat hint");
            Assert.AreEqual("A giant rat. Click it to start the fight.", hint.Shown(true));
            hint.FightStarted();
            Assert.IsTrue(hint.IsEmpty);

            hint.Set("Head west.", "area.mine", 1);
            hint.FightStarted();
            Assert.AreEqual("Head west.", hint.Shown(false), "an ordinary hint outlasts a fight");
            hint.Set(string.Empty, "area.mine", 1);
            Assert.IsTrue(hint.IsEmpty);
        }

        [Test]
        public void TheRatHint_IsAnEnemyHint()
        {
            var run = new YarnRun(YarnRun.NewParty()).Play("Opening_Collapse");
            Assert.IsTrue(run.Ran("hint_enemy"), run.Transcript);
            Assert.IsFalse(run.Commands.Any(c => c.StartsWith("hint ") && c.Contains("rat")), "not a plain hint");
        }

        // ---- 2. Night and resting (R5-20, D5, D7) ----

        [Test]
        public void AnOutdoorArea_IsDimAtNight_AndSaysSo()
        {
            var town = Registry.Get<AreaData>("area.silverdell-old-dell");
            Assert.IsTrue(town.Outdoors);
            Assert.AreEqual(LightLevel.Bright, Lighting.Ambient(town, At(2, 12)));
            Assert.AreEqual(LightLevel.Dim, Lighting.Ambient(town, At(2, 23)));
            Assert.AreEqual(LightLevel.Dim, Lighting.Ambient(town, At(3, 2)));
            Assert.AreEqual(LightLevel.Bright, Lighting.Ambient(town, At(2, 23), nightIsDim: false), "the settings switch");
            Assert.IsTrue(Lighting.IsNightOutdoors(town, At(2, 23)));
            Assert.IsFalse(Lighting.IsNightOutdoors(town, At(2, 12)));

            var chapel = Registry.Get<AreaData>("area.chapel-st-wendel");
            Assert.IsFalse(chapel.Outdoors);
            Assert.AreEqual(Lighting.Parse(chapel.Light), Lighting.Ambient(chapel, At(2, 23)), "indoors, night changes nothing");

            Assert.AreEqual("Dim light (night) · no light carried", Lighting.Describe(LightLevel.Dim, new (string, string)[0], night: true));
            Assert.AreEqual("Dim light · no light carried", Lighting.Describe(LightLevel.Dim, new (string, string)[0], night: false));
            Assert.IsTrue(Registry.Get<SettingsData>("settings.exploration").Exploration.NightIsDim);
        }

        [Test]
        public void EveryTownDistrict_AndTheCamp_AreOutdoors_AndNothingUndergroundIs()
        {
            foreach (var id in new[] { "area.silverdell-old-dell", "area.silverdell-diggings", "area.silverdell-outskirts", "area.grey-company-camp" })
            {
                Assert.IsTrue(Registry.Get<AreaData>(id).Outdoors, id);
            }

            foreach (var area in Registry.OfType<AreaData>().Where(a => a.Outdoors))
            {
                Assert.AreEqual(LightLevel.Bright, Lighting.Parse(area.Light), area.Id + ": an outdoor area is bright by day");
            }
        }

        [Test]
        public void ARest_SaysEightHoursPass()
        {
            Assert.AreEqual("Eight hours pass.", Resting.PassedMessage());
            Assert.AreEqual("An hour passes.", Resting.PassedMessage(60));
            Assert.AreEqual("Two hours pass.", Resting.PassedMessage(120));
            Assert.IsNull(Resting.PassedMessage((RestOutcome)null));
            Assert.IsNull(Resting.PassedMessage(new RestOutcome { WhyNot = "You can't rest during a fight." }));
        }

        [Test]
        public void TheRestFade_GoesDark_RestsUnseen_HoldsTheLine_AndComesBack()
        {
            var fade = new RestFade();
            Assert.IsFalse(fade.IsRunning);
            Assert.IsFalse(fade.Tick(1f), "nothing to do before a rest");
            Assert.IsTrue(fade.Begin());
            Assert.IsFalse(fade.Begin(), "one rest at a time");
            Assert.IsFalse(fade.Tick(RestFade.FadeSeconds / 2f));
            Assert.AreEqual(0.5f, fade.Darkness, 0.01f);
            Assert.IsTrue(fade.Tick(RestFade.FadeSeconds / 2f + 0.01f), "black: rest now");
            Assert.AreEqual(1f, fade.Darkness);
            fade.Rested(Resting.PassedMessage());
            Assert.AreEqual("Eight hours pass.", fade.Message);
            Assert.IsFalse(fade.Tick(RestFade.HoldSeconds / 2f), "the rest happens once");
            Assert.AreEqual(1f, fade.Darkness, "the line holds on black");
            fade.Tick(RestFade.HoldSeconds / 2f + 0.01f);
            fade.Tick(RestFade.FadeSeconds / 2f);
            Assert.AreEqual(0.5f, fade.Darkness, 0.02f);
            fade.Tick(RestFade.FadeSeconds / 2f + 0.01f);
            Assert.IsFalse(fade.IsRunning);
            Assert.AreEqual(0f, fade.Darkness);
            Assert.AreEqual(string.Empty, fade.Message);
        }

        [Test]
        public void TheRestFade_WithNoRest_ComesStraightBack()
        {
            var fade = new RestFade();
            fade.Begin();
            Assert.IsTrue(fade.Tick(RestFade.FadeSeconds + 0.01f));
            fade.Rested(null);
            fade.Tick(0.01f);
            fade.Tick(RestFade.FadeSeconds / 2f);
            Assert.AreEqual(0.5f, fade.Darkness, 0.02f, "no hold without a line");
            fade.Tick(RestFade.FadeSeconds);
            Assert.IsFalse(fade.IsRunning);
        }

        [Test]
        public void ANewGame_WakesInTheChapel_OnDayFour_AtNine()
        {
            // The blast is the evening of day 1; "asleep three days" is the morning of day 4 (the journal said day 5).
            var party = YarnRun.NewParty();
            party.Clock.Advance(NewGameMinutes);
            Assert.AreEqual(1, party.Clock.Day);
            var run = new YarnRun(party).Play("Chapel_Waking");
            Assert.IsTrue(run.Said("You've been asleep three days"), run.Transcript);
            Assert.AreEqual(4, party.Clock.Day);
            Assert.AreEqual(9 * 60, TimeOfDay.MinuteOfDay(party.Clock.Minutes));
            Assert.AreEqual("Day 4, 09:00", party.Clock.ToString());
        }

        [Test]
        public void Recover_CountsDaysFromTheDayItBegan_WhateverTheHour()
        {
            var late = YarnRun.NewParty();
            late.Clock.Advance((int)At(3, 23));
            new YarnRun(late).Api.Recover(1, 9);
            Assert.AreEqual("Day 4, 09:00", late.Clock.ToString());

            var early = YarnRun.NewParty();
            early.Clock.Advance((int)At(3, 1));
            new YarnRun(early).Api.Recover(3, 9);
            Assert.AreEqual("Day 6, 09:00", early.Clock.ToString());
        }

        // ---- 3. Standing outdoors (R5-21) ----

        [Test]
        public void NobodyInTheStreet_IsToldToSit()
        {
            var party = Hired();
            party.Quests.SetStage(MainQuest, "summoned");
            party.Flags.Set("flag.m1-miner-saved", true);
            var thorne = new YarnRun(party).Play("Silverdell_LadyThorne");
            var rook = new YarnRun(party, "Hold them out", "waiting").Play("M2_RookQuestions");
            var brunna = new YarnRun(party).Play("Silverdell_Brunna");
            foreach (var run in new[] { thorne, rook, brunna })
            {
                Assert.IsFalse(run.Lines.Any(l => l.Contains("Sit")), run.Transcript);
            }

            Assert.IsTrue(thorne.Said("You look fit to drop"), thorne.Transcript);
            Assert.IsTrue(brunna.Said("The Compact owes you a drink"), brunna.Transcript);
        }

        [Test]
        public void TheChapel_RefusesARest_InItsOwnWords()
        {
            var chapel = Registry.Get<AreaData>("area.chapel-st-wendel");
            var why = Resting.WhyCantRest(chapel, false, false);
            Assert.AreEqual(chapel.RestRefusal, why);
            StringAssert.Contains("Father Tobin", why);
            StringAssert.DoesNotContain("safe", why);
            Assert.AreEqual("You can't rest during a fight.", Resting.WhyCantRest(chapel, false, true), "a fight still comes first");
        }

        // ---- 4. Brunna's gate (R5-22) ----

        [Test]
        public void Brunna_AsTheSecondLead_GivesTheGateHerself_WithNoRunner()
        {
            var party = Hired();
            party.Flags.Set("flag.m2-lead-hale", true);
            party.Flags.Set("flag.m2-leads", 1);
            var run = new YarnRun(party).Play("Silverdell_Brunna");
            Assert.IsTrue(run.Said("You've brought me two reasons. The gate's yours."), run.Transcript);
            Assert.IsTrue(run.Said("Kegs on the Ravensmoor road"), run.Transcript);
            Assert.IsFalse(run.Said("one more reason"), run.Transcript);
            Assert.IsFalse(run.Said("runner"), run.Transcript);
            Assert.IsTrue(party.Flags.GetBool("flag.m2-gate-from-brunna"));
            Assert.IsTrue(party.Flags.GetBool("flag.m2-leads-done"));
            Assert.AreEqual("enter-mine", party.Quests.StageOf(MainQuest));
        }

        [Test]
        public void Brunna_AsTheFirstLead_AsksForOneMore_AndTheRunnerComesWithTheSecond()
        {
            var party = Hired();
            var brunna = new YarnRun(party).Play("Silverdell_Brunna");
            Assert.IsTrue(brunna.Said("Bring me one more reason"), brunna.Transcript);
            Assert.IsFalse(brunna.Said("two reasons"), brunna.Transcript);
            Assert.IsFalse(party.Flags.GetBool("flag.m2-leads-done"));

            var brack = new YarnRun(party).Play("Silverdell_LudoBrack");
            Assert.IsTrue(party.Flags.GetBool("flag.m2-leads-done"));
            Assert.IsTrue(brack.Said("A Compact runner finds you"), brack.Transcript);
            Assert.IsFalse(party.Flags.GetBool("flag.m2-gate-from-brunna"));
        }

        [Test]
        public void Brunna_AsTheThirdLead_SaysTheGateIsClearAlready()
        {
            var party = Hired();
            party.Flags.Set("flag.m2-lead-hale", true);
            party.Flags.Set("flag.m2-lead-penn", true);
            party.Flags.Set("flag.m2-leads", 2);
            party.Flags.Set("flag.m2-leads-done", true);
            var run = new YarnRun(party).Play("Silverdell_Brunna");
            Assert.IsTrue(run.Said("My crews have the gate clear already"), run.Transcript);
            Assert.IsFalse(run.Said("one more reason"), run.Transcript);
            Assert.IsFalse(run.Said("runner"), run.Transcript);
        }

        // ---- 5. Question lists (R5-23) ----

        [Test]
        public void FatherTobin_AnswersEveryQuestion_OrNone()
        {
            var all = new YarnRun(YarnRun.NewParty()).Play("Chapel_Waking");
            Assert.IsTrue(all.Said("They're calling it gas"), all.Transcript);
            Assert.IsTrue(all.Said("Seven we've brought up"), all.Transcript);
            Assert.IsTrue(all.Said("Under the cot"), all.Transcript);
            Assert.IsTrue(all.Said("Lady Thorne sent word twice"), all.Transcript);

            var none = new YarnRun(YarnRun.NewParty(), "That's all").Play("Chapel_Waking");
            Assert.IsFalse(none.Said("They're calling it gas"), none.Transcript);
            Assert.IsTrue(none.Said("Lady Thorne sent word twice"), none.Transcript);
            Assert.IsTrue(none.WasOffered("Where are my things?"));
        }

        [Test]
        public void LadyThorne_AnswersBothQuestions_BeforeThePlayerTakesTheWork()
        {
            var party = Hired();
            party.Quests.SetStage(MainQuest, "summoned");
            var copper = party.Purse.Copper;
            var run = new YarnRun(party, "What does it pay?", "Why did you want").Play("Silverdell_LadyThorne");
            Assert.IsTrue(run.Said("Fifteen crowns now"), run.Transcript);
            Assert.IsTrue(run.Said("rather be dramatic than buried"), run.Transcript);
            Assert.IsTrue(run.Chosen.Any(c => c.Contains("I'll find them")), run.Transcript);
            Assert.IsTrue(party.Flags.GetBool("flag.m2-thorne-met"));
            Assert.AreEqual(copper + 1500, party.Purse.Copper);
            Assert.AreEqual("leads", party.Quests.StageOf(MainQuest));
        }

        [Test]
        public void LadyThorne_KeepsHerPayQuestionOpen_OnEveryVisit()
        {
            var party = Hired();
            party.Flags.Set("flag.m2-thorne-met", true);
            var run = new YarnRun(party);
            for (var visit = 0; visit < 2; visit++)
            {
                run.Lines.Clear();
                run.Offered.Clear();
                run.Play("Silverdell_LadyThorne");
                Assert.IsTrue(run.WasOffered("What does it pay?"), run.Transcript);
                Assert.IsTrue(run.Said("Fifteen crowns you've had"), run.Transcript);
                Assert.IsTrue(run.Said("Then go. Carefully."), run.Transcript);
            }
        }

        [Test]
        public void MasterBrack_ComesBackToHisQuestions_UntilThatsAll()
        {
            var party = Hired();
            var left = new YarnRun(party, "How rich is the vein?", "That's all").Play("Silverdell_LudoBrack");
            Assert.IsTrue(left.Said("Richer than anything in the vale"), left.Transcript);
            Assert.IsTrue(left.WasOffered("Has anyone been asking"), left.Transcript);
            Assert.IsFalse(party.Flags.GetBool("flag.m2-lead-penn"), "leaving without asking finds no lead");

            var asked = new YarnRun(party, "Has anyone been asking").Play("Silverdell_LudoBrack");
            Assert.IsTrue(asked.Said("Somebody's buying up her debts"), asked.Transcript);
            Assert.IsTrue(party.Flags.GetBool("flag.m2-lead-penn"));
        }

        [Test]
        public void Rook_DismissesThePlayer_WhenTheHearingEnds()
        {
            var run = new YarnRun(YarnRun.NewParty(), "Hold them out", "waiting").Play("M2_RookQuestions");
            Assert.AreEqual("Inquisitor Rook: That will do for today. You may go. Don't leave the vale.", run.Lines.Last(l => l.StartsWith("Inquisitor Rook")), run.Transcript);
            Assert.IsTrue(run.Party.Flags.GetBool("flag.m2-rook-questioned"));
        }

        // ---- 6. Dialogue and journal (R5-24) ----

        [Test]
        public void TheDebtsLead_WritesWhatWasSaid_InTheJournal_Once()
        {
            var party = Hired();
            new YarnRun(party).Play("Silverdell_LudoBrack");
            Assert.AreEqual(1, Journal(party).Count(e => e.StartsWith("Master Brack, the assayer")), string.Join("\n", Journal(party)));

            var other = Hired();
            var hettie = new YarnRun(other);
            hettie.Api.GiveCopper(100);
            hettie.Play("Silverdell_HettieLarch");
            Assert.IsTrue(other.Flags.GetBool("flag.m2-lead-penn"));
            Assert.AreEqual(1, Journal(other).Count(e => e.StartsWith("Hettie Larch")), string.Join("\n", Journal(other)));
        }

        [Test]
        public void AJournalNote_NeedsAnActiveQuest_AndIsWrittenOnce()
        {
            var party = YarnRun.NewParty();
            if (party.Quests.StatusOf(MainQuest) == QuestStatus.NotStarted)
            {
                Assert.IsFalse(party.Quests.Note(MainQuest, "Too early."), "not started");
                party.Quests.Start(MainQuest);
            }

            var before = Journal(party).Length;
            var events = 0;
            party.Quests.Changed += e => events += e.Kind == QuestEventKind.Updated ? 1 : 0;
            Assert.IsTrue(party.Quests.Note(MainQuest, "Brack says someone is buying her debts."));
            Assert.IsFalse(party.Quests.Note(MainQuest, "Brack says someone is buying her debts."));
            Assert.IsFalse(party.Quests.Note(MainQuest, " "));
            Assert.AreEqual(before + 1, Journal(party).Length);
            Assert.AreEqual(1, events);
        }

        [Test]
        public void JemTarrow_SaysHeHasNothingToday()
        {
            var run = new YarnRun(YarnRun.NewParty()).Play("S1_Tarrow");
            Assert.IsTrue(run.Said("Buying or selling?"), run.Transcript);
            Assert.IsTrue(run.Said("I've nothing for you"), run.Transcript);
        }

        [Test]
        public void Rook_SaysTheOnlyOne_OnlyIfDaceWasLeftBehind()
        {
            var carried = YarnRun.NewParty();
            carried.Flags.Set("flag.m1-miner-saved", true);
            var withDace = new YarnRun(carried, "Hold them out", "waiting").Play("M2_RookQuestions");
            Assert.IsTrue(withDace.Said("with a man on your back"), withDace.Transcript);
            Assert.IsFalse(withDace.Said("The only one who did"), withDace.Transcript);

            var alone = new YarnRun(YarnRun.NewParty(), "Hold them out", "waiting").Play("M2_RookQuestions");
            Assert.IsTrue(alone.Said("The only one who did"), alone.Transcript);
        }

        [Test]
        public void TheLaundry_HasSomeoneAtEachLine_ByDay()
        {
            // GreyboxBuilder.Life.cs: a walker's working spot is its seed (index * 7 + 3) modulo the slot's spots.
            // The washerwomen are extras 19 and 32, so one stands at each washing line.
            var work = Routines.SlotAt(Registry.Get<RoutineData>("routine.silverdell-laundress"), At(2, 10));
            Assert.AreEqual(RoutineData.Work, work.Activity);
            Assert.AreEqual(2, work.Spots.Count);
            var spots = new[] { 19, 32 }.Select(index => work.Spots[((index * 7) + 3) % work.Spots.Count]).ToArray();
            CollectionAssert.AreEquivalent(new[] { "silverdell.laundry-old-dell", "silverdell.laundry-diggings" }, spots);
        }

        // ---- 7. Scene (R5-25) ----

        [Test]
        public void CarryingDace_TakesHimOffTheFloor_BeforeTheLineIsRead()
        {
            var party = YarnRun.NewParty();
            var run = new YarnRun(party, "I'll carry you").Play("Opening_InjuredMiner");
            var lifted = run.Commands.FindIndex(c => c.StartsWith("set_flag flag.m1-miner-saved"));
            Assert.GreaterOrEqual(lifted, 0, run.Transcript);
            Assert.IsTrue(party.Flags.GetBool("flag.m1-miner-saved"));
            Assert.IsFalse(party.Flags.GetBool("flag.m1-miner-left"));
        }

        // ---- 8. Screen (R5-26) ----

        [Test]
        public void TimePlayed_StopsWhilePaused_AndAfterFiveIdleMinutes()
        {
            var time = new PlayTime();
            Assert.AreEqual(1.0, time.Tick(1, paused: false, input: true));
            Assert.AreEqual(0.0, time.Tick(1, paused: true, input: true), "paused: the menu is open");

            var counted = 0.0;
            for (var second = 0; second < 600; second++)
            {
                counted += time.Tick(1, paused: false, input: false);
            }

            Assert.AreEqual(PlayTime.IdleLimitSeconds, counted, 1.0, "ten idle minutes count as five");
            Assert.AreEqual(0.0, time.Tick(1, paused: false, input: false));
            Assert.AreEqual(1.0, time.Tick(1, paused: false, input: true), "a key or the mouse starts it again");
            Assert.AreEqual(0.0, time.IdleSeconds);
        }

        [Test]
        public void Quit_AsksFirst_InAFight_OrWithUnsavedProgress()
        {
            Assert.IsTrue(PlayTime.QuitNeedsConfirm(inCombat: true, playSeconds: 100, savedAtPlaySeconds: 100));
            Assert.IsTrue(PlayTime.QuitNeedsConfirm(false, 100, null), "never saved");
            Assert.IsTrue(PlayTime.QuitNeedsConfirm(false, 100, 60), "played on since the save");
            Assert.IsFalse(PlayTime.QuitNeedsConfirm(false, 100, 100), "just saved");
            Assert.IsFalse(PlayTime.QuitNeedsConfirm(false, 100 + PlayTime.UnsavedGraceSeconds, 100), "closing the menu after saving");
            StringAssert.StartsWith("Are you sure?", PlayTime.QuitQuestion);
            StringAssert.StartsWith("Are you sure?", PlayTime.QuitInFightQuestion);
        }

        // ---- 9. Market (D21) ----

        [Test]
        public void TheMarket_HasAKeeperForEveryStall()
        {
            // Eight stalls in two rows: Nell Hesketh, Pratt and Agna Pike keep three, the vendors' routine the other five.
            var work = Routines.SlotAt(Registry.Get<RoutineData>("routine.silverdell-market-vendor"), At(2, 10));
            Assert.AreEqual(5, work.Spots.Count);
            Assert.AreEqual(5, work.Spots.Distinct().Count());
            // The stallholders are extras 5, 6, 7, 33 and 34: each seed lands on a different stall.
            var taken = new[] { 5, 6, 7, 33, 34 }.Select(index => work.Spots[((index * 7) + 3) % work.Spots.Count]).ToArray();
            Assert.AreEqual(5, taken.Distinct().Count(), string.Join(", ", taken));
        }
    }
}
