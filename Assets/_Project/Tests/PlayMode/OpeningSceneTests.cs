using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Ai;
using Crpg.Rules.Dice;
using Crpg.UI.Party;
using Crpg.Unity.Combat;
using Crpg.Unity.Content;
using Crpg.Unity.Dialogue;
using Crpg.Unity.Exploration;
using Crpg.Unity.Movement;
using Crpg.Unity.Session;
using Crpg.Unity.Story;
using Crpg.Unity.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// T-3: a new game plays the opening (M1) from the track up to the mine, through the blast, the deep gallery and the
    /// escape (two fights and the injured miner), to waking in the Chapel of St. Wendel and walking out into Old Dell.
    /// </summary>
    public class OpeningSceneTests
    {
        private sealed class LoadedDice : IDiceRoller
        {
            public int Roll(int sides) => sides;
        }

        internal sealed class PassiveBrain : IEnemyBrain
        {
            public AiDecision Decide(Encounter encounter, Combatant self) => AiDecision.EndTurn("passive test enemy");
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
        public IEnumerator ANewGame_PlaysFromTheTrack_ToTheChapel_AndOutIntoOldDell()
        {
            yield return Play(null);
        }

        /// <summary>
        /// Plays the whole opening; <paramref name="capture"/> (optional) is called at the screenshot moments with a name
        /// suffix ("blast", "gallery", "miner", "chapel").
        /// </summary>
        public static IEnumerator Play(Func<string, IEnumerator> capture, Func<IEnumerator> afterFirstLines = null)
        {
            GameSession.NewGame(ContentSource.Registry.Get<Crpg.Data.BuildData>("build.quickstart-fighter").Clone());
            GameSession.BeginNewGame();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Opening && Object.FindAnyObjectByType<PartyController>() != null, "the opening");
            var party = GameSession.PartyForScene();
            Assert.AreEqual(1, party.Members.Count, "the story starts the main character alone");
            HeroPointQuiet.ForSceneParty();

            // The track: the first lines, the order and the quest.
            yield return Talk("the opening's first lines", Prefer());
            Assert.IsTrue(party.Flags.GetBool("flag.m1-start"));
            Assert.IsTrue(HasItem(party, "item.sealed-order"), "the sealed order is in the pack");
            Assert.AreEqual("sealed-order", party.Quests.StageOf("quest.unwritten-door"));
            StringAssert.Contains("Click the ground", Stage.Hint);

            // V-4: a new player stands about for a moment here, which is when the moving hint comes up.
            if (afterFirstLines != null)
            {
                yield return afterFirstLines();
            }

            // PT-2 (item 9): Coombs at the mine mouth (nothing blows up out here), in with him, and the blast at the face.
            yield return ThroughTheBlast(capture, checks: true);
            Assert.IsTrue(party.Flags.GetBool("flag.m1-face"));
            Assert.IsTrue(Marker("adit-collapse").activeSelf, "the adit came down behind");
            Assert.IsTrue(party.Flags.GetBool("flag.m1-blast"));
            Assert.IsTrue(party.Flags.GetBool("flag.m1-marked"));
            Assert.AreEqual("escape", party.Quests.StageOf("quest.unwritten-door"));
            Assert.Less(Vector3.Distance(Leader.transform.position, new Vector3(67f, 0f, -3f)), 3f, "thrown into the deep gallery");
            Assert.IsFalse(Marker("carvings").activeSelf);
            Assert.IsTrue(Marker("carvings-split").activeSelf, "the carvings split");

            // West: the tunnel falls in behind, then two rats.
            Warp(new Vector3(51f, 0f, 0f));
            yield return Talk("the collapse and the vermin warning", Prefer());
            Assert.IsTrue(Marker("collapse").activeSelf);
            Assert.IsTrue(party.Flags.GetBool("flag.m1-vermin-warned"));
            yield return Fight("encounter.opening-rat", required: true);

            // The second rat often hears the first fight and joins it; otherwise it waits in the low tunnel.
            yield return Fight("encounter.opening-rat-tunnel", required: false);
            var combat = Object.FindAnyObjectByType<CombatController>();
            Assert.IsTrue(combat.Views.Where(v => v.Side == CombatSide.Enemies && v.Combatant != null).All(v => !v.Combatant.CanFight), "both rats are beaten");

            // The injured miner, carried up.
            Warp(new Vector3(23f, 0f, 0f));
            yield return Talk("the injured miner", Prefer("carry you"), capture, "miner", whenText: "Dace Hollin. Deep crew.");
            Assert.IsTrue(party.Flags.GetBool("flag.m1-miner-saved"));
            Assert.IsFalse(party.Flags.GetBool("flag.m1-miner-left"));

            // Daylight: the fade, then the chapel. Hurt on the way out: days of care heal it.
            var hero = party.MainCharacter.Character;
            hero.SetHitPoints(1);
            Warp(new Vector3(19f, 0f, -3.5f));
            yield return Talk("daylight", Prefer());
            Assert.IsTrue(party.Flags.GetBool("flag.m1-escaped"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Chapel && Object.FindAnyObjectByType<PartyController>() != null, "the chapel");
            Assert.AreSame(party, GameSession.PartyForScene());
            yield return Talk("waking with Father Tobin", Prefer("Something cold"), capture, "chapel", whenText: "Did you... see anything");
            Assert.IsTrue(party.Flags.GetBool("flag.m1-woke"));
            Assert.IsTrue(party.Flags.GetBool("flag.m1-told-tobin-mark"));
            Assert.AreEqual("summoned", party.Quests.StageOf("quest.unwritten-door"));
            Assert.AreEqual(hero.MaxHitPoints, hero.HitPoints, "days of care heal the player");
            Assert.IsTrue(HasItem(party, "item.sealed-order"), "the order is still sealed in the pack");

            // Out through the door into Old Dell, by the chapel.
            var door = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude).Single(i => i.Kind == InteractableKind.Exit);
            Assert.AreEqual(SceneNames.Silverdell, door.TargetScene);
            var controller = Object.FindAnyObjectByType<PartyController>();
            GameSession.Travel(door.TargetScene, door.TargetSpawn);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Silverdell && Object.FindAnyObjectByType<PartyController>() != null
                && Object.FindAnyObjectByType<PartyController>() != controller, "Old Dell");
            yield return null;
            var spawn = Object.FindObjectsByType<SpawnPoint>(FindObjectsInactive.Exclude).Single(s => s.Id == "silverdell.chapel");
            Assert.Less(Vector3.Distance(Leader.transform.position, spawn.transform.position), 2.5f);
        }

        // ---- Helpers ----

        /// <summary>
        /// PT-2 (item 9): from the camp to waking in the deep gallery: Coombs at the mine mouth, through the mouth into
        /// the adit after him, down to the working face, and the blast (its conversation runs on to the waking).
        /// </summary>
        internal static IEnumerator ThroughTheBlast(Func<string, IEnumerator> capture = null, bool checks = false, Func<IEnumerator> inAdit = null)
        {
            var party = GameSession.PartyForScene();
            Warp(new Vector3(-17f, 0f, 1f));
            yield return Talk("Coombs at the mine mouth", Prefer("Lady Thorne's order"));
            if (checks)
            {
                Assert.IsTrue(party.Flags.GetBool("flag.m1-arrived"));
                Assert.IsFalse(party.Flags.GetBool("flag.m1-blast"), "no blast at the mouth");
                yield return WaitFor(() => !Marker("coombs").activeSelf, "Coombs gone in through the mouth", 20f);
            }

            // Through the mouth (a fade and a walk in) to the top of the adit.
            Warp(new Vector3(-11.2f, 0f, 0f));
            yield return WaitFor(() => Vector3.Distance(Leader.transform.position, new Vector3(31f, 0f, 38f)) < 4f, "the party in the adit");
            yield return WaitFor(() => Stage.FadeAmount < 0.01f, "the fade lifting in the adit");
            if (checks)
            {
                Assert.IsTrue(Marker("coombs-face").activeInHierarchy, "Coombs waits at the face");
            }

            if (inAdit != null)
            {
                yield return inAdit();
            }

            // Down the adit to the face: the blast throws the runner toward the deep gallery, and the adit falls behind.
            Warp(new Vector3(54.5f, 0f, 38f));
            yield return Talk("the face and the blast", Prefer(), capture, "gallery", whenText: "The cold settles");
            if (checks)
            {
                Assert.IsTrue(Marker("adit-collapse").activeSelf, "the adit came down behind");
            }
        }

        private static PartyMember Leader => Object.FindAnyObjectByType<PartyController>().Leader;

        internal static bool HasItem(Crpg.Game.Party.PartyState party, string id) =>
            party.Members.Any(m => m.Inventory.AllItems.Any(i => i.Item.Id == id));

        private static GameObject Marker(string id) =>
            Object.FindObjectsByType<StageMarker>(FindObjectsInactive.Include).Single(m => m.Id == id).gameObject;

        internal static void Warp(Vector3 at)
        {
            Assert.IsTrue(NavMesh.SamplePosition(at, out var hit, 2f, NavMesh.AllAreas), $"walkable at {at}");
            var members = Object.FindAnyObjectByType<PartyController>().Members.ToList();
            for (var i = 0; i < members.Count; i++)
            {
                members[i].Agent.Warp(hit.position + new Vector3(0f, 0f, i * 0.8f));
            }

            // The camera goes with them (follow is off by default).
            Object.FindAnyObjectByType<IsometricCameraRig>()?.LookAt(hit.position);
        }

        internal static string[] Prefer(params string[] options) => options;

        /// <summary>
        /// Waits for a conversation to open, then plays it through: continues every line and picks the first option that
        /// contains one of <paramref name="preferred"/> (else the first one). Captures once on a line containing
        /// <paramref name="whenText"/>.
        /// </summary>
        internal static IEnumerator Talk(string what, string[] preferred, Func<string, IEnumerator> capture = null, string shot = null, string whenText = null)
        {
            yield return WaitFor(() => DialogueController.IsAnyOpen, what + " to start");
            var panel = Object.FindAnyObjectByType<PartyScreens>().Dialogue;
            var captured = false;
            var start = Time.realtimeSinceStartup;
            while (DialogueController.IsAnyOpen && Time.realtimeSinceStartup - start < 90f)
            {
                var reading = Object.FindAnyObjectByType<PartyScreens>().Reading;
                var ending = Object.FindAnyObjectByType<PartyScreens>().Ending;
                if (ending.IsOpen)
                {
                    // T-6: the end screen: log the summary, then keep exploring.
                    Debug.Log($"[{what}] end screen: {string.Join(" / ", ending.Lines)}");
                    ending.Close();
                }
                else if (reading.IsOpen)
                {
                    // T-4: a letter or notice opened by the conversation: read, then put it down.
                    Debug.Log($"[{what}] reads: {reading.Text.Split('\n')[0]}");
                    reading.Close();
                }
                else if (panel.IsWaitingOnLine)
                {
                    if (!captured && capture != null && whenText != null && panel.Text.Contains(whenText))
                    {
                        captured = true;
                        yield return new WaitForSecondsRealtime(1.8f);
                        yield return capture(shot);
                    }

                    panel.Continue();
                }
                else if (panel.IsWaitingOnOptions)
                {
                    var texts = panel.Options.Select(o => o.Text).ToList();
                    var pick = texts.FindIndex(t => preferred.Any(p => t.Contains(p)));
                    Debug.Log($"[{what}] options: {string.Join(" | ", texts)} -> {Math.Max(0, pick) + 1}");
                    panel.Choose(Math.Max(0, pick) + 1);
                }

                yield return null;
            }

            Assert.IsFalse(DialogueController.IsAnyOpen, what + " finished");
            yield return null;
        }

        internal static IEnumerator Fight(string encounterId, bool required)
        {
            var marker = Object.FindObjectsByType<EncounterMarker>(FindObjectsInactive.Exclude).Single(m => m.EncounterId == encounterId);
            var combat = Object.FindAnyObjectByType<CombatController>();
            if (!combat.InCombat)
            {
                Warp(marker.transform.position + new Vector3(3f, 0f, 0f));
            }

            if (required)
            {
                // Noticing is a roll: if the rat hasn't seen the party yet, attack it (as clicking it does).
                var waited = Time.realtimeSinceStartup;
                while (!combat.InCombat && Time.realtimeSinceStartup - waited < 3f)
                {
                    yield return null;
                }

                if (!combat.InCombat)
                {
                    combat.StartCombat("The party attacks the giant rat.", marker);
                }

                yield return WaitFor(() => combat.InCombat, encounterId + " to start", 10f);
            }
            else
            {
                var waited = Time.realtimeSinceStartup;
                while (!combat.InCombat && Time.realtimeSinceStartup - waited < 4f)
                {
                    yield return null;
                }

                if (!combat.InCombat)
                {
                    yield break;
                }
            }

            combat.Encounter.Roller = new LoadedDice();
            combat.Brain = new PassiveBrain();
            combat.AiStepDelay = 0.02f;
            Time.timeScale = 4f;
            var start = Time.realtimeSinceStartup;
            while (combat.InCombat && Time.realtimeSinceStartup - start < 90f)
            {
                if (combat.IsPlayerTurn && !combat.IsBusy)
                {
                    var actor = combat.ActiveCombatant;
                    var foe = combat.Encounter.FoesOf(actor).Where(f => f.InTheFight).OrderBy(f => CombatGeometry.Distance(actor, f)).FirstOrDefault();
                    var strike = foe == null ? null : combat.DefaultStrike(actor, foe);
                    if (strike == null || !combat.TryPerform(strike, ActionTarget.For(foe), out _))
                    {
                        var path = foe == null ? 0f : combat.Encounter.Terrain.PathLengthFeet(actor.Position, foe.Position);
                        var toward = foe == null ? actor.Position : combat.Encounter.Terrain.PointAlongPath(actor.Position, foe.Position, Mathf.Min(actor.Creature.Speed, path - 5f));
                        if (path - 5f < 1f || actor.Creature.Turn.ActionsRemaining == 0 || !combat.TryPerform(CombatActions.Stride, ActionTarget.At(toward), out _))
                        {
                            combat.EndPlayerTurn();
                        }
                    }
                }

                yield return null;
            }

            Time.timeScale = 1f;
            var state = combat.InCombat
                ? $" (turn of {combat.ActiveCombatant?.Name}, player turn {combat.IsPlayerTurn}, busy {combat.IsBusy}; " +
                  string.Join(", ", combat.Encounter.Combatants.Select(c => $"{c.Name} {c.Creature.HitPoints}hp at {c.Position}")) + ")"
                : string.Empty;
            Assert.AreEqual(EncounterState.Victory, combat.Encounter.State, encounterId + " won" + state);
            yield return new WaitForSeconds(1f);
        }

        internal static IEnumerator WaitFor(Func<bool> condition, string what, float seconds = 30f)
        {
            var start = Time.realtimeSinceStartup;
            while (!condition() && Time.realtimeSinceStartup - start < seconds)
            {
                yield return null;
            }

            Assert.IsTrue(condition(), "timed out waiting for " + what);
        }
    }
}
