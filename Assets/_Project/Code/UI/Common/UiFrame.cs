using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Crpg.UI.Common
{
    /// <summary>
    /// QB-8: the one look every screen shares. A screen marks its outer panel with a frame kind and its titles with the
    /// title class; crpg.uss (the "QB-8" section) decides what each looks like, so the skin stays in one place and a
    /// new screen gets the house look by calling <see cref="Apply"/>. The painted pieces are made by
    /// Tools/UI/build-ui-art.mjs.
    /// </summary>
    public static class UiFrame
    {
        /// <summary>Every framed panel has this class, whatever its kind.</summary>
        public const string Frame = "crpg-frame";

        /// <summary>Dark wood in a brass frame: the main windows, menus and the dialogue box.</summary>
        public const string Wood = "crpg-frame--wood";

        /// <summary>Parchment in a dark wood frame: the map, books, letters and the ending.</summary>
        public const string Parchment = "crpg-frame--parchment";

        /// <summary>Darker wood with a thin iron and brass edge: HUD strips, cards and first-time tips.</summary>
        public const string Dark = "crpg-frame--dark";

        /// <summary>The hover box: near-black with a fine brass edge.</summary>
        public const string Tip = "crpg-frame--tip";

        /// <summary>A title in the title serif (Cinzel), in the brass-gold title colour.</summary>
        public const string Title = "crpg-title";

        /// <summary>A header strip under a title: dark wood with a brass rule.</summary>
        public const string Header = "crpg-header";

        /// <summary>A thin brass rule between sections.</summary>
        public const string Rule = "crpg-rule";

        public static readonly IReadOnlyList<string> Kinds = new[] { Wood, Parchment, Dark, Tip };

        /// <summary>Gives <paramref name="element"/> the shared frame of <paramref name="kind"/> (one of <see cref="Kinds"/>).</summary>
        public static T Apply<T>(T element, string kind) where T : VisualElement
        {
            element.AddToClassList(Frame);
            foreach (var other in Kinds)
            {
                element.EnableInClassList(other, other == kind);
            }

            return element;
        }

        /// <summary>Marks a label as a title (adds the class; the label keeps its own classes for size and place).</summary>
        public static T AsTitle<T>(T label) where T : VisualElement
        {
            label.AddToClassList(Title);
            return label;
        }

        /// <summary>Marks an element as a header strip.</summary>
        public static T AsHeader<T>(T element) where T : VisualElement
        {
            element.AddToClassList(Header);
            return element;
        }

        /// <summary>A thin brass rule.</summary>
        public static VisualElement NewRule()
        {
            var rule = new VisualElement { pickingMode = PickingMode.Ignore };
            rule.AddToClassList(Rule);
            return rule;
        }

        /// <summary>
        /// Every screen in QB-8's list and the frame it wears (tests check each screen's code applies it, and that the
        /// stylesheet paints every kind).
        /// </summary>
        public static readonly IReadOnlyList<(string screen, string kind)> Screens = new[]
        {
            ("main menu", Wood),
            ("character creation", Dark),
            ("character sheet", Wood),
            ("inventory", Wood),
            ("journal", Wood),
            ("map", Parchment),
            ("dialogue", Wood),
            ("combat HUD", Dark),
            ("options", Wood),
            ("loading screen", Dark),
            ("controls", Wood),
            ("first-time tips", Dark),
            ("tooltips", Tip),
            ("saves", Wood),
            ("game menu", Wood),
            ("books and letters", Parchment),
            ("end", Wood),
            ("travel", Dark),
            ("exploration HUD", Dark),
        };
    }

    /// <summary>
    /// QB-8: a hover text split the Encyclopedia's way: a header line (the name, set in the title serif) over the rules
    /// text. Tips are written as "&lt;b&gt;Name&lt;/b&gt; (details)\nRules text"; a first line that starts in bold is the header.
    /// </summary>
    public static class TipFormat
    {
        public static (string header, string body) Split(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return (null, null);
            }

            var trimmed = text.TrimStart();
            if (!trimmed.StartsWith("<b>", System.StringComparison.Ordinal))
            {
                return (null, text);
            }

            var newline = trimmed.IndexOf('\n');
            var first = newline < 0 ? trimmed : trimmed.Substring(0, newline);
            var rest = newline < 0 ? null : trimmed.Substring(newline + 1);

            // The title font sets the header apart already: bold markup on it would only thicken Cinzel.
            var header = first.Replace("<b>", string.Empty).Replace("</b>", string.Empty).Trim();
            return (header, string.IsNullOrWhiteSpace(rest) ? null : rest);
        }
    }

    /// <summary>
    /// QB-8: the hover box, built one way everywhere (HoverTip, the Encyclopedia's underlined words): a header in the
    /// title serif, a brass rule, then the rules text, inside the tip frame. A text without a bold first line shows the
    /// body alone.
    /// </summary>
    public static class TipBox
    {
        public const string BoxClass = "hover-tip";
        public const string HeaderClass = "tip-header";
        public const string RuleClass = "tip-rule";
        public const string BodyClass = "tip-body";

        public static VisualElement Create()
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.AddToClassList(BoxClass);
            UiFrame.Apply(box, UiFrame.Tip);
            var header = new Label { enableRichText = true, pickingMode = PickingMode.Ignore };
            header.AddToClassList(HeaderClass);
            UiFrame.AsTitle(header);
            var rule = UiFrame.NewRule();
            rule.AddToClassList(RuleClass);
            var body = new Label { enableRichText = true, pickingMode = PickingMode.Ignore };
            body.AddToClassList(BodyClass);
            box.Add(header);
            box.Add(rule);
            box.Add(body);
            return box;
        }

        /// <summary>Puts <paramref name="text"/> in the box, split into header and body (see <see cref="TipFormat"/>).</summary>
        public static void Fill(VisualElement box, string text)
        {
            var (header, body) = TipFormat.Split(text);
            var headerLabel = box.Q<Label>(className: HeaderClass);
            var bodyLabel = box.Q<Label>(className: BodyClass);
            var rule = box.Q(className: RuleClass);
            headerLabel.text = header ?? string.Empty;
            bodyLabel.text = body ?? string.Empty;
            headerLabel.style.display = header == null ? DisplayStyle.None : DisplayStyle.Flex;
            rule.style.display = header == null || body == null ? DisplayStyle.None : DisplayStyle.Flex;
            bodyLabel.style.display = body == null ? DisplayStyle.None : DisplayStyle.Flex;
            box.userData = text;
        }

        /// <summary>The whole text last put in the box (tests and callers that compare texts).</summary>
        public static string TextOf(VisualElement box) => box?.userData as string;
    }
}
