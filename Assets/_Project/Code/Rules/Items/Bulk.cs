using System;
using System.Collections.Generic;
using System.Globalization;

namespace Crpg.Rules.Items
{
    /// <summary>
    /// An item's Bulk: negligible ("-"), light ("L") or a whole number. Stored in tenths, because ten light items make
    /// one Bulk; totals drop any leftover light items that don't make a full Bulk.
    /// </summary>
    public readonly struct Bulk : IEquatable<Bulk>
    {
        private Bulk(int tenths)
        {
            Tenths = tenths;
        }

        public static Bulk Negligible => new Bulk(0);

        public static Bulk Light => new Bulk(1);

        /// <summary>Bulk in tenths (a light item is 1, a 1-Bulk item is 10).</summary>
        public int Tenths { get; }

        /// <summary>Whole Bulk, with leftover light items dropped as the rules say.</summary>
        public int Whole => Tenths / 10;

        public static Bulk Of(int whole)
        {
            if (whole < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(whole), "Bulk can't be negative.");
            }

            return new Bulk(whole * 10);
        }

        /// <summary>Reads the data form: "-" negligible, "L" light, or a whole number.</summary>
        public static Bulk Parse(string text)
        {
            if (!TryParse(text, out var bulk))
            {
                throw new FormatException($"\"{text}\" isn't a Bulk value (use \"-\", \"L\" or a whole number).");
            }

            return bulk;
        }

        public static bool TryParse(string text, out Bulk bulk)
        {
            bulk = Negligible;
            switch (text?.Trim())
            {
                case "-":
                    return true;
                case "L":
                    bulk = Light;
                    return true;
            }

            if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var whole))
            {
                bulk = Of(whole);
                return true;
            }

            return false;
        }

        public static Bulk operator +(Bulk a, Bulk b) => new Bulk(a.Tenths + b.Tenths);

        public static Bulk operator *(Bulk a, int count) => new Bulk(a.Tenths * Math.Max(0, count));

        public static Bulk Sum(IEnumerable<Bulk> items)
        {
            var total = Negligible;
            foreach (var item in items ?? Array.Empty<Bulk>())
            {
                total += item;
            }

            return total;
        }

        public bool Equals(Bulk other) => Tenths == other.Tenths;

        public override bool Equals(object obj) => obj is Bulk other && Equals(other);

        public override int GetHashCode() => Tenths;

        public override string ToString() => Tenths == 0 ? "-" : Tenths < 10 ? $"{Tenths}L" : Tenths % 10 == 0 ? Whole.ToString(CultureInfo.InvariantCulture) : $"{Whole}+{Tenths % 10}L";
    }

    public enum EncumbranceLevel
    {
        Unencumbered,

        /// <summary>Over the encumbered limit: clumsy 1 and -10 ft Speed.</summary>
        Encumbered,

        /// <summary>Over the maximum: the character can't carry this much at all.</summary>
        OverMaximum,
    }

    /// <summary>The Player Core carrying limits.</summary>
    public static class BulkRules
    {
        public const int EncumberedBase = 5;
        public const int MaximumBase = 10;

        /// <summary>Coins of any kind: this many make 1 Bulk; fewer count as negligible.</summary>
        public const int CoinsPerBulk = 1000;

        /// <summary>Armor that's carried rather than worn weighs this much more (light-Bulk armor becomes 1).</summary>
        public const int CarriedArmorExtra = 1;

        public static int EncumberedLimit(int strengthModifier, int bonus = 0) => EncumberedBase + strengthModifier + bonus;

        public static int MaximumLimit(int strengthModifier, int bonus = 0) => MaximumBase + strengthModifier + bonus;

        public static Bulk Coins(int count) => Bulk.Of(Math.Max(0, count) / CoinsPerBulk);

        /// <summary>Bulk of a suit of armor carried instead of worn.</summary>
        public static Bulk CarriedArmor(Bulk worn) => worn.Whole == 0 ? Bulk.Of(1) : Bulk.Of(worn.Whole + CarriedArmorExtra);

        /// <summary>"Exceeds" the limit means strictly more than it, counting whole Bulk only.</summary>
        public static EncumbranceLevel Level(Bulk carried, int strengthModifier, int bonus = 0)
        {
            if (carried.Whole > MaximumLimit(strengthModifier, bonus))
            {
                return EncumbranceLevel.OverMaximum;
            }

            return carried.Whole > EncumberedLimit(strengthModifier, bonus) ? EncumbranceLevel.Encumbered : EncumbranceLevel.Unencumbered;
        }
    }
}
