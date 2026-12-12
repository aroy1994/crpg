using System.Collections;
using System.Linq;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.Unity.Content;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.MainQuestTownSceneTests;
using static Crpg.Tests.PlayMode.OpeningSceneTests;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// T-6: M7, the proof. Every claimant, the proof's strength, Vane and Harrow, Wren on the sale to Blackwood,
    /// Rook's three verdicts, the dreams and the end screen.
    /// </summary>
    public class ProofStorySceneTests
    {
        private const string Quest = "quest.unwritten-door";
        private const string Wren = "companion.wren-ashby";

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

        /// <summary>M6 done, the ward mended: back to Silverdell with the proof.</summary>
        private static PartyState BackWithTheProof(params string[] extraFlags)
        {
            var party = BreachStorySceneTests.IntoTheBreach();
            foreach (var flag in new[] { "flag.m4-vane-visited", "flag.m4-vane-refused", "flag.m6-entered", "flag.m6-vigil-passed", "flag.m6-horror-beaten", "flag.m6-ward-chosen", "flag.m6-ward-mended", "flag.m6-done" }.Concat(extraFlags))
            {
                party.Flags.Set(flag, true);
            }

            party.Quests.SetStage(Quest, "proof");
            return party;
        }

        private static void WithWren(PartyState party, int approval)
        {
            party.Add(ContentSource.Registry.Get<Crpg.Data.BuildData>("build.wren-ashby").Clone());
            party.Standing.Set(Wren, approval, "test");
        }

        private static IEnumerator StepInto(Vector3 at)
        {
            Assert.IsTrue(NavMesh.SamplePosition(at, out var hit, 4f, NavMesh.AllAreas), "walkable near " + at);
            foreach (var member in Object.FindAnyObjectByType<PartyController>().Members)
            {
                member.Agent.Warp(hit.position + new Vector3(0.6f * member.Slot, 0f, 0f));
            }

            yield return null;
        }

        /// <summary>Arrive, take the news, walk to the green: the council opens.</summary>
        private static IEnumerator ToTheCouncil(params string[] preferred)
        {
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            yield return StepInto(new Vector3(-6f, 0f, 0f));
            yield return Talk("the return", Prefer());
            yield return StepInto(new Vector3(-24f, 0f, 10f));
            yield return Talk("the council", Prefer(preferred));
        }

        [UnityTest]
        public IEnumerator ToLadyThorne_SolidProof_VaneArrested_RookClears_TheMendedDream()
        {
            var party = BackWithTheProof("flag.m5-vettel-custody");
            party.Flags.Set("flag.m3-miners-saved", 2);
            var coin = party.Purse.Copper;
            yield return ToTheCouncil("How strong", "Give it to Lady Thorne", "Cold. Nothing more.", "Say nothing");

            Assert.IsTrue(party.Flags.GetBool("flag.m7-proof-thorne"));
            Assert.AreEqual(2, party.Flags.GetInt("flag.m7-proof-strength"), "Vettel and a saved miner");
            Assert.IsFalse(party.Flags.GetBool("flag.m7-proof-thin"));
            Assert.IsFalse(party.Flags.GetBool("flag.m7-proof-strong"));
            Assert.AreEqual(coin + 6000, party.Purse.Copper);
            Assert.IsTrue(party.Flags.GetBool("flag.m7-vane-arrested"));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-rook-cleared"), "the same answer twice");
            Assert.IsTrue(party.Flags.GetBool("flag.m7-dream-seen"));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-done"));
            Assert.AreEqual(QuestStatus.Completed, party.Quests.StatusOf(Quest));
        }

        [UnityTest]
        public IEnumerator SoldToBlackwood_ThinProof_WrenFights_RookDenounces_ThePartnerDream()
        {
            var party = BackWithTheProof();
            WithWren(party, -20);
            party.Standing.Set(StandingIds.Suspicion, 60, "test");
            party.Standing.Set(StandingIds.Mark, 50, "test");
            yield return ToTheCouncil("Sell it to Sir Garrick");

            Assert.IsTrue(party.Flags.GetBool("flag.m7-proof-blackwood"));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-proof-thin"));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-vane-stays"));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-wren-turns"));
            Assert.IsFalse(party.Members.Any(m => m.Build.CompanionId == Wren), "Wren left the party");
            yield return Fight("encounter.m7-wren", false);
            Assert.IsTrue(party.Flags.GetBool("flag.m7-wren-fought"));
            yield return Talk("after Wren", Prefer("I'm not yours"));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-rook-denounced"));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-done"));
        }

        [UnityTest]
        public IEnumerator ToTheBank_StrongProof_SaleCancelled_RookWatchesAChangedAnswer()
        {
            var party = BackWithTheProof("flag.m5-vettel-custody", "flag.m5-tobs-witness", "flag.s2-ledger-taken", "flag.s1-tarrow-confessed");
            WithWren(party, 20);
            yield return ToTheCouncil("Show Factor Teague", "Give it to Factor Teague", "Cold. Nothing more.");

            Assert.IsTrue(party.Flags.GetBool("flag.m7-penn-exposed"));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-proof-bank"));
            Assert.AreEqual(4, party.Flags.GetInt("flag.m7-proof-strength"));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-proof-strong"));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-sale-cancelled"));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-vane-left"));
            Assert.IsTrue(party.Members.Any(m => m.Build.CompanionId == Wren), "Wren stays unless the proof is sold");
            Assert.IsTrue(party.Flags.GetBool("flag.m7-done"));
        }

        [UnityTest]
        public IEnumerator SoldToBlackwood_WrenFriendly_SheLeaves_TheChurchCourtIsNotCalled()
        {
            var party = BackWithTheProof("flag.m5-vettel-custody", "flag.m5-tobs-witness");
            WithWren(party, 20);
            party.Standing.Set(StandingIds.Suspicion, 30, "test");
            yield return ToTheCouncil("Sell it to Sir Garrick", "Ask the dead");

            Assert.IsTrue(party.Flags.GetBool("flag.m7-wren-left"));
            Assert.IsFalse(party.Flags.GetBool("flag.m7-wren-turns"));
            Assert.IsFalse(party.Members.Any(m => m.Build.CompanionId == Wren));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-rook-watched"), "curious suspicion");
            Assert.IsFalse(party.Flags.GetBool("flag.m7-vane-church-court"));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-done"));
        }
    }
}
