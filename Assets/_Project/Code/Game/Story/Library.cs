using System;
using System.Collections.Generic;
using System.Linq;
using Crpg.Data;
using Crpg.Rules.Modifiers;

namespace Crpg.Game.Story
{
    /// <summary>Z-5: the Library as a save keeps it. Both lists are IDs; old saves have neither and load with an empty Library.</summary>
    public sealed class LibraryState
    {
        /// <summary>Every text found (books and readables), in the order they were found.</summary>
        public List<string> Found { get; set; } = new List<string>();

        /// <summary>Books whose first-read reward has already been given.</summary>
        public List<string> Rewarded { get; set; } = new List<string>();
    }

    /// <summary>One text as the Library and the reading panel show it.</summary>
    public sealed class LibraryEntry
    {
        public string Id { get; set; }

        public string Name { get; set; }

        /// <summary>One of <see cref="LibraryCategories.All"/>.</summary>
        public string Category { get; set; }

        /// <summary>What it looks like (shown in italics).</summary>
        public string Description { get; set; }

        /// <summary>The words on it, ready to show; null while it is Elder script nobody has rendered.</summary>
        public string Text { get; set; }

        /// <summary>Elder script not yet rendered: only the description shows.</summary>
        public bool Unread { get; set; }

        /// <summary>A rendering of Elder script: shown in italics and marked "(rendered roughly)".</summary>
        public bool RenderedRoughly { get; set; }

        public string Place { get; set; }

        public string WrittenBy { get; set; }

        /// <summary>The Library's own note under the text, or null.</summary>
        public string Note { get; set; }

        /// <summary>What the first reading gave, once it has given it; null otherwise.</summary>
        public string RewardText { get; set; }
    }

    /// <summary>What <see cref="Library.Read"/> did.</summary>
    public sealed class LibraryReadResult
    {
        public LibraryEntry Entry { get; set; }

        /// <summary>This was the first time the text was found.</summary>
        public bool FirstFound { get; set; }

        /// <summary>The reward given by this reading, or null (no reward, already given, or the script isn't rendered yet).</summary>
        public BookRewardData Reward { get; set; }
    }

    /// <summary>
    /// Z-5: the Journal's Library. It remembers every text the party has found (the lore books, <c>book.*</c>, and
    /// the older readables, <c>readable.*</c>) so they can be reread, sorts them into four sections, keeps Elder
    /// script shut until it has been rendered, and gives each book's reward the first time its words are read.
    /// </summary>
    public sealed class Library
    {
        public const string RenderedRoughlyMark = "(rendered roughly)";

        /// <summary>Shown in place of Elder script nobody in the party can read yet.</summary>
        public const string UnreadText = "Elder script. You can't read it without help.";

        private readonly ContentRegistry _registry;
        private readonly StoryFlags _flags;
        private readonly List<string> _found = new List<string>();
        private readonly HashSet<string> _rewarded = new HashSet<string>();

        public Library(ContentRegistry registry, StoryFlags flags)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _flags = flags ?? throw new ArgumentNullException(nameof(flags));
        }

        /// <summary>BB-1: what a letter calls the player when no character is there to name (tests, a missing hero).</summary>
        public const string NamelessPlayer = "friend";

        /// <summary>
        /// BB-1: the player character's name, for letters addressed to them (<see cref="ReadableData.PlayerToken"/>).
        /// The party sets it; it is asked for each time a text is shown, so a renamed hero reads right.
        /// </summary>
        public Func<string> PlayerName { get; set; }

        /// <summary>FF-6: words worked out now for a readable (a notice board's papers), or null to use its own.</summary>
        public Func<ReadableData, string> Computed { get; set; }

        /// <summary>
        /// BB-1: a readable's words as they show now: the first alternate whose flag is set (else its own text), with
        /// the player's name filled in.
        /// </summary>
        public string TextOf(ReadableData readable)
        {
            var text = Computed?.Invoke(readable) ?? readable.Alternates.FirstOrDefault(a => _flags.GetBool(a.WhenFlag))?.Text ?? readable.Text;
            if (text == null || text.IndexOf(ReadableData.PlayerToken, StringComparison.Ordinal) < 0)
            {
                return text;
            }

            var name = PlayerName?.Invoke();
            return text.Replace(ReadableData.PlayerToken, string.IsNullOrWhiteSpace(name) ? NamelessPlayer : name);
        }

        /// <summary>Raised when a text is found for the first time or a reward is given (the Journal can refresh).</summary>
        public event Action Changed;

        /// <summary>IDs of every text found, oldest first (IDs from packs that aren't loaded are kept too).</summary>
        public IReadOnlyList<string> Found => _found;

        /// <summary>IDs of the books whose reward has been given.</summary>
        public IReadOnlyCollection<string> Rewarded => _rewarded;

        public bool HasFound(string id) => _found.Contains(id);

        /// <summary>Texts found that this game can show (their content is loaded).</summary>
        public int Count => _found.Count(IsText);

        /// <summary>True for a book or readable ID in the loaded content.</summary>
        public bool IsText(string id) => _registry.TryGet<BookData>(id, out _) || _registry.TryGet<ReadableData>(id, out _);

        /// <summary>A plain book is always readable; Elder script only once its rendered flag is set.</summary>
        public bool CanRead(BookData book) => !book.ElderScript || _flags.GetBool(book.RenderedFlag);

        /// <summary>
        /// The party reads a text in the world (or opens a readable item): it goes into the Library, and a book whose
        /// words can be read gives its reward if it hasn't yet. Unknown IDs are a content error.
        /// </summary>
        public LibraryReadResult Read(string id)
        {
            if (!IsText(id))
            {
                throw new ArgumentException($"\"{id}\" isn't a book or a readable.", nameof(id));
            }

            var result = new LibraryReadResult { FirstFound = !_found.Contains(id) };
            if (result.FirstFound)
            {
                _found.Add(id);
            }

            if (_registry.TryGet<BookData>(id, out var book) && book.Reward != null && CanRead(book) && _rewarded.Add(id))
            {
                result.Reward = book.Reward;
                if (!string.IsNullOrEmpty(book.Reward.SetFlag))
                {
                    _flags.Set(book.Reward.SetFlag, true);
                }
            }

            result.Entry = Entry(id);
            if (result.FirstFound || result.Reward != null)
            {
                Changed?.Invoke();
            }

            return result;
        }

        /// <summary><see cref="Read"/>, then asks the reading panel to show it.</summary>
        public LibraryReadResult Open(string id)
        {
            var result = Read(id);
            Readables.Open(View(result.Entry));
            return result;
        }

        /// <summary>The text as it shows now (whether or not it has been found).</summary>
        public LibraryEntry Entry(string id)
        {
            if (_registry.TryGet<ReadableData>(id, out var readable))
            {
                return new LibraryEntry
                {
                    Id = readable.Id,
                    Name = readable.Name,
                    Category = readable.Category,
                    Description = readable.Description,
                    Text = TextOf(readable),
                };
            }

            var book = _registry.Get<BookData>(id);
            var canRead = CanRead(book);
            return new LibraryEntry
            {
                Id = book.Id,
                Name = book.Name,
                Category = book.Category,
                Description = book.Description,
                Text = !canRead ? null : book.ElderScript ? $"<i>{book.Text}</i> {RenderedRoughlyMark}" : book.Text,
                Unread = !canRead,
                RenderedRoughly = canRead && book.ElderScript,
                Place = book.Place,
                WrittenBy = book.WrittenBy,
                Note = canRead ? book.Note : null,
                RewardText = _rewarded.Contains(id) ? book.Reward?.Text : null,
            };
        }

        /// <summary>The texts found in one section (<see cref="LibraryCategories"/>), oldest first.</summary>
        public IReadOnlyList<LibraryEntry> Section(string category)
        {
            return _found.Where(IsText).Select(Entry).Where(e => e.Category == category).ToList();
        }

        /// <summary>An entry in the shape the reading panel takes. Unrendered Elder script shows its description and one plain line.</summary>
        public static ReadableData View(LibraryEntry entry)
        {
            return new ReadableData
            {
                Id = entry.Id,
                SchemaVersion = ContentTypes.CurrentSchemaVersion,
                Name = entry.Name,
                Description = entry.Description,
                Category = entry.Category,
                Text = entry.Unread ? UnreadText : entry.Text,
            };
        }

        /// <summary>
        /// The bonus the party's reading gives to Recall Knowledge about this creature, or null. A circumstance bonus,
        /// so two books about the same creature don't add up (the higher one counts).
        /// </summary>
        public Modifier RecallKnowledgeModifier(CreatureData creature)
        {
            if (creature == null)
            {
                return null;
            }

            var best = _rewarded
                .Select(id => _registry.TryGet<BookData>(id, out var book) ? book : null)
                .Where(book => book?.Reward != null && book.Reward.RecallKnowledgeBonus > 0
                    && (book.Reward.RecallCreatures.Contains(creature.Id) || book.Reward.RecallTraits.Any(t => creature.Traits.Contains(t))))
                .OrderByDescending(book => book.Reward.RecallKnowledgeBonus)
                .ThenBy(book => book.Id, StringComparer.Ordinal)
                .FirstOrDefault();
            return best == null ? null : new Modifier(best.Name, best.Reward.RecallKnowledgeBonus, ModifierType.Circumstance);
        }

        public LibraryState Export()
        {
            return new LibraryState
            {
                Found = _found.ToList(),
                Rewarded = _rewarded.OrderBy(id => id, StringComparer.Ordinal).ToList(),
            };
        }

        /// <summary>Loads a save's Library; null (a save from before Z-5) leaves it empty.</summary>
        public void Import(LibraryState state)
        {
            _found.Clear();
            _rewarded.Clear();
            foreach (var id in state?.Found ?? new List<string>())
            {
                if (!string.IsNullOrEmpty(id) && !_found.Contains(id))
                {
                    _found.Add(id);
                }
            }

            _rewarded.UnionWith((state?.Rewarded ?? new List<string>()).Where(id => !string.IsNullOrEmpty(id)));
            Changed?.Invoke();
        }
    }
}
