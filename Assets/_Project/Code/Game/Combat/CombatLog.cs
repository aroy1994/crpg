using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Checks;
using Crpg.Rules.Creatures;
using Crpg.Rules.Damage;
using Crpg.Rules.Modifiers;

namespace Crpg.Game.Combat
{
    public enum FloatingTextKind
    {
        Info,
        Hit,
        CriticalHit,
        Miss,
        Heal,
    }

    /// <summary>A short line to show over a creature's head ("Hit! 9 slashing").</summary>
    public sealed class FloatingText
    {
        public FloatingText(Combatant target, string text, FloatingTextKind kind)
        {
            Target = target;
            Text = text;
            Kind = kind;
        }

        public Combatant Target { get; }

        public string Text { get; }

        public FloatingTextKind Kind { get; }
    }

    /// <summary>One log line, with the full breakdown underneath it.</summary>
    public sealed class CombatLogEntry
    {
        public CombatLogEntry(string summary, IReadOnlyList<string> details)
        {
            // W-3: some creatures go by a lower-case name ("the brood-mother") so they read right mid-sentence;
            // a log line that starts with one still starts with a capital.
            Summary = StartWithCapital(summary);
            Details = details?.Select(StartWithCapital).ToList() ?? (IReadOnlyList<string>)Array.Empty<string>();
        }

        public static string StartWithCapital(string line) =>
            string.IsNullOrEmpty(line) || !char.IsLower(line[0]) ? line : char.ToUpperInvariant(line[0]) + line.Substring(1);

        public string Summary { get; }

        public IReadOnlyList<string> Details { get; }

        public override string ToString() => Details.Count == 0 ? Summary : Summary + Environment.NewLine + string.Join(Environment.NewLine, Details.Select(d => "  " + d));
    }

    /// <summary>Everything that happened in the fight, plus the floating text waiting to be shown.</summary>
    public sealed class CombatLog
    {
        private readonly List<CombatLogEntry> _entries = new List<CombatLogEntry>();
        private readonly Queue<FloatingText> _floating = new Queue<FloatingText>();
        private readonly Queue<CombatFx> _fx = new Queue<CombatFx>();

        public IReadOnlyList<CombatLogEntry> Entries => _entries;

        public event Action<CombatLogEntry> Added;

        public void Add(string summary, params string[] details)
        {
            // X-5 (W-3): a line that starts with a name like "the brood-mother" starts with a capital.
            var entry = new CombatLogEntry(Crpg.Game.Text.Sentences.Start(summary), details?.Select(Crpg.Game.Text.Sentences.Start).ToArray() ?? details);
            _entries.Add(entry);
            Added?.Invoke(entry);
        }

        public void Float(Combatant target, string text, FloatingTextKind kind = FloatingTextKind.Info)
        {
            _floating.Enqueue(new FloatingText(target, text, kind));
        }

        /// <summary>U-5: records a visual beat for the game to show.</summary>
        public void Fx(CombatFx fx)
        {
            if (fx != null)
            {
                _fx.Enqueue(fx);
            }
        }

        /// <summary>U-5: takes the visual beats queued since the last call, oldest first.</summary>
        public IReadOnlyList<CombatFx> DrainFx()
        {
            var items = _fx.ToList();
            _fx.Clear();
            return items;
        }

        /// <summary>Takes the floating text queued since the last call.</summary>
        public IReadOnlyList<FloatingText> DrainFloating()
        {
            var items = _floating.ToList();
            _floating.Clear();
            return items;
        }

        /// <summary>"d20 (14) +9 expert, +4 Strength, −5 multiple attack penalty = 22 vs AC 18: success".</summary>
        public static string DescribeCheck(CheckResult check, string against)
        {
            var parts = new List<string> { $"d20 ({check.NaturalRoll})" };
            parts.AddRange(check.Breakdown.Entries.Where(e => e.Modifier.Value != 0).Select(DescribeEntry));
            return $"{string.Join(", ", parts)} = {check.Total} vs {against} {check.Dc}: {DescribeDegree(check.Degree)}";
        }

        /// <summary>The DC with its parts: "AC 20 = 10, +8 stat block, +2 raised shield (circumstance)".</summary>
        public static string DescribeDc(string name, Rules.Statistics.StatisticValue dc)
        {
            var parts = dc.Breakdown.Entries.Where(e => e.Modifier.Value != 0).Select(DescribeEntry);
            return $"{name} {dc.Dc} = 10, {string.Join(", ", parts)}";
        }

        public static string DescribeDamage(DamageRollResult damage, int deadlyRoll, DamageTaken taken)
        {
            var dice = string.Join(" + ", damage.Rolls.Select(r => $"{r.Expression} ({string.Join("+", r.Rolls)})"));
            var modifiers = string.Join(" ", damage.Modifiers.Entries.Where(e => e.Modifier.Value != 0).Select(DescribeEntry));
            var line = $"Damage: {dice} {modifiers}".TrimEnd();
            var before = damage.Amounts.Sum(a => a.BeforeCritical);
            line += $" = {before}";
            if (damage.Critical)
            {
                line += $", doubled to {before * 2}";
            }

            if (deadlyRoll > 0)
            {
                line += $", +{deadlyRoll} deadly";
            }

            var types = string.Join(", ", (taken?.ByType ?? Array.Empty<DamageTypeOutcome>()).Select(DescribeType));
            var hardness = taken != null && taken.Hardness > 0 ? $"; Hardness absorbs {taken.Hardness}" : string.Empty;
            var broke = taken != null && taken.ArmorBroke ? "; its armour breaks" : string.Empty;
            return $"{line} → {types}{hardness}{broke}";
        }

        public static string DescribeDegree(DegreeOfSuccess degree)
        {
            switch (degree)
            {
                case DegreeOfSuccess.CriticalSuccess: return "critical success";
                case DegreeOfSuccess.Success: return "success";
                case DegreeOfSuccess.Failure: return "failure";
                default: return "critical failure";
            }
        }

        /// <summary>
        /// Z-2 (R5-11): a flat check with only two outcomes (targeting a concealed foe, acting while grabbed, ending
        /// persistent damage) passes or fails: a low roll is a "failure", never a "critical failure".
        /// </summary>
        public static string DescribeFlatDegree(DegreeOfSuccess degree) => degree.IsSuccess() ? "success" : "failure";

        private static string DescribeType(DamageTypeOutcome outcome)
        {
            var text = $"{outcome.Final} {outcome.Type}";
            if (outcome.Immune)
            {
                return $"{text} (immune)";
            }

            if (outcome.Resistance > 0)
            {
                text += $" (resistance {outcome.Resistance})";
            }

            if (outcome.Weakness > 0)
            {
                text += $" (weakness {outcome.Weakness})";
            }

            return text;
        }

        private static string DescribeEntry(ModifierEntry entry)
        {
            var text = entry.Modifier.ToString();
            return entry.Applied ? text : $"({text}, doesn't stack)";
        }
    }
}
