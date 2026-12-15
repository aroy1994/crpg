using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.UI.Party;
using Crpg.UI.Story;
using Crpg.Unity.Content;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.MainQuestTownSceneTests;
using static Crpg.Tests.PlayMode.OpeningSceneTests;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// BB-1 in the real Silverdell scene: the warning before the council, Blackwood's letter read out there, the end
    /// screen's new lines and last card, "Return to Silverdell" (the dream, then morning in the town), and the
    /// unsigned note after a rest at the Lucky Strike.
    /// </summary>
    public class StoryFixesBB1SceneTests
    {
        private const string Quest = "quest.unwritten-door";
        private const string CircleNote = "readable.circle-note";

        private readonly List<string> _toasts = new List<string>();

        /// <summary>Set by the screenshot run (MilestoneScreenshots.BB1) to photograph the cards on the way; null in a normal run.</summary>
        internal static System.Func<string, IEnumerator> Shot;

        private static IEnumerator Photo(string name)
        {
            if (Shot != null)
            {
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Shot(name);
            }
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            _toasts.Clear();
            StoryMessages.Posted += _toasts.Add;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            StoryMessages.Posted -= _toasts.Add;
            Time.timeScale = 1f;
            GameSession.Clear();
            yield return null;
        }

        /// <summary>M6 done, the ward mended: back to Silverdell with the proof (as ProofStorySceneTests).</summary>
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

        private static IEnumerator StepInto(Vector3 at)
        {
            Assert.IsTrue(NavMesh.SamplePosition(at, out var hit, 4f, NavMesh.AllAreas), "walkable near " + at);
            foreach (var member in Object.FindAnyObjectByType<PartyController>().Members)
            {
                member.Agent.Warp(hit.position + new Vector3(0.6f * member.Slot, 0f, 0f));
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator TheCouncil_Warns_ReadsBlackwoodsLetter_EndsOnHisCard_ThenMorningInSilverdell()
        {
            var party = BackWithTheProof("flag.m5-vettel-custody");
            // Vettel and a saved miner: proof solid enough for the arrest the last line of this test looks for.
            party.Flags.Set("flag.m3-miners-saved", 2);
            party.Quests.Start("quest.s1-powder");
            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            yield return StepInto(new Vector3(-6f, 0f, 0f));
            yield return Talk("the return", Prefer());
            var day = party.Clock.Day;

            // The green: the warning comes first, as a card listing what is unfinished. "Not yet" leaves it all open.
            yield return StepInto(new Vector3(-24f, 0f, 10f));
            var screens = Object.FindAnyObjectByType<PartyScreens>();
            // One line of narration comes before the card.
            yield return WaitFor(() =>
            {
                if (!screens.Reading.IsOpen && screens.Dialogue.IsWaitingOnLine)
                {
                    screens.Dialogue.Continue();
                }

                return screens.Reading.IsOpen;
            }, "the list of unfinished quests");
            StringAssert.Contains("Powder and Lies", screens.Reading.Text);
            StringAssert.Contains("Proof: +1", screens.Reading.Text);
            yield return Photo("BB-1-1");
            yield return Talk("the warning", Prefer("Not yet"));
            Assert.IsFalse(party.Flags.GetBool("flag.m7-council-begun"));
            Assert.IsFalse(party.Flags.GetBool("flag.m7-proof-given"));

            // Back to a claimant: the same warning, then the council itself, up to the end screen.
            StoryDirector.Instance.Queue("M7_Claimant");
            yield return WaitFor(() => DialogueController.IsAnyOpen, "the council");
            var read = new List<string>();
            var start = Time.realtimeSinceStartup;
            while (!screens.Ending.IsOpen && DialogueController.IsAnyOpen && Time.realtimeSinceStartup - start < 90f)
            {
                var panel = screens.Dialogue;
                if (screens.Reading.IsOpen)
                {
                    read.Add(screens.Reading.Text);
                    screens.Reading.Close();
                }
                else if (panel.IsWaitingOnLine)
                {
                    panel.Continue();
                }
                else if (panel.IsWaitingOnOptions)
                {
                    var texts = panel.Options.Select(o => o.Text).ToList();
                    var pick = texts.FindIndex(t => new[] { "Go to the council", "Give it to Lady Thorne", "Cold. Nothing more.", "Say nothing" }.Any(t.Contains));
                    panel.Choose(Math.Max(0, pick) + 1);
                }

                yield return null;
            }

            Assert.IsTrue(screens.Ending.IsOpen, "the end screen opens");
            Assert.IsTrue(read.Any(t => t == party.Library.Entry("readable.blackwood-council-thorne").Text), "Blackwood's letter is read at the council:\n" + string.Join("\n---\n", read));
            Assert.IsTrue(party.Library.HasFound("readable.blackwood-council-thorne"));
            Assert.AreEqual(1, party.Flags.GetInt("flag.proof-given-to"));
            Assert.IsTrue(party.Flags.GetBool("flag.lowmere-granted"));

            // The summary, with the two new lines; then the last card; the dream waits behind both.
            var patron = ContentSource.Registry.OfType<SettingsData>().Single(s => s.Ending != null).Ending.Patrons.Single(p => p.Id == "thorne");
            CollectionAssert.Contains(screens.Ending.Lines.ToList(), patron.Lowmere);
            CollectionAssert.Contains(screens.Ending.Lines.ToList(), patron.Debts);
            Assert.IsFalse(screens.Ending.OnLastCard);
            yield return null;
            yield return Photo("BB-1-2");
            screens.Ending.ShowLastCard();
            yield return null;
            Assert.IsTrue(screens.Ending.IsOpen);
            Assert.IsTrue(screens.Ending.OnLastCard);
            yield return Photo("BB-1-3");
            StringAssert.StartsWith("You did well, whatever you think of what you did.", screens.Ending.LastCardText);
            Assert.IsTrue(party.Library.HasFound("readable.blackwood-last-card"));
            Assert.IsFalse(party.Flags.GetBool("flag.m7-dream-seen"), "the card comes before the epilogue dream");
            Assert.IsTrue(party.Flags.GetBool("flag.m7-done"), "the ending is already settled");

            // "Return to Silverdell": the dream, then the next morning in the town.
            screens.Ending.Close();
            yield return Talk("the epilogue dream", Prefer());
            Assert.IsFalse(screens.Ending.IsOpen);
            Assert.IsTrue(party.Flags.GetBool("flag.m7-dream-seen"));
            Assert.AreEqual(SceneNames.Silverdell, SceneManager.GetActiveScene().name);
            Assert.AreEqual(7, party.Clock.Minutes % PartyClock.MinutesPerDay / 60, "morning");
            Assert.GreaterOrEqual(party.Clock.Day, day);
            Assert.AreEqual(QuestStatus.Completed, party.Quests.StatusOf(Quest));
            Assert.AreEqual(QuestStatus.Active, party.Quests.StatusOf("quest.s1-powder"), "the side quest is still open");

            // The vale is the player's again: the party stands in the town and a side quest's people still talk.
            Assert.IsNotNull(Object.FindAnyObjectByType<PartyController>().Leader);
            party.Purse.Add(1000);
            StoryDirector.Instance.Queue("S1_Pratt");
            yield return Talk("Pratt, after the end", Prefer("Five crowns"));
            Assert.IsTrue(party.Flags.GetBool("flag.s1-bill-found"));
            Assert.IsTrue(party.Flags.GetBool("flag.m7-vane-arrested"), "and the ending stands");
        }

        [UnityTest]
        public IEnumerator TheUnsignedNote_IsInThePack_AfterARestAtTheLuckyStrike_WithItsToast()
        {
            // BB-2: the first rest brings Harrow's riders, and the note is left once that night is settled
            // (NightBeforeSceneTests). Here the night is already over, so the rest is a quiet one.
            var party = BackWithTheProof("flag.m7-started", "flag.m7-council", "flag.night-before-started", "flag.night-before-done");
            foreach (var dream in ContentSource.Registry.OfType<DreamData>())
            {
                party.Quests.DreamsSeen.Add(dream.Id);
            }

            yield return Go(SceneNames.Silverdell, "silverdell.chapel");
            var exploration = Object.FindAnyObjectByType<ExplorationController>();
            Warp(new Vector3(17f, 0f, 9f));
            yield return null;
            exploration.Tick();
            Assert.AreEqual("area.lucky-strike", exploration.CurrentArea.Id);
            Assert.IsFalse(party.Flags.GetBool("flag.circle-note-found"));

            var outcome = exploration.Rest();
            Assert.IsTrue(outcome.Completed, outcome.WhyNot);

            Assert.IsTrue(party.Flags.GetBool("flag.circle-note-found"));
            Assert.IsTrue(HasItem(party, "item.circle-note"), "the note is in the pack");
            Assert.IsTrue(party.Library.HasFound(CircleNote));
            Assert.AreEqual(1, _toasts.Count(t => t == "Something has been left in your pack."), string.Join(" | ", _toasts));

            // The note opens to be read (after the night's own scene, if there is one), with the sign to study or put away.
            var screens = Object.FindAnyObjectByType<PartyScreens>();
            var shown = false;
            var start = Time.realtimeSinceStartup;
            yield return WaitFor(() => DialogueController.IsAnyOpen, "the note's scene");
            while (Time.realtimeSinceStartup - start < 60f && !(shown && !DialogueController.IsAnyOpen))
            {
                var panel = screens.Dialogue;
                if (screens.Reading.IsOpen)
                {
                    shown |= screens.Reading.Text.StartsWith("You were nearest when the hill opened.", StringComparison.Ordinal);
                    screens.Reading.Close();
                }
                else if (panel.IsWaitingOnLine)
                {
                    panel.Continue();
                }
                else if (panel.IsWaitingOnOptions)
                {
                    var texts = panel.Options.Select(o => o.Text).ToList();
                    panel.Choose(Math.Max(0, texts.FindIndex(t => t.Contains("Fold it away"))) + 1);
                }

                yield return null;
            }

            Assert.IsTrue(shown, "the note is shown to be read");
            Assert.IsFalse(DialogueController.IsAnyOpen);
            Assert.IsFalse(party.Flags.GetBool("flag.circle-sign-named"), "putting it away names nothing");
        }
    }
}
