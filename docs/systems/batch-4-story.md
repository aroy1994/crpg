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
3. **The Breach dressing:** rebuild it from the Elder kit only (see T-2 above and `elder-age-look.md`): smooth pillars, scraped cartouches, three ward-stone states, the breach edge. Remove dungeon-pack brick and any carved pillars or faces from the Breach.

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
- **Duskwalkers (W16, optional flavor):** a duskwalker player or NPC draws extra suspicion and a line or two from Rook ("what walks back from the Gate may not be what left"). Reedfolk, dragonblood and duskwalker are world and data only, not player choices. Lore: `docs/world/ancestries-and-cultures.md`.

## Lore pack (added 2026-12-12, owner-approved; read before T-4)
Seven approved lore docs are now in `docs/world/`. Use them in every remaining task:
- **`readables.md`:** 18 finished in-game texts (R1–R18): the sealed order, the list of the dead, the Pyre proclamation, Vance's commission, the notice board, Coombs's log, the saboteur's note, Blackwood's orders, Vane's letter, the paymaster's ledger, the powder bill, Penn's ledger, the tithe claim, Elsa Reed's notes, the Vigil inscriptions, Vance's field notes, the miners' prayer, the Lowmere marker. **Use the text as written**, as `readable.*` items placed where each entry says. If T-3 already wrote a version of R1 (the sealed order), replace it with this text.
- **`silverdell-life.md`:** shopkeepers (Nell Hesketh, Barnaby Crook, Durgan Ironvein, Ludo Brack, Agna Pike, Wat Cobb), townsfolk (Old Hamm, Hester and Pip Coombs, Hettie Larch, Brother Kell, Sergeant Ada Moss, Lark and others), 12 rumors, street chatter and the daily rhythm. Use them for barks, the Lucky Strike, shops and the townsfolk placed in T-2.
- **`bestiary-lore.md`:** in-world creature names for the HUD (tunnel rats, rubble crawlers, the Touched, ward-wraiths, the Touched horror) and **Recall Knowledge facts**. Change display names only; never IDs. The Vigil can be calmed with the closed-ring sign or St. Corvin's rites.
- **`elder-age-look.md`:** the Breach's art direction. **Ward stones have three states (intact, cracked, broken)**; add the cracked state to the T-2 kit if it's missing. The breach edge is the key shot.
- **`heraldry-and-symbols.md`:** every banner, seal and badge with colors; check the T-2 banners and seals against it.
- **`calendar-coin-customs.md`:** dates (the blast is 3 Leaffall, 812 AC), weekday and month names, coin names in dialogue (penny, shilling, crown, sovereign; the UI may keep cp/sp/gp/pp), Raven silver, oaths and sayings. Corvin's Night (1 Frostfall) may fall during the story: a short solemn town moment is welcome.
- **`the-thornvale.md`:** places for side quests: the Burnt Mill on the Ravensmoor road (S4; where Harrow delivered the powder), Reed's Hollow at the woods' edge (S5), Lowmere's ruins (C1), Saint's Ford (the Bishop).
- Name changes to respect: the archbishop of Kingsbridge is **Ambrose Crane** (not Matthias Crane); the Order of the Pyre is now **the Ashen Order** (display names only).

## Mark favors and gifts (PM defaults; the owner may change them)
- **Favors** (offered by whispers in dialogue or combat; each accepted favor is `mark.favor`, +3):
  - **Second Chance:** reroll a just-failed check (fortune).
  - **Whispered Secret:** reveal one hidden dialogue option or an NPC's secret.
  - **Cold Surge:** your next Strike or spell this turn deals an extra 1d6 void damage.
- **Gifts** (lasting; `mark.gift`, +10):
  - **Breaking the ward (M6):** *Unwritten Sight*: darkvision, and once per day ask the Mark a question (a Whispered Secret with no Mark score cost).
  - **First dream, if accepted:** *Hollow Strength*: +1 status bonus to Intimidation, and the [The Mark] option in some conversations.
- Mending the ward (M6) and St. Corvin's rite (S3) count as **rites** (`mark.rite`, −5) and give the **Vigil's Blessing** (+1 status bonus to saves against occult effects).
- Build these as data (feats or effects) with the existing systems; fact-check anything that borrows a rules element.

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

## T-4 Main quest in town (M2, M4)
- Quest data (`quest.unwritten-door` with stages) and Yarn for Lady Thorne, Rook (questioning and the first suspicion check), Brunna, Captain Hale (**Wren joins**), Osric Penn, Father Tobin, Sir Garrick Vane's visit, and **Vance joining**.
- Any-two-of-three leads logic; journal entries for every stage.
- **The first dream** after the first rest in M4 (offers the *Hollow Strength* gift).
- Town NPC "bark" lines (one-liners when clicked) for ordinary townsfolk, reacting to the blast, the player's reputation and the mark's stage.
- **Done when:** M2 and M4 play through with every choice working; tests for the quest logic; pushed.

## T-5 The mine (M3, M5)
- **Upper Workings:** trapped-miner rescues (a timed choice using the party clock or turns), saboteur fights, **Tobs's rescue and joining**, clues.
- **Deep Works:** flooded galleries (difficult terrain), the hideout, **Mags Vettel** (fight, bribe or talk down), the evidence room (items with IDs: orders, silver, Vane's letter, the paymaster's ledger), the captured Banner, and **Tobs's secret** with its three outcomes.
- Encounters rebalanced to the outline's levels; loot fitting levels 1–3.
- **Done when:** both levels play through with every branch; pushed.

## T-6 The Breach and the finale (M6, M7)
- **Breach:** the Touched, the Vigil's ghosts (fight or reason; Father Tobin's rite knowledge as a bonus or an extra option), Vance's fragment, the **final fight**, the **ward choice** (mend → rite + Vigil's Blessing; break → *Unwritten Sight* gift).
- **Finale:** Bishop Anselm arrives; the four claimants; **the proof choice** with all consequences (standing, flags, Wren leaving or turning hostile on "sell to Blackwood", a final fight if she turns), **Rook's verdict** (outcomes by suspicion stage and choices), the **epilogue dream**, and an end screen with a short summary of the player's choices ("The story continues…").
- **Done when:** every ending is reachable; pushed.

## T-7 Companion quests (C1–C3), interjections and banter
- C1 Wren (Edwin Harrow in Vane's guard; duel, justice or letting go; needs Loyal), C2 Tobs (families, the fuse-lighter; testify, revenge or run), C3 Vance (the Elder text, the arcane gift, first part only).
- Confrontation scenes for each companion (S-6 hook), written for real now.
- Interjections in every main conversation where they fit, and ~12 banter exchanges.
- **Done when:** each quest and confrontation plays; pushed.

## T-8 Side quests (S1–S6)
- S1 Powder and Lies, S2 Paper Debts, S3 The Quiet Sleep (by implication only: the sleepers are still and cold, nothing more), S4 Old Soldiers (scaled side content on the Ravensmoor road: add a small road area to Silverdell or a new scene), S5 The Witch at the Woods' Edge (Elsa Reed; a small woods'-edge area), S6 The Tithe Barn.
- Each with journal entries, rewards, standing changes and at least one companion reaction.
- **Done when:** each side quest plays through every outcome; pushed.

## T-9 Balance and full playthrough
- XP so the party reaches level 2 around the end of the Upper Workings and level 3 before the Breach (whatever side quests the player does); adjust quest XP rewards, not the leveling table.
- Merchants' stock and prices for levels 1–3; loot tables.
- **Automated playthrough tests:** scripted runs through the main quest for each proof choice and both ward choices (fights auto-resolved by AI on both sides is fine), checking flags, journal state and that saves load at every quest stage.
- Write `docs/story/choices-and-flags.md` (every choice, its standing changes, the flags it sets, what reads them).
- **Done when:** all runs pass; pushed; `docs/batch-4-summary.md` written with screenshots of the opening, a town conversation, the mine, the Breach and the end screen.
