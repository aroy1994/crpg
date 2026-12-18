# The Encyclopedia (spec, task GG-E, Batch 14)

**From the PM, 2026-12-17. Owner approved 20:58 ("approve all").** An in-game wiki in the Journal, like Owlcat's: about 1–2 nights. Runs in Batch 14, after GG-0 and before the build task.

## What it is
1. **An Encyclopedia tab in the Journal** (J): a search box, categories down the side, a page in the middle, Back and Forward, and links between pages. Opens on a "Recently found" list.
2. **One place for everything.** These link into it instead of standing apart:
   - the Library (books and letters);
   - the People tab (Batch 13);
   - creature lore (the Bestiary facts);
   - the character sheet.

   A person's page shows their People entry; a creature's page shows the Recall Knowledge facts the party has earned.

## Rules pages (generated from data)
- One page for every **condition, action and activity, trait, skill, spell, feat, class, ancestry, heritage, background, item, rune, creature type, damage type and core rule** (degrees of success, multiple attack penalty, flanking, hero points, light, Bulk, and the rest).
- Built automatically from the data's names and descriptions (our own words, per CLAUDE.md), so new content gets a page with no extra work. Core-rule pages that have no data item come from a small hand-written set in `Data/Encyclopedia/rules/`, which Claude Code drafts.
- **Hidden** while the thing is unbuilt, as today.
- Rules pages **never show the word Pathfinder** or any Paizo setting name.

## World pages (written by the world-building chat)
- **Categories:** Places, People, Factions, Saints and Faith, History, Creatures, Customs and Daily Life, Magic and the Law, the Mark.
- **About 150–250 entries for release 1**, each 1–3 short paragraphs, from the approved docs.
- Each entry has an ID (`ency.<topic>`), an **unlock** (a flag, or "known from the start"), and optional **added sections** that unlock later.

  Example: the Vigil's page.
  - It starts with only "the ring-people" folk tale.
  - It grows after the Breach.
  - It never answers the mystery.
- **Spoilers never show early.** Nothing shows the Prisoner's true name. Townsfolk words only, until the story gives the real ones.
- **If world-building's entries aren't in `docs/world/encyclopedia.md` when GG-E starts:** build the system with the rules pages, draft about 30 world pages from `docs/world/` per TASKS.md rule 4 (marked "draft" in data), and list them for review.

## Links everywhere
- **Linked terms** are underlined in dialogue, tooltips, the combat log, the character sheet, level-up, character creation, shop item text and Library texts.
- **Hover** shows a short definition: the first sentence of the page, or a `short` field.
- **Click** opens the page. Middle-click or Ctrl-click opens it in the background.
- **Matching:** terms are matched by a keyword list in data (each page lists the words that link to it, with plurals). Only the first mention per text block is linked, so text doesn't turn into a sea of underlines.
- A page that isn't unlocked yet shows no link.

## Saves and tests
- Unlocked pages, and "new" markers (a dot until read), are saved per character. Older saves are migrated: pages unlock from flags already set.
- **Tests:**
  - every data item has a page;
  - every link points to a page;
  - no locked page can be reached by a link or a search;
  - no page text contains the Prisoner's true name or "Pathfinder";
  - search finds by name and keyword;
  - an old save gets the right unlocks.
- Screenshots `docs/screenshots/gg-e-*.png`: the tab, a hover tooltip in the combat log, and a world page growing after a story step.

**Done when:** you can hover "frightened" in the combat log, click through to the page, follow it to "Will save", and search "Silverdell" to find its place, its people and its lore books.
