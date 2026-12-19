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
            var button = new Button { text = text };
            ActOnPress(button, () =>
            {
                Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.UiClick);
                onClick?.Invoke();
            });
            // BB-3: a quiet tick as the pointer comes onto a button that can be pressed.
            button.RegisterCallback<PointerEnterEvent>(_ =>
            {
                if (button.enabledInHierarchy)
                {
                    Crpg.Unity.Audio.AudioDirector.Play(Crpg.Game.Audio.AudioIds.UiHover);
                }
            });
            button.AddToClassList("crpg-button");
            foreach (var c in classes)
            {
                button.AddToClassList(c);
            }

            return button;
        }

        /// <summary>
        /// Z-1 (R5-1): the button acts on the press itself, not on the release. UI Toolkit's own click needs the press
        /// and the release to land on the same live button, so a button that is rebuilt between the two (a HUD that
        /// redraws, a text box giving up focus) or a press that arrives with no pointer movement before it (touchpads,
        /// tablets, remote tools) could lose the first click. Keyboard and gamepad "submit" still go through clicked.
        /// </summary>
        public static void ActOnPress(Button button, Action act)
        {
            var pressHandled = false;
            button.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || !button.enabledInHierarchy)
                {
                    return;
                }

                pressHandled = true;
                Crpg.Unity.Interface.UiPointer.PressTaken();
                act?.Invoke();
            }, TrickleDown.TrickleDown);
            button.clicked += () =>
            {
                // The release of a press that already acted: nothing more to do.
                if (pressHandled)
                {
                    pressHandled = false;
                    return;
                }

                act?.Invoke();
            };

            // The press is over once the button is let go (or the pointer is taken away): forget it after the click
            // had its turn, so a later keyboard submit is never swallowed.
            void Forget() => button.schedule.Execute(() => pressHandled = false);
            button.RegisterCallback<PointerUpEvent>(_ => Forget(), TrickleDown.TrickleDown);
            button.RegisterCallback<PointerCaptureOutEvent>(_ => Forget());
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
            var button = new Button();
            ActOnPress(button, onClick);
            button.AddToClassList("option");
            button.EnableInClassList("option--selected", selected);
            // P-3 fix 16: a chosen card says so in words too, not only in colour.
            button.Add(Label(selected ? "✓ " + title : title, "option-title"));
            if (!string.IsNullOrEmpty(facts))
            {
                button.Add(Label(facts, "option-facts"));
            }

            // QB-8: the card's name heads its hover box, as in the Encyclopedia.
            tip?.Attach(button, () => string.IsNullOrWhiteSpace(description) ? description : $"<b>{title}</b>\n{description}");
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

        // QB-8: a framed box with a header and the rules text (TipBox), not a single label.
        private readonly VisualElement _label;

        public HoverTip(VisualElement root)
        {
            _root = root;
            _label = TipBox.Create();
            _label.style.display = DisplayStyle.None;
            root.Add(_label);
        }

        /// <summary>The box itself (tests read its header and body).</summary>
        public VisualElement Box => _label;

        /// <summary>The text on show, or null when hidden.</summary>
        public string Text => _label.style.display == DisplayStyle.Flex ? TipBox.TextOf(_label) : null;

        /// <summary>Shows <paramref name="text"/> at a point in the root's space (screenshots and tests).</summary>
        public void ShowAt(string text, Vector2 worldPosition) => Show(text, worldPosition);

        /// <summary>
        /// P-3 fix 19: the tip sits beside the hovered card (right of it, or left when there's no room) and stays put,
        /// instead of following the pointer. Off by default: other screens keep the pointer-following tip.
        /// </summary>
        public bool BesideElement { get; set; }

        public void Attach(VisualElement element, Func<string> text) => Attach(element, text, null);

        /// <summary>
        /// A hover box for a content item (<paramref name="contentId"/> gives its ID, or a page ID): when the party has
        /// its Encyclopedia page open, the box says "More (F1)" and the More key opens the page while it's up.
        /// </summary>
        public void Attach(VisualElement element, Func<string> text, Func<string> contentId)
        {
            string page = null;
            element.RegisterCallback<PointerEnterEvent>(e =>
            {
                page = contentId == null ? null : Crpg.UI.Story.EncyclopediaMore.PageFor(contentId());
                Crpg.UI.Story.EncyclopediaMore.PointAt(page);
                Show(Crpg.UI.Story.EncyclopediaMore.WithHint(text(), page), e.position);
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
            element.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                Crpg.UI.Story.EncyclopediaMore.Leave(page);
                Hide();
            });

            // A screen closed under the pointer: the key mustn't open a page for a box that's gone.
            element.RegisterCallback<DetachFromPanelEvent>(_ => Crpg.UI.Story.EncyclopediaMore.Leave(page));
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

            TipBox.Fill(_label, text);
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
