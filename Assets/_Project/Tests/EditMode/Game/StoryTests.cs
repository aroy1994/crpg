using System;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Dialogue;
using Crpg.Game.Party;
using Crpg.Game.Saves;
using Crpg.Game.Story;
using Crpg.Rules.Dice;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>M5: quests and the journal model, companions joining, leaving and swapping, suspicion, and dreams.</summary>
    public class StoryTests
    {
        private const string Quest = "quest.test-missing-patrol";
        private const string BoxFlag = "flag.test-strongbox-opened";
        private const string CacheFlag = "flag.test-cellar-cache-found";
        private const string Sellsword = "companion.test-sellsword";
        private const string Dream = "dream.test-whispers";

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static PartyState FullParty()
        {
            var party = new PartyState(Registry);
            foreach (var id in new[] { "build.hero", "build.wren-ashby", "build.tobs", "build.vance" })
            {
                party.Add(Registry.Get<BuildData>(id).Clone());
            }

            return party;
        }

        private static DialogueApi Api(PartyState party) => new DialogueApi(party, new ScriptedDiceRoller());

        private static PartyState RoundTrip(PartyState party)
        {
            var header = new SaveHeader { Name = "M5", Kind = SaveKind.Manual, SavedAtUtc = new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc) };
            var scene = new SceneState { Scene = "Test_Movement", Location = "Test grounds", Camera = new CameraState() };
            var save = SaveWriter.Write(party, new Crpg.Game.Inventory.LootPile(), header, scene, "0.1.0-test");
            return SaveReader.Read(SaveFormat.Parse(SaveFormat.Text(save)), Registry).Party;
        }

        // ---- The test quest's data ----

        [Test]
        public void TheTestQuest_LoadsWithTwoStagesAndRewards()
        {
            var quest = Registry.Get<QuestData>(Quest);
            Assert.AreEqual(2, quest.Stages.Count);
            Assert.AreEqual(2, quest.Stages[0].Objectives.Count);
            Assert.AreEqual("report", quest.Stages[0].NextStageWhenDone);
            Assert.AreEqual(60, quest.Rewards.Experience);
            Assert.IsNotNull(Registry.Get<DreamData>(Dream));
        }

        // ---- Quest commands and the journal model ----

        [Test]
        public void QuestStart_IsActiveAtTheFirstStage_WithAJournalEntry()
        {
            var party = FullParty();
            var api = Api(party);
            var events = new System.Collections.Generic.List<QuestEvent>();
            party.Quests.Changed += events.Add;

            Assert.AreEqual("not_started", api.QuestState(Quest));
            Assert.AreEqual(string.Empty, api.QuestStageOf(Quest));
            api.QuestStart(Quest);

            Assert.AreEqual("active", api.QuestState(Quest));
            Assert.AreEqual("find", api.QuestStageOf(Quest));
            Assert.AreEqual(1, party.Quests.Progress(Quest).Entries.Count);
            Assert.AreEqual(QuestEventKind.Started, events[0].Kind);
            Assert.AreEqual(1, party.Quests.WithStatus(QuestStatus.Active).Count());
        }

        [Test]
        public void Objectives_TickOffFromCommandsAndFlags_AndTheStageMovesOnWhenTheRequiredOnesAreDone()
        {
            var party = FullParty();
            var api = Api(party);
            api.QuestStart(Quest);

            party.Flags.Set(CacheFlag, true);
            Assert.IsTrue(party.Quests.Objectives(Quest).Single(o => o.objective.Id == "find-hiding-place").done);
            Assert.AreEqual("find", api.QuestStageOf(Quest), "the optional objective alone doesn't move the stage on");

            party.Flags.Set(BoxFlag, true);
            Assert.AreEqual("report", api.QuestStageOf(Quest));
            Assert.IsFalse(party.Quests.Objectives(Quest).Single().done);

            api.QuestObjective(Quest, "report-to-marsh");
            Assert.IsTrue(party.Quests.Objectives(Quest).Single().done);
            Assert.Throws<ArgumentException>(() => api.QuestObjective(Quest, "no-such-objective"));
        }

        [Test]
        public void AFlagSetBeforeTheQuestStarts_StillCounts()
        {
            var party = FullParty();
            party.Flags.Set(BoxFlag, true);
            Api(party).QuestStart(Quest);
            Assert.AreEqual("report", party.Quests.StageOf(Quest));
        }

        [Test]
        public void QuestStage_MovesToTheStage_AndRejectsUnknownStages()
        {
            var party = FullParty();
            var api = Api(party);
            api.QuestStage(Quest, "report");
            Assert.AreEqual("active", api.QuestState(Quest), "moving to a stage starts the quest");
            Assert.AreEqual("report", api.QuestStageOf(Quest));
            Assert.Throws<ArgumentException>(() => api.QuestStage(Quest, "nowhere"));
            Assert.Throws<ArgumentException>(() => api.QuestStart("quest.no-such-quest"));
        }

        [Test]
        public void QuestComplete_PaysTheRewards_ToEveryoneIncludingTheCamp()
        {
            var party = FullParty();
            var api = Api(party);
            api.JoinParty(Sellsword);
            var lines = new System.Collections.Generic.List<string>();
            api.Report = lines.Add;
            var copper = party.Purse.Copper;
            var heroPoints = party.MainCharacter.HeroPoints.Current;
            api.QuestStart(Quest);

            api.QuestComplete(Quest);

            Assert.AreEqual("completed", api.QuestState(Quest));
            Assert.IsTrue(party.Members.All(m => m.Experience == 60));
            Assert.AreEqual(60, party.Camp.Single().Experience, "waiting companions still get XP");
            Assert.AreEqual(copper + 500, party.Purse.Copper);
            Assert.AreEqual(5, party.Standing.Get("faction.grey-company"));
            Assert.AreEqual(Math.Min(heroPoints + 1, 3), party.MainCharacter.HeroPoints.Current);
            Assert.IsTrue(lines.Any(l => l.StartsWith("Reward:")));

            api.QuestComplete(Quest);
            Assert.AreEqual(copper + 500, party.Purse.Copper, "a quest pays once");
        }

        [Test]
        public void QuestFail_FailsAnActiveQuestOnly()
        {
            var party = FullParty();
            var api = Api(party);
            api.QuestFail(Quest);
            Assert.AreEqual("not_started", api.QuestState(Quest));
            api.QuestStart(Quest);
            api.QuestFail(Quest);
            Assert.AreEqual("failed", api.QuestState(Quest));
            Assert.AreEqual(1, party.Quests.WithStatus(QuestStatus.Failed).Count());
            Assert.AreEqual(2, party.Quests.Progress(Quest).Entries.Count);
        }

        [Test]
        public void TheQuestChain_SurvivesSaveAndLoad_AtEachStage()
        {
            var party = FullParty();
            var api = Api(party);

            party = RoundTrip(party);
            Assert.AreEqual("not_started", party.Quests.StateOf(Quest));

            Api(party).QuestStart(Quest);
            party.Flags.Set(CacheFlag, true);
            party = RoundTrip(party);
            Assert.AreEqual("find", party.Quests.StageOf(Quest));
            Assert.IsTrue(party.Quests.Objectives(Quest).Single(o => o.objective.Id == "find-hiding-place").done);

            party.Flags.Set(BoxFlag, true);
            party = RoundTrip(party);
            Assert.AreEqual("report", party.Quests.StageOf(Quest));
            Assert.AreEqual(2, party.Quests.Progress(Quest).Entries.Count);

            Api(party).QuestComplete(Quest);
            party = RoundTrip(party);
            Assert.AreEqual("completed", party.Quests.StateOf(Quest));
        }

        [Test]
        public void UnknownQuestsInASave_AreKeptAndWrittenBack()
        {
            var party = FullParty();
            var section = new JObject
            {
                ["quests"] = new JObject { ["quest.from-a-missing-pack"] = new JObject { ["status"] = "Active", ["stage"] = "x" } },
                ["dreamsSeen"] = new JArray(Dream),
            };
            var missing = new System.Collections.Generic.List<string>();
            party.Quests.Import(section, missing);

            CollectionAssert.AreEqual(new[] { "quest.from-a-missing-pack" }, missing);
            Assert.IsTrue(party.Quests.DreamsSeen.Contains(Dream));
            Assert.AreEqual("x", (string)party.Quests.Export()["quests"]["quest.from-a-missing-pack"]["stage"]);
        }

        // ---- Companions joining, leaving and the camp ----

        [Test]
        public void JoinParty_GoesToCamp_WhenThePartyIsFull()
        {
            var party = FullParty();
            var api = Api(party);
            api.JoinParty(Sellsword);

            Assert.AreEqual(4, party.Members.Count);
            Assert.AreEqual(Sellsword, party.Camp.Single().Build.CompanionId);
            Assert.IsTrue(party.Standing.HasMet(Sellsword));
            Assert.AreEqual("Brann Holt is already with you.", party.JoinParty(Sellsword));
        }

        [Test]
        public void JoinParty_JoinsDirectly_WhenThereIsRoom()
        {
            var party = new PartyState(Registry);
            party.Add(Registry.Get<BuildData>("build.hero").Clone());
            Api(party).JoinParty(Sellsword);
            Assert.AreEqual(2, party.Members.Count);
            Assert.AreEqual(0, party.Camp.Count);
        }

        [Test]
        public void ApprovalChanges_SkipCompanionsAtCamp_WhoDidntWitnessTheChoice()
        {
            var party = FullParty();
            var api = Api(party);
            api.JoinParty(Sellsword);

            api.ChangeStanding(Sellsword, 10);
            api.ChangeStanding("companion.wren-ashby", 10);

            Assert.AreEqual(Registry.Get<CompanionData>(Sellsword).ApprovalStart, party.Standing.Get(Sellsword));
            Assert.AreEqual(Registry.Get<CompanionData>("companion.wren-ashby").ApprovalStart + 10, party.Standing.Get("companion.wren-ashby"));
        }

        [Test]
        public void Swap_OnlyAtCamp_AndNeverTheMainCharacter()
        {
            var party = FullParty();
            Api(party).JoinParty(Sellsword);
            var wren = party.Members.Single(m => m.Build.CompanionId == "companion.wren-ashby");
            var brann = party.Camp.Single();

            Assert.IsNotNull(party.WhyCantSwap(wren, brann, false));
            Assert.IsNotNull(party.WhyCantSwap(party.MainCharacter, brann, true));
            Assert.IsNotNull(party.WhyCantSwap(null, brann, true), "the party is full");

            var slot = party.Members.ToList().IndexOf(wren);
            party.Swap(wren, brann, true);
            Assert.AreSame(brann, party.Members[slot], "the newcomer takes the same slot");
            Assert.AreSame(wren, party.Camp.Single());

            party.Swap(party.Members.Single(m => m.Build.CompanionId == "companion.tobias-underhill"), null, true);
            Assert.AreEqual(3, party.Members.Count);
            Assert.AreEqual(2, party.Camp.Count);
            party.Swap(null, wren, true);
            Assert.AreEqual(4, party.Members.Count);
        }

        [Test]
        public void TheCamp_SurvivesSaveAndLoad()
        {
            var party = FullParty();
            Api(party).JoinParty(Sellsword);
            party.AwardExperience(30);

            var loaded = RoundTrip(party);

            Assert.AreEqual(4, loaded.Members.Count);
            Assert.AreEqual(Sellsword, loaded.Camp.Single().Build.CompanionId);
            Assert.AreEqual(30, loaded.Camp.Single().Experience);
        }

        [Test]
        public void LeaveParty_RemovesTheCompanionForGood()
        {
            var party = FullParty();
            var api = Api(party);
            api.LeaveParty("companion.wren-ashby");

            Assert.AreEqual(3, party.Members.Count);
            Assert.IsTrue(party.Standing.HasLeft("companion.wren-ashby"));
            Assert.AreEqual("Wren Ashby has left for good.", party.JoinParty("companion.wren-ashby"));

            api.JoinParty(Sellsword);
            api.LeaveParty(Sellsword);
            Assert.IsFalse(party.Members.Concat(party.Camp).Any(m => m.Build.CompanionId == Sellsword));
        }

        // ---- Suspicion and hiding the Mark ----

        [Test]
        public void Suspicion_IsHidden_ClampedAndStaged()
        {
            var party = FullParty();
            var api = Api(party);
            Assert.AreEqual(StandingKind.Suspicion, party.Standing.KindOf(StandingIds.Suspicion));
            Assert.AreEqual(0, api.SuspicionStage());

            api.ChangeSuspicion(-10);
            Assert.AreEqual(0, party.Standing.Get(StandingIds.Suspicion), "never below 0");
            api.ChangeSuspicion(25);
            Assert.AreEqual(1, api.SuspicionStage());
            api.ChangeSuspicion(25);
            Assert.AreEqual(2, api.SuspicionStage());
            api.ChangeSuspicion(100);
            Assert.AreEqual(100, party.Standing.Get(StandingIds.Suspicion), "never above 100");
            Assert.AreEqual(3, api.SuspicionStage());
            Assert.AreEqual("suspicion-stage.hunting", party.Standing.SuspicionStageId);
        }

        [Test]
        public void Suspicion_RisesEachDayInTown_OnlyWhileTheMarkShows()
        {
            var party = FullParty();
            var perDay = Registry.OfType<SettingsData>().Single(s => s.Standing != null).Standing.SuspicionPerDay;

            party.Standing.SuspicionDays(3, party.MarkVisible, true);
            Assert.AreEqual(0, party.Standing.Get(StandingIds.Suspicion), "the Mark doesn't show at stage 0");

            party.Standing.Change(StandingIds.Mark, 40, "test");
            Assert.IsTrue(party.MarkVisible);
            party.Standing.SuspicionDays(3, party.MarkVisible, false);
            Assert.AreEqual(0, party.Standing.Get(StandingIds.Suspicion), "only in town");
            party.Standing.SuspicionDays(3, party.MarkVisible, true);
            Assert.AreEqual(3 * perDay, party.Standing.Get(StandingIds.Suspicion));
        }

        [Test]
        public void HidingTheMark_ByContentOrByWornGloves()
        {
            var party = FullParty();
            var api = Api(party);
            party.Standing.Change(StandingIds.Mark, 40, "test");
            Assert.IsTrue(api.MarkVisible());

            api.HideMark(true);
            Assert.IsFalse(api.MarkVisible());
            api.HideMark(false);
            Assert.IsTrue(api.MarkVisible());

            Assert.IsTrue(Registry.Get<ItemData>("item.healers-gloves").HidesMark);
            Assert.IsFalse(Registry.Get<ItemData>("item.longsword").HidesMark);
        }

        // ---- Dreams ----

        [Test]
        public void Dreams_PickTheEligibleDream_OnceOnly()
        {
            var party = FullParty();
            Assert.IsNull(Dreams.Pick(party), "T-4: the test dream never plays in a real game");
            party.Flags.Set("flag.test-dreams", true);
            var dream = Dreams.Pick(party);
            Assert.AreEqual(Dream, dream.Id);
            Assert.AreEqual("TestDream_Whispers", dream.YarnNode);

            Dreams.Dreamt(dream, party);
            Assert.IsNull(Dreams.Pick(party), "a once-only dream doesn't come back");
            Assert.IsTrue(RoundTrip(party).Quests.DreamsSeen.Contains(Dream), "dreams dreamt are saved");
        }

        [Test]
        public void Dreams_RespectMarkStageFlagsAndQuests()
        {
            var party = FullParty();
            var dream = new DreamData { Id = "dream.check", YarnNode = "X", MinMarkStage = 1, MaxMarkStage = 2 };
            Assert.IsFalse(Dreams.IsEligible(dream, party));
            party.Standing.Change(StandingIds.Mark, 40, "test");
            Assert.IsTrue(Dreams.IsEligible(dream, party));

            dream.RequiresFlags.Add(BoxFlag);
            Assert.IsFalse(Dreams.IsEligible(dream, party));
            party.Flags.Set(BoxFlag, true);
            Assert.IsTrue(Dreams.IsEligible(dream, party));

            dream.RequiresQuests.Add(Quest);
            Assert.IsFalse(Dreams.IsEligible(dream, party));
            party.Quests.Complete(Quest);
            Assert.IsTrue(Dreams.IsEligible(dream, party));
        }
    }
}
