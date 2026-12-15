# Batch 9 summary: playtest copy, Meshy characters, Blender sets in the scenes, first look test, build 0.1.3

Batch 9 (AA-0 to AA-4) ran unattended on 2026-12-14. All five tasks are marked done and pushed. Each task's Result in `TASKS.md` has the details and its questions.

**The build to share:** `C:\Users\antho\CRPG\Builds\ChroniclesOfTellune-TheUnwrittenDoor-0.1.3-win64.zip` (828 MB, not in git). Unzip it and run `Crpg.exe`.

**The playtest copy:** `C:\\Users\\antho\\CRPG-Playtest\\0.1.3\\` (new), with the desktop shortcut **"CRPG 0.1.3 playtest"**. That shortcut opens 0.1.3. The 0.1.2 folder and its shortcut are still there, untouched, and both builds share your saves. The folder has a `PLAYTEST.txt` with what to look at. (The Batch 9 spec said never to write in the playtest folder after AA-0; your later instruction to refresh it at the end of each batch replaces that, and only a new version folder was added.)

**Read these first:**
- **The build grew from 125 MB to 828 MB zipped** (1.3 GB unzipped). Almost all of it is textures: every Blender-made model placed in AA-2 and every Meshy character brings 2048-pixel textures. Halving them would cut the build to roughly a third. Not changed (question 1 under AA-4).
- **Windows Defender closed the game when it was started with my test-folder argument.** I had named it `-dataFolder`, which is one of Unity's own launch arguments, and Defender treats a Unity game started with it as an attack (it logs "Behavior:Win32/CVE-2025-59489"). The argument is now `-saveRoot`. The game started normally (your shortcut) was never affected. The Defender history on this laptop shows about 14 such detections from my test starts tonight; they are these, and nothing was quarantined.
- **Nobody has watched the new characters move.** Walking, weapon grips and each clothes tint were checked in still pictures only.
- **The character model and texture files are only on this laptop** (git-ignored, like the other model files). On another computer every character falls back to its old stand-in.
- **Git LFS has about 45 MB left** of 1 GB.

## What changed

| Task | What it did |
|---|---|
| AA-0 | Build 0.1.2 copied to `C:\Users\antho\CRPG-Playtest\0.1.2\` with a desktop shortcut and `PLAYTEST.txt`. Tests got their own data folder, so nothing of yours is read or written by a test run. |
| AA-2 | The Blender-made sets are in the story scenes: the mine kit in all four mine scenes, the chapel interior, three kit houses, fences, market goods and the mine gate in Silverdell, the burnt mill shell on the road. A milder golden grade for the town. |
| AA-1 | All 31 Meshy characters built and in the game: named people, the three companions, enemies and allies, miners and townsfolk; clothes tints; weapons in hand; portraits re-rendered. |
| AA-3 | Two developer scenes comparing the current painted look (A) with a semi-realistic one (B), 12 pictures and a side-by-side sheet. The game's look is unchanged. |
| AA-4 | Version 0.1.3, the release zip, the checks below, this summary, and the playtest copy refreshed. |

## Build 0.1.3: checks

| Check | Result |
|---|---|
| EditMode tests | 1654 passed, 2 skipped, 0 failed. |
| PlayMode tests (editor) | Full run: 141 passed, 67 skipped, 1 failed. The failure was a timing fault in one autosave test (it sometimes loaded an autosave made on the walk to the fight instead of the one after it); the test now takes the newest autosave and its fixture passes when rerun. An earlier full run tonight had 0 failures except the version number test, now fixed. The full suite was not run a third time. |
| Built-player tests (test data folder) | 15 passed, 0 failed, including new game to the chapel and the town, mine and save tests. |
| Smoke test (`-smoketest`, on the unzipped release, test data folder) | SMOKE PASS: Quick Start, Silverdell, the mine gate, the Upper Workings, a fight, quicksave, the menu, Continue. |
| `-perftest` tour | 0 errors logged. Table below. |
| Release shows no developer item | Covered by `ReleaseModeTests` in the PlayMode run. |
| Your saves, portraits, options and logs | Not touched by any test. One exception I can't switch off: Unity's own test runner drops a `TestResults.xml` into `AppData\LocalLow\Roy Games\CRPG` after each editor PlayMode run. It reads and changes nothing else there. |

## fps per scene (0.1.3, 1080p, vsync off)

Measured on the release build with no other copy of the game running. Another session was running Blender jobs on the laptop at the time, so single-frame dips may be its doing.

| Scene | Quality | Average fps | 1% low fps | Worst frame fps | Draw calls (avg) |
|---|---|---|---|---|---|
| The Deepdelve Gate | High | 191 | 48 | 37 | 277 |
| The Deepdelve Gate | Medium | 200 | 49 | 37 | 169 |
| The Deepdelve Gate | Low | 210 | 56 | 43 | 120 |
| The Chapel of St. Wendel | High | 189 | 89 | 73 | 859 |
| The Chapel of St. Wendel | Medium | 192 | 77 | 57 | 669 |
| The Chapel of St. Wendel | Low | 212 | 96 | 59 | 586 |
| Silverdell | High | 166 | 49 | 29 | 634 |
| Silverdell | Medium | 174 | 59 | 47 | 353 |
| Silverdell | Low | 180 | 69 | 45 | 284 |
| The Upper Workings | High | 202 | 88 | 59 | 506 |
| The Upper Workings | Medium | 207 | 69 | 41 | 320 |
| The Upper Workings | Low | 208 | 65 | 60 | 275 |
| The Deep Works | High | 180 | 50 | 18 | 425 |
| The Deep Works | Medium | 204 | 65 | 54 | 287 |
| The Deep Works | Low | 215 | 66 | 54 | 251 |
| The Breach | High | 196 | 75 | 36 | 464 |
| The Breach | Medium | 203 | 85 | 57 | 294 |
| The Breach | Low | 221 | 77 | 47 | 250 |
| The Burnt Mill | High | 193 | 79 | 56 | 538 |
| The Burnt Mill | Medium | 196 | 65 | 53 | 377 |
| The Burnt Mill | Low | 224 | 92 | 66 | 317 |

- **On Medium** every scene averages 174 fps or more and no frame is under 41 fps.
- **On High** two scenes dip under the 30 fps single-frame bar once each: Silverdell (29) and the Deep Works (18). Averages are 166 and 180.
- Against 0.1.2: the lowest average was 230 and is now 166 (Silverdell on High). The new models and characters cost about a quarter of the frame rate in town, with a wide margin left.

## The characters (AA-1)

The full tables, with heights, are in `docs/art/meshy-characters.md`.

- **Who uses them:**
  - Named people: Rook, Tobs, Magister Vance, Lady Thorne, Captain Hale, Osric Penn, Sir Garrick Vane, Father Tobin, Brunna Ironvein, Elsa Reed, and the smith at the Ironvein Smithy.
  - Companions in the party: Wren, Tobs and Vance wear their models (the main character is unchanged).
  - Enemies and allies: Hollow Banner thug and cutthroat (one model, two tints), archer, sergeant (Mags Vettel's model, brown), Mags Vettel, Blackwood man-at-arms and knight (one model, black tint for the knight), Grey Company veteran (the town guard, grey), Wren and Rook when they fight as creatures.
  - Miners: four looks from the town miner and dwarf miner. Barnaby Crook and a cook now stand at the Lucky Strike bar (silent).
  - **Townsfolk (extra number: model / tint; no two share both):** 1 town-miner; 2 dwarf-miner; 3 town-miner/ochre; 4 town-miner/slate; 5 dwarf-miner/green; 6 market-trader; 7 farmhand; 8 halfling-cook/blue; 9 weaver; 10 elf-scribe; 11 laborer; 12 courier; 13 elder; 14 weaver/plum; 15 farmhand/blue; 16–19 children (no child model: unchanged); 20 laborer/blue; 21 town-guard; 22 town-guard/Thorne green; 23 carter; 24 stable-hand; 25 innkeeper/green; 26 weaver/green; 27 town-guard/company grey; 28 town-guard/company steel; 29 hb-archer/company grey; 30 stable-hand/slate; 31 carter/blue; 32 courier/slate; 33 laborer/green; 34 dwarf-smith/blue; 35 market-trader/plum.
  - The howe-guard (2.5 m) is built in `Art/Generated/Future/Skarn/` and placed nowhere.

- **Where the models differ from the docs:**
  - Wren reads about 30; the docs say about 40.
  - Lady Thorne's gown reads near black, not House Thorne green. Her three-thorn brooch is right.
  - Osric Penn wears purple and gold, which the heraldry doc gives to Merriven.
  - Father Tobin wears a seven-point gold star; not checked against St. Wendel's sign.
  - Elsa Reed is a white-haired old woman (as the batch table says); the town doc calls her an apprentice.
  - The man-at-arms's tabard bird is spread-winged ("Eagle Guard" in Meshy); it passes for the raven.
  - The two dwarves have human proportions; the miner is beardless and reads as a small human. The innkeeper reads as a tiny man, not a halfling.
  - The archer has a quiver but no bow modelled; no model has a weapon in hand.

- **Not done / weak spots:**
  - **The Rook comparison could not be made:** there is no API-built Rook model on disk, only its animator. The web-made Rook is the one in the game.
  - There is no elf-herbalist file (the "Herbalist Matriarch" is Elsa Reed).
  - Walking was checked in stills only (about 150 check pictures in `Logs/aa1`, poorly framed); I did not watch motion. The stride is scaled by height, untested by eye for the halflings and dwarves.
  - Three models have fewer bones: the man-at-arms has only thumb and middle fingers, the howe-guard no little fingers, the archer no second spine bone. All still map as Humanoid.

## The look test (AA-3)

- **Scenes:** `Scenes/Dev/LookTest_A.unity` and `LookTest_B.unity`, built by CRPG > Art > Build Look Test Scenes A and B (not in the build, not part of "build all scenes"). The same corner in both: a timber-framed kit house, two market stalls, cobbles and mud, the mine gate's frame with rails and a cart, Lady Thorne and two townsfolk, and a party of four (Wren, Vance, Tobs and a town guard standing in for the hero).
- **A** is the game as it is: painted shader with outline, Silverdell's light and colour grade.
- **B:** URP Lit materials from the same baked textures and no outline; its own Volume (gentle warm grade, bloom on lights only, light vignette, no grain, no chromatic aberration); thicker depth fog; stronger SSAO. B has its own copy of the render settings (`Art/LookTest/`), switched on only while scene B plays, so nothing in `Assets/Settings` changed.
- **Pictures:** `docs/screenshots/AA-3-{A,B}-{day,dusk,night}-{8,20}.jpg` and the side-by-side sheet `AA-3-compare.jpg`.
- **fps (Unity editor, 1080p, dusk, zoom 20):** A 204, B 208: no real difference. These are editor numbers on the editor's one quality level; the game's Medium setting only acts in a built player, and the look-test scenes are not in the build, so a true "Medium at 1080p" figure wasn't possible. The corner is also much lighter than the real town.
- **What B does better:**
  1. Surfaces read as materials: the plaster, roof slates and timber pick up the baked normal maps, so the house looks solid instead of flat.
  2. Without the dark outline, figures and props sit in the scene instead of looking cut out; contact shadows under the stalls, barrels and house are deeper.
  3. Dusk is moodier: longer shadows, warmer light, lanterns that glow.
- **What B does worse:**
  1. Figures are harder to pick out, most of all at night and at zoom 20: no outline, and the Meshy characters have only a colour texture (no normal or roughness maps), so they look dull next to the buildings.
  2. Colours are muddier and darker overall; B's night is too dark to play in as set.
  3. Ground, stalls and cobbles gain almost nothing, because they have no textures (flat vertex colour), and that shows more beside the textured house.
- **Limits of this test:**
  - B has its own light settings (lower dusk sun, less sky fill), so part of the difference is light, not materials. One flag in the builder (`LookTestTargetHasOwnLight`) lights B exactly as A.
  - The zoom-8 shots show the party on cobbles and little else.
  - Figures stand in their idle pose; nothing moves.
  - The stalls and ground needed one small extra shader (Lit with vertex colour) for B, because URP Lit ignores vertex colours.

## Questions for the owner

Every default below is what's built now.

**AA-0**
(a) The game pausing whenever its window isn't in front: keep that for players, or let it run in the background? (b) If the game ever freezes for you in a fight while its window is in front, that's a real bug and not what I saw: please send that run's log.

**AA-1**
  1. Six extra characters got the skirt fix without being asked for. Keep?
  2. Hollow Banner sergeants reuse Mags Vettel's model in brown, and the Raven Knight reuses the man-at-arms in black. Fine until they get their own models?
  3. Barnaby Crook and the cook stand silent at the Lucky Strike bar. Keep?
  4. Should town guards and soldier extras carry a spear or sword? (Now unarmed.)
  5. Should the Meshy sergeants and Mags carry the Hollow Banner back-banner? (Now no.)
  6. Children stay as the old figures until there is a child model. OK?
  7. Which of the doc mismatches above should be regenerated in Meshy, and which should the docs follow?
- **PlayMode:** 142 passed, 66 skipped, 0 failed on the full run. Two fight-HUD tests had been failing only in the full run: the new, quick chapel test left its loading card up for a moment, which hid the HUD in the next test's first frames. Those tests now wait for the card.

**AA-2**
  1. Houses: three kit houses added and the older cottages kept. Replace the cottages too?
  2. Colour: is the milder golden light enough, or should the Diggings get its own harsher zone? (Default: one look.)
  3. Chapel: no roof, and an apse added behind the altar (seen, not walkable). Keep?
  4. Chapel: the aisle bench moved so the altar end is reachable (the old spot left 0.9 m gaps); the sermon lies on the pew. Keep?
  5. Sun symbol: the models are a solid disc with seven rays; the heraldry doc says a gold ring with seven rays. Used as built.
  6. Crack room in the Breach: ladder, rope and pick west of the line. Keep, or nothing at all?
  7. The log bridge and rowboat at the Burnt Mill are decoration; the party still wades. Keep?
  8. A lantern post floats by the Opening's ladder (it was there before). Remove it? (Left.)
  9. A reference picture would have helped for: a Silverdell street, and how much of the burnt mill still stands.

**AA-3**
  1. Is B the direction, after your playtest? If yes, figures need help: a thin rim light or a soft outline, and normal maps for the Meshy characters.
  2. If B, should the ground and stalls get real textures first? (Batch 11 plans Blender-made ground materials.)
  3. Should night in B be lifted to A's brightness?

**AA-4**
1. The build is 828 MB zipped because of 2048-pixel textures on every prop and character. Halve them (about a third of the size, little visible loss at the game camera's distance)? Default: left as they are.
2. On High, Silverdell and the Deep Works each showed one frame under 30 fps. Fine for now, or look into it in Batch 11's fps check? Default: left for Batch 11's check.
3. The playtest folder now has both 0.1.2 and 0.1.3. Delete old versions yourself when you no longer want them; I won't. OK?

## For the Decisions Log

- Test runs use their own data folder; the launch argument is `-saveRoot <path>` (never `-dataFolder`).
- The playtest copy is refreshed at the end of every batch into `C:\Users\antho\CRPG-Playtest\<version>\`; older versions stay.
- Who wears which Meshy model is one data file, `Art/Generated/Characters/meshy-characters.json`.
- The game writes a line to its log whenever it is asked to close.
