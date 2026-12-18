using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Combat;
using Crpg.Game.Combat.Actions;
using Crpg.Game.Combat.Ai;
using Crpg.Game.Combat.Spells;
using Crpg.Game.Movement;
using Crpg.Rules.Dice;
using Crpg.Rules.Statistics;
using Crpg.Tests.EditMode.Data;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// HH-3 to HH-5 "done when": a level-1 character of each new class finishes a scripted fight using its own class
    /// actions, and its level-1 and level-20 sheets build. Classes are listed as they're added.
    /// </summary>
    public class NewClassTests
    {
        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        public static readonly string[] Classes = { "class.bard", "class.druid", "class.ranger", "class.witch", "class.alchemist", "class.barbarian", "class.champion", "class.investigator", "class.monk", "class.oracle", "class.swashbuckler",
            "class.kineticist", "class.animist", "class.exemplar", "class.guardian", "class.thaumaturge", "class.commander", "class.magus", "class.psychic", "class.inventor" };

        /// <summary>Classes whose level-1 move needs an ally (the commander's tactics): alone they only have to win.</summary>
        private static readonly string[] NeedAllies = { "class.commander" };

        private static readonly string[] NinthRankCasters = { "class.magus", "class.animist" };

        private static BuildData Kit(string classId)
        {
            var cls = Registry.Get<ClassData>(classId);
            Assert.IsNotNull(cls.StartingKit, classId + " has a starting kit");
            return Registry.Get<BuildData>(cls.StartingKit).Clone();
        }

        [TestCaseSource(nameof(Classes))]
        public void Level1And20Sheets_Build(string classId)
        {
            var cls = Registry.Get<ClassData>(classId);
            foreach (var level in new[] { 1, 20 })
            {
                var build = Kit(classId);
                build.Level = level;
                var built = CharacterFactory.Create(build, Registry);
                var character = built.Character;
                var con = character.Attributes[CoreAttribute.Constitution];
                var ancestryHp = Registry.Get<AncestryData>(build.AncestryId).HitPoints;
                var heritageHp = build.HeritageId != null && Registry.TryGet<HeritageData>(build.HeritageId, out var h) ? h.HitPoints : null;
                Assert.AreEqual((heritageHp ?? ancestryHp) + ((cls.HitPoints + con) * level), character.MaxHitPoints, $"{classId} HP at {level}");
                Assert.AreEqual(level, character.Level);
                var granted = cls.Levels.Where(l => l.Level <= level).SelectMany(l => l.Features).ToList();
                CollectionAssert.IsSubsetOf(granted, character.Features.ToList(), $"{classId} features at {level}");
                if (cls.Spellcasting != null)
                {
                    var caster = new Crpg.Game.Spells.Spellcaster(built, Registry);
                    Assert.IsTrue(caster.IsCaster, classId);
                    // The magus stops at 9th rank; the animist's 10th-rank slot (Supreme Incarnation) is an apparition slot, not built yet.
                    var top = NinthRankCasters.Contains(classId) ? 9 : 10;
                    Assert.AreEqual(level >= 19 ? top : (level + 1) / 2, caster.HighestRank, $"{classId} highest rank at {level}");
                }
            }
        }

        [TestCaseSource(nameof(Classes))]
        public void TheStartingKit_PassesCharacterCreation(string classId)
        {
            Assert.IsTrue(GameRelease.IsSelectable(Registry.Get<ClassData>(classId).PlayerSelectableFrom), classId + " can be picked");
            var draft = CharacterDraft.FromBuild(Kit(classId), Registry);
            var problems = new List<string>();
            foreach (CreationStep step in System.Enum.GetValues(typeof(CreationStep)))
            {
                problems.AddRange(draft.Problems(step).Select(p => step + ": " + p));
            }

            CollectionAssert.IsEmpty(problems, classId);
        }

        [TestCaseSource(nameof(Classes))]
        public void ALevel1Hero_FinishesAScriptedFight(string classId)
        {
            // Dice decide single fights (one hero alone against a level -1 giant rat can lose to a critical hit), so the hero fights five and must win at least one.
            var wins = 0;
            var used = new List<string>();
            var lastLog = "";
            for (var seed = 1; seed <= 5; seed++)
            {
                var (ended, won, log) = Fight(classId, seed, used);
                Assert.IsTrue(ended, $"{classId}: fight {seed} ends");
                wins += won ? 1 : 0;
                lastLog = won ? lastLog : log;
            }

            Assert.GreaterOrEqual(wins, 1, $"{classId} wins a fight. Last lost: {lastLog}");
            if (!NeedAllies.Contains(classId))
            {
                CollectionAssert.IsNotEmpty(used, $"{classId} used a class action. {Diagnose(classId)}");
            }
        }

        private static (bool Ended, bool Won, string Log) Fight(string classId, int seed, List<string> used) =>
            FightRat(Kit(classId), Registry.Get<CreatureData>("creature.giant-rat"), classId.GetHashCode() + seed, used);

        /// <summary>A level-1 hero from the build alone against the rat, played as a player would (PT-1 uses it too).</summary>
        internal static (bool Ended, bool Won, string Log) FightRat(BuildData build, CreatureData ratData, int seed, List<string> used)
        {
            build.Level = 1;
            var hero = CombatantFactory.FromBuild(CharacterFactory.Create(build, Registry), Registry, 0);
            hero.Position = new GroundPoint(0, 0);
            PrepareLikeAPlayer(hero);
            var rat = CombatantFactory.FromCreature(ratData, "creature.giant-rat#1", 1, CombatSide.Enemies, Registry);
            rat.Position = new GroundPoint(0, 15);
            var encounter = new Encounter(new List<Combatant> { hero, rat }, new FakeTerrain(), new RandomDiceRoller(seed));
            encounter.Registry = Registry;
            AnimalCompanions.JoinAll(encounter);
            encounter.Start("class test");
            var brain = new SimpleEnemyBrain();
            for (var turn = 0; turn < 40 && encounter.IsActive; turn++)
            {
                var active = encounter.Active;
                if (active == hero)
                {
                    // The class's own move first: Hunt Prey, Command an Animal, or a focus spell or cantrip of its own.
                    for (var tries = 0; tries < 3 && encounter.IsActive && encounter.Active == hero; tries++)
                    {
                        var own = OwnMove(encounter, hero, rat);
                        if (own == null || encounter.Perform(own.Value.Action, own.Value.Target, out _) == null)
                        {
                            break;
                        }

                        used.Add(own.Value.Action.Name);
                    }

                    // Then attack cantrips, as a caster's player would, before the AI's Strikes.
                    for (var cast = Cantrip(encounter, hero, rat); cast != null && encounter.IsActive; cast = Cantrip(encounter, hero, rat))
                    {
                        if (encounter.Perform(cast, ActionTarget.For(rat), out _) == null)
                        {
                            break;
                        }
                    }
                }

                for (var step = 0; step < 6 && encounter.IsActive && encounter.Active == active; step++)
                {
                    var decision = brain.Decide(encounter, active);
                    if (decision.EndsTurn || encounter.Perform(decision.Action, decision.Target, out _) == null)
                    {
                        break;
                    }
                }

                if (encounter.IsActive && encounter.Active == active)
                {
                    encounter.EndTurn();
                }
            }

            var log = string.Join(" | ", encounter.Log.Entries.Skip(System.Math.Max(0, encounter.Log.Entries.Count - 14)).Select(e => e.Summary));
            return (!encounter.IsActive, encounter.State == EncounterState.Victory, log);
        }

        private static CastSpellAction Cantrip(Encounter encounter, Combatant hero, Combatant foe)
        {
            if (foe.IsRemoved || encounter.Active != hero)
            {
                return null;
            }

            return CastSpellAction.For(hero)
                .Where(c => c.Spell.IsCantrip && c.TargetKind == ActionTargetKind.Enemy && (c.Spell.Effect?.Damage.Count ?? 0) > 0)
                .FirstOrDefault(c => c.WhyNot(encounter, hero, ActionTarget.For(foe)) == null && c.Cost(encounter, hero, ActionTarget.For(foe)) <= hero.Creature.Turn.ActionsRemaining);
        }

        /// <summary>A prepared caster picks its spells at rest; this picks damaging ones first, as a player would for a fight.</summary>
        private static void PrepareLikeAPlayer(Combatant hero)
        {
            var caster = hero.Caster;
            if (caster == null || !caster.IsPrepared)
            {
                return;
            }

            var prep = new Crpg.Game.Spells.SpellPreparation();
            for (var i = 0; i < caster.PreparedCantrips.Count; i++)
            {
                prep.Cantrips.Add(caster.OfferedCantrips(i).Where(s => !prep.Cantrips.Contains(s.Id)).OrderByDescending(s => s.Effect?.Damage.Count ?? 0).Select(s => s.Id).FirstOrDefault());
            }

            foreach (var slot in caster.Prepared.Slots)
            {
                prep.Slots.Add(caster.OfferedFor(slot).OrderByDescending(s => s.Effect?.Damage.Count ?? 0).Select(s => s.Id).FirstOrDefault());
            }

            caster.PrepareDaily(prep);
        }

        private static string Diagnose(string classId)
        {
            var build = Kit(classId);
            build.Level = 1;
            var hero = CombatantFactory.FromBuild(CharacterFactory.Create(build, Registry), Registry, 0);
            var rat = CombatantFactory.FromCreature(Registry.Get<CreatureData>("creature.giant-rat"), "creature.giant-rat#1", 1, CombatSide.Enemies, Registry);
            rat.Position = new GroundPoint(0, 5);
            var encounter = new Encounter(new List<Combatant> { hero, rat }, new FakeTerrain(), new RandomDiceRoller(1));
            encounter.Registry = Registry;
            encounter.Start("diagnose");
            return "Caster: " + (hero.Caster != null) + "; " + string.Join("; ", CastSpellAction.For(hero).Select(c => c.Name + ":" + c.TargetKind + ":" + (c.WhyNot(encounter, hero, ActionTarget.For(c.TargetKind == ActionTargetKind.Enemy ? rat : hero)) ?? "ok")))
                + "; actions: " + string.Join(", ", CombatActions.For(hero).Select(a => a.Name));
        }

        /// <summary>The class's own moves (and, for a swashbuckler without panache, the bravado that earns it).</summary>
        private static bool IsClassMove(Combatant hero, ICombatAction action)
        {
            return action is RangerHuntPreyAction || action is CommandCompanionAction || action is FlurryOfBlowsAction || action is ConfidentFinisherAction
                || action is DeviseAStratagemAction || action is VialBombAction || action is FeatDataStateAction
                || action is ChannelElementsAction || action is ElementalBlastAction || action is ExploitVulnerabilityAction || action is TauntAction
                || action is ShiftImmanenceAction || action is OverdriveAction
                || (action is DemoralizeAction && hero.Features.Contains(ClassMoves.Panache) && !hero.Panache);
        }

        private static int Priority(ICombatAction action)
        {
            return action is FeatDataStateAction || action is DeviseAStratagemAction || action is RangerHuntPreyAction || action is ChannelElementsAction
                || action is ExploitVulnerabilityAction || action is ShiftImmanenceAction || action is OverdriveAction || action is TauntAction ? 0
                : action is ElementalBlastAction ? 2
                : action is DemoralizeAction ? 1
                : action is ConfidentFinisherAction || action is FlurryOfBlowsAction ? 2 : 3;
        }

        private static (ICombatAction Action, ActionTarget Target)? OwnMove(Encounter encounter, Combatant hero, Combatant foe)
        {
            if (foe.IsRemoved)
            {
                return null;
            }

            var candidates = new List<(ICombatAction, ActionTarget)>();
            foreach (var action in CombatActions.For(hero).Where(a => IsClassMove(hero, a)).OrderBy(Priority))
            {
                candidates.Add((action, action.TargetKind == ActionTargetKind.Enemy ? ActionTarget.For(foe) : ActionTarget.None));
            }

            // A psychic's psi cantrips are its own (HH-5).
            foreach (var cast in CastSpellAction.For(hero).Where(c => c.Spell.IsFocus || (c.Spell.IsCantrip && hero.Features.Contains("feature.psychic.psi-cantrips-and-amps") && c.Spell.Traits.Contains("trait.psychic"))))
            {
                var target = cast.TargetKind == ActionTargetKind.Enemy || cast.TargetKind == ActionTargetKind.Ground ? ActionTarget.For(foe)
                    : cast.TargetKind == ActionTargetKind.Ally ? ActionTarget.For(hero) : ActionTarget.None;
                candidates.Add((cast, target));
            }

            foreach (var (action, target) in candidates)
            {
                if (action.WhyNot(encounter, hero, target) == null && action.Cost(encounter, hero, target) <= hero.Creature.Turn.ActionsRemaining)
                {
                    return (action, target);
                }
            }

            return null;
        }
    }
}
