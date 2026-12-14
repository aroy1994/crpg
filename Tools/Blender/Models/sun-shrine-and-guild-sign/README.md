# Sun shrine and guild sign (queue item C5)

**Scope: world.** Two wayside Sun shrines, a Sun-plaque post, the Sun emblem on its own, and a guild sign in wall-bracket and free-standing forms. No Elder Age or Skarn motifs. The Sun emblem is a solid gold disc with exactly seven rays, ray 1 straight up; no ring, band, halo, glow or emissive. No lettering anywhere.

Concept: `docs/art/concepts/world/blender/sun-shrine-and-guild-sign/` (three sheets, NOTES.md). The sheets are marked "Draft, not approved"; the queue lists the item as ready. Built 2026-12-14.

## What is here

`sun-shrine-and-guild-sign.blend`, `blend/`, `fbx/`, `glb/`, `textures/` (BaseColor, Normal, ORM per piece), `renders/`, `report/`. Rebuild with `bash run.sh` then `blender --background --python ../_lib/assemble.py -- .`. The scripts reuse the helpers in `../chapel-interior/common.py`, so that folder must be present.

## Pieces

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| guild_emblem_plate | 35 / 17 | 512 | 0.74 x 0.02 x 0.56 | 562 |
| guild_sign_post | 1062 / 530 | 2048 | 1.35 x 0.60 x 2.60 | 678 |
| guild_sign_post_blank | 1012 / 506 | 2048 | 1.35 x 0.60 x 2.60 | 687 |
| guild_sign_wall | 1034 / 516 | 1024 | 1.22 x 0.10 x 1.06 | 521 |
| guild_sign_wall_blank | 984 / 492 | 1024 | 1.22 x 0.10 x 1.06 | 539 |
| sun_emblem | 140 / 70 | 512 | 1.02 x 0.04 x 1.00 | 558 |
| sun_plaque_post | 666 / 332 | 1024 | 0.60 x 0.45 x 2.32 | 416 |
| sun_shrine_large | 1270 / 634 | 2048 | 2.85 x 2.01 x 2.99 | 219 |
| sun_shrine_small | 366 / 183 | 2048 | 1.52 x 1.22 x 2.00 | 399 |

| Piece | What it is |
|---|---|
| sun_shrine_small | two-tier stone plinth, limewashed stele with a niche and stone shelf, emblem (disc radius 0.12) in the niche, slate gable |
| sun_shrine_large | three stone steps, limewashed back wall with the emblem (disc radius 0.30), low rubble side walls, stone altar table, two oak posts on stone pads, open truss, slate roof, a small emblem plaque on the truss |
| sun_plaque_post | oak post on a two-tier stone foot, board cap, framed plaque with the emblem (disc radius 0.10), two iron straps |
| sun_emblem | the emblem alone, disc radius 0.30, 1.05 m across, to fix on any wall |
| guild_sign_wall | iron wall plate, arm and curved brace, two chains, 0.9 x 0.7 black oak board with the default emblem on both faces |
| guild_sign_post | oak post on a stone foot, arm with a knee brace and two iron straps, two chains, 0.7 x 0.9 board with the emblem on both faces |
| guild_sign_wall_blank, guild_sign_post_blank | the same signs with bare boards |
| guild_emblem_plate | the default emblem (three-peaked mountain over crossed mining picks, flat grey relief) on a thin black oak plate, 0.74 x 0.56, to fix on a blank board |

## Pivots

- Shrines, plaque post, post sign: centre of the footprint on the ground, front toward −Y. The post sign's arm runs toward +X.
- Wall sign: wall plate centre at the origin; the wall is the plane x = 0; the arm runs out along +X; the board hangs down and faces −Y and +Y.
- Sun emblem and emblem plate: centre of the back at the origin, facing −Y.

## The Sun emblem

Built to the NOTES' rule: disc radius rd, seven kite rays from 0.80 rd to 1.75 rd with base half-width 0.34 rd, overall diameter 3.5 rd, a gently domed disc. Relief is 0.03 m on the 0.30 disc and scaled down on the smaller ones (0.029 on a 0.12 disc would be a lump, not a relief). Gold is #C9A44C, plain metal, not emissive.

## Departures from the concept and the brief

1. **A second, small emblem on the large shrine's truss.** From the game camera the roof hides the wall emblem completely, so the shrine would not read as a Sun shrine in play. The extra plaque (disc radius 0.10) sits on the front king post. Easy to remove if not wanted.
2. **The large shrine's roof stops 0.28 m short of the front step** (it covers y −0.72 to +1.0), for the same reason: a deeper overhang hid the truss plaque too.
3. **Oak barge boards and ridge board on both roofs**, including the small shrine, where the sheet shows bare slate edges.
4. **Little moss.** The sheets show moss on the roofs and plinths; the stone and slate here carry only light staining.
5. **Free-standing sign board is portrait (0.7 wide, 0.9 high)** as drawn on the sheet; the NOTES give 0.9 x 0.7 without saying which way round.
6. **The wall bracket is plainer than the sheet**: one curved brace, no scrollwork (which would also come close to closed rings).
7. **The guild emblem is flat relief shapes with baked edges**, about 5 mm proud of the board. The "swappable plate" is covered two ways: blank versions of both signs, and the emblem as its own plate.
8. **Triangle counts are below the NOTES' ranges** (small shrine 366, large 1,270): the masonry, plaster and slate detail is all in the baked maps. Texel density on the large shrine is 215 px per metre on a 2K map, under the 512 target; it would need a 4K map or a trim sheet to reach it.
9. No LOD2; no trim sheets.

## What a reference would have improved

- The real guild emblem, when one is chosen.
- A picture of how much moss and weathering the town's stonework should carry.
- A ruling on the roof hiding the emblem: a camera-side roof fade in Unity would let the large shrine keep the sheet's deeper roof.
