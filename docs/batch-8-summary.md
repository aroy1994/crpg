# Batch 8 summary: playtest five fixes, lore books, animation, build 0.1.2

Y-1 and Batch 8 (Z-1 to Z-8) ran unattended on 2026-12-14. All nine tasks are marked done and pushed. Each task's Result in `TASKS.md` has the details, the files changed and its questions.

**The build to share:** `C:\Users\antho\CRPG\Builds\ChroniclesOfTellune-TheUnwrittenDoor-0.1.2-win64.zip` (125 MB, not in git). Unzip it and run `Crpg.exe`.

**Read these first:**
- **The Mixamo clips are not committed** (Z-6), although the spec says to commit them. The repo is public and `Tools/Mixamo/README.md` says the raw files mustn't be shared. Your call (question 1 below).
- **The party still has no figures**, so only humanoid enemies and townsfolk are animated. The hero is a capsule in both Z-6 screenshots.
- **Nobody has watched the game in motion.** Walking without foot slide, the rest fade, the night and the market were checked by tests and still pictures only.
- **Git LFS has about 58 MB left** of 1 GB.

## What changed

| Task | What it did |
|---|---|
| Y-1 | The overnight Blender models are in Unity (laptop-only binaries, committed `.meta` and materials). |
| Z-1 | The nine "fix before anyone else plays" items: one-press buttons, clicks at the right edge, the after-fight autosave, hover names and signposts, enemies in darkness, clicking an enemy behind the hero, the mine-alone warning, five autosaves per playthrough (save version 2 with a migration), click feedback. |
| Z-2 | Combat: a "Combat!" banner and a one-second click hold, no hero point on a penalised attack, one display name per creature, the enemy's tiny moves, the reachable part of a too-long Stride, menu habits, an option for two-click moves. |
| Z-3 | Creation and level-up: unbuilt spells and feats hidden, the saint's favored weapon, warpriest armor and shield, tooltips, bloodline summaries, Lores, the Review page. |
| Z-4 | Screen, town and dialogue: stale hints, a lighter night that counts as dim light, the rest fade, waking on Day 4 at 09:00, locked doors, Brunna's gate lines, question lists, journal notes, the Mark's portrait, a two-row market, fences at the town's edges. |
| Z-5 | 17 lore texts in the world and a Library tab in the Journal (Books, Letters, Inscriptions, Notices), Elder script checks, three one-time Recall Knowledge rewards. |
| Z-6 | One shared humanoid animation controller: walk and run matched to movement speed, attacks by weapon, hits, block, dodge, deaths, kneel and pray. |
| Z-7 | A backup script (`Tools/Backup/backup-art.ps1`, dry-run tested), `docs/storage.md` updated, the old 0.1.0 build deleted. |
| Z-8 | Version 0.1.2, the release zip, and the checks below. |

## Build 0.1.2: checks

All on the final zip, unzipped into an empty folder, except where noted.

| Check | Result |
|---|---|
| Smoke test (`-smoketest`) | SMOKE PASS: Quick Start, Silverdell, the mine gate, the Upper Workings, a fight won in round 2, quicksave, the menu, Continue. |
| No developer item in a release build | Passed (part of the smoke test: the developer switch is off, no Test Fight button, no world labels). |
| `-perftest` tour | Within V-5's bar. 0 errors logged. Table below. |
| `HomeMadeJourneyTests` | Passed. |
| Z-1's built-player tests (`PlaytestFiveSceneTests`, 4) | 4 of 4 passed. |
| Other built-player tests (`PlaytestReproTests` 5, `PlaytestSixSceneTests` 5) | 10 of 10 passed. |
| EditMode tests | 1647 passed / 2 skipped / 0 failed. |
| PlayMode tests (no screen) | 135 passed / 61 skipped (need a screen) / 0 failed. |

The built-player tests run in Unity's own test player built from the same code and content, not from the zip. That is how earlier batches ran them too.

**One thing I corrected on the way.** The first 0.1.2 zip was built while `ProjectSettings.asset` held leftover test-runner settings (windowed instead of fullscreen window, a resizable window, no splash screen, run in background). I put the committed settings back with only the version line changed, rebuilt, and ran every check in this table on the rebuilt zip. Whether 0.1.1 was built the same way I can't tell.

### Frame rates (1920×1080, vsync off, RTX 4050 laptop)

| Scene | High avg / 1% low / worst | Medium | Low |
|---|---|---|---|
| The Deepdelve Gate | 299 / 78 / 51 | 309 / 76 / 43 | 340 / 89 / 57 |
| The Chapel of St. Wendel | 279 / 127 / 77 | 298 / 144 / 88 | 320 / 92 / 64 |
| Silverdell | 230 / 101 / 68 | 251 / 95 / 71 | 282 / 90 / 66 |
| The Upper Workings | 302 / 139 / 63 | 311 / 124 / 74 | 321 / 94 / 74 |
| The Deep Works | 319 / 115 / 86 | 324 / 128 / 90 | 338 / 97 / 86 |
| The Breach | 299 / 112 / 65 | 312 / 133 / 92 | 333 / 95 / 70 |
| The Burnt Mill | 291 / 140 / 85 | 303 / 134 / 77 | 334 / 103 / 91 |

V-5's bar is 60 fps on average with no frame under 30. The lowest average is 230 and the worst single frame is 43 (the Deepdelve Gate on Medium). Silverdell on High draws 664 calls (575 in 0.1.1): the market, the edge fences and three more townsfolk.

## Screenshots

| Subject | Before | After |
|---|---|---|
| The market | `X-3-1.jpg` (one row) | `Z-4-2.jpg` (two facing rows on the road) |
| Old Dell at night | `X-3-2.jpg` (the cobbles, by day; no night picture existed) | `Z-4-1.jpg` (night, "Dim light (night)" in the area box) |
| Enemies in darkness | none | `Z-1-2.jpg` (red rings under two cutthroats) |
| Finding places | none | `Z-1-1.jpg` (hover names and a signpost) |
| The Review page | none | `Z-3-1.jpg` (spells listed) |
| The Journal's Library | none | `Z-5-1.jpg` |
| Animation | `X-3-4.jpg` (figures standing) | `Z-6-1.jpg` (a swing), `Z-6-2.jpg` (a death) |
| The Blender models | none | `Y-1-1.jpg` to `Y-1-3.jpg` |

All are in `docs/screenshots/`.

## Owner's to-do list

**Decide:**
1. **Mixamo clips:** commit them to the public repo, or keep them laptop-only as the README says? Until then a fresh clone has figures in their bind pose.
2. **Git LFS:** 941 MB of 1 GB was used before this batch's screenshots (about 1.5 MB more). Buy a data pack, or move old screenshots out, before the next art pass.
3. **`_to_delete\meshy-leftovers\`** (4.4 MB) was not deleted: this run was told to leave `_to_delete\` alone because the 3D Models chat has files there. Delete it by hand when that chat is done.

**Check by hand in the game:**
1. Walking: do feet still slide for townsfolk (2.2 m/s) and in combat (3.5 m/s)?
2. A fight against the Hollow Banner: attacks, flinches and deaths. A dead body lies up to 1 m from its ring.
3. The Spells step in character creation (Z-3's shift fix is a best guess).
4. The save-name box, walking into tents and Dace after the carry line (Z-4's causes weren't confirmed).
5. The six locked doors, and the town's edge fences for gaps.
6. Each lore text's position (a test confirms all 17 can be walked to; nobody has looked at them).
7. Night fights in town now have concealment (dim light). Is that wanted?

**Download from Mixamo when you can:** Great Sword Slash with "In Place" ticked; a spell cast; a bow release; a sword-and-shield or fighting idle; a one-handed swing without a shield.

**Backup:** run `Tools\Backup\backup-art.ps1 -Target <drive folder> -DryRun` first, then without `-DryRun`. The dry run counted 12,978 files, 10.81 GB. It has not been run against a real drive.

**Still open from Batch 7:** the ORC notice's `[owner: …]` placeholders; signing and an installer.

## Questions for the owner

Defaults are built. Each task's Result has the full wording.

**Y-1**
1. Weapons keep their long axis on Z and are turned in the hand socket. Re-export them Y-up instead?
2. The models sit in `Art/Generated/Blender/<set>/`, not one folder per category. Move them?
3. Rebake the mine floor tile edges (a dark line between tiles) in the next Blender session?

**Z-1**
1. A lone hero has nobody to use Heroic Recovery on them: the dying stage shows, then Defeat. Enough?
2. Old shared `autosave-1..3` files stay on disk and still show in Load. OK?
3. Clicking "through" a party member can start a fight outside combat. Fine?
4. The mine-alone warning shows even with hints off. OK?
5. Please check the wording of the "where" lines for s1, s3 and the save-the-miner objectives.
6. Autosaves keep a 30-second gap, so an after-fight autosave can be skipped just after an arrival one. Shorten it?
7. Place names use 8 m boxes round each place, not the door itself. OK?

**Z-2**
1. Flat checks are still offered a hero point. Stop that too?
2. Halfling Luck is still offered on attacks at a penalty. Same rule?
3. Long names go by their last word ("Captain Edwin Harrow" becomes "Harrow"). OK for named NPCs?
4. The Victory box blocks clicks on itself only. Make it fully modal?
5. An enemy that needs under 5 ft and can't Step ends its turn. OK?
6. Esc while aiming a spell cancels the aim and closes the list in one press. OK?
7. The shop item "Giant Centipede Venom" kept its name. Rename it too?

**Z-3**
1. The warpriest kit is scale mail and a steel shield. Prefer hide armor or a wooden shield?
2. The favored weapon replaces the mace rather than being added. OK?
3. When hiding would leave a feat slot empty, the slot shows every feat. OK?
4. Prepare Spells also hides unbuilt saint-granted spells and unbuilt spells in a wizard's book. OK?

**Z-4**
1. Night outdoors is real dim light in the rules; one settings line makes it a label only. Which?
2. Thorne's "why" path now ends in the same "I'll find them." (+5 Thorne, +5 Law). OK?
3. Brack's vein question no longer leads straight to the debts. OK?
4. The locked-door wording and the six buildings. OK?
5. The Mark's portrait is a broken violet ring on near-black. OK?
6. Quit skips its question within 5 seconds of a save. OK?
7. Tarrow has nothing to sell (no shop). OK?
8. Rook's line when Dace was carried up. OK?
9. The market straddles the Ravensmoor road. OK?
10. Zoom range 4–70. OK?

**Z-5**
1. "+1 … once" is built as a lasting +1, granted once. Or a single use?
2. The bonus is a circumstance bonus (my choice; not confirmed on the Archives). OK?
3. An Elder text's reward comes when it is rendered, not when found. OK?
4. Father Tobin helps only through his M6 rite. OK?
5. A failed Elder check opens again when the skill improves. OK?
6. Penn's Rule 5 line is flavour only. OK?
7. Some hover names are the object ("A Broken Tablet"), not the title. OK?
8. The Library shows "Found: place · Written by: …". OK?
9. Please check how the 18 old Readables are filed (5 books, 4 notices, 2 inscriptions, 7 letters).
10. The handbook's bonus covers the Touched rats and crawlers too. OK?
11. Is "the Vigil wardens" fine in a reward line? (No book text says "Vigil".)

**Z-6**
1. Commit the Mixamo clips, or keep them laptop-only?
2. Townsfolk walk at 1.16× speed at 2.2 m/s rather than jog. OK?
3. Casting uses the overarm throw until a cast clip exists. OK?
4. A dying creature plays the death clip and stands up when healed; a stunned one stays standing. OK?
5. Dead humanoids no longer sink 0.22 m into the ground. OK?
6. Crossbows use the bow draw; fists use the one-handed slash. OK?
7. An attack starts when the Strike resolves, with the damage number, not before it. OK for now?

**Z-7**
1. The backup never removes files from the backup. Would you rather have a true mirror?

**Z-8**
1. Should the scripts that build a release refuse to run when `ProjectSettings.asset` has uncommitted changes?

## For the Decisions Log

- Night outdoors is dim light in the rules (`nightIsDim` in `settings.exploration.json`).
- A new game wakes on Day 4 at 09:00.
- Save version 2: a `Playthrough` id in the header, five autosaves per playthrough; the Library is an additive section.
- Animation: one shared `Humanoid.controller`; walk and run playback is scaled to movement speed (walk clip 1.90 m/s, run clip 3.80 m/s, run above 2.6 m/s). Mixamo clips stay out of git until the owner decides.
- On-screen click tests only work in the built player, and that player needs a fresh content build to see new data.
- Unity Hub must be open for batch runs.
