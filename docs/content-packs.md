# Content packs (4-10)

The base game and every DLC are **content packs** loaded into one game and one save (rule 8, decision 1l).
Engine code never assumes which packs exist.

## What a pack is

A pack is a folder of content data with a `pack.json` manifest at the top:

```json
{
  "id": "pack.test-dlc",
  "version": "0.1.0",
  "displayName": "Test DLC",
  "requires": [ "pack.base" ],
  "overrides": []
}
```

| Pack | Folder |
|---|---|
| `pack.base` | `Assets/_Project/Data` |
| each DLC | `Assets/_Project/Packs/<Name>/Data` (for example `Packs/TestDlc/Data`) |

Inside, the layout is the same as the base data: one folder per content type (`Items/`, `Creatures/`, `Flags/`...), one JSON file per item.
Every item's `"pack"` field is the pack's short name (the ID without `pack.`): `"base"`, `"test-dlc"`.
Saves list packs by that short name, with the manifest version.

Scenes, art, audio and Yarn scripts will join their pack's Addressables group when they're added (later milestones). Today only content data goes through packs.

## Loading rules

- Packs load after the packs they `require`; the base pack always loads first.
- Every pack loads into **one registry**.
- If two packs define the same ID, that's an **error**: the first definition stays.
  - A pack can replace an item from a pack it requires on purpose: list the ID under `overrides`.
  - Listing an override that replaces nothing is also reported.
- If a pack's required packs aren't installed, the pack is skipped and a problem is logged.
- A save made with a pack still loads without it:
  - The pack and that content are listed as missing.
  - Their data is kept and written into the next save.
  - Installing the pack again brings the data back.

## Editor (play mode)

Play mode reads the pack folders directly, so **no Addressables build is needed**.
Use **CRPG → Content Packs → Include Test DLC in Play Mode** to include the test DLC (it's off by default; the setting is per machine, in EditorPrefs).

**`pack.release2`** (`Packs/Release2/Data`, DD-12) holds release 2's holdings sample: `settings.holdings`, sample holdings content and seat-candidate overrides of four companions and individuals. It is **off by default** in play mode and in builds, with its own switches: **CRPG → Content Packs → Include Release 2 (holdings sample) in Play Mode** and **... in Builds** (EditorPrefs `CRPG.IncludeRelease2InPlayMode`, `CRPG.IncludeRelease2InBuilds`). The test DLC setting never turns it on.
The console logs the loaded packs at startup.

## Player builds

1. Run **CRPG → Content Packs → Update Addressables Groups**. Do this after adding, removing or moving content files, or after adding a pack.
   - It keeps one Addressables group per pack (`Pack pack.base`, `Pack pack.test-dlc`).
   - Each group holds two entries: the manifest (`pack.base/pack.json`, label `crpg-pack`) and the pack archive (`pack.base/content.archive.json`, label `crpg-pack-content:<pack id>`).
   - The archive is every content file of the pack in one text, written to `Assets/_Project/Generated/PackArchives/` (ignored by git) whenever the groups are updated (B-2: thousands of separate assets were far too slow to load).
2. Choose whether the test DLC ships: **CRPG → Content Packs → Include Test DLC in Builds** (off by default). This sets the group's *Include in Build*.
3. Run **CRPG → Content Packs → Build Addressables Content**. This also updates the groups.
   - Batch mode: `Unity.exe -batchmode -projectPath <project> -executeMethod Crpg.Editor.ContentPackMenu.BuildContentFromCommandLine`
4. Build the player: **CRPG → Build → Windows Player** (see `docs/building.md`), or as usual (File → Build Profiles) after step 3. At startup the build finds the packs by the `crpg-pack` label and loads them the same way the editor does.

## Adding a DLC pack

1. Create `Assets/_Project/Packs/<Name>/Data/pack.json` with a new `pack.<name>` ID and `"requires": ["pack.base"]`.
2. Add content under it, with `"pack": "<name>"` in every file. Use new, permanent IDs.
3. Update the Addressables groups and build as above.

## Tests

- `ContentPackTests` (EditMode) covers:
  - discovery
  - load order
  - conflicts and overrides
  - missing required packs
  - pack labels on content
  - saves that list packs and versions
  - a save made with the DLC that loads without it, keeps its data, and gets it back when the DLC returns
- `ContentPackSceneTests` (PlayMode) runs the test scene twice: with only the base pack, and with base plus the test DLC.
