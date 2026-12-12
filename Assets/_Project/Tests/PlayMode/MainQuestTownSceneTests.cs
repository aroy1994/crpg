using System.Collections;
using System.Linq;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.Unity.Content;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// T-4: the main quest in town. M2: Lady Thorne, Rook's questions, the leads (any two move on; Wren joins at the
    /// camp), entering the mine. M4: the news on returning, Sir Garrick's visit, Vance joining, and the first dream after
    /// a rest at the Lucky Strike.
    /// </summary>
    public class MainQuestTownSceneTests
    {
        private const string Quest = "quest.unwritten-door";

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameSession.Clear();
            yield return null;
        }

        internal static IEnumerator Go(string scene, string spawn)
        {
            var old = Object.FindAnyObjectByType<PartyController>();
            GameSession.Travel(scene, spawn);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == scene && Object.FindAnyObjectByType<PartyController>() != null
                && Object.FindAnyObjectByType<PartyController>() != old, scene);
            yield return null;
        }

        private static IEnumerator Play(string node, params string[] preferred)
        {
            StoryDirector.Instance.Queue(node);
            yield return Talk(node, preferred);
        }

        /// <summary>A new game that has just woken in the chapel (the opening is OpeningSceneTests' job).</summary>
        internal static PartyState AfterTheOpening()
        {
            var party = GameSession.NewGame(ContentSource.Registry.Get<Crpg.Data.BuildData>("build.quickstart-fighter").Clone());
            foreach (var flag in new[] { "flag.m1-start", "flag.m1-arrived", "flag.m1-blast", "flag.m1-marked", "flag.m1-escaped", "flag.m1-woke" })
            {
                party.Flags.Set(flag, true);
            }

            party.Quests.Start(Quest);
            party.Quests.SetStage(Quest, "summoned");
            HeroPointQuiet.ForSceneParty();
            return party;
        }

        [UnityTest]
        public IEnumerator M2_TwoOfThreeLeads_MoveTheQuestOn_WrenJoins_AndM2EndsInTheMine()
        {
            var party = AfterTheOpening();
            yield return Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            var copper = party.Purse.Copper;

            // Lady Thorne hires the player and names the leads; Rook rides in.
            yield return Play("Silverdell_LadyThorne", "I'll find them");
            Assert.IsTrue(party.Flags.GetBool("flag.m2-thorne-met"));
            Assert.IsTrue(party.Flags.GetBool("flag.rook-arrived"), "the inquisitor has arrived");
            Assert.AreEqual("leads", party.Quests.StageOf(Quest));
            Assert.AreEqual(copper + 1500, party.Purse.Copper, "fifteen crowns for an escort");

            // Rook's hearing, in the chapel: walking in starts it. The truth raises suspicion.
            yield return Go(SceneNames.Chapel, "chapel.door");
            yield return Talk("Rook's hearing", Prefer("Hold them out", "It said it had been waiting"));
            Assert.IsTrue(party.Flags.GetBool("flag.m2-rook-truth"));
            Assert.AreEqual(20, party.Standing.Get(StandingIds.Suspicion));
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");

            // Lead one: Captain Hale, paid. Wren joins.
            yield return Play("Silverdell_CaptainHale", "Fifteen crowns. Here.");
            Assert.IsTrue(party.Flags.GetBool("flag.m2-lead-hale"));
            Assert.IsTrue(party.Members.Any(m => m.Build.CompanionId == "companion.wren-ashby"), "Wren joins");
            Assert.AreEqual(1, party.Flags.GetInt("flag.m2-leads"));
            Assert.AreEqual("leads", party.Quests.StageOf(Quest), "one lead isn't enough");

            // Lead two: the debts, from Master Brack at the Assay House. Two leads move the quest on.
            yield return Play("Silverdell_LudoBrack", "Has anyone been asking");
            Assert.IsTrue(party.Flags.GetBool("flag.m2-lead-penn"));
            Assert.IsTrue(party.Flags.GetBool("flag.m2-leads-done"));
            Assert.AreEqual("enter-mine", party.Quests.StageOf(Quest));

            // The third lead still plays, and gives Brunna's map, without moving the quest back.
            yield return Play("Silverdell_Brunna", "not here to tell you it was gas", "find whoever did it first");
            Assert.IsTrue(party.Flags.GetBool("flag.m2-lead-brunna"));
            Assert.IsTrue(HasItem(party, "item.compact-map"));
            Assert.AreEqual(3, party.Flags.GetInt("flag.m2-leads"));
            Assert.AreEqual("enter-mine", party.Quests.StageOf(Quest));

            // Into the mine: M2 ends.
            yield return Go(SceneNames.MineUpperWorkings, "upper.from-town");
            yield return Talk("entering the mine", Prefer());
            Assert.IsTrue(party.Flags.GetBool("flag.m2-entered-mine"));
            Assert.AreEqual("upper-workings", party.Quests.StageOf(Quest));
        }

        [UnityTest]
        public IEnumerator M2_TheOtherBranches_WrenVolunteers_PennRefused_AndAnyTwoLeadsStillCount()
        {
            var party = AfterTheOpening();
            party.Flags.Set("flag.m1-smelled-powder", true);
            yield return Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return Play("Silverdell_LadyThorne", "What does it pay?");
            Assert.AreEqual("leads", party.Quests.StageOf(Quest));

            // Met in town before the hearing, Rook holds it on the spot. Hiding the hand is a Thievery check.
            yield return Play("Silverdell_Rook", "keep the marked palm");
            Assert.IsTrue(party.Flags.GetBool("flag.m2-rook-evaded"));
            Assert.IsTrue(party.Flags.GetBool("flag.m2-rook-questioned"));
            CollectionAssert.Contains(new[] { 0, 15 }, party.Standing.Get(StandingIds.Suspicion), "hidden, or caught hiding it");

            // Penn sent away: no lead, and he can be asked again.
            yield return Play("Silverdell_OsricPenn", "Who gains", "Keep your secrets");
            Assert.IsFalse(party.Flags.GetBool("flag.m2-penn-refused"));
            Assert.IsFalse(party.Flags.GetBool("flag.m2-lead-penn"));
            Assert.AreEqual(0, party.Flags.GetInt("flag.m2-leads"));

            // Hale unpaid: Wren volunteers.
            yield return Play("Silverdell_CaptainHale", "I can't pay that");
            Assert.IsTrue(party.Flags.GetBool("flag.m2-wren-volunteered"));
            Assert.IsFalse(party.Flags.GetBool("flag.m2-paid-company"));
            Assert.IsTrue(party.Members.Any(m => m.Build.CompanionId == "companion.wren-ashby"), "Wren joins anyway");

            // Brunna, with the powder the player smelled: the second lead.
            var brunna = party.Standing.Get("individual.brunna-ironvein");
            yield return Play("Silverdell_Brunna", "Lady Thorne sent me", "I smelled it too", "She'll answer for it");
            Assert.AreEqual(brunna + 15, party.Standing.Get("individual.brunna-ironvein"), "+10 for the powder, +5 for agreeing");
            Assert.IsTrue(party.Flags.GetBool("flag.m2-brunna-blamed-thorne"));
            Assert.AreEqual("enter-mine", party.Quests.StageOf(Quest), "Hale and Brunna are two leads");
        }

        [UnityTest]
        public IEnumerator M4_TheOtherBranches_TheBribe_VanceRefused_AndTheDreamRefused()
        {
            var party = AfterTheOpening();
            foreach (var flag in new[] { "flag.m2-thorne-met", "flag.m2-leads-done", "flag.m2-entered-mine", "flag.m3-done" })
            {
                party.Flags.Set(flag, true);
            }

            party.Quests.SetStage(Quest, "upper-workings");
            yield return Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return Talk("the news in town", Prefer());
            var copper = party.Purse.Copper;
            // Wren waits at the camp (recruited in M2): she hears about the silver anyway.
            party.AddToCamp(ContentSource.Registry.Get<Crpg.Data.BuildData>("build.wren-ashby").Clone());
            var wren = party.Standing.Get("companion.wren-ashby");
            yield return Talk("Sir Garrick's visit", Prefer("Take the purse"));
            Assert.IsTrue(party.Flags.GetBool("flag.m4-vane-bribe-taken"));
            Assert.AreEqual(copper + 5000, party.Purse.Copper, "fifty crowns of Raven silver");
            Assert.AreEqual(wren - 10, party.Standing.Get("companion.wren-ashby"), "Wren hears of it");
            Assert.Greater(party.Standing.Get("faction.house-blackwood"), 0);

            yield return Play("Silverdell_Vance", "sounds like a threat");
            Assert.IsTrue(party.Flags.GetBool("flag.m4-vance-refused"));
            Assert.IsTrue(party.Flags.GetBool("flag.vance-refused"), "refusing is final: he goes down alone");
            Assert.IsFalse(party.Members.Any(m => m.Build.CompanionId == "companion.aurelian-vance"));
            yield return null;
            Assert.IsFalse(Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude).Any(i => i.DisplayName == "Magister Aurelian Vance"), "gone from town");

            StoryDirector.Instance.Queue("Dream_FirstBargain", dream: true);
            yield return Talk("the first dream", Prefer("I want nothing from you"));
            Assert.IsTrue(party.Flags.GetBool("flag.m4-dream-refused"));
            Assert.IsFalse(party.MainCharacter.Build.StoryFeats.Contains("feat.hollow-strength"));
            Assert.AreEqual("deep-works", party.Quests.StageOf(Quest));
        }

        [UnityTest]
        public IEnumerator M4_TheMagisterArrives_VaneCalls_VanceJoins_AndTheFirstDreamOffersHollowStrength()
        {
            var party = AfterTheOpening();
            foreach (var flag in new[] { "flag.m2-thorne-met", "flag.m2-leads-done", "flag.m2-entered-mine", "flag.m3-done" })
            {
                party.Flags.Set(flag, true);
            }

            party.Quests.SetStage(Quest, "upper-workings");
            yield return Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);

            // Back in town: the news, then Sir Garrick's purse (refused).
            yield return Talk("the news in town", Prefer());
            Assert.IsTrue(party.Flags.GetBool("flag.m4-started"));
            Assert.IsTrue(party.Flags.GetBool("flag.vance-arrived"));
            Assert.AreEqual("magister", party.Quests.StageOf(Quest));
            var copper = party.Purse.Copper;
            yield return Talk("Sir Garrick's visit", Prefer("Keep your money"));
            Assert.IsTrue(party.Flags.GetBool("flag.m4-vane-refused"));
            Assert.AreEqual(copper, party.Purse.Copper, "no Blackwood silver");

            // Vance joins.
            yield return Play("Silverdell_Vance", "Agreed. Come with us.");
            Assert.IsTrue(party.Flags.GetBool("flag.m4-vance-joined"));
            Assert.IsTrue(party.Members.Any(m => m.Build.CompanionId == "companion.aurelian-vance"));
            Assert.AreEqual("magister", party.Quests.StageOf(Quest), "the dream is still to come");

            // A night at the Lucky Strike: the first dream, and the gift.
            var exploration = Object.FindAnyObjectByType<ExplorationController>();
            Warp(new Vector3(17f, 0f, 9f));
            yield return null;
            exploration.Tick();
            var outcome = exploration.Rest();
            Assert.IsTrue(outcome.Completed, outcome.WhyNot);
            yield return Talk("the first dream", Prefer("Accept the Mark's gift"));
            Assert.AreEqual("Dream_FirstBargain", StoryDirector.Instance.LastDream);
            Assert.IsTrue(party.Flags.GetBool("flag.m4-dream-accepted"));
            Assert.IsTrue(party.MainCharacter.Build.StoryFeats.Contains("feat.hollow-strength"));
            Assert.AreEqual("deep-works", party.Quests.StageOf(Quest), "M4 is done");
        }
    }
}
