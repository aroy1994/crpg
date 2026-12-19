using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Ai;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Crpg.UI.Menu
{
    /// <summary>
    /// B-2: a scripted run through the game for checking a player build. Start the game with
    /// <c>-smoketest [log path]</c>: it plays main menu → Quick Start → Silverdell → walks into the mine → a fight →
    /// quicksave → back to the main menu → Continue, writes each step to the log, and quits with exit code 0 when
    /// every step passed (1 otherwise). Saves go to a temporary folder, not the player's own saves.
    /// </summary>
    public sealed class SmokeTest : MonoBehaviour
    {
        public const string Flag = "-smoketest";

        /// <summary>The mine gate opens once M2's leads are done (T-4); the smoke test skips the story, so it sets it.</summary>
        public const string MineOpenFlag = "flag.m2-leads-done";
        public const string PassLine = "SMOKE PASS";

        private const float StepTimeout = 60f;

        private readonly List<string> _errors = new List<string>();
        private StreamWriter _log;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void StartIfAsked()
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, Flag);
            if (index < 0)
            {
                return;
            }

            var logPath = index + 1 < args.Length && !args[index + 1].StartsWith("-") ? args[index + 1] : Path.Combine(Crpg.Game.Saves.DataFolder.Persistent(Application.persistentDataPath), "smoketest.log");
            var host = new GameObject("Smoke Test");
            DontDestroyOnLoad(host);
            host.AddComponent<SmokeTest>().Begin(logPath);
        }

        private void Begin(string logPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(logPath)));
            _log = new StreamWriter(logPath, false) { AutoFlush = true };

            // AA-2: a scripted run must not stop when its window isn't in front (someone may be using the computer).
            Application.runInBackground = true;
            Application.logMessageReceived += OnLog;
            SaveService.FolderOverride = Path.Combine(Application.temporaryCachePath, "smoketest-saves");
            if (Directory.Exists(SaveService.FolderOverride))
            {
                Directory.Delete(SaveService.FolderOverride, true);
            }

            StartCoroutine(Run());
        }

        private void OnLog(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _errors.Add(message);
                Write($"  [{type}] {message}");
            }
        }

        private void Write(string line)
        {
            _log?.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {line}");
        }

        private IEnumerator Run()
        {
            Write($"Smoke test: {Application.productName} {Application.version}, Unity {Application.unityVersion}");
            // Let the first scene start before touching the content (Addressables must not load before it).
            yield return null;
            Write("Loading content…");
            Write("Packs: " + string.Join(", ", ContentSource.Registry.Packs.Select(p => $"{p.Id} {p.Version}")));
            Write($"Content items: {ContentSource.Registry.All.Count()}");

            string failure = null;
            var steps = Steps().GetEnumerator();
            while (failure == null)
            {
                bool more;
                try
                {
                    more = steps.MoveNext();
                }
                catch (Exception e)
                {
                    failure = e.Message;
                    Write("  " + e);
                    break;
                }

                if (!more)
                {
                    break;
                }

                if (steps.Current is string failed)
                {
                    failure = failed;
                    break;
                }

                yield return steps.Current;
            }

            if (failure == null && _errors.Count > 0)
            {
                failure = $"{_errors.Count} error(s) logged";
            }

            Write(failure == null ? PassLine : "SMOKE FAIL: " + failure);
            _log.Dispose();
            _log = null;
            Application.Quit(failure == null ? 0 : 1);
        }

        /// <summary>The route. Yields frame waits; yields a string when a step fails.</summary>
        private IEnumerable<object> Steps()
        {
            // 1. Main menu, then Quick Start with the first ready-made character.
            foreach (var wait in WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.MainMenu, "the main menu"))
            {
                yield return wait;
            }

            var build = MainMenuScreen.QuickStartBuildIds.Select(id => ContentSource.Registry.TryGet<BuildData>(id, out var b) ? b : null).First(b => b != null);
            Write($"Main menu up; Quick Start as {build.Name}");
            // X-6: a release build shows no developer items (CLAUDE.md, the one developer switch).
            var release = !Application.isEditor && !Debug.isDebugBuild;
            if (release)
            {
                var menu = FindAnyObjectByType<MainMenuScreen>();
                var buttons = menu != null ? menu.GetComponent<UIDocument>().rootVisualElement.Query<Button>().ToList().Select(b => b.text).ToList() : new System.Collections.Generic.List<string>();
                if (Crpg.Unity.Session.DeveloperMode.IsOn || buttons.Any(t => t.Contains("Test")))
                {
                    yield return "a release build shows developer items on the main menu (" + string.Join(", ", buttons) + ")";
                }
            }

            // T-3: the smoke test skips the opening and brings the test companions, as new games did before the story.
            GameSession.NewGame(build.Clone(), withTestCompanions: true);
            GameSession.BeginNewGameSkippingOpening();

            // 2. Arrive in Silverdell on the road.
            foreach (var wait in WaitForScene(SceneNames.Silverdell))
            {
                yield return wait;
            }

            var road = FindObjectsByType<SpawnPoint>(FindObjectsInactive.Exclude).FirstOrDefault(s => s.Id == SceneNames.SilverdellRoadSpawn);
            var leader = FindAnyObjectByType<PartyController>().Leader;
            if (road == null || Vector3.Distance(road.transform.position, leader.transform.position) > 4f)
            {
                yield return "the party didn't arrive at the Ravensmoor road";
            }

            Write($"Arrived in Silverdell at the road, party of {GameSession.Party.Members.Count}");
            if (release)
            {
                var labels = FindObjectsByType<TextMesh>(FindObjectsSortMode.None).Where(t => t.GetComponent<MeshRenderer>() != null && t.GetComponent<MeshRenderer>().enabled && t.name != "Bark").Select(t => t.text).ToList();
                if (labels.Count > 0)
                {
                    yield return "world labels show in a release build: " + string.Join(", ", labels.Take(5));
                }

                Write("Release build: developer switch off, no Test Fight, no world labels");
            }


            // Nobody is there to answer a Reroll / Keep prompt.
            foreach (var member in GameSession.Party.Members)
            {
                member.HeroPoints.Ask = false;
            }

            // 3. Walk to the mine gate, then go in. The story is skipped, so open the gate as M2 would.
            GameSession.Party.Flags.Set(MineOpenFlag, true);
            yield return null;
            yield return null;
            var gate = FindObjectsByType<Interactable>(FindObjectsInactive.Exclude).FirstOrDefault(i => i.Kind == InteractableKind.Exit && i.TargetScene == SceneNames.MineUpperWorkings);
            if (gate == null)
            {
                yield return "no exit to the mine in Silverdell";
            }

            foreach (var wait in WalkTo(gate.transform.position, 4f, "the mine gate"))
            {
                yield return wait;
            }

            Write("Walked to the mine gate");
            GameSession.Travel(gate.TargetScene, gate.TargetSpawn);
            foreach (var wait in WaitForScene(SceneNames.MineUpperWorkings))
            {
                yield return wait;
            }

            Write("Entered the Upper Workings");

            // 4. A fight: walk up to the first encounter until it spots the party; the party fights with the enemy AI.
            leader = FindAnyObjectByType<PartyController>().Leader;
            var combat = FindAnyObjectByType<CombatController>();
            var marker = FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude).Where(m => !m.Dormant).OrderBy(m => Vector3.Distance(m.transform.position, leader.transform.position)).FirstOrDefault();
            if (marker == null)
            {
                yield return "no encounter in the Upper Workings";
            }

            foreach (var wait in WalkTo(marker.transform.position, 6f, marker.EncounterId, () => combat.InCombat))
            {
                yield return wait;
            }

            if (!combat.InCombat)
            {
                combat.StartCombat("Smoke test: the party attacks.", marker);
            }

            Write($"Fight started: {marker.EncounterId}, {combat.Encounter.Combatants.Count} combatants");
            var brain = new SimpleEnemyBrain();
            var started = Time.time;
            var steps = 0;
            var nextStatus = Time.time + 20f;
            var screens = FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            while (combat.InCombat && Time.time - started < 180f)
            {
                // X-5 holds the enemies' turns while a tutorial hint is up; close it as a player's next click would.
                if (screens != null && screens.Hints != null && screens.Hints.Showing != null)
                {
                    Write($"  Hint closed: {screens.Hints.Showing.Name}");
                    screens.Hints.Dismiss();
                }

                if (Time.time >= nextStatus)
                {
                    nextStatus = Time.time + 20f;
                    var held = CombatController.HoldEnemyTurns != null && CombatController.HoldEnemyTurns();
                    Write($"  Round {combat.Encounter?.Round}, {combat.Encounter?.Active?.Name}'s turn, player turn {combat.IsPlayerTurn}, busy {combat.IsBusy}, held {held}");
                }

                if (combat.IsPlayerTurn && !combat.IsBusy && Time.frameCount % 10 == 0)
                {
                    var active = combat.Encounter.Active;
                    var decision = steps++ > 8 ? AiDecision.EndTurn("smoke test step limit") : brain.Decide(combat.Encounter, active);
                    if (decision.EndsTurn || !combat.TryPerform(decision.Action, decision.Target, out _))
                    {
                        steps = 0;
                        combat.EndPlayerTurn();
                    }
                }

                if (combat.Encounter != null && combat.Encounter.Round > 6)
                {
                    // Long enough to have exercised both sides; finish the fight so the route can go on.
                    Write("  Round 7 reached: ending the fight");
                    foreach (var enemy in combat.Encounter.Enemies.Where(e => e.InTheFight).ToList())
                    {
                        enemy.Creature.TakeDamage(enemy.Creature.HitPoints + 1000);
                    }

                    if (combat.IsPlayerTurn)
                    {
                        combat.EndPlayerTurn();
                    }
                }

                yield return null;
            }

            if (combat.InCombat)
            {
                yield return "the fight didn't end";
            }

            Write($"Fight over: {combat.Encounter?.State}, round {combat.Encounter?.Round}");
            if (combat.Encounter?.State == EncounterState.Defeat)
            {
                yield return "the party lost the fight";
            }

            // 5. Quicksave.
            var service = SaveService.Instance;
            foreach (var wait in WaitFor(() => !combat.IsBusy, "the fight to settle"))
            {
                yield return wait;
            }

            // Story scenes and banter can start on arrival or after the fight; a save waits for them, and nobody is
            // here to click through, so end them.
            Crpg.Unity.Story.StoryDirector.BanterOn = false;
            if (Crpg.Unity.Dialogue.DialogueController.IsAnyOpen)
            {
                Write("Closed an open conversation before saving");
                Crpg.Unity.Dialogue.DialogueController.Active.Runner.Stop();
                yield return null;
                yield return null;
            }

            service.QuickSave();
            foreach (var wait in WaitFor(() => service.Slots.Quicksave() != null, "the quicksave"))
            {
                yield return wait;
            }

            var hp = GameSession.Party.Members.Select(m => m.Character.HitPoints).ToList();
            Write($"Quicksaved to {service.Slots.Folder} (HP {string.Join("/", hp)})");

            // 6. Quit to the main menu, then Continue.
            SceneManager.LoadScene(SceneNames.MainMenu);
            foreach (var wait in WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.MainMenu, "the main menu again"))
            {
                yield return wait;
            }

            var latest = service.Slots.Latest();
            Write($"Back at the main menu; Continue loads {latest?.Label}");
            var problem = latest == null ? "nothing to continue" : service.Load(latest);
            if (problem != null)
            {
                yield return "Continue failed: " + problem;
            }

            foreach (var wait in WaitForScene(SceneNames.MineUpperWorkings))
            {
                yield return wait;
            }

            var loaded = GameSession.Party.Members.Select(m => m.Character.HitPoints).ToList();
            if (!loaded.SequenceEqual(hp))
            {
                yield return $"loaded HP {string.Join("/", loaded)} differ from saved {string.Join("/", hp)}";
            }

            Write("Continue loaded the quicksave in the Upper Workings");
        }

        private IEnumerable<object> WaitForScene(string scene)
        {
            return WaitFor(() => SceneManager.GetActiveScene().name == scene && FindAnyObjectByType<PartyController>() != null && FindAnyObjectByType<CombatController>()?.Party != null, scene);
        }

        private IEnumerable<object> WaitFor(Func<bool> condition, string what)
        {
            var start = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - start > StepTimeout)
                {
                    yield return $"timed out waiting for {what}";
                    yield break;
                }

                yield return null;
            }

            // A couple of frames for the scene's components to settle.
            yield return null;
            yield return null;
        }

        /// <summary>Walks the whole party over the NavMesh to near a point (or until <paramref name="stopWhen"/>).</summary>
        private IEnumerable<object> WalkTo(Vector3 target, float within, string what, Func<bool> stopWhen = null)
        {
            var members = FindAnyObjectByType<PartyController>().Members;
            for (var i = 0; i < members.Count; i++)
            {
                var spot = target + new Vector3((i % 2) - 0.5f, 0f, -(i / 2)) * 1.2f;
                if (UnityEngine.AI.NavMesh.SamplePosition(spot, out var hit, 5f, UnityEngine.AI.NavMesh.AllAreas))
                {
                    members[i].Agent.SetDestination(hit.position);
                }
            }

            var leader = members[0];
            foreach (var wait in WaitFor(() => (stopWhen != null && stopWhen()) || Vector3.Distance(Flat(leader.transform.position), Flat(target)) <= within, what))
            {
                yield return wait;
            }
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            _log?.Dispose();
        }
    }
}
