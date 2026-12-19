using System;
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
using Crpg.Rules.Encounters;
using Crpg.Rules.Statistics;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Game
{
    /// <summary>
    /// QA for 0.1.10: a short real fight for every pickable class and every pickable ancestry, each hero made with
    /// random choices through <see cref="CharacterDraft"/> (as the creation screen would), then put against a weak
    /// tunnel rat with the enemy brain playing both sides. Catches heroes the combat engine can't run (an exception,
    /// no way to attack, hit points out of range) rather than balance; one run lists every broken hero.
    /// </summary>
    public class EveryHeroFightsTests
    {
        /// <summary>Fixed so a failure can be repeated; set CRPG_FIGHT_SEED to try other random heroes.</summary>
        private const int DefaultSeed = 20261218;

        private const string SeedVariable = "CRPG_FIGHT_SEED";

        private const string RatId = "creature.giant-rat";

        private const int MaxRounds = 10;

        /// <summary>Tries at a full set of feats that passes creation (random picks can block each other's prerequisites).</summary>
        private const int FeatTries = 25;

        private static ContentRegistry Registry => TestContent.Loaded.Registry;

        private static readonly CoreAttribute[] AllAttributes = (CoreAttribute[])Enum.GetValues(typeof(CoreAttribute));

        [Test]
        public void EveryPickableClassAndAncestry_FightsAShortFight()
        {
            var baseSeed = int.TryParse(Environment.GetEnvironmentVariable(SeedVariable), out var fromEnvironment) ? fromEnvironment : DefaultSeed;
            var probe = new CharacterDraft(Registry);
            var classes = probe.ClassOptions.Select(c => c.Id).ToList();
            var ancestries = Shuffled(probe.AncestryOptions.Select(a => a.Id), new Random(baseSeed));
            Assert.IsNotEmpty(classes, "pickable classes");
            Assert.IsNotEmpty(ancestries, "pickable ancestries");

            // Class i with ancestry i (wrapping the shorter list), so every class and every ancestry fights at least once.
            var failures = new List<string>();
            var heroes = Math.Max(classes.Count, ancestries.Count);
            for (var i = 0; i < heroes; i++)
            {
                RunHero(classes[i % classes.Count], ancestries[i % ancestries.Count], baseSeed + i, failures);
            }

            CollectionAssert.IsEmpty(failures, $"{failures.Count} problem(s) in {heroes} heroes (base seed {baseSeed}):\n" + string.Join("\n", failures));
        }

        // ---------- H-9: the tutorial fight's toll on a lone Cleric ----------

        private const string ClericId = "class.cleric";

        private static readonly string[] TutorialRats = { "encounter.opening-rat", "encounter.opening-rat-tunnel" };

        /// <summary>
        /// H-9 (owner): the first fight stays winnable but isn't a slog. The weak tunnel rat by the rubble no longer
        /// Takes Cover (its encounter's data), and a lone level-1 Cleric, made at random as creation would, ends the
        /// fight above about half its hit points on average over many seeds. With Take Cover allowed (the 0.1.10 rat)
        /// the toll is measured too, for the record.
        /// </summary>
        [Test]
        public void ALoneLevel1Cleric_EndsTheTutorialRatFight_AboveHalfItsHitPoints_OnAverage()
        {
            foreach (var id in TutorialRats)
            {
                Assert.IsFalse(Registry.Get<EncounterData>(id).TakesCover, id + " doesn't Take Cover");
            }

            const int Fights = 200;
            Console.WriteLine($"Lone level-1 Cleric vs the weak tunnel rat by rubble, {Fights} random Clerics each:");
            foreach (var (rats, cantrips) in new[] { (1, true), (1, false), (2, false) })
            {
                var asWritten = TutorialToll(Fights, false, rats, cantrips);
                var withCover = TutorialToll(Fights, true, rats, cantrips);
                var how = $"{(rats == 1 ? "one rat" : "both rats in a row, no rest")}, {(cantrips ? "attack cantrip first" : "Strikes only")}";
                Console.WriteLine($"  {how}: no Take Cover (now) {asWritten}; with Take Cover (0.1.10) {withCover}");
                if (rats == 1)
                {
                    Assert.GreaterOrEqual(asWritten.Wins, Fights * 0.9, $"{how}: nearly always won: {asWritten}");
                    Assert.GreaterOrEqual(asWritten.AverageHp, 0.5, $"{how}: ends above about half HP on average: {asWritten}");
                }
            }
        }

        /// <summary>The average hit points (as a fraction) a random lone Cleric ends one tutorial rat fight with, and its wins.</summary>
        private static TollResult TutorialToll(int fights, bool takesCover, int rats, bool cantrips)
        {
            var ancestries = new CharacterDraft(Registry).AncestryOptions.Select(a => a.Id).ToList();
            var total = 0.0;
            var wins = 0;
            var rounds = 0;
            var covers = 0;
            var counted = 0;
            for (var i = 0; i < fights; i++)
            {
                var seed = DefaultSeed + i;
                var draft = RandomHero(ClericId, ancestries[i % ancestries.Count], new Random(seed));
                var hero = CombatantFactory.FromBuild(CharacterFactory.Create(draft.ToBuild("build.player"), Registry), Registry, 0);
                hero.Position = new GroundPoint(0, 0);
                PrepareLikeAPlayer(hero);
                var won = true;
                var fraction = 0.0;
                for (var rat = 0; rat < rats && won; rat++)
                {
                    hero.Position = new GroundPoint(0, 0);
                    var fought = RatFight(hero, seed + (rat * 7919), takesCover, cantrips);
                    won = fought.Won;
                    fraction = fought.Fraction;
                    rounds += fought.Rounds;
                    covers += fought.Covers;
                }

                total += won ? fraction : 0.0;
                wins += won ? 1 : 0;
                counted++;
            }

            return new TollResult(total / counted, wins, (double)rounds / counted, covers);
        }

        private readonly struct TollResult
        {
            public TollResult(double averageHp, int wins, double averageRounds, int covers)
            {
                Covers = covers;
                AverageHp = averageHp;
                Wins = wins;
                AverageRounds = averageRounds;
            }

            public double AverageHp { get; }

            public int Wins { get; }

            public double AverageRounds { get; }

            /// <summary>How often the rat took cover, all fights together.</summary>
            public int Covers { get; }

            public override string ToString() => $"average HP left {AverageHp:P0}, won {Wins}, average {AverageRounds:0.0} rounds, the rat took cover {Covers} times";
        }

        /// <summary>
        /// The hero against one weak rat 5 feet away with rubble beside it (a cover feature, as in the tunnel), the brain
        /// playing both sides as in <see cref="Fight"/>. Returns the win, the hero's HP fraction at the end, and rounds.
        /// </summary>
        private static (bool Won, double Fraction, int Rounds, int Covers) RatFight(Combatant hero, int seed, bool takesCover, bool cantrips)
        {
            var ratData = CreatureAdjuster.Adjusted(Registry.Get<CreatureData>(RatId), Adjustment.Weak);
            var rat = CombatantFactory.FromCreature(ratData, RatId + "#1", 1, CombatSide.Enemies, Registry);
            rat.Position = new GroundPoint(0, 5);
            rat.TakesCover = takesCover;
            var terrain = new FakeTerrain();
            terrain.CoverFeatures.Add(new GroundPoint(3, 7));
            var encounter = new Encounter(new List<Combatant> { hero, rat }, terrain, new RandomDiceRoller(seed));
            encounter.Registry = Registry;
            encounter.Start("tutorial rat");
            var brain = new SimpleEnemyBrain();
            for (var turn = 0; turn < 100 && encounter.IsActive && encounter.Round <= MaxRounds; turn++)
            {
                var active = encounter.Active;
                if (active == hero && cantrips)
                {
                    for (var cast = Cantrip(encounter, hero, rat); cast != null; cast = Cantrip(encounter, hero, rat))
                    {
                        if (encounter.Perform(cast, ActionTarget.For(rat), out _) == null)
                        {
                            break;
                        }
                    }
                }

                for (var step = 0; step < 8 && encounter.IsActive && encounter.Active == active; step++)
                {
                    var decision = brain.Decide(encounter, active);
                    if (decision.EndsTurn || (active == hero && !cantrips && decision.Action is CastSpellAction)
                        || encounter.Perform(decision.Action, decision.Target, out _) == null)
                    {
                        break;
                    }
                }

                if (encounter.IsActive && encounter.Active == active)
                {
                    encounter.EndTurn();
                }
            }

            var creature = hero.Creature;
            var covers = encounter.Log.Entries.Count(e => e.Summary.EndsWith(" takes cover."));
            return (encounter.State == EncounterState.Victory, (double)Math.Max(0, creature.HitPoints) / creature.MaxHitPoints, encounter.Round, covers);
        }

        // ---------- one hero ----------

        private static void RunHero(string classId, string ancestryId, int seed, List<string> failures)
        {
            var label = $"seed {seed}: {classId} / {ancestryId}";
            CharacterDraft draft;
            try
            {
                draft = RandomHero(classId, ancestryId, new Random(seed));
                label = $"seed {seed}: {classId} / {ancestryId} / {draft.HeritageId} / {draft.BackgroundId}"
                    + (draft.Subclasses.Values.Any(v => v != null) ? $" [{string.Join(", ", draft.Subclasses.Values.Where(v => v != null))}]" : string.Empty);
            }
            catch (Exception e)
            {
                failures.Add($"{label}: making the random hero threw {Describe(e)}");
                return;
            }

            foreach (var problem in draft.Problems(CreationStep.Review))
            {
                failures.Add($"{label}: creation problem: {problem}");
            }

            Combatant hero;
            try
            {
                var built = CharacterFactory.Create(draft.ToBuild("build.player"), Registry);
                hero = CombatantFactory.FromBuild(built, Registry, 0);
                hero.Position = new GroundPoint(0, 0);
                PrepareLikeAPlayer(hero);
            }
            catch (Exception e)
            {
                failures.Add($"{label}: building the hero threw {Describe(e)}");
                return;
            }

            try
            {
                Fight(hero, seed, label, failures);
            }
            catch (Exception e)
            {
                failures.Add($"{label}: the fight threw {Describe(e)}");
            }
        }

        /// <summary>The hero against one weak tunnel rat, 5 feet away, for up to <see cref="MaxRounds"/> rounds.</summary>
        private static void Fight(Combatant hero, int seed, string label, List<string> failures)
        {
            var ratData = CreatureAdjuster.Adjusted(Registry.Get<CreatureData>(RatId), Adjustment.Weak);
            var rat = CombatantFactory.FromCreature(ratData, RatId + "#1", 1, CombatSide.Enemies, Registry);
            rat.Position = new GroundPoint(0, 5);
            var encounter = new Encounter(new List<Combatant> { hero, rat }, new FakeTerrain(), new RandomDiceRoller(seed));
            encounter.Registry = Registry;
            AnimalCompanions.JoinAll(encounter); // an animal order's or a ranger's companion fights too
            encounter.Start("every hero fights");
            if (!CombatActions.StrikesFor(hero).Any() && !AttackCantrips(hero).Any())
            {
                failures.Add($"{label}: has no Strike and no attack cantrip at all. Weapons: {string.Join(", ", hero.Weapons.Select(w => w.Id))}");
            }

            var brain = new SimpleEnemyBrain();
            var checkedOffence = false;
            for (var turn = 0; turn < 100 && encounter.IsActive && encounter.Round <= MaxRounds; turn++)
            {
                var active = encounter.Active;
                if (active == hero && !checkedOffence)
                {
                    checkedOffence = true;
                    var why = WhyNoOffence(encounter, hero, rat);
                    if (why != null)
                    {
                        failures.Add($"{label}: no usable Strike or attack cantrip on its first turn. {why}");
                    }
                }

                // A caster's player opens with an attack cantrip; the brain then plays the rest of the turn.
                if (active == hero)
                {
                    for (var cast = Cantrip(encounter, hero, rat); cast != null; cast = Cantrip(encounter, hero, rat))
                    {
                        if (encounter.Perform(cast, ActionTarget.For(rat), out _) == null || !HitPointsInRange(encounter, label, failures))
                        {
                            break;
                        }
                    }
                }

                for (var step = 0; step < 8 && encounter.IsActive && encounter.Active == active; step++)
                {
                    var decision = brain.Decide(encounter, active);
                    if (decision.EndsTurn || encounter.Perform(decision.Action, decision.Target, out _) == null)
                    {
                        break;
                    }

                    if (!HitPointsInRange(encounter, label, failures))
                    {
                        return;
                    }
                }

                if (encounter.IsActive && encounter.Active == active)
                {
                    encounter.EndTurn();
                }
            }

            HitPointsInRange(encounter, label, failures);

            // A companion can win before the hero's first turn; then the fight is fine, but the hero still needs an attack.
            if (!checkedOffence && encounter.IsActive && !hero.IsRemoved && !hero.IsDying)
            {
                failures.Add($"{label}: never got a turn in {encounter.Round} round(s)");
            }

            var ended = !encounter.IsActive;

            // Q-8: the rat is out only at 0 HP or fled (asleep or stunned it is still in the fight); the party is out
            // once nobody in it can act.
            var oneSideDown = !rat.InTheFight || encounter.Party.All(c => !c.CanFight);
            if (ended && encounter.State == EncounterState.Victory && rat.InTheFight)
            {
                failures.Add($"{label}: the fight was won with the rat still in it ({rat.Creature.HitPoints} HP)");
            }

            if (!ended && oneSideDown)
            {
                failures.Add($"{label}: one side is down but the fight didn't end (round {encounter.Round})");
            }
        }

        private static bool HitPointsInRange(Encounter encounter, string label, List<string> failures)
        {
            foreach (var combatant in encounter.Combatants)
            {
                var creature = combatant.Creature;
                if (creature.MaxHitPoints <= 0 || creature.HitPoints < 0 || creature.HitPoints > creature.MaxHitPoints)
                {
                    failures.Add($"{label}: {combatant.Id} has {creature.HitPoints}/{creature.MaxHitPoints} HP (round {encounter.Round})");
                    return false;
                }
            }

            return true;
        }

        /// <summary>Null when the hero has a Strike or attack cantrip it could use on the adjacent rat; otherwise what it has.</summary>
        private static string WhyNoOffence(Encounter encounter, Combatant hero, Combatant rat)
        {
            var target = ActionTarget.For(rat);
            var strikes = CombatActions.For(hero).OfType<StrikeAction>().Concat(CombatActions.StrikesFor(hero)).ToList();
            var cantrips = AttackCantrips(hero).ToList();
            if (strikes.Any(s => s.WhyNot(encounter, hero, target) == null) || cantrips.Any(c => c.WhyNot(encounter, hero, target) == null))
            {
                return null;
            }

            return $"Strikes: {string.Join("; ", strikes.Select(s => s.Name + ": " + s.WhyNot(encounter, hero, target)))}. "
                + $"Attack cantrips: {string.Join("; ", cantrips.Select(c => c.Name + ": " + c.WhyNot(encounter, hero, target)))}. "
                + $"Weapons: {string.Join(", ", hero.Weapons.Select(w => w.Id))}. Actions: {string.Join(", ", CombatActions.For(hero).Select(a => a.Name))}";
        }

        private static CastSpellAction Cantrip(Encounter encounter, Combatant hero, Combatant foe)
        {
            if (!encounter.IsActive || foe.IsRemoved || encounter.Active != hero)
            {
                return null;
            }

            return AttackCantrips(hero).FirstOrDefault(c => c.WhyNot(encounter, hero, ActionTarget.For(foe)) == null && c.Cost(encounter, hero, ActionTarget.For(foe)) <= hero.Creature.Turn.ActionsRemaining);
        }

        /// <summary>Cantrips that target a foe and deal damage (an attack cantrip as a player would use one).</summary>
        private static IEnumerable<CastSpellAction> AttackCantrips(Combatant hero) =>
            CastSpellAction.For(hero).Where(c => c.Spell.IsCantrip && c.TargetKind == ActionTargetKind.Enemy && (c.Spell.Effect?.Damage.Count ?? 0) > 0);

        /// <summary>A prepared caster picks its spells at rest; this fills every slot at random from what's offered.</summary>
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
                // Damaging cantrips first, so a prepared caster has its attack cantrip as a player would.
                prep.Cantrips.Add(caster.OfferedCantrips(i).Where(s => !prep.Cantrips.Contains(s.Id)).OrderByDescending(s => s.Effect?.Damage.Count ?? 0).Select(s => s.Id).FirstOrDefault());
            }

            foreach (var slot in caster.Prepared.Slots)
            {
                prep.Slots.Add(caster.OfferedFor(slot).OrderByDescending(s => s.Effect?.Damage.Count ?? 0).Select(s => s.Id).FirstOrDefault());
            }

            caster.PrepareDaily(prep);
        }

        // ---------- the random hero ----------

        /// <summary>A finished level-1 draft of the class and ancestry with every other choice made at random.</summary>
        private static CharacterDraft RandomHero(string classId, string ancestryId, Random rng)
        {
            var draft = new CharacterDraft(Registry);

            // Ancestry and heritage (versatile heritages included).
            draft.SetAncestry(ancestryId);
            draft.HeritageId = Pick(draft.HeritageOptions, rng).Id;
            if (draft.Heritage.TrainsChosenSkill)
            {
                draft.HeritageSkill = Pick(StandardStatistics.Skills.Select(s => s.Id), rng);
            }

            // Background.
            draft.SetBackground(Pick(draft.BackgroundOptions, rng).Id);
            if (draft.Background.TrainedOneOf.Count > 0)
            {
                draft.BackgroundOneOfSkill = Pick(draft.Background.TrainedOneOf, rng);
            }

            // Class and its level-1 choices. A few passes, as some options only show once another choice is made.
            draft.SetClass(classId);
            for (var pass = 0; pass < 3; pass++)
            {
                foreach (var choice in draft.SubclassChoices.ToList())
                {
                    if (draft.Subclasses.TryGetValue(choice.Key, out var made) && made != null)
                    {
                        continue;
                    }

                    var options = draft.SubclassOptions(choice.Key).ToList();
                    if (options.Count > 0)
                    {
                        draft.SetSubclass(choice.Key, Pick(options, rng).Id);
                    }
                }
            }

            if (draft.VariantSubclass != null)
            {
                draft.SubclassVariant = Pick(draft.VariantOptions, rng).Name;
            }

            if (draft.IsCleric)
            {
                draft.SaintId = Pick(draft.SaintOptions, rng).Id;
            }

            if (draft.Class.SkillTraining.TrainedOneOf.Count > 0)
            {
                draft.ClassOneOfSkill = Pick(draft.Class.SkillTraining.TrainedOneOf, rng);
            }

            foreach (var subclass in draft.SubclassOneOfChoices.ToList())
            {
                draft.SubclassOneOfSkills[subclass.Id] = Pick(subclass.TrainedOneOf, rng);
            }

            // Attribute boosts: each set to different attributes, so none can pass +4 at level 1.
            draft.AncestryTwoFree = rng.Next(4) == 0;
            draft.AncestryFreeBoosts.Clear();
            draft.AncestryFreeBoosts.AddRange(Shuffled(AllAttributes.Except(draft.AncestryFixedBoosts), rng).Take(draft.AncestryFreeBoostCount));
            draft.BackgroundBoost = Pick(draft.Background.AttributeBoostOptions, rng);
            draft.BackgroundFreeBoost = draft.Background.FreeAttributeBoost ? Pick(AllAttributes.Where(a => a != draft.BackgroundBoost), rng) : (CoreAttribute?)null;
            draft.KeyAttribute = Pick(draft.KeyAttributeOptions, rng);
            draft.FreeBoosts.Clear();
            draft.FreeBoosts.AddRange(Shuffled(AllAttributes, rng).Take(CharacterDraft.FreeBoostCount));

            // Skills and languages (these depend on Intelligence, so after the boosts).
            draft.FreeSkills.Clear();
            draft.FreeSkills.AddRange(Shuffled(draft.FreeSkillOptions, rng).Take(draft.FreeSkillCount));
            draft.Languages.Clear();
            draft.Languages.AddRange(Shuffled(draft.LanguageOptions, rng).Take(draft.LanguageCount));

            // Spells: curriculum first, so the free rank-1 picks can avoid them.
            draft.CurriculumSpells.Clear();
            draft.CurriculumSpells.AddRange(Shuffled(draft.CurriculumOptions.Select(s => s.Id), rng).Take(draft.CurriculumToChoose));
            draft.Spells.Clear();
            draft.Spells.AddRange(Shuffled(draft.SpellOptions(true).Select(s => s.Id), rng).Take(draft.SpellsToChoose(true)));
            draft.Spells.AddRange(Shuffled(draft.SpellOptions(false).Select(s => s.Id).Where(id => !draft.CurriculumSpells.Contains(id)), rng).Take(draft.SpellsToChoose(false)));

            // Feats and the picks they (and granted feats) ask for; retried while random picks clash.
            for (var attempt = 0; attempt < FeatTries; attempt++)
            {
                FillFeats(draft, rng);
                if (!draft.Problems(CreationStep.Feats).Any())
                {
                    break;
                }
            }

            draft.Name = "Random Hero";
            return draft;
        }

        private static void FillFeats(CharacterDraft draft, Random rng)
        {
            draft.Feats.Clear();
            draft.FeatPicks.ClearAll();
            draft.AutomaticPicks.Clear();
            foreach (var (feat, options, required) in draft.AutomaticChoices().ToList())
            {
                draft.PicksForAutomatic(feat.Id).AddRange(Shuffled(options, rng).Take(required));
            }

            var slots = draft.FeatSlots;
            for (var i = 0; i < slots.Count; i++)
            {
                foreach (var option in Shuffled(draft.FeatOptions(i).Where(f => f.Repeatable || !draft.Feats.Contains(f.Id)), rng))
                {
                    draft.SetFeat(i, option.Id);
                    if (FillPicks(draft, i, forGranted: false, rng) && FillPicks(draft, i, forGranted: true, rng))
                    {
                        break;
                    }

                    draft.SetFeat(i, null);
                }
            }
        }

        /// <summary>Makes the picks a slot's feat (or the feat it grants) asks for; false when there aren't enough options.</summary>
        private static bool FillPicks(CharacterDraft draft, int slot, bool forGranted, Random rng)
        {
            var options = draft.ChoiceOptions(slot, forGranted, out var required);
            if (required == 0)
            {
                return true;
            }

            if (options.Count < required)
            {
                return false;
            }

            var picks = forGranted ? draft.FeatPicks.ForGranted(slot) : draft.FeatPicks.For(slot);
            picks.Clear();
            picks.AddRange(Shuffled(options, rng).Take(required));
            return true;
        }

        // ---------- helpers ----------

        private static T Pick<T>(IEnumerable<T> options, Random rng)
        {
            var list = options.ToList();
            if (list.Count == 0)
            {
                throw new InvalidOperationException("nothing to pick from");
            }

            return list[rng.Next(list.Count)];
        }

        private static List<T> Shuffled<T>(IEnumerable<T> items, Random rng)
        {
            var list = items.ToList();
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }

            return list;
        }

        private static string Describe(Exception e)
        {
            var stack = (e.StackTrace ?? string.Empty).Split('\n').Select(l => l.Trim()).Where(l => l.Contains("Crpg")).Take(5);
            return $"{e.GetType().Name}: {e.Message}\n      " + string.Join("\n      ", stack);
        }
    }
}
