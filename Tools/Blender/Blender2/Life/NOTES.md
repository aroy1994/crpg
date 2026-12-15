# Section 2.6: Life (7 pieces)

All 7 old Life pieces (the hanging sign and the washing line from `Tools/Blender/build_town_life.py`) rebuilt, keeping
each piece's **name, size (exact: every piece is fitted to the old bounding box) and pivot**. Built in Blender 5.3.1 from
scripts on the 14 December clutter kit's pattern: a low mesh with UVs plus a high mesh, baked to per-piece maps.

**Skipped: none.** `docs/art/blender-models.md` has no 14 December piece that replaces a hanging sign, a washing line or
hung washing (`sun-shrine-and-guild-sign` is the guild's carved sign, a different piece; `fences` has no posts with a line).

## Files

```
Life/
  common.py    loads ../_props/props.py (the clutter kit chain copied from Tools/Blender/Models, re-pathed, plus 2.6's helpers)
  pieces.py    the 7 pieces
  build.py     builds pieces in one Blender process (../_props/propbuild.py: fit, bake, LOD, export, previews, report)
  run.sh       ./run.sh [piece ...] [--norender]   ONE Blender process; log in log/build.log
  fbx/<piece>.fbx   1 unit = 1 m, Y up (same export axes as the old kit), one object named <piece>
  glb/<piece>.glb   same mesh with the maps embedded (ORM packed)
  maps/T_<piece>_{BaseColor,Normal,Mask,ORM}.png   Normal OpenGL; Mask R metal, G AO, B detail, A smoothness
  blend/<piece>.blend   the built scene (low, high, bake set-up)
  previews/<piece>.png  three-quarter (50 deg down), front, side, with the 1.8 m figure; pieces under 0.8 m get a 4th
                        panel with the figure beside the piece at true scale
  report/<piece>.json   sizes, deviation from the old piece, fit scale, triangles, texel density, maps
```

The old pivots are kept: the sign board and the four garments hang **below** their origin (the board from its hinge on
the arm, each garment from its pegs on the line), as the old pieces did, so scenes that place them on the frame's hooks
and on the washing posts' line still line up.

## Pieces

Size is x wide × y tall × z deep in Unity metres; all within 0.1 % of the old piece (fit()), pivots unchanged.

| Piece | Replaces (old size) | New size | Tris old → LOD0 | Maps | What it is |
|---|---|---|---|---|---|
| hanging_sign_frame | 1.62 × 2.70 × 0.16 | 1.62 × 2.70 × 0.16 | 60 → 344 | 1K | Silvered-oak post with a cap, an arm and a brace, two iron eyes under the arm for the board's chains, an iron strap at the joint. |
| hanging_sign_board | 0.90 × 0.82 × 0.08 | 0.90 × 0.82 × 0.08 | 108 → 1,092 | 512 | Two short iron chains, a framed board, a cream painted panel with the crossed pick and shovel in dark paint on both faces. **No lettering.** |
| washing_posts | 5.10 × 2.20 × 0.10 | 5.10 × 2.20 × 0.10 | 36 → 314 | 1K | Two round posts and a sagging line, lashed at the tops. |
| washing_shirt | 0.88 × 0.62 × 0.03 | 0.88 × 0.62 × 0.03 | 60 → 356 | 512 | Undyed linen shirt hung by the shoulders, sleeves out and down, collar, two pegs. |
| washing_sheet | 0.95 × 0.92 × 0.03 | 0.95 × 0.92 × 0.03 | 60 → 200 | 512 | Canvas-coloured sheet with a woven blue stripe, three pegs. |
| washing_trousers | 0.42 × 0.62 × 0.03 | 0.42 × 0.62 × 0.03 | 60 → 320 | 512 | Brown wool trousers hung by the waistband, two pegs. |
| washing_cloth_red | 0.45 × 0.55 × 0.03 | 0.45 × 0.55 × 0.03 | 24 → 172 | 512 | A madder-red cloth with a folded hem, one peg. |

No LOD1: every Life piece is under 2k triangles. No emission. No `wear` attribute: every piece has its own baked maps,
so the weathering (grime at the post feet, sun-faded tops of the cloth) is painted into BaseColor and Mask instead.

## Review rounds

1. First build: cloth bakes had black streaks (the folded high cloth stood further off the low mesh than the 4 mm
   cage), the sign panel had black blotches (the hewn board's chips poked through the paint), the stripe on the sheet
   showed as dashes (a long stripe quad was triangulated corner to corner and dipped under the fold crests).
2. Cloth cage 2 cm / ray 4.5 cm; the paint sits 2.5 mm proud of a less-chipped board; stripes and painted shapes are
   now subdivided before they follow the folds. Sign and cloth re-checked: clean.
3. Sheet rebuilt with the stripe fix; all seven checked again from the game angle.

## Still off

- `washing_trousers`: a few dark specks on the top edge of the waistband (a 6 mm edge, not visible from the game camera).
- The garments are thin rigid shells (no cloth simulation): they read at game distance, not close up, and they do not move.
  A wind sway is a shader job in Unity (vertex offset by height below the pivot) if wanted.
- The sign shows the miner's pick and shovel as the old one did; which shop it marks is up to the scene.

## FBX check

`"blender.exe" --background --factory-startup --python ../_props/check_fbx.py -- <set folder>` re-imports every FBX as
`old_sizes.md` was measured: every piece matches its old size, lowest point and centre (the tithe barn within 2 %,
see above); one UV layer each; no colour layer except the tithe barn's `wear`.
