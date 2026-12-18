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
        /// <summary>The GM Core DC for a level, for effects whose source we don't track.</summary>
        public static int LevelDc(int level) => LevelBasedDc.ForLevel(level);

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
        public static bool Attempt(Encounter encounter, Combatant caster, int ownRank, int targetDc, int targetRank, string what, out string line) =>
            Attempt(encounter, caster, ownRank, targetDc, targetRank, what, out line, out _);

        /// <summary>As above, also giving the degree (for the "would have worked 2 ranks lower" suppression).</summary>
        public static bool Attempt(Encounter encounter, Combatant caster, int ownRank, int targetDc, int targetRank, string what, out string line, out DegreeOfSuccess degree)
        {
            var attack = caster.Creature.GetStatistic(StandardStatistics.SpellAttack);
            var check = CombatEffects.Roll(encounter, caster, attack, targetDc, CombatEffects.SkillRoll);
            degree = check.Degree;
            var worked = Succeeds(check.Degree, ownRank, targetRank);
            line = $"counteract {what} (rank {targetRank}): {CombatLog.DescribeCheck(check, "DC")} — " + (worked ? "ended" : "holds");
            return worked;
        }

        /// <summary>How much lower the effect's rank needs to be for Clear Mind, Sound Body and Sure Footing to suppress it on a miss.</summary>
        public const int SuppressRankMargin = 2;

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
        public static string Conditions(Encounter encounter, Combatant caster, int rank, Combatant target, IReadOnlyList<string> conditions, string spellName = null)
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
            if (!Attempt(encounter, caster, rank, dc, targetRank, name, out var line, out var degree))
            {
                if (!Succeeds(degree, rank, targetRank - SuppressRankMargin))
                {
                    return line;
                }

                Suppress(encounter, caster, target, condition, spellName ?? "Counteract");
                return line + $"; suppressed until {caster.Name}'s next turn";
            }

            foreach (var effect in target.Effects.Where(e => e.ConditionId == condition).ToList())
            {
                CombatEffects.Remove(target, effect);
            }

            target.Creature.Conditions.Remove(condition);

            return line;
        }

        /// <summary>
        /// A-3: a near miss suppresses the condition until the start of the caster's next turn. The effects holding it
        /// are set aside (so their durations don't count down) and the condition's value is kept, and both come back
        /// when the suppression ends.
        /// </summary>
        public static void Suppress(Encounter encounter, Combatant caster, Combatant target, string condition, string spellName)
        {
            var held = target.Effects.Where(e => e.ConditionId == condition).ToList();
            var value = target.Creature.Conditions.ValueOf(condition);
            foreach (var effect in held)
            {
                target.Effects.Remove(effect);
            }

            target.Creature.Conditions.Remove(condition);
            var name = condition.Replace("condition.", string.Empty);
            var suppression = new CombatEffect($"{spellName}: {name} suppressed", CombatEffectKind.Suppression, caster).UntilStartOfNextTurn(caster);
            suppression.OnEnd = owner =>
            {
                foreach (var effect in held)
                {
                    encounter.AddEffect(owner, effect);
                }

                if (value > 0 && owner.Creature.Conditions.ValueOf(condition) < value)
                {
                    owner.Creature.Conditions.SetValue(condition, value);
                }
                else if (value == 0 && held.Count == 0)
                {
                    owner.Creature.Conditions.Add(condition);
                }
            };
            encounter.AddEffect(target, suppression);
        }

        /// <summary>The conditions that hold a creature in place, which Unimpeded Stride frees it from.</summary>
        private static readonly string[] Holds = { Rules.Conditions.ConditionCatalog.Immobilized, Rules.Conditions.ConditionCatalog.Grabbed, Rules.Conditions.ConditionCatalog.Restrained };

        /// <summary>
        /// A-3, Unimpeded Stride (Player Core): every magical effect of this rank or lower that has the creature
        /// immobilized or grabbed ends (no check), then it gets a free Stride at its unpenalized Speed during which it
        /// ignores difficult terrain. Holds that aren't magic (a creature's grab) stay.
        /// </summary>
        public static string FreeMovement(Encounter encounter, Combatant caster, int rank, Combatant target, string spellName)
        {
            var freed = new List<string>();
            foreach (var effect in target.Effects.Where(e => e.ConditionId != null && Holds.Contains(e.ConditionId) && e.SpellId != null && e.SpellRank <= rank).ToList())
            {
                CombatEffects.Remove(target, effect);
                freed.Add(effect.Name);
            }

            var speed = Math.Max(target.Creature.BaseSpeed, target.Creature.FlySpeed) + target.Creature.StatusSpeedBonus;
            target.PendingStride = new Actions.FreeStride(spellName, speed);
            var ignore = new CombatEffect(spellName, CombatEffectKind.TerrainIgnore, caster) { TerrainIgnore = new TerrainIgnoreData(), StillApplies = c => c.PendingStride?.Source == spellName };
            encounter.AddEffect(target, ignore.UntilEndOfTurn(encounter, target, next: false));
            return (freed.Count > 0 ? $"free of {string.Join(", ", freed.Distinct())}; " : string.Empty) + $"may Stride {speed} ft for free, ignoring difficult terrain";
        }

        /// <summary>
        /// Dispel Magic on a creature: tries to end the strongest spell on it that its caster's side wants gone (a foe's
        /// spell on an ally, an ally's spell on a foe). A summoned creature's own summoning counts.
        /// </summary>
        public static string Dispel(Encounter encounter, Combatant caster, int rank, Combatant target)
        {
            // HH-1: an animal companion isn't magic; dispelling can't send it away.
            if (target.SummonedBy != null && target.SummonHolder != null && target.CompanionOf == null && target.SummonedBy.IsFoeOf(caster))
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
