using System.Collections;
using System.Linq;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.MainQuestTownSceneTests;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// T-9: the end of the main quest, played four ways so that every proof choice, every proof-strength band and both
    /// ward choices come up at least once: the ward in the Breach, a real save and load, then the council in Silverdell
    /// and the end screen, with a second save and load at the end. Earlier milestones have their own scene tests.
    /// </summary>
    public class PlaythroughSceneTests
    {
        private const string Quest = "quest.unwritten-door";

        public enum Band
        {
            Thin,
            Solid,
            Strong,
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Thorne_StrongProof_WardMended() => Run("Give it to Lady Thorne", "flag.m7-proof-thorne", Band.Strong, true, "flag.m7-harwick-came");

        [UnityTest]
        public IEnumerator Church_SolidProof_WardBroken() => Run("Give it to Bishop Anselm", "flag.m7-proof-church", Band.Solid, false, "flag.m7-vane-church-court");

        [UnityTest]
        public IEnumerator Bank_ThinProof_WardMended() => Run("Give it to Factor Teague", "flag.m7-proof-bank", Band.Thin, true, "flag.m7-vane-stays");

        [UnityTest]
        public IEnumerator Blackwood_StrongProof_WardBroken() => Run("Sell it to Sir Garrick", "flag.m7-proof-blackwood", Band.Strong, false, "flag.m7-blackwood-remembers");

        private static IEnumerator Run(string choice, string choiceFlag, Band band, bool mend, string consequenceFlag)
        {
            // The Breach, with the Vigil and the horror behind the party: the ward choice.
            var party = BreachStorySceneTests.IntoTheBreach();
            foreach (var flag in new[] { "flag.m4-vane-visited", "flag.m4-vane-refused", "flag.m6-corvin-rite", "flag.m6-entered", "flag.m6-vigil-passed", "flag.m6-horror-beaten" })
            {
                party.Flags.Set(flag, true);
            }

            party.Standing.Set(StandingIds.Mark, 25, "test: marked in M1-M5");
            Seed(party, band);
            yield return Go(SceneNames.MineBreach, "breach.from-deep");
            StoryDirector.Instance.Queue("M6_WardChoice");
            yield return Talk("the ward stone", Prefer(mend ? "Mend the ward" : "Break it"));
            Assert.AreEqual(mend, party.Flags.GetBool("flag.m6-ward-mended"), "mended");
            Assert.AreEqual(!mend, party.Flags.GetBool("flag.m6-ward-broken"), "broken");
            Assert.IsTrue(party.Flags.GetBool("flag.m6-done"));
            Assert.AreEqual("proof", party.Quests.StageOf(Quest));

            // Save in the Breach and load it back.
            party = null;
            yield return SaveAndLoad();
            party = GameSession.PartyForScene();
            Assert.IsTrue(party.Flags.GetBool(mend ? "flag.m6-ward-mended" : "flag.m6-ward-broken"), "the ward choice survives a load");
            Assert.AreEqual("proof", party.Quests.StageOf(Quest));

            // Silverdell: the return, the council and the choice.
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            yield return Step(new Vector3(-6f, 0f, 0f));
            yield return Talk("the return", Prefer());
            yield return Step(new Vector3(-24f, 0f, 10f));
            yield return Talk("the council", Prefer("How strong", choice, "Cold. Nothing more.", "Say nothing", "I'm not yours", "Then go"));

            Assert.IsTrue(party.Flags.GetBool(choiceFlag), choiceFlag);
            Assert.AreEqual(band == Band.Thin, party.Flags.GetBool("flag.m7-proof-thin"), "thin band");
            Assert.AreEqual(band == Band.Strong, party.Flags.GetBool("flag.m7-proof-strong"), "strong band");
            Assert.IsTrue(party.Flags.GetBool(consequenceFlag), consequenceFlag);
            Assert.IsTrue(party.Flags.GetBool("flag.m7-done"));
            Assert.AreEqual(QuestStatus.Completed, party.Quests.StatusOf(Quest));
            var stages = ContentSourceStages();
            var journal = party.Quests.Progress(Quest).Entries.Select(e => e.Text).ToList();
            Assert.IsTrue(journal.Contains(stages.Last()), "the journal reached the last stage");

            // And the finished story saves and loads.
            yield return SaveAndLoad();
            var loaded = GameSession.PartyForScene();
            Assert.IsTrue(loaded.Flags.GetBool(choiceFlag));
            Assert.AreEqual(QuestStatus.Completed, loaded.Quests.StatusOf(Quest));
        }

        /// <summary>The evidence for a band: thin is 0-1 sources, solid 2-3, strong 4 or more (M7_Given).</summary>
        private static void Seed(PartyState party, Band band)
        {
            var sources = band == Band.Thin ? 0 : band == Band.Solid ? 2 : 4;
            var flags = new[] { "flag.m5-vettel-custody", "flag.s2-ledger-taken", "flag.s1-tarrow-confessed", "flag.m5-tobs-witness" };
            foreach (var flag in flags.Take(sources))
            {
                party.Flags.Set(flag, true);
            }
        }

        private static string[] ContentSourceStages() =>
            Crpg.Unity.Content.ContentSource.Registry.Get<Crpg.Data.QuestData>(Quest).Stages.Select(s => s.Journal).ToArray();

        private static IEnumerator SaveAndLoad()
        {
            var service = SaveService.Instance;
            var before = Object.FindAnyObjectByType<PartyController>();
            var old = GameSession.Party;
            service.QuickSave();
            yield return WaitFor(() => service.Slots.Quicksave() != null, "the quicksave");
            Assert.IsNull(service.Load(service.Slots.Quicksave()));
            yield return WaitFor(() => GameSession.Party != old && Object.FindAnyObjectByType<PartyController>() != null && Object.FindAnyObjectByType<PartyController>() != before, "the load");
            yield return null;
            yield return null;
        }

        private static IEnumerator Step(Vector3 at)
        {
            Assert.IsTrue(NavMesh.SamplePosition(at, out var hit, 4f, NavMesh.AllAreas), "walkable near " + at);
            foreach (var member in Object.FindAnyObjectByType<PartyController>().Members)
            {
                member.Agent.Warp(hit.position + new Vector3(0.6f * member.Slot, 0f, 0f));
            }

            yield return null;
        }
    }
}
