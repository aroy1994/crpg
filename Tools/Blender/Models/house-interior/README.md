# Silverdell house interior kit (queue item B2)

**Scope: world.** Timber-framed house: oak frame, ochre lime plaster, limestone plinth, slate roof. No Elder Age or Skarn motifs, no Sun motifs.

Concept: `docs/art/concepts/world/blender/house-interior/` (sheets A–C and NOTES.md). Built 2026-12-13.

## What is here

Same layout as the mine kit: `house-interior.blend` (all pieces, LODs hidden, a `demo_level` collection), `blend/`, `fbx/`, `glb/`, `textures/` (BaseColor, Normal, Mask, ORM per piece), `renders/` (`_34`, `_front`, `_scale` per piece, plus `_demo_level.png` and `_demo_close.png`), `report/`. Rebuild with `bash run.sh` then `blender --background --python ../_lib/assemble.py -- .`. Binary outputs are ignored by Git.

## Pieces

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| house_ceiling | 68 / 34 | 2048 | 2.00 x 2.00 x 0.24 | 489 |
| house_chimney | 56 / 27 | 2048 | 0.90 x 0.90 x 1.60 | 612 |
| house_corner_post | 38 / 18 | 1024 | 0.42 x 0.42 x 3.00 | 383 |
| house_corner_post_low | 38 / 18 | 1024 | 0.42 x 0.42 x 0.90 | 605 |
| house_door_leaf | 264 / 132 | 2048 | 1.00 x 0.09 x 1.95 | 674 |
| house_floor_flagstone | 10 / 4 | 1024 | 2.00 x 2.00 x 0.08 | 374 |
| house_floor_plank | 10 / 4 | 1024 | 2.00 x 2.00 x 0.06 | 381 |
| house_gable_end | 170 / 84 | 2048 | 4.01 x 0.31 x 1.99 | 371 |
| house_hearth | 278 / 138 | 2048 | 1.68 x 0.90 x 1.20 | 475 |
| house_roof_eave | 116 / 58 | 2048 | 2.00 x 1.43 x 1.44 | 498 |
| house_roof_gable | 304 / 152 | 2048 | 4.64 x 2.00 x 2.57 | 262 |
| house_roof_hip_end | 142 / 70 | 2048 | 4.73 x 4.37 x 2.47 | 206 |
| house_roof_ridge | 100 / 50 | 1024 | 0.48 x 2.00 x 0.36 | 463 |
| house_roof_valley | 172 / 86 | 2048 | 4.47 x 4.46 x 2.47 | 210 |
| house_shutters | 248 / 124 | 2048 | 1.00 x 0.09 x 1.20 | 866 |
| house_stairs_l | 526 / 262 | 2048 | 3.68 x 3.21 x 4.13 | 299 |
| house_stairs_straight | 266 / 132 | 2048 | 1.13 x 5.04 x 4.27 | 324 |
| house_wall_brick | 234 / 116 | 2048 | 2.00 x 0.36 x 3.00 | 324 |
| house_wall_doorway | 286 / 142 | 2048 | 2.00 x 0.38 x 3.00 | 391 |
| house_wall_doorway_low | 254 / 126 | 1024 | 2.00 x 0.38 x 0.90 | 353 |
| house_wall_plain | 234 / 116 | 2048 | 2.00 x 0.36 x 3.00 | 323 |
| house_wall_plain_4m | 346 / 172 | 2048 | 4.00 x 0.36 x 3.00 | 233 |
| house_wall_plain_4m_low | 262 / 130 | 1024 | 4.00 x 0.36 x 0.90 | 210 |
| house_wall_plain_low | 178 / 88 | 1024 | 2.00 x 0.36 x 0.90 | 294 |
| house_wall_wattle | 234 / 116 | 2048 | 2.00 x 0.36 x 3.00 | 324 |
| house_wall_window | 246 / 122 | 2048 | 2.00 x 0.39 x 3.00 | 364 |
| house_window_casement | 172 / 86 | 1024 | 1.00 x 0.10 x 1.20 | 423 |

## Grid and pivots

- 2 m module, 3.0 m storey, walls 0.3 m thick centred on the grid line. Wall pivot: bottom centre on the grid line, outer face toward −Y; see `../UNITY-NOTES.md` for the Unity axes.
- **Corners:** walls run the full 2 m or 4 m, so two walls overlap in a 0.3 m square at each grid node. `house_corner_post` (0.34 m square, on a 0.42 m plinth block) stands on the node and covers the overlap. It serves corners, T-junctions (sheet A5) and crossings, so there is no separate T piece.
- `_low` pieces are the 0.9 m cutaway versions. A window wall cut at 0.9 m is the same as a plain wall, so use `house_wall_plain_low` for it.
- Floor tiles and the ceiling: pivot at bottom centre, so a floor's top is at +0.06 m (plank) or +0.08 m (flagstone). Sink them by that much if walls and floors share z = 0. The ceiling's underside is z = 0 and the boards on top (z = 0.24) are the floor above.
- Stairs: pivot at bottom centre of the footprint, rising toward +Y. 17 risers of 0.1765 m, treads 0.28 m, 1.0 m wide. The L stair turns toward +X after 8 risers.
- Roofs: 45° pitch over a 4 m span, 0.3 m eave overhang, z = 0 is the wall top. `house_roof_gable` is a 2 m run; `house_roof_hip_end` and `house_roof_valley` are 4 × 4 m cells; `house_gable_end` is the triangle of wall that closes a gable run.
- `house_door_leaf`: pivot at the foot of the **hinge edge** (leaf runs along +X), so it swings about its own origin. Fits the 1.1 × 2.0 m doorway.
- `house_window_casement` and `house_shutters`: pivot bottom centre; set them at z = 1.0 in the window wall.

## Suggested colliders

One box per wall (leave the doorway open), one per stair flight as a ramp, box on the hearth and chimney. None on floors beyond the ground plane.

## Departures from the concept and the brief

1. **No shared trim sheets**; each piece has its own bake (same as B1).
2. **Scripted detail, not sculpted.** Stonework, slates, plaster and planks are generated patterns baked to normal maps. They vary per piece and do not tile visibly, but they are plainer than a hand sculpt.
3. **Flagstones are squared flags in uneven courses**, not the rounded crazy-paving on sheet A7, because the brief forbids procedural crazy-paving.
4. **Brick nogging is diagonal running bond**, not true herringbone (sheet A8).
5. **The hearth has a flat oak mantel over a square opening**, not the stone arch on sheet C5. The pot and crane are there; the fire is left to a Unity light.
6. **Window glass is opaque** (painted green glass in lead). There is no transparency in this pipeline yet.
7. **The chimney has no roof-base skirt** (sheet B8 shows a small roof patch under it); it stands straight on the roof.
8. **Triangle counts are mostly under budget** because large flat surfaces are single quads with baked detail. The stairs are well under (budget 600–1k).
9. **No 4 m doorway or window walls**; combine 2 m pieces.
10. Materials use URP Lit; see `../UNITY-NOTES.md` for the wall-fade open point.

## What a reference would have improved

- A straight-on painted elevation of the plaster with the amount of staining wanted.
- The slate size at game distance (I used about 13 cm exposed, 13–24 cm wide).
- The hearth arch in front view with dimensions.
