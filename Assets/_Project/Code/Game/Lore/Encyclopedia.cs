using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Crpg.Data;
using Crpg.Game.Characters;
using Crpg.Game.Party;

namespace Crpg.Game.Lore
{
    /// <summary>One Encyclopedia page as the party can see it now.</summary>
    public sealed class EncyclopediaPage
    {
        public string Id { get; set; }

        public string Title { get; set; }

        public string Category { get; set; }

        /// <summary>Paragraphs, with any unlocked added sections.</summary>
        public string Text { get; set; }

        /// <summary>The hover definition.</summary>
        public string Short { get; set; }

        /// <summary>The content item it's built from (null for a hand-written page).</summary>
        public string Source { get; set; }
    }

    /// <summary>
    /// GG-E: the in-game wiki. Rules pages are built from the data's own names and descriptions (our words), so new
    /// content gets a page with no extra work; core rules with no data item, and the world, come from hand-written
    /// pages (Data/Encyclopedia). Pages open with the story: people once met, books once found, creatures once
    /// faced, world pages by their flags. A locked page is never shown, searched or linked.
    /// </summary>
    public static class Encyclopedia
    {
        /// <summary>A page's definition: its text and when it opens.</summary>
        private sealed class Def
        {
            public string Id;
            public string Title;
            public string Category;
            public string Short;
            public string Source;
            public List<string> Keywords = new List<string>();
            public Func<PartyState, bool> Open = _ => true;
            public Func<PartyState, string> Text = _ => string.Empty;

            /// <summary>Rules pages (built from data, open from the start) never get a "new" dot.</summary>
            public bool Rules;

            /// <summary>QB-13: IDs of pages merged into this one (aliasOf); they still find it.</summary>
            public List<string> Aliases = new List<string>();
        }

        private static readonly ConditionalWeakTable<ContentRegistry, List<Def>> Cache = new ConditionalWeakTable<ContentRegistry, List<Def>>();

        /// <summary>The rules categories, in the order the side list shows them (then the world's).</summary>
        public static readonly string[] RulesCategories = { "Rules", "Conditions", "Actions", "Traits", "Spells", "Feats", "Classes", "Ancestries", "Heritages", "Backgrounds", "Items" };

        public const string LibraryCategory = "Library";

        public static IEnumerable<string> Categories => RulesCategories.Concat(EncyclopediaEntryData.Categories.Where(c => c != "Rules")).Append(LibraryCategory);

        public static string PageIdFor(string contentId) => "ency." + contentId;

        private static List<Def> Defs(ContentRegistry registry) => Cache.GetValue(registry, Build);

        private static List<Def> Build(ContentRegistry registry)
        {
            var defs = new List<Def>();

            void FromData<T>(string category, Func<T, bool> keep = null)
                where T : ContentItem
            {
                foreach (var item in registry.OfType<T>().Where(i => !string.IsNullOrWhiteSpace(i.Description) && (keep == null || keep(i))))
                {
                    var text = item.Description;
                    defs.Add(new Def { Id = PageIdFor(item.Id), Title = Capital(item.Name), Category = category, Source = item.Id, Keywords = KeywordsFor(item.Name), Text = _ => text, Rules = true });
                }
            }

            FromData<ConditionData>("Conditions");
            FromData<ActionData>("Actions");
            FromData<TraitData>("Traits");
            FromData<SpellData>("Spells", EngineSupport.IsBuilt);
            FromData<FeatData>("Feats", EngineSupport.IsBuilt);
            FromData<ClassData>("Classes");
            FromData<AncestryData>("Ancestries");
            FromData<HeritageData>("Heritages");
            FromData<BackgroundData>("Backgrounds");
            FromData<ItemData>("Items");

            // The faith and the factions are known to everyone in the valley.
            foreach (var saint in registry.OfType<SaintData>().Where(s => !string.IsNullOrWhiteSpace(s.Description)))
            {
                var text = saint.Description;
                defs.Add(new Def { Id = PageIdFor(saint.Id), Title = saint.Name, Category = "Saints and Faith", Source = saint.Id, Keywords = KeywordsFor(saint.Name), Text = _ => text });
            }

            foreach (var faction in registry.OfType<FactionData>().Where(f => !string.IsNullOrWhiteSpace(f.Description)))
            {
                var text = faction.Description;
                defs.Add(new Def { Id = PageIdFor(faction.Id), Title = faction.Name, Category = "Factions", Source = faction.Id, Keywords = KeywordsFor(faction.Name), Text = _ => text });
            }

            // People: their journal entry, once met.
            foreach (var person in registry.OfType<PersonData>())
            {
                var p = person;
                defs.Add(new Def
                {
                    Id = PageIdFor(p.Id), Title = p.Name, Category = "People", Source = p.Id, Keywords = KeywordsFor(p.Name).Append(p.Scene ?? string.Empty).Where(k => k.Length > 0).ToList(),
                    Open = party => party.People.HasMet(p.Id),
                    Text = party => PersonText(p, party),
                });
            }

            // The Library: books and letters once found (read them in the Library).
            foreach (var book in registry.OfType<BookData>())
            {
                var b = book;
                defs.Add(new Def
                {
                    Id = PageIdFor(b.Id), Title = b.Name, Category = LibraryCategory, Source = b.Id, Keywords = new List<string> { b.Place ?? string.Empty }.Where(k => k.Length > 0).ToList(),
                    Open = party => party.Library.HasFound(b.Id),
                    Text = _ => (b.Description ?? string.Empty) + (string.IsNullOrEmpty(b.Place) ? string.Empty : $"\n\nFound at {b.Place}.") + "\n\nRead it in the Library.",
                });
            }

            // Creatures: once faced, with what the party has recalled about them.
            foreach (var creature in registry.OfType<CreatureData>().Where(c => !string.IsNullOrWhiteSpace(c.Description)))
            {
                var c = creature;
                defs.Add(new Def
                {
                    Id = PageIdFor(c.Id), Title = c.Name, Category = "Creatures", Source = c.Id, Keywords = KeywordsFor(c.Name),
                    Open = party => party.Lore.HasFaced(c.Id),
                    Text = party => c.Description + Facts(party.Lore.FactsAbout(c.Id)),
                });
            }

            // Hand-written pages: core rules and the world.
            foreach (var entry in registry.OfType<EncyclopediaEntryData>().Where(e => string.IsNullOrEmpty(e.AliasOf)))
            {
                defs.Add(HandWritten(entry));
            }

            // QB-13: a page merged into another (aliasOf) adds its text to that page under its own flags, its keywords
            // link there, and its own ID still finds it. A missing target keeps it as its own page, so nothing is lost.
            foreach (var entry in registry.OfType<EncyclopediaEntryData>().Where(e => !string.IsNullOrEmpty(e.AliasOf)))
            {
                var e = entry;
                var target = defs.FirstOrDefault(d => d.Id == e.AliasOf);
                if (target == null)
                {
                    defs.Add(HandWritten(e));
                    continue;
                }

                var before = target.Text;
                target.Text = party => string.Join("\n\n", new[] { before(party), MergedText(e, party) }.Where(t => !string.IsNullOrEmpty(t)));
                target.Keywords = target.Keywords.Concat(KeywordsFor(e.Name)).Concat(e.Keywords).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                target.Aliases.Add(e.Id);
            }

            return defs;
        }

        private static Def HandWritten(EncyclopediaEntryData e) => new Def
        {
            Id = e.Id, Title = e.Name, Category = e.Category, Short = e.Short, Keywords = KeywordsFor(e.Name).Concat(e.Keywords).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            Open = party => string.IsNullOrEmpty(e.Unlock) || party.Flags.GetBool(e.Unlock),
            Text = party => string.Join("\n\n", new[] { e.Text }.Concat(OpenSections(e, party))),
            Rules = e.Category == "Rules" && string.IsNullOrEmpty(e.Unlock),
        };

        private static IEnumerable<string> OpenSections(EncyclopediaEntryData e, PartyState party) =>
            e.Sections.Where(s => party.Flags.GetBool(s.Flag)).Select(s => string.IsNullOrEmpty(s.Title) ? s.Text : s.Title + "\n" + s.Text);

        /// <summary>A merged page's share of its target: nothing until its own unlock is set, then its text and open sections.</summary>
        private static string MergedText(EncyclopediaEntryData e, PartyState party) =>
            !string.IsNullOrEmpty(e.Unlock) && !party.Flags.GetBool(e.Unlock) ? string.Empty : string.Join("\n\n", new[] { e.Text }.Concat(OpenSections(e, party)));

        private static string Facts(IReadOnlyList<string> facts) =>
            facts.Count == 0 ? "\n\nRecall Knowledge in a fight to learn more." : "\n\nWhat you've recalled:\n" + string.Join("\n", facts.Select(f => "• " + f));

        private static string PersonText(PersonData p, PartyState party)
        {
            var lines = new List<string>();
            if (!string.IsNullOrEmpty(p.Role))
            {
                lines.Add(Capital(p.Role) + ".");
            }

            if (!string.IsNullOrEmpty(p.Home))
            {
                lines.Add($"Lives at {p.Home}.");
            }

            if (!string.IsNullOrEmpty(p.Work) && p.Work != p.Home)
            {
                lines.Add($"Works at {p.Work}.");
            }

            return string.Join(" ", lines) + "\n\nMore in the People tab.";
        }

        private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// <summary>The name and its plural link to the page ("frightened"; "Will save", "Will saves").</summary>
        private static List<string> KeywordsFor(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return new List<string>();
            }

            var list = new List<string> { name };
            if (!name.EndsWith("s", StringComparison.Ordinal) && !name.Contains(' ') && name.Length > 3)
            {
                list.Add(name + "s");
            }

            return list;
        }

        /// <summary>Every page open to the party now.</summary>
        public static IEnumerable<EncyclopediaPage> Open(PartyState party) =>
            Defs(party.Registry).Where(d => d.Open(party)).Select(d => Page(d, party));

        /// <summary>A page if it's open to the party, else null.</summary>
        public static EncyclopediaPage Find(PartyState party, string id)
        {
            var def = DefFor(party.Registry, id);
            return def == null || !def.Open(party) ? null : Page(def, party);
        }

        /// <summary>QB-13: the real page ID for an ID that may be a merged page's; the ID itself when it names no page.</summary>
        public static string Resolve(ContentRegistry registry, string id) => DefFor(registry, id)?.Id ?? id;

        /// <summary>The page an ID names: its own, or the one it was merged into.</summary>
        private static Def DefFor(ContentRegistry registry, string id) =>
            Defs(registry).FirstOrDefault(d => d.Id == id) ?? Defs(registry).FirstOrDefault(d => d.Aliases.Contains(id));

        /// <summary>
        /// The "More" key (owner, 2026-12-18): the open page about a content item, given its ID ("condition.frightened")
        /// or a page ID ("ency.calendar"); null when there is no such page or the party hasn't opened it yet.
        /// </summary>
        public static string PageAbout(PartyState party, string id)
        {
            if (party == null || string.IsNullOrEmpty(id))
            {
                return null;
            }

            var pageId = id.StartsWith("ency.", StringComparison.Ordinal) ? id : PageIdFor(id);
            return Find(party, pageId)?.Id;
        }

        /// <summary>
        /// The open page whose title is exactly this name (a person or creature pointed at in the world, which knows
        /// only its shown name), or null. Rules pages are left out: a name in the world is never a rule.
        /// </summary>
        public static string PageTitled(PartyState party, string name)
        {
            if (party == null || string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            var trimmed = name.Trim();
            return Defs(party.Registry).FirstOrDefault(d => !d.Rules && string.Equals(d.Title, trimmed, StringComparison.OrdinalIgnoreCase) && d.Open(party))?.Id;
        }

        /// <summary>The line a hover box adds when its thing has a page: "More (F1)", with the key as bound now.</summary>
        public static string MoreHint(string keys) => $"More ({(string.IsNullOrWhiteSpace(keys) ? "F1" : keys)})";

        /// <summary>All page IDs that exist (open or not), for checks.</summary>
        public static IEnumerable<string> AllIds(ContentRegistry registry) => Defs(registry).Select(d => d.Id);

        private static EncyclopediaPage Page(Def d, PartyState party)
        {
            // QB-13: writers' working markers ("GG-4 (draft): ...", a closing "Draft.") never reach the page.
            var text = Crpg.Game.Text.ShownText.Of(d.Text(party)) ?? string.Empty;
            return new EncyclopediaPage { Id = d.Id, Title = d.Title, Category = d.Category, Text = text, Short = string.IsNullOrEmpty(d.Short) ? FirstSentence(text) : d.Short, Source = d.Source };
        }

        public static string FirstSentence(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            var para = text.Split('\n')[0];
            var end = para.IndexOf(". ", StringComparison.Ordinal);
            return end < 0 ? para : para.Substring(0, end + 1);
        }

        /// <summary>Updates the ledger with pages open now (new ones get a dot, except rules pages).</summary>
        public static void Notice(PartyState party)
        {
            var open = Defs(party.Registry).Where(d => d.Open(party)).ToList();
            if (!party.Lore.Started)
            {
                party.Lore.Notice(open.Select(d => d.Id));
                return;
            }

            party.Lore.Notice(open.Where(d => !d.Rules).Select(d => d.Id));
        }

        /// <summary>Search by name and keyword (then by words in the text); only open pages.</summary>
        public static IEnumerable<EncyclopediaPage> Search(PartyState party, string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return Enumerable.Empty<EncyclopediaPage>();
            }

            var q = query.Trim();
            return Defs(party.Registry).Where(d => d.Open(party))
                .Select(d => (d, rank: Rank(d, party, q)))
                .Where(x => x.rank > 0)
                .OrderByDescending(x => x.rank).ThenBy(x => x.d.Title, StringComparer.OrdinalIgnoreCase)
                .Select(x => Page(x.d, party));
        }

        private static int Rank(Def d, PartyState party, string q)
        {
            if (string.Equals(d.Title, q, StringComparison.OrdinalIgnoreCase))
            {
                return 4;
            }

            if (d.Title != null && d.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return 3;
            }

            if (d.Keywords.Any(k => k.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return 2;
            }

            return q.Length >= 4 && (d.Text(party) ?? string.Empty).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0;
        }

        /// <summary>The page a term links to (only open pages), or null.</summary>
        public static string Lookup(PartyState party, string term) =>
            Defs(party.Registry).FirstOrDefault(d => d.Keywords.Any(k => string.Equals(k, term, StringComparison.OrdinalIgnoreCase)) && d.Open(party))?.Id;

        /// <summary>
        /// Marks linked terms in a block of text with rich-text link tags (underlined): the first mention of each open
        /// page's keyword, longest keywords first, whole words only, never inside an existing tag, never to
        /// <paramref name="selfId"/>. Rules pages and the world's are linked; people, books and creatures only by
        /// their full names.
        /// </summary>
        public static string Link(PartyState party, string text, string selfId = null)
        {
            if (string.IsNullOrEmpty(text) || party == null)
            {
                return text;
            }

            var index = LinkIndex(party.Registry);
            var taken = new List<(int start, int end)>();
            foreach (Match tag in Regex.Matches(text, "<[^>]*>"))
            {
                taken.Add((tag.Index, tag.Index + tag.Length));
            }

            var linkedPages = new HashSet<string>();
            var found = new List<(int start, int length, string id)>();
            foreach (var (keyword, def) in index)
            {
                if (def.Id == selfId || linkedPages.Contains(def.Id) || text.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) < 0 || !def.Open(party))
                {
                    continue;
                }

                var m = Regex.Match(text, @"(?<![\w-])" + Regex.Escape(keyword) + @"(?![\w-])", RegexOptions.IgnoreCase);
                while (m.Success && taken.Any(t => m.Index < t.end && m.Index + m.Length > t.start))
                {
                    m = m.NextMatch();
                }

                if (!m.Success)
                {
                    continue;
                }

                taken.Add((m.Index, m.Index + m.Length));
                found.Add((m.Index, m.Length, def.Id));
                linkedPages.Add(def.Id);
            }

            if (found.Count == 0)
            {
                return text;
            }

            var sb = new StringBuilder(text);
            foreach (var (start, length, id) in found.OrderByDescending(f => f.start))
            {
                sb.Insert(start + length, "</u></link>");
                sb.Insert(start, $"<link=\"{id}\"><u>");
            }

            return sb.ToString();
        }

        /// <summary>Words too common to link on their own (a trait called "light", an item called "rope"...).</summary>
        private static readonly HashSet<string> TooCommon = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "a", "an", "the", "attack", "move", "manipulate", "concentrate", "magical", "visual", "auditory", "light", "cold", "fire", "air", "earth", "water", "mental",
            "general", "skill", "common", "uncommon", "rare", "unique", "rope", "torch", "candle", "oil", "dagger", "club", "staff", "shield", "human", "humans", "dwarf",
            "elf", "halfling", "dwarves", "elves", "step", "stride", "strike", "seek", "hide", "sneak", "ready", "delay", "aid", "escape", "leap", "interact", "release",
            "point out", "take cover", "sustain", "dismiss", "grab", "shove", "trip", "drop", "force", "good", "evil", "law", "chaos", "death", "healing", "poison",
            "fear", "emotion", "darkness", "sleep", "summon", "mark", "touched", "silver", "shadow", "tea", "ale", "bread", "rations",
        };

        private static readonly ConditionalWeakTable<ContentRegistry, List<(string, Def)>> Index = new ConditionalWeakTable<ContentRegistry, List<(string, Def)>>();

        private static List<(string, Def)> LinkIndex(ContentRegistry registry) => Index.GetValue(registry, r =>
            Defs(r).Where(d => d.Category != LibraryCategory)
                .SelectMany(d => (d.Category == "People" || d.Category == "Creatures" ? new List<string> { d.Title } : d.Keywords).Select(k => (k, d)))
                .Where(x => !string.IsNullOrWhiteSpace(x.Item1) && x.Item1.Length > 2 && (!TooCommon.Contains(x.Item1) || x.d.Category == "Conditions" || x.d.Category == "Rules"))
                .GroupBy(x => x.Item1, StringComparer.OrdinalIgnoreCase).Select(g => g.OrderBy(x => Array.IndexOf(RulesCategories, x.d.Category) < 0 ? 99 : Array.IndexOf(RulesCategories, x.d.Category)).First())
                .OrderByDescending(x => x.Item1.Length).ToList());

        /// <summary>The page IDs a block of linked text points to.</summary>
        public static IEnumerable<string> LinksIn(string linked) =>
            Regex.Matches(linked ?? string.Empty, "<link=\"([^\"]+)\">").Cast<Match>().Select(m => m.Groups[1].Value);
    }
}
