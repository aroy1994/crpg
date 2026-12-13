using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Modifiers;
using Crpg.Rules.Statistics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Common
{
    /// <summary>Small builders for UI Toolkit elements, so screens read as layout rather than plumbing. Styles live in crpg.uss.</summary>
    public static class UiKit
    {
        public static Label Label(string text, params string[] classes)
        {
            var label = new Label(text);
            foreach (var c in classes)
            {
                label.AddToClassList(c);
            }

            return label;
        }

        public static Button Button(string text, Action onClick, params string[] classes)
        {
            // U-6: every button clicks (silent until the cue has a clip).
            var button = new Button(() =>
            {
                Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.UiClick);
                onClick?.Invoke();
            }) { text = text };
            button.AddToClassList("crpg-button");
            foreach (var c in classes)
            {
                button.AddToClassList(c);
            }

            return button;
        }

        public static VisualElement Row(params VisualElement[] children)
        {
            var row = new VisualElement();
            row.AddToClassList("row");
            foreach (var child in children)
            {
                row.Add(child);
            }

            return row;
        }

        public static VisualElement Box(string className)
        {
            var box = new VisualElement();
            box.AddToClassList(className);
            return box;
        }

        public static Label Section(string title) => Label(title, "section-title");

        /// <summary>A selectable card: title, one line of facts, and the description shown on hover.</summary>
        public static Button Option(string title, string facts, string description, bool selected, Action onClick, HoverTip tip)
        {
            var button = new Button(onClick);
            button.AddToClassList("option");
            button.EnableInClassList("option--selected", selected);
            // P-3 fix 16: a chosen card says so in words too, not only in colour.
            button.Add(Label(selected ? "✓ " + title : title, "option-title"));
            if (!string.IsNullOrEmpty(facts))
            {
                button.Add(Label(facts, "option-facts"));
            }

            tip?.Attach(button, () => description);
            return button;
        }

        /// <summary>A small square showing a color, outlined when chosen.</summary>
        public static Button Swatch(string hex, bool selected, Action onClick)
        {
            var swatch = new Button(onClick);
            swatch.AddToClassList("swatch");
            swatch.EnableInClassList("swatch--selected", selected);
            swatch.style.backgroundColor = ColorUtility.TryParseHtmlString(hex, out var color) ? color : Color.grey;
            return swatch;
        }

        public static string Signed(int value) => value >= 0 ? "+" + value : value.ToString();

        public static string AttributeName(CoreAttribute attribute) => attribute.ToString();

        public static string AttributeShort(CoreAttribute attribute) => attribute.ToString().Substring(0, 3);

        /// <summary>"+7" with the breakdown ("+4 Strength, +3 trained…") for hover.</summary>
        public static string Breakdown(string title, StatisticValue value, bool asDc = false)
        {
            var lines = new List<string> { $"<b>{title}</b>: {(asDc ? value.Dc.ToString() : Signed(value.Modifier))}" };
            if (asDc)
            {
                lines.Add($"  10 base");
            }

            lines.AddRange(Lines(value.Breakdown));
            return string.Join("\n", lines);
        }

        public static IEnumerable<string> Lines(ModifierBreakdown breakdown)
        {
            foreach (var entry in breakdown.Entries)
            {
                var m = entry.Modifier;
                var note = entry.Applied ? string.Empty : " (doesn't stack)";
                var type = m.Type == ModifierType.Untyped ? string.Empty : $" {m.Type.ToString().ToLowerInvariant()}";
                yield return $"  {Signed(m.Value)}{type} {m.Source}{note}";
            }
        }
    }

    /// <summary>Display names for content IDs, skills and Lore.</summary>
    public static class Names
    {
        public static string Of(ContentRegistry registry, string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return "—";
            }

            if (registry.TryGet<ContentItem>(id, out var item))
            {
                return item.Name;
            }

            var statistic = StandardStatistics.All.FirstOrDefault(s => s.Id == id);
            if (statistic != null)
            {
                return statistic.DisplayName;
            }

            const string lore = "skill.lore.";
            if (id.StartsWith(lore, StringComparison.Ordinal))
            {
                return Title(id.Substring(lore.Length).Replace('-', ' ')) + " Lore";
            }

            var dot = id.IndexOf('.');
            return Title((dot >= 0 ? id.Substring(dot + 1) : id).Replace('-', ' '));
        }

        public static string Title(string text) =>
            string.Join(" ", text.Split(' ').Where(w => w.Length > 0).Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)));
    }

    /// <summary>
    /// The hover box for descriptions and number breakdowns. Runtime UI Toolkit has no built-in tooltips, so this
    /// follows the pointer inside the screen's root.
    /// </summary>
    public sealed class HoverTip
    {
        private readonly VisualElement _root;
        private readonly Label _label;

        public HoverTip(VisualElement root)
        {
            _root = root;
            _label = new Label { enableRichText = true, pickingMode = PickingMode.Ignore };
            _label.AddToClassList("hover-tip");
            _label.style.display = DisplayStyle.None;
            root.Add(_label);
        }

        /// <summary>
        /// P-3 fix 19: the tip sits beside the hovered card (right of it, or left when there's no room) and stays put,
        /// instead of following the pointer. Off by default: other screens keep the pointer-following tip.
        /// </summary>
        public bool BesideElement { get; set; }

        public void Attach(VisualElement element, Func<string> text)
        {
            element.RegisterCallback<PointerEnterEvent>(e =>
            {
                Show(text(), e.position);
                if (BesideElement)
                {
                    PlaceBeside(element);
                }
            });
            element.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!BesideElement)
                {
                    Move(e.position);
                }
            });
            element.RegisterCallback<PointerLeaveEvent>(_ => Hide());
        }

        private void PlaceBeside(VisualElement element)
        {
            var box = _root.WorldToLocal(element.worldBound);
            var width = _root.layout.width;
            var height = _root.layout.height;
            var x = box.xMax + 10f;
            if (!float.IsNaN(width) && x + 420f > width)
            {
                x = Mathf.Max(0f, box.xMin - 430f);
            }

            var y = box.yMin;
            if (!float.IsNaN(height) && y + 220f > height)
            {
                y = Mathf.Max(0f, height - 230f);
            }

            _label.style.left = x;
            _label.style.top = y;
        }

        public void Hide() => _label.style.display = DisplayStyle.None;

        private void Show(string text, Vector2 position)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                Hide();
                return;
            }

            _label.text = text;
            _label.style.display = DisplayStyle.Flex;
            _label.BringToFront();
            Move(position);
        }

        private void Move(Vector2 position)
        {
            var local = _root.WorldToLocal(position);
            var width = _root.layout.width;
            var height = _root.layout.height;
            var x = local.x + 18f;
            var y = local.y + 18f;
            if (!float.IsNaN(width) && x + 420f > width)
            {
                x = Mathf.Max(0f, local.x - 430f);
            }

            if (!float.IsNaN(height) && y + 220f > height)
            {
                y = Mathf.Max(0f, local.y - 230f);
            }

            _label.style.left = x;
            _label.style.top = y;
        }
    }
}
