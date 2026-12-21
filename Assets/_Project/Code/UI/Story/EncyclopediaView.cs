using System.Collections.Generic;
using System.Linq;
using Crpg.Game.Lore;
using Crpg.Game.Party;
using Crpg.UI.Common;
using UnityEngine.UIElements;

namespace Crpg.UI.Story
{
    /// <summary>
    /// GG-E: the Encyclopedia tab of the Journal: a search box, categories down the side, a list, the page, and
    /// Back and Forward. Opens on "Recently found". Pages link to each other.
    /// </summary>
    public sealed class EncyclopediaView
    {
        public const string RecentlyFound = "Recently found";

        private readonly List<string> _history = new List<string>();
        private int _at = -1;
        private string _category = RecentlyFound;
        private string _query = string.Empty;

        /// <summary>The page shown (null: none yet).</summary>
        public string Current => _at >= 0 && _at < _history.Count ? _history[_at] : null;

        public string Category => _category;

        public string Query => _query;

        /// <summary>Opens a page (as a link click does). In the background it's only added to the history.</summary>
        public void Go(string pageId, bool background = false)
        {
            if (background)
            {
                _history.Add(pageId);
                return;
            }

            if (_at < _history.Count - 1)
            {
                _history.RemoveRange(_at + 1, _history.Count - _at - 1);
            }

            _history.Add(pageId);
            _at = _history.Count - 1;
        }

        public bool CanGoBack => _at > 0;

        public bool CanGoForward => _at < _history.Count - 1;

        public void Back() => _at = System.Math.Max(0, _at - 1);

        public void Forward() => _at = System.Math.Min(_history.Count - 1, _at + 1);

        public void Search(string query) => _query = query ?? string.Empty;

        public void ShowCategory(string category)
        {
            _category = category;
            _query = string.Empty;
        }

        /// <summary>The pages the middle list shows now.</summary>
        public IReadOnlyList<EncyclopediaPage> Listed(PartyState party)
        {
            if (!string.IsNullOrWhiteSpace(_query))
            {
                return Encyclopedia.Search(party, _query).Take(200).ToList();
            }

            if (_category == RecentlyFound)
            {
                return party.Lore.RecentlyFound.Select(id => Encyclopedia.Find(party, id)).Where(p => p != null).GroupBy(p => p.Id).Select(g => g.First()).Take(60).ToList(); // a merged page's alias and its target show once
            }

            return Encyclopedia.Open(party).Where(p => p.Category == _category).OrderBy(p => p.Title, System.StringComparer.OrdinalIgnoreCase).ToList();
        }

        public void Build(VisualElement body, PartyState party, System.Action refresh)
        {
            Encyclopedia.Notice(party);
            var top = UiKit.Box("ency-top");
            top.style.flexDirection = FlexDirection.Row;
            var search = new TextField { value = _query };
            search.AddToClassList("ency-search");
            search.style.flexGrow = 1;
            search.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == UnityEngine.KeyCode.Return || e.keyCode == UnityEngine.KeyCode.KeypadEnter)
                {
                    Search(search.value);
                    refresh();
                }
            });
            top.Add(UiKit.Label("Search", "muted"));
            top.Add(search);
            top.Add(UiKit.Button("Find", () => { Search(search.value); refresh(); }));
            var back = UiKit.Button("◀ Back", () => { Back(); refresh(); });
            back.SetEnabled(CanGoBack);
            var forward = UiKit.Button("Forward ▶", () => { Forward(); refresh(); });
            forward.SetEnabled(CanGoForward);
            top.Add(back);
            top.Add(forward);
            body.Add(top);

            var columns = UiKit.Box("journal-columns");
            var side = new ScrollView();
            side.AddToClassList("journal-list");
            side.style.maxWidth = 190;
            var open = Encyclopedia.Open(party).ToList();
            foreach (var category in new[] { RecentlyFound }.Concat(Encyclopedia.Categories))
            {
                var count = category == RecentlyFound ? party.Lore.UnreadCount : open.Count(p => p.Category == category);
                if (category != RecentlyFound && count == 0)
                {
                    continue;
                }

                var label = category == RecentlyFound ? (count > 0 ? $"{category} ({count} new)" : category) : $"{category} ({count})";
                var c = category;
                var button = UiKit.Button(label, () => { ShowCategory(c); refresh(); }, "journal-tab");
                button.EnableInClassList("journal-tab--selected", string.IsNullOrWhiteSpace(_query) && c == _category);
                side.Add(button);
            }

            var list = new ScrollView();
            list.AddToClassList("journal-list");
            var listed = Listed(party);
            if (listed.Count == 0)
            {
                list.Add(UiKit.Label(string.IsNullOrWhiteSpace(_query) ? "Nothing here yet." : "Nothing found.", "journal-empty"));
            }

            foreach (var page in listed)
            {
                var p = page;
                var dot = party.Lore.IsUnread(p.Id) ? "• " : string.Empty;
                var button = UiKit.Button(dot + p.Title, () => { Go(p.Id); refresh(); }, "journal-quest");
                button.EnableInClassList("journal-quest--selected", p.Id == Current);
                list.Add(button);
            }

            var detail = new ScrollView();
            detail.AddToClassList("journal-detail");
            var shown = Current == null ? null : Encyclopedia.Find(party, Current);
            if (shown == null)
            {
                detail.Add(UiKit.Label("Choose a page, or search. Underlined words anywhere in the game open their page here.", "journal-empty"));
            }
            else
            {
                party.Lore.MarkRead(shown.Id);
                detail.Add(UiKit.Label(shown.Title, "journal-title"));
                detail.Add(UiKit.Label(shown.Category, "muted"));
                foreach (var paragraph in shown.Text.Split(new[] { "\n\n" }, System.StringSplitOptions.RemoveEmptyEntries))
                {
                    detail.Add(EncyclopediaLinks.Label(paragraph, "journal-entry", shown.Id));
                }

                // PT-3 (playtest #8): the How to play page ends with every control, read from the live key bindings.
                if (shown.Id == HowToPlay.EncyclopediaPageId)
                {
                    foreach (var paragraph in HowToPlay.ControlsText().Split(new[] { "\n\n" }, System.StringSplitOptions.RemoveEmptyEntries))
                    {
                        detail.Add(UiKit.Label(paragraph, "journal-entry"));
                    }
                }
            }

            columns.Add(side);
            columns.Add(list);
            columns.Add(detail);
            body.Add(columns);
        }
    }
}
