using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Saves;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Exploration;
using Crpg.Unity.Interface;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// Z-1: the fifth playtest's "fix before anyone else plays" list, played the way the tester met it. The click tests
    /// use real Input System presses and need a screen, so they run in the built player; the two save tests run anywhere.
    /// </summary>
    public class PlaytestFiveSceneTests
    {
        private const string Rat = "encounter.opening-rat";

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
            Time.timeScale = 1f;
            GameSession.Clear();
            SaveFolderSetup.UseTestOptions();
            yield return null;
        }

        private static PartyController Party => Object.FindAnyObjectByType<PartyController>();

        private static Crpg.UI.Party.PartyScreens Screens => Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();

        /// <summary>Inside the Grey Company camp's area box in Silverdell, where resting is allowed.</summary>
        private static readonly Vector3 RestSpot = new Vector3(28f, 0f, -30f);

        private static IEnumerator Town()
        {
            MainQuestTownSceneTests.AfterTheOpening();
            yield return MainQuestTownSceneTests.Go(SceneNames.Silverdell, SceneNames.SilverdellRoadSpawn);
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>A new game played up to the collapse in the opening, where the first rat waits.</summary>
        private static IEnumerator ToTheFirstRat()
        {
            GameSession.NewGame(ContentSource.Registry.Get<Crpg.Data.BuildData>("build.quickstart-fighter").Clone());
            GameSession.BeginNewGame();
            yield return OpeningSceneTests.WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Opening && Party != null, "the opening");
            HeroPointQuiet.ForSceneParty();
            yield return OpeningSceneTests.Talk("the opening's first lines", OpeningSceneTests.Prefer());
            // PT-2: Coombs at the mine mouth, in through the adit, and the blast at the face.
            yield return OpeningSceneTests.ThroughTheBlast();
            OpeningSceneTests.Warp(new Vector3(51f, 0f, 0f));
            yield return OpeningSceneTests.Talk("the collapse", OpeningSceneTests.Prefer());
        }

        private static List<SaveSlotInfo> Autosaves => SaveService.Instance.Slots.List().Where(s => s.Kind == SaveKind.Auto && s.Problem == null).ToList();

        private static IEnumerator Until(System.Func<bool> condition, float seconds)
        {
            var start = Time.realtimeSinceStartup;
            while (!condition() && Time.realtimeSinceStartup - start < seconds)
            {
                yield return null;
            }
        }

        // ---- 3: the after-fight autosave ----

        [UnityTest]
        public IEnumerator LoadingTheAfterFightAutosave_LeavesTheFightWon_AndGivesItsXpOnce()
        {
            yield return ToTheFirstRat();
            var before = Autosaves.Select(s => s.Path + s.Header.SavedAtUtc.Ticks).ToList();

            // The test reaches the rat within seconds of the arrival autosave; a player's fight is never that soon.
            SaveService.Instance.Slots.ResetAutosaveGap();
            yield return OpeningSceneTests.Fight(Rat, required: true);
            var party = GameSession.Party;
            CollectionAssert.Contains(party.BeatenEncounters, Rat, "the fight is marked as won when it ends");
            var xp = party.Members[0].Experience;
            Assert.Greater(xp, 0, "the fight gave XP");

            SaveSlotInfo written = null;
            // AA-4: with the gap reset, another autosave can slip in on the walk to the rat, before the fight.
            // CC-5: waiting 1.5 s and taking the newest was not enough once scenes got heavier (it failed twice in
            // Batch 11 by loading the earlier save and fighting again). Wait for the save that records the win.
            System.Func<List<SaveSlotInfo>> afterTheFight = () => Autosaves
                .Where(s => !before.Contains(s.Path + s.Header.SavedAtUtc.Ticks) && System.IO.File.ReadAllText(s.Path).Contains(Rat))
                .OrderByDescending(s => s.Header.SavedAtUtc).ToList();
            yield return Until(() => afterTheFight().Count > 0, 30f);
            written = afterTheFight().FirstOrDefault();
            Assert.IsNotNull(written, "the after-fight autosave was written");
            Assert.AreEqual(party.PlaythroughId, written.Header.Playthrough, "in this playthrough's own slots");

            var old = Party;
            SaveService.Instance.Load(written);
            yield return OpeningSceneTests.WaitFor(() => Party != null && Party != old && SceneManager.GetActiveScene().name == SceneNames.Opening, "the autosave to load");
            yield return new WaitForSeconds(3f);

            var loaded = GameSession.Party;
            var combat = Object.FindAnyObjectByType<CombatController>();
            Assert.IsFalse(combat.InCombat, "the fight doesn't start again");
            CollectionAssert.Contains(loaded.BeatenEncounters, Rat);
            var marker = Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Include).Single(m => m.EncounterId == Rat);
            var standing = marker.GetComponentsInChildren<CombatantView>(false).Where(v => v.gameObject.activeInHierarchy).Select(v => v.name).ToList();
            Assert.IsEmpty(standing, "the beaten enemies stay gone: " + string.Join(", ", standing));
            Assert.AreEqual(xp, loaded.Members[0].Experience, "the XP is given once");
        }

        // ---- 7: never autosave on a defeat ----

        [UnityTest]
        public IEnumerator ALostFight_IsNotAutosaved()
        {
            yield return ToTheFirstRat();
            var marker = Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude).Single(m => m.EncounterId == Rat);
            var combat = Object.FindAnyObjectByType<CombatController>();
            OpeningSceneTests.Warp(marker.transform.position + new Vector3(3f, 0f, 0f));
            yield return Until(() => combat.InCombat, 3f);
            if (!combat.InCombat)
            {
                combat.StartCombat("The party attacks the giant rat.", marker);
            }

            yield return OpeningSceneTests.WaitFor(() => combat.InCombat, "the fight to start", 10f);

            // Arrival autosaves from before the fight have finished by now; anything newer would be the defeat's.
            yield return new WaitForSeconds(1f);
            var before = Autosaves.Select(s => s.Path + s.Header.SavedAtUtc.Ticks).OrderBy(s => s).ToList();
            var encounter = combat.Encounter;
            combat.Brain = new OpeningSceneTests.PassiveBrain();
            combat.AiStepDelay = 0.02f;
            Time.timeScale = 4f;
            var start = Time.realtimeSinceStartup;
            while (encounter.State != EncounterState.Defeat && encounter.State != EncounterState.Victory && Time.realtimeSinceStartup - start < 60f)
            {
                // Far past dead: no recovery check, no hero point, brings the hero back from this.
                foreach (var member in encounter.Combatants.Where(c => c.Side == CombatSide.Party && !c.Creature.IsDead))
                {
                    member.Creature.TakeDamage(member.Creature.MaxHitPoints * 3);
                }

                if (combat.InCombat && combat.IsPlayerTurn && !combat.IsBusy)
                {
                    combat.EndPlayerTurn();
                }

                yield return null;
            }

            Time.timeScale = 1f;
            Assert.AreEqual(EncounterState.Defeat, encounter.State, "the fight was lost");
            Assert.IsFalse(SaveService.ShouldAutosaveAfter(EncounterState.Defeat));
            yield return new WaitForSecondsRealtime(4f);
            CollectionAssert.AreEqual(before, Autosaves.Select(s => s.Path + s.Header.SavedAtUtc.Ticks).OrderBy(s => s).ToList(), "no autosave was written after the defeat");
        }

        // ---- 1: one press is enough ----

        [UnityTest]
        public IEnumerator Buttons_ActOnOnePress_WithNoPointerMoveBeforeIt()
        {
            VirtualInput.RequireScreen();
            yield return Town();
            var problems = new List<string>();

            // The hint's "Got it".
            Screens.Hints.Show(ContentSource.Registry.OfType<Crpg.Data.HintData>().First());
            yield return Settle();
            yield return PressOnce(VirtualInput.FindButton(Screens.Root, "Got it"), "Got it");
            if (Screens.Hints.Showing != null)
            {
                problems.Add("Got it didn't close the hint on the first press");
                Screens.Hints.Dismiss();
            }

            // "Rest 8 hours" on the exploration panel.
            var rested = false;
            System.Action onRest = () => rested = true;
            GameSession.Party.Rested += onRest;
            var hud = Object.FindAnyObjectByType<Crpg.UI.Exploration.ExplorationHud>();
            // The road isn't a place to rest: the Grey Company's camp is, and the button is greyed out anywhere else.
            OpeningSceneTests.Warp(RestSpot);
            yield return Until(() => ExplorationController.Instance.WhyCantRest == null, 5f);
            Assert.IsNull(ExplorationController.Instance.WhyCantRest, "the camp is a place to rest");
            yield return Settle();
            // The panel rebuilds itself as the party moves about: take the button that is laid out on screen now.
            Button rest = null;
            yield return Until(() => (rest = VirtualInput.FindButton(hud.Root, "Rest 8 hours")) != null && rest.worldBound.width > 1f && rest.enabledInHierarchy, 5f);
            // FF-12 made the rest a camp scene (a conversation by the fire); this test is about the button's one press, so the rest itself is plain.
            Crpg.Unity.World.CampSceneDirector.Skip = true;
            yield return PressOnce(rest, "Rest 8 hours");
            yield return Until(() => rested, 5f);
            Crpg.Unity.World.CampSceneDirector.Skip = false;
            GameSession.Party.Rested -= onRest;
            if (!rested)
            {
                problems.Add("Rest 8 hours didn't rest on the first press");
            }

            yield return new WaitForSeconds(1f);

            // The Save screen: "Save as new", then "Back".
            Screens.GameMenu.Open();
            Screens.GameMenu.OpenScreen(Crpg.UI.Menu.SaveLoadMode.Save);
            yield return Settle();
            var manual = ManualSaves;
            yield return PressOnce(VirtualInput.FindButton(Screens.GameMenu.Screen.Root, "Save as new"), "Save as new");
            yield return Until(() => ManualSaves > manual, 10f);
            if (ManualSaves <= manual)
            {
                problems.Add($"Save as new didn't save on the first press ('{SaveService.Instance.LastMessage}')");
            }

            yield return Settle();
            var saveScreen = Screens.GameMenu.Screen;
            yield return PressOnce(VirtualInput.FindButton(saveScreen.Root, "Back"), "Back");
            if (saveScreen.Root.panel != null)
            {
                problems.Add("Back didn't close the Save screen on the first press");
            }

            // The Load screen: "Load" on a save's row.
            if (ManualSaves > 0)
            {
                Screens.GameMenu.Open();
                Screens.GameMenu.OpenScreen(Crpg.UI.Menu.SaveLoadMode.Load);
                yield return Settle();
                var old = Party;
                yield return PressOnce(VirtualInput.FindButton(Screens.GameMenu.Screen.Root, "Load"), "Load");
                yield return Until(() => Party != null && Party != old, 20f);
                if (Party == old)
                {
                    problems.Add("Load didn't load the save on the first press");
                }

                yield return new WaitForSeconds(1f);
            }

            // Character creation: "Random name", pressed while the Name box has the keyboard.
            GameSession.Clear();
            SceneManager.LoadScene(SceneNames.CharacterCreation);
            yield return OpeningSceneTests.WaitFor(() => Object.FindAnyObjectByType<Crpg.UI.Creation.CharacterCreationScreen>()?.View != null, "character creation");
            var creation = Object.FindAnyObjectByType<Crpg.UI.Creation.CharacterCreationScreen>();
            creation.View.Go(Crpg.Game.Characters.CreationStep.Name);
            yield return Settle();
            var root = creation.GetComponent<UIDocument>().rootVisualElement;
            var box = root.Query<TextField>().ToList().FirstOrDefault(f => f.resolvedStyle.display != DisplayStyle.None);
            if (box != null)
            {
                yield return VirtualInput.Click(VirtualInput.ScreenPointOf(box));
                yield return Settle();
            }

            var changed = false;
            for (var attempt = 0; attempt < 2 && !changed; attempt++)
            {
                // One press each time; a second go only covers the dice landing on the same name twice.
                var name = creation.View.Draft.Name;
                yield return PressOnce(VirtualInput.FindButton(root, "Random name"), "Random name");
                yield return Settle();
                changed = creation.View.Draft.Name != name;
                if (attempt == 0 && !changed && string.IsNullOrEmpty(name))
                {
                    break;
                }
            }

            if (!changed)
            {
                problems.Add("Random name didn't give a name on the first press");
            }

            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        private static int ManualSaves => SaveService.Instance.Slots.List().Count(s => s.Kind == SaveKind.Manual);

        private static IEnumerator Settle()
        {
            yield return null;
            yield return null;
            yield return null;
        }

        /// <summary>Parks the pointer in a corner, then presses the button with no move toward it first.</summary>
        private static IEnumerator PressOnce(VisualElement button, string what)
        {
            Assert.IsNotNull(button, what + " is on screen");
            yield return VirtualInput.Point(new Vector2(3f, 3f));
            var at = VirtualInput.ScreenPointOf(button);
            Debug.Log($"Z1 {what}: one press at {at}; the panel picks {VirtualInput.Describe(button.panel.Pick(button.worldBound.center))} there");
            yield return VirtualInput.PressWithoutMoving(at);
        }

        // ---- 2: clicks on the right of the screen ----

        [UnityTest]
        public IEnumerator GroundClicks_AtTheRightEdgeOfTheScreen_MoveTheParty_InTownAndInTheMine()
        {
            VirtualInput.RequireScreen();
            yield return Town();
            yield return ClickGroundAtTheRight("town");

            yield return MainQuestTownSceneTests.Go(SceneNames.MineUpperWorkings, "upper.from-town");
            yield return new WaitForSeconds(0.5f);
            yield return ClickGroundAtTheRight("the mine");
        }

        private static IEnumerator ClickGroundAtTheRight(string where)
        {
            // PT-2: an arrival walks the party in and eases the camera; until that ends the camera moves under the
            // probe and undoes the pans below.
            yield return Until(() => !SceneTransition.Busy && !SceneTransition.CameraEasing, 10f);
            // Let hints and arrival toasts go, so the right-hand column is as empty as it gets.
            Screens.Hints.Dismiss();
            yield return new WaitForSeconds(0.5f);
            var camera = Camera.main;
            var rig = Object.FindAnyObjectByType<IsometricCameraRig>();
            // Camera follow is on when a scene starts and would pull the view back onto the leader after each pan.
            rig.SetFollowTarget(null);
            Vector2? spot = null;
            var tried = new List<string>();
            for (var pan = 0; pan < 4 && spot == null; pan++)
            {
                foreach (var y in new[] { 0.5f, 0.4f, 0.6f, 0.3f, 0.7f })
                {
                    var screen = new Vector2(Screen.width * 0.95f, Screen.height * y);
                    var picked = WorldPick.Raycast(camera.ScreenPointToRay(screen), out var hit);
                    if (picked && !WorldPick.IsActor(hit.collider) && WorldPick.NearGround(hit.point)
                        && !UiPointer.IsOver(screen) && Vector3.Distance(hit.point, Party.Leader.transform.position) > 2f)
                    {
                        spot = screen;
                        break;
                    }

                    tried.Add($"pan {pan} y {y:0.0}: " + (!picked ? "no hit" : $"{hit.collider.name} at {hit.point} actor {WorldPick.IsActor(hit.collider)} ground {WorldPick.NearGround(hit.point)} ui {UiPointer.IsOver(screen)} dist {Vector3.Distance(hit.point, Party.Leader.transform.position):0.0}"));
                }

                if (spot == null)
                {
                    // No floor under the right edge from here: slide the view so the party's ground is there.
                    rig.LookAt(Party.Leader.transform.position - (camera.transform.right * (4f + (3f * pan))));
                    yield return new WaitForSeconds(0.4f);
                }
            }

            Assert.IsTrue(spot.HasValue, $"{where}: walkable ground under the right edge of the screen (95% of its width) that no panel covers. Leader at {Party.Leader.transform.position}. Tried:\n" + string.Join("\n", tried));
            var leader = Party.Leader;
            var from = leader.transform.position;
            yield return VirtualInput.Click(spot.Value);
            yield return Until(() => leader.IsMoving || Party.MoveMarker != null || Vector3.Distance(from, leader.transform.position) > 0.2f, 2f);
            Assert.IsTrue(leader.IsMoving || Party.MoveMarker != null || Vector3.Distance(from, leader.transform.position) > 0.2f,
                $"{where}: a ground click at 95% of the screen width sends the party there");
        }
    }
}
