using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Checks;
using Crpg.Rules.Statistics;

namespace Crpg.Game.Combat.Spells
{
    /// <summary>
    /// Counteracting (Player Core): a check with the caster's spell attack modifier against the effect's DC. The result
    /// decides how high a counteract rank it can end: critical success up to 3 ranks above the spell's, success up to 1
    /// above, failure only lower ranks, critical failure nothing.
    /// </summary>
    public static class Counteract
    {
        /// <summary>GM Core DCs by level (−1 to 25), for effects whose source we don't track.</summary>
        private static readonly int[] DcByLevel = { 13, 14, 15, 16, 18, 19, 20, 22, 23, 24, 26, 27, 28, 30, 31, 32, 34, 35, 36, 38, 39, 40, 42, 44, 46, 48, 50 };

        public static int LevelDc(int level) => DcByLevel[Math.Max(0, Math.Min(DcByLevel.Length - 1, level + 1))];

        /// <summary>A creature's counteract rank: half its level, rounded up (at least 0).</summary>
        public static int RankOfLevel(int level) => Math.Max(0, (level + 1) / 2);

        public static bool Succeeds(DegreeOfSuccess degree, int ownRank, int targetRank)
        {
            switch (degree)
            {
                case DegreeOfSuccess.CriticalSuccess: return targetRank <= ownRank + 3;
                case DegreeOfSuccess.Success: return targetRank <= ownRank + 1;
                case DegreeOfSuccess.Failure: return targetRank < ownRank;
                default: return false;
            }
        }

        /// <summary>Rolls the counteract check; returns whether it worked, with a line for the log.</summary>
        public static bool Attempt(Encounter encounter, Combatant caster, int ownRank, int targetDc, int targetRank, string what, out string line)
        {
            var attack = caster.Creature.GetStatistic(StandardStatistics.SpellAttack);
            var check = CombatEffects.Roll(encounter, caster, attack, targetDc, CombatEffects.SkillRoll);
            var worked = Succeeds(check.Degree, ownRank, targetRank);
            line = $"counteract {what} (rank {targetRank}): {CombatLog.DescribeCheck(check, "DC")} — " + (worked ? "ended" : "holds");
            return worked;
        }

        /// <summary>The DC and rank of what holds a condition on a creature: a tracked spell or effect, else the strongest foe's level.</summary>
        public static (int Dc, int Rank) SourceOf(Encounter encounter, Combatant target, CombatEffect holder)
        {
            if (holder?.Source != null)
            {
                var dc = holder.Dc > 0 ? holder.Dc : SafeSpellDc(holder.Source) ?? LevelDc(holder.Source.Creature.Level);
                var rank = holder.SpellRank > 0 ? holder.SpellRank : RankOfLevel(holder.Source.Creature.Level);
                return (dc, rank);
            }

            var level = encounter.Combatants.Where(c => c.IsFoeOf(target)).Select(c => c.Creature.Level).DefaultIfEmpty(target.Creature.Level).Max();
            return (LevelDc(level), RankOfLevel(level));
        }

        private static int? SafeSpellDc(Combatant source)
        {
            try
            {
                return source.Creature.GetStatistic(StandardStatistics.SpellDc).Dc;
            }
            catch (InvalidOperationException)
            {
                return null; // not a caster
            }
        }

        /// <summary>
        /// Clear Mind, Sound Body, Sure Footing: tries to end the worst of the listed conditions on the target (the one
        /// with the highest value, then the first listed).
        /// </summary>
        public static string Conditions(Encounter encounter, Combatant caster, int rank, Combatant target, IReadOnlyList<string> conditions)
        {
            var present = conditions.Where(c => target.Creature.Conditions.Has(c)).OrderByDescending(c => target.Creature.Conditions.ValueOf(c)).ToList();
            if (present.Count == 0)
            {
                return "nothing to counteract";
            }

            var condition = present[0];
            var holder = target.Effects.FirstOrDefault(e => e.ConditionId == condition);
            var (dc, targetRank) = SourceOf(encounter, target, holder);
            var name = condition.Replace("condition.", string.Empty);
            if (!Attempt(encounter, caster, rank, dc, targetRank, name, out var line))
            {
                return line;
            }

            foreach (var effect in target.Effects.Where(e => e.ConditionId == condition).ToList())
            {
                CombatEffects.Remove(target, effect);
            }

            target.Creature.Conditions.Remove(condition);

            return line;
        }

        /// <summary>
        /// Dispel Magic on a creature: tries to end the strongest spell on it that its caster's side wants gone (a foe's
        /// spell on an ally, an ally's spell on a foe). A summoned creature's own summoning counts.
        /// </summary>
        public static string Dispel(Encounter encounter, Combatant caster, int rank, Combatant target)
        {
            if (target.SummonedBy != null && target.SummonHolder != null && target.SummonedBy.IsFoeOf(caster))
            {
                var (sdc, srank) = SourceOf(encounter, target, target.SummonHolder);
                if (Attempt(encounter, caster, rank, sdc, srank, target.SummonHolder.Name, out var sline))
                {
                    CombatEffects.Remove(target.SummonedBy, target.SummonHolder);
                    Ai.Minions.Banish(encounter);
                }

                return sline;
            }

            var unwanted = target.Effects.Where(e => e.SpellId != null && e.Source != null && e.Source.IsFoeOf(caster))
                .OrderByDescending(e => e.SpellRank).FirstOrDefault();
            if (unwanted == null)
            {
                return "no spell to dispel";
            }

            var (dc, targetRank) = SourceOf(encounter, target, unwanted);
            if (!Attempt(encounter, caster, rank, dc, targetRank, unwanted.Name, out var line))
            {
                return line;
            }

            foreach (var effect in target.Effects.Where(e => e.SpellId == unwanted.SpellId).ToList())
            {
                CombatEffects.Remove(target, effect);
            }

            return line;
        }
    }
}
