# Storage: what's in Git, what's in LFS, what's only on the laptop

Batch 7, X-4 (2026-12-13). Measured on the laptop the same day.

## Git LFS use

GitHub's free LFS quota is 1 GB of storage. **LFS holds 940 MB in 1,002 files**, so about 60 MB is left. Every new
or changed image, model or font counts in full, including a re-render that overwrites an old file (the old version
stays in LFS).

`git lfs ls-files -s`, grouped by folder:

| MB | Files | Folder |
|---:|---:|---|
| 589.6 | 380 | `Tools/Blender/Imported` (bot kits committed in W-1, before the lean rules) |
| 183.0 | 215 | `Assets/_Project/Art/Generated/Bot` (Elder, Ravenhold and the committed kits' FBX and textures) |
| 123.3 | 145 | `docs/screenshots` |
| 17.8 | 25 | `Tools/Blender/Previews` |
| 16.0 | 22 | `docs/art/concepts` |
| 2.4 | 16 | `Assets/_Project/Art/Portraits/Resources` |
| 1.8 | 9 | `Tools/Blender/Sources` |
| 1.2 | 6 | `Assets/_Project/UI/Fonts` |
| 4.9 | 184 | everything else (our own Blender models, the UI skin and icons, look-test textures) |

By file type: PNG 374 MB, FBX 306 MB, GLB 198 MB, BLEND 61 MB, TTF 1 MB, JPG 0.2 MB.

The GLB and BLEND files (259 MB) are the bot's working files from W-1, committed before the rules below. They stay:
nothing already committed is deleted and history isn't rewritten.

## The lean rules (from Batch 7 on)

- **Bot drops** (`Tools/Blender/Imported/<kit>/` and `Assets/_Project/Art/Generated/Bot/`): commit the build
  scripts, `NOTES.md`/`PROGRESS.md`, the JSON reports, and the FBX, textures, `.meta` and `.mat` files Unity uses.
  Don't commit `.glb` duplicates, the bot's `.blend` files, `renders/` or `_old/` folders. `.gitignore` keeps them out;
  they stay on disk.
- **Previews and renders** (`Tools/Blender/Previews/`, `docs/`): commit them as **JPG, at most 1024 px** on the long
  side. The PNG previews already committed stay as they are.
- **Screenshots** (`docs/screenshots/`): from Batch 7 on they're JPG too (about a fifth of a PNG's size), and their
  names keep the `<task>-<n>` pattern.
- **Over the quota:** FBX and textures for kits that don't fit go laptop-only (as in W-1b), with their `.meta` and
  `.mat` files committed so GUIDs don't change when the files are added later.

## Laptop-only files

These are on the laptop and nowhere else. **No backup target yet (owner, 2026-12-13)**, so nothing copies them; this
list is for setting one up later. "Re-downloadable" means a lost copy can be fetched again; the rest can't.

| What | Where | Types | Size | If lost |
|---|---|---|---:|---|
| Asset Store art packs | `Assets/Hovl Studio/`, `Assets/Kevin Iglesias/`, `Assets/Polytope Studio/`, `Assets/StylizedHandPaintedDungeon(Free)/` | everything | 255 MB | Re-downloadable (Package Manager > My Assets; see `docs/third-party-assets.md`) |
| Music packs | `Assets/FREE Adventure Music Pack/`, `Assets/Fantasy Tavern Music Pack/` | everything | 259 MB | Re-downloadable |
| Owner's animation downloads | `Assets/ThirdParty/` | `.fbx`, `.anim` | (not present now) | Re-downloadable (Mixamo, free packs) |
| Bot kit exports over the LFS quota (W-1b) | `Tools/Blender/Imported/<kit>/exports/` for barrow-no-one-enters, skarn-hall, skarn-longship, skarn-props, world-biomes-expanded, world-camp-ruins-study, world-nature-foliage, world-tavern-and-home-furniture, world-town-tavern-craft | `.fbx`, `.png` | 1.15 GB | **Unique** |
| The same kits inside Unity | `Assets/_Project/Art/Generated/Bot/Skarn/*/Models/`, `.../Skarn/*/Textures/`, and `.../Bot/World/<the five world kits>/Models/` and `/Textures/` | `.fbx`, `.png` | about 600 MB | **Unique** (copies of the exports above; either set rebuilds the other with CRPG > Art > Import Bot Kits) |
| Bot working files | `Tools/Blender/Imported/**/` | `.blend`, `.blend1`, `.glb`, `renders/`, `_old/`, `*.log` | part of the 2.0 GB folder | **Unique** (`.blend` sources); the rest can be rebuilt |
| Stray kit prefabs | `Assets/_Project/Art/Generated/Prefabs/Models/` (291 prefabs) | `.prefab` | 3 MB | Not needed: made by mistake in W-1 (bot kits with our paint). Safe to delete by hand |
| Release builds and zips | `Builds/` (`CRPG-0.1.0-win64.zip`, `Windows/`, `Windows-TestDlc/`) | everything | 558 MB | Rebuildable from Git plus the files above |
| Addressables build output | `Assets/_Project/Generated/` | `.bundle`, catalogs | small | Rebuilt on every build |
| Unity caches | `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/` | everything | large | Rebuilt by Unity |
| Player data | `%USERPROFILE%\AppData\LocalLow\Roy Games\CRPG\` | saves (`save-*.json`, `autosave-*`, `quicksave*` and their `.png`), `options.json`, `Player.log` | small | **Unique** (playtest saves) |

**A backup would need, in order of importance:** the bot kits' `exports/` folders and `.blend` files, the
`Generated/Bot` FBX and textures, the player data folder, then the release zips. The Asset Store and music packs can
be fetched again.
