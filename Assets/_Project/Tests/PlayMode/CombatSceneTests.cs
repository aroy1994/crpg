using System.Collections;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Ai;
using Crpg.Rules.Dice;
using Crpg.Unity.Combat;
using Crpg.Unity.Movement;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>Plays whole fights in the M2 test scene, with the test standing in for the player.</summary>
    public class CombatSceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Movement.unity";

        private CombatController _combat;
        private PartyController _party;

        /// <summary>Every die rolls its highest face: natural 20s and maximum damage.</summary>
        private sealed class LoadedDice : IDiceRoller
        {
            public int Roll(int sides) => sides;
        }

        /// <summary>Enemies that just stand there, so the party is sure to get its turns.</summary>
        private sealed class PassiveBrain : IEnemyBrain
        {
            public AiDecision Decide(Encounter encounter, Combatant self) => AiDecision.EndTurn("passive test enemy");
        }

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
            _combat = Object.FindAnyObjectByType<CombatController>();
            HeroPointQuiet.ForSceneParty();
            _party = Object.FindAnyObjectByType<PartyController>();
            Assert.IsNotNull(_combat, "The scene has a CombatController.");
            _combat.AiStepDelay = 0.02f;
            Time.timeScale = 4f;
        }

        [UnityTearDown]
        public IEnumerator ResetTime()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        [Test]
        public void Scene_HasTheFourBuildsAndFourCutthroats()
        {
            var views = _combat.Views;
            CollectionAssert.AreEquivalent(new[] { "build.hero", "build.wren-ashby", "build.tobs", "build.vance" }, views.Where(v => v.Side == CombatSide.Party).Select(v => v.ContentId));
            Assert.AreEqual(4, views.Count(v => v.Side == CombatSide.Enemies && v.ContentId == "creature.hollow-banner-cutthroat"));
            Assert.AreEqual(21, views.First(v => v.ContentId == "build.hero").Combatant.Creature.MaxHitPoints); // 20 + Toughness
            Assert.IsFalse(_combat.InCombat, "no fight until someone is seen");
            Assert.IsTrue(Crpg.Rules.Conditions.ConditionCatalog.IsLoaded, "conditions (prone, dying...) are loaded from the data at startup");
        }

        [UnityTest]
        public IEnumerator WalkingIntoTheEnemyRoom_StartsCombat()
        {
            _party.OrderMove(new Vector3(-4f, 0f, 7f));
            var start = Time.realtimeSinceStartup;
            while (!_combat.InCombat && Time.realtimeSinceStartup - start < 30f)
            {
                yield return null;
            }

            Assert.IsTrue(_combat.InCombat, "an enemy should spot the party coming through the doorway");
            Assert.IsFalse(_party.enabled, "free movement is off during combat");
            Assert.AreEqual(8, _combat.Encounter.Order.Count);
            Assert.IsFalse(_party.Members.Any(m => m.IsMoving), "everyone stops where they are");
        }

        [UnityTest]
        public IEnumerator Fight_PartyStrikesUntilVictory_ThenFreeMovementReturns()
        {
            _combat.DiceRoller = new LoadedDice();
            _combat.Brain = new PassiveBrain();
            _combat.StartCombat("test fight");
            var strikes = 0;

            yield return PlayUntilOver(() => strikes++, 120f);

            Assert.AreEqual(EncounterState.Victory, _combat.Encounter.State);
            Assert.Greater(strikes, 0, "the party completed at least one Strike");
            Assert.IsTrue(_combat.Encounter.Log.Entries.Any(e => e.Summary.Contains("critical hit")));
            Assert.AreEqual(160, _combat.Encounter.ExperienceAwarded, "four level-1 cutthroats, 40 XP each");
            Assert.IsTrue(_party.enabled, "back to free movement");
        }

        [UnityTest]
        public IEnumerator Fight_WithTheRealAi_Resolves_AndRestartResetsTheScene()
        {
            _combat.DiceRoller = new RandomDiceRoller(20261205);
            var hero = _combat.Views.First(v => v.ContentId == "build.hero");
            var heroStart = hero.transform.position;
            _combat.StartCombat("test fight");

            yield return PlayUntilOver(null, 170f);

            Assert.AreNotEqual(EncounterState.Active, _combat.Encounter.State, "the fight ended in victory or defeat");
            Assert.IsTrue(_combat.Encounter.Log.Entries.Any(e => e.Summary.Contains("Hollow Banner Cutthroat") && e.Summary.Contains("strikes at")), "the enemies attacked");

            _combat.Restart();
            yield return null;

            Assert.IsNull(_combat.Encounter);
            Assert.IsTrue(_party.enabled);
            Assert.Less(Vector3.Distance(hero.transform.position, heroStart), 0.2f);
            Assert.AreEqual(hero.Combatant.Creature.MaxHitPoints, hero.Combatant.Creature.HitPoints);
            // Dormant figures (the cellar rats, M7) stay hidden until a rest wakes them.
            Assert.IsTrue(_combat.Views.Where(v => v.GetComponentInParent<EncounterMarker>()?.Dormant != true).All(v => v.gameObject.activeSelf && v.Combatant.CanFight));
        }

        /// <summary>
        /// Plays the party's turns (Strike an enemy in reach or range, else walk one Stride toward the nearest, else end
        /// the turn) while the controller runs the enemy turns, until the fight ends.
        /// </summary>
        private IEnumerator PlayUntilOver(System.Action onStrike, float timeoutSeconds)
        {
            var start = Time.realtimeSinceStartup;
            while (_combat.InCombat && Time.realtimeSinceStartup - start < timeoutSeconds)
            {
                if (!_combat.IsPlayerTurn)
                {
                    yield return null;
                    continue;
                }

                var actor = _combat.ActiveCombatant;
                var encounter = _combat.Encounter;
                var foes = encounter.FoesOf(actor).Where(f => f.CanFight).OrderBy(f => CombatGeometry.Distance(actor, f)).ToList();
                var strike = foes
                    .Select(f => (foe: f, action: _combat.DefaultStrike(actor, f)))
                    .FirstOrDefault(s => s.action != null && s.action.WhyNot(encounter, actor, ActionTarget.For(s.foe)) == null && s.action.Cost(encounter, actor, ActionTarget.For(s.foe)) <= actor.Creature.Turn.ActionsRemaining);

                if (strike.action != null && actor.Creature.Turn.ActionsRemaining > 0 && _combat.TryPerform(strike.action, ActionTarget.For(strike.foe), out _))
                {
                    onStrike?.Invoke();
                }
                else if (foes.Count > 0 && actor.Creature.Turn.ActionsRemaining > 0 && actor.Creature.Turn.AttacksThisTurn == 0)
                {
                    var path = encounter.Terrain.PathLengthFeet(actor.Position, foes[0].Position);
                    var toward = encounter.Terrain.PointAlongPath(actor.Position, foes[0].Position, Mathf.Min(actor.Creature.Speed, path - 5f));
                    if (path - 5f < 1f || !_combat.TryPerform(CombatActions.Stride, ActionTarget.At(toward), out _))
                    {
                        _combat.EndPlayerTurn();
                    }
                }
                else
                {
                    _combat.EndPlayerTurn();
                }

                yield return null;
            }
        }
    }
}
