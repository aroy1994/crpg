# System Doc: Batch 4, the Story Build (2026-12-12)

Turn the approved quest outline (`docs/story/quest-outline.md`) into the playable first release story: the opening, the main quest M1–M7, three companion quests, six side quests, and the art to stage them. Read the outline and `docs/world/*.md` first.

**Run rules:** the "Overnight rules" in `docs/systems/overnight-1.md` (no waiting for an OK, no stopping to ask, "Questions for the owner" in each Result, push after every task, `[!]` and move on if blocked). This batch is long: commit often. Finish with `docs/batch-4-summary.md`, including **a flowchart of every story choice and the flags it sets** (`docs/story/choices-and-flags.md`).

Where this spec says "PM default", the project manager chose it; build it with numbers in data.

## Writing rules (apply to every line of dialogue)
- **Tone:** hopeful but scarred. Mostly serious; warmth and dry wit come from characters, never from mocking the world. **Teen:** darkness by implication, no gore. **No romance, no sexual content, no innuendo.**
- **Original words only.** No Paizo setting names or text. Our names only (see the world docs and the Glossary terms used there).
- **Voices:**
  - **Lady Elinor Thorne:** proud, tired, precise; debts have taught her to count every word.
  - **Inquisitor Matthias Rook:** cold, methodical, never raises his voice; asks the same question twice.
  - **Brunna Ironvein:** blunt dwarf guildmaster; grief comes out as anger.
  - **Osric Penn:** smooth banker's agent; polite, evasive, everything has a price.
  - **Sir Garrick Vane:** courteous, charming, threatening only by implication.
  - **Father Tobin:** gentle, frightened of what came out of the mine, steady when it counts.
  - **Captain Hale:** practical veteran, money first, decent underneath.
  - **Wren:** steady, dry humor, tired of war but not of doing right.
  - **Tobs:** quick, funny, evasive, guilty.
  - **Vance:** brilliant, charming, hungry for knowledge; never quite answers a moral question.
  - **[The Mark] (the Prisoner; his true name is never shown):** few words, intimate, patient, always offering; never threatens outright.
- **Length:** most lines under 30 words; most conversations under 25 nodes. Every important conversation offers at least one choice that a companion reacts to.
- **Checks:** label as "[Skill DC N]". **PM default DCs:** use the GM Core DC-by-level table (fact-check on AoN) for the area's level; "hard" checks +2, "easy" −2. Failed checks are final unless tagged `#retry_on_improve`.
- **Standing:** use the 4-6 named amounts; a typical choice moves a faction or person ±5, a major choice ±10 to ±15; morality ±5 for most choices, ±10 for major ones. Document every change in `choices-and-flags.md`.
- Write a short **companion interjection** wherever a companion would obviously have something to say.

## Review fixes (2026-12-12; read before continuing; applies to T-4 onward)
An independent review of the docs found problems. The world docs in `docs/world/` and `docs/story/quest-outline.md` are now fixed; **re-read them**. Summary of what changes for the build:

**Fix first (things already built in T-2 and T-3):**
1. **Sealed order:** Lady Thorne's seal is **green wax with three thorns** (not red). Replace the `item.sealed-order` description and any Yarn mention, and make it readable with R1's exact text (`readable.thorne-order`).
2. **The Prisoner's name:** "Vaelthas" must never appear in anything the player can read (dialogue, speaker labels, journal, item text, HUD, end screen). Internal IDs, data notes and comments are fine. Search the Yarn and data now and again at T-9.
3. **The Breach dressing:** `docs/art/prop-kit.md` shows T-2 built the old look (masonry, carved pillars, a stepped arch, a two-leaf door with a disc lock, relief panels, two ward-stone states). Replace them with the Elder kit in `elder-age-look.md`: a full **ring arch**, **smooth** pillars with a spiral ward-light channel, **seamless** panels, a **round one-piece door** with the closed ring (plus a cracked-open variant), **three ward-stone states**, and the six missing pieces (scraped cartouche, script band, ring floor tiles plus a cracked variant, warden alcove with a smooth mask, dark well, breach edge). No faces, no tool marks, no dungeon-pack brick in the Breach. Update `prop-kit.md`.

**Story changes (all within the approved outline; see `quest-outline.md`):**
- **Wren always joins:** Lady Thorne sends the player to the Grey Company camp in M2. Hale's lead becomes what his scouts saw. Wren stays recruitable at the camp until M7.
- **Penn doesn't volunteer the debt sale:** the lead comes from Ludo Brack or Hettie Larch; Penn admits it only on a check.
- **Rook** was already at Saint's Ford, arrives the next day and holds hearings in Father Tobin's chapel; M2's suspicion check is a **close look at the player's hand**.
- Lady Thorne names the deadline (debts due on the last Saints' Day). Brunna's crews open the mine gate once two leads are done.
- **Refusals:** leaving Tobs (rescued later by Brunna's crew; recruitable at the camp), refusing Vance (he goes down anyway; `flag.vance-refused`), taking Vane's coin (flag; Wren disapproves; Vane remembers in M7).
- **The saboteurs are trapped** (the Elder wall made the blast far bigger and brought down the old shaft). Tobs knows the mine because he worked weeks as a mucker to scout it.
- **Powder trail:** Pratt → **Jem Tarrow** (Diggings pawnbroker and fence) → Captain Harrow → the Burnt Mill → Vettel. S1 ends with Tarrow, who can name Harrow.
- **Vettel** kept Vane's letter ("I keep what I'm told to burn"); alive, she's a witness for M7. The saboteur's note is signed "— Mags".
- **Payoffs:** saved miners appear in town and can testify; taking the ward fragment starts C3 and makes reasoning with the Vigil harder; reasoning with the Vigil gives S3's rite item, fighting gives loot; Tobs as witness or leverage (two options).
- **Vigil:** Diplomacy works only after the rite, the closed-ring sign or Vance's reading; Tobin's line to clerics of St. Corvin.
- **M7:** a factor sent by Dame Constance Fennimore represents the bank; Bishop Anselm is seeded earlier (S6 steward, a letter to Tobin, rumor 6). Wren fights on "sell to Blackwood" only if Uneasy or worse; otherwise she leaves. **Three epilogue dreams** (broke the ward, mended it, high Mark score).
- **Vance on breaking the ward:** disapproves, unless he took the fragment first (then approves).
- **First dream:** on the first rest after M4 begins.
- **Opening lines by background** for why Lady Thorne trusted the player (T-3 follow-up: add if missing).
- **Townsfolk never say "Vigil" or "ward stone":** they say "the ring-people", "the old watchers", "the ring-stones". Rumors 8–9 and Tully's fake relics only after M6.
- **Wren's Lowmere marker** is a charcoal rubbing she carries (`readable.lowmere-rubbing`); no Lowmere scene in this release (unless the owner decides otherwise).
- **Respec trainer:** a Grey Company drillmaster at Hale's camp.
- **Final fight:** add ward-wraiths so it's severe for a level 3 party (a level 5 creature alone is only moderate); check the budget.
- **Mark favor and gift fixes:** Cold Surge deals void damage, which doesn't hurt the Vigil's undead: keep that, and have the Mark comment on it. Unwritten Sight: a character who already has darkvision gets a +1 status bonus to Perception in darkness instead.

**Owner decisions (2026-12-12, all approved; build these):**
- **Rename "the Order of the Pyre" to "the Ashen Order"** (short "the Ashen"; "Ashen inquisitor"; the Pyre House is now the Ash House). **Keep the ID `faction.order-of-the-pyre`** and other IDs such as `readable.pyre-proclamation`; change every display name, description, Yarn line and item text in data and dialogue. The motto "Ash is honest" and the flaming-sword arms stay.
- **The Mark:** starts at **10** when the player is marked (M1); Faint is **faintly visible on a close look** (the M2 hand check and the existing Deception hook work at Faint). Plan the favor offers so always accepting ends the release in Marked (45+) and never accepting stays Faint. Unwritten Sight's daily question costs +1 Mark. Update `settings.standing.json` and anything that assumed Faint is invisible.
- **Reputation:** turn on `faction.house-fennimore`, `faction.greenwardens` and `faction.collegium` for the first release (Standing tab, notes, standing changes in S2, S5, M4/C3 and M7).
- **M7:** Factor **Lucan Teague** (new individual, House Fennimore) represents the bank; Baron Harwick sends a rider and letter when the Free Lords rally; **proof strength** from Vettel alive, Tobs testifying, Penn's ledger, Jem Tarrow's confession and a saved miner's testimony; **Vane and Harrow endings** by proof choice; **Rook's verdict** Cleared / Watched / Denounced. Exact rules are in `docs/story/quest-outline.md` (M7).
- **Clerics and the Mark:** warning tag on Mark offers for clerics whose saint's anathema forbids such bargains; accepting breaks anathema with the Remaster's consequences (fact-check on AoN) until the player atones with Father Tobin (a short atonement option). Extra lines from Rook, Tobin and Vance by the player's tradition and saint.
- **Companion quests:** Tobs's and Vance's start from the story; approval decides their best ending. Wren's needs Loyal.
- **Wren** is about 40, **Harrow** about 55. No Lowmere scene this release.
- **Scale** stays: 1 unit = 5 ft for rules, 1 m for art.
**Pending owner decisions (build the PM default below unless this section is updated):**
- **Clerics and the Mark:** three strikes, in data. Each accepted favor is one strike; a gift is three. A warning line from the saint at strikes one and two. At three, the cleric loses their divine font and divine spells until **Father Tobin's atonement** (a day on the party clock and the Remaster atone ritual's cost: fact-check it on the Archives of Nethys). Affects clerics of **St. Corvin and St. Hilde** only; a St. Morwen cleric is encouraged instead. Fact-check the cleric anathema rule wording.
- **Proof strength thresholds:** 0–1 **thin** (Blackwood's people call it forgery; rewards and standing gains halved; Vane walks whatever the choice) · 2–3 **solid** (outcomes as written) · 4–5 **strong** (one extra consequence per choice: Harwick comes in person; the Bishop writes to Archbishop Ward, not Holt; the bank cancels the sale to Blackwood outright; Blackwood pays double and remembers).
- **Rook's verdict and the epilogue dreams:** use `docs/story/m7-drafts.md` **as a guide** (keep its beats and best lines; adjust to fit the built choices and Yarn).
- **Devoted moves:** leave the data slots empty until the owner decides (proposals are in the docs review).
- **Duskwalkers (W16, optional flavor):** a duskwalker player or NPC draws extra suspicion and a line or two from Rook ("what walks back from the Gate may not be what left"). Reedfolk, dragonblood and duskwalker are world and data only, not player choices. Lore: `docs/world/ancestries-and-cultures.md`.

## Lore pack (added 2026-12-12, owner-approved; read before T-4)
Approved lore docs are in `docs/world/`. Use them in every remaining task:
- **`readables.md`:** 18 finished in-game texts (R1–R18): the sealed order, the list of the dead, the Ashen proclamation, Vance's commission, the notice board, Coombs's log, the saboteur's note, Blackwood's orders, Vane's letter, the paymaster's ledger, the powder bill, Penn's ledger, the tithe claim, Elsa Reed's notes, the Vigil inscriptions, Vance's field notes, the miners' prayer, Wren's Lowmere rubbing. **Use the text as written**, as `readable.*` items placed where each entry says.
- **`silverdell-life.md`:** shopkeepers, townsfolk (Old Hamm, Hester and Pip Coombs, Hettie Larch, Brother Kell, Sergeant Ada Moss, Lark and others), 12 rumors (8 and 9 only after M6), street chatter and the daily rhythm.
- **`bestiary-lore.md`:** in-world creature names for the HUD and **Recall Knowledge facts** for every placed creature, including the Touched, the Vigil's works and the renamed abilities. Display names only; never IDs.
- **`elder-age-look.md`:** the Breach's art direction and the Elder kit list.
- **`heraldry-and-symbols.md`:** every banner, seal and badge with colors.
- **`calendar-coin-customs.md`:** dates (the blast is 3 Leaffall, 812 AC), coin names in dialogue (penny, shilling, crown, sovereign), Raven silver, oaths and sayings. A short solemn Corvin's Night moment (1 Frostfall) is welcome.
- **`the-thornvale.md`:** the Burnt Mill on the Ravensmoor road (S4), Reed's Hollow (S5), Saint's Ford (the Bishop). There is **no Lowmere scene** this release.
- **`ancestries-and-cultures.md`, `companions.md`, `starting-town-and-dungeon.md`, `religion-and-magic.md`:** current world facts (Ashen Order, ages, duskwalkers).
- Names: archbishop **Ambrose Crane**; **the Ashen Order** ("the Ashen", "an Ashen inquisitor", "one of the Ashen"; avoid the phrase "an Ashen man").

## Mark favors and gifts (PM defaults; the owner may change them)
- **Score:** starts at **10** on marking (M1). Favor `mark.favor` +3; gift `mark.gift` +10; rite `mark.rite` −5. **Plan about 8 favor offers across the release**, so always accepting ends near 54 (Marked) and never accepting stays Faint. **Claimed (70+) is for release 2**; Rook's verdict keys off suspicion and choices, not the Claimed stage.
- **Suspicion and the Mark:** the daily +2 in town applies **only from Spreading**; at Faint, suspicion moves only through close-look checks and choices. *(PM default pending owner confirmation; see the Decisions Log.)*
- **Favors** (offered in dialogue or combat):
  - **Second Chance:** reroll a just-failed check (fortune).
  - **Whispered Secret:** reveal one hidden dialogue option or an NPC's secret.
  - **Cold Surge:** your next Strike or spell this turn deals an extra 1d6 void damage. (It doesn't hurt the Vigil's undead: keep that, and let the Mark comment on it.)
- **Gifts:**
  - **First dream, if accepted:** *Hollow Strength*: +1 status bonus to Intimidation, and [The Mark] options in some conversations (each use still costs +3).
  - **Breaking the ward (M6):** *Unwritten Sight*: darkvision (or, if the character already has darkvision, a +1 status bonus to Perception in darkness), and once per day ask the Mark a question (a Whispered Secret costing **+1 Mark**).
- Mending the ward (M6) and St. Corvin's rite (S3) count as **rites** and give the **Vigil's Blessing** (+1 status bonus to saves against occult effects).
- **Clerics:** see "Owner decisions" above for how Mark offers interact with anathema.
- Build these as data with the existing systems; fact-check anything that borrows a rules element.

## Companion banter and Devoted moves
- **Banter (PM default):** short 2–4 line exchanges triggered by data (on entering an area the first time, after major choices, at rests), only between companions in the party. Write about 12 across the release.
- **Devoted moves:** still open; leave the data slots empty.

---

## T-1 Fading walls and mine terrain
- **Wall fading:** walls, roofs and props between the camera and any party member (or the hovered target) fade to a see-through dither, Owlcat-style, instead of being cut away. Works in all gameplay scenes, with a tunable distance and fade speed.
- **Difficult terrain** patches (rubble, mud, flood water) in the three mine scenes, using the A-3 terrain system.
- **Done when:** walls fade in town and mine; screenshots; pushed.

## T-2 Blender prop kit and world dressing (do right after T-1)
Build with Blender scripts (see CLAUDE.md, "Art tools"). Painted-style materials or vertex-color gradients that sit well next to the free dungeon pack under our lighting.
- **Mine:** timber supports and beams, rubble piles (3 sizes), collapsed-tunnel pieces, ore carts and rails, lanterns, ladders, barrels, crates, a winch, blasting-powder kegs, fuse cord coils.
- **Elder Age:** build exactly the kit in `docs/world/elder-age-look.md`: ring arch, **smooth** pillars (no capital, no carving, a spiral ward-light channel), plain panels with hairline seams, scraped cartouche panels, script bands, ring floor tiles (plus a cracked variant), ward stones in **three states** (intact, cracked, broken), the sealed round door (plus cracked-open), the warden alcove with a smooth mask, the dark well, and the breach edge. No faces, no tool marks. The Breach uses this kit only; the dungeon pack is for the mine.
- **Story props:** the sealed order (scroll with wax seal), strongbox, ledger, letters, Blackwood silver coins in a chest, Hollow Banner badge, chapel cots and candles, a tithe barn shell, market stall variants.
- **Town building kit (the owner says the world looks bare and blocky; this is a priority):** modular timber-frame walls, plaster panels, doors, shuttered windows, roofs (thatch and shingle), chimneys, porches, so Old Dell gets real houses, Thorne Manor, the chapel (with a bell tower), the mill (with a wheel), the Lucky Strike tavern, the assay house, the counting-house and the guildhall. **Boomtown pieces:** canvas tents, timber shacks, lean-tos, signboards, hitching rails, a mine-gate headframe.
- **Set dressing everywhere:** fences, walls, carts, wagons, sacks, firewood, tools, market goods, a well, troughs, barrels and crates, lanterns on posts, laundry lines, banners. **Nature:** rocks and boulders, stumps, logs, bushes, simple stylized trees (low-poly trunks with clumped leaf cards), grass and flower patches, mud puddles. Sculpt the ground (terrain or meshes) so nothing sits on a flat plane: paths, slopes, a river bank for the mill.
- **Lighting and life:** the dungeon and town-dusk lighting presets from A-1 in the real scenes; torches, windows that glow, chimney smoke and dust particles; a few idle townsfolk (Polytope + painted look + Kevin Iglesias idle and walk) standing, working or wandering on simple routes.
- Replace greybox props in the four story scenes with the kit (and the dungeon pack where it fits). Every key building and room in the outline should read as what it is from the game camera.
- **Done when:** the kit builds from scripts, the scenes use it, `docs/art/prop-kit.md` lists every prop, 4–6 screenshots from the game camera (Old Dell, the Diggings, the mine gate, a mine level, the Breach); pushed.

## T-3 The opening (M1)
- New scene or section for the **mine approach and blast**: arrival at the mine gate, Foreman Coombs's camp, the blast (camera shake, dust, light flash, sound if any is imported), the deep gallery with the carvings splitting, the cold rush and the Mark (a short in-engine sequence using Yarn and camera moves; no cinematic tools needed).
- **The escape:** a tutorial path to the surface with hints (movement, combat with a few vermin, helping an injured miner with Medicine or carrying), ending in a fade.
- **The chapel:** waking in the Chapel of St. Wendel with Father Tobin.
- Character creation (and Quick Start) leads straight into this.
- **Done when:** a new game plays from creation through the chapel; screenshots; pushed.

## T-4 Main quest in town (M2, M4) — done; fixes in T-4b (TASKS.md)

## T-5 The mine (M3, M5)
- **Upper Workings (M3):**
  - Trapped-miner rescues (a timed choice using the party clock or turns). Saved miners set flags, appear in town with barks, raise the Compact's standing, and one can testify (S1, proof strength).
  - Saboteur fights and clues (a Hollow Banner badge, fresh fuse cord, R7 signed "— Mags", R6 if not found earlier).
  - **Why the saboteurs are still below:** the "soft wall" was Elder stone; the blast was far bigger than planned and brought down their way out by the old shaft. They're trapped, short of food and silencing witnesses. Show it through clues and Vettel's words.
  - **Tobs:** trapped by the collapse; offers to guide the party if freed. He knows the mine because he hired on as a mucker weeks before to scout it. **If the player leaves him,** Brunna's crew digs him out later; he waits at the Grey Company camp and can be recruited, and M5 still names him.
  - Set `flag.m3-done` at the end (M4 starts from it).
- **Deep Works (M5):**
  - Flooded galleries (difficult terrain), the hideout, **Mags Vettel**: fight, bribe or talk her into surrendering. Alive and in custody she is a witness (proof strength). She kept Vane's letter: "I keep what I'm told to burn."
  - The evidence room: R8 orders, Raven silver, R9 Vane's letter, R10 the paymaster's ledger (names Harrow, for C1), each a `readable.*` or item with an ID.
  - **Tobs's secret:** a captured Banner names him (R10's "the halfling"). **Four outcomes:** **forgive**, **turn in**, **witness** (he testifies in M7; approval up if asked, down if forced) or **leverage** (approval down; one C2 ending locked).
- Encounters rebalanced to the outline's levels; loot for levels 1–3. Creatures shown by their bestiary names.
- **Done when:** both levels play through with every branch, including leaving Tobs; pushed.

## T-6 The Breach and the finale (M6, M7)
- **The Breach (M6):** built from the Elder kit only (see "Fix first").
  - **The Touched** (hollowlings, sluggards, the stood-up, Touched rats and crawlers) and **the Vigil's works** (ward-frame, the Hands, Vigil sentinels), all with their bestiary names and renamed abilities.
  - **The Vigil's ghosts:** fight or reason. Diplomacy works only once something lets the player be understood: Father Tobin's St. Corvin rite, the closed-ring sign (from Elsa Reed's notes, S5) or Vance's reading. Religion or Occultism checks help; a higher Mark makes it harder; taking the fragment makes it harder. **Reasoning** gives the item for S3's rite and one line of rendered speech; **fighting** gives loot and closes that option. Tobin's line to clerics of St. Corvin: the wardens are spirits to guide on, not undead to destroy.
  - The Vigil inscriptions (R15) and Vance's field notes (R16).
  - **Vance's fragment:** taking it starts C3, makes reasoning with the Vigil harder, sets `flag.ward-fragment-taken`.
  - **Final fight:** the Touched horror (state which stat block it uses) plus **ward-wraiths** (build a level 1–2 stat block from the GM Core tables if none fits) so the fight is **severe** for four level 3 characters; check the budget.
  - **Ward choice:** mend (rite, Vigil's Blessing) or break (*Unwritten Sight*). Vance disapproves of breaking it unless he took the fragment first.
- **The finale (M7):**
  - Claimants: Lady Thorne; **Bishop Anselm** (arrives from Saint's Ford, seeded earlier by S6's steward, a letter to Tobin and rumor 6); the bank (**Factor Lucan Teague**, sent by Dame Constance Fennimore; if S2 exposed Penn she already distrusts him, otherwise Penn stands beside Teague and R12 can expose him on the spot); **Sir Garrick Vane** for Blackwood. **Baron Harwick** sends a rider and a letter if the Free Lords rally.
  - **Proof strength:** one point each for Vettel alive, Tobs as witness, Penn's ledger (R12), Jem Tarrow's confession (S1) and a saved miner's testimony. Thresholds and their effects: see "Owner decisions".
  - **The proof choice** and its consequences (standing, flags). **Vane and Harrow:** Lady Thorne: Sergeant Ada Moss arrests them (or they flee if warned) · the Bishop: a Church court · the bank: quietly allowed to leave · Blackwood: they stay, smug.
  - **Wren on "sell to Blackwood":** fights only if Uneasy or worse; otherwise leaves, promising they'll meet again.
  - **Rook's verdict** (Cleared / Watched / Denounced; by suspicion and choices, not the Claimed stage). Use `docs/story/m7-drafts.md` (see "Owner decisions" for whether as written or as a guide). Never a trial, torture or pyre on screen.
  - **Epilogue dream, three versions** (broke the ward, mended it, Marked or higher), also in `docs/story/m7-drafts.md`. Always a promise, never a threat; never the true name.
  - End screen with a short summary of the player's choices ("The story continues…"); Corvin's Night lamps are a good backdrop.
- **Done when:** every ending is reachable; pushed.

## T-7 Companion quests (C1–C3), interjections and banter
- **C1 Wren, "The Burned Village"** (needs Loyal): Edwin Harrow (about 55; use the Raven knight stat block, `blackwood-knight`) captains Vane's guard in Silverdell. Wren shows her charcoal rubbing of the Lowmere marker (R18). End: a duel, Lady Thorne's justice, or letting it go. No Lowmere scene.
- **C2 Tobs, "What We Buried"** (after M5, if he stays): return the dead miners' Compact brass tags door by door, starting with Hester and Pip Coombs (the player may also give Hester the sealed order); find the Banner who lit the fuse knowing people were below. End: testify, revenge or run (the leverage outcome locks one).
- **C3 Vance, "The Locked Margin"** (starts in the Breach, `flag.ward-fragment-taken` or Vance's request): the Elder text and the player's mark; a short [The Mark] beat when he reads rings aloud; helping him unlocks a lasting arcane gift and pushes him further toward darkness. First part only.
- Confrontation scenes for each companion (S-6 hook), written for real.
- Interjections in every main conversation where they fit, and about 12 banter exchanges.
- **Devoted moves:** see "Owner decisions" (build them if approved there; otherwise leave the slots empty).
- **Done when:** each quest and confrontation plays; pushed.

## T-8 Side quests (S1–S6)
- **S1 Powder and Lies** (giver Brunna): Pratt's Supply (R11) → **Jem Tarrow**, a Diggings pawnbroker and fence who bought the powder for Captain Harrow. Tarrow can name Harrow (proof strength). Hand him to the Compact's guild justice or Lady Thorne's court.
- **S2 Paper Debts** (giver **Master Ludo Brack**, the assayer, who saw the sale figures and is frightened): Penn is selling Lady Thorne's debts to Blackwood. Steal or copy his ledger (R12); expose him, blackmail him, or take a cut. Exposing him changes M7 (Teague distrusts Penn).
- **S3 The Quiet Sleep** (giver Father Tobin): sleepers near the breach (by implication only: still and cold, nothing more). Cures: St. Corvin's rite (item from the Vigil's halls; a rite, −5 Mark and the Vigil's Blessing) or Elsa Reed's wakeroot remedy. **Third outcome:** help Rook lock them away, with its own standing changes.
- **S4 Old Soldiers** (giver Captain Hale): veteran bandits at **the Burnt Mill** on the Ravensmoor road; some are Wren's old comrades. Recruit, scatter or wipe out. Scaled side content; add a small road area.
- **S5 The Witch at the Woods' Edge** (giver Rook): find **Elsa Reed** at Reed's Hollow. It's also Rook's test of the player (he admits it if asked). Turn her in or hide her. Her notes (R14) carry the closed-ring sign, which helps with the Vigil in M6.
- **S6 The Tithe Barn** (small): the Bishop's steward claims Old Dell's tithe barn and mill (R13). Mediate, side with the Church, or side with the farmers. Tobs scorns the Church's claim; Wren favors a fair mediation. The steward seeds Bishop Anselm for M7.
- Each with journal entries, rewards, standing changes and at least one companion reaction.
- **Done when:** each side quest plays through every outcome; pushed.

## T-9 Balance and full playthrough
- XP so the party reaches level 2 around the end of the Upper Workings and level 3 before the Breach; adjust quest XP rewards, not the leveling table.
- Merchants' stock and prices for levels 1–3; loot tables.
- **Automated playthrough tests:** scripted runs through the main quest for each proof choice, each proof-strength band and both ward choices (fights auto-resolved is fine), checking flags, journal state and that saves load at every quest stage.
- **Checks:**
  - Search all Yarn, data and UI text: no "Vaelthas", no "Order of the Pyre" or "Pyre" display names, no "Matthias Crane", no townsfolk "Vigil" or "ward stone" before M6.
  - **Confirm on the Archives of Nethys** that the saints' domains **duty, repose, soul and toil** are Remaster domains (and their source), and that their focus spells are the Remaster versions. Note anything that isn't.
- Write `docs/story/choices-and-flags.md`: every choice, its standing changes, the flags it sets, what reads them. **It must include these flags, which later releases read:** proof choice · proof strength · ward mended or broken · Tobs forgiven, turned in, witness or leverage · Elsa hidden or handed over · Vane and Harrow alive, and where · Vettel alive · Penn exposed · Jem Tarrow's fate · the sleepers' cure · Old Soldiers outcome · tithe barn outcome · first-dream gift taken · ward fragment taken · Vance refused · Vane's coin taken · Rook's verdict · Brother Kell's path · the Mark score and stage at the end.
- **Done when:** all runs pass; pushed; `docs/batch-4-summary.md` written with screenshots of the opening, a town conversation, the mine, the Breach and the end screen.
