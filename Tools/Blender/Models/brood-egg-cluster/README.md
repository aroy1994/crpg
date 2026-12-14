# Brood-mother egg cluster (queue item C9b)

**Scope: world.** Smooth, taut, pearly egg sacs on cave rock for the brood-mother's lair: one loose sac and clusters of 5, 12 (the default) and 30. The sacs are opaque and unlit: nothing shows inside, no glow, no emissive, no slime or fluid, no blue-white or violet. No Elder Age or Skarn motifs, no rings, no text.

Concept: `docs/art/concepts/world/blender/brood-egg-cluster/` (NOTES.md and one sheet). The sheet is marked "Draft, not approved"; the queue lists the item as ready. Built 2026-12-14.

## What is here

`brood-egg-cluster.blend`, `blend/`, `fbx/`, `glb/`, `textures/` (BaseColor, Normal, ORM per piece), `renders/`, `report/`. Rebuild with `bash run.sh` then `blender --background --python ../_lib/assemble.py -- .`. The scripts reuse `../clutter/common.py` and the kits under it.

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| egg_sac | 216 / 108 | 512 | 0.25 x 0.25 x 0.31 | 736 |
| egg_cluster_small (5 sacs) | 972 / 486 | 512 | 0.57 x 0.46 x 0.54 | 326 |
| egg_cluster_medium (12 sacs, default) | 2544 / 1272 | 1024 | 0.94 x 0.89 x 0.57 | 402 |
| egg_cluster_large (30 sacs) | 4152 / 2076 | 2048 | 1.55 x 1.14 x 1.01 | 495 |

Pivots: clusters at the centre of the rock footprint, lowest point at Z = 0, front toward -Y. The single sac at the centre of its pad. 1 unit = 1 m, Y up on export. No LOD2 (nothing is over 5k).

Colours follow the notes: sac skin #E4D9C0 shading to #C9BB9C low down, pads #8A7A5C, rock #6F6A60 with darker damp near the floor. Sac roughness is about 0.58 (a soft satin highlight, not wet).

## Departures from the concept

1. **Sacs are smaller than the single-sac size in the notes** on the 5 and 12 clusters (about 0.19 wide by 0.25 tall, against 0.22 to 0.30 wide), because twelve sacs of the stated size do not fit on a 0.95 m rock. The loose sac and the large cluster use the stated size.
2. **The small cluster is 0.54 tall** (target 0.45) and the large one is 1.55 wide (target 1.50).
3. **The medium cluster is one layer**, three sacs inside a ring of nine, as in the top view. The large cluster is three layers (19, 8, 3).
4. **The rock is a low faceted ledge**, plainer than the craggy painted one.
5. **The large cluster has a 2K map** (the notes suggest 1K) to keep about 500 px per metre; each piece has its own textures instead of one shared sac atlas.

## Known limits

- Where sacs touch each other or their pads, the bake leaves a few small dark or pale nicks in the crevices. They do not show at game distance.
- Sacs are 10 to 12 sided, so a close camera shows straight edges on the outline.

## For the owner

A reference for the brood-mother's own colours beside these would help check the match; the Meshy brood-mother files were not opened for this build.
