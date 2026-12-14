# Fence kit (queue item B5)

**Scope: world.** Weathered oak pickets, split rails, woven hazel hurdles, plain iron hinges. No Elder Age or Skarn motifs.

Concept: `docs/art/concepts/world/blender/fences/` (sheet A, NOTES.md). Built 2026-12-13.

## What is here

Same layout as the other kits: `fences.blend`, `blend/`, `fbx/`, `glb/`, `textures/`, `renders/` (per piece, plus `_demo_level.png` and `_demo_close.png`), `report/`. Rebuild with `bash run.sh` then `blender --background --python ../_lib/assemble.py -- .`.

## Pieces

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| fence_gate_double | 620 / 310 | 2048 | 3.04 x 0.19 x 1.00 | 684 |
| fence_gate_post | 60 / 30 | 1024 | 0.20 x 0.20 x 1.72 | 756 |
| fence_gate_single | 324 / 162 | 2048 | 1.32 x 0.16 x 1.00 | 1015 |
| fence_picket_panel | 264 / 132 | 1024 | 2.00 x 0.07 x 1.05 | 442 |
| fence_post | 60 / 30 | 1024 | 0.17 x 0.17 x 1.52 | 897 |
| fence_post_corner | 312 / 156 | 1024 | 0.72 x 0.19 x 1.62 | 672 |
| fence_post_end | 304 / 152 | 1024 | 0.68 x 0.55 x 1.61 | 610 |
| fence_post_round | 28 / 14 | 1024 | 0.16 x 0.16 x 1.55 | 935 |
| fence_rail_panel | 228 / 114 | 1024 | 2.24 x 0.09 x 0.90 | 544 |
| fence_wattle_panel | 184 / 92 | 2048 | 2.04 x 0.06 x 1.46 | 665 |

## Grid and pivots

- 2 m module. A panel runs along X between two post centres 2 m apart; pivot at bottom centre of the span, on the fence line. **Panels carry no posts**: put a post piece at every 2 m point (line, corner, end, round or gate post).
- Picket panel: eleven pointed pickets 8 cm wide, about 1.1 m high, on the −Y side of two rails. Rail panel: three split rails, top at 1.05 m, running 0.12 m past each post centre so they overlap inside the post. Wattle panel: woven hazel on seven stakes, 1.1 m.
- Posts: pivot at the centre of the post at ground level; they go 0.3 m below the ground. Line post 0.13 m square, 1.2 m; corner and end posts 0.15 m, 1.3 m; gate post 0.16 m, 1.4 m; round post 0.15 m across, 1.25 m (for rail and wattle runs).
- `fence_post_corner` has a raking brace toward +X; `fence_post_end` has a short brace toward −X and packing stones.
- `fence_gate_single`: a 1.2 m leaf, 1.1 m high, hinged at −X; pivot at the bottom centre of the opening, as the NOTES ask. Gate posts stand 0.68 m either side. To swing it in Unity, parent it to an empty at the hinge (x = −0.6).
- `fence_gate_double`: two 1.5 m leaves closing a 3.0 m opening, with a wooden drop bar; gate posts at ±1.58 m. It is one mesh, shown closed.

## Departures from the concept and the brief

1. **No shared trim sheets**; scripted (not sculpted) surface detail, as in the earlier kits.
2. **Panels have no posts of their own** (sheet A1 paints a panel with a post at each end). This keeps runs, corners and gates on the grid without doubled posts, at the cost of one more object per 2 m.
3. **The wattle is a flat panel with the weave baked in** (normal and colour), with real stakes and top and bottom rods. Loose twig ends are left out. Its silhouette is straighter than sheet A3.
4. **The double gate is one closed mesh**; a version with two separate leaves is a small change if the doors must open.
5. **No turf or moss patch at the post feet**, as the NOTES ask.
6. **A round post was added** for the rail and wattle runs (sheet A2 shows round posts).
7. **The gate latch is a plain iron bar**, simpler than detail A10.

## What a reference would have improved

- Whether gates must open in game (it decides the pivot and whether leaves are separate).
- The fence height against a character in Unity (1.1 m is the NOTES' working assumption).
