using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Unity.Content;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Exploration;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.MainQuestTownSceneTests;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// T-7: the companion quests (C1 Wren, C2 Tobs, C3 Vance) and banter. Banter is on for these tests: each quest
    /// opens with a companion scene the director plays by itself.
    /// </summary>
    public class CompanionQuestSceneTests
    {
        private const string Wren = "companion.wren-ashby";
        private const string Tobs = "companion.tobias-underhill";

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            StoryDirector.BanterOn = true;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            StoryDirector.BanterOn = false;
            Time.timeScale = 1f;
            GameSession.Clear();
            yield return null;
        }

        /// <summary>After M5, before the Breach, back in town with the given companions.</summary>
        private static PartyState AfterM5(params (string build, int approval)[] companions)
        {
            var party = BreachStorySceneTests.IntoTheBreach();
            party.Flags.Set("flag.m4-vane-visited", true);
            party.Flags.Set("flag.m4-vane-refused", true);
            foreach (var (build, approval) in companions)
            {
                var member = ContentSource.Registry.Get<BuildData>(build).Clone();
                party.Add(member);
                party.Standing.Set(member.CompanionId, approval, "test");
            }

            return party;
        }

        private static void Give(string itemId) => Object.FindAnyObjectByType<DialogueController>().Api.GiveItem(itemId);

        private static IEnumerator Play(string node, params string[] preferred)
        {
            StoryDirector.Instance.Queue(node);
            yield return Talk(node, Prefer(preferred));
        }

        [UnityTest]
        public IEnumerator WrensQuest_StartsWhenLoyal_AndEndsInADuel()
        {
            var party = AfterM5(("build.wren-ashby", 35));
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            yield return Talk("Wren's quest begins", Prefer("together"));
            Assert.IsTrue(party.Flags.GetBool("flag.c1-started"));

            yield return Play("C1_Harrow", "Draw on him");
            Assert.IsTrue(party.Flags.GetBool("flag.c1-harrow-confronted"));
            yield return Fight("encounter.c1-harrow", false);
            Assert.IsTrue(party.Flags.GetBool("flag.c1-harrow-beaten"));
            yield return Talk("after the duel", Prefer());
            Assert.IsTrue(party.Flags.GetBool("flag.c1-duel"));
            Assert.IsTrue(party.Flags.GetBool("flag.c1-done"));
        }

        [UnityTest]
        public IEnumerator WrensQuest_LadyThornesJustice_WithTheLedger()
        {
            var party = AfterM5(("build.wren-ashby", 35));
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            yield return Talk("Wren's quest begins", Prefer());
            Give("item.banner-ledger");
            yield return Play("C1_Harrow", "Lady Thorne's court");
            Assert.IsTrue(party.Flags.GetBool("flag.c1-justice"));
            Assert.IsTrue(party.Flags.GetBool("flag.c1-done"));
        }

        [UnityTest]
        public IEnumerator TobsReturnsTheTags_AndTestifies()
        {
            var party = AfterM5(("build.tobs", 10));
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            yield return Talk("Tobs's quest begins", Prefer("take them home"));
            Assert.IsTrue(party.Flags.GetBool("flag.c2-started"));
            Give("item.sealed-order");

            yield return Play("C2_Hester", "Give her Lady Thorne's order");
            yield return Play("C2_Gerta");
            yield return Play("C2_Hamm");
            Assert.AreEqual(3, party.Flags.GetInt("flag.c2-doors"));
            Assert.IsTrue(party.Flags.GetBool("flag.c2-doors-done"));
            Assert.IsTrue(party.Flags.GetBool("flag.c2-order-given"));

            yield return Play("C2_Fletch", "you testify");
            Assert.IsTrue(party.Flags.GetBool("flag.c2-testify"));
            Assert.IsTrue(party.Flags.GetBool("flag.m5-tobs-witness"), "a witness for M7");
            Assert.IsTrue(party.Flags.GetBool("flag.c2-done"));
        }

        [UnityTest]
        public IEnumerator TobsUnderLeverage_WontTestify_AndRuns()
        {
            var party = AfterM5(("build.tobs", 10));
            party.Flags.Set("flag.m5-tobs-leverage", true);
            party.Flags.Set("flag.c2-started", true);
            party.Flags.Set("flag.c2-doors-done", true);
            party.Quests.BanterSeen.Add("banter.c2-start");
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            yield return Play("C2_Fletch", "you testify", "Run, if that's what you need");
            Assert.IsFalse(party.Flags.GetBool("flag.c2-testify"), "leverage locks testifying");
            Assert.IsTrue(party.Flags.GetBool("flag.c2-ran"));
            Assert.IsFalse(party.Members.Any(m => m.Build.CompanionId == Tobs));
        }

        [UnityTest]
        public IEnumerator VancesMargin_PlaysAtARest_AndHelpingHimGrantsTheGift()
        {
            var party = AfterM5(("build.vance", 10));
            // M7's return and council are the M7 tests' job.
            // BB-2: the first rest after M6 belongs to the night raid; this is a later night.
            foreach (var flag in new[] { "flag.m6-done", "flag.ward-fragment-taken", "flag.c3-started", "flag.m7-started", "flag.m7-council", "flag.night-before-started", "flag.night-before-done" })
            {
                party.Flags.Set(flag, true);
            }

            foreach (var dream in ContentSource.Registry.OfType<DreamData>())
            {
                party.Quests.DreamsSeen.Add(dream.Id);
            }

            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            var exploration = Object.FindAnyObjectByType<ExplorationController>();
            Warp(new Vector3(17f, 0f, 9f));
            yield return null;
            exploration.Tick();
            var outcome = exploration.Rest();
            Assert.IsTrue(outcome.Completed, outcome.WhyNot);
            yield return Talk("the locked margin", Prefer("Go on"));
            Assert.IsTrue(party.Flags.GetBool("flag.c3-helped"));
            Assert.IsTrue(party.Flags.GetBool("flag.c3-vance-darker"));
            Assert.IsTrue(party.MainCharacter.Build.StoryFeats.Contains("feat.margin-reader"));
            Assert.AreEqual("waiting", party.Quests.StageOf("quest.c3-locked-margin"));
        }

        [UnityTest]
        public IEnumerator Banter_PlaysOnEnteringAnArea_WithBothCompanions()
        {
            var party = AfterM5(("build.wren-ashby", 10), ("build.tobs", 10));
            party.Flags.Set("flag.c2-started", true);
            party.Quests.BanterSeen.Add("banter.c2-start");
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            Warp(new Vector3(26f, 0f, -24f));
            yield return Talk("camp banter", Prefer());
            Assert.IsTrue(party.Quests.BanterSeen.Contains("banter.wren-tobs-camp"));
        }
    }
}
