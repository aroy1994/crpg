using System.Collections;
using System.Linq;
using Crpg.Unity.Content;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// P-1: the playtest's section A problems, played with real Input System clicks and keys (as a remote desktop sends
    /// them), so they can be run in the built player: the ladder out of the mine, saving in the opening, and the
    /// buttons that ignored clicks.
    /// </summary>
    public class PlaytestReproTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameSession.Clear();
            SaveFolderSetup.UseTestOptions();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameSession.Clear();
            SaveFolderSetup.UseTestOptions();
            yield return null;
        }

        private static PartyController Party => Object.FindAnyObjectByType<PartyController>();

        private static Crpg.UI.Party.PartyScreens Screens => Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();

        /// <summary>A new game played through the opening to the end of Dace's scene (the rats beaten).</summary>
        internal static IEnumerator PlayToDace(string build = "build.quickstart-fighter", bool carryHim = true)
        {
            GameSession.NewGame(ContentSource.Registry.Get<Crpg.Data.BuildData>(build).Clone());
            GameSession.BeginNewGame();
            yield return OpeningSceneTests.WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Opening && Party != null, "the opening");
            HeroPointQuiet.ForSceneParty();
            yield return OpeningSceneTests.Talk("the opening's first lines", OpeningSceneTests.Prefer());
            OpeningSceneTests.Warp(new Vector3(-19f, 0f, 1f));
            yield return OpeningSceneTests.Talk("Coombs and the blast", OpeningSceneTests.Prefer("Lady Thorne's order"));
            OpeningSceneTests.Warp(new Vector3(51f, 0f, 0f));
            yield return OpeningSceneTests.Talk("the collapse", OpeningSceneTests.Prefer());
            yield return OpeningSceneTests.Fight("encounter.opening-rat", required: true);
            yield return OpeningSceneTests.Fight("encounter.opening-rat-tunnel", required: false);
            OpeningSceneTests.Warp(new Vector3(23f, 0f, 0f));
            yield return OpeningSceneTests.Talk("the injured miner", OpeningSceneTests.Prefer(carryHim ? "carry you" : "send help"));
            yield return null;
        }

        /// <summary>Fix 1: after Dace, the ladder hint shows, and clicking the ladder climbs out (Opening_Daylight).</summary>
        [UnityTest]
        public IEnumerator Fix1_AfterDace_TheLadderHintShows_AndClickingTheLadderClimbsOut()
        {
            VirtualInput.RequireScreen();
            yield return PlayToDace();
            var party = GameSession.PartyForScene();
            Assert.IsTrue(party.Flags.GetBool("flag.m1-miner-found"));
            yield return new WaitForSeconds(0.5f);

            var problems = new System.Collections.Generic.List<string>();
            var hint = Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None)
                .SelectMany(d => d.rootVisualElement.Query<Label>(className: "combat-hint").ToList()).FirstOrDefault();
            Debug.Log($"P1 fix 1: hint '{hint?.text}', shown {hint?.resolvedStyle.display}");
            if (hint == null || !hint.text.ToLowerInvariant().Contains("ladder") || hint.resolvedStyle.display != DisplayStyle.Flex)
            {
                problems.Add($"no ladder hint on screen after Dace (hint line '{hint?.text}', {hint?.resolvedStyle.display})");
            }

            // As the tester did: click the ground by the ladder and walk there.
            var groundPoint = VirtualInput.ScreenPointOf(new Vector3(19f, 0f, -3.5f));
            var hits = Physics.RaycastAll(Camera.main.ScreenPointToRay(groundPoint), 500f).OrderBy(h => h.distance).Select(h => $"{h.collider.name}{(h.collider.isTrigger ? " (trigger)" : "")} at {h.point}");
            Debug.Log($"P1 fix 1: the click ray hits {string.Join(", ", hits)}; UI over it {Crpg.Unity.Interface.UiPointer.IsOver(groundPoint)}; menu open {Crpg.Unity.Interface.UiPointer.IsMenuOpen()}; party controller on {Party.enabled}; dialogue open {DialogueController.IsAnyOpen}");
            yield return VirtualInput.Click(groundPoint);
            yield return new WaitForSeconds(6f);
            var leader = Party.Leader.transform.position;
            Debug.Log($"P1 fix 1: after a ground click by the ladder the leader stands at {leader}; escaped {party.Flags.GetBool("flag.m1-escaped")}");
            if (!party.Flags.GetBool("flag.m1-escaped"))
            {
                problems.Add($"walking to the ladder by a ground click didn't climb out (the leader stopped at {leader})");

                // Then the ladder itself.
                var ladder = Object.FindObjectsByType<Crpg.Unity.World.Interactable>(FindObjectsSortMode.None).FirstOrDefault(i => i.DisplayName.Contains("Ladder"));
                if (ladder == null)
                {
                    problems.Add("the ladder can't be clicked");
                }
                else
                {
                    var point = VirtualInput.ScreenPointOf(ladder.GetComponent<Collider>().bounds.center);
                    yield return VirtualInput.Point(point);
                    yield return new WaitForSeconds(0.2f);
                    if (!Crpg.Unity.World.GameCursor.OverUsable)
                    {
                        problems.Add("the cursor doesn't change over the ladder");
                    }

                    yield return VirtualInput.Click(point);
                    var until = Time.realtimeSinceStartup + 20f;
                    while (!party.Flags.GetBool("flag.m1-escaped") && Time.realtimeSinceStartup < until)
                    {
                        yield return null;
                    }

                    if (!party.Flags.GetBool("flag.m1-escaped"))
                    {
                        problems.Add("clicking the ladder didn't climb out");
                    }
                }
            }

            Assert.IsEmpty(problems, string.Join("; ", problems));
            yield return OpeningSceneTests.Talk("daylight", OpeningSceneTests.Prefer());
            yield return OpeningSceneTests.WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Chapel, "the chapel");
        }

        /// <summary>Waits up to <paramref name="seconds"/> for <paramref name="condition"/>; the result is in <see cref="_met"/>.</summary>
        private static IEnumerator Within(System.Func<bool> condition, float seconds)
        {
            var until = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }

            _met = condition();
        }

        private static bool _met;

        private static int ManualSaves => SaveService.Instance.Slots.List().Count(s => s.Kind == Crpg.Game.Saves.SaveKind.Manual);

        /// <summary>Fix 2: F5 and Save as new both save in the opening, and say so.</summary>
        [UnityTest]
        public IEnumerator Fix2_SavingWorksInTheOpening()
        {
            VirtualInput.RequireScreen();
            GameSession.NewGame(ContentSource.Registry.Get<Crpg.Data.BuildData>("build.quickstart-fighter").Clone());
            GameSession.BeginNewGame();
            yield return OpeningSceneTests.WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Opening && Party != null, "the opening");
            yield return OpeningSceneTests.Talk("the opening's first lines", OpeningSceneTests.Prefer());
            yield return new WaitForSeconds(1f);
            var service = SaveService.Instance;
            var problems = new System.Collections.Generic.List<string>();

            yield return VirtualInput.Press(Key.F5);
            yield return Within(() => service.Slots.Quicksave() != null, 10f);
            Debug.Log("P1 fix 2: F5 says " + service.LastMessage);
            if (!_met)
            {
                problems.Add($"F5 didn't save ('{service.LastMessage}')");
            }

            Screens.GameMenu.Open();
            Screens.GameMenu.OpenScreen(Crpg.UI.Menu.SaveLoadMode.Save);
            yield return null;
            yield return null;
            // Counted from here: tests that ran earlier in the same run leave their manual saves in the shared folder.
            var manualBefore = ManualSaves;
            yield return VirtualInput.ClickButton(VirtualInput.FindButton(Screens.GameMenu.Screen.Root, "Save as new"), "Save as new");
            yield return Within(() => ManualSaves == manualBefore + 1, 10f);
            Debug.Log("P1 fix 2: Save as new says " + service.LastMessage);
            if (!_met)
            {
                problems.Add($"Save as new didn't save ('{service.LastMessage}')");
            }

            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        /// <summary>Fix 3: the hint's "Got it", "Save as new" and the Save screen's "Back" take real clicks (after the rat fights).</summary>
        [UnityTest]
        public IEnumerator Fix3_GotIt_SaveAsNew_AndBack_TakeRealClicks()
        {
            VirtualInput.RequireScreen();
            yield return PlayToDace();
            yield return new WaitForSeconds(0.5f);
            var problems = new System.Collections.Generic.List<string>();

            var hint = ContentSource.Registry.OfType<Crpg.Data.HintData>().First();
            Screens.Hints.Show(hint);
            yield return null;
            yield return null;
            yield return VirtualInput.ClickButton(VirtualInput.FindButton(Screens.Root, "Got it"), "Got it");
            if (Screens.Hints.Showing != null)
            {
                problems.Add("Got it didn't close the hint");
                Screens.Hints.Dismiss();
            }

            // A remote desktop can send the press and the release in the same frame.
            Screens.Hints.Show(hint);
            yield return null;
            yield return null;
            yield return VirtualInput.ClickButton(VirtualInput.FindButton(Screens.Root, "Got it"), "Got it (one-frame click)", heldFrames: 0);
            if (Screens.Hints.Showing != null)
            {
                problems.Add("Got it didn't take a one-frame click");
                Screens.Hints.Dismiss();
            }

            // A hint that comes up while someone is talking.
            Object.FindAnyObjectByType<DialogueController>().StartConversation("Opening_MinerSaved", "Dace Hollin");
            yield return new WaitForSeconds(0.5f);
            Screens.Hints.Show(hint);
            yield return null;
            yield return null;
            yield return VirtualInput.ClickButton(VirtualInput.FindButton(Screens.Root, "Got it"), "Got it (during a conversation)");
            if (Screens.Hints.Showing != null)
            {
                problems.Add("Got it didn't take a click during a conversation");
                Screens.Hints.Dismiss();
            }

            yield return OpeningSceneTests.Talk("Dace again", OpeningSceneTests.Prefer());

            Screens.GameMenu.Open();
            Screens.GameMenu.OpenScreen(Crpg.UI.Menu.SaveLoadMode.Save);
            yield return null;
            yield return null;
            var screen = Screens.GameMenu.Screen;
            var saves = ManualSaves;
            yield return VirtualInput.ClickButton(VirtualInput.FindButton(screen.Root, "Save as new"), "Save as new");
            yield return Within(() => ManualSaves > saves, 10f);
            if (!_met)
            {
                problems.Add($"Save as new didn't save ('{SaveService.Instance.LastMessage}')");
            }

            yield return null;
            yield return VirtualInput.ClickButton(VirtualInput.FindButton(screen.Root, "Back"), "Back");
            if (screen.Root.panel != null)
            {
                problems.Add("Back didn't close the Save screen");
            }

            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        /// <summary>Fix 9: choosing Demoralize and clicking the rat uses Demoralize on it (it used to Strike instead, or do nothing).</summary>
        [UnityTest]
        public IEnumerator Fix9_DemoralizeThenClickingTheRat_DemoralizesIt()
        {
            VirtualInput.RequireScreen();
            GameSession.NewGame(ContentSource.Registry.Get<Crpg.Data.BuildData>("build.quickstart-fighter").Clone());
            GameSession.BeginNewGame();
            yield return OpeningSceneTests.WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Opening && Party != null, "the opening");
            HeroPointQuiet.ForSceneParty();
            yield return OpeningSceneTests.Talk("the opening's first lines", OpeningSceneTests.Prefer());
            OpeningSceneTests.Warp(new Vector3(-19f, 0f, 1f));
            yield return OpeningSceneTests.Talk("Coombs and the blast", OpeningSceneTests.Prefer("Lady Thorne's order"));
            OpeningSceneTests.Warp(new Vector3(51f, 0f, 0f));
            yield return OpeningSceneTests.Talk("the collapse", OpeningSceneTests.Prefer());

            var marker = Object.FindObjectsByType<Crpg.Unity.Combat.EncounterMarker>(FindObjectsSortMode.None).Single(m => m.EncounterId == "encounter.opening-rat");
            var combat = Object.FindAnyObjectByType<Crpg.Unity.Combat.CombatController>();
            OpeningSceneTests.Warp(marker.transform.position + new Vector3(4f, 0f, 0f));
            yield return null;
            if (!combat.InCombat)
            {
                combat.StartCombat("P-1 test", marker);
            }

            combat.Brain = new OpeningSceneTests.PassiveBrain();
            yield return OpeningSceneTests.WaitFor(() => combat.IsPlayerTurn && !combat.IsBusy, "the player's turn", 30f);
            // Z-2: world clicks are ignored for the first second of a fight.
            yield return OpeningSceneTests.WaitFor(() => !combat.IgnoringWorldClicks, "the start-of-fight click hold", 5f);
            var actor = combat.ActiveCombatant;
            var rat = combat.Views.First(v => v.Side == Crpg.Game.Combat.CombatSide.Enemies && v.Combatant != null && v.Combatant.CanFight);
            Assert.IsNull(Crpg.Game.Combat.Actions.CombatActions.Demoralize.WhyNot(combat.Encounter, actor, Crpg.Game.Combat.Actions.ActionTarget.For(rat.Combatant)), "Demoralize can be used on the rat");
            combat.ChooseAction(Crpg.Game.Combat.Actions.CombatActions.Demoralize);
            var point = VirtualInput.ScreenPointOf(rat.GetComponentInChildren<Collider>().bounds.center);
            yield return VirtualInput.Point(point);
            yield return new WaitForSeconds(0.3f);
            Debug.Log("P1 fix 9: hovering the rat with Demoralize chosen says " + combat.HoverText);
            yield return VirtualInput.Click(point);
            yield return OpeningSceneTests.WaitFor(() => !combat.IsBusy, "the action", 10f);
            var lines = combat.Encounter.Log.Entries.Select(e => e.Summary).ToList();
            Debug.Log("P1 fix 9: the log ends " + string.Join(" | ", lines.Skip(System.Math.Max(0, lines.Count - 3))));
            Assert.IsTrue(rat.Combatant.DemoralizedBy.Contains(actor.Id), "Demoralize was used on the rat");
        }

        /// <summary>P-2 fixes 8 and 13: the new game's first fight goes to the player; a Stride takes two clicks, and a tiny one none.</summary>
        [UnityTest]
        public IEnumerator Fix8And13_TheFirstFightIsThePlayers_AndAStrideTakesTwoClicks()
        {
            VirtualInput.RequireScreen();
            GameSession.NewGame(ContentSource.Registry.Get<Crpg.Data.BuildData>("build.quickstart-fighter").Clone());
            GameSession.BeginNewGame();
            yield return OpeningSceneTests.WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Opening && Party != null, "the opening");
            HeroPointQuiet.ForSceneParty();
            yield return OpeningSceneTests.Talk("the opening's first lines", OpeningSceneTests.Prefer());
            OpeningSceneTests.Warp(new Vector3(-19f, 0f, 1f));
            yield return OpeningSceneTests.Talk("Coombs and the blast", OpeningSceneTests.Prefer("Lady Thorne's order"));
            OpeningSceneTests.Warp(new Vector3(51f, 0f, 0f));
            yield return OpeningSceneTests.Talk("the collapse", OpeningSceneTests.Prefer());

            var marker = Object.FindObjectsByType<Crpg.Unity.Combat.EncounterMarker>(FindObjectsSortMode.None).Single(m => m.EncounterId == "encounter.opening-rat");
            var combat = Object.FindAnyObjectByType<Crpg.Unity.Combat.CombatController>();
            Assert.IsFalse(GameSession.Party.Flags.GetBool(Crpg.Unity.Combat.CombatController.FirstFightDoneFlag), "a new game hasn't fought yet");
            // GG-0: noticing depends on light and the senses now (the cave is dark), so if the rat hasn't seen the
            // party in a few seconds the hero attacks it, as clicking it does. Either way the first fight is the player's.
            OpeningSceneTests.Warp(marker.transform.position + new Vector3(3f, 0f, 0f));
            var waited = Time.realtimeSinceStartup;
            while (!combat.InCombat && Time.realtimeSinceStartup - waited < 3f)
            {
                yield return null;
            }

            if (!combat.InCombat)
            {
                combat.StartCombat("The party attacks the giant rat.", marker);
            }

            yield return OpeningSceneTests.WaitFor(() => combat.InCombat, "the fight with the rat", 10f);
            combat.Brain = new OpeningSceneTests.PassiveBrain();
            combat.StartClickHoldSeconds = 0f; // Z-2: this test clicks at once; the start-of-fight hold has its own check
            Assert.AreEqual(Crpg.Game.Combat.CombatSide.Party, combat.Encounter.Active.Side, "the party acts first in the first fight");
            StringAssert.Contains("acts first", combat.Encounter.Log.Entries.First().Summary);
            yield return OpeningSceneTests.WaitFor(() => combat.IsPlayerTurn && !combat.IsBusy, "the player's turn", 30f);

            var actor = combat.ActiveCombatant;
            var view = combat.Views.First(v => v.Combatant == actor);
            var start = view.transform.position;
            var rat = combat.Views.First(v => v.Side == Crpg.Game.Combat.CombatSide.Enemies);
            var away = (start - rat.transform.position).normalized;
            var problems = new System.Collections.Generic.List<string>();

            // A click on the hero's own feet (under 5 ft) does nothing.
            var near = VirtualInput.ScreenPointOf(start + (away * 0.5f));
            yield return VirtualInput.Point(near);
            yield return VirtualInput.Click(near);
            yield return VirtualInput.Click(near);
            yield return new WaitForSeconds(0.5f);
            if (Vector3.Distance(view.transform.position, start) > 0.2f)
            {
                problems.Add("a click under 5 ft moved the hero");
            }

            // The first click on the ground shows where the Stride goes; only the second moves.
            var spot = VirtualInput.ScreenPointOf(start + (away * 3f) + (Vector3.Cross(Vector3.up, away) * 1f));
            yield return VirtualInput.Point(spot);
            yield return new WaitForSeconds(0.2f);
            yield return VirtualInput.Click(spot);
            yield return new WaitForSeconds(0.6f);
            Debug.Log("P2 fix 8: after the first click the hover says " + combat.HoverText);
            if (Vector3.Distance(view.transform.position, start) > 0.2f)
            {
                problems.Add("the first click moved the hero");
            }

            if (combat.HoverText == null || !combat.HoverText.Contains("Click again"))
            {
                problems.Add($"the first click didn't ask for a second ('{combat.HoverText}')");
            }

            yield return VirtualInput.Click(spot);
            yield return OpeningSceneTests.WaitFor(() => !combat.IsBusy, "the Stride", 10f);
            yield return new WaitForSeconds(0.5f);
            if (Vector3.Distance(view.transform.position, start) < 1.5f)
            {
                problems.Add("the second click didn't move the hero");
            }

            CollectionAssert.IsEmpty(problems);
        }
    }
}
