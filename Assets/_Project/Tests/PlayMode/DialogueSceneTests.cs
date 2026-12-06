using System.Collections;
using System.Linq;
using Crpg.Game.Dialogue;
using Crpg.Game.Story;
using Crpg.Rules.Dice;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;
using Crpg.UI.Party;
using Crpg.UI.Dialogue;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Interface;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using static Crpg.Tests.PlayMode.DialogueDriver;

namespace Crpg.Tests.PlayMode
{
    /// <summary>4-5: the test gate-sergeant conversation, start to end, on a scripted path with fixed dice.</summary>
    public class DialogueSceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Movement.unity";

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            GameSession.Clear();
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            HeroPointQuiet.ForSceneParty();
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Forget()
        {
            GameSession.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator GateSergeant_PlaysStartToEnd_UsingEveryFeature()
        {
            var controller = Object.FindAnyObjectByType<DialogueController>();
            var screens = Object.FindAnyObjectByType<PartyScreens>();
            var panel = screens.Dialogue;
            var party = GameSession.PartyForScene();
            var dice = new ScriptedDiceRoller();
            controller.Api.Dice = dice;
            var autosaves = 0;
            controller.Api.Autosave = _ => autosaves++;
            var notes = 0;
            party.Standing.Changed += c => { if (c.Visible) notes++; };

            Reset(panel);
            controller.StartConversation("GateSergeant", "Sergeant Marsh");
            yield return WaitFor(() => panel.IsOpen, "the panel");
            Assert.IsTrue(DialogueController.IsAnyOpen);
            Assert.IsTrue(UiPointer.IsMenuOpen(), "movement and shortcuts are locked");

            yield return Line(panel, "Sergeant Marsh", "Nobody passes");

            // First menu: the cutthroat news is hidden until he's said why the gate is shut.
            yield return Options(panel);
            Assert.IsFalse(panel.Options.Any(o => o.Text.Contains("cutthroats in the north room")));
            Assert.AreEqual("[Diplomacy DC 18] Waive the toll for us.", Find(panel, "Waive").Text);
            yield return Choose(panel, "Why is the gate shut?");
            yield return Line(panel, "Sergeant Marsh", "Grey Company");
            yield return Line(panel, "Tobs", "employer");

            // Standing for a faction, a person and a companion, and <<meet>>; Wren chimes in.
            yield return Choose(panel, "cutthroats in the north room");
            yield return Line(panel, "Sergeant Marsh", "Lady Thorne");
            yield return Line(panel, "Wren", "watch knows");
            yield return Line(panel, "Sergeant Marsh", "Friendly");
            Assert.AreEqual(10, party.Standing.Get("faction.grey-company"));
            Assert.AreEqual(-5, party.Standing.Get("faction.hollow-banners"), "the rival loses half");
            Assert.AreEqual(5, party.Standing.Get("individual.elinor-thorne"));
            Assert.IsTrue(party.Standing.HasMet("individual.elinor-thorne"));
            Assert.AreEqual(3, party.Standing.Get("companion.wren-ashby"));
            Assert.IsTrue(party.Flags.GetBool("flag.test-gate-opened"), "flag set");
            Assert.Greater(screens.GetComponent<UIDocument>().rootVisualElement.Query(className: "toast").ToList().Count, 0, "standing notes show during dialogue");

            // A Diplomacy check that fails for good, then the Mark's whisper and offer.
            dice.Enqueue(2);
            yield return Choose(panel, "Waive the toll");
            yield return WaitFor(() => !string.IsNullOrEmpty(panel.RollNote), "the roll note");
            StringAssert.Contains("Diplomacy 2", panel.RollNote);
            yield return Line(panel, "Sergeant Marsh", "Nice try");
            yield return WaitFor(() => panel.IsMarkLine && panel.IsWaitingOnLine, "the whisper");
            yield return Line(panel, DialoguePanel.MarkSpeaker);
            Assert.AreEqual(1, autosaves, "<<autosave>> before the offer");
            yield return Choose(panel, "Accept the Mark's gift");
            yield return Line(panel, "", "cold weight");
            Assert.AreEqual(10, party.Standing.Get(StandingIds.Mark));

            // The failed check is greyed with its result; a retry-on-improve check fails too.
            yield return Options(panel);
            var toll = Find(panel, "Waive the toll");
            Assert.IsFalse(toll.Enabled);
            StringAssert.Contains("(failed:", toll.Text);
            dice.Enqueue(2);
            yield return Choose(panel, "toll laws");
            yield return Line(panel, "Sergeant Marsh", "charter");
            yield return Options(panel);
            Assert.IsFalse(Find(panel, "toll laws").Enabled);
            yield return Choose(panel, "Leave.");
            yield return Line(panel, "Sergeant Marsh", "Mind the road");
            yield return WaitFor(() => !panel.IsOpen && !DialogueController.IsAnyOpen, "the end");
            Assert.IsFalse(UiPointer.IsMenuOpen(), "controls are back");

            // Second visit: the flag reads back, the improved character may retry, and the player picks who lies.
            party.MainCharacter.Character.ConstantModifiers.Add(new Modifier("test study", 1, ModifierType.Status, new[] { StatTags.Skill }));
            Reset(panel);
            controller.StartConversation("GateSergeant", "Sergeant Marsh");
            yield return Line(panel, "Sergeant Marsh", "Visit number 2");
            yield return Options(panel);
            Assert.AreEqual(CheckStatus.Reopened, Find(panel, "toll laws").Status);
            Assert.IsFalse(Find(panel, "Waive the toll").Enabled, "still final after leaving and coming back");

            var tobs = party.Members.First(m => m.Build.CompanionId == "companion.tobias-underhill");
            dice.Enqueue(15);
            yield return Choose(panel, "spin him a story");
            yield return WaitFor(() => panel.IsChoosingRoller, "who tries");
            Assert.AreEqual(party.Members.Count, panel.Rollers.Count);
            panel.ChooseRoller(tobs);
            yield return WaitFor(() => panel.IsWaitingOnLine && panel.Text.Contains("royal courier"), "the sergeant's answer");
            StringAssert.StartsWith(tobs.Name + ": Deception 15", panel.RollNote);
            yield return Line(panel, "Sergeant Marsh", "royal courier");
            yield return Choose(panel, "Leave.");
            yield return Line(panel, "Sergeant Marsh");
            yield return WaitFor(() => !panel.IsOpen, "the end");

            Assert.AreEqual(3, party.Dialogue.Checks.Count);
            Assert.AreEqual(tobs.Build.Id, party.Dialogue.Checks["line:test_gate_story"].RolledBy);
            Assert.AreEqual(true, party.Dialogue.Variables["$asked_about_gate"]);
            Assert.AreEqual(2, party.Flags.GetInt("flag.test-gate-visits"));
            Assert.GreaterOrEqual(notes, 3);
        }

        [UnityTest]
        public IEnumerator ClickingTheSergeant_StartsTheConversation_AndSavingWaits()
        {
            var screens = Object.FindAnyObjectByType<PartyScreens>();
            var sergeant = Object.FindObjectsByType<Crpg.Unity.World.Interactable>(FindObjectsSortMode.None).Single(i => i.Kind == Crpg.Unity.World.InteractableKind.Talk);
            Assert.AreEqual("GateSergeant", sergeant.YarnNode);
            Reset(screens.Dialogue);
            screens.SendMessage("ClickWorld", (Vector2)Camera.main.WorldToScreenPoint(sergeant.transform.position));
            yield return WaitFor(() => screens.Dialogue.IsOpen, "the panel");

            SaveService.Instance.QuickSave();
            Assert.AreEqual(SaveService.ConversationMessage, SaveService.Instance.LastMessage);
            yield return Line(screens.Dialogue, "Sergeant Marsh");
            yield return Choose(screens.Dialogue, "Leave.");
            yield return Line(screens.Dialogue, "Sergeant Marsh");
            yield return WaitFor(() => !screens.Dialogue.IsOpen, "the end");
        }
    }
}
