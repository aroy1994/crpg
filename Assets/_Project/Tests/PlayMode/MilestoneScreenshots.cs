#if UNITY_EDITOR
// Screenshot captures drive the editor's Game view, so they exist only in the editor (not in a test player build).
using System.Collections;
using System.IO;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Ai;
using Crpg.Rules.Dice;
using Crpg.Unity.Combat;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Crpg.Tests.PlayMode
{
    /// <summary>
    /// Captures the milestone screenshots (TASKS.md rule 5). Explicit: it only runs when named, and needs the editor
    /// window (not -batchmode) so the Game view and HUD actually draw. Files go to docs/screenshots/.
    /// </summary>
    [Explicit("Run by name with the editor window open to refresh docs/screenshots.")]
    public partial class MilestoneScreenshots
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Movement.unity";
        private const string CreationScenePath = "Assets/_Project/Scenes/CharacterCreation.unity";

        private sealed class LoadedDice : IDiceRoller
        {
            public int Roll(int sides) => sides;
        }

        /// <summary>A natural 1 first, then every die comes up high.</summary>
        private sealed class OneThenLoaded : IDiceRoller
        {
            private bool _first = true;

            public int Roll(int sides)
            {
                if (_first && sides == 20)
                {
                    _first = false;
                    return 1;
                }

                return sides;
            }
        }

        private sealed class PassiveBrain : IEnemyBrain
        {
            public AiDecision Decide(Encounter encounter, Combatant self) => AiDecision.EndTurn("screenshot staging");
        }

        private static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs", "screenshots"));

        [UnityTest]
        public IEnumerator M2_FirstTurnBasedFight()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            HeroPointQuiet.ForSceneParty();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            yield return new WaitForSeconds(0.5f);
            var combat = Object.FindAnyObjectByType<CombatController>();
            combat.AiStepDelay = 0.3f;
            combat.DiceRoller = new RandomDiceRoller(4);

            // Walk the party in through the doorway so the fight starts on sight.
            var party = Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>();
            party.OrderMove(new Vector3(-4f, 0f, 6.5f));
            yield return WaitUntil(() => combat.InCombat, 30f);
            yield return WaitUntil(() => combat.IsPlayerTurn, 60f);
            yield return new WaitForSeconds(0.4f);
            yield return Capture("M2-1");

            // Play party turns until someone lands a Strike, then catch the floating text and the roll in the log.
            var struck = false;
            for (var turn = 0; turn < 16 && !struck && combat.InCombat; turn++)
            {
                yield return WaitUntil(() => combat.IsPlayerTurn || !combat.InCombat, 60f);
                var before = combat.Encounter.Log.Entries.Count(e => e.Summary.Contains(" strikes at "));
                yield return StrikeOnce(combat);
                struck = combat.Encounter.Log.Entries.Count(e => e.Summary.Contains(" strikes at ")) > before;
                if (!struck && combat.IsPlayerTurn)
                {
                    combat.EndPlayerTurn();
                }
            }

            yield return new WaitForSeconds(0.35f);
            yield return Capture("M2-2");

            // Finish quickly for the Victory banner.
            combat.Encounter.Roller = new LoadedDice();
            combat.Brain = new PassiveBrain();
            combat.AiStepDelay = 0.02f;
            Time.timeScale = 4f;
            var start = Time.realtimeSinceStartup;
            while (combat.InCombat && Time.realtimeSinceStartup - start < 120f)
            {
                if (combat.IsPlayerTurn)
                {
                    yield return StrikeOnce(combat);
                    if (combat.IsPlayerTurn)
                    {
                        combat.EndPlayerTurn();
                    }
                }

                yield return null;
            }

            Time.timeScale = 1f;
            yield return new WaitForSeconds(1.2f);
            yield return Capture("M2-3");
            Assert.AreEqual(EncounterState.Victory, combat.Encounter.State);
        }

        /// <summary>M3-1: character creation part-way through, on the boosts step with the live sheet.</summary>
        [UnityTest]
        public IEnumerator Maneuvers_4_2h_TripAndShove()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            HeroPointQuiet.ForSceneParty();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            yield return new WaitForSeconds(0.5f);
            var combat = Object.FindAnyObjectByType<CombatController>();
            combat.AiStepDelay = 0.3f;
            combat.Brain = new PassiveBrain();
            var party = Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>();
            party.OrderMove(new Vector3(-4f, 0f, 6.5f));
            yield return WaitUntil(() => combat.InCombat, 30f);
            yield return WaitUntil(() => combat.IsPlayerTurn, 60f);

            // Stage it: the active hero (hand freed) steps up beside the nearest bandit, and the dice roll high.
            var actor = combat.ActiveCombatant;
            actor.Shield = null;
            actor.HeldWeaponIds = actor.Weapons.Where(w => w.Hands == 1).Take(1).Select(w => w.Id).ToList();
            var foe = combat.Encounter.FoesOf(actor).Where(f => !f.IsRemoved).OrderBy(f => CombatGeometry.Distance(actor, f)).First();
            var dx = actor.Position.X - foe.Position.X;
            var dz = actor.Position.Z - foe.Position.Z;
            var length = Mathf.Max(0.01f, Mathf.Sqrt((dx * dx) + (dz * dz)));
            actor.Position = new Crpg.Game.Movement.GroundPoint(foe.Position.X + (dx / length * 5f), foe.Position.Z + (dz / length * 5f));
            combat.ViewOf(actor).Agent.Warp(combat.Terrain.ToWorld(actor.Position));
            combat.Encounter.Roller = new LoadedDice();
            yield return new WaitForSeconds(0.4f);

            Assert.IsTrue(combat.TryPerform(CombatActions.Trip, ActionTarget.For(foe), out var whyNot), whyNot);
            Object.FindAnyObjectByType<Crpg.UI.Combat.CombatHud>().MoreOpen = true;
            yield return new WaitForSeconds(0.5f);
            yield return Capture("4-2h-1");

            Assert.IsTrue(combat.TryPerform(CombatActions.Shove, ActionTarget.For(foe), out whyNot), whyNot);
            yield return new WaitForSeconds(1.2f);
            yield return Capture("4-2h-2");
        }

        /// <summary>4-9: a missed Strike stops for "Reroll (1 Hero Point) / Keep"; the reroll hits; the sheet's toggle.</summary>
        [UnityTest]
        public IEnumerator HeroPoints_4_9_RerollPrompt()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            yield return new WaitForSeconds(0.5f);
            var combat = Object.FindAnyObjectByType<CombatController>();
            combat.AiStepDelay = 0.3f;
            combat.Brain = new PassiveBrain();
            foreach (var member in Crpg.Unity.Session.GameSession.PartyForScene().Members)
            {
                member.HeroPoints.Current = 2;
            }

            var party = Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>();
            party.OrderMove(new Vector3(-4f, 0f, 6.5f));
            yield return WaitUntil(() => combat.InCombat, 30f);
            yield return WaitUntil(() => combat.IsPlayerTurn, 60f);

            var actor = combat.ActiveCombatant;
            var foe = combat.Encounter.FoesOf(actor).Where(f => !f.IsRemoved).OrderBy(f => CombatGeometry.Distance(actor, f)).First();
            var dx = actor.Position.X - foe.Position.X;
            var dz = actor.Position.Z - foe.Position.Z;
            var length = Mathf.Max(0.01f, Mathf.Sqrt((dx * dx) + (dz * dz)));
            actor.Position = new Crpg.Game.Movement.GroundPoint(foe.Position.X + (dx / length * 5f), foe.Position.Z + (dz / length * 5f));
            combat.ViewOf(actor).Agent.Warp(combat.Terrain.ToWorld(actor.Position));

            // Swap the dice under the hero point wrapper: a natural 1 first, then high rolls.
            combat.UseDiceInThisFight(new OneThenLoaded());
            yield return new WaitForSeconds(0.4f);

            var weapon = actor.MeleeWeapon;
            Assert.IsNotNull(weapon, "the active hero has a melee weapon");
            var foeHp = foe.Creature.HitPoints;
            Assert.IsTrue(combat.TryPerform(new StrikeAction(weapon), ActionTarget.For(foe), out var whyNot), whyNot);
            Assert.IsNotNull(combat.HeroPointQuestion, "the missed Strike waits on the hero point question");
            Assert.IsTrue(combat.IsBusy);
            yield return new WaitForSeconds(0.5f);
            yield return Capture("4-9-1");

            combat.AnswerHeroPoint(true);
            Assert.IsNull(combat.HeroPointQuestion);
            Assert.AreEqual(1, actor.HeroPoints.Current);
            Assert.Less(foe.Creature.HitPoints, foeHp, "the reroll hit");
            yield return new WaitForSeconds(1.0f);
            yield return Capture("4-9-2");

            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            screens.Select(0);
            screens.OpenSheet();
            yield return new WaitForSeconds(0.8f);
            yield return CaptureWithUi("4-9-3");
        }

        /// <summary>4-8: Options with the difficulty setting, then the bandit encounter fought on Hard.</summary>
        [UnityTest]
        public IEnumerator Encounters_4_8_OptionsAndHard()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            HeroPointQuiet.ForSceneParty();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            yield return new WaitForSeconds(0.5f);
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            screens.GameMenu.Open();
            screens.GameMenu.OpenOptions();
            screens.GameMenu.SetDifficulty(Difficulty.Hard);
            yield return new WaitForSeconds(0.5f);
            yield return CaptureWithUi("4-8-1");
            screens.GameMenu.Close();

            try
            {
                var combat = Object.FindAnyObjectByType<CombatController>();
                combat.AiStepDelay = 0.3f;
                combat.Brain = new PassiveBrain();
                var party = Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>();
                party.OrderMove(new Vector3(-4f, 0f, 6.5f));
                yield return WaitUntil(() => combat.InCombat, 30f);
                yield return WaitUntil(() => combat.IsPlayerTurn, 60f);
                yield return new WaitForSeconds(0.5f);
                yield return Capture("4-8-2");
            }
            finally
            {
                Crpg.Unity.Session.GameSession.PartyForScene().Difficulty = Difficulty.Normal;
            }
        }

        /// <summary>B-9: the UI Toolkit combat HUD: an action tooltip, the Spells panel, and a Strike's log breakdown.</summary>
        [UnityTest]
        public IEnumerator B9_CombatHud()
        {
            var combat = (CombatController)null;
            yield return VanceTurnNearEnemies(c => combat = c);
            var hud = Object.FindAnyObjectByType<Crpg.UI.Combat.CombatHud>();
            var root = hud.View.Container;
            var button = root.Query<UnityEngine.UIElements.Button>(className: "combat-action").ToList().First(b => b.text.StartsWith("Strike"));
            var bounds = button.worldBound;
            var scale = Screen.width / root.panel.visualTree.worldBound.width;
            for (var i = 0; i < 20; i++)
            {
                PointMouseAt(new Vector2(bounds.center.x * scale, Screen.height - (bounds.center.y * scale)));
                yield return null;
            }

            hud.MoreOpen = true;
            yield return new WaitForSeconds(0.3f);
            yield return CaptureWithUi("B-9-1");
            hud.MoreOpen = false;

            PointMouseAt(new Vector2(10f, 10f));
            hud.SpellListOpen = true;
            yield return new WaitForSeconds(0.4f);
            yield return CaptureWithUi("B-9-2");

            hud.SpellListOpen = false;
            combat.DiceRoller = new LoadedDice();
            var actor = combat.ActiveCombatant;
            var foe = combat.Encounter.FoesOf(actor).Where(f => f.InTheFight).OrderBy(f => CombatGeometry.Distance(actor, f)).First();
            var spell = CastSpellActionFor(actor, "spell.force-barrage") ?? (ICombatAction)combat.DefaultStrike(actor, foe);
            combat.TryPerform(spell, ActionTarget.For(foe), out _);
            yield return new WaitForSeconds(0.5f);
            yield return CaptureWithUi("B-9-3");
        }

        private static ICombatAction CastSpellActionFor(Combatant actor, string spellId) =>
            Crpg.Game.Combat.Spells.CastSpellAction.For(actor, new System.Collections.Generic.HashSet<string>()).FirstOrDefault(s => s.Spell.Id == spellId && s.Option.Usable);

        /// <summary>B-8: the Options screen (Gameplay and Controls tabs) and the first-fight hint.</summary>
        [UnityTest]
        public IEnumerator B8_OptionsAndAHint()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            HeroPointQuiet.ForSceneParty();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            yield return new WaitForSeconds(0.5f);
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            screens.GameMenu.Open();
            screens.GameMenu.OpenOptions();
            yield return new WaitForSeconds(0.5f);
            yield return CaptureWithUi("B-8-1");
            screens.GameMenu.OptionsScreen.ShowTab(Crpg.UI.Menu.OptionsView.Tab.Controls);
            yield return new WaitForSeconds(0.5f);
            yield return CaptureWithUi("B-8-2");
            screens.GameMenu.Close();

            try
            {
                Crpg.Unity.Settings.OptionsService.Current.Gameplay.Hints = true;
                Crpg.Game.Settings.GameplayOptions.Hints = true;
                var combat = Object.FindAnyObjectByType<CombatController>();
                combat.AiStepDelay = 0.3f;
                combat.Brain = new PassiveBrain();
                var party = Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>();
                party.OrderMove(new Vector3(-4f, 0f, 6.5f));
                yield return WaitUntil(() => combat.InCombat, 30f);
                yield return WaitUntil(() => combat.IsPlayerTurn, 60f);
                yield return new WaitForSeconds(0.5f);
                Assert.IsNotNull(screens.Hints.Showing, "the first-fight hint is up");
                yield return CaptureWithUi("B-8-3");
            }
            finally
            {
                SaveFolderSetup.UseTestOptions();
            }
        }

        /// <summary>M7: the dark cellar lit by a torch, with the spear trap found; then the strongbox's lock panel.</summary>
        [UnityTest]
        public IEnumerator M7_DarkCellarTorchAndTrap()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            HeroPointQuiet.ForSceneParty();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            yield return new WaitForSeconds(0.3f);
            var exploration = Object.FindAnyObjectByType<Crpg.Unity.Exploration.ExplorationController>();
            exploration.Roller = new ExplorationSceneTests.FixedDice(20);
            var registry = Crpg.Unity.Content.ContentSource.Registry;
            var views = exploration.PartyViews.ToArray();
            var members = views.Select(exploration.MemberOf).ToArray();
            members[1].Activity = Crpg.Game.Exploration.ExplorationActivity.Search;
            members[0].Activity = Crpg.Game.Exploration.ExplorationActivity.Scout;
            var torch = new Crpg.Game.Inventory.InventoryItem(registry.Get<Crpg.Data.ItemData>("item.torch"));
            members[1].Inventory.Grid.TryAdd(torch);
            members[1].Inventory.TryEquip(torch, Crpg.Game.Inventory.EquipSlot.OffHand);

            var spots = new[] { new Vector3(22.5f, 0f, -12f), new Vector3(23.5f, 0f, -11f), new Vector3(23.2f, 0f, -12.8f), new Vector3(21.8f, 0f, -10.6f) };
            for (var i = 0; i < views.Length; i++)
            {
                views[i].Agent.Warp(spots[i % spots.Length]);
            }

            var rig = Object.FindAnyObjectByType<Crpg.Unity.Movement.IsometricCameraRig>();
            rig.LookAt(new Vector3(25f, 0f, -12.5f));
            rig.Distance = 16f;
            exploration.Tick();
            yield return new WaitForSeconds(2.5f);
            yield return CaptureWithUi("M7-1");

            var box = Object.FindAnyObjectByType<Crpg.Unity.Exploration.LockedContainer>();
            views[0].Agent.Warp(box.transform.position + new Vector3(-1f, 0f, 1.3f));
            members[0].Inventory.Grid.TryAdd(new Crpg.Game.Inventory.InventoryItem(registry.Get<Crpg.Data.ItemData>("item.thieves-toolkit")));
            rig.LookAt(box.transform.position + new Vector3(-2f, 0f, 2f));
            exploration.Select(box);
            yield return new WaitForSeconds(1f);
            yield return CaptureWithUi("M7-2");
        }

        [UnityTest]
        public IEnumerator M5_JournalAndDream()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            HeroPointQuiet.ForSceneParty();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            yield return new WaitForSeconds(0.3f);
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            var exploration = Object.FindAnyObjectByType<Crpg.Unity.Exploration.ExplorationController>();
            exploration.Roller = new ExplorationSceneTests.FixedDice(10);
            var party = exploration.Party;

            // A quest under way, with one objective done, and one finished.
            party.Quests.Start("quest.test-missing-patrol");
            party.Clock.Advance(90);
            party.Flags.Set("flag.test-cellar-cache-found", true);
            var views = exploration.PartyViews.ToArray();
            for (var i = 0; i < views.Length; i++)
            {
                views[i].Agent.Warp(new Vector3(-8f + i * 0.9f, 0f, -14f));
            }

            var rig = Object.FindAnyObjectByType<Crpg.Unity.Movement.IsometricCameraRig>();
            rig.LookAt(new Vector3(-6f, 0f, -14f));
            exploration.Tick();
            screens.ToggleJournal();
            yield return new WaitForSeconds(1.5f);
            yield return CaptureWithUi("M5-1");
            screens.ToggleJournal();

            // A completed rest by the campfire brings the test dream.
            exploration.Rest();
            var panel = screens.Dialogue;
            var start = Time.realtimeSinceStartup;
            while (!(panel.IsWaitingOnLine && panel.Speaker == Crpg.UI.Dialogue.DialoguePanel.MarkSpeaker) && Time.realtimeSinceStartup - start < 10f)
            {
                if (panel.IsWaitingOnLine)
                {
                    panel.Continue();
                }

                yield return new WaitForSeconds(0.3f);
            }

            yield return new WaitForSeconds(0.5f);
            yield return CaptureWithUi("M5-2");
        }

        [UnityTest]
        public IEnumerator B1_DreamLightReadoutAndAlly()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            Crpg.Unity.Session.GameSession.Clear();
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            HeroPointQuiet.ForSceneParty();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            yield return new WaitForSeconds(0.3f);
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            var exploration = Object.FindAnyObjectByType<Crpg.Unity.Exploration.ExplorationController>();
            exploration.Roller = new ExplorationSceneTests.FixedDice(10);
            var views = exploration.PartyViews.ToArray();
            for (var i = 0; i < views.Length; i++)
            {
                views[i].Agent.Warp(new Vector3(-8f + i * 0.9f, 0f, -14f));
            }

            var rig = Object.FindAnyObjectByType<Crpg.Unity.Movement.IsometricCameraRig>();
            rig.LookAt(new Vector3(-6f, 0f, -14f));
            exploration.Tick();

            // The dream: darker, with the HUD and toasts hidden (a toast that arrives now waits for the end).
            exploration.Rest();
            var panel = screens.Dialogue;
            var start = Time.realtimeSinceStartup;
            while (!(panel.IsWaitingOnLine && panel.Speaker == Crpg.UI.Dialogue.DialoguePanel.MarkSpeaker) && Time.realtimeSinceStartup - start < 10f)
            {
                if (panel.IsWaitingOnLine)
                {
                    panel.Continue();
                }

                yield return new WaitForSeconds(0.3f);
            }

            screens.Notes.ShowText("Quest updated: The Missing Patrol", Time.unscaledTime);
            yield return new WaitForSeconds(0.5f);
            yield return CaptureWithUi("B-1-1");

            // The mine by torchlight: the readout says the place is dark and who carries the torch; no test hint line.
            Crpg.Unity.Session.GameSession.Clear();
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Mine_UpperWorkings.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(0.5f);
            exploration = Object.FindAnyObjectByType<Crpg.Unity.Exploration.ExplorationController>();
            var registry = Crpg.Unity.Content.ContentSource.Registry;
            views = exploration.PartyViews.ToArray();
            var spots = new[] { new Vector3(27f, 0f, 0f), new Vector3(25.5f, 0f, 0.8f), new Vector3(25f, 0f, -0.8f), new Vector3(23.5f, 0f, 0f) };
            for (var i = 0; i < views.Length; i++)
            {
                views[i].Agent.Warp(spots[i]);
            }

            var bearer = exploration.MemberOf(views[1]);
            var torch = new Crpg.Game.Inventory.InventoryItem(registry.Get<Crpg.Data.ItemData>("item.torch"));
            bearer.Inventory.Grid.TryAdd(torch);
            bearer.Inventory.TryEquip(torch, Crpg.Game.Inventory.EquipSlot.OffHand);
            rig = Object.FindAnyObjectByType<Crpg.Unity.Movement.IsometricCameraRig>();
            rig.LookAt(new Vector3(30f, 0f, 0f));
            rig.Distance = 20f;
            exploration.Tick();
            yield return new WaitForSeconds(2f);
            yield return CaptureWithUi("B-1-2");

            // The ally test fight: the Grey Company veteran fights beside the party; Hard makes the bandits elite (long names).
            Crpg.Unity.Session.GameSession.Clear();
            Crpg.Unity.Session.GameSession.NewGame(registry.Get<Crpg.Data.BuildData>("build.hero").Clone(), withTestCompanions: true).Difficulty = Crpg.Game.Combat.Difficulty.Hard;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Test_Allies.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(0.5f);
            var combat = Object.FindAnyObjectByType<Crpg.Unity.Combat.CombatController>();
            combat.StartCombat("Test: the bandits attack.", Object.FindAnyObjectByType<Crpg.Unity.Combat.EncounterMarker>());
            rig = Object.FindAnyObjectByType<Crpg.Unity.Movement.IsometricCameraRig>();
            yield return new WaitForSeconds(0.5f);
            rig.LookAt(new Vector3(0f, 0f, -1f));
            rig.Distance = 22f;
            yield return new WaitForSeconds(1.5f);
            yield return CaptureWithUi("B-1-3");
        }

        [UnityTest]
        public IEnumerator M8a_SilverdellAndTheMine()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            // Shaders compiled in the background show as cyan placeholders: compile them before drawing instead.
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            Crpg.Unity.Session.GameSession.Clear();
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Silverdell.unity", new LoadSceneParameters(LoadSceneMode.Single));
            HeroPointQuiet.ForSceneParty();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            yield return new WaitForSeconds(0.5f);
            var rig = Object.FindAnyObjectByType<Crpg.Unity.Movement.IsometricCameraRig>();
            // An overview needs more height than the rig allows in play: pause it and lift the camera.
            yield return new WaitForSeconds(0.5f);
            rig.enabled = false;
            var view = rig.GetComponentInChildren<Camera>();
            view.farClipPlane = 400f;
            view.transform.position = new Vector3(-4f, 0f, 2f) - (view.transform.forward * 105f);
            yield return new WaitForSeconds(1f);
            yield return CaptureWithUi("M8a-1");

            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Mine_UpperWorkings.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(0.5f);
            var exploration = Object.FindAnyObjectByType<Crpg.Unity.Exploration.ExplorationController>();
            var registry = Crpg.Unity.Content.ContentSource.Registry;
            var views = exploration.PartyViews.ToArray();
            var spots = new[] { new Vector3(27f, 0f, 0f), new Vector3(25.5f, 0f, 0.8f), new Vector3(25f, 0f, -0.8f), new Vector3(23.5f, 0f, 0f) };
            for (var i = 0; i < views.Length; i++)
            {
                views[i].Agent.Warp(spots[i]);
            }

            var bearer = exploration.MemberOf(views[1]);
            var torch = new Crpg.Game.Inventory.InventoryItem(registry.Get<Crpg.Data.ItemData>("item.torch"));
            bearer.Inventory.Grid.TryAdd(torch);
            bearer.Inventory.TryEquip(torch, Crpg.Game.Inventory.EquipSlot.OffHand);
            rig = Object.FindAnyObjectByType<Crpg.Unity.Movement.IsometricCameraRig>();
            rig.LookAt(new Vector3(34f, 0f, 0f));
            rig.Distance = 24f;
            exploration.Tick();
            yield return new WaitForSeconds(2.5f);
            yield return CaptureWithUi("M8a-2");

            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Mine_Breach.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(0.5f);
            exploration = Object.FindAnyObjectByType<Crpg.Unity.Exploration.ExplorationController>();
            views = exploration.PartyViews.ToArray();
            for (var i = 0; i < views.Length; i++)
            {
                views[i].Agent.Warp(new Vector3(50f + (i * 0.9f), 0f, (i % 2) - 0.5f));
            }

            bearer = exploration.MemberOf(views[0]);
            torch = new Crpg.Game.Inventory.InventoryItem(registry.Get<Crpg.Data.ItemData>("item.torch"));
            bearer.Inventory.Grid.TryAdd(torch);
            bearer.Inventory.TryEquip(torch, Crpg.Game.Inventory.EquipSlot.OffHand);
            rig = Object.FindAnyObjectByType<Crpg.Unity.Movement.IsometricCameraRig>();
            rig.LookAt(new Vector3(58f, 0f, 0f));
            rig.Distance = 30f;
            exploration.Tick();
            yield return new WaitForSeconds(2.5f);
            yield return CaptureWithUi("M8a-3");
        }

        [UnityTest]
        public IEnumerator M3_1_CharacterCreation()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(CreationScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            yield return new WaitForSeconds(0.3f);
            var screen = Object.FindAnyObjectByType<Crpg.UI.Creation.CharacterCreationScreen>();
            var draft = screen.View.Draft;
            draft.SetAncestry("ancestry.dwarf");
            draft.HeritageId = "heritage.rock-dwarf";
            draft.SetBackground("background.guard");
            draft.SetClass("class.fighter");
            draft.AncestryFreeBoosts.Add(Crpg.Rules.Statistics.CoreAttribute.Strength);
            draft.BackgroundBoost = Crpg.Rules.Statistics.CoreAttribute.Strength;
            draft.BackgroundFreeBoost = Crpg.Rules.Statistics.CoreAttribute.Constitution;
            draft.KeyAttribute = Crpg.Rules.Statistics.CoreAttribute.Strength;
            draft.FreeBoosts.AddRange(new[] { Crpg.Rules.Statistics.CoreAttribute.Strength, Crpg.Rules.Statistics.CoreAttribute.Dexterity });
            draft.Appearance.Body = "body.broad";
            draft.Appearance.Hair = "hair.braided";
            draft.Appearance.HairColor = "#a83a1e";
            draft.Appearance.SkinColor = "#b07850";
            draft.Name = "Bram Stoneward";
            screen.View.Go(Crpg.Game.Characters.CreationStep.Boosts);
            yield return new WaitForSeconds(1.2f);
            yield return CaptureWithUi("M3-1");
        }

        /// <summary>M3-2: the character sheet of a quick-start character with a level-up waiting.</summary>
        [UnityTest]
        public IEnumerator M3_2_CharacterSheet()
        {
            yield return LoadPlaySceneWith("build.quickstart-cleric");
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            screens.Party.MainCharacter.AddExperience(1000);
            screens.Select(0);
            screens.OpenSheet();
            yield return new WaitForSeconds(0.8f);
            yield return CaptureWithUi("M3-2");
        }

        /// <summary>M3-3: the inventory grid and slots beside the test merchant's goods.</summary>
        [UnityTest]
        public IEnumerator M3_3_Inventory()
        {
            yield return LoadPlaySceneWith("build.quickstart-fighter");
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            var merchant = Object.FindObjectsByType<Crpg.Unity.World.Interactable>(FindObjectsSortMode.None).First(i => i.Kind == Crpg.Unity.World.InteractableKind.Merchant);
            screens.Select(0);
            screens.OpenMerchant(merchant.DisplayName, merchant.StockItemIds);
            yield return new WaitForSeconds(0.8f);
            yield return CaptureWithUi("M3-3");
        }

        /// <summary>M4-1: Vance aims Breathe Fire; the cone shows on the ground and the enemies in it are tinted.</summary>
        [UnityTest]
        public IEnumerator M4_1_AimingAnAreaSpell()
        {
            var combat = (CombatController)null;
            yield return VanceTurnNearEnemies(c => combat = c);
            var vance = combat.ActiveCombatant;
            var cast = Crpg.Game.Combat.Spells.CastSpellAction.For(vance).First(a => a.Spell.Id == "spell.breathe-fire" && a.Option.Usable);
            combat.ChooseAction(cast);
            var foe = combat.Encounter.FoesOf(vance).Where(f => f.InTheFight).OrderBy(f => CombatGeometry.Distance(vance, f)).First();
            var aim = combat.ViewOf(foe).transform.position;
            for (var i = 0; i < 40; i++)
            {
                PointMouseAt(combat.ViewCamera.WorldToScreenPoint(aim));
                yield return null;
            }

            yield return CaptureWithUi("M4-1");
        }

        /// <summary>M4-2: the Spells panel in combat, Vance's prepared spells, cantrips and slots.</summary>
        [UnityTest]
        public IEnumerator M4_2_SpellListInCombat()
        {
            var combat = (CombatController)null;
            yield return VanceTurnNearEnemies(c => combat = c);
            var hud = Object.FindAnyObjectByType<Crpg.UI.Combat.CombatHud>();
            hud.SpellListOpen = true;
            var vanceView = combat.ViewOf(combat.ActiveCombatant);
            for (var i = 0; i < 30; i++)
            {
                // Rest the mouse on the first spell row so its details show beside the panel.
                PointMouseAt(new Vector2((Screen.width - 760f) / 2f + 120f, 300f));
                yield return null;
            }

            Assert.IsNotNull(vanceView);
            yield return CaptureWithUi("M4-2");
        }

        /// <summary>M4-3: the Prepare Spells screen for Vance, with his spellbook alongside.</summary>
        [UnityTest]
        public IEnumerator M4_3_PrepareSpells()
        {
            yield return LoadPlaySceneWith("build.hero");
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            var vance = screens.Party.Members.First(m => m.Build.Id == "build.vance");
            screens.Select(screens.Party.Members.ToList().IndexOf(vance));
            screens.OpenPrepareSpells(vance);
            yield return new WaitForSeconds(0.8f);
            yield return CaptureWithUi("M4-3");
        }

        /// <summary>
        /// O-1: at 1920x1080 and 1280x720, no element of any open window or screen overlaps the HUD (selection readout,
        /// toolbar, controls line). Captures Prepare Spells at both sizes (O-1-1, O-1-2).
        /// </summary>
        [UnityTest]
        public IEnumerator O1_ScreensClearTheHud()
        {
            foreach (var (width, height, shot) in new[] { (1920, 1080, "O-1-1"), (1280, 720, "O-1-2") })
            {
                yield return LoadPlaySceneWith("build.hero");
                UseFixedGameViewSize(width, height);
                yield return new WaitForSeconds(0.5f);
                var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
                var vance = screens.Party.Members.First(m => m.Build.Id == "build.vance");

                screens.ToggleSheet();
                screens.ToggleInventory();
                yield return new WaitForSeconds(0.3f);
                AssertClearOfHud(screens, $"sheet and inventory at {width}x{height}");
                screens.CloseAll();

                screens.Select(screens.Party.Members.ToList().IndexOf(vance));
                screens.OpenPrepareSpells(vance);
                yield return new WaitForSeconds(0.5f);
                AssertClearOfHud(screens, $"Prepare Spells at {width}x{height}");
                yield return CaptureWithUi(shot);
                screens.CloseModal();

                screens.OpenSpellbook(vance);
                yield return new WaitForSeconds(0.3f);
                AssertClearOfHud(screens, $"spellbook at {width}x{height}");
                screens.CloseModal();

                screens.GameMenu.Open();
                yield return new WaitForSeconds(0.2f);
                AssertClearOfHud(screens, $"Esc menu at {width}x{height}");
                screens.GameMenu.OpenScreen(Crpg.UI.Menu.SaveLoadMode.Load);
                yield return new WaitForSeconds(0.3f);
                AssertClearOfHud(screens, $"Load screen at {width}x{height}");
                screens.GameMenu.Close();

                DialogueDriver.Reset(screens.Dialogue);
                Object.FindAnyObjectByType<Crpg.Unity.Dialogue.DialogueController>().StartConversation("GateSergeant", "Sergeant Marsh");
                yield return new WaitForSeconds(0.5f);
                AssertClearOfHud(screens, $"dialogue at {width}x{height}");
                yield return DialogueDriver.Line(screens.Dialogue, "Sergeant Marsh");
                yield return DialogueDriver.Choose(screens.Dialogue, "Leave.");
                yield return DialogueDriver.Line(screens.Dialogue, "Sergeant Marsh");
            }

            UseFixedGameViewSize(1920, 1080);
        }

        /// <summary>Every visible element in the safe area stays out of the HUD's readout, toolbar and controls line.</summary>
        private static void AssertClearOfHud(Crpg.UI.Party.PartyScreens screens, string what)
        {
            var panelHeight = screens.SafeArea.panel.visualTree.worldBound.height;
            var hud = new[]
            {
                new Rect(10f, 10f, 360f, 64f), // selection readout (PartyController)
                screens.Toolbar.worldBound,
                new Rect(10f, panelHeight - 26f, 900f, 22f), // controls line
                new Rect(10f, panelHeight - 52f, 700f, 24f), // combat hint (CombatHud)
            };
            var problems = new System.Collections.Generic.List<string>();
            var checkedCount = 0;
            foreach (var element in screens.SafeArea.Query<VisualElement>().ToList())
            {
                var bounds = element.worldBound;
                if (element == screens.SafeArea || element.resolvedStyle.display == DisplayStyle.None || element.resolvedStyle.visibility == Visibility.Hidden || bounds.width < 1f || bounds.height < 1f || !IsShown(element))
                {
                    continue;
                }

                checkedCount++;
                foreach (var band in hud)
                {
                    if (bounds.Overlaps(band))
                    {
                        problems.Add($"{element.GetType().Name}.{string.Join(".", element.GetClasses())} {bounds} overlaps {band}");
                        break;
                    }
                }
            }

            Assert.Greater(checkedCount, 0, what + ": nothing open?");
            Assert.IsEmpty(problems, what + ": " + string.Join(" | ", problems.Take(10)));
        }

        private static bool IsShown(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
            {
                if (e.resolvedStyle.display == DisplayStyle.None)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>4-6: the Standing tab after a few choices, with the notes they raised.</summary>
        [UnityTest]
        public IEnumerator Standing_1_TabAndNotes()
        {
            yield return LoadPlaySceneWith("build.hero");
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            var standing = screens.Party.Standing;
            foreach (var id in new[] { "faction.grey-company", "faction.hollow-banners", "faction.free-lords", "faction.church", "individual.elinor-thorne", "individual.matthias-rook" })
            {
                standing.Meet(id);
            }

            standing.Change("faction.church", 12, "screenshot");
            standing.Change("individual.matthias-rook", -15, "screenshot");
            standing.Change("companion.tobias-underhill", 32, "screenshot");
            standing.Change(Crpg.Game.Story.StandingIds.GoodEvil, 35, "screenshot");
            yield return null;
            standing.Change("faction.grey-company", 20, "screenshot");
            standing.Change("individual.elinor-thorne", -12, "screenshot");
            screens.OpenSheet();
            screens.Sheet.ShowTab(Crpg.UI.Party.SheetTab.Standing);
            yield return new WaitForSeconds(0.5f);
            yield return CaptureWithUi("4-6-1");
        }

        /// <summary>4-5: the test conversation: a [The Mark] whisper (4-5-2), then the sergeant's line over options with two failed checks greyed (4-5-1).</summary>
        [UnityTest]
        public IEnumerator Dialogue_1_CheckOptionAndMark()
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            Crpg.Unity.Session.GameSession.Clear();
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            HeroPointQuiet.ForSceneParty();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            yield return new WaitForSeconds(0.5f);
            var controller = Object.FindAnyObjectByType<Crpg.Unity.Dialogue.DialogueController>();
            var panel = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>().Dialogue;
            var dice = new Crpg.Rules.Dice.ScriptedDiceRoller(4, 3);
            controller.Api.Dice = dice;
            DialogueDriver.Reset(panel);
            controller.StartConversation("GateSergeant", "Sergeant Marsh");
            yield return DialogueDriver.Line(panel, "Sergeant Marsh");
            yield return DialogueDriver.Choose(panel, "Why is the gate shut?");
            yield return DialogueDriver.Line(panel, "Sergeant Marsh");
            yield return DialogueDriver.Line(panel, "Tobs");
            yield return DialogueDriver.Choose(panel, "Waive the toll");
            yield return DialogueDriver.Line(panel, "Sergeant Marsh", "Nice try");
            yield return DialogueDriver.WaitFor(() => panel.IsMarkLine && panel.IsWaitingOnLine, "the whisper");
            yield return new WaitForSeconds(0.3f);
            yield return CaptureWithUi("4-5-2");
            yield return DialogueDriver.Line(panel, Crpg.UI.Dialogue.DialoguePanel.MarkSpeaker);
            yield return DialogueDriver.Choose(panel, "Ignore the whisper");
            yield return DialogueDriver.Line(panel, "", "fades");
            yield return DialogueDriver.Choose(panel, "toll laws");
            yield return DialogueDriver.WaitFor(() => panel.IsWaitingOnLine && panel.Text.Contains("charter"), "the answer");
            yield return DialogueDriver.Line(panel, "Sergeant Marsh");
            yield return DialogueDriver.Options(panel);
            yield return new WaitForSeconds(0.3f);
            yield return CaptureWithUi("4-5-1");
            yield return DialogueDriver.Choose(panel, "Leave.");
            yield return DialogueDriver.Line(panel, "Sergeant Marsh");
            Crpg.Unity.Session.GameSession.Clear();
        }

        /// <summary>4-4: the Load screen from the Esc menu, with a manual save, the quicksave and an autosave.</summary>
        [UnityTest]
        public IEnumerator Saves_1_LoadScreen()
        {
            yield return LoadPlaySceneWith("build.hero");
            var service = Crpg.Unity.Session.SaveService.Instance;
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            var controller = Object.FindAnyObjectByType<Crpg.Unity.Movement.PartyController>();
            yield return new WaitForSeconds(0.5f);
            service.SaveManual("Before the north room");
            yield return new WaitForSeconds(0.5f);
            controller.OrderMove(controller.Leader.transform.position + new Vector3(4f, 0f, 6f));
            yield return new WaitForSeconds(2f);
            service.QuickSave();
            yield return new WaitForSeconds(0.5f);
            screens.GameMenu.Open();
            screens.GameMenu.OpenScreen(Crpg.UI.Menu.SaveLoadMode.Load);
            yield return new WaitForSeconds(0.6f);
            yield return CaptureWithUi("4-4-1");
            screens.GameMenu.Close();
            Crpg.Unity.Session.GameSession.Clear();
        }

        /// <summary>Starts the test fight with passive enemies and plays party turns until it's Vance's, close to the enemies.</summary>
        private static IEnumerator VanceTurnNearEnemies(System.Action<CombatController> found)
        {
            yield return LoadPlaySceneWith("build.hero");
            var combat = Object.FindAnyObjectByType<CombatController>();
            found(combat);
            combat.Brain = new PassiveBrain();
            combat.AiStepDelay = 0.05f;
            combat.StartCombat("screenshot");
            var start = Time.realtimeSinceStartup;
            while (combat.InCombat && Time.realtimeSinceStartup - start < 90f)
            {
                yield return WaitUntil(() => combat.IsPlayerTurn, 30f);
                var actor = combat.ActiveCombatant;
                if (combat.ViewOf(actor)?.ContentId != "build.vance")
                {
                    combat.EndPlayerTurn();
                    yield return null;
                    continue;
                }

                var foe = combat.Encounter.FoesOf(actor).Where(f => f.InTheFight).OrderBy(f => CombatGeometry.Distance(actor, f)).First();
                if (CombatGeometry.Distance(actor, foe) <= 13f && actor.Creature.Turn.ActionsRemaining == 3)
                {
                    yield return new WaitForSeconds(0.4f);
                    yield break;
                }

                if (actor.Creature.Turn.ActionsRemaining < 3)
                {
                    combat.EndPlayerTurn();
                    continue;
                }

                // Stride toward the enemy, then end the turn so the next Vance turn starts close with 3 actions.
                var terrain = combat.Encounter.Terrain;
                var path = terrain.PathLengthFeet(actor.Position, foe.Position);
                combat.TryPerform(CombatActions.Stride, ActionTarget.At(terrain.PointAlongPath(actor.Position, foe.Position, Mathf.Min(actor.Creature.Speed, path - 10f))), out _);
                yield return WaitUntil(() => !combat.IsBusy, 10f);
                if (combat.IsPlayerTurn)
                {
                    combat.EndPlayerTurn();
                }
            }
        }

        /// <summary>Moves the Input System mouse (what the combat controller reads) to a screen point.</summary>
        private static void PointMouseAt(Vector2 screen)
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null)
            {
                UnityEngine.InputSystem.LowLevel.InputState.Change(mouse.position, screen);
            }
        }

        private static IEnumerator LoadPlaySceneWith(string buildId)
        {
#if UNITY_EDITOR
            UseFixedGameViewSize(1920, 1080);
            Crpg.Unity.Session.GameSession.NewGame(Crpg.Unity.Content.ContentSource.Registry.Get<Crpg.Data.BuildData>(buildId).Clone(), withTestCompanions: true);
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            HeroPointQuiet.ForSceneParty();
#else
            Assert.Ignore("Editor only.");
            yield break;
#endif
            yield return new WaitForSeconds(0.5f);
        }

#if UNITY_EDITOR
        /// <summary>Sets the Game view to a fixed resolution (adding it to the size list once) so captures are that size.</summary>
        private static void UseFixedGameViewSize(int width, int height)
        {
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
            var sizesType = System.Type.GetType("UnityEditor.GameViewSizes,UnityEditor");
            var sizeType = System.Type.GetType("UnityEditor.GameViewSize,UnityEditor");
            var kindType = System.Type.GetType("UnityEditor.GameViewSizeType,UnityEditor");
            var gameViewType = System.Type.GetType("UnityEditor.GameView,UnityEditor");
            var instance = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
            var groupKind = sizesType.GetProperty("currentGroupType", any).GetValue(instance);
            var group = sizesType.GetMethod("GetGroup", any).Invoke(instance, new[] { groupKind });
            var groupType = group.GetType();
            var count = (int)groupType.GetMethod("GetTotalCount", any).Invoke(group, null);
            var index = -1;
            for (var i = 0; i < count; i++)
            {
                var size = groupType.GetMethod("GetGameViewSize", any).Invoke(group, new object[] { i });
                if ((int)sizeType.GetProperty("width", any).GetValue(size) == width && (int)sizeType.GetProperty("height", any).GetValue(size) == height)
                {
                    index = i;
                    break;
                }
            }

            if (index < 0)
            {
                var fixedKind = System.Enum.Parse(kindType, "FixedResolution");
                var created = System.Activator.CreateInstance(sizeType, fixedKind, width, height, $"{width}x{height} (screenshots)");
                groupType.GetMethod("AddCustomSize", any).Invoke(group, new[] { created });
                index = count;
            }

            var gameView = UnityEditor.EditorWindow.GetWindow(gameViewType);
            gameViewType.GetMethod("SizeSelectionCallback", any).Invoke(gameView, new object[] { index, null });
        }
#endif

        private static IEnumerator StrikeOnce(CombatController combat)
        {
            for (var tries = 0; tries < 4 && combat.IsPlayerTurn; tries++)
            {
                var actor = combat.ActiveCombatant;
                var encounter = combat.Encounter;
                var foes = encounter.FoesOf(actor).Where(f => f.InTheFight).OrderBy(f => CombatGeometry.Distance(actor, f)).ToList();
                if (foes.Count == 0 || actor.Creature.Turn.ActionsRemaining == 0)
                {
                    yield break;
                }

                var strike = combat.DefaultStrike(actor, foes[0]);
                if (strike != null && combat.TryPerform(strike, ActionTarget.For(foes[0]), out _))
                {
                    yield break;
                }

                var path = encounter.Terrain.PathLengthFeet(actor.Position, foes[0].Position);
                var toward = encounter.Terrain.PointAlongPath(actor.Position, foes[0].Position, Mathf.Min(actor.Creature.Speed, path - 5f));
                if (path - 5f < 1f || !combat.TryPerform(CombatActions.Stride, ActionTarget.At(toward), out _))
                {
                    yield break;
                }

                yield return WaitUntil(() => !combat.IsBusy, 10f);
            }
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition, float timeoutSeconds)
        {
            var start = Time.realtimeSinceStartup;
            while (!condition() && Time.realtimeSinceStartup - start < timeoutSeconds)
            {
                yield return null;
            }
        }

        /// <summary>
        /// Captures the Game view as shown, UI Toolkit panels included (CaptureScreenshotAsTexture misses those in the
        /// editor). The file is written a frame or two later.
        /// </summary>
        private static IEnumerator CaptureWithUi(string name)
        {
            Directory.CreateDirectory(Folder);
            var path = Path.Combine(Folder, name + ".png");
            var before = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : System.DateTime.MinValue;
            ScreenCapture.CaptureScreenshot(path);
            var start = Time.realtimeSinceStartup;
            while ((!File.Exists(path) || File.GetLastWriteTimeUtc(path) == before) && Time.realtimeSinceStartup - start < 10f)
            {
                yield return null;
            }

            yield return new WaitForSecondsRealtime(0.3f);
            Debug.Log($"Saved {name}.png (with UI)");
        }

        /// <summary>
        /// X-4: Batch 7 screenshots are JPG (LFS is nearly full): captured with the UI as a PNG, then re-encoded at
        /// quality 85 and the PNG removed.
        /// </summary>
        private static IEnumerator CaptureJpg(string name)
        {
            yield return CaptureWithUi(name);
            var png = Path.Combine(Folder, name + ".png");
            if (!File.Exists(png))
            {
                yield break;
            }

            var texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            texture.LoadImage(File.ReadAllBytes(png));
            File.WriteAllBytes(Path.Combine(Folder, name + ".jpg"), texture.EncodeToJPG(85));
            File.Delete(png);
            Object.Destroy(texture);
            Debug.Log($"Saved {name}.jpg");
        }

        private static IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), texture.EncodeToPNG());
            Debug.Log($"Saved {name}.png at {texture.width}x{texture.height}");
            Object.Destroy(texture);
        }
    }
}

#endif
