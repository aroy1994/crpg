using System.Linq;
using Crpg.Data;
using Crpg.Game.Party;
using Crpg.Game.Story;
using Crpg.UI.Common;
using Crpg.Unity.Characters;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crpg.UI.Story
{
    /// <summary>
    /// The journal (J, M5): Active, Completed and Failed tabs; a quest list on the left and the chosen quest's
    /// objectives and journal entries (newest first) on the right.
    /// </summary>
    public sealed class JournalView
    {
        private readonly VisualElement _body;
        private QuestStatus _tab = QuestStatus.Active;
        private bool _hintsTab;
        private string _selected;

        public JournalView(VisualElement body)
        {
            _body = body;
        }

        public QuestStatus Tab => _tab;

        /// <summary>The page's elements (tests read them).</summary>
        public VisualElement Body => _body;

        public string SelectedQuest => _selected;

        /// <summary>B-8: the Hints tab lists the tutorial hints already shown, to reread.</summary>
        public bool HintsTab => _hintsTab;

        public void ShowHints()
        {
            _hintsTab = true;
            _howToTab = false;
            _libraryTab = false;
            _peopleTab = false;
        }

        private bool _peopleTab;

        /// <summary>EE-3: the People tab: where each townsperson usually is at this hour.</summary>
        public bool PeopleTab => _peopleTab;

        public void ShowPeople()
        {
            _peopleTab = true;
            _hintsTab = false;
            _howToTab = false;
            _libraryTab = false;
        }

        private bool _libraryTab;
        private string _selectedText;

        /// <summary>Z-5: the Library tab lists every text found, to reread.</summary>
        public bool LibraryTab => _libraryTab;

        /// <summary>Z-5: the text the Library tab shows (tests read it).</summary>
        public string SelectedText => _selectedText;

        public void ShowLibrary()
        {
            _libraryTab = true;
            _hintsTab = false;
            _howToTab = false;
            _peopleTab = false;
        }

        public void SelectText(string id) => _selectedText = id;

        private bool _howToTab;

        /// <summary>V-4: the How to Play page.</summary>
        public bool HowToTab => _howToTab;

        public void ShowHowTo()
        {
            _howToTab = true;
            _hintsTab = false;
            _libraryTab = false;
            _peopleTab = false;
        }

        public void ShowTab(QuestStatus tab)
        {
            _hintsTab = false;
            _howToTab = false;
            _libraryTab = false;
            _peopleTab = false;
            _tab = tab;
            _selected = null;
        }

        public void SelectQuest(string questId) => _selected = questId;

        public void Refresh(PartyState party)
        {
            _body.Clear();
            var tabs = UiKit.Box("journal-tabs");
            foreach (var tab in new[] { QuestStatus.Active, QuestStatus.Completed, QuestStatus.Failed })
            {
                var count = party.Quests.WithStatus(tab).Count();
                var button = UiKit.Button($"{tab} ({count})", () => { ShowTab(tab); Refresh(party); }, "journal-tab");
                button.EnableInClassList("journal-tab--selected", tab == _tab && !_hintsTab && !_howToTab && !_libraryTab && !_peopleTab);
                tabs.Add(button);
            }

            // Z-5: the Library, after the quest tabs.
            var library = UiKit.Button($"Library ({party.Library.Count})", () => { ShowLibrary(); Refresh(party); }, "journal-tab");
            library.EnableInClassList("journal-tab--selected", _libraryTab);
            tabs.Add(library);

            // EE-3: People, after the Library.
            var people = Crpg.Game.Exploration.DailyLife.Known(party.Registry.OfType<ScheduleData>(), party).ToList();
            var peopleButton = UiKit.Button($"People ({people.Count})", () => { ShowPeople(); Refresh(party); }, "journal-tab");
            peopleButton.EnableInClassList("journal-tab--selected", _peopleTab);
            tabs.Add(peopleButton);

            var seen = Crpg.Unity.Settings.OptionsService.Hints.Seen();
            var hints = UiKit.Button($"Hints ({seen.Count})", () => { ShowHints(); Refresh(party); }, "journal-tab");
            hints.EnableInClassList("journal-tab--selected", _hintsTab);
            tabs.Add(hints);
            var howTo = UiKit.Button("How to Play", () => { ShowHowTo(); Refresh(party); }, "journal-tab");
            howTo.EnableInClassList("journal-tab--selected", _howToTab);
            tabs.Add(howTo);
            _body.Add(tabs);
            if (_peopleTab)
            {
                _body.Add(PeoplePage(people, party));
                return;
            }

            if (_libraryTab)
            {
                _selectedText = LibraryPage.Build(_body, party, _selectedText, id => { _selectedText = id; Refresh(party); });
                return;
            }

            if (_howToTab)
            {
                var scroll = new ScrollView();
                scroll.AddToClassList("journal-detail");
                foreach (var (title, text) in HowToPlay.Sections())
                {
                    scroll.Add(UiKit.Label(title, "journal-title"));
                    scroll.Add(UiKit.Label(text, "journal-entry"));
                }

                _body.Add(scroll);
                return;
            }

            if (_hintsTab)
            {
                var page = UiKit.Box("journal-detail");
                if (seen.Count == 0)
                {
                    page.Add(UiKit.Label("Hints appear here once they've popped up.", "journal-empty"));
                }

                foreach (var hint in seen)
                {
                    page.Add(UiKit.Label(hint.Name, "journal-title"));
                    page.Add(UiKit.Label(hint.Text, "journal-entry"));
                }

                _body.Add(page);
                return;
            }

            var columns = UiKit.Box("journal-columns");
            var list = UiKit.Box("journal-list");
            var detail = UiKit.Box("journal-detail");
            columns.Add(list);
            columns.Add(detail);
            _body.Add(columns);

            // Newest activity first.
            var quests = party.Quests.WithStatus(_tab)
                .OrderByDescending(q => q.Entries.Count == 0 ? 0 : q.Entries.Max(e => e.GameSeconds))
                .ThenBy(q => q.QuestId)
                .ToList();
            if (quests.Count == 0)
            {
                list.Add(UiKit.Label(_tab == QuestStatus.Active ? "No quests yet." : "Nothing here yet.", "journal-empty"));
                return;
            }

            if (_selected == null || quests.All(q => q.QuestId != _selected))
            {
                _selected = quests[0].QuestId;
            }

            foreach (var progress in quests)
            {
                var data = party.Registry.Get<QuestData>(progress.QuestId);
                var id = progress.QuestId;
                var row = UiKit.Button(data.Name, () => { _selected = id; Refresh(party); }, "journal-quest");
                row.EnableInClassList("journal-quest--selected", id == _selected);
                list.Add(row);
            }

            ShowDetail(party, detail, _selected);
        }

        private void ShowDetail(PartyState party, VisualElement detail, string questId)
        {
            var data = party.Registry.Get<QuestData>(questId);
            var progress = party.Quests.Progress(questId);
            detail.Add(UiKit.Label(data.Name, "journal-title"));
            if (!string.IsNullOrEmpty(data.Giver))
            {
                // V-2: the giver's painted portrait beside their name, when they have one.
                var giver = UiKit.Box("journal-giver-row");
                var face = PortraitLibrary.ForSpeaker(data.Giver, party.Registry);
                if (face != null)
                {
                    var image = new Image { image = face, scaleMode = ScaleMode.ScaleAndCrop };
                    image.AddToClassList("journal-giver-portrait");
                    giver.Add(image);
                }

                giver.Add(UiKit.Label($"From {data.Giver}", "journal-giver"));
                detail.Add(giver);
            }

            if (progress.Status == QuestStatus.Active)
            {
                // BB-6: follow this quest on the map (M), the compass and the edge marker.
                var followed = QuestTracker.Current(party.Quests, party.Registry)?.Quest.Id == questId;
                var follow = UiKit.Button(followed ? "◆ Following on the map" : "Follow on the map", () =>
                {
                    party.Quests.Track(questId);
                    Refresh(party);
                }, "journal-follow");
                follow.SetEnabled(!followed);
                detail.Add(follow);

                detail.Add(UiKit.Section("Objectives"));
                foreach (var (objective, done) in party.Quests.Objectives(questId))
                {
                    var text = (done ? "✓ " : "○ ") + objective.Text + (objective.Optional ? " (optional)" : string.Empty);
                    var line = UiKit.Label(text, "journal-objective");
                    line.EnableInClassList("journal-objective--done", done);
                    detail.Add(line);

                    // Z-1 (D1): where to go for it. Done objectives don't need the directions any more.
                    if (!done && !string.IsNullOrWhiteSpace(objective.Where))
                    {
                        detail.Add(UiKit.Label(objective.Where, "journal-where"));
                    }
                }
            }

            detail.Add(UiKit.Section("Journal"));
            foreach (var entry in progress.Entries.AsEnumerable().Reverse())
            {
                detail.Add(UiKit.Label($"Day {entry.GameSeconds / 86400 + 1}: {entry.Text}", "journal-entry"));
            }
        }

        /// <summary>EE-3: one line a person: where they usually are at this hour (rain sends some in).</summary>
        private static VisualElement PeoplePage(System.Collections.Generic.List<ScheduleData> people, PartyState party)
        {
            var scroll = new ScrollView();
            scroll.AddToClassList("journal-detail");
            if (people.Count == 0)
            {
                scroll.Add(UiKit.Label("Nobody you know yet.", "journal-empty"));
                return scroll;
            }

            var weather = Object.FindAnyObjectByType<Crpg.Unity.World.WeatherDirector>();
            var raining = weather != null && weather.Showing == Crpg.Game.World.WeatherKind.Rain;
            scroll.Add(UiKit.Label("Where people usually are at this hour", "journal-title"));
            foreach (var schedule in people)
            {
                var step = Crpg.Game.Exploration.DailyLife.Now(schedule, party.Clock.Minutes, raining, f => party.Flags.GetBool(f));
                scroll.Add(UiKit.Label(Crpg.Game.Exploration.DailyLife.JournalLine(schedule.Name, step), "journal-entry", "journal-person"));
            }

            return scroll;
        }
    }
}
