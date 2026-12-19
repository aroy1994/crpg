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
            _errandsTab = false;
            _hintsTab = true;
            _howToTab = false;
            _libraryTab = false;
            _peopleTab = false;
            _encyclopediaTab = false;
        }

        private bool _peopleTab;

        private bool _encyclopediaTab;

        /// <summary>GG-E: the Encyclopedia.</summary>
        public EncyclopediaView Encyclopedia { get; } = new EncyclopediaView();

        public bool EncyclopediaTab => _encyclopediaTab;

        /// <summary>Opens the Encyclopedia tab, on a page when one is named.</summary>
        public void ShowEncyclopedia(string pageId = null, bool background = false)
        {
            _errandsTab = false;
            _hintsTab = false;
            _howToTab = false;
            _libraryTab = false;
            _peopleTab = false;
            _encyclopediaTab = true;
            if (!string.IsNullOrEmpty(pageId))
            {
                Encyclopedia.Go(pageId, background);
            }
        }

        /// <summary>EE-3: the People tab: where each townsperson usually is at this hour.</summary>
        public bool PeopleTab => _peopleTab;

        public void ShowPeople()
        {
            _errandsTab = false;
            _peopleTab = true;
            _encyclopediaTab = false;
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
            _errandsTab = false;
            _libraryTab = true;
            _hintsTab = false;
            _howToTab = false;
            _peopleTab = false;
            _encyclopediaTab = false;
        }

        public void SelectText(string id) => _selectedText = id;

        private bool _howToTab;

        /// <summary>V-4: the How to Play page.</summary>
        public bool HowToTab => _howToTab;

        public void ShowHowTo()
        {
            _errandsTab = false;
            _howToTab = true;
            _hintsTab = false;
            _libraryTab = false;
            _peopleTab = false;
            _encyclopediaTab = false;
        }

        private bool _errandsTab;

        /// <summary>FF-3: townsfolk's small favours, listed apart from quests (active first, then done).</summary>
        public bool ErrandsTab => _errandsTab;

        public void ShowErrands()
        {
            ShowTab(QuestStatus.Active);
            _errandsTab = true;
        }

        private static bool IsErrand(PartyState party, string questId) =>
            party.Registry.TryGet<QuestData>(questId, out var quest) && quest.Category == QuestData.Errand;

        public void ShowTab(QuestStatus tab)
        {
            _errandsTab = false;
            _hintsTab = false;
            _howToTab = false;
            _libraryTab = false;
            _peopleTab = false;
            _encyclopediaTab = false;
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
                var count = party.Quests.WithStatus(tab).Count(q => !IsErrand(party, q.QuestId));
                var button = UiKit.Button($"{tab} ({count})", () => { ShowTab(tab); Refresh(party); }, "journal-tab");
                button.EnableInClassList("journal-tab--selected", tab == _tab && !_hintsTab && !_howToTab && !_libraryTab && !_peopleTab && !_errandsTab && !_encyclopediaTab);
                tabs.Add(UiIcons.Beside(button, tab == QuestStatus.Active ? "quests" : tab == QuestStatus.Completed ? "completed" : "failed"));
            }

            var errandCount = party.Quests.WithStatus(QuestStatus.Active).Count(q => IsErrand(party, q.QuestId));
            var errands = UiKit.Button($"Errands ({errandCount})", () => { ShowErrands(); Refresh(party); }, "journal-tab");
            errands.EnableInClassList("journal-tab--selected", _errandsTab);
            tabs.Add(UiIcons.Beside(errands, "errands"));

            // Z-5: the Library, after the quest tabs.
            var library = UiKit.Button($"Library ({party.Library.Count})", () => { ShowLibrary(); Refresh(party); }, "journal-tab");
            library.EnableInClassList("journal-tab--selected", _libraryTab);
            tabs.Add(UiIcons.Beside(library, "library"));

            // EE-3: People, after the Library.
            var people = Crpg.Game.Exploration.DailyLife.Known(party.Registry.OfType<ScheduleData>(), party).ToList();
            var peopleButton = UiKit.Button($"People ({System.Math.Max(people.Count, PeopleMet(party).Count())})", () => { ShowPeople(); Refresh(party); }, "journal-tab");
            peopleButton.EnableInClassList("journal-tab--selected", _peopleTab);
            tabs.Add(UiIcons.Beside(peopleButton, "people"));

            // GG-E: the Encyclopedia, after People.
            Crpg.Game.Lore.Encyclopedia.Notice(party);
            var newPages = party.Lore.UnreadCount;
            var encyclopedia = UiKit.Button(newPages > 0 ? $"Encyclopedia ({newPages} new)" : "Encyclopedia", () => { ShowEncyclopedia(); Refresh(party); }, "journal-tab");
            encyclopedia.EnableInClassList("journal-tab--selected", _encyclopediaTab);
            tabs.Add(UiIcons.Beside(encyclopedia, "encyclopedia"));

            var seen = Crpg.Unity.Settings.OptionsService.Hints.Seen();
            var hints = UiKit.Button($"Hints ({seen.Count})", () => { ShowHints(); Refresh(party); }, "journal-tab");
            hints.EnableInClassList("journal-tab--selected", _hintsTab);
            tabs.Add(UiIcons.Beside(hints, "hints"));
            var howTo = UiKit.Button("How to Play", () => { ShowHowTo(); Refresh(party); }, "journal-tab");
            howTo.EnableInClassList("journal-tab--selected", _howToTab);
            tabs.Add(UiIcons.Beside(howTo, "controls"));
            _body.Add(tabs);
            if (_encyclopediaTab)
            {
                Encyclopedia.Build(_body, party, () => Refresh(party));
                return;
            }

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
            var quests = (_errandsTab ? party.Quests.WithStatus(QuestStatus.Active).Concat(party.Quests.WithStatus(QuestStatus.Completed)) : party.Quests.WithStatus(_tab))
                .Where(q => IsErrand(party, q.QuestId) == _errandsTab)
                .OrderBy(q => _errandsTab && q.Status != QuestStatus.Active ? 1 : 0)
                .ThenByDescending(q => q.Entries.Count == 0 ? 0 : q.Entries.Max(e => e.GameSeconds))
                .ThenBy(q => q.QuestId)
                .ToList();
            if (quests.Count == 0)
            {
                list.Add(UiKit.Label(_errandsTab ? "Townsfolk's small favours appear here." : _tab == QuestStatus.Active ? "No quests yet." : "Nothing here yet.", "journal-empty"));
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
                var row = UiKit.Button(data.Name + (_errandsTab && progress.Status == QuestStatus.Completed ? " (done)" : string.Empty), () => { _selected = id; Refresh(party); }, "journal-quest");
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
            AddMet(scroll, party);
            scroll.Add(UiKit.Label("Where people usually are at this hour", "journal-title"));
            foreach (var schedule in people)
            {
                var step = Crpg.Game.Exploration.DailyLife.Now(schedule, party.Clock.Minutes, raining, f => party.Flags.GetBool(f));
                scroll.Add(UiKit.Label(Crpg.Game.Exploration.DailyLife.JournalLine(schedule.Name, step), "journal-entry", "journal-person"));
            }

            return scroll;
        }

        /// <summary>FF-2: the people the party has met: who they are, where they usually are by hour, their household,
        /// the ties the party knows of (to others it has met), and what they remember of the party.</summary>
        private static void AddMet(ScrollView scroll, PartyState party)
        {
            Crpg.Game.World.PeopleReactions.RememberStory(party, Crpg.Game.World.Week.Settings(party.Registry));
            var met = PeopleMet(party).ToList();
            scroll.Add(UiKit.Label($"People you've met ({met.Count})", "journal-title"));
            if (met.Count == 0)
            {
                scroll.Add(UiKit.Label("Talk to people to learn who they are.", "journal-empty"));
                return;
            }

            var settings = Crpg.Game.World.Week.Settings(party.Registry);
            var today = Crpg.Game.World.Week.Weekday(party.Clock.Minutes, settings);
            scroll.Add(UiKit.Label($"Today is {today}.", "journal-entry"));
            foreach (var person in met)
            {
                scroll.Add(UiKit.Label($"{person.Name}, {person.Role}", "journal-entry", "journal-person-name"));
                foreach (var line in PersonLines(person, party, today))
                {
                    scroll.Add(UiKit.Label(line, "journal-entry", "journal-person"));
                }
            }
        }

        public static System.Collections.Generic.IEnumerable<PersonData> PeopleMet(PartyState party) =>
            party.Registry.OfType<PersonData>().Where(p => party.People.HasMet(p.Id)).OrderBy(p => p.Name);

        /// <summary>The journal's lines for one person the party has met (also read by tests).</summary>
        public static System.Collections.Generic.IEnumerable<string> PersonLines(PersonData person, PartyState party, string today)
        {
            // The household often says where they live already ("lives at the guildhall"): say it once.
            var household = person.Household ?? string.Empty;
            yield return household.Length == 0 || household.IndexOf(person.Home, System.StringComparison.OrdinalIgnoreCase) >= 0
                ? $"Lives at {person.Home}."
                : $"Lives at {person.Home} ({household}).";
            var schedule = string.IsNullOrEmpty(person.ScheduleId) ? null : party.Registry.Get<ScheduleData>(person.ScheduleId);
            if (schedule != null)
            {
                var dayStart = party.Clock.Minutes - Crpg.Game.Exploration.TimeOfDay.MinuteOfDay(party.Clock.Minutes);
                string At(int hour) => Crpg.Game.Exploration.DailyLife.SlotAt(schedule, dayStart + (hour * 60), today)?.Where ?? "nobody knows";
                yield return $"Usually: mornings {At(9)}; midday {At(13)}; evenings {At(19)}; at night {At(23)}.";
            }

            var known = person.Ties.Where(t => party.People.HasMet(t.Person)).Select(t => $"{party.Registry.Get<PersonData>(t.Person)?.Name}: {t.Words}").ToList();
            if (known.Count > 0)
            {
                yield return "Ties: " + string.Join("; ", known) + ".";
            }

            var settings = Crpg.Game.World.Week.Settings(party.Registry);
            foreach (var memory in party.People.Memories(person.Id))
            {
                var words = settings.Memory(memory)?.Words;
                if (!string.IsNullOrEmpty(words))
                {
                    yield return words;
                }
            }
        }
    }
}
