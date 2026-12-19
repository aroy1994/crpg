using System;
using Crpg.Game.Lore;
using Crpg.Game.Party;
using UnityEngine.UIElements;

namespace Crpg.UI.Story
{
    /// <summary>
    /// GG-E: linked terms anywhere in the UI. A label made here underlines the first mention of each open
    /// Encyclopedia page; hovering a term shows the page's short definition, clicking opens the page (with Ctrl, or
    /// the middle button, it's only added to the Encyclopedia's history, to read later).
    /// </summary>
    public static class EncyclopediaLinks
    {
        /// <summary>Opens a page (page ID, in the background). Set by the party screens.</summary>
        public static Action<string, bool> Open { get; set; }

        /// <summary>The party whose pages are open. Set by the party screens.</summary>
        public static Func<PartyState> Party { get; set; }

        private static Label _tip;

        /// <summary>
        /// Text with its terms linked. UI Toolkit's link-tag events aren't public in this Unity version, so a linked
        /// text is a wrapping row of word labels, the linked terms being their own labels with hover and click.
        /// </summary>
        public static VisualElement Label(string text, string className = null, string selfId = null)
        {
            var party = Party?.Invoke();
            var linked = party == null ? text : Encyclopedia.Link(party, text, selfId);
            if (linked == text || string.IsNullOrEmpty(linked))
            {
                var plain = new Label(text) { enableRichText = true };
                if (!string.IsNullOrEmpty(className))
                {
                    plain.AddToClassList(className);
                }

                return plain;
            }

            var row = new VisualElement();
            row.AddToClassList("linked-text");
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.Wrap;
            if (!string.IsNullOrEmpty(className))
            {
                row.AddToClassList(className);
            }

            var at = 0;
            foreach (System.Text.RegularExpressions.Match m in LinkPattern.Matches(linked))
            {
                AddPlain(row, linked.Substring(at, m.Index - at));
                row.Add(Term(m.Groups[2].Value, m.Groups[1].Value));
                at = m.Index + m.Length;
            }

            AddPlain(row, linked.Substring(at));
            return row;
        }

        private static readonly System.Text.RegularExpressions.Regex LinkPattern = new System.Text.RegularExpressions.Regex("<link=\"([^\"]+)\"><u>(.*?)</u></link>");

        private static void AddPlain(VisualElement row, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            // Words wrap one by one; a run with rich-text tags stays whole so its tags stay balanced.
            var pieces = text.Contains("<") ? new[] { text } : System.Text.RegularExpressions.Regex.Split(text, "(?<= )");
            foreach (var piece in pieces)
            {
                if (piece.Length == 0)
                {
                    continue;
                }

                var word = new Label(piece) { enableRichText = true };
                word.AddToClassList("linked-word");
                word.style.marginLeft = word.style.marginRight = 0;
                word.style.paddingLeft = word.style.paddingRight = 0;
                word.style.whiteSpace = WhiteSpace.Pre;
                row.Add(word);
            }
        }

        /// <summary>One linked term: underlined; hover for the definition, click to open.</summary>
        public static Label Term(string text, string pageId)
        {
            var term = new Label($"<u>{text}</u>") { enableRichText = true };
            term.AddToClassList("ency-link");
            term.userData = pageId;
            term.style.marginLeft = term.style.marginRight = 0;
            term.style.paddingLeft = term.style.paddingRight = 0;
            term.style.whiteSpace = WhiteSpace.Pre;
            term.RegisterCallback<PointerEnterEvent>(e =>
            {
                EncyclopediaMore.PointAt(pageId);
                ShowTip(term, pageId, e.position);
            });
            term.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                EncyclopediaMore.Leave(pageId);
                HideTip();
            });
            term.RegisterCallback<DetachFromPanelEvent>(_ => EncyclopediaMore.Leave(pageId));
            term.RegisterCallback<PointerUpEvent>(e =>
            {
                HideTip();
                Open?.Invoke(pageId, e.button == 2 || e.ctrlKey || e.commandKey);
                e.StopPropagation();
            });
            term.RegisterCallback<ClickEvent>(e => e.StopPropagation());
            return term;
        }

        /// <summary>The linked terms in an element made by <see cref="Label"/> (tests).</summary>
        public static System.Collections.Generic.IEnumerable<Label> Terms(VisualElement element) =>
            element.Query<Label>(className: "ency-link").ToList();

        /// <summary>The hover definition for a page, or null when it isn't open.</summary>
        public static string Definition(string pageId)
        {
            var party = Party?.Invoke();
            var page = party == null ? null : Encyclopedia.Find(party, pageId);
            return page == null ? null : $"<b>{page.Title}</b>\n{page.Short}";
        }

        private static void ShowTip(VisualElement near, string pageId, UnityEngine.Vector3 position)
        {
            // The document's own root, not the panel's tree, so the tip picks up the game's style sheet and font.
            var root = near;
            while (root?.parent != null && root.parent != near.panel?.visualTree)
            {
                root = root.parent;
            }

            // The More key opens the page too, as a click does.
            var text = EncyclopediaMore.WithHint(Definition(pageId), pageId);
            if (root == null || text == null)
            {
                return;
            }

            if (_tip == null || _tip.panel != near.panel)
            {
                _tip?.RemoveFromHierarchy();
                _tip = new Label { enableRichText = true, pickingMode = PickingMode.Ignore };
                _tip.AddToClassList("hover-tip");
                _tip.style.position = Position.Absolute;
                _tip.style.maxWidth = 380;
            }

            if (_tip.parent != root)
            {
                root.Add(_tip);
            }

            _tip.text = text;
            _tip.style.display = DisplayStyle.Flex;
            var local = root.WorldToLocal(position);
            _tip.style.left = UnityEngine.Mathf.Min(local.x + 16f, UnityEngine.Mathf.Max(0f, root.layout.width - 400f));
            _tip.style.top = UnityEngine.Mathf.Min(local.y + 16f, UnityEngine.Mathf.Max(0f, root.layout.height - 160f));
            _tip.BringToFront();
        }

        /// <summary>The tip's current text (tests), or null when hidden.</summary>
        public static string TipText => _tip != null && _tip.style.display == DisplayStyle.Flex ? _tip.text : null;

        /// <summary>Shows a term's hover definition as if the pointer were on it (screenshots and tests).</summary>
        public static void ShowTipFor(Label term)
        {
            if (term?.userData is string pageId)
            {
                ShowTip(term, pageId, term.worldBound.center);
            }
        }

        public static void HideTip()
        {
            if (_tip != null)
            {
                _tip.style.display = DisplayStyle.None;
            }
        }
    }
}
