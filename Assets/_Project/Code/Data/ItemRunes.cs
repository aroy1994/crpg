using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Rules.Creatures;
using Crpg.Rules.Items;

namespace Crpg.Data
{
    /// <summary>
    /// Puts runes to work: a weapon's attack bonus and damage dice from its potency and striking runes, armor's AC from
    /// potency and the save bonus from resilient. Also checks that a set of runes is legal on an item.
    /// </summary>
    public static class ItemRunes
    {
        public static int Potency(IEnumerable<RuneData> runes) => Fundamental(runes, "potency")?.ItemBonus ?? 0;

        public static int Striking(IEnumerable<RuneData> runes) => Fundamental(runes, "striking")?.StrikingDice ?? 0;

        public static int Resilient(IEnumerable<RuneData> runes) => Fundamental(runes, "resilient")?.SaveBonus ?? 0;

        /// <summary>The weapon's rules numbers with its runes applied.</summary>
        public static WeaponProfile Weapon(WeaponData weapon, IEnumerable<RuneData> runes)
        {
            var list = Checked(weapon, runes);
            return weapon.ToWeaponProfile(Potency(list), Striking(list));
        }

        /// <summary>Puts the armor on the character with its runes: AC from potency, saves from resilient.</summary>
        public static void Wear(Character character, ArmorData armor, IEnumerable<RuneData> runes)
        {
            if (character == null)
            {
                throw new ArgumentNullException(nameof(character));
            }

            var list = Checked(armor, runes);
            character.Armor = armor.ToArmorProfile(Potency(list));
            character.ConstantModifiers.RemoveAll(m => m.Source == ResilientSource);
            var resilient = Resilient(list);
            if (resilient > 0)
            {
                character.ConstantModifiers.Add(FundamentalRunes.ResilientModifier(ResilientSource, resilient));
            }
        }

        /// <summary>Why these runes can't go on this item together (empty when they can).</summary>
        public static IEnumerable<string> Problems(ItemData item, IEnumerable<RuneData> runes)
        {
            var list = (runes ?? Enumerable.Empty<RuneData>()).ToList();
            var target = TargetOf(item);
            foreach (var rune in list.Where(r => r.AppliesTo != target))
            {
                yield return $"{rune.Name} goes on a {rune.AppliesTo.ToString().ToLowerInvariant()}, not a {target.ToString().ToLowerInvariant()}";
            }

            foreach (var slot in list.Where(r => r.FundamentalSlot != null).GroupBy(r => r.FundamentalSlot).Where(g => g.Count() > 1))
            {
                yield return $"only one {slot.Key} rune per item";
            }

            var properties = list.Count(r => r.RuneKind == RuneKind.Property);
            var potency = Potency(list);
            if (target != RuneTarget.Shield && properties > potency)
            {
                yield return $"{properties} property runes need a +{properties} potency rune (this one has +{potency})";
            }

            foreach (var duplicate in list.Where(r => r.RuneKind == RuneKind.Property).GroupBy(r => r.Id).Where(g => g.Count() > 1))
            {
                yield return $"{duplicate.First().Name} is on the item twice";
            }
        }

        private const string ResilientSource = "resilient rune";

        private static RuneData Fundamental(IEnumerable<RuneData> runes, string slot) => (runes ?? Enumerable.Empty<RuneData>()).FirstOrDefault(r => r.FundamentalSlot == slot);

        private static List<RuneData> Checked(ItemData item, IEnumerable<RuneData> runes)
        {
            var list = (runes ?? Enumerable.Empty<RuneData>()).ToList();
            var problems = Problems(item, list).ToList();
            if (problems.Count > 0)
            {
                throw new ArgumentException($"{item.Name}: " + string.Join("; ", problems));
            }

            return list;
        }

        private static RuneTarget TargetOf(ItemData item)
        {
            switch (item)
            {
                case WeaponData _: return RuneTarget.Weapon;
                case ArmorData _: return RuneTarget.Armor;
                case ShieldData _: return RuneTarget.Shield;
                default: throw new ArgumentException($"{item?.Name} can't hold runes.");
            }
        }
    }
}
