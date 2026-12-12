# Batch 4: summary (the story build)

All ten tasks (T-1 to T-9, plus T-4b) are done and pushed, in TASKS.md order. **Nothing is blocked.** The first
release's story now plays from a new game through the opening, the town, the mine, the Breach and the council to the end
screen. The three companion quests, six side quests and companion banter play around it. Each task's full Result line in
TASKS.md has the details and its own "Questions for the owner".

**Final test run:** EditMode 1228 passed, 1 skipped (the hand-run save-fixture writer). PlayMode 100 passed, 0 failed, 32 skipped (the editor-only screenshot runs and other hand-run tests).

## The story, in screenshots

| | |
|---|---|
| **The opening (M1):** the carvings split as the mine blows. ![](screenshots/T-3-1.png) | **A town conversation (M2):** Lady Thorne takes the player into her service. ![](screenshots/T-4-1.png) |
| **The mine (M3):** the trapped miners in the Upper Workings. ![](screenshots/T-5-1.png) | **The Breach (M6):** the Vigil's wardens. ![](screenshots/T-6-2.png) |
| **The end screen (M7):** one line per big choice. ![](screenshots/T-9-3.png) | **A side quest (S4):** Bea Holloway at the Burnt Mill. ![](screenshots/T-8-1.png) |

## What got done

| Task | What it delivers | Commits |
|---|---|---|
| T-1 Fading walls and mine terrain | Walls and roofs between the camera and the party fade; mine floors, rails and supports. | 7fc49d9 |
| T-2 Blender prop kit and world dressing | A scripted Blender kit of props (town, mine and, from T-6, 19 Elder Age pieces), placed through the greybox builder. | af5c553 |
| T-3 The opening (M1) | New game starts on the track to the Deepdelve: Coombs's camp, the blast, the deep gallery, Dace Hollin, the escape, waking in the chapel. | 7da6d1c |
| T-4, T-4b Main quest in town (M2, M4) | Lady Thorne, Rook's hearing, the four leads, Wren and the Grey Company, Vane's visit and offer, Vance, the first dream; then the docs-review fixes and the Ashen Order rename (all IDs kept). | 7ad09aa, e52205b |
| T-5 The mine (M3, M5) | The Upper Workings rescue and saboteurs, Tobs, the Deep Works, Mags Vettel's hideout and the Banner ledger. | d6c13bf, ae19bf1 |
| T-6 The Breach and the finale (M6, M7) | The Breach in the Elder kit, the Vigil (reasoned with or fought), the fragment, the horror, the ward mended or broken; the council, four ways to give the proof, Vane's and Harrow's fates, Wren, Rook's verdict, the last dream and the end screen. | f343515, 13af108 |
| T-7 Companion quests and banter | A data-driven banter system (12 exchanges). C1 Wren (Harrow), C2 Tobs (the brass tags and Fletch), C3 Vance (the locked margin, part one). Real confrontations for all three. | b95b10d |
| T-8 Side quests | S1 Powder and Lies, S2 Paper Debts, S3 The Quiet Sleep, S4 Old Soldiers (new Burnt Mill scene), S5 The Witch at the Woods' Edge, S6 The Tithe Barn. Every outcome tested. | e0ebadf |
| T-9 Balance and playthrough | Milestone XP on quest stages (level 2 at M3's end, level 3 at the Breach), three new shops, treasure on the story fights, four end-to-end playthroughs with real saves, a save/load at every quest stage, text and domain checks, Brother Kell's path, the end Mark flags, `docs/story/choices-and-flags.md`. | (this commit) |

**Packages:** none added.

**ProjectSettings changes:** EditorBuildSettings only. T-3 added `Opening_Deepdelve` and `Chapel_StWendel`; T-8 added
`Road_BurntMill`. Unity's churn in `ProjectSettings.asset` was reverted before every commit.

**Save format:** additive only, so no version bump and no migration:
- `banterSeen` in the quest section (T-7).
- Milestone XP is paid only when a stage's journal entry is new, so a loaded game never pays a stage twice (T-9).

**New engine pieces** (small, all data-driven):
- Story director: story triggers, staged scenes, fights and time from dialogue (T-3 to T-5).
- The anathema engine (T-6).
- The end screen (T-6).
- The banter content type (T-7).
- Stage XP (T-9).

**For later releases:** `docs/story/choices-and-flags.md` lists every flag a later release should read (proof, ward,
Tobs, Elsa, Vane, Harrow, Vettel, Penn, Tarrow, the sleepers, Old Soldiers, the tithe barn, the first dream, the
fragment, Vance, Vane's coin, Rook, Kell, the Mark at the end). It also has a generated table of 150 choices and 205
flags. Rebuild it after any dialogue change with `node Tools/Docs/choices-and-flags.js`.

## Rules checks (Archives of Nethys, Remaster)

- **Domains:** duty, repose, soul and toil are current, non-legacy entries from *Divine Mysteries*. Their focus spells match ours exactly (T-9).
- **Treasure:** GM Core Table 10-9: 175, 300 and 500 gp per level for four characters. The +1 weapon potency rune (level 2, 35 gp) and the striking rune (level 4, 65 gp) are confirmed.
- **Not confirmed this batch** (the Archives' list and search pages didn't render for the fetch tool): the prices of healing potions, scrolls, holy water and the lesser antidote. They were checked when first added, and are unchanged.

## Questions for the owner

The most important questions from the task Results (each Result has the full list):

1. **Milestone XP** (T-9): most of levels 2 and 3 come from story stages, because there are few fights. More fights, or keep it?
2. **Coin names in the UI** (T-9): the purse and shops show gp/sp; dialogue says crowns and shillings. Switch the UI?
3. **Scrolls in shops** (T-9): merchants can't stock a scroll of a given spell yet. Add that?
4. **Companion quests start by themselves** (T-7), because there's no "talk to a companion" action. Add one?
5. **The rewards for the proof** (T-6): Thorne 60 crowns, Church 40, bank 100, Blackwood 200 (400 with strong proof). With T-9's treasure this sits near the GM Core budget.
6. **Invented names to approve:**
   - T-7: Nab Fletch, the Coombs, Gerta Stone and Old Hamm families.
   - T-8: Pratt, Bea Holloway, Brother Osgood, Will Thatcher, and the sleepers Ossie, Bell and Carrow.
   - T-9: Dunstan, Sister Maud, Fennick.
7. **Brother Kell's path** (T-9) is my design (the Ashen or Tobin).
8. **Lighting:** the Breach (T-6-1) and the Burnt Mill (T-8-1) are dark in screenshots. Both are candidates for the art pass.

## For the Decisions Log

- Quest stages can carry milestone XP. The first release's XP budget is pinned by `BalanceTests`.
- Banter is content (`banter.*`); companion quests open through it.
- Side quests live in `Dialogue/Side`. Every outcome has a PlayMode test with forced checks.
- The flags later releases read are listed (and kept up to date) in `docs/story/choices-and-flags.md`.
