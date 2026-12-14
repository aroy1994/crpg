# Guild hall interior kit (queue item B4)

**Scope: world.** A timber guild hall: heavy dark oak, ochre lime plaster, a grey stone lower course, slate. No Elder Age or Skarn motifs. No heraldry, banners or signs. The hearth is unlit.

Concept: `docs/art/concepts/world/blender/guild-interior/` (sheets A and B, NOTES.md). Built 2026-12-13.

## What is here

Same layout as the other kits: `guild-interior.blend` (all pieces, LODs hidden, `demo_level` collection), `blend/`, `fbx/`, `glb/`, `textures/`, `renders/` (per piece, plus `_demo_level.png` and `_demo_close.png`), `report/`. Rebuild with `bash run.sh` then `blender --background --python ../_lib/assemble.py -- .`.

## Pieces

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| guild_bench | 96 / 48 | 1024 | 2.00 x 0.32 x 0.45 | 506 |
| guild_column | 552 / 276 | 2048 | 1.23 x 1.23 x 4.00 | 466 |
| guild_dais | 50 / 25 | 2048 | 4.00 x 2.00 x 0.31 | 398 |
| guild_door_leaf | 236 / 118 | 2048 | 1.00 x 0.17 x 2.60 | 609 |
| guild_floor_plank | 10 / 4 | 1024 | 2.00 x 2.00 x 0.06 | 381 |
| guild_gallery | 1414 / 706 | 2048 | 4.00 x 2.00 x 4.04 | 250 |
| guild_hearth | 344 / 171 | 2048 | 3.16 x 1.45 x 2.40 | 295 |
| guild_master_chair | 306 / 152 | 2048 | 0.61 x 0.61 x 1.22 | 866 |
| guild_roof_bay | 416 / 208 | 2048 | 6.90 x 4.00 x 3.63 | 158 |
| guild_roof_truss | 352 / 176 | 2048 | 6.30 x 0.24 x 3.06 | 357 |
| guild_stairs | 596 / 298 | 2048 | 1.42 x 5.04 x 4.32 | 282 |
| guild_trestle_table | 264 / 132 | 2048 | 3.00 x 0.93 x 0.81 | 545 |
| guild_wall_door | 282 / 140 | 2048 | 4.00 x 0.60 x 4.00 | 229 |
| guild_wall_door_low | 38 / 19 | 1024 | 4.00 x 0.56 x 1.00 | 282 |
| guild_wall_plain | 450 / 224 | 2048 | 4.00 x 0.48 x 4.00 | 212 |
| guild_wall_plain_2m | 150 / 74 | 2048 | 2.00 x 0.48 x 4.00 | 313 |
| guild_wall_plain_2m_low | 6 / 3 | 1024 | 2.00 x 0.48 x 1.00 | 362 |
| guild_wall_plain_low | 6 / 3 | 1024 | 4.00 x 0.48 x 1.00 | 256 |
| guild_wall_window | 390 / 194 | 2048 | 4.00 x 0.52 x 4.00 | 208 |

## Grid and pivots

- 2 m module. Walls are 4 m (and 2 m) wide, 4.0 m high, 0.4 m thick, with a 1.0 m stone lower course; pivot at bottom centre on the grid line, outer face toward −Y.
- Long window: 2.4 × 1.4 m, sill at 1.5 m, six lights. Door wall: a 2.0 × 2.6 m opening in a stone surround with a flat lintel.
- `guild_door_leaf`: one 1.0 × 2.6 m leaf, pivot at the foot of its hinge edge. Use it twice; mirror the second (scale X −1). Set it on the 0.06 m threshold.
- `guild_column`: 0.4 m square, 4.0 m to the top of its head beams, pivot at floor centre; one at each 4 m bay line.
- `guild_roof_truss` and `guild_roof_bay`: for a hall 6 m wide between grid lines. z = 0 is the wall top (4.0 m). The bay is 4 m long and holds slate, boarding, purlins, rafters and ridge; put a truss at each bay line. They are separate so Unity can fade them. The 6 m span is the NOTES' working assumption.
- `guild_gallery`: 4 × 2 m, floor at 3.0 m, 1.0 m rail on the open (−Y) side, two posts under the front beam; the +Y edge goes against a wall.
- `guild_stairs`: 17 risers of 0.176 m, run 0.28 m, 1.2 m wide, rising toward +Y; pivot at the centre of the footprint.
- `guild_dais`: 4 × 2 × 0.3 m in two steps; the +Y edge goes against a wall. `guild_hearth`: 3.0 m wide, 2.4 m tall, back toward +Y.
- Furniture: pivot at floor centre; the chair faces −Y.

## Departures from the concept and the brief

1. **No shared trim sheets**; scripted (not sculpted) surface detail, as in the earlier kits.
2. **The door wall is 4 m wide**, not the 2.4 m of drawing A10, so it sits on the 2 m grid. The opening is the drawn 2.0 × 2.6 m.
3. **Low (1.0 m) cutaways are the bare stone course**, 0.1 m taller than the 0.9 m in the NOTES, because the course is drawn 1 m high. A window wall cut down is a plain low wall.
4. **The doors have a plain bar pull**, not the ring pulls on A7.
5. **The gallery has a rail on its long side only**; end rails depend on the layout. Its back posts are left out because that edge sits against a wall.
6. **The hearth's upper part is stone** to 2.4 m, not the plastered timber hood on B4.
7. **Window glass is opaque** dark leaded glass.
8. **Straw on the floor (A6)** is left out; the floor tile is boards only, without visible joists.
9. **The plain wall's braces meet in a pointed arch**, a little sharper than the round one on A1.

## What a reference would have improved

- The hall width, fixed (it sets the truss and roof bay).
- A side view of the gallery showing how it meets the wall and the stair head.
