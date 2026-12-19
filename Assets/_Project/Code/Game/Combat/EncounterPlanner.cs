using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Encounters;

namespace Crpg.Game.Combat
{
    /// <summary>One creature in a planned fight.</summary>
    public sealed class PlannedCreature
    {
        public PlannedCreature(string creatureId, Adjustment adjustment, string placement, bool removable, string side = EncounterSides.Enemy)
        {
            CreatureId = creatureId;
            Adjustment = adjustment;
            Placement = placement;
            Removable = removable;
            Side = side ?? EncounterSides.Enemy;
        }

        /// <summary>B-1: enemy, ally or neutral (see <see cref="EncounterSides"/>).</summary>
        public string Side { get; }

        public bool IsEnemy => Side == EncounterSides.Enemy;

        public string CreatureId { get; }

        /// <summary>Elite/weak from scaling, before the difficulty setting.</summary>
        public Adjustment Adjustment { get; }

        /// <summary>After the difficulty setting too: what the creature actually fights as.</summary>
        public Adjustment Final { get; internal set; }

        public string Placement { get; }

        /// <summary>Scaling may take it away (it's on the encounter's allowed list).</summary>
        public bool Removable { get; }

        public PlannedCreature With(Adjustment adjustment) => new PlannedCreature(CreatureId, adjustment, Placement, Removable, Side) { Final = adjustment };
    }

    /// <summary>The fight an encounter turns into for one party: who, how adjusted, and what it costs.</summary>
    public sealed class EncounterPlan
    {
        public const string DangerWarning = "This area is dangerous for your level.";

        public IReadOnlyList<PlannedCreature> Creatures { get; internal set; }

        public int PartyLevel { get; internal set; }

        /// <summary>The level the encounter was balanced for: the party level kept inside the encounter's range.</summary>
        public int BalancedForLevel { get; internal set; }

        public int Budget { get; internal set; }

        /// <summary>XP cost of the roster at <see cref="BalancedForLevel"/>, before the difficulty setting.</summary>
        public int Xp { get; internal set; }

        /// <summary>Set when the party is below the encounter's minimum level.</summary>
        public string Warning { get; internal set; }

        /// <summary>The level each creature counts as for XP: its scaled level, not changed by the difficulty setting.</summary>
        public int ExperienceLevel(PlannedCreature creature, ContentRegistry registry)
        {
            return CreatureAdjustment.Level(registry.Get<CreatureData>(creature.CreatureId).Level, creature.Adjustment);
        }
    }

    /// <summary>
    /// Turns an encounter into a fight for the party (4-8). Fixed encounters stay as written. Scaled ones are balanced
    /// for the party level, kept inside the encounter's min–max range: one step at a time, it adds or removes creatures
    /// from the allowed list or makes one elite or weak, whichever brings the XP total closest to the threat's budget,
    /// until no step gets closer. Adding and removing is preferred over elite/weak on a tie (GM Core's advice for
    /// different party sizes). The difficulty setting is applied last, on top.
    /// </summary>
    public static class EncounterPlanner
    {
        /// <summary>A scaled fight never grows past this many creatures.</summary>
        public const int MaxCreatures = 8;

        private const int MaxSteps = 30;

        public static EncounterPlan Plan(EncounterData encounter, ContentRegistry registry, int partyLevel, int partySize, Difficulty difficulty)
        {
            // B-1: allies and neutrals come along as written: they aren't scaled, aren't made harder or easier by the
            // difficulty setting and don't count toward the budget.
            var roster = encounter.Creatures
                .Where(c => c.IsEnemy)
                .SelectMany(c => Enumerable.Repeat(c, c.Count))
                .Select(c => new PlannedCreature(c.CreatureId, Written(c), c.Placement, encounter.AllowedExtras.Contains(c.CreatureId)))
                .ToList();
            var others = encounter.Creatures
                .Where(c => !c.IsEnemy)
                .SelectMany(c => Enumerable.Repeat(c, c.Count))
                .Select(c => new PlannedCreature(c.CreatureId, Adjustment.Normal, c.Placement, false, c.Side) { Final = Adjustment.Normal })
                .ToList();
            var balancedFor = encounter.IsScaled ? Math.Max(encounter.MinLevel, Math.Min(encounter.MaxLevel, partyLevel)) : encounter.MinLevel;
            var budget = EncounterBudget.For(encounter.ThreatLevel, partySize);

            if (encounter.IsScaled)
            {
                roster = Balance(roster, encounter, registry, balancedFor, budget);
            }

            var final = Step(difficulty);
            foreach (var creature in roster)
            {
                creature.Final = CreatureAdjustment.Step(creature.Adjustment, final);
            }

            return new EncounterPlan
            {
                Creatures = roster.Concat(others).ToList(),
                PartyLevel = partyLevel,
                BalancedForLevel = balancedFor,
                Budget = budget,
                Xp = Cost(roster, registry, balancedFor),
                Warning = partyLevel < encounter.MinLevel ? EncounterPlan.DangerWarning : null,
            };
        }

        /// <summary>BB-2: the adjustment a creature is written into the encounter with (weak, elite or none).</summary>
        public static Adjustment Written(EncounterCreatureData creature)
        {
            return creature.Adjustment == EncounterCreatureData.Weak ? Adjustment.Weak
                : creature.Adjustment == EncounterCreatureData.Elite ? Adjustment.Elite
                : Adjustment.Normal;
        }

        /// <summary>True if the encounter's story flag conditions hold.</summary>
        public static bool IsAvailable(EncounterData encounter, Story.StoryFlags flags)
        {
            return encounter.RequiresFlags.All(flags.GetBool) && !encounter.RequiresNotFlags.Any(flags.GetBool);
        }

        /// <summary>Z-1 (R5-3): as above, and the party hasn't already won it (<paramref name="beaten"/> holds the won IDs).</summary>
        public static bool IsAvailable(EncounterData encounter, Story.StoryFlags flags, ICollection<string> beaten)
        {
            return IsAvailable(encounter, flags) && (beaten == null || string.IsNullOrEmpty(encounter.Id) || !beaten.Contains(encounter.Id));
        }

        /// <summary>
        /// H-16: whether a planned encounter makes the "dangerous for your level" line when the party is in its scene.
        /// Only one the party could walk into now: not one asleep until a rest wakes it (the night-before raid waiting in
        /// Silverdell), nor one whose figures the story still keeps out of sight.
        /// </summary>
        public static bool WarnsNow(EncounterPlan plan, bool dormant, bool figuresShown) =>
            plan?.Warning != null && !dormant && figuresShown;

        public static int Step(Difficulty difficulty) => difficulty == Difficulty.Story ? -1 : difficulty == Difficulty.Hard ? 1 : 0;

        public static int Cost(IEnumerable<PlannedCreature> roster, ContentRegistry registry, int partyLevel)
        {
            return roster.Where(c => c.IsEnemy).Sum(c => EncounterBudget.CreatureCost(CreatureAdjustment.Level(registry.Get<CreatureData>(c.CreatureId).Level, c.Adjustment), partyLevel));
        }

        private static List<PlannedCreature> Balance(List<PlannedCreature> roster, EncounterData encounter, ContentRegistry registry, int level, int budget)
        {
            for (var step = 0; step < MaxSteps; step++)
            {
                var distance = Math.Abs(budget - Cost(roster, registry, level));
                if (distance == 0)
                {
                    break;
                }

                var best = Options(roster, encounter)
                    .Select(o => (o.roster, o.preferred, distance: Math.Abs(budget - Cost(o.roster, registry, level))))
                    .Where(o => o.distance < distance)
                    .OrderBy(o => o.distance)
                    .ThenBy(o => o.preferred ? 0 : 1)
                    .FirstOrDefault();
                if (best.roster == null)
                {
                    break;
                }

                roster = best.roster;
            }

            return roster;
        }

        /// <summary>Every one-step change: add an allowed creature, remove a removable one, or move one a step up or down.</summary>
        private static IEnumerable<(List<PlannedCreature> roster, bool preferred)> Options(List<PlannedCreature> roster, EncounterData encounter)
        {
            if (roster.Count < MaxCreatures)
            {
                foreach (var id in encounter.AllowedExtras.Distinct())
                {
                    var placement = encounter.Creatures.FirstOrDefault(c => c.CreatureId == id)?.Placement;
                    yield return (roster.Append(new PlannedCreature(id, Adjustment.Normal, placement, true)).ToList(), true);
                }
            }

            for (var i = 0; i < roster.Count; i++)
            {
                if (roster[i].Removable && roster.Count > 1)
                {
                    yield return (roster.Where((_, k) => k != i).ToList(), true);
                }

                foreach (var steps in new[] { 1, -1 })
                {
                    var moved = CreatureAdjustment.Step(roster[i].Adjustment, steps);
                    if (moved != roster[i].Adjustment)
                    {
                        var changed = roster.ToList();
                        changed[i] = roster[i].With(moved);
                        yield return (changed, false);
                    }
                }
            }
        }
    }
}
