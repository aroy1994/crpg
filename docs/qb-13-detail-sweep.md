# QB-13 detail sweep: text and placeholders

Batch 16, QB-13 ("every line of dialogue and in-game text", "every placeholder"). Swept 2026-12-20.

**What was read:** all 39 Yarn files under `Assets/_Project/Dialogue/` (3,665 lines of text), every string in the 6,713 JSON files under `Assets/_Project/Data/` that looks like prose (18,880 strings; ids, asset names and numbers skipped), and the player-facing string literals in `Assets/_Project/Code/UI/` (776).

**How:**
- Scripted checks: doubled words, spacing, punctuation, brackets and quotes, rule words, placeholder words, draft markers.
- Spelling: every one of the 15,947 distinct words was run through Word's dictionary, then the 599 it didn't know were read by hand.
- Name consistency: proper nouns were counted, and rare spellings that sit one or two letters from a common one were flagged.
- Game terms: capitalisation variants were counted.

**The fixes are a patch, not edits:** a Unity run was going, so they are in a node script that the coordinator runs:
`node C:\Users\antho\AppData\Local\Temp\claude\s\905254716342\scratchpad\r6\sweep.js C:\Users\antho\CRPG [dry]`
- It makes 54 edits in 52 files.
- Every target must be found exactly once, or it stops before writing anything.
- JSON files are checked to still parse.
- No id changes.

## Fixed (54 edits)

| Kind | Count | Where |
|---|---|---|
| Typo / doubled word / grammar | 4 | `item.dancing-scarf-greater` "and and"; `feature.gunslinger.pistolers-retort` name "Pistoler's Retort" → "Pistolero's Retort" (as in `feat.pistoleros-challenge` and the subclass); `spell.summon-entity` "a aberration" → "an aberration"; `item.kings-sleep` "DC 41. onset" → "Onset" |
| Capitalisation of game terms | 7 | `feat.sapping-symbol` "Critical Success:" → "Critical success:" (158 to 1); "the unwritten king" → "the Unwritten King" in `topics.father-tobin` subject and its generated option in `Town/AskAbout.yarn`; "hit points" → "Hit Points" in the rules pages `ency.hit-points` (the page used both), `ency.dying-and-wounds`, `ency.hero-points`, `ency.resting` (308 to 5 across the game) |
| Setting consistency | 1 | `Town/AskAbout.yarn` (Felix Brindle, Kell's letter): "It goes Thursday." → "It goes Gerardsday." The valley's weekdays are saints' days, and Gerardsday is the travel day (`docs/world/calendar-coin-customs.md`). |
| Curly → straight apostrophes | 7 | The whole project uses straight quotes; these 6 files had a stray ’: `feat.replenishment-of-war`, `feat.warpriests-armor`, `spell.familiars-face` (×2), `spell.natures-enmity`, `spell.reapers-lantern`, `spell.wanderers-guide` |
| Writers' notes reaching the screen | 35 | See the three bullets below. |

The 35 writers' notes:
- **4 readables:** the descriptions of `readable.penn-ledger`, `.powder-bill`, `.reed-notes` and `.tithe-claim` ended with doc references "(R12, S2)" and similar, and `ReadablePanel` shows them raw. Removed.
- **9 blessing and comfort items:** `item.blessing-aldric/corvin/gerard/hilde/isolde/mara/wendel`, `item.comfort-well-fed/well-rested`. Their tooltips ended "(FF-4; our own, from dell-valley-numbers section 4)" (or FF-5 / section 3). Removed. That note only said the numbers are ours, from `docs/world/dell-valley-numbers.md`.
- **22 gathered and caught items:** fish, game, herbs, `junk-old-boot`, `mine-stone`. They ended "(FF-4 draft)", which `ShownText` doesn't recognise, so it showed in the inventory tooltip. Now they end with the project's own closing marker " Draft.", which `ShownText` takes off, so the writers keep their draft flag.

None of the targets had uncommitted changes from other helpers.

## Left for the owner (needs a judgement)

Items 1, 2, 3, 5 and 7 were settled the same day (owner's go-with-recommendations rule): see "Part B" at the end. Item 8 is with the developer-switch helper.

1. **(Settled in part B.) The Encyclopedia shows descriptions raw.** `Code/Game/Lore/Encyclopedia.cs` builds pages straight from `item.Description` (and from saints, factions, books and creatures) without `ShownText.Of`.
   - So `item.fletch-tally` shows "GG-4 (draft): a folded tally..." there.
   - The 22 items above show "... Draft." there.
   - A one-line code fix: `var text = ShownText.Of(item.Description);` in `FromData`, and the same for the other page sources. It's code, so it's not in this patch.
2. **(Settled in part B: British.) British vs American spelling.** The rules data is American: armor 445, defense 62, color, center, traveler. The world text is British: armour, colour, licence, favour, rumour, grey 218 against gray 8, travelling, pedlar, gaol, plough. That reads as a deliberate split.
   - The **rules Encyclopedia pages** mix the two. `ency.armor-class` says "armour" three times under the title "Armor Class", `ency.proficiency` "armour", `ency.recall-knowledge-rule` "defence", `ency.skill-diplomacy` "favours".
   - Pick a house style for rules pages.
3. **(Settled in part B.) Speaker labels for the same person vary.** Every variant is in a portrait's `speakers`, so nothing breaks. The counts:
   - Brunna (28) / Brunna Ironvein (12)
   - Lady Thorne (45) / Lady Elinor Thorne (12)
   - Osric Penn (28) / Master Osric Penn (13) / Master Penn (2)
   - Sergeant Ada Moss (27) / Sergeant Moss (6)
   - Master Brack (16) / Master Ludo Brack (8) / Ludo Brack (1)
   - Goodwife Agna Pike (13) / Goodwife Pike (10)
   - Dace (8) / Dace Hollin (6)
   - Pip Coombs (7) / Pip (1)
4. **Compound words:**
   - "pithead" (2) and "pit-head" (2): the docs use both.
   - "lamp room" (11), "lamp-room" (4) and the item name "Lamp-Room Tally", against the map point "Lamp Room Shelf".
5. **(Settled in part B: merged.) Two Encyclopedia pages per faction:** `ency.ashen-order` and `faction.order-of-the-pyre` are both titled "The Ashen Order", and `ency.hollow-banners` and `faction.hollow-banners` are both "The Hollow Banners". Both of each pair are listed under Factions with the same title.
6. **"Hobb" names three people:**
   - Hobb Merriweather, the dead miner, Old Hamm's nephew;
   - the Hobb Twins, the tinkers, who call Hamm "Great-uncle";
   - Hobb Kettlewright, a quickstart build.
   - Check that this is meant.
7. **(Settled in part B.) Gore wording in high-level PF2e rules text** (beyond the first release's levels):
   - `spell.mask-of-terror` "bloody-fanged demon"
   - `item.vorpal` "decapitated"
   - `spell.regenerate` "severed"
   - `spell.wall-of-flesh`
   - feats Bloody Blows, Bloody Debilitation and Bloody Denial, and `feature.commander.bloody-guillotine`
   - The names are PF2e's; the descriptions could be toned down for Teen.
   - Everything else that matched (195 hits) is the bleed mechanic, "magic in the blood", or mild: Wren wipes blood off her shield rim, a pinned miner has blood in his hair.
8. **Test and dev text that could reach a player.** The developer-switch check belongs to the UI sweep; the content is:
   - `companion.test-sellsword` (description "Test companion (M5): ...", backstory "Test content only.")
   - the area and map "Test Grounds"
   - `Dialogue/Test/*.yarn` (speakers Brann and Sergeant Marsh have no portrait)
   - the main menu's "Test Fight (stand-in party)" and "Smoke Test"
9. **Placeholder portraits.** All 26 quickstart builds and the creation Portrait step use `portrait.placeholder-1..7`, which are plain colour blocks (`PortraitLibrary`). Only the three companions have real portraits.
10. **Shared class features are worded several ways for the same rule:** "Your Perception rank rises to expert", "Your proficiency rank for Perception increases to expert", "...proficiency rises to master". This is style only.
11. **Choices to confirm:**
    - "Gerardsday" for Felix's courier day.
    - Removing the blessing and comfort sourcing notes outright, rather than keeping them as a marker.
12. **Two small notes:**
    - `settings.night-before` `barkLine` is `Wren: "Harrow. ..."`. It contains ": " on purpose: it's posted as a story message with its speaker, not a bark component.
    - The keyword "AC" is on both `ency.armor-class` and `ency.calendar`, but keywords of two letters never link, so it's harmless. `ency.how-to-play` has no keywords.

## Checks that found nothing

- **The Prisoner's true name:** it appears nowhere under `Assets/_Project` (Data, Dialogue, Code, ids included).
- **Paizo setting names** (Golarion places, gods, organisations; about 90 names checked): none. The Credits line saying the game isn't published by Paizo is the intended legal notice.
- **Romance or sexual content:** none. The only matches were a priest's breast sigil and "lustrous" adamantine.
- **Yarn narration lines containing ":":** none. Every "Name:" prefix is a real speaker, 92 distinct speakers.
- **Options with ":" outside a bracketed check:** none.
- **Bark lines with ": "** (Barks, BarkPairs): none.
- **Spacing and punctuation in Data and Yarn:** no double spaces, spaces before punctuation, missing spaces after full stops, unbalanced brackets, or odd straight quotes. The UI hits were all deliberate padding in formatted HUD strings, or parser noise from nested interpolated strings.
- **Doubled words:** only "and and" (fixed). "one one-handed" is correct.
- **Spelling:** Word knew all but 599 of 15,947 words. Those were names, PF2e terms, British spellings, credit handles and code identifiers, apart from "Pistoler" (fixed).
  - Name variants checked: Corrin, Faelith, Nettie, Gorrin and Tobiah are ancestry sample names, not misspellings.
  - "Compac" and "fo" are the 60-character cut-off notice names, which are never shown.
  - Key names are steady: Silverdell 92, Deepdelve 38, Ravensmoor 62, Thornvale 25, Dellwood 17, Silverrun 15, Clearspring 11, Lowmere 26, Leaffall 26, Ironvein 64, Fennimore 41, Blackwood 94, Tobin 151, Vettel 66, Harrow 71, Penn 121. The seven saints' weekdays are all spelled one way.
- **Placeholder words in player text** ("TODO", "TBD", "FIXME", "placeholder", "Lorem", "xxx", "???"): none.
  - "test" appears only in real lines (Rook's test, Tobs' "Is this a test?", the Goblin Song feat) and the test content in item 8 above.
- **Empty or default descriptions** in shown types (items, feats, spells, conditions, actions, traits, classes, ancestries, heritages, backgrounds, subclasses, domains, saints, factions, creatures): none. The shortest are deliberate ("Get up from prone.").
- **Encyclopedia links:**
  - Links are automatic: keywords become `<link="ency.x">` at runtime, so there is no hand-written link syntax to break.
  - Every `ency.*` id referenced from data, Yarn or code exists (75 pages).
  - Every page's `unlock` flag and section flags exist.
  - No file name differs from its id.
- **Images referenced by data:** the 4 atlas maps exist under `Art/Maps/Atlas/Resources/Atlas/`. Every build portrait id resolves (the companions' files, plus `placeholder-1..7` in `PortraitLibrary`).
- **Writers' tags that `ShownText` already handles** ("FF-2 (draft):" on people, "FF-A (draft):" on individuals): not shown. People pages are built from role, home and work, not the description.

## Part B: the owner's calls (2026-12-20)

These five items were settled under the owner's standing "go with the recommendation" rule (items 1, 2, 3, 5 and 7 above).

**The patch:**
- Run `node C:\Users\antho\AppData\Local\Temp\claude\s\905254716342\scratchpad\r6\sweep-b.js C:\Users\antho\CRPG [dry]` **after** `sweep.js`, not before: `sweep.js` expects "Warpriest’s Armor".
- It changes 118 files and adds 1 new one.
- Every exact target must be found once, or it stops before writing anything.
- JSON files must still parse.
- No ids, data keys or Yarn commands change.

**Checks run:**
- Both patches were applied to a scratch copy of `Assets/_Project`.
- The Rules, Data, Game, Unity, UI and EditMode-test assemblies were compiled offline, with no errors.
- The only errors in the test assembly were in another helper's `Tests/EditMode/World/CameraSpotAreaTests.cs`. It refers to new `CameraSpots`/`QualityBar` members, and the offline build only has the editor assembly from Unity's last build (it doesn't compile the editor code), so they look missing. Those errors are not from this patch.
- The tests have not been run yet; that needs Unity.

### B1. British house spelling

**The pass:** a US→British word list (`r6/brit.js`) covers armour, colour, favour, honour, defence, centre, grey, traveller, duelling, marvellous, manoeuvre, vigour, vapour, mould, -lled and so on.
- Case is kept.
- `-ize` is left alone; Oxford spelling allows it.
- Only display keys change: name, description, text, title, short, requirements, trigger, targets, loreFacts, edicts, anathema, wants, backstory and similar.
- Keys and ids are never touched: `category`, `itemType`, `loreTopic`, ids, flags and Yarn commands such as `<<mark favor>>` stay.
- Creature ability and Strike names are skipped, because they build action ids (`ability.<creature>.<name>`).

**Scope** (`r6/scope.js`):
- Every condition, action, trait, background, domain and affliction.
- The Fighter, Rogue, Cleric, Sorcerer and Wizard: the class, its level 1–3 class features and its subclasses.
- Human, Dwarf, Elf and Halfling, with their heritages.
- Level 1–3 feats of those classes and ancestries, plus general and skill feats.
- Spells of rank 2 or lower.
- Every item the world hands out: anything named in shops, loot, builds, quests or dialogue.
- All 75 Encyclopedia pages.
- The story data: creatures, saints, factions, companions, individuals, and the one Yarn line ("you owe her a favour").

**Result:**
- 122 words in 97 strings, in 88 data files.
- Example names: Leather Armour, Hide Armour, Studded Leather Armour, Mystic Armour, Armour Proficiency, Duelling Parry, Dizzying Colours, Noxious Vapours, Hooded Travelling Cloak, Marvellous Mount, Telekinetic Manoeuvre, Warpriest's Armour.
- **The mixed Encyclopedia pages are fixed.** Every page is British now; the rules page is titled "Armour Class".
- **Keywords keep the US form and gain a British twin** ("Armor Class" + "Armour Class"), so text still in US spelling keeps linking.

**UI and combat strings:**
- "Armour Class" in the AC breakdown, and "from armour" for Speed.
- The "Armour" inventory slot, and "light armour · AC +n".
- "favoured weapon" and "Own colours" in creation.
- "its armour breaks" in the combat log.
- The Duelling Parry action's name and "takes a duelling stance". It's a code constant, so it now matches the feat's name.
- "armour check penalty (...)" in the rules breakdown.

**Left for after 0.1.11 (with counts):**
- **772 US-spelled words in 412 data files outside the level 1–3 scope:** Items 292, ClassFeatures 203, Feats 177, Spells 63, Subclasses 21, Classes 5, Heritages 5, Creature ability names 4, Saints 4, Ancestries 2. Run the same pass with a wider scope when it's time.
- **About 15 code literals, left on purpose:**
  - `"{data.Name} isn't armor."`: two EditMode tests assert it.
  - The appearance sections "Colors", "Hair color" and "eye color": a PlayMode test asserts "Colors" and "Hair color".
  - The developer-only "Mark: favor" button.
  - Data-check messages in `LookGenerator`.
  - "Dexterity (capped at ...)" and the like, which need no change.

### B2. One speaker label per person

**Labels used now:** Sergeant Moss, Goodwife Pike, Brunna, Dace, Lady Thorne, Master Brack, Master Penn, Pip. That's 127 lines relabelled, from these old labels:

| Old label | Lines |
|---|---|
| Osric Penn | 28 |
| Sergeant Ada Moss | 27 |
| Master Osric Penn | 13 |
| Goodwife Agna Pike | 13 |
| Lady Elinor Thorne | 12 |
| Brunna Ironvein | 12 |
| Master Ludo Brack | 8 |
| Pip Coombs | 7 |
| Dace Hollin | 6 |
| Ludo Brack | 1 |

**Mapping checked:** the speaker label isn't a key.
- `PortraitLibrary` finds a portrait by any name in its `speakers`, and every new label was already there. The script stops if one isn't.
- `ConversationFacing` finds the person in the scene through `SpeakerNames.Match`. "Lady Thorne" against "Lady Elinor Thorne" is a first-and-last-word match, and "Brunna" against "Brunna Ironvein" is a first-name match.
- "Osric Penn" did **not** match "Master Osric Penn" before. "Master Penn" now does, so Penn now turns to face the party when he speaks.
- Voice cues only exist for Wren, Tobs, Vance and Rook.
- The topic files' `speaker` (the source the Ask-about generator reads) changed to match.
- Full names stay on the Encyclopedia and People pages and in first-meeting narration.
- `Dialogue/Test` is untouched.

### B3. Duplicate faction pages merged

**Which page is real:** the faction pages (`ency.faction.order-of-the-pyre`, `ency.faction.hollow-banners`, from 2026-12-05) are older than the world pages (2026-12-18), so they stay the real pages. `ency.ashen-order` and `ency.hollow-banners` now carry `"aliasOf"`. Neither id is deleted or reused.

**The alias mechanism (new, minimal):** `EncyclopediaEntryData.AliasOf`, checked to name another `ency.*` page.
- A merged page adds its text, and its open sections, to the target page, but only once its own unlock flag is set. The Hollow Banners' extra lines still wait for `flag.m2-thorne-met`, and "Who paid them" for `flag.m5-evidence-found`.
- Its keywords link to the target.
- Its id still finds the target through `Find`, `PageAbout` and the new `Encyclopedia.Resolve`, so links and old saves keep working.
- If a target is ever missing, the page stays a page of its own, so nothing is lost.

**Text trimmed** where the world page repeated the faction description:
- Ashen Order: "Founded at Stonehaven about 700 AC, they wear grey bordered with red. ..."
- Hollow Banners: "Their ranks are deserters and soldiers turned off unpaid after the war."

**Category:** the Ashen Order now lists under Factions (it was "Magic and the Law" as a world page).

**Test:** `Tests/EditMode/Game/EncyclopediaMergeTests.cs` checks that each merged page is one page, that the old id finds it, that both texts are there, that the keywords link to it, and that the text waits for the old flags.

**Small follow-up:** an old save's "Recently found" list may still hold `ency.ashen-order`. It now opens the faction page, which could then be listed twice. `EncyclopediaView` could add a `Distinct` by page id; that's UI code, not in this patch.

### B4. Teen tone for gory wording that can be reached now

**What's reachable now:**
- The Encyclopedia lists every item, and every spell and feat where `EngineSupport.IsBuilt` is true.
- Players reach levels 1–3, and every class and ancestry is player-selectable from release 1.

**Softened (names kept):**
- `spell.ghoulish-cravings` (rank 2, built): "bite a corpse" → "gnaw at a fallen body".
- `spell.peaceful-rest` (rank 2, built): "touched corpse… maggots" → "touched body… ordinary pests leave it alone".
- `item.vorpal` (Encyclopedia): "it is decapitated" → "the blow is fatal to any creature that needs its head to live".
- `item.timeless-salts` (Encyclopedia): "maggots or moths" → "moths and other pests".

**Not reachable now, left for later:**
- Spells: `mask-of-terror` (rank 7, "bloody-fanged"), `wall-of-flesh` (5), `talking-corpse` (4), `drop-dead` (5), `regenerate` (7, "severed"), `impaling-spike` (5). All are unbuilt and above rank 2.
- Feats: `bloody-blows` (5), `bloody-debilitation` (12), `bloody-denial` (14), `flesh-wound` (12), and `bleed-out` (level 2 but unbuilt). Unbuilt feats are hidden from the feat lists and the Encyclopedia.
- `feature.commander.bloody-guillotine`: a legendary tactic at a high level; the name stays.
- `subclass.animist.crafter-in-the-vault` lists the PF2e spell name "beheading buzz saw". Names stay, as decided.

### B5. Draft markers never show in the Encyclopedia

- `Encyclopedia.Page` now passes the page text through `Crpg.Game.Text.ShownText.Of`.
- `item.fletch-tally`'s page now reads "A folded tally...", and the 22 " Draft." items show clean.
- Test: `EncyclopediaMergeTests.NoOpenPage_ShowsAWritersDraftMarker`.
