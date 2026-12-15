using System.Collections;
using System.Linq;
using Crpg.Game.Story;
using Crpg.UI.Dialogue;
using Crpg.UI.Party;
using Crpg.Unity.Combat;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Exploration;
using Crpg.Unity.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Crpg.Tests.PlayMode.DialogueDriver;

namespace Crpg.Tests.PlayMode
{
    /// <summary>M5 in the test scene: the sergeant's quest chain, the journal, the sellsword and the camp, a dream after a rest, a confrontation.</summary>
    public class StorySceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Movement.unity";
        private const string Quest = "quest.test-missing-patrol";

        private PartyScreens _screens;
        private DialogueController _dialogue;
        private CombatController _combat;
        private ExplorationController _exploration;

        private DialoguePanel Panel => _screens.Dialogue;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
            yield return null;
            HeroPointQuiet.ForSceneParty();
            _screens = Object.FindAnyObjectByType<PartyScreens>();
            _dialogue = Object.FindAnyObjectByType<DialogueController>();
            _combat = Object.FindAnyObjectByType<CombatController>();
            _exploration = Object.FindAnyObjectByType<ExplorationController>();
            Assert.IsNotNull(Object.FindAnyObjectByType<StoryDirector>(), "the test scene has the story director");
            _exploration.Roller = new ExplorationSceneTests.FixedDice(10);
        }

        [UnityTest]
        public IEnumerator TheSergeantsQuest_StartsAdvancesOnTheStrongboxAndPaysOut()
        {
            var party = _combat.Party;
            Reset(Panel);
            _dialogue.StartConversation("TestQuest_Offer", "Sergeant Marsh");
            yield return Line(Panel, "Sergeant Marsh", "pay chest");
            yield return Line(Panel, "Sergeant Marsh", "dark as a pocket");
            yield return Choose(Panel, "We'll fetch it");
            yield return Line(Panel, "Sergeant Marsh", "Take a light");
            yield return Choose(Panel, "Leave.");
            yield return Line(Panel, "Sergeant Marsh", "Mind the road");
            yield return WaitFor(() => !DialogueController.IsAnyOpen, "the conversation to end");
            Assert.AreEqual("active", party.Quests.StateOf(Quest));

            // The journal shows it.
            _screens.ToggleJournal();
            Assert.IsTrue(_screens.JournalOpen);
            Assert.AreEqual(Quest, _screens.Journal.SelectedQuest);
            _screens.ToggleJournal();

            // Opening the strongbox (its flag) moves the quest on.
            var box = Object.FindObjectsByType<LockedContainer>(FindObjectsInactive.Exclude).Single(b => b.DisplayName == "Strongbox");
            Assert.AreEqual("flag.test-strongbox-opened", box.SetFlagWhenOpened);
            party.Flags.Set(box.SetFlagWhenOpened, true);
            Assert.AreEqual("report", party.Quests.StageOf(Quest));

            var xp = party.MainCharacter.Experience;
            Reset(Panel);
            _dialogue.StartConversation("TestQuest_Progress", "Sergeant Marsh");
            yield return Line(Panel, "Sergeant Marsh", "Let's hear it");
            yield return Choose(Panel, "Hand over everything");
            yield return Line(Panel, "Wren", "Every coin");
            yield return Line(Panel, "Sergeant Marsh", "rare sort");
            yield return Line(Panel, "Sergeant Marsh", "pays its debts");
            yield return Choose(Panel, "Leave.");
            yield return Line(Panel, "Sergeant Marsh", "Mind the road");

            Assert.AreEqual("completed", party.Quests.StateOf(Quest));
            Assert.AreEqual(xp + 60, party.MainCharacter.Experience);
            Assert.Greater(party.Standing.Get("faction.grey-company"), 0);
        }

        [UnityTest]
        public IEnumerator TheSellsword_WaitsAtCamp_AndSwapsInAtTheCampfire()
        {
            var party = _combat.Party;
            Reset(Panel);
            _dialogue.StartConversation("TestQuest_Sellsword", "Sergeant Marsh");
            yield return Line(Panel, "Sergeant Marsh", "Brann Holt");
            yield return Line(Panel, "Brann", "Pay's pay");
            yield return Line(Panel, "Brann", "campfire");
            yield return Choose(Panel, "Leave.");
            yield return Line(Panel, "Sergeant Marsh", "Mind the road");
            Assert.AreEqual(1, party.Camp.Count);

            var fire = GameObject.Find("Campfire");
            Assert.AreEqual(Crpg.Unity.World.InteractableKind.Camp, fire.GetComponent<Crpg.Unity.World.Interactable>().Kind);
            _screens.OpenCamp();
            Assert.IsTrue(_screens.CampOpen);
            var wren = party.Members.Single(m => m.Build.CompanionId == "companion.wren-ashby");
            var brann = party.Camp.Single();
            _screens.Camp.ChooseActive(wren);
            _screens.Camp.ChooseWaiting(brann);
            StringAssert.Contains("takes", _screens.Camp.Confirm(party));
            yield return null;
            yield return null;

            var brannView = _combat.Views.Single(v => _combat.MemberOf(v) == brann);
            Assert.IsTrue(brannView.gameObject.activeSelf);
            Assert.AreSame(wren, party.Camp.Single());
        }

        [UnityTest]
        public IEnumerator AfterACompletedRest_TheTestDreamPlays_InTheDreamPresentation()
        {
            var party = _combat.Party;
            party.Flags.Set("flag.test-dreams", true);
            foreach (var (view, i) in _exploration.PartyViews.Select((v, i) => (v, i)))
            {
                view.Agent.Warp(new Vector3(-8f + i * 0.8f, 0f, -15f));
            }

            _exploration.Tick();
            Reset(Panel);
            var outcome = _exploration.Rest();
            Assert.IsTrue(outcome.Completed, outcome.WhyNot);
            yield return WaitFor(() => Panel.IsOpen, "the dream");
            Assert.IsTrue(_dialogue.IsDream);
            Assert.IsTrue(Panel.ShowingDream);
            Assert.AreEqual("TestDream_Whispers", StoryDirector.Instance.LastDream);
            Assert.IsTrue(Crpg.Unity.Interface.HudLayout.HudHidden, "B-1: the HUD hides while a dream plays");
            _screens.Notes.ShowText("A quest note", Time.unscaledTime);
            yield return null;
            Assert.AreEqual(1, _screens.Notes.Held, "toasts wait for the dream to end");
            Assert.AreEqual(UnityEngine.UIElements.DisplayStyle.None, _screens.Toolbar.style.display.value);
            yield return Line(Panel, string.Empty, "black wheat");
            yield return Line(Panel, DialoguePanel.MarkSpeaker, "carry some of the weight");
            yield return Choose(Panel, "Wake up");
            yield return Line(Panel, string.Empty, "gasp");
            yield return WaitFor(() => !DialogueController.IsAnyOpen, "the dream to end");
            Assert.IsFalse(Panel.ShowingDream);
            // The HUD can stay hidden for a frame or two after the dream's last line; the toast follows it.
            yield return WaitFor(() => _screens.Notes.Visible.Contains("A quest note"), "the held toast");
            CollectionAssert.Contains(_screens.Notes.Visible, "A quest note", "the held toast shows once the dream ends");
            Assert.IsTrue(party.Quests.DreamsSeen.Contains("dream.test-whispers"));
        }

        [UnityTest]
        public IEnumerator LowApproval_PlaysTheConfrontation_AndTheCompanionCanLeave()
        {
            var party = _combat.Party;
            Reset(Panel);
            party.Standing.Change("companion.wren-ashby", -200, "test");
            yield return WaitFor(() => Panel.IsOpen, "Wren's confrontation");
            // T-7: the real confrontation (Companions/Confrontations.yarn).
            yield return Line(Panel, "Wren", "I need to say this");
            yield return Line(Panel, "Wren", "watched what you do");
            yield return Line(Panel, "Wren", "out of reasons");
            yield return Choose(Panel, "Then go");
            yield return Line(Panel, "Wren", "Look after yourself");
            yield return Line(Panel, "", "shoulders her pack");
            yield return WaitFor(() => !DialogueController.IsAnyOpen, "the confrontation to end");
            yield return null;

            Assert.IsTrue(party.Standing.HasLeft("companion.wren-ashby"));
            Assert.AreEqual(3, party.Members.Count);
            Assert.AreEqual(3, _combat.Views.Count(v => v.Side == Crpg.Game.Combat.CombatSide.Party && v.gameObject.activeSelf), "Wren's figure is put away");
        }
    }
}
