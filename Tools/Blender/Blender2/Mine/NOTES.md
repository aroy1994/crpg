# Mine (Blender-2, section 2.7)

24 old Mine pieces: 10 are covered by the 14 Dec `mine-kit` (skipped, swap in Batch 11), 14 rebuilt here to match
it. Built by `build.py` (pieces in `pieces.py`; `mkcommon.py` is a copy of the mine-kit's `common.py`, so the
materials are the kit's: wet brown-grey rock, old oak, rusty iron, warm lanterns; shared baking/export/preview code
in `../_lib/bakeset.py`). Run `./run.sh [piece ...]` (one Blender process; `--measure` checks sizes only).

## Skipped: the mine kit replaces them (for Batch 11's swap)
Sizes are x wide × y tall × z deep in Unity metres.

| Old piece (size) | Use instead (size) | Difference |
|---|---|---|
| crate (0.94 × 0.92 × 0.95) | `mine_crate_large` (0.94 × 0.60 × 0.61) | same width, 35 % lower, 36 % shallower; stack two or use `mine_crate_stack` where the old crate filled a space |
| crate_small (0.56 × 0.55 × 0.57) | `mine_crate_small` (0.54 × 0.50 × 0.51) | about 10 % smaller |
| ladder (0.78 × 3.14 × 0.73, leaning ~12°) | `mine_ladder` (0.40 × 3.00 × 0.07, upright) | narrower and 4 % shorter; lean it in the scene (rotate ~12° about x) |
| lantern_post (0.61 × 2.23 × 0.22) | `mine_lantern_post` (0.84 × 2.40 × 0.20) | arm 0.23 m longer, 8 % taller |
| mine_support_frame (3.42 × 2.90 × 0.32) | `mine_timber_frame` (3.00 × 2.80 × 0.29) | 12 % narrower opening: check tunnel walls and carts still fit |
| ore_cart (1.40 × 1.28 × 1.08) | `mine_cart_loaded` / `mine_cart_empty` (0.75 × 0.98 / 0.84 × 1.27) | smaller, and its track runs along z (the old cart's along x): rotate 90° |
| pickaxe (0.90 × 0.21 × 0.60) | clutter kit `pickaxe` (0.52 × 0.05 × 0.90) | same 0.90 m length, lies flat; rotate 90° about y to match the old heading |
| rail_straight (1.10 × 0.22 × 2.00) | `mine_rail_straight` (1.20 × 0.16 × 2.00) | wider gauge and sleepers: swap the whole track at once (with the carts) |
| rail_end (1.10 × 0.60 × 2.10) | `mine_rail_end_stop` (1.20 × 0.44 × 1.03) | half the length (stop block only): put a `mine_rail_straight` behind it |
| winch (2.36 × 1.98 × 1.59) | `mine_windlass` (1.34 × 1.32 × 1.12) | about 57 % the size (a hand windlass, not a big winch frame) |

## Rebuilt here

| Piece | Old size | New size | Tris LOD0 / LOD1 | Maps | Notes |
|---|---|---|---|---|---|
| barrel | 0.72 × 0.95 × 0.72 | 0.71 × 0.95 × 0.70 | 900 / – | 1K | oak staves, three iron hoops, chime and head boards |
| powder_keg | 0.52 × 0.60 × 0.54 | 0.51 × 0.60 × 0.52 | 640 / – | 1K | small tarred keg, iron hoops, plain red cloth tag (no marks) |
| powder_kegs_stack | 1.02 × 1.22 × 0.64 | 1.00 × 1.23 × 0.62 | 1948 / – | 1K | three kegs, two below and one on top |
| fuse_coil | 1.22 × 0.12 × 0.44 | 1.22 × 0.12 × 0.44 | 312 / – | 1K | coiled cord (turns baked onto a ring) with the free end run out |
| lantern_hanging | 0.22 × 0.85 × 0.22 | 0.22 × 0.83 × 0.22 | 592 / – | 1K + Emission | iron lantern on a hook and chain, warm flame in `lantern_hanging_glow` |
| mine_beam | 3.00 × 0.28 × 0.28 | 3.00 × 0.28 × 0.28 | 76 / – | 1K | hewn oak beam, chamfered, as the kit's timber |
| collapse_beams | 2.60 × 0.98 × 2.67 | 2.60 × 0.99 × 2.63 | 952 / – | 1K | a fallen cap beam, a snapped brace propped across it, a broken post, spikes, stones and grit |
| collapse_pile | 4.20 × 2.58 × 4.12 | 4.35 × 2.55 × 4.03 | 3108 / 1553 | 2K | heap of broken rock and grit covered in split blocks, a snapped cap beam and a post driven askew (x +3.7 %) |
| rubble_small | 0.76 × 0.38 × 1.08 | 0.76 × 0.39 × 1.06 | 394 / – | 1K | two broken stones and chips on a grit spill |
| rubble_medium | 2.04 × 0.67 × 1.98 | 2.04 × 0.67 × 1.94 | 654 / – | 1K | four blocks and smaller stones |
| rubble_large | 3.85 × 1.21 × 3.80 | 3.81 × 1.15 × 3.76 | 1374 / – | 2K | five big blocks and smaller stones (y -4.8 %) |
| rock_wall_a | 2.83 × 4.00 × 2.76 | 2.85 × 4.01 × 2.76 | 1904 / – | 2K | standing mass of bedded, broken mine rock, foot sunk 0.24 m |
| rock_wall_b | 2.73 × 4.48 × 2.96 | 2.78 × 4.47 × 3.01 | 1884 / – | 2K | as a, leaning, foot sunk 0.27 m |
| rock_wall_c | 2.91 × 5.26 × 2.87 | 3.01 × 5.28 × 2.89 | 1904 / – | 2K | as a, tallest, foot sunk 0.30 m |

Every rebuilt piece is within 5 % of the old size on each axis with the old pivot (centre and lowest point; rubble
and collapse pieces sink 3–10 cm into the floor as before, rock walls 0.24–0.30 m).

## How they are made
- As the mine kit: low polys with packed UVs baked in Cycles from high polys (`mk.facets` broken faces for every
  rock and stone, never Worley paving) to per-piece maps in `maps/<piece>/`: `T_<piece>_BaseColor`, `_Normal`
  (OpenGL), `_Mask` (R metal, G AO, B curvature, A smoothness), `_ORM` (for the GLB), plus `_Emission` on the
  lantern. 1K for props, 2K for the rock walls, collapse_pile and rubble_large. `maps/<piece>/bake/` holds raw passes.
- One material slot `<piece>`; the lantern adds `lantern_hanging_glow` (warm flame, Emission map) so Unity can
  flicker it. No `wear` attribute: damp and grime are baked into the maps.
- FBX in old axes (Y up, front = -Z in Unity), objects `<piece>` / `<piece>_LOD1` (LOD1 at 50 % on pieces over 2k);
  GLB (LOD0) beside it. Previews `previews/<piece>.png` (three-quarter ~50° down, front, side, 1.8 m figure; the
  lantern also under dim cold light). 3 review rounds.

## Still off
- Rock walls are free-standing masses (as the old ones were), on the browner "rubble" tones of the kit's rock recipe; a reference picture of how the tunnel walls should
  meet would help.
- The powder kegs' red tags are plain (no marks or letters). The collapse pile's beam ends are hidden in rubble.
- The fuse coil's turns are baked onto a ring (flat from very close).
