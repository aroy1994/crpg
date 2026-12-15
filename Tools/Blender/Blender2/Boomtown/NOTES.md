# Section 2.2: Boomtown (8 pieces)

All 8 old Boomtown pieces rebuilt for the Diggings look (art direction: raw pale new timber, canvas cream, tar paper,
churned mud at the feet, soot; harsher and more makeshift than Old Dell; signboards blank), keeping each piece's
**name, size (all within 4 %) and pivot** (middle of the footprint on the ground; front = -y as in the old kit).
Built in Blender 5.3.1 from scripts, on the Town worker's conventions: shared library materials with metric UVs, the
timber trim sheet's raw bands, one small shared 1K detail atlas, FBX slot names = library names.

**Skipped: none.** `docs/art/blender-models.md` lists no 14 December set that replaces a Boomtown piece (`fences` and
`sun-shrine-and-guild-sign`'s sign posts are different pieces; nothing there is a tent, shack, lean-to, hitching rail,
boomtown signboard or headframe).

## Files

```
Boomtown/
  boomlib.py   copy of Town/townlib.py, extended: the `wear` colour attribute (wear_at, z cuts), cloth grids
               (Geo.cloth), rope, round logs, square iron bars, the preview's wear blend and a fourth "raw wear" panel
  pieces.py    the 8 pieces (old layouts from Tools/Blender/build_kit.py) and the shack / board-wall / window / door helpers
  detail.py    the boomtown_detail atlas (procedural, numpy; patterns copied from Town/detail.py)
  build.py     build pieces: LOD0 (+ LOD1 when over 2k triangles), FBX, preview, report/<piece>.json   [--lod1: LOD1 review render]
  run.sh       ./run.sh [atlas] [piece ...] [--norender] [--lod1]   ONE Blender process;  ./run.sh sheet;  ./run.sh check
  sheet.py, tables.py, check_fbx.py   review contact sheets, the table below, FBX re-import check (sizes, slots, colours)
  fbx/<piece>.fbx           1 unit = 1 m, Y up (same export axes as the old kit and Town), objects <piece> or <piece>_LOD0/_LOD1
  maps/boomtown_detail/     T_boomtown_detail_{BaseColor,Normal,Mask,Emission}.png (1024)
  previews/<piece>.png      four panels: three-quarter (50 deg down), front, side, all with the wear blended in; then the
                            three-quarter again showing the raw wear attribute (R mud, G grime, B weathering)
  review/                   contact sheets and LOD1 renders used in the review rounds
  report/<piece>.json       sizes, deviation from the old piece, triangles, material slots
```

No GLB (it would embed the 2K library maps per piece). No lightmap UVs (tick Generate Lightmap UVs if baked).

## Materials and UVs (for Batch 11)

- **Slot names are library names**: `trim_timber` (raw bands: `beam_wide_raw`, `beam_narrow_raw`, `strip_raw`,
  `boards_raw`), `canvas`, `canvas_tarred`, `tar_paper` (three new library materials, see below), `iron_worn`, `linen`
  (the tent's flap ties), plus this set's `boomtown_detail` and `boomtown_glow`. One Unity material per name, shared
  with Town and later sets.
- **UV0 (`UVMap`) in metres** for every library material and the trim sheet (Unity tiling = 1 / tile size: 0.25 for
  the 4 m materials and the sheet, 1 for `iron_worn` and `linen`). Board walls: U runs along each board, V inside the
  band (as Town). Canvas: U along the ridge / along the wall, V up the slope / up the wall from the hem, so the sewn
  seams (every 0.8 m along V) run ridge-to-eave as real tent widths do. Tar paper: U along the roof, V up the slope from
  the low (back) eave, so its 0.8 m courses lap the right way.
- **`boomtown_detail`**: atlas UVs (tiling 1), 1024 px, 4 x 4 cells of 256: shack window (four panes in a raw sash, lit
  and dark), the blank signboard (lime-washed boards, raw margin, nail heads, **no lettering**: Unity adds text if a
  scene needs it), dark boards (sign backs), pine bark and sawn end grain (firewood, chopping block, doorstep logs),
  hemp rope (each 0.45-0.6 m of rope shows the whole cell), soot (the shaft mouth, kibble ore), hessian (spare).
- **`boomtown_glow`**: the same atlas, lit-window cell, **plus `T_boomtown_detail_Emission.png`** (warm amber; previews
  use strength 6). Only on shack_a and shack_b (the only old Boomtown pieces with a Glow slot).

## The `wear` attribute (new; for Batch 11's shader)

Every piece carries a colour attribute named **`wear`** (Blender: face corner, float colour; exported as the FBX vertex
colour, `colors_type = LINEAR`, so Unity gets the values unconverted in `mesh.colors`; 8-bit in the FBX). **0 = clean.**

| Channel | Meaning | Where it is |
|---|---|---|
| **R** | damp and churned mud | solid from the ground to about half the splash height, then ragged (noise), plus faint flecks above it. Splash height per piece: 0.45 m (lean-to, signboard 0.5), 0.55 hitching rail, 0.5 tents, 0.6 shacks, 0.7 headframe. Up-facing faces at ground level get full mud. |
| **G** | soot and grime | per-piece sources (boxes and spheres with a soft falloff): round doors and windows, under the eaves of the shacks, around and downwind of the stovepipes (shack_a, tent_large), grease at the sheave bearings and under the headframe deck, the tent doors; plus every face that looks down (soffits, the underside of canvas and roofs). |
| **B** | weathering where the face looks up | `smoothstep(0.2, 0.85, normal.z)` times a per-piece strength (0.7; 0.8 on tents) times broad noise, reduced where there is mud, weak on iron and glow glass. Means sun-greyed dust on new timber, bleaching on canvas, grey bloom on tar. |

G on down-facing faces is 0.35. The mesh is cut at a few heights (`Geo.zcuts`, e.g. 0.08 / 0.25 / 0.5 / 0.9 / 1.5 m on
the lean-to; up to 7.7 m on the headframe) so the mud
gradient has vertices; that is part of the triangle counts below.

**How the previews blend it** (`boomlib.render_material`; please match in the URP shader), in linear colour, applied to
BaseColor after sampling, in this order:

```
c = lerp(c, dust (0.55, 0.53, 0.48), 0.35 * B)     // pale dusty grey: greys timber, bleaches canvas, blooms tar
c = lerp(c, soot (0.020, 0.018, 0.016), 0.85 * G)
c = lerp(c, mud  (0.10, 0.068, 0.042), 0.95 * R)    // mid brown: reads on pale timber and on tar
roughness = lerp(roughness, 0.55, 0.5 * R)          // wet mud a little shinier than dry timber/canvas
```

Suggestions for the shader: break the R edge with a world-space noise or the `mud_wet` library maps (sample them in
world XZ where R > 0) rather than a flat colour; let G also lower smoothness; keep B subtle. The fourth panel of each
preview shows the raw attribute, to check placement.

## Pieces

Sizes are Unity's (x wide, y tall, z deep, m), measured by re-importing the FBX as `old_sizes.md` was; centre is the
bounds' centre in x and Blender y relative to the pivot (same sign convention as `old_sizes.md`).

| Piece | Old size (x × y × z) | New size | Δ % | Centre old → new (x, z) | Tris old → LOD0 / LOD1 | Materials (slots) |
|---|---|---|---|---|---|---|
| headframe | 4.74 × 9.73 × 3.24 | 4.74 × 9.73 × 3.26 | +0.1, +0.0, +0.6 | 0.00, -0.04 → 0.00, -0.03 | 232 → 2,596 / 1,734 | trim_timber, iron_worn, boomtown_detail |
| hitching_rail | 2.90 × 1.12 × 0.14 | 2.90 × 1.12 × 0.14 | +0.0, +0.3, +0.0 | 0.00, 0.00 → 0.00, 0.00 | 48 → 216 | trim_timber, iron_worn |
| lean_to | 3.20 × 2.23 × 2.16 | 3.20 × 2.21 × 2.20 | +0.0, -0.8, +1.7 | 0.00, 0.02 → 0.00, 0.01 | 276 → 1,460 | canvas_tarred, trim_timber, boomtown_detail |
| shack_a | 4.50 × 2.93 × 3.78 | 4.54 × 2.94 × 3.82 | +0.9, +0.4, +1.1 | 0.00, 0.01 → 0.00, 0.00 | 240 → 3,646 / 1,298 | tar_paper, trim_timber, iron_worn, boomtown_detail, boomtown_glow |
| shack_b | 3.90 × 2.92 × 3.58 | 3.94 × 2.93 × 3.70 | +1.0, +0.4, +3.4 | 0.00, 0.01 → 0.00, -0.00 | 216 → 2,046 / 1,328 | canvas_tarred, trim_timber, iron_worn, boomtown_detail, boomtown_glow |
| signboard | 2.20 × 2.20 × 0.17 | 2.26 × 2.20 × 0.17 | +2.7, +0.0, -2.9 | 0.00, -0.02 → 0.00, -0.02 | 48 → 260 | trim_timber, boomtown_detail |
| tent_canvas | 3.28 × 2.10 × 2.60 | 3.26 × 2.12 × 2.71 | -0.7, +1.1, +4.0 | -0.14, 0.00 → -0.17, 0.00 | 44 → 1,282 | canvas, canvas_tarred, trim_timber, iron_worn, boomtown_detail |
| tent_large | 5.30 × 3.10 × 4.00 | 5.30 × 3.12 × 4.04 | +0.0, +0.6, +1.0 | 0.00, 0.00 → 0.00, 0.00 | 56 → 2,734 / 930 | canvas, canvas_tarred, trim_timber, iron_worn, linen, boomtown_detail |

In all: 14,240 triangles LOD0 for the 8 pieces; LOD1 on the four over 2k (34–67 % of LOD0).

| Piece | What it is now |
|---|---|
| headframe | Four raw timber legs battered 10° on mudsills, girts at 2.5 / 5.0 / 7.6 m on all four faces with alternating diagonal braces and iron straps at the girt ends, caps and bearing beams carrying a grooved six-spoke iron sheave (now turning about x, in the y-z plane, so it clears the leg tops; the old wheel faced the front), deck either side, a ladder inside the frame, two hoist ropes to a timber shaft collar over a dark shaft (one kibble at the bottom, one hauled up), the blank board across the front. |
| hitching_rail | Three posts sunk in the mud, a pegged rail, an iron strap where the rail was split and mended. |
| lean_to | Two front posts and a plate, a low back rail, three pole rafters, a tarpaulin lying on the poles and sagging between them, lashed at the front; firewood on two sleepers, a chopping block, a split stick. |
| shack_a | Board-and-batten raw pine on a sill, corner boards, shed roof at the old 8° pitch falling to the back, boards and tar paper with tarred lath strips over the laps, two newer patches, a stovepipe with flashing and a cap; ledged-and-braced door with strap hinges, lit four-pane window with a board shutter hung open, a split-log doorstep. |
| shack_b | The same shack with lapped horizontal boards (each course stands 1.5 cm proud) and a tarpaulin roof over pole rafters, with a short valance at the eaves and two ropes over it pegged to the walls. |
| signboard | Two posts with sloped tops, a blank lime-washed three-plank board, a drip cap, cleats behind. |
| tent_canvas | Ridge tent: uprights with spikes, ridge pole, canvas slopes sagging between the poles and flaring at the hem, pegs and loops along both hems, the back (+x) closed, the front (-x) half closed with the door flap pulled out and pegged (the old flap position), a groundsheet inside. |
| tent_large | Wall tent: canvas walls bellied between the corners, the fly sagging mid-panel with a valance at the eaves, end gables, uprights inside the ends with spikes, the door (-y) with its flaps rolled and tied, eave stakes and tie lines, a stove and a crate inside, the stovepipe through a tin collar near the ridge. |

## Review rounds

1. First builds checked singly: the preview's wear blend was too weak to read (mud colour too dark and too thin a
   band): mud is now solid to half the splash height and a mid brown. Rail pegs made the hitching rail 7 % too deep
   (shortened). Signboard post tops sampled the trim sheet's gutter (black; fixed).
2. shack_a was 6.5k triangles (battens on every board, eight height cuts): battens are now three-faced and the cuts
   fewer (3.6k). Tar-paper laths were pale stripes from above (now tarred). The lean-to's plate and poles showed
   through the sheet (the sheet now lies on the poles and sags only between them). Shack and tent grime strengthened.
   The dust colour was a mid grey that made canvas olive (now a pale dusty grey). The ridge tent's preview side view
   now shows the door end.
3. All 8 on contact sheets: shack_b's rafters poked through the tarpaulin (cloth lifted 2.5 cm), the headframe's long
   legs took the deck grime down their whole length (more height cuts), shack_a's doorstep log went 6 cm below ground
   (raised), a tar-paper patch on shack_a's wall read as a barred window (removed), and tent_large's LOD1 had a hole in
   each gable (strip count now even). LOD1 renders checked for the four LOD pieces (`review/*_LOD1.png`). Every FBX
   re-imported: sizes, pivots, LOD names, slot names and the `wear` colour layer confirmed.

## Anything off

- The wear is only as good as Batch 11's shader: without it, the pieces look as clean as Town's. Mud is one flat brown
  in the previews; a world-space blend with `mud_wet` would read better. Vertex density limits how sharp the mud line
  is (cuts at fixed heights).
- From the game camera the shack roofs are large flat dark areas (tar paper is uniform by nature; laths and patches
  help a little). The tarpaulin roof's rafter lines read as soft ridges.
- The headframe's sheave now turns about x (wheel plane side-on to the front); the old one faced the front but cut
  through the leg tops. Both hoist ropes drop to the shaft (balanced kibbles); there is no winch in the piece.
- tent_canvas is 4 % deeper than before (hem flare and pegs); its centre is 3 cm further to -x (the pegged flap).
- No interiors except what shows through the tent doors (dark groundsheet, a stove and a crate in the wall tent).
- A reference picture of a Diggings street (how weathered the "new" timber should be, tents vs shacks) would have helped.
