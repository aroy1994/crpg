# Chapel interior kit (queue item B3)

**Scope: world.** A small village chapel: whitewash over rubble, pale limestone, oak, slate. No Elder Age or Skarn motifs. No rose window, no crosses. Candles are unlit.

Concept: `docs/art/concepts/world/blender/chapel-interior/` (sheets A and B, NOTES.md). Built 2026-12-13.

## What is here

Same layout as the other kits: `chapel-interior.blend` (all pieces, LODs hidden, `demo_level` collection), `blend/`, `fbx/`, `glb/`, `textures/`, `renders/` (per piece, plus `_demo_level.png` and `_demo_close.png`), `report/`. Rebuild with `bash run.sh` then `blender --background --python ../_lib/assemble.py -- .`.

## Pieces

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| chapel_altar | 398 / 198 | 2048 | 1.80 x 0.83 x 1.33 | 500 |
| chapel_apse | 1200 / 600 | 2048 | 4.62 x 2.39 x 4.51 | 165 |
| chapel_apse_roof | 5 / 2 | 2048 | 5.50 x 2.62 x 2.15 | 425 |
| chapel_arcade_bay | 364 / 182 | 2048 | 4.00 x 0.68 x 4.50 | 234 |
| chapel_bell_turret | 516 / 258 | 2048 | 1.41 x 1.41 x 2.45 | 420 |
| chapel_buttress | 28 / 14 | 2048 | 0.90 x 0.90 x 3.80 | 531 |
| chapel_candle_stand | 472 / 236 | 1024 | 0.46 x 0.40 x 1.52 | 1392 |
| chapel_door | 140 / 70 | 2048 | 1.16 x 0.08 x 2.83 | 627 |
| chapel_floor_flagstone | 10 / 4 | 1024 | 2.00 x 2.00 x 0.08 | 374 |
| chapel_font | 166 / 83 | 2048 | 0.83 x 0.83 x 0.93 | 969 |
| chapel_lectern | 168 / 84 | 2048 | 0.60 x 0.51 x 1.19 | 1039 |
| chapel_offering_table | 830 / 414 | 2048 | 1.20 x 0.62 x 0.98 | 809 |
| chapel_pew | 168 / 84 | 2048 | 2.00 x 0.54 x 0.90 | 634 |
| chapel_roof_truss_bay | 576 / 288 | 2048 | 5.20 x 4.00 x 3.43 | 179 |
| chapel_sun_relief | 25 / 12 | 1024 | 0.62 x 0.00 x 0.61 | 2479 |
| chapel_wall_doorway | 352 / 176 | 2048 | 2.00 x 1.25 x 4.50 | 305 |
| chapel_wall_doorway_low | 66 / 32 | 1024 | 2.00 x 1.25 x 0.92 | 265 |
| chapel_wall_lancet | 364 / 182 | 2048 | 4.00 x 0.64 x 4.50 | 221 |
| chapel_wall_plain | 54 / 26 | 2048 | 4.00 x 0.60 x 4.50 | 246 |
| chapel_wall_plain_2m | 54 / 26 | 2048 | 2.00 x 0.60 x 4.51 | 346 |
| chapel_wall_plain_2m_low | 12 / 6 | 1024 | 2.00 x 0.60 x 0.90 | 335 |
| chapel_wall_plain_low | 12 / 6 | 1024 | 4.00 x 0.60 x 0.90 | 237 |

## Grid and pivots

- 2 m module. Walls are 4 m (and 2 m) wide, 4.5 m high, 0.5 m thick, centred on the grid line; pivot at bottom centre, outer face toward −Y. The top 0.2 m is an oak wall plate.
- Lancet: 0.8 × 2.4 m, sill at 1.2 m. Arcade bay: 2.6 m clear, springing at 2.3 m, apex about 4.1 m, piers 0.6 m thick. Doorway: 1.2 m wide, about 2.6 m to the point, in a 2 m wall, with two steps on the outer side; the door sill is 0.2 m above the ground.
- `chapel_door`: pivot at the foot of the hinge edge; set it at z = 0.2.
- `chapel_apse`: five sides of a ten-sided end, 4 m across the open side, bulging toward −Y; pivot at the centre of the open side. `chapel_apse_roof` shares that pivot and sits at the wall top.
- `chapel_roof_truss_bay`: 4 m long, for a nave 4 m wide between grid lines. z = 0 is the wall top (4.5 m). Its arch braces and wall posts hang 1 m below that against the inner wall faces. The NOTES leave the nave width open (the overview shows about 5 m); a wider nave needs this piece rebuilt, which is one number in `pieces_arch.py`.
- `chapel_buttress`: its back (y = 0) goes against a wall's outer face.
- `chapel_bell_turret`: 1.2 m square, pivot bottom centre; stands on the ridge.
- Furniture: pivot at floor centre, front toward −Y.
- `chapel_sun_relief`: optional flat gold relief, a **solid disc with exactly 7 rays**, no ring, halo or glow. It lies in the XZ plane facing −Y, 0.64 m across, pivot at its centre. It is on no other piece.

## Departures from the concept and the brief

1. **No shared trim sheets**; scripted (not sculpted) surface detail, as in B1 and B2.
2. **Low (0.9 m) cutaways** exist for the plain walls and the doorway. A lancet wall cut at 0.9 m is a plain low wall. There is no low arcade bay or low apse.
3. **The arcade bay's arch is a two-centred pointed arch** with a dressed stone surround; the piers have a plain impost block, no moulded capitals or bases.
4. **The apse windows are narrow lancets (0.4 m)**, plainer than sheet A4.
5. **Window glass is opaque** dark leaded glass.
6. **The font's top course is plain**: no carving. Its lid is boarded straight across (a fan of boards would have drawn rings, which the guardrails forbid).
7. **Linen cloths are flat-hanging panels**, without sculpted folds or a frayed hem.
8. **Pew ends are plain rectangles**, not the curved profile on sheet B1.
9. **The lectern's book** is a plain closed block with no lettering.
10. Pew rows (sheet B2) and the overview (B8) are layouts, not pieces; see the demo level.

## What a reference would have improved

- The nave width, fixed.
- A side view of the pew end and the truss with dimensions.
- How much bare rubble should show through the whitewash (I followed detail A10).
