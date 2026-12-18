using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.UI.Common;
using UnityEngine.UIElements;

namespace Crpg.UI.Story
{
    /// <summary>
    /// Z-5: the Journal's Library tab. On the left, every text found under four headings (Books, Letters,
    /// Inscriptions, Notices); on the right, the chosen text to reread. Elder script nobody has rendered shows only
    /// what it looks like.
    /// </summary>
    public static class LibraryPage
    {
        /// <summary>Fills <paramref name="body"/> and returns the ID of the text shown (the chosen one, or the first found).</summary>
        public static string Build(VisualElement body, PartyState party, string selected, System.Action<string> onSelect)
        {
            var columns = UiKit.Box("journal-columns");
            var list = new ScrollView();
            list.AddToClassList("journal-list");
            var detail = new ScrollView();
            detail.AddToClassList("journal-detail");
            columns.Add(list);
            columns.Add(detail);
            body.Add(columns);

            var library = party.Library;
            var sections = LibraryCategories.All.Select(c => (Category: c, Entries: library.Section(c))).ToList();
            var all = sections.SelectMany(s => s.Entries).ToList();
            if (selected == null || all.All(e => e.Id != selected))
            {
                selected = all.FirstOrDefault()?.Id;
            }

            foreach (var (category, entries) in sections)
            {
                list.Add(UiKit.Label($"{LibraryCategories.Heading(category)} ({entries.Count})", "section-title", "library-section"));
                if (entries.Count == 0)
                {
                    list.Add(UiKit.Label("None found yet.", "journal-empty"));
                }

                foreach (var entry in entries)
                {
                    var id = entry.Id;
                    var row = UiKit.Button(entry.Name, () => onSelect(id), "journal-quest", "library-row");
                    row.EnableInClassList("journal-quest--selected", id == selected);
                    list.Add(row);
                }
            }

            if (selected == null)
            {
                detail.Add(UiKit.Label("Books, letters, notices and inscriptions you read are kept here.", "journal-empty"));
                return null;
            }

            ShowText(detail, all.First(e => e.Id == selected));
            return selected;
        }

        private static void ShowText(VisualElement detail, LibraryEntry entry)
        {
            detail.Add(UiKit.Label(entry.Name, "journal-title"));
            var facts = string.Join(" · ", new[]
            {
                string.IsNullOrEmpty(entry.Place) ? null : "Found: " + entry.Place,
                string.IsNullOrEmpty(entry.WrittenBy) ? null : "Written by: " + entry.WrittenBy,
            }.Where(f => f != null));
            if (facts.Length > 0)
            {
                detail.Add(UiKit.Label(facts, "journal-giver"));
            }

            if (!string.IsNullOrEmpty(entry.Description))
            {
                detail.Add(UiKit.Label(entry.Description, "library-look"));
            }

            if (entry.Unread)
            {
                detail.Add(UiKit.Label(Library.UnreadText, "journal-empty"));
                return;
            }

            foreach (var paragraph in entry.Text.Replace("\r", string.Empty).Split("\n\n"))
            {
                detail.Add(EncyclopediaLinks.Label(paragraph.Trim(), "library-text"));
            }

            if (!string.IsNullOrEmpty(entry.Note))
            {
                detail.Add(UiKit.Label(entry.Note, "library-note"));
            }

            if (!string.IsNullOrEmpty(entry.RewardText))
            {
                detail.Add(UiKit.Label("Learned: " + entry.RewardText, "library-reward"));
            }
        }
    }
}
