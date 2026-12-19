using System.Collections;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Ai;
using Crpg.Rules.Dice;
using Crpg.UI.Combat;
using Crpg.Unity.Combat;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Crpg.Tests.PlayMode
{
    /// <summary>B-9: a whole fight played through the UI Toolkit combat HUD's buttons (no IMGUI).</summary>
    public class CombatHudSceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Movement.unity";

        private sealed class LoadedDice : IDiceRoller
        {
            public int Roll(int sides) => sides;
        }

        private sealed class PassiveBrain : IEnemyBrain
        {
            public AiDecision Decide(Encounter encounter, Combatant self) => AiDecision.EndTurn("test");
        }

        private CombatController _combat;
        private CombatHud _hud;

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
            yield return null;

            // AA-1: a loading card from the test before this one (it outlives its scene for a moment) keeps the whole
            // HUD hidden. Wait for it to clear before looking at the HUD.
            var waitedForCard = 0f;
            while (Crpg.Unity.Interface.HudLayout.Loading && waitedForCard < 10f)
            {
                waitedForCard += Time.unscaledDeltaTime;
                yield return null;
            }

            yield return null;
            HeroPointQuiet.ForSceneParty();
            _combat = Object.FindAnyObjectByType<CombatController>();
            _hud = Object.FindAnyObjectByType<CombatHud>();
            _combat.AiStepDelay = 0.02f;
            Time.timeScale = 4f;
        }

        [UnityTearDown]
        public IEnumerator ResetTime()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator AFight_PlaysThroughTheHudButtons_ToVictory()
        {
            Assert.IsNotNull(_hud.View, "the UI Toolkit HUD is up");
            var root = _hud.View.Container;
            Assert.IsTrue(Visible(root, "combat-hint"), "the scene hint shows before the fight");

            _combat.DiceRoller = new LoadedDice();
            _combat.Brain = new PassiveBrain();
            _combat.StartCombat("hud test");
            yield return null;
            yield return null;

            Assert.AreEqual(_combat.Encounter.OrderForDisplay.Count(), root.Query(className: "combat-tile").ToList().Count, "a turn-order tile per combatant");
            Assert.IsTrue(Visible(root, "combat-bar"));
            Assert.IsTrue(Visible(root, "combat-log"));

            var strikes = 0;
            var floatsSeen = false;
            var start = Time.realtimeSinceStartup;
            while (_combat.InCombat && Time.realtimeSinceStartup - start < 120f)
            {
                floatsSeen |= root.Query(className: "combat-float").ToList().Count > 0;
                if (!_combat.IsPlayerTurn)
                {
                    yield return null;
                    continue;
                }

                yield return null; // let the bar catch up with this turn
                var actor = _combat.ActiveCombatant;
                var encounter = _combat.Encounter;
                var foes = encounter.FoesOf(actor).Where(f => f.InTheFight).OrderBy(f => CombatGeometry.Distance(actor, f)).ToList();
                var strikeButton = Buttons(root).FirstOrDefault(b => b.text.StartsWith("Strike") && b.enabledSelf);
                var target = foes.FirstOrDefault(f => _combat.DefaultStrike(actor, f) is ICombatAction s && s.WhyNot(encounter, actor, ActionTarget.For(f)) == null);
                if (strikeButton != null && target != null && actor.Creature.Turn.ActionsRemaining > 0)
                {
                    // The chosen action stays picked after it's used (strike again by clicking another foe), and a
                    // second click on its button puts it down; so only click when it isn't already picked.
                    if (_combat.PendingAction == null || !_combat.PendingAction.Id.StartsWith("action.strike"))
                    {
                        Click(strikeButton);
                    }

                    Assert.IsNotNull(_combat.PendingAction, "the Strike button picks the action");
                    StringAssert.StartsWith("action.strike", _combat.PendingAction.Id);
                    if (_combat.TryPerform(_combat.PendingAction, ActionTarget.For(target), out _))
                    {
                        strikes++;
                        continue;
                    }
                }

                var stride = Buttons(root).FirstOrDefault(b => b.text.StartsWith("Stride") && b.enabledSelf);
                if (foes.Count > 0 && stride != null && actor.Creature.Turn.AttacksThisTurn == 0 && actor.Creature.Turn.ActionsRemaining > 0)
                {
                    if (_combat.PendingAction?.Id != "action.stride")
                    {
                        Click(stride);
                    }

                    var path = encounter.Terrain.PathLengthFeet(actor.Position, foes[0].Position);
                    var toward = encounter.Terrain.PointAlongPath(actor.Position, foes[0].Position, Mathf.Min(actor.Creature.Speed, path - 5f));
                    if (path - 5f >= 1f && _combat.PendingAction != null && _combat.TryPerform(_combat.PendingAction, ActionTarget.At(toward), out _))
                    {
                        yield return null;
                        continue;
                    }
                }

                var end = Buttons(root).First(b => b.ClassListContains("combat-end-turn"));
                Click(end);
                yield return null;
            }

            Assert.AreEqual(EncounterState.Victory, _combat.Encounter.State);
            Assert.Greater(strikes, 0);
            Assert.IsTrue(floatsSeen, "damage numbers floated up");
            yield return null;
            yield return null;
            Assert.IsTrue(Visible(root, "combat-banner"), "the Victory banner");
            Assert.Greater(root.Query(className: "combat-log-entry").ToList().Count, 5, "the log lists the fight");
            Assert.Greater(root.Query(className: "combat-log-detail").ToList().Count, 0, "the newest roll's breakdown is open");
            Click(Buttons(root).First(b => b.text == "Continue"));
            yield return null;
            Assert.IsFalse(Visible(root, "combat-banner"));
        }

        [UnityTest]
        public IEnumerator Tooltips_ShowCostAndTraits_AndKeys()
        {
            _combat.Brain = new PassiveBrain();
            _combat.StartCombat("hud test");
            var waited = 0f;
            while (!_combat.IsPlayerTurn && waited < 30f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            yield return null;
            var strike = _hud.View.SlotActions.First(a => a.Id.StartsWith("action.strike"));
            CollectionAssert.Contains(ActionInfo.Traits(Crpg.Unity.Content.ContentSource.Registry, strike), "attack");
            var stride = _hud.View.SlotActions.First(a => a.Id == "action.stride");
            CollectionAssert.AreEqual(new[] { "move" }, ActionInfo.Traits(Crpg.Unity.Content.ContentSource.Registry, stride));
            var first = Buttons(_hud.View.Container).First(b => b.ClassListContains("combat-action"));
            StringAssert.Contains("[1]", first.text, "slot keys show on the buttons");
        }

        /// <summary>QA 0.1.10.1 H-10: hovering a turn-order card threw (it asked for AC as a named statistic), so no tip showed.</summary>
        [UnityTest]
        public IEnumerator TurnOrderTips_BuildForEveryCombatant_WithTheirArmorClass()
        {
            _combat.Brain = new PassiveBrain();
            _combat.StartCombat("hud test");
            yield return null;
            var tileTip = typeof(CombatHudView).GetMethod("TileTip", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(tileTip, "CombatHudView.TileTip");
            foreach (var combatant in _combat.Encounter.OrderForDisplay)
            {
                var tip = (string)tileTip.Invoke(null, new object[] { combatant });
                StringAssert.Contains($"AC {combatant.Creature.ArmorClass().Dc}", tip, combatant.Name);
            }
        }

        private static System.Collections.Generic.IEnumerable<Button> Buttons(VisualElement root) =>
            root.Query<Button>().ToList().Where(b => IsShown(b));

        private static bool Visible(VisualElement root, string className)
        {
            var element = root.Q(className: className);
            return element != null && IsShown(element);
        }

        private static bool IsShown(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
            {
                // An inline display set this frame wins; the resolved style catches up a frame later.
                var hidden = e.style.display.keyword == StyleKeyword.Undefined ? e.style.display.value == DisplayStyle.None : e.resolvedStyle.display == DisplayStyle.None;
                if (hidden)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Clicks a button the way a pointer would (its Clickable's invoke), without a real mouse.</summary>
        private static void Click(Button button)
        {
            Assert.IsTrue(button.enabledInHierarchy, $"{button.text} is enabled");
            var invoke = typeof(Clickable).GetMethod("Invoke", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, new[] { typeof(EventBase) }, null);
            Assert.IsNotNull(invoke, "Clickable.Invoke");
            using (var e = PointerUpEvent.GetPooled())
            {
                invoke.Invoke(button.clickable, new object[] { e });
            }
        }
    }
}
