using System;
using System.Collections.Generic;
using Crpg.Data;

namespace Crpg.Game.Combat.Spells
{
    /// <summary>
    /// Spellshape feats (Player Core) as changes to one casting. Each costs an extra action on the same turn.
    /// Reach Spell: +30 feet of range (touch becomes 30 feet). Widen Spell: a burst of 10+ feet gets +5 feet of radius,
    /// a cone or line of 15 feet or less +5 feet, a longer one +10 feet; only for spells without a duration.
    /// </summary>
    public static class Spellshapes
    {
        public const int ReachFeet = 30;

        /// <summary>The feat that lets a caster use each spellshape.</summary>
        public static readonly IReadOnlyDictionary<string, string> Feats = new Dictionary<string, string>
        {
            [SpellshapeIds.Reach] = "feat.reach-spell",
            [SpellshapeIds.Widen] = "feat.widen-spell",
        };

        public static string Name(string shape) => shape == SpellshapeIds.Reach ? "Reach" : shape == SpellshapeIds.Widen ? "Widen" : shape;

        public static bool Fits(SpellData spell, SpellNumbers numbers, string shape)
        {
            switch (shape)
            {
                case SpellshapeIds.Reach:
                    return numbers.RangeFeet > 0 || IsTouch(spell);
                case SpellshapeIds.Widen:
                    return WidenedSize(spell, numbers) != null;
                default:
                    return false;
            }
        }

        public static void Apply(SpellData spell, SpellNumbers numbers, string shape)
        {
            if (!Fits(spell, numbers, shape))
            {
                return;
            }

            if (shape == SpellshapeIds.Reach)
            {
                numbers.Reshape(IsTouch(spell) && !(numbers.RangeFeet > 0) ? ReachFeet : numbers.RangeFeet + ReachFeet, numbers.Area);
            }
            else if (shape == SpellshapeIds.Widen)
            {
                var area = numbers.Area;
                numbers.Reshape(numbers.RangeFeet, new SpellAreaData { Shape = area.Shape, SizeFeet = WidenedSize(spell, numbers).Value, Text = area.Text });
            }
        }

        private static bool IsTouch(SpellData spell) => string.Equals(spell.Range, "touch", StringComparison.OrdinalIgnoreCase);

        private static int? WidenedSize(SpellData spell, SpellNumbers numbers)
        {
            var area = numbers.Area;
            if (area == null || !string.IsNullOrEmpty(spell.Duration) || spell.Sustained || !SpellArea.TryParseShape(area.Shape, out var shape))
            {
                return null;
            }

            switch (shape)
            {
                case AreaShape.Burst:
                    return area.SizeFeet >= 10 ? area.SizeFeet + 5 : (int?)null;
                case AreaShape.Cone:
                case AreaShape.Line:
                    return area.SizeFeet + (area.SizeFeet <= 15 ? 5 : 10);
                default:
                    return null;
            }
        }
    }
}
