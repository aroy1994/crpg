using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Rules.Spells;

namespace Crpg.Game.Spells
{
    /// <summary>
    /// Casting from scrolls, wands and staves (GM Core). The spell must be on the caster's tradition list; the caster's
    /// own spell attack and DC apply. A scroll is used up; a wand works once a day; a staff spends charges equal to the
    /// spell's rank (cantrips are free and heighten like the caster's own), from the one staff the caster prepared today.
    /// </summary>
    public static class ItemCasting
    {
        public const string ScrollType = "scroll";
        public const string WandCategory = "wand";
        public const string StaffCategory = "staff";

        public static bool IsScroll(InventoryItem item) => item.Item is ConsumableData c && c.ConsumableType == ScrollType;

        public static bool IsWand(InventoryItem item) => item.Item is MagicItemData m && m.Category == WandCategory;

        public static bool IsStaff(InventoryItem item) => item.Item is MagicItemData m && m.Category == StaffCategory && m.StaffSpells.Count > 0;

        public static IEnumerable<SpellCastOption> Options(Spellcaster caster)
        {
            if (!caster.IsCaster || caster.Items == null)
            {
                yield break;
            }

            foreach (var item in caster.Items().Where(i => i?.Spell != null && caster.OnSpellList(i.Spell)))
            {
                if (IsScroll(item) && caster.ScrollsSpent(item) < item.Quantity)
                {
                    var rank = ((ConsumableData)item.Item).SpellRank ?? item.Spell.Rank;
                    yield return new SpellCastOption(SpellSourceKind.Scroll, item.Spell, rank) { Item = item, Label = item.Item.Name };
                }
                else if (IsWand(item))
                {
                    var wand = (MagicItemData)item.Item;
                    var rank = wand.SpellRank ?? item.Spell.Rank;
                    var option = new SpellCastOption(SpellSourceKind.Wand, item.Spell, rank) { Item = item, Label = item.Item.Name, Usable = !item.UsedToday };
                    if (wand.Spellshape != null)
                    {
                        option.Spellshapes.Add(wand.Spellshape);
                    }

                    yield return option;
                }
            }

            var staff = caster.PreparedStaff;
            if (staff == null || caster.Items().All(i => i != staff))
            {
                yield break;
            }

            foreach (var held in ((MagicItemData)staff.Item).StaffSpells)
            {
                var spell = caster.Spell(held.Spell);
                if (!caster.OnSpellList(spell) || held.Rank > caster.HighestRank)
                {
                    continue;
                }

                var cantrip = spell.IsCantrip;
                var rank = cantrip ? caster.CantripRank : held.Rank;
                var cost = cantrip ? 0 : held.Rank;
                yield return new SpellCastOption(SpellSourceKind.Staff, spell, rank)
                {
                    Item = staff, Label = $"{staff.Item.Name}, {(cost == 0 ? "free" : cost + (cost == 1 ? " charge" : " charges"))}", Usable = staff.Charges >= cost, Charges = cost,
                };
            }
        }

        /// <summary>
        /// Daily preparations for items: wands recharge, old staff charges fade, and each caster (in party order)
        /// prepares one staff they carry that holds a spell from their list, gaining charges equal to their highest
        /// spell rank. No staff is prepared by two people.
        /// </summary>
        public static IReadOnlyList<string> DailyPreparations(IEnumerable<(string name, Spellcaster caster)> party)
        {
            var lines = new List<string>();
            var members = party.ToList();
            foreach (var (_, caster) in members)
            {
                caster.PreparedStaff = null;
                foreach (var item in caster.Items?.Invoke() ?? Enumerable.Empty<InventoryItem>())
                {
                    item.UsedToday = false;
                    item.Charges = 0;
                }
            }

            var taken = new HashSet<InventoryItem>();
            foreach (var (name, caster) in members)
            {
                if (!caster.IsCaster || caster.HighestRank < 1 || caster.Items == null)
                {
                    continue;
                }

                var staff = caster.Items().FirstOrDefault(i => IsStaff(i) && !taken.Contains(i)
                    && ((MagicItemData)i.Item).StaffSpells.Any(s => caster.OnSpellList(caster.Spell(s.Spell))));
                if (staff == null)
                {
                    continue;
                }

                taken.Add(staff);
                staff.Charges = caster.HighestRank;
                caster.PreparedStaff = staff;
                lines.Add($"{name} prepares the {staff.Item.Name} ({staff.Charges} {(staff.Charges == 1 ? "charge" : "charges")}).");
            }

            return lines;
        }
    }
}
