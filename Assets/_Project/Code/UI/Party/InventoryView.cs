using System.Linq;
using Crpg.Data;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.Rules.Items;
using Crpg.UI.Common;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Party
{
    /// <summary>
    /// The inventory window (I): equipment slots, the backpack grid, Bulk against the encumbered and maximum limits,
    /// and the party's money. Drag items between the grid, slots, other members' portraits, the stash and shops;
    /// double-click to equip or take off.
    /// </summary>
    public sealed class InventoryView
    {
        public const float CellSize = 46f;

        private readonly PartyScreens _screens;
        private readonly VisualElement _body;
        private Label _message;

        public InventoryView(PartyScreens screens, VisualElement body)
        {
            _screens = screens;
            _body = body;
        }

        /// <summary>The grid element shown last (tests read item positions from it).</summary>
        public VisualElement GridElement { get; private set; }

        public void Say(string message)
        {
            if (_message != null)
            {
                _message.text = message;
            }
        }

        public void Refresh()
        {
            var keep = _message?.text ?? string.Empty;
            _body.Clear();
            var member = _screens.SelectedMember;
            var inventory = member.Inventory;
            if (_screens.InCombat)
            {
                _body.Add(UiKit.Label("In combat: equipment can't be changed (no Interact actions yet).", "muted"));
            }

            var row = UiKit.Box("inventory-row");
            row.Add(Slots(member));
            var right = UiKit.Box("inventory-right");
            right.Add(UiKit.Section($"{member.Name}'s pack"));
            right.Add(Grid(member));
            right.Add(BulkBar(member));
            row.Add(right);
            _body.Add(row);

            _message = UiKit.Label(keep, "problems");
            _body.Add(UiKit.Row(UiKit.Label("Party money: " + _screens.Party.Purse, "gold"), _message));
        }

        private VisualElement Slots(PartyMember member)
        {
            var column = UiKit.Box("slot-column");
            var equipment = member.Inventory.Equipment;
            column.Add(Slot(member, EquipSlot.Armor, "Armour", equipment.Armor));
            column.Add(Slot(member, EquipSlot.MainHand, "Main hand", equipment.MainHand));
            var offHand = Slot(member, EquipSlot.OffHand, equipment.OffHandBlocked ? "(both hands)" : "Off hand / shield", equipment.OffHand);
            offHand.EnableInClassList("slot--blocked", equipment.OffHandBlocked);
            column.Add(offHand);

            column.Add(UiKit.Section($"Worn ({equipment.Worn.Count}/{CharacterEquipment.MaxWornItems})"));
            var worn = UiKit.Box("worn-list");
            worn.userData = DropTarget.InSlot(member, EquipSlot.Worn);
            if (equipment.Worn.Count == 0)
            {
                worn.Add(UiKit.Label("Drop worn items here", "muted"));
            }

            foreach (var item in equipment.Worn)
            {
                worn.Add(ItemRow(item, () => ItemSource.InSlot(member.Inventory, item), () => member.Inventory.TryUnequip(item)));
            }

            column.Add(worn);
            return column;
        }

        private VisualElement Slot(PartyMember member, EquipSlot slot, string title, InventoryItem item)
        {
            var box = UiKit.Box("slot");
            box.userData = DropTarget.InSlot(member, slot);
            box.Add(UiKit.Label(title, "slot-title"));
            if (item != null)
            {
                var element = ItemBox(item);
                element.style.position = Position.Relative;
                element.style.width = Length.Percent(100);
                element.style.height = 64;
                _screens.Drag.MakeDraggable(element, () => ItemSource.InSlot(member.Inventory, item), () =>
                {
                    if (!member.Inventory.TryUnequip(item))
                    {
                        _screens.Say("There's no room in the pack.");
                    }
                });
                box.Add(element);
            }

            return box;
        }

        private VisualElement Grid(PartyMember member)
        {
            var grid = member.Inventory.Grid;
            var element = UiKit.Box("grid");
            element.style.width = grid.Width * CellSize;
            element.style.height = grid.Height * CellSize;
            element.userData = DropTarget.Grid(member, CellSize);
            for (var y = 0; y < grid.Height; y++)
            {
                for (var x = 0; x < grid.Width; x++)
                {
                    var cell = UiKit.Box("grid-cell");
                    cell.pickingMode = PickingMode.Ignore;
                    cell.style.left = x * CellSize;
                    cell.style.top = y * CellSize;
                    cell.style.width = CellSize;
                    cell.style.height = CellSize;
                    element.Add(cell);
                }
            }

            foreach (var item in grid.Items)
            {
                var at = grid.PositionOf(item);
                var box = ItemBox(item);
                box.style.left = at.X * CellSize + 1;
                box.style.top = at.Y * CellSize + 1;
                box.style.width = item.Width * CellSize - 2;
                box.style.height = item.Height * CellSize - 2;
                FitCaption(box, item.Width * CellSize - 8);
                _screens.Drag.MakeDraggable(box, () => ItemSource.InGrid(member.Inventory, item), () => QuickEquip(member, item));
                element.Add(box);
            }

            GridElement = element;
            return element;
        }

        private void QuickEquip(PartyMember member, InventoryItem item)
        {
            if (!string.IsNullOrEmpty(item.Item.Readable))
            {
                // T-4: letters and orders are read, not equipped.
                // Z-5: and kept in the Journal's Library.
                _screens.Party.Library.Open(item.Item.Readable);
                return;
            }

            if (item.Item is ConsumableData consumable && !string.IsNullOrEmpty(consumable.Healing))
            {
                // Double-click a potion or elixir of life to drink it (in combat it's on the action bar instead).
                _screens.Say(PartyCare.UseHealingItem(member, item, member, HealRoller));
                _screens.RefreshAll();
                return;
            }

            if (item.Item is ConsumableData elixir && elixir.Elixir != null)
            {
                // Elixirs and mutagens with timed bonuses: drink to start them on the party clock.
                _screens.Say(PartyCare.UseElixir(_screens.Party, member, item));
                _screens.RefreshAll();
                return;
            }

            var slot = CharacterInventory.DefaultSlotFor(item);
            if (slot == null)
            {
                _screens.Say($"{item.Item.Name} can't be equipped.");
                return;
            }

            _screens.Say(member.Inventory.TryEquip(item, slot.Value) ?? string.Empty);
        }

        private static readonly Rules.Dice.IDiceRoller HealRoller = new Rules.Dice.RandomDiceRoller();

        private VisualElement BulkBar(PartyMember member)
        {
            var c = member.Character;
            var bulk = member.Inventory.TotalBulk;
            var max = Mathf.Max(1, c.MaximumBulkLimit);
            var box = UiKit.Box("bulk");
            var level = BulkRules.Level(bulk, c.Attributes[Rules.Statistics.CoreAttribute.Strength], c.BulkLimitBonus);
            box.Add(UiKit.Label($"Bulk {bulk} · encumbered over {c.EncumberedBulkLimit} · maximum {c.MaximumBulkLimit}" + (level == EncumbranceLevel.Unencumbered ? string.Empty : $" · {level}"), level == EncumbranceLevel.Unencumbered ? "muted" : "problems"));
            var bar = UiKit.Box("bulk-bar");
            var fill = UiKit.Box("bulk-fill");
            fill.style.width = Length.Percent(Mathf.Clamp01(bulk.Tenths / (max * 10f)) * 100f);
            fill.EnableInClassList("bulk-fill--encumbered", level != EncumbranceLevel.Unencumbered);
            var marker = UiKit.Box("bulk-marker");
            marker.style.left = Length.Percent(Mathf.Clamp01(c.EncumberedBulkLimit / (float)max) * 100f);
            bar.Add(fill);
            bar.Add(marker);
            box.Add(bar);
            return box;
        }

        /// <summary>An item as a colored box with its name, count and a hover description.</summary>
        public VisualElement ItemBox(InventoryItem item)
        {
            var box = UiKit.Box("item");
            box.AddToClassList("item--" + item.Item.ItemType.ToString().ToLowerInvariant());
            box.Add(UiIcons.Icon("item-icon", UiIcons.ForItem(item.Item)));
            var name = UiKit.Label(item.DisplayName, "item-name");
            name.pickingMode = PickingMode.Ignore;
            box.Add(name);
            if (item.Quantity > 1)
            {
                var count = UiKit.Label("×" + item.Quantity, "item-count");
                count.pickingMode = PickingMode.Ignore;
                box.Add(count);
            }

            _screens.Tip.Attach(box, () => Describe(item), () => item.Item?.Id);
            return box;
        }

        /// <summary>
        /// P-4 fix 26: the caption size (px) at which the name's longest word fits the box's width, so names wrap
        /// between words rather than inside one. Glyphs average about 0.56 of the font size; 9 px is the floor, and the
        /// tooltip always has the full name.
        /// </summary>
        public static int CaptionSize(string name, float width, int largest = 13, int smallest = 9)
        {
            var longest = (name ?? string.Empty).Split(' ').Select(w => w.Length).DefaultIfEmpty(0).Max();
            for (var size = largest; size > smallest; size--)
            {
                if (longest * size * 0.56f <= width)
                {
                    return size;
                }
            }

            return smallest;
        }

        /// <summary>
        /// Z-4 (R5-26): a caption that only ever wraps between words. A word wider than the box even at this size is
        /// cut short with "…" (UI Toolkit would otherwise break it mid-word); the tooltip always has the full name.
        /// </summary>
        public static string WrapByWord(string name, float width, int size)
        {
            if (string.IsNullOrEmpty(name))
            {
                return name;
            }

            var most = Mathf.Max(3, Mathf.FloorToInt(width / (size * 0.56f)));
            var words = name.Split(' ');
            for (var i = 0; i < words.Length; i++)
            {
                if (words[i].Length > most)
                {
                    words[i] = words[i].Substring(0, most - 1) + "…";
                }
            }

            return string.Join(" ", words);
        }

        private static void FitCaption(VisualElement box, float width)
        {
            var name = box.Q<Label>(className: "item-name");
            if (name != null)
            {
                var size = CaptionSize(name.text, width);
                name.style.fontSize = size;
                name.style.overflow = Overflow.Hidden;
                // Z-4 (R5-26): a word still too long at the smallest size was broken in the middle by the wrap.
                name.text = WrapByWord(name.text, width, size);
            }
        }

        /// <summary>A one-line item for lists (worn items, stash, loot).</summary>
        public VisualElement ItemRow(InventoryItem item, System.Func<ItemSource> source, System.Action onDoubleClick = null, string extra = null)
        {
            var row = UiKit.Box("item-row");
            row.AddToClassList("item--" + item.Item.ItemType.ToString().ToLowerInvariant());
            row.Add(UiIcons.Icon("item-icon", UiIcons.ForItem(item.Item)));
            row.Add(UiKit.Label(item.ToString(), "item-name"));
            if (extra != null)
            {
                row.Add(UiKit.Label(extra, "item-extra"));
            }

            _screens.Tip.Attach(row, () => Describe(item), () => item.Item?.Id);
            _screens.Drag.MakeDraggable(row, source, onDoubleClick);
            return row;
        }

        public static string Describe(InventoryItem item)
        {
            var text = Describe(item.Item, item.Quantity);
            if (item.Spell != null)
            {
                text += $"\n<b>Holds:</b> {item.Spell.Name}" + (item.UsedToday ? " (used today)" : string.Empty);
            }

            if (item.Charges > 0)
            {
                text += $"\n<b>Charges:</b> {item.Charges}";
            }

            return text;
        }

        public static string Describe(ItemData item, int quantity = 1)
        {
            var lines = new System.Collections.Generic.List<string>
            {
                $"<b>{item.Name}</b>{(quantity > 1 ? " ×" + quantity : string.Empty)}",
                $"Level {item.Level} · {(item.PriceCopper == 0 ? "free" : Purse.Format(item.PriceCopper))} · Bulk {item.Bulk}" + (item.PriceCopper > 0 ? $" · sells for {Purse.Format(Merchant.SellPrice(item))}" : string.Empty),
            };
            switch (item)
            {
                case WeaponData weapon:
                    lines.Add($"{weapon.Category} weapon · {weapon.Damage} {weapon.DamageType} · {weapon.Hands} hand{(weapon.Hands > 1 ? "s" : string.Empty)}" + (weapon.RangeFeet.HasValue ? $" · range {weapon.RangeFeet} ft" : string.Empty));
                    break;
                case ArmorData armor:
                    lines.Add($"{armor.Category} armour · AC +{armor.AcBonus}" + (armor.DexCap.HasValue ? $" · Dex cap +{armor.DexCap}" : string.Empty) + (armor.CheckPenalty != 0 ? $" · check {armor.CheckPenalty}" : string.Empty) + (armor.SpeedPenalty != 0 ? $" · Speed {armor.SpeedPenalty} ft" : string.Empty) + (armor.Strength.HasValue ? $" · Str +{armor.Strength}" : string.Empty));
                    break;
                case ShieldData shield:
                    lines.Add($"Shield · AC +{shield.AcBonus} when raised · Hardness {shield.Hardness} · HP {shield.HitPoints} (BT {shield.BreakThreshold})");
                    break;
            }

            // QA H-2 (owner): writers' markers never reach the screen.
            var description = Crpg.Game.Text.ShownText.ItemDescription(item);
            if (description != null)
            {
                lines.Add(description);
            }
            if (item.NeedsEngineSupport)
            {
                lines.Add("<i>Some of its rules aren't automated yet.</i>");
            }

            return string.Join("\n", lines);
        }
    }
}
