using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Rules.Encounters;
using Newtonsoft.Json;

namespace Crpg.Game.Combat
{
    /// <summary>Makes an elite or weak copy of a creature's stat block (Monster Core adjustments).</summary>
    public static class CreatureAdjuster
    {
        private static readonly Regex TrailingModifier = new Regex(@"^(?<dice>.*?)(?<mod>[+-]\d+)?$");

        public const string EliteTag = "Elite";
        public const string WeakTag = "Weak";

        /// <summary>The small tag shown beside an adjusted creature's name ("Elite", "Weak"), or null for a normal one.</summary>
        public static string Tag(Adjustment adjustment)
        {
            switch (adjustment)
            {
                case Adjustment.Elite: return EliteTag;
                case Adjustment.Weak: return WeakTag;
                default: return null;
            }
        }

        public static CreatureData Adjusted(CreatureData data, Adjustment adjustment)
        {
            if (adjustment == Adjustment.Normal)
            {
                return data;
            }

            var copy = JsonConvert.DeserializeObject<CreatureData>(JsonConvert.SerializeObject(data));
            var delta = CreatureAdjustment.Modifier(adjustment);
            // Z-2 (R5-12): the name stays the creature's own; the adjustment shows as a small tag (see Tag).
            copy.Level = CreatureAdjustment.Level(data.Level, adjustment);
            copy.HitPoints = CreatureAdjustment.AdjustedHitPoints(data.Level, data.HitPoints, adjustment);
            copy.ArmorClass += delta;
            copy.Perception += delta;
            copy.Saves.Fortitude += delta;
            copy.Saves.Reflex += delta;
            copy.Saves.Will += delta;
            foreach (var skill in copy.Skills.Keys.ToList())
            {
                copy.Skills[skill] += delta;
            }

            foreach (var strike in copy.Strikes)
            {
                strike.AttackBonus += delta;
                strike.Damage = WithModifier(strike.Damage, delta);
            }

            return copy;
        }

        /// <summary>"1d6+2" with +2 → "1d6+4"; "2d8" with −2 → "2d8-2"; a modifier that ends up 0 is dropped.</summary>
        public static string WithModifier(string damage, int delta)
        {
            var match = TrailingModifier.Match(damage.Trim());
            var modifier = (match.Groups["mod"].Success ? int.Parse(match.Groups["mod"].Value, CultureInfo.InvariantCulture) : 0) + delta;
            var dice = match.Groups["dice"].Value;
            return modifier == 0 ? dice : $"{dice}{(modifier > 0 ? "+" : "-")}{System.Math.Abs(modifier)}";
        }
    }
}
