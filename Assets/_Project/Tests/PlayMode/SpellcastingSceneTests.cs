using System.Collections;
using System.Linq;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Ai;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Party;
using Crpg.Game.Spells;
using Crpg.Rules.Dice;
using Crpg.Unity.Combat;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crpg.Tests.PlayMode
{
    /// <summary>M4: Vance casts in the test scene (a spell attack and an area save spell), and preparing spells on rest.</summary>
    public class SpellcastingSceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Test_Movement.unity";
        private const string Vance = "build.vance";

        private CombatController _combat;

        private sealed class LoadedDice : IDiceRoller
        {
            public int Roll(int sides) => sides;
        }

        /// <summary>Every d20 rolls 1, so every save fails badly.</summary>
        private sealed class LowDice : IDiceRoller
        {
            public int Roll(int sides) => 1;
        }

        private sealed class PassiveBrain : IEnemyBrain
        {
            public AiDecision Decide(Encounter encounter, Combatant self) => AiDecision.EndTurn("passive test enemy");
        }

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            Crpg.Unity.Session.GameSession.ClearLoot();
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Runs in the editor only.");
            yield break;
#endif
            yield return null;
            _combat = Object.FindAnyObjectByType<CombatController>();
            HeroPointQuiet.ForSceneParty();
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
        public IEnumerator Vance_CastsTelekineticProjectile_AtAnEnemy()
        {
            _combat.Brain = new PassiveBrain();
            _combat.StartCombat("spell test");
            _combat.Encounter.Roller = new LoadedDice();

            Combatant target = null;
            CastSpellAction cast = null;
            yield return VanceInRange(30f, (foe, vance) =>
            {
                target = foe;
                cast = CastSpellAction.For(vance).First(a => a.Spell.Id == "spell.telekinetic-projectile");
            });

            Assert.IsNotNull(cast, "Vance got within 30 feet of an enemy.");
            var before = target.Creature.HitPoints;
            Assert.IsTrue(_combat.TryPerform(cast, ActionTarget.For(target), out var whyNot), whyNot);
            Assert.Less(target.Creature.HitPoints, before, "A natural 20 hits.");
            Assert.IsTrue(_combat.Encounter.Log.Entries.Any(e => e.Summary.Contains("Telekinetic Projectile")));
        }

        [UnityTest]
        public IEnumerator Vance_CastsBreatheFire_AndTheEnemyRollsAReflexSave()
        {
            _combat.Brain = new PassiveBrain();
            _combat.StartCombat("spell test");

            Combatant target = null;
            CastSpellAction cast = null;
            yield return VanceInRange(14f, (foe, vance) =>
            {
                target = foe;
                cast = CastSpellAction.For(vance).First(a => a.Spell.Id == "spell.breathe-fire" && a.Option.Usable);
            });

            Assert.IsNotNull(cast, "Vance got within the cone's 15 feet of an enemy.");
            _combat.Encounter.Roller = new LowDice();
            var before = target.Creature.HitPoints;
            var log = _combat.Encounter.Log.Entries.Count;
            Assert.IsTrue(_combat.TryPerform(cast, ActionTarget.At(target.Position), out var whyNot), whyNot);
            Assert.Less(target.Creature.HitPoints, before);
            var entries = _combat.Encounter.Log.Entries.Skip(log).ToList();
            Assert.IsTrue(entries.Any(e => e.Details.Any(d => d.Contains("Reflex")) || e.Summary.Contains("Reflex")), "The save shows in the log.");
            var vanceCaster = _combat.ActiveCombatant.Caster;
            Assert.IsFalse(vanceCaster.Prepared.Slots.First(s => s.SpellId == "spell.breathe-fire").IsReady, "The slot is spent.");
        }

        [UnityTest]
        public IEnumerator PreparingSpells_AfterCasting_WaitsForTheNextRest()
        {
            yield return null;
            var screens = Object.FindAnyObjectByType<Crpg.UI.Party.PartyScreens>();
            var party = screens.Party;
            var vance = party.Members.First(m => m.Build.Id == Vance);
            var caster = vance.Spells;

            caster.Spend(caster.CastOptions().First(o => o.Kind == SpellSourceKind.PreparedSlot && o.Usable));
            screens.Select(party.Members.ToList().IndexOf(vance));
            screens.OpenPrepareSpells(vance);
            Assert.IsNotNull(screens.PrepareSpells, "The Prepare Spells screen opened.");
            var draft = screens.PrepareSpells.Draft;
            var slot = draft.Slots.FindIndex(id => id != null);
            draft.Slots[slot] = "spell.grease";
            screens.PrepareSpells.Confirm();
            yield return null;

            Assert.AreNotEqual("spell.grease", caster.Prepared.Slots[slot].SpellId, "Something was cast, so today's spells stay.");
            Assert.AreEqual("spell.grease", vance.Spells.NextPreparation.Slots[slot]);

            party.Clock.LastRestStarted = null;
            PartyCare.Rest(party);
            Assert.AreEqual("spell.grease", vance.Spells.Prepared.Slots[slot].SpellId);
            Assert.IsTrue(vance.Spells.Prepared.Slots.All(s => s.SpellId == null || s.IsReady), "Resting refreshes every slot.");
        }

        /// <summary>
        /// Ends everyone else's turns; on Vance's turns, walks him toward the nearest enemy until one is within the
        /// distance, then hands both to <paramref name="ready"/> with actions left to cast.
        /// </summary>
        private IEnumerator VanceInRange(float feet, System.Action<Combatant, Combatant> ready)
        {
            var start = Time.realtimeSinceStartup;
            while (_combat.InCombat && Time.realtimeSinceStartup - start < 60f)
            {
                if (!_combat.IsPlayerTurn)
                {
                    yield return null;
                    continue;
                }

                var actor = _combat.ActiveCombatant;
                if (_combat.ViewOf(actor)?.ContentId != Vance)
                {
                    _combat.EndPlayerTurn();
                    yield return null;
                    continue;
                }

                var encounter = _combat.Encounter;
                var foe = encounter.FoesOf(actor).Where(f => f.InTheFight).OrderBy(f => CombatGeometry.Distance(actor, f)).First();
                if (CombatGeometry.Distance(actor, foe) <= feet && actor.Creature.Turn.ActionsRemaining >= 2)
                {
                    ready(foe, actor);
                    yield break;
                }

                if (actor.Creature.Turn.ActionsRemaining < 3)
                {
                    _combat.EndPlayerTurn();
                    yield return null;
                    continue;
                }

                var path = encounter.Terrain.PathLengthFeet(actor.Position, foe.Position);
                var toward = encounter.Terrain.PointAlongPath(actor.Position, foe.Position, Mathf.Min(actor.Creature.Speed, path - (feet - 4f)));
                if (!_combat.TryPerform(CombatActions.Stride, ActionTarget.At(toward), out _))
                {
                    _combat.EndPlayerTurn();
                }

                var wait = Time.realtimeSinceStartup;
                while (_combat.IsBusy && Time.realtimeSinceStartup - wait < 10f)
                {
                    yield return null;
                }

                yield return null;
            }
        }
    }
}
