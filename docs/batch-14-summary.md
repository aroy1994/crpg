# Batch 14 summary (GG-0 to GG-9)

Spec: `docs/systems/batch-14.md`. **Renumbered:** the spec says build 0.1.8, but 0.1.7 went to the EE build and Batch 13 built 0.1.8, so this batch is **0.1.9** (Batch 15 will be 0.1.10).

## What was built
- **GG-0 Perception and awareness.** Enemies and townsfolk outside fights see in a cone and hear footsteps by surface. Light, rain and fog shorten both. They move from unaware to suspicious, searching and alert, shown as a "?" or "!" over their heads. A fight starts only when someone is alert.
- **GG-1 Sneaking.** The X key or the Sneak button: half speed and Avoid Notice (Player Core). Stealth is rolled for initiative. Party members can split up. Searchers call to each other.
- **GG-2 Patrols and sleep.** Encounters keep routines: camps with a watch, sleepers, lairs, patrols and wanderers. Sleepers wake on Perception −4 (Player Core: Unconscious). A searcher walks over, gives up and goes back, warier.
- **GG-3 Crime by the senses.**
  - Theft is seen only if someone can see it.
  - Pickpocketing while sneaking (Steal).
  - Night break-ins: a simple lock, DC 20, 3 successes. Each try may wake the household.
  - The night watch walks longer rounds.
- **GG-4 Stealth in the story.** Five routes, all optional, each with a journal objective:
  - Penn's ledger after hours.
  - Under Sir Garrick's window.
  - Following Nab Fletch (finds the fletching tally).
  - Vettel's hideout unseen.
  - The Ashen at night (Rook may see the Mark).
- **GG-5 Supply and demand.**
  - Stock runs out and restocks every 3 days.
  - Story events move prices and supply; scarcity adds 10%. Every price stays within ±25% of the rules price.
  - The assay-house silver board, with miners' barks when the price is high or low.
- **GG-6 Haggling and reputation.**
  - Haggle, Bluff and Lean on, once per item, against the GM Core level-based DC.
  - Friends get 5% off; enemies pay 10% more.
  - A keeper you robbed won't trade until you make amends.
  - Each keeper buys only what suits them.
- **GG-7 Money that matters.**
  - Costs of living are data.
  - The House Fennimore bank, through Master Penn:
    - deposits for a 2% fee;
    - one loan at a time, up to 5, 10 or 20 crowns by level, plus a tenth, due in 30 days;
    - a missed day costs standing.
  - "Interest" is never written.
- **GG-E The Encyclopedia.** A Journal tab with search, categories, Back and Forward.
  - Pages built from data: every condition, action, trait, built spell and feat, class, ancestry, heritage, background, item, saint and faction.
  - People once met, books once found, and creatures once faced (with what has been recalled about them).
  - 43 core-rules pages, and 31 drafted world pages that grow with the story.
  - Linked terms in the combat log, dialogue and the Library: hover for a definition, click to open.
- **GG-8 Fixes.**
  - The tree is off the lychgate roof (new `LychgateClearing` editor step).
  - The miners take Wendelsday off.
  - The hover tip uses the game font.
  - The Journal's tab row wraps instead of running off the panel.

## GG-9: Build 0.1.9, checks

**Build 0.1.9**
- `Builds/ChroniclesOfTellune-TheUnwrittenDoor-0.1.9-win64.zip` (1,113 MB).
- Copied to `C:\Users\antho\CRPG-Playtest\0.1.9\`, with the desktop shortcut "CRPG 0.1.9 playtest" and `PLAYTEST.txt` (what's new, what to play for, rough edges).
- The older playtest folders are untouched.
- `bundleVersion` is 0.1.9. That was the only ProjectSettings change.

| Check | Result |
|---|---|
| EditMode, all | 2,456: 2,453 passed, 1 failed, 2 skipped. The failure was GG-0's two notice sounds varying pitch by 10% (the audio rule is 5% at most). Fixed, and that test reran 1/1 |
| PlayMode, all (`-nographics`) | 313: 233 passed, 0 failed, 80 skipped (they need a screen) |
| Scripted playthrough, new game to the end screen | passed (PlaythroughSceneTests, in the PlayMode run) |
| Stealth routes | StealthStorySceneTests (5, each route to its end) and SneakSceneTests, in the PlayMode run |
| Old saves | OldBuildLoadTests (0.1.6 and 0.1.7 saves) passed; the new trade and encyclopedia sections are additive |
| Built player | 29 tests (the usual set plus StealthStorySceneTests and EncyclopediaSceneTests): 28 passed. The failure was a screen-only test that walked up to the opening's rat and waited for it to notice; since GG-0, noticing in the dark cave depends on the senses, so the test now attacks the rat after 3 s, as the shared fight helper does. Rerun: PlaytestReproTests 5/5 |
| Release smoke test | SMOKE PASS: new game, a fight, quicksave, Continue; 0 errors in the player log |
| Screenshots | `GG_Batch14` passed. Shots: `GG-9-1` lychgate clear of the tree, `GG-9-2` the smith with stock and haggling, `GG-9-3` sneaking at night, `gg-e-1..3` the Encyclopedia |

### Frame rate (release 0.1.9, 14:00, `-perfquick`)
0 errors in the tour. The FF-17 build was run straight after on the same laptop as a control: 0.1.9 is within 10% of it everywhere, so Batch 14's senses, routines and shops cost no measurable speed.

| Scene | Place | Medium avg / 1% low (0.1.9) | Same laptop, FF-17 build |
|---|---|---|---|
| Silverdell | arrival | 137 / 28 | 139 / 28 |
| Silverdell | Old Dell | 143 / 86 | 148 / 83 |
| Silverdell | The Diggings | 60 / 49 | 61 / 49 |
| Silverdell | The Dellwood | 144 / 54 | 146 / 56 |
| Silverdell | The Silverrun | 128 / 75 | 134 / 72 |
| Silverdell | Fields / Mine Hill | 139–166 | 151–169 |
| Chapel, mines, Breach, Burnt Mill | arrival | 143–214 | 146–218 |

The Diggings sits on the 60 target on Medium (52 on High), as in Batch 13; the arrival spot's 1% low (28) is the streaming hitch when the whole valley first loads.

### The r3 pieces
No new pieces since FF-18 (`CRPG-blender-out/r3/SUMMARY.md` is unchanged since 02:31 today, and all of it was imported in FF-18). MQ-1 and MQ-7 stay held.

## Wealth balance (GG-7)
- **What the party finds.** Batch 12's count was about 560 gp of creature loot and quest rewards, plus about 197 gp in world objects: roughly **757 gp** over levels 1–3.
- **The PF2e guideline.** Party treasure by level (GM Core, four characters) is 175 + 300 + 500 = **975 gp** for levels 1–3, so the game gives about 78% of it.
- **Selling halves it.** Gear sells for half, so the spendable total is lower. The new costs of living are small: about 1–2 sp a day for a bed and meals.
- **M7's pay-off varies widely.** The top payment is Duke Blackwood's double pay, 400 gp, for strong proof. The other sides pay 20–100 gp.
- **No tuning recommended now.** The levels 1–3 total sits a little under the guideline, which suits a town under strain. Shop prices stay within ±25% of the rules price.

## Text IDs for review (all draft)
- **Yarn:**
  - `GG4_Stealth.yarn` (GG4_ListenVane, GG4_AshenSees and the route nodes);
  - `C2_Tally` in `C2_Tobs.yarn`;
  - the `[Unseen]` option in `M5.yarn`;
  - `GG7_Bank.yarn`;
  - the bank line in `AskAbout.yarn` (Ask_OsricPenn_Menu).
- **Barks:** `bark.silver-high` and `bark.silver-low`, plus the noticing, woken-household and caught lines in `settings.stealth.json`.
- **Economy:** the event notes and keeper lines in `settings.economy.json`.
- **Item:** `item.fletch-tally`.
- **Encyclopedia:** the 31 world pages in `Data/Encyclopedia/world/` and the 43 rules pages in `Data/Encyclopedia/rules/`.

## Rulings (in settings, easy to tune)
1. **Waking from noise:** DC 10 for walking and DC 5 for running.
2. **Haggle shifts:** critical success −10%, success −5%, failure 0, critical failure +5%. Leaning on a keeper is remembered: +10% the next time.
3. **Reputation prices:** standing of +20 gives 5% off; −20 adds 10%.
4. **Pickpocketing:** +5 to the DC for a purse kept close. A purse holds 8–60 cp.
5. **Sight and hearing in poor conditions:** sight ×0.75 in dim light, ×0.6 in rain, ×0.4 in fog.

## Questions for the owner (each with a recommendation)
1. **The 31 drafted world pages** (there was no `docs/world/encyclopedia.md`). *Recommendation:* read the ring-people, the Mark and the Hollow Banners pages first. They touch the mystery, and are written to hint without answering.
2. **Encyclopedia links in tooltips, the character sheet, level-up and character creation.** Hover boxes can't hold links that can be clicked. *Recommendation:* add a "More (F1)" key that opens the page for whatever is under the cursor, in Batch 15.
   Answered 2026-12-18: yes: a "More (F1)" key (rebindable, Controls) opens the Encyclopedia page for whatever is under the pointer; hover boxes with a page say "More (F1)".
3. **A tavern shop.** "The tavern buys game and fish" needs one. *Recommendation:* make the Lucky Strike's keeper a merchant who buys food, game and fish and sells meals and drink.
   Answered 2026-12-18: yes: the Lucky Strike's keeper is a merchant (`merchant.lucky-strike`): meals and drink for sale, food, game and fish bought.
4. **The bathhouse, tithe and Collegium licence** have prices but nowhere to pay them. *Recommendation:* a chapel offering box for the tithe; the bathhouse and licence when those places get rooms.
   Answered 2026-12-18: the chapel's tithe box now (`act.chapel.tithe-box`, the tithe from `living.tithe`, +1 standing with the Church, once a day); the bathhouse and the licence wait for their rooms.
5. **Crouch and sleep poses.** Sneaking figures walk upright, and sleepers stand. *Recommendation:* add crouch-walk and lie-down clips when Mixamo clips are next fetched (MQ queue); nothing is blocked.
   Answered 2026-12-18: crouch-walk and lie-down clips come from the Mixamo download.
6. **Loan size.** The limits are 5, 10 and 20 crowns by level. *Recommendation:* keep them; they're about one good weapon at each level.
   Answered 2026-12-18: the loan limits stay at 5, 10 and 20 crowns.
7. **A street lamp near the market** looks as if it lies on its side in `GG-9-3`. *Recommendation:* the next batch checks whether it is a knocked-over lamp from a fight test or a misplaced post, and stands it up if it's the latter.
   Answered 2026-12-18: checked: the lamp stands upright. It is the post at the left edge of the frame, leaning only by the camera's perspective; every street lamp and lantern is placed with a turn about the vertical only, so no data changed.
8. **The Diggings frame rate** sits at 60 on Medium (963 draw calls, the most of any place). *Recommendation:* the draw-call pass Batch 13 suggested (batching the tents and shacks) in Batch 15 or before 1.0.
   Answered 2026-12-18: the Diggings draw-call pass happens before 1.0 (not in Batch 15).
