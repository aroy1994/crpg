# Batch 11 summary: the art switch to semi-realistic painterly, build 0.1.5

Written 2026-12-15, end of Batch 11 (CC-0 to CC-5). Every CC task is `[x]`.

## In short

- **The whole game now renders in the new look**: URP Lit materials with base colour, normal and mask maps, Blender 2's rebuilt pieces and ground textures, and a lighting and grading preset per area. The toon bands and the outline are gone.
- **Build 0.1.5** is in `C:\Users\antho\CRPG\Builds\` (folder and zip; the zip is 1,017 MB, up from 805 MB, because of the new textures).
- **Playtest copy:** `C:\Users\antho\CRPG-Playtest\0.1.5\`, with a new desktop shortcut **"CRPG 0.1.5 playtest"**. The 0.1.2, 0.1.3 and 0.1.4 folders and shortcuts were not touched.
- **Tests:** EditMode 2,056: 2,054 passed, 0 failed, 2 skipped. PlayMode in the editor 237: 160 passed, 75 skipped, 2 failed and then fixed (both were tests, not the game; they pass now). Built player: smoke test passed; 23 of 23 built-player tests passed.
- **fps** (measured 2026-12-15 morning, after the batch): every scene averages 164 to 309 fps at 1080p, and Medium's 1% low stays above 60 everywhere. Silverdell on High dips to a 1% low of 25, and a few scenes show single slow frames. Table under "fps per scene".
- **Nobody has watched the new look in motion.** It was checked with still pictures from the game camera, two measuring tools and the tests.

## What changed, by task

| Task | What it did |
|---|---|
| CC-0 Rollback | Tag `pre-art-switch`; every changed material copied to `Art/Legacy/Materials/` (1,260 copies); `CRPG > Art > Restore Painted Look`; restore tested on a copy of the chapel (68 of 68 materials came back identical). |
| CC-0b Blender 2 | 154 rebuilt pieces in 11 sets brought in (119 replace an old piece, 35 are new); new props placed (lore books and notes, evidence chest, fingerposts, gate board, shop signs, mended ward stone, Night Before barricades). |
| CC-1 Materials | 844 world materials to URP Lit, 59 to our lit world shader (vertex colours, wear, leaves, wall fade), 424 character materials to our lit figure shader (no outline, a soft rim light instead). 13 ground materials from Blender 2's library on a new world-space ground shader. |
| CC-2 Lighting | A look per area (Old Dell, the Diggings, night in town, the road, Upper Workings, Deep Works, the Breach, the chapel, the gate, the title, the creation preview), driven by area and by the clock. Neutral tonemapping, gentle grading, bloom on lights only, SSAO, depth fog, light vignette, no grain, no chromatic aberration. |
| CC-3 Every scene | All seven story scenes, the title and character creation rebuilt; maps re-baked; all 52 portraits re-rendered. |
| CC-4 Check | Every scene pictured from the game camera at zoom 20 and zoom 8, the two town scenes at day, dusk and night; before-and-after pairs. |
| CC-5 Build | 0.1.5, checks, this summary, the playtest copy. |

The details, and what was and wasn't checked, are in each task's Result in `TASKS.md`.

## Build 0.1.5: checks

- **Smoke test** (on a test data folder, never the owner's): content loads, Quick Start, arrival in Silverdell, the walk to the mine, a fight won, quicksave, back to the menu, Continue loads it. Passed. No shader error in the player log, and the save thumbnails show the new look in the built game.
- **Built-player tests: 23 of 23 passed.** The first run was 22 of 23: the after-fight autosave test loaded an autosave written just before the fight (a timing problem in the test, noted in AA-4). The test now waits for the save that records the win. The game was not changed.
- Scenes were rebuilt and the maps re-baked after the last scene change (0 unresolved objective links).
- The art checks: `CRPG > Art > Check Look` finds nothing on the old shaders, no broken shader, no missing texture, no wall that cannot fade and no glow off the list, over 6,202 material uses in the 11 scenes of the build.

## Before and after

All from the same camera position, at zoom 20. "Before" was taken on the last Batch 10 commit.

| Scene | Before | After |
|---|---|---|
| Silverdell (Old Dell), day | `docs/screenshots/CC-4-before-silverdell-day.jpg` | `docs/screenshots/CC-4-silverdell-day.jpg` |
| Silverdell, dusk | `CC-4-before-silverdell-dusk.jpg` | `CC-4-silverdell-dusk.jpg` |
| Silverdell, night | `CC-4-before-silverdell-night.jpg` | `CC-4-silverdell-night.jpg` |
| The Diggings road, day / dusk / night | `CC-4-before-diggings-road-*.jpg` | `CC-4-diggings-road-*.jpg` |
| A mine fight (Upper Workings) | `CC-4-before-mine-fight.jpg` | `CC-4-mine-fight.jpg` |
| A Breach fight | `CC-4-before-breach-fight.jpg` | `CC-4-breach-fight.jpg` |
| Opening, chapel, Burnt Mill, Upper Workings, Deep Works, Breach | `CC-4-before-<scene>-day.jpg` | `CC-4-<scene>-day.jpg` |

The opening, the chapel, the Burnt Mill and the three mine scenes have one picture each because they do not follow the clock.

## fps per scene

Measured 2026-12-15 07:43 with the line below, on a test data folder (`-saveRoot` in a scratch folder) with no other game window open. RTX 4050 Laptop GPU, Core Ultra 9 185H, 32 GB, 1920×1080, vsync off. Errors logged during the tour: 0.

| Scene | Quality | Average fps | 1% low fps | Worst frame fps | Draw calls (avg) |
|---|---|---|---|---|---|
| The Deepdelve Gate | High | 241 | 60 | 5 | 323 |
| The Deepdelve Gate | Medium | 272 | 111 | 68 | 192 |
| The Deepdelve Gate | Low | 301 | 69 | 57 | 108 |
| The Chapel of St. Wendel | High | 236 | 97 | 61 | 849 |
| The Chapel of St. Wendel | Medium | 243 | 66 | 21 | 657 |
| The Chapel of St. Wendel | Low | 309 | 87 | 63 | 461 |
| Silverdell | High | 164 | 25 | 4 | 755 |
| Silverdell | Medium | 205 | 67 | 48 | 405 |
| Silverdell | Low | 236 | 67 | 8 | 211 |
| The Upper Workings | High | 229 | 118 | 69 | 549 |
| The Upper Workings | Medium | 247 | 130 | 74 | 324 |
| The Upper Workings | Low | 305 | 104 | 96 | 207 |
| The Deep Works | High | 240 | 118 | 30 | 524 |
| The Deep Works | Medium | 268 | 120 | 72 | 311 |
| The Deep Works | Low | 306 | 97 | 69 | 193 |
| The Breach | High | 228 | 99 | 51 | 740 |
| The Breach | Medium | 257 | 135 | 104 | 441 |
| The Breach | Low | 299 | 95 | 69 | 275 |
| The Burnt Mill | High | 216 | 69 | 10 | 577 |
| The Burnt Mill | Medium | 232 | 115 | 71 | 404 |
| The Burnt Mill | Low | 293 | 96 | 16 | 249 |

Every scene averages well over 60 fps on every level, and Medium's 1% low stays above 60 everywhere. The weak spot is Silverdell on High (1% low 25). Some single worst frames are very slow (4 to 16 fps): Silverdell on High and Low, the gate on High, the Burnt Mill on High and Low. These are one-off hitches, not a low frame rate, but they would show as stutters.

What could cost frames compared with 0.1.4:

- Real lighting on every surface instead of the flat painted shader, with normal and mask maps.
- About 290 new textures (ground and walls at 512 to 1024, trim sheets and the leaf atlas at 2048).
- SSAO is stronger. Medium runs it at half resolution and Low turns it off, so there is room to move.
- Depth fog on every level (cheap).
- The ground shader mixes four textures on the town ground.

Shadow distances and cascades are unchanged (High 50 m and 4, Medium 35 m and 2, Low 25 m and 1). Low, Medium and High all start and render (the smoke test and the built-player tests ran on the default level); they were not compared by eye.

To measure again when no game window is open (about five minutes; it writes to a test data folder, not yours):

```
Builds\ChroniclesOfTellune-TheUnwrittenDoor-0.1.5-win64\Crpg.exe -perftest Logs\cc5-perf.txt -screen-width 1920 -screen-height 1080
```

## Ground materials made

None had to be modelled in this batch: every surface on the spec's list was already in Blender 2's library. This batch built the Unity side: a ground shader (`Crpg/World/Ground`) that lays the textures in world space at 4 m per tile with a slow brightness drift to hide the repeat, and these 13 materials:

| Material | Library textures |
|---|---|
| Town ground | grass, packed mud, wet mud, gravel (mixed by the colours the ground was already painted with) |
| Old Dell cobbles | cobbles with packed mud in patches, ragged edge |
| Mine floor, mine rock, mine scree | mine rock, gravel |
| Deep floor, deep rock, mine silt | wet mine rock, wet mud |
| Breach rubble floor, Breach spill | mine rock, gravel |
| Elder stone | elder stone |
| Chapel flagstones | rough limestone (a stand-in: the library has no stone flags) |
| Chapel whitewash | whitewashed plaster |

## What still looks off

1. **Untextured greybox boxes.** About 75 flat-coloured materials are lit correctly but have no texture: the mine and Breach walls (dark flat blocks), the chapel door slab in Silverdell, the brown wall at the Burnt Mill. They stand out more now that everything around them is textured.
2. **The "Daylight" slab** by the Upper Workings door no longer glows (glow is for fire, lamps, spells, ward-light and the Mark) and now reads as a pale wall.
3. **Polytope figures** (the low-poly stand-ins, for example Ada Moss's portrait) still have their own dark edges and flat shading, because that pack's material is used as it came. The Meshy characters look right.
4. **Grass** shows a faint repeat at the far zoom and is a little soft at the near zoom.
5. **Wet rock** in the Deep Works shines under the lamp. It is meant to be wet, but it is the nearest thing to "plastic shine" in the game.
6. **The opening** at the gate is dark and red under its low sun; readable, but heavier than the town.
7. **The title screen** has its grade and colours but still no backdrop scene.
8. **Ten old mine pieces** (crates, ladder, lantern post, support frame, ore cart, pickaxe, rails, winch) were not rebuilt and sit beside rebuilt ones.
9. **The stand-in hero** in the pictures is the test party's capsule figure; a real game shows the chosen Meshy body.
10. Not built: baked lighting, ground mist, chimney smoke, dust in the mines.

## How to roll back

- **The look only** (keeps all code): in Unity, `CRPG > Art > Restore Painted Look`, then `CRPG > Build Greybox (Silverdell and the Mine)` (the scene builders then build painted again). To use the old pieces and ground as well, build the scenes with `-oldKit`. To switch off the new lighting, set `AreaLookSetup.Enabled` to false in `Code/Editor/Art/AreaLookSetup.cs` and rebuild the scenes.
- **Everything**: `git checkout pre-art-switch` is the last commit before the switch (build 0.1.4).
- The 0.1.4 playtest copy is still in `C:\Users\antho\CRPG-Playtest\0.1.4\` to compare side by side.

## Different from the spec

- **New binaries are git-ignored.** The rebuilt FBX and textures live in `Art/Generated/Blender/b2-*` on this laptop only, beside the old sets rather than over them: the old sets' files are in Git LFS and there is no room there to replace them (about 20 MB of LFS is left). Materials, prefabs, `.meta` files and build scripts are committed. A fresh clone builds the scenes from the old pieces.
- **No lighting was baked** (the key light moves with the clock), so there was nothing to re-bake.
- **fps was measured after the batch** (2026-12-15), not during it, because the 0.1.3 window was open all night.
- The **dev review scenes** were converted with everything else but not rebuilt or looked at.

## Questions for the owner

1. **fps:** answered. Medium holds 60 at 1080p in every scene (table above). Open point: Silverdell on High (1% low 25) and the single slow frames. Look into those, or leave them for now?
2. **Greybox walls:** texture the mine and Breach walls from the library next (mine rock, elder stone), or wait for proper wall pieces from Blender?
3. **The "Daylight" slab:** let it glow again, or replace it with a real doorway piece?
4. **Rim light** instead of the outline: right idea, and is 0.3 the right strength?
5. **Burnt Mill:** fixed at dusk as before, or follow the clock like the town?
6. **Night in town:** Old Dell and the Diggings share one night grade (they differ in fog and lamps). Enough?
7. **The Lucky Strike's interior** takes the Diggings' outdoor light, as before. Give it its own warm interior look?
8. **Night Before chest:** the shut strongbox (built) or the open evidence chest?
9. **Picture-sign posts** have no colliders (so no paths changed). Should they block?
10. **Polytope stand-ins:** make a lit copy of that pack's material so they lose their dark edges, or leave them until Meshy models replace them?
11. **Git LFS is nearly full** (about 20 MB left by my count). More storage, or keep new pictures out of git from here on?

## For the Decisions Log

- The art direction is now semi-realistic painterly on URP Lit; the outline shader is retired; figures get a soft rim light instead.
- Tonemapping is Neutral (ACES muddied the painted colours). No film grain, no chromatic aberration.
- Glow is reserved for fire, lamps and lit windows, spells, ward-light, frost and the Mark; a tool checks it.
- One table (`AreaLookNumbers.cs`) holds every lighting and grading number; one component per scene applies it.
- Rebuilt art from Blender 2 lives on the laptop only (git-ignored), with the old pieces as the fallback.
- Rollback: tag `pre-art-switch` and `CRPG > Art > Restore Painted Look`.
