# Mine kit (queue item B1)

**Scope: world.** Ordinary worked mine: hewn rock, oak timber, iron, mud. No Elder Age look anywhere in this kit.

Concept: `docs/art/concepts/world/blender/mine-kit/` (sheets A–D and NOTES.md). Built 2026-12-13.

## What is here

| Path | What |
|---|---|
| `mine-kit.blend` | All 29 pieces, one collection each, laid out on a 6 m grid; LOD1 meshes in the hidden `mine_kit_LODs` collection; a `demo_level` collection with a small assembled level, lights and camera |
| `blend/<piece>.blend` | One file per piece (LOD0 + LOD1, final material) |
| `fbx/<piece>.fbx`, `glb/<piece>.glb` | Exports. FBX holds `SM_<piece>_LOD0` and `_LOD1`. GLB has its textures embedded |
| `textures/` | `T_<piece>_BaseColor`, `_Normal`, `_Mask` (URP: R metallic, G AO, B curvature, A smoothness), `_ORM` (glTF), `_Emission` (lantern only); `textures/bake/` keeps the raw AO and curvature bakes |
| `renders/` | Per piece: `_34` (game camera angle), `_front`, `_scale` (beside the 1.8 m figure). Roof caps have `_under` instead of `_front`. `_demo_level.png` and `_demo_close.png` show the kit assembled |
| `report/<piece>.json` | Tri counts, size, texel density |
| `*.py`, `run.sh` | The build. `bash run.sh` rebuilds everything, `bash run.sh <piece> ...` rebuilds some, then `blender --background --python assemble.py` |

Binary outputs (.blend, .fbx, .glb, textures, renders) are ignored by Git; only the scripts, reports and notes are committed.

## Pieces

Pivot is the floor centre of every piece (cells and roof caps: centre of the 4 m cell at floor level; rails: centre of the run at ground level; carts: between the wheels at rail-top contact). Front is Blender −Y, which is Unity +Z.

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| mine_tunnel_straight | 1724 / 862 | 2048 | 4.00 x 4.00 x 3.09 | 199 |
| mine_tunnel_straight_timbered | 2292 / 1146 | 2048 | 4.00 x 4.00 x 3.08 | 176 |
| mine_tunnel_corner | 1839 / 919 | 2048 | 4.00 x 4.00 x 3.04 | 198 |
| mine_tunnel_tee | 1450 / 724 | 2048 | 4.00 x 4.00 x 3.05 | 231 |
| mine_tunnel_crossing | 1052 / 526 | 2048 | 4.00 x 4.00 x 2.98 | 300 |
| mine_tunnel_dead_end | 2372 / 1186 | 2048 | 4.00 x 4.00 x 3.08 | 175 |
| mine_tunnel_ramp | 1664 / 831 | 2048 | 4.00 x 4.00 x 3.94 | 199 |
| mine_tunnel_roof_straight | 320 / 160 | 2048 | 4.00 x 4.00 x 0.97 | 279 |
| mine_tunnel_roof_junction | 320 / 160 | 2048 | 4.00 x 4.00 x 0.94 | 280 |
| mine_timber_frame | 284 / 142 | 2048 | 3.00 x 0.29 x 2.80 | 542 |
| mine_timber_post | 88 / 44 | 1024 | 0.50 x 0.51 x 2.30 | 471 |
| mine_timber_double_frame | 696 / 348 | 2048 | 3.00 x 2.40 x 2.80 | 354 |
| mine_timber_box | 832 / 416 | 2048 | 2.08 x 2.09 x 2.39 | 389 |
| mine_shoring_panel | 560 / 280 | 2048 | 2.06 x 0.15 x 2.00 | 486 |
| mine_lantern_post | 288 / 144 | 1024 | 0.84 x 0.20 x 2.40 | 488 |
| mine_rail_straight | 212 / 106 | 1024 | 1.20 x 2.00 x 0.15 | 343 |
| mine_rail_curve | 524 / 262 | 2048 | 2.66 x 2.66 x 0.15 | 548 |
| mine_rail_switch | 916 / 457 | 2048 | 3.00 x 4.07 x 0.70 | 371 |
| mine_rail_crossing | 684 / 341 | 2048 | 4.00 x 4.00 x 0.15 | 339 |
| mine_rail_end_stop | 280 / 140 | 1024 | 1.20 x 1.03 x 0.44 | 389 |
| mine_cart_empty | 636 / 318 | 2048 | 0.75 x 1.27 x 0.84 | 626 |
| mine_cart_loaded | 1240 / 620 | 2048 | 0.75 x 1.27 x 0.98 | 539 |
| mine_cart_wrecked | 1392 / 696 | 2048 | 2.38 x 1.96 x 0.94 | 550 |
| mine_hand_cart | 1132 / 566 | 2048 | 0.90 x 1.76 x 0.55 | 753 |
| mine_ladder | 340 / 170 | 1024 | 0.40 x 0.07 x 3.00 | 593 |
| mine_crate_small | 672 / 336 | 1024 | 0.54 x 0.51 x 0.50 | 436 |
| mine_crate_large | 672 / 336 | 1024 | 0.94 x 0.61 x 0.60 | 344 |
| mine_crate_stack | 2688 / 1344 | 2048 | 1.58 x 0.77 x 1.60 | 406 |
| mine_windlass | 774 / 386 | 2048 | 1.34 x 1.12 x 1.32 | 682 |

Every piece has a LOD1 at half the triangles. Nothing is over 5k, so there is no LOD2.

Each piece has four textures (BaseColor, Normal, Mask, ORM); the lantern post adds Emission (amber glass only, per the NOTES hex).

## How the pieces fit

- Cells are 4 m square. The passage is 3.0 m wide with a 0.5 m rock skirt each side; the seat plane for timber and roof caps is 2.8 m.
- All cell openings share one wall profile, so any cell meets any other on the 4 m grid. Rotate in 90° steps.
- Cells are open-topped. A roof cap sits on top (same pivot) and can be hidden or faded on its own. Use `roof_straight` over straights, the ramp's low end and dead ends, `roof_junction` over corner, tee and crossing.
- Rails: straight is 2 m, so two per cell. Gauge 0.6 m, rail top 0.12 m. Carts are modelled to sit at z = 0.12.
- The ramp rises 1 m over the 4 m run (low end at −Y).
- Timber frames fit the passage (3.0 m wide, 2.8 m tall) and stand every 2 m.

## Suggested colliders

- Cells: one box per wall run (0.5 m thick, 2.8 m tall) and the floor plane; a single slanted box for the ramp floor. Pillars at junction corners: a 1 m box each.
- Timber posts and frames: boxes on the posts only. Rails: none (walkable). Carts, crates, windlass: one box. Ladder: none, or a trigger.

## Departures from the concept and the brief

1. **No shared trim sheets.** Every piece has its own baked texture set. A trim sheet for timber and one for rail would cut memory a lot; I'd do it as a second pass once the look is approved.
2. **Tunnel cells are about 175–300 px per m at 2K**, lower than the props (350–750). They are big surfaces; 4K or a tiling rock detail layer would be the fix.
3. **High-poly detail is scripted, not hand-sculpted.** The rock is layered broken facets and pick scallops, the timber is adzed facets, splits and chips. It bakes cleanly but has less authored character than a sculpt.
4. **Only two roof caps** (straight, junction). No sloped cap for the ramp.
5. **Triangle budgets:** `mine_rail_switch` is 916 (budget 600), `mine_rail_curve` 524 (budget 500), `mine_crate_stack` 2688 (three crates plus loose boards as one prop; the single crates are 672). The roof caps and the single post are under their budget minimums.
6. **Cart wheels** are a solid disc with the spokes baked in, not cut out. The hand cart's wooden wheel has real spokes.
7. **C11 "cart on track"** is not a separate piece: place a cart on a rail piece. B7, C6 and C12 are detail call-outs on the sheets, not pieces.
8. **LOD1 is an automatic decimate.** Cell openings may not line up exactly between a LOD0 and a LOD1 neighbour.
9. **Materials use URP Lit** (normal + mask maps). The project's painted world shader has no normal or mask input, so these will not dither-fade with the wall fader until that is sorted. See `../UNITY-NOTES.md`.

## What a reference would have improved

- A painted close-up of the rock wall at game distance (how strong the pick marks and ore veins should read).
- A side view of the switch lever and the end stop.
- A picture of the cart's iron fittings (corner straps, axle brackets).
