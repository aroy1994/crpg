# Batch 7 summary: playtest fixes and release polish

Batch 7 (P-1 to P-4, then X-4, X-1, X-2, X-3, X-5 and X-6) ran unattended on 2026-12-13. All ten tasks are done and pushed. Each task's Result in `TASKS.md` has the details and its questions.

**The build to share:** `C:\Users\antho\CRPG\Builds\ChroniclesOfTellune-TheUnwrittenDoor-0.1.1-win64.zip` (124 MB, not in git). Unzip it and run `Crpg.exe`. On a fresh unzip, the smoke test passes and the scripted tour of all seven story scenes logs 0 errors.

## Owner's to-do list

**Check by hand (playtest fixes I couldn't reproduce):**
1. **"Got it" on a hint and "Back" on the Save/Load screen** (P-1 fix 3). In the built player, each took a real click every time I tried:
   - a normal click;
   - a press and release in the same frame;
   - "Got it" with a conversation open.

   Please try them the way the tester did. If they still fail, note the window size and whether a remote tool was used.
2. **"The camp tent under the exit platform"** (P-4, fix 23). No tent sits under an exit in any scene's layout, and the X-3 shots from the game camera don't show one. If you still see it, a screenshot with the scene name would find it.
3. **"Save as new" in the opening** was reproduced and fixed (P-1 fix 2). A quick save, then load, in the Deep Gallery confirms it on your machine.

**Before sharing the build beyond friends:**
1. **The ORC attribution lines.** `LICENSES/ORC-NOTICE.md` still has its `[owner: …]` placeholders. Fill them in, then rebuild the zip (CRPG > Build > Release Zip).
2. **Signing and an installer**: still a plain zip and an unsigned exe. The README explains Windows' "Run anyway".

**Storage (X-4, `docs/storage.md`):**
1. **No backup exists for the laptop-only files** (list below). Pick a backup target when you can.
2. **Git LFS** has about 55 MB left. The next bot kit won't fit. Either buy more LFS storage or keep new kit FBX laptop-only (the default).
3. The stray `Assets/_Project/Art/Generated/Prefabs/Models/` folder (291 prefabs, 3 MB, git-ignored) is safe to delete by hand.

**Art:**
1. **Painted portraits:** drop a PNG or JPG named for a portrait ID (e.g. `portrait.rook.png`) into `Assets/_Project/Art/Portraits/Painted/`. It replaces the rendered portrait everywhere. The list of IDs is in `docs/art/portraits.md`.
2. A free head or face pack would do the most for faces. One male head carries a scar the free Polytope pack can't remove.

**Decisions waiting on you** (defaults are built; the ones that change the most first):
- P-2: whether two-click Stride needs an option to turn it off, and whether enemy outlines behind walls should show only once seen.
- P-3:
  - whether level-up should hide the 461 feats that need engine support, as creation now does;
  - whether random names should be split by gender (now one shared list).
- P-1: should a cleric's starting weapon follow their saint's favored weapon? Should the fist need a free hand?
- P-4:
  - NPC names show only on hover in release builds;
  - the new-game clock reaches Silverdell at night;
  - the compass versus an objective marker.
- X-1: rename `Crpg.exe`? Is the ORC file naming the licensed works fine?
- X-3: should the Diggings stay mud, and should the market be one row or two?
- X-5: fix the build-only NavMesh warnings properly? Names for the chapel storekeeper and Fennick in `silverdell-life.md`?
- X-6: the window title reads "CRPG" for its first two seconds (fixing it means changing productName, which moves the saves folder). Should the old 0.1.0 zip be deleted?

## What changed

- **P-1, fix before anyone plays:**
  - climbing out of the mine (two causes, reproduced);
  - saving in the opening, chapel and Burnt Mill (reproduced);
  - starting kit and a fist Strike for home-made characters;
  - world clicks that go past roofs and rocks;
  - one running copy only;
  - Demoralize (reproduced: the click ran a Strike).
  - New built-player test `HomeMadeJourneyTests`.
- **P-2, combat:**
  - outlines behind walls;
  - nobody ends a Stride inside another creature;
  - two-click Stride;
  - one row per spell with ×N;
  - prepared spells that work come first;
  - the weak-adjustment floor;
  - the party acts first in the first fight;
  - log order and wording, and condition tooltips.
- **P-3, character creation:**
  - a painted "selected" look;
  - doctrine and saint as required sections;
  - feats without engine support hidden;
  - a fixed layout;
  - auto key attribute, random names and heritage summaries.
- **P-4, screen and feel:**
  - **the one developer switch** (off in release builds, `-dev` turns it on);
  - camera follow, zoom 5–55 and a compass;
  - a dark backdrop ground under every level;
  - item captions that break between words;
  - play time in words;
  - and the rest of fixes 21–29.
- **X-4, storage:** the LFS report, lean-art ignore rules and the laptop-only list (`docs/storage.md`).
- **X-1, the title:** "Chronicles of Tellune: The Unwritten Door" on the menu, window, Credits, README and zip name. Release mode confirmed.
- **X-2, characters:**
  - 19 new portraits plus a shared townsfolk one;
  - figures checked against the world docs (age, build, colours);
  - a `Breadth` setting for broad builds;
  - the painted-portrait override.
- **X-3, a less bare world:**
  - Blender market stalls (four kinds);
  - Old Dell's cobbles;
  - footpaths, grass edges and puddles;
  - the bot's village, road and dungeon clutter in Silverdell, the Burnt Mill road and the Upper Workings;
  - Dace lying as he should;
  - shopkeepers dressed;
  - no capsules in the shot scenes.
- **X-5, answers to Batch 6:**
  - the exploration HUD rebuilt in UI Toolkit in the painted skin;
  - a **UI Scale** option (80–150%);
  - a tutorial hint holds the enemies' turns;
  - a 4096 shadow atlas on High;
  - shop names from `silverdell-life.md` (Hesketh's Wares, Ironvein Smithy);
  - "Brood-mother" on turn tiles;
  - capitalized log lines.
- **X-6, build 0.1.1:**
  - the version is bumped;
  - P-1's player test passes;
  - the zip is built;
  - smoke test and tour pass on a fresh unzip;
  - fps is within V-5's bar.

## Before and after

| | Before (Batch 6) | After (Batch 7) |
|---|---|---|
| Main menu | `screenshots/V-7-1.png` | `screenshots/X-1-1.jpg` (the real title) |
| Silverdell | `screenshots/V-1-1.png` | `screenshots/X-1-2.jpg` (no build labels), `X-3-1.jpg` (the market), `X-3-2.jpg` (cobbles) |
| Roads and mine | `screenshots/U-7-1.png` | `screenshots/X-3-3.jpg` (the Burnt Mill road), `X-3-4.jpg` (the Upper Workings) |
| Portraits | `screenshots/V-2-1.png` | `screenshots/X-2-1.jpg` (contact sheet) |
| Exploration HUD | `screenshots/V-3-before-1.png` (IMGUI, system font) | `screenshots/X-5-1.jpg` (painted skin), `X-5-2.jpg` (UI Scale 130%) |
| Spells in combat | `screenshots/M4-2.png` | `screenshots/X-6-1.jpg` |
| Character creation | `screenshots/M3-1.png` | `screenshots/X-6-2.jpg` (doctrine and saint sections) |
| Merchant and inventory | `screenshots/M3-3.png` | `screenshots/X-6-3.jpg` |

## Frame rate (0.1.1, release build, 1920×1080, RTX 4050 laptop)

| Scene | Average fps (H / M / L) | 1% low (H / M / L) | Worst frame (H / M / L) |
|---|---|---|---|
| The Deepdelve Gate | 195 / 196 / 248 | 98 / 100 / 118 | 82 / 89 / 67 |
| The Chapel of St. Wendel | 170 / 174 / 226 | 99 / 99 / 98 | 84 / 87 / 69 |
| Silverdell | 175 / 172 / 183 | 82 / 85 / 65 | 64 / 67 / 63 |
| The Upper Workings | 183 / 185 / 234 | 95 / 98 / 75 | 71 / 92 / 67 |
| The Deep Works | 191 / 191 / 248 | 105 / 101 / 128 | 97 / 89 / 72 |
| The Breach | 176 / 177 / 236 | 95 / 100 / 107 | 62 / 95 / 88 |
| The Burnt Mill | 171 / 172 / 225 | 97 / 101 / 115 | 82 / 95 / 92 |

That's within V-5's bar (60 fps, nothing under 30). A first run in a small window had one 9 fps hitch in Silverdell; it didn't repeat in two more runs.

## Laptop-only files (no backup yet)

Full table with sizes in `docs/storage.md`.

- **Unique, back these up first:**
  - the bot kits' exports in `Tools/Blender/Imported/<kit>/exports/` (`.fbx`, `.png`, 1.15 GB) for barrow-no-one-enters, skarn-hall, skarn-longship, skarn-props, world-biomes-expanded, world-camp-ruins-study, world-nature-foliage, world-tavern-and-home-furniture and world-town-tavern-craft;
  - the bot's `.blend` sources under `Tools/Blender/Imported/`;
  - the same kits inside Unity under `Assets/_Project/Art/Generated/Bot/` (`.fbx`, `.png`, about 600 MB);
  - the player data folder `%USERPROFILE%\AppData\LocalLow\Roy Games\CRPG\` (saves, `options.json`, logs).
- **Re-downloadable:** the Asset Store art packs (`Assets/Hovl Studio/`, `Assets/Kevin Iglesias/`, `Assets/Polytope Studio/`, `Assets/StylizedHandPaintedDungeon(Free)/`) and the two music packs.
- **Rebuildable:** `Builds/` (the release zips and player folders), `Assets/_Project/Generated/` (Addressables output), Blender preview PNGs and `.blend1` files, and Unity's caches (`Library/`, `Temp/`, `Logs/`, `UserSettings/`).

## Notes for the Decisions Log

- **Version 0.1.1** is Batch 7's build; the zip is named `ChroniclesOfTellune-TheUnwrittenDoor-<version>-win64.zip`.
- **Tutorial hints hold the enemies' turns** in combat until they close.
- **UI Scale** (80–150%) is a player option in Graphics.
- **The smoke test checks release mode:** the developer switch is off, there's no Test button and no world labels.
- Shop names follow `silverdell-life.md`; merchant IDs are unchanged.
- The only ProjectSettings change in the batch is `bundleVersion` 0.1.1. `PC_RPAsset` (the High pipeline asset) now uses a 4096 additional-light shadow atlas.
