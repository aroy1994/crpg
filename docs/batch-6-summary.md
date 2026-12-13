# Batch 6 summary: finishing the first release

Batch 6 (V-1 to V-7) ran unattended on 2026-12-12 and 13. Six tasks are done and pushed; V-6 is blocked on downloads. Each task's Result in `TASKS.md` has the details and the questions.

**The build to share is ready:** `C:\Users\antho\CRPG\Builds\CRPG-0.1.0-win64.zip` (94 MB, not in git). Unzip it and run `Crpg.exe`. The smoke test passes on a fresh unzip.

## Owner's to-do list

**Before sharing the build beyond friends:**
1. **The ORC attribution lines.** In `LICENSES/ORC-NOTICE.md`, replace the three `[owner: …]` placeholders with the exact attribution lines from the ORC notices in Player Core, GM Core and Monster Core. Decide whether to name any Expressly Designated Licensed Material. Then rebuild the zip (CRPG > Build > Release Zip) so the copy in `Licenses/` matches.
2. **The title.** The menu still says "Untitled CRPG".
3. **Installer and signing** (V-7 questions 1 and 4). Defaults: a plain zip and an unsigned exe. The README explains the Windows "Run anyway" step.

**Downloads (V-6 is waiting on these;** details in `docs/art/needs.md` and `docs/audio/needs.md`):
1. **Combat animations** for the Polytope humanoid rig (Mixamo, with your free Adobe account): melee swings, bow and throw, spellcasting, hit reaction, death and block.
2. **Sound effects:** weapon hits and misses, a shield block, a bow, spell casts and impacts, a heal, a body fall, coins, a UI click, a door and a cold whisper. Kenney's audio packs (CC0) cover most.
3. **Ambience loops:** town, tavern, chapel, mine, the Breach and the road.
4. **Music** for the Breach and the dreams (still silent).
5. **Animals:** a rigged low-poly rat, bat, centipede and spider.
6. **Faces:** a free face or head pack would stop the portraits repeating (V-2 question 2).

After importing, list each pack in `docs/third-party-assets.md` **and** in `Code/UI/Menu/Credits.cs`, then run V-6.

**The mixer:** `Assets/Resources/Audio/GameMixer.mixer` (committed in Batch 5) drives the five Options volume sliders. Open it once in the editor and check the levels sound right to you.

**Try on a slower machine:** run `Crpg.exe -perftest` on an older laptop or a PC with integrated graphics. A table appears in `%USERPROFILE%\AppData\LocalLow\Roy Games\CRPG\perftest.md`. That's the real test of the Low setting.

**Decisions waiting on you** (the questions in each Result; the ones that change the most first):
- V-1: the clock speed (6 game minutes per real minute), and whether night should make outdoor areas dim in the rules (Stealth, darkvision).
- V-2: the portrait style (painterly or as now), and looks for Brunna, Tobin, Anselm, Teague and Elsa.
- V-3: rebuild the IMGUI exploration panels in UI Toolkit (about half a day); a UI scale option for small screens; brass or dark iron frames.
- V-4: painted loading pictures per place; whether to name Pathfinder in the Hard description; whether hints pause fights.
- V-5: chase the build-only NavMesh warnings? A 4096 shadow atlas on High?
- V-7: hide the "Test Fight" button in release builds?
- Still open from Batch 5: looks and pronouns for Factor Teague, Nab Fletch, Dace Hollin and the four shopkeepers; mapping character creation to Polytope parts.

**Next up:** `docs/systems/batch-6b.md` (Batch 6b: the bot computer's art import, music slots, the brood-mother rename) was added by another session during this run. Its commits only changed the spec: none of its work is done, and it isn't in `TASKS.md` yet. Add it there to run it.

## What changed

| Task | Commit | In short |
|---|---|---|
| V-1 Life in Silverdell | 798f89b | The clock runs while exploring, with dawn, day, dusk and night lighting. Routines and barks are data (11 `routine.*`). There are 32 townsfolk at midday, plus smoke, signs, laundry and lit windows. |
| V-2 Portraits | 0c27e9d | `portrait.*` data for the 3 companions and 13 NPCs, rendered from the in-game figures by an editor menu item. Used in dialogue, the party bar, the sheet and the journal. |
| V-3 UI art pass | ee4bb2a | A painted wood, parchment and brass skin and 36 icons, made by script. OFL fonts (Alegreya, Cinzel, Noto Sans Math fallback). Larger text. |
| V-4 The first hour | 3b47aad | Hints at the right moments (moving, the action bar, the Mark's voice, a companion joining, resting after the first win) that queue instead of being dropped. A How to Play journal tab, a difficulty choice before a new game, and a loading screen with tips (`tip.*`). |
| V-5 Speed and stability | 9617ad5 | A `-perftest` fps tour: every scene averages 172 to 298 fps on the RTX 4050 laptop at 3200×2000, every 1% low is 62+, with 0 errors. Quality Low, Medium and High settings. Saves from Batch 4 and Batch 6 at every quest stage all load. Saves and options are written atomically, and each run writes a log file. |
| V-6 Pack art | n/a | `[!]` waiting on downloads. |
| V-7 A build to share | (this commit) | Version 0.1.0 on the menu and in the log, a Credits screen, and the release zip with README and licences. The smoke test passes on the unzipped build. |

Tests at the end: EditMode 1471 pass (2 skipped), PlayMode 112 pass (43 skipped), 0 failures. The once-flaky AllySceneTests veteran test passed.

## For the CRPG Decisions Log
- The first shareable build is **0.1.0**: a zip with README and licences, no installer, unsigned.
- **Quality** is Low, Medium or High, changed in memory on the URP asset. ProjectSettings are untouched.
- **Saves and options** are written to a temp file and swapped in whole. A save fixture at every quest stage is kept per batch and must always load.
- **Log files** go to `LocalLow/Roy Games/CRPG/Logs`, one per run, keeping the newest 10.
- The **Credits** list lives in `Credits.cs` and must match `docs/third-party-assets.md`.
- The first-hour hints, loading tips (`tip.*`), routines (`routine.*`), barks and portraits (`portrait.*`) are all data.
