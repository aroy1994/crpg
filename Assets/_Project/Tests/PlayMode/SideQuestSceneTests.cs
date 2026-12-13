using System.Collections;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.Unity.Content;
using Crpg.Unity.Dialogue;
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
    /// T-8: every outcome of the six side quests (S1-S6), played from the givers' hubs after M5. Checks are forced to
    /// pass (a natural 20) or fail (a natural 1) so each branch is certain.
    /// </summary>
    public class SideQuestSceneTests
    {
        private const string Completed = "completed";

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();

            // U-1: companion banter (C2's start, with Tobs along) would take over the conversation being tested.
            StoryDirector.BanterOn = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            StoryDirector.BanterOn = true;
            Time.timeScale = 1f;
            GameSession.Clear();
            yield return null;
        }

        /// <summary>After M5, in town, Tobin's rite and Rook's look at the hand already done.</summary>
        private static PartyState InTown(params string[] companionBuilds)
        {
            var party = BreachStorySceneTests.IntoTheBreach();
            foreach (var flag in new[] { "flag.m4-vane-visited", "flag.m4-vane-refused", "flag.m4-rook-noticed", "flag.m2-rook-questioned", "flag.m6-corvin-rite", "flag.m2-lead-brunna", "flag.m2-lead-penn", "flag.m2-paid-company" })
            {
                party.Flags.Set(flag, true);
            }

            foreach (var build in companionBuilds)
            {
                party.Add(ContentSource.Registry.Get<BuildData>(build).Clone());
            }

            party.Purse.Add(2000);
            return party;
        }

        private static IEnumerator ToTown()
        {
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            Dice(20);
        }

        private static void Dice(int face) => Object.FindAnyObjectByType<DialogueController>().Api.Dice = new ExplorationSceneTests.FixedDice(face);

        private static IEnumerator Play(string node, params string[] preferred)
        {
            StoryDirector.Instance.Queue(node);
            yield return Talk(node, Prefer(preferred));
        }

        private static void AssertDone(PartyState party, string questId, params string[] flags)
        {
            Assert.AreEqual(Completed, party.Quests.StateOf(questId), questId);
            foreach (var flag in flags)
            {
                Assert.IsTrue(party.Flags.GetBool(flag), flag);
            }
        }

        // ---- S1 Powder and Lies ----

        [UnityTest]
        public IEnumerator S1_TarrowNamesHarrow_AndGoesToTheCompact()
        {
            var party = InTown("build.wren-ashby");
            yield return ToTown();
            yield return Play("Silverdell_Brunna", "find out who sold");
            Assert.AreEqual("active", party.Quests.StateOf("quest.s1-powder"));
            yield return Play("S1_Pratt", "nine miners");
            Assert.IsTrue(party.Flags.GetBool("flag.s1-bill-found"));
            yield return Play("S1_Tarrow", "Say it now", "Compact");
            AssertDone(party, "quest.s1-powder", "flag.s1-tarrow-confessed", "flag.s1-tarrow-compact", "flag.s1-done");
        }

        [UnityTest]
        public IEnumerator S1_TarrowKeepsQuiet_AndGoesToLadyThornesCourt()
        {
            var party = InTown();
            yield return ToTown();
            yield return Play("Silverdell_Brunna", "find out who sold");
            Dice(1);
            yield return Play("S1_Pratt", "bills of sale");
            Assert.IsFalse(party.Flags.GetBool("flag.s1-bill-found"), "a failed check");
            yield return Play("S1_Pratt", "Five crowns");
            Assert.IsTrue(party.Flags.GetBool("flag.s1-bill-found"), "paying works when the checks fail");
            yield return Play("S1_Tarrow", "Say it now", "court");
            Assert.IsFalse(party.Flags.GetBool("flag.s1-tarrow-confessed"));
            AssertDone(party, "quest.s1-powder", "flag.s1-tarrow-court");
        }

        // ---- S2 Paper Debts ----

        private static IEnumerator LedgerInHand(PartyState party, string how)
        {
            yield return ToTown();
            yield return Play("Silverdell_LudoBrack", "get proof");
            Assert.AreEqual("active", party.Quests.StateOf("quest.s2-paper-debts"));
            yield return Play("S2_Desk", how);
            Assert.IsTrue(party.Flags.GetBool("flag.s2-ledger-taken"));
        }

        [UnityTest]
        public IEnumerator S2_PennExposed()
        {
            var party = InTown();
            yield return LedgerInHand(party, "take the ledger");
            yield return Play("Silverdell_OsricPenn", "Lady Thorne");
            AssertDone(party, "quest.s2-paper-debts", "flag.s2-penn-exposed", "flag.s2-ledger-stolen");
        }

        [UnityTest]
        public IEnumerator S2_PennBlackmailed_KeepsTheLedgerForM7()
        {
            var party = InTown();
            var purse = party.Purse.Copper;
            yield return LedgerInHand(party, "copy the pages");
            yield return Play("Silverdell_OsricPenn", "fifty crowns", "Pay, Penn");
            AssertDone(party, "quest.s2-paper-debts", "flag.s2-penn-blackmailed", "flag.s2-ledger-copied", "flag.s2-ledger-taken");
            Assert.AreEqual(purse + 5000, party.Purse.Copper);
        }

        [UnityTest]
        public IEnumerator S2_TakingACut_BurnsTheLedger()
        {
            var party = InTown();
            yield return LedgerInHand(party, "Wait for the clerk");
            yield return Play("Silverdell_OsricPenn", "Give me a share");
            AssertDone(party, "quest.s2-paper-debts", "flag.s2-penn-cut");
            Assert.IsFalse(party.Flags.GetBool("flag.s2-ledger-taken"), "no ledger, no proof in M7");
        }

        // ---- S3 The Quiet Sleep ----

        private static IEnumerator SleepersFound(PartyState party)
        {
            yield return ToTown();
            yield return Play("Silverdell_FatherTobin", "I'll help");
            Assert.AreEqual("active", party.Quests.StateOf("quest.s3-quiet-sleep"));
        }

        [UnityTest]
        public IEnumerator S3_TheRite_WithTheWardensRing()
        {
            var party = InTown();
            party.Standing.Set(StandingIds.Mark, 20, "test");
            yield return SleepersFound(party);
            Object.FindAnyObjectByType<DialogueController>().Api.GiveItem("item.warden-ring");
            yield return Play("Silverdell_FatherTobin", "old watchers");
            AssertDone(party, "quest.s3-quiet-sleep", "flag.s3-cure-rite");
            Assert.AreEqual(15, party.Standing.Get(StandingIds.Mark), "the rite takes 5 off the Mark");
            Assert.IsTrue(party.MainCharacter.Build.StoryFeats.Contains("feat.vigils-blessing"));
        }

        [UnityTest]
        public IEnumerator S3_Wakeroot_BrewedFromElsasNotes()
        {
            var party = InTown();
            party.Flags.Set("flag.s5-notes-read", true);
            yield return SleepersFound(party);
            yield return Play("Silverdell_FatherTobin", "how to make");
            AssertDone(party, "quest.s3-quiet-sleep", "flag.s3-cure-wakeroot");
        }

        [UnityTest]
        public IEnumerator S3_LockedAwayWithRook()
        {
            var party = InTown();
            party.Flags.Set("flag.s5-offered", true);
            party.Quests.Start("quest.s5-witch");
            yield return SleepersFound(party);
            yield return Play("Silverdell_Rook", "Lock them away");
            AssertDone(party, "quest.s3-quiet-sleep", "flag.s3-locked-away");
        }

        // ---- S4 Old Soldiers ----

        private static IEnumerator AtTheMill(PartyState party)
        {
            yield return ToTown();
            yield return Play("Silverdell_CaptainHale", "clear the road");
            Assert.AreEqual("active", party.Quests.StateOf("quest.s4-old-soldiers"));
            yield return Go(SceneNames.BurntMill, "burntmill.road");
            Dice(20);
        }

        [UnityTest]
        public IEnumerator S4_Recruited_WithWren()
        {
            var party = InTown("build.wren-ashby");
            yield return AtTheMill(party);
            yield return Play("S4_Holloway", "Wren can vouch");
            AssertDone(party, "quest.s4-old-soldiers", "flag.s4-recruited");
        }

        [UnityTest]
        public IEnumerator S4_Scattered()
        {
            var party = InTown();
            yield return AtTheMill(party);
            yield return Play("S4_Holloway", "Leave the vale");
            AssertDone(party, "quest.s4-old-soldiers", "flag.s4-scattered");
        }

        [UnityTest]
        public IEnumerator S4_WipedOut()
        {
            var party = InTown();
            yield return AtTheMill(party);
            Dice(1);
            yield return Play("S4_Holloway", "Come back to the Company", "Then we fight");
            yield return Fight("encounter.s4-burnt-mill", false);
            Assert.IsTrue(party.Flags.GetBool("flag.s4-beaten"));
            yield return Talk("after the mill fight", Prefer());
            AssertDone(party, "quest.s4-old-soldiers", "flag.s4-wiped-out");
        }

        // ---- S5 The Witch at the Woods' Edge ----

        private static IEnumerator ElsaFound(PartyState party)
        {
            yield return ToTown();
            yield return Play("Silverdell_Rook", "Why send me");
            Assert.IsTrue(party.Flags.GetBool("flag.s5-test-admitted"), "Rook admits it's a test");
            yield return null;
            Assert.IsTrue(Object.FindObjectsByType<Crpg.Unity.World.Interactable>(FindObjectsInactive.Exclude).Any(i => i.DisplayName == "Elsa Reed"), "Elsa appears at Reed's Hollow");
        }

        [UnityTest]
        public IEnumerator S5_ElsaTurnedIn()
        {
            var party = InTown("build.tobs");
            yield return ElsaFound(party);
            yield return Play("S5_Elsa", "Inquisitor's waiting");
            AssertDone(party, "quest.s5-witch", "flag.s5-elsa-handed", "flag.closed-ring-sign", "flag.s5-notes-read");
        }

        [UnityTest]
        public IEnumerator S5_ElsaHidden_AndRookLiedTo()
        {
            var party = InTown();
            yield return ElsaFound(party);
            yield return Play("S5_Elsa", "Hide");
            Assert.IsTrue(party.Flags.GetBool("flag.s5-elsa-hidden"));
            Assert.IsTrue(party.Members.Any(m => m.Inventory.AllItems.Any(i => i.Item.Id == "item.wakeroot")), "Elsa's wakeroot for S3");
            yield return Play("Silverdell_Rook", "Gone when I got there");
            AssertDone(party, "quest.s5-witch", "flag.closed-ring-sign");
        }

        // ---- Brother Kell's path (T-9) ----

        [UnityTest]
        public IEnumerator Kell_GoesToTheAshen()
        {
            var party = InTown();
            yield return ToTown();
            yield return Play("Silverdell_Kell", "Go with Rook");
            Assert.IsTrue(party.Flags.GetBool("flag.kell-ashen"));
        }

        [UnityTest]
        public IEnumerator Kell_SeesTheMark_AndStays()
        {
            var party = InTown();
            party.Standing.Set(StandingIds.Mark, 30, "test: the Mark shows");
            yield return ToTown();
            yield return Play("Silverdell_Kell", "Show him your hand");
            Assert.IsTrue(party.Flags.GetBool("flag.kell-saw-mark"));
            Assert.IsTrue(party.Flags.GetBool("flag.kell-stays"));
        }

        // ---- S6 The Tithe Barn ----

        [UnityTest]
        public IEnumerator S6_Mediated()
        {
            var party = InTown("build.wren-ashby");
            yield return ToTown();
            yield return Play("S6_Claim");
            Assert.AreEqual("active", party.Quests.StateOf("quest.s6-tithe-barn"));
            yield return Play("S6_Osgood", "see the grant");
            AssertDone(party, "quest.s6-tithe-barn", "flag.s6-mediated");
        }

        [UnityTest]
        public IEnumerator S6_SidedWithTheChurch()
        {
            var party = InTown("build.tobs");
            yield return ToTown();
            yield return Play("S6_Osgood", "The barn is the Bishop's");
            AssertDone(party, "quest.s6-tithe-barn", "flag.s6-church");
        }

        [UnityTest]
        public IEnumerator S6_SidedWithTheFarmers()
        {
            var party = InTown();
            yield return ToTown();
            Dice(1);
            yield return Play("S6_Will", "see the grant", "It's theirs");
            AssertDone(party, "quest.s6-tithe-barn", "flag.s6-farmers");
        }
    }
}
