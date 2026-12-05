using System;
using Crpg.Game.Inventory;
using Crpg.Game.Party;
using Crpg.UI.Common;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Party
{
    public enum DropKind
    {
        Grid,
        Slot,
        Member,
        Stash,
        Sell,
    }

    /// <summary>What an element accepts when an item is dropped on it (stored in the element's userData).</summary>
    public sealed class DropTarget
    {
        private DropTarget(DropKind kind, PartyMember member, EquipSlot slot)
        {
            Kind = kind;
            Member = member;
            Slot = slot;
        }

        public DropKind Kind { get; }

        public PartyMember Member { get; }

        public EquipSlot Slot { get; }

        /// <summary>Grid targets: cell size in pixels, to turn a drop point into a cell.</summary>
        public float CellSize { get; private set; }

        public static DropTarget Grid(PartyMember member, float cellSize) => new DropTarget(DropKind.Grid, member, default) { CellSize = cellSize };

        public static DropTarget InSlot(PartyMember member, EquipSlot slot) => new DropTarget(DropKind.Slot, member, slot);

        public static DropTarget OnMember(PartyMember member) => new DropTarget(DropKind.Member, member, default);

        public static DropTarget Stash() => new DropTarget(DropKind.Stash, null, default);

        public static DropTarget Sell() => new DropTarget(DropKind.Sell, null, default);
    }

    /// <summary>
    /// Drag and drop for items. Press on an item and move to drag a copy of it under the pointer; release over a
    /// grid, slot, portrait, the stash or a shop. A press without moving is a click (double-click equips/unequips).
    /// </summary>
    public sealed class DragDrop
    {
        private const float DragThreshold = 5f;

        private readonly PartyScreens _screens;
        private readonly VisualElement _root;
        private readonly VisualElement _ghost;
        private ItemSource _source;
        private VisualElement _pressed;
        private Vector2 _pressPosition;
        private Vector2 _grabOffset;
        private float _lastClickTime;
        private InventoryItem _lastClicked;

        public DragDrop(PartyScreens screens, VisualElement root)
        {
            _screens = screens;
            _root = root;
            _ghost = UiKit.Box("drag-ghost");
            _ghost.pickingMode = PickingMode.Ignore;
            _ghost.style.display = DisplayStyle.None;
            root.Add(_ghost);
        }

        public bool IsDragging { get; private set; }

        /// <summary>Makes an element a drag handle for an item. <paramref name="onDoubleClick"/> runs on a double-click.</summary>
        public void MakeDraggable(VisualElement element, Func<ItemSource> source, Action onDoubleClick = null)
        {
            element.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || _screens.InCombat)
                {
                    return;
                }

                _pressed = element;
                _source = source();
                _pressPosition = e.position;
                _grabOffset = element.WorldToLocal(e.position);
                element.CapturePointer(e.pointerId);
                e.StopPropagation();
            });
            element.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (_pressed != element || !element.HasPointerCapture(e.pointerId))
                {
                    return;
                }

                if (!IsDragging && Vector2.Distance(e.position, _pressPosition) > DragThreshold)
                {
                    StartGhost(element);
                }

                if (IsDragging)
                {
                    MoveGhost(e.position);
                }
            });
            element.RegisterCallback<PointerUpEvent>(e =>
            {
                if (_pressed != element)
                {
                    return;
                }

                element.ReleasePointer(e.pointerId);
                _pressed = null;
                if (IsDragging)
                {
                    EndDrag(e.position);
                }
                else if (onDoubleClick != null)
                {
                    var item = _source?.Item;
                    if (item != null && item == _lastClicked && Time.unscaledTime - _lastClickTime < 0.4f)
                    {
                        _lastClicked = null;
                        onDoubleClick();
                    }
                    else
                    {
                        _lastClicked = item;
                        _lastClickTime = Time.unscaledTime;
                    }
                }

                e.StopPropagation();
            });
        }

        /// <summary>Does what a drop of <paramref name="source"/> on <paramref name="target"/> does (also used by tests and buttons).</summary>
        public string Drop(ItemSource source, DropTarget target, Vector2 cellPoint = default)
        {
            var places = _screens.Places;
            switch (target.Kind)
            {
                case DropKind.Grid:
                    var cell = new GridPosition(Mathf.FloorToInt(cellPoint.x / target.CellSize), Mathf.FloorToInt(cellPoint.y / target.CellSize));
                    return ItemMover.ToGrid(source, target.Member.Inventory, cell, places);
                case DropKind.Slot:
                    return ItemMover.ToSlot(source, target.Member.Inventory, target.Slot, places);
                case DropKind.Member:
                    return ItemMover.ToPack(source, target.Member.Inventory, places);
                case DropKind.Stash:
                    return ItemMover.ToStash(source, places);
                case DropKind.Sell:
                    return ItemMover.Sell(source, places);
                default:
                    return null;
            }
        }

        private void StartGhost(VisualElement element)
        {
            IsDragging = true;
            _ghost.Clear();
            _ghost.style.width = element.resolvedStyle.width;
            _ghost.style.height = element.resolvedStyle.height;
            _ghost.Add(UiKit.Label(_source?.Data?.Name ?? string.Empty, "item-name"));
            _ghost.style.display = DisplayStyle.Flex;
            _ghost.BringToFront();
            _screens.Tip.Hide();
        }

        private void MoveGhost(Vector2 position)
        {
            var local = _root.WorldToLocal(position) - _grabOffset;
            _ghost.style.left = local.x;
            _ghost.style.top = local.y;
        }

        private void EndDrag(Vector2 position)
        {
            IsDragging = false;
            _ghost.style.display = DisplayStyle.None;
            var target = FindTarget(position, out var targetElement);
            if (target == null || _source == null)
            {
                return;
            }

            // Grid drops land where the item's top-left corner is, not where the pointer is.
            var topLeft = targetElement.WorldToLocal(position) - _grabOffset + new Vector2(target.CellSize / 2f, target.CellSize / 2f);
            var problem = Drop(_source, target, topLeft);
            _screens.Say(problem ?? string.Empty);
            _screens.RefreshAll();
        }

        private DropTarget FindTarget(Vector2 position, out VisualElement element)
        {
            element = _root.panel?.Pick(position);
            while (element != null)
            {
                if (element.userData is DropTarget target)
                {
                    return target;
                }

                element = element.parent;
            }

            return null;
        }
    }
}
