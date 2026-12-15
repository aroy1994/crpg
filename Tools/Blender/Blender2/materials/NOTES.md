# Section 1: ground and surface material library

23 tileable 2K materials and 2 trim sheets for building kits, all made from procedural recipes inside Blender 5.3.1
(no photos, no AI images). Every map tiles exactly; every material has BaseColor, Normal, Mask and Height.

**Added later by section 2.2 (Boomtown), 14 December:** three Diggings materials, `canvas`, `canvas_tarred` and
`tar_paper` (26 materials in all). Same recipes file (a section at the end of `recipes.py`), same build, library.json
entries, seam check and previews as the others; listed in the tables below.

## Files

```
materials/
  texgen.py     periodic noise, Worley cells, coursed blocks, circular blurs, painterly finish, PNG output
  recipes.py    the 23 materials (one function each, with its palette, tile size and use)
  trims.py      the two trim sheets and their band layout
  build.py      builds maps + flat previews, writes library.json
  render.py     Cycles previews: sphere, tile repeated 2 x 2 (with the 1.8 m figure), trim sheet and trim demo
  sheets.py     contact sheets of the previews
  matlib.py     helper for later workers: put a library material on a mesh in Blender
  run.sh        ./run.sh [maps|trims|render|sheets|all] [names...]   (never more than 2 Blender processes)
  seamcheck.py  numerical seam check of every map; tables.py prints the tables below from the JSON files
  library.json  per material: tile size, kind, use, files, smoothness/metal percentiles, relief
  trims.json    per trim sheet: the same, plus the band layout (V ranges)
  maps/<name>/T_<name>_{BaseColor,Normal,Mask,Height}.png
  previews/<name>_{flat,sphere,tile}.png, trim_*_{flat,sheet,demo}.png, _sheet_*.png (contact sheets)
```

Rebuild everything: `cd materials && ./run.sh all` (about 10 minutes on the laptop: maps 4 min, renders 5 min).

## Maps (same packing as Y-1's sets)

| Map | Colour space | Content |
|---|---|---|
| `T_<name>_BaseColor.png` | sRGB | painted colour: occlusion, crevices darker and cooler, raised edges lighter and warmer, softened into painted patches |
| `T_<name>_Normal.png` | linear | tangent space, **OpenGL (+Y up)**, as Unity expects |
| `T_<name>_Mask.png` | linear | **R metal, G AO, B curvature (0.5 = flat, above = edge, below = crevice), A smoothness** |
| `T_<name>_Height.png` | linear, 16-bit | relief normalised 0..1 (the real relief in metres is in library.json); for height-blended terrain layers or parallax; optional |

All 2048 x 2048. Import notes for Batch 11: Normal as Normal map; Mask and Height with sRGB off.

## How seamless is guaranteed

Every field lives on a periodic domain: noise lattices wrap at the tile period, Worley points and coursed blocks wrap,
blurs are FFT (circular), slopes use wrap-around differences. So the maps tile exactly (no edge blending). Checked in the
`_flat` previews (each tile repeated 2 x 2, lit from the upper left) and the Cycles `_tile` renders (2 x 2 repeat).

Exact periodicity is not enough on its own: a course line that falls on the wrap reads as a line through the repeat.
So the coursed materials (`texgen.courses`) have a whole number of courses per tile (slate 32 x 0.125 m, thatch
16 x 0.25 m, limestone random heights rescaled to exactly 4 m), each row's offset is drawn once per row (so it repeats with
the tile), the V wrap runs through the middle of the first course rather than along a joint, and no vertical joint
sits within a few cm of the U wrap (8 cm limestone, 3 cm slate, 5 cm thatch). Limestone never puts two thin courses
(< 0.22 m) next to each other, across the wrap included: a pair of thin courses read as a doubled joint line.

**Seam check** (`seamcheck.py`, both axes; ratio = wrap step / average interior step, pNN = where the wrap step ranks
among all 2047 interior steps). Every material is within 2x on both axes, worst 1.91 (cobbles BaseColor V, p98: the
cobbles are random Voronoi, and a half-tile shift test gives identical maps, so this is an ordinary busy row, not a
seam). Before the 14 December fix the check only counted U and hid the coursed maps' V seams (slate up to 11.9x).

| Material | BaseColor u / v | Normal u / v | Mask u / v |
|---|---|---|---|
| cobbles | 1.77 / 1.91 | 1.30 / 1.51 | 1.55 / 1.69 |
| gravel | 1.47 / 1.71 | 1.33 / 1.37 | 1.45 / 1.59 |
| limestone_rough | 0.41 / 0.28 | 0.36 / 0.20 | 0.42 / 0.26 |
| riverstone_wall | 1.74 / 1.20 | 1.87 / 1.27 | 1.85 / 1.29 |
| slate_roof | 0.20 / 0.16 | 0.21 / 0.05 | 0.25 / 0.14 |
| thatch | 1.01 / 0.13 | 1.12 / 0.06 | 1.14 / 0.06 |
| mud_packed | 1.34 / 1.21 | 0.42 / 0.40 | 1.16 / 1.12 |
| plaster_whitewash | 0.95 / 1.34 | 0.42 / 0.39 | 0.92 / 1.20 |
| every other material | at most 1.33 | at most 1.84 | at most 1.26 |
| canvas (2.2) | 0.33 / 0.64 | 1.22 / 1.32 | 0.90 / 1.05 |
| canvas_tarred (2.2) | 0.37 / 1.35 | 1.21 / 1.33 | 0.89 / 1.03 |
| tar_paper (2.2) | 0.87 / 0.39 | 0.99 / 0.20 | 0.83 / 0.41 |

## Tile sizes and Unity tiling

Texel density target 512 px/m for buildings and ground. **Unity tiling = 1 / tile size** when the mesh's UVs are in
metres (Y-1's kit pieces pack their UVs into an atlas, so buildings that use the library need a metric UV channel or
world-space/triplanar mapping).

| Tile | px/m | Materials | Unity tiling (metric UVs) |
|---|---|---|---|
| 4 m | 512 | cobbles, mud_packed, mud_wet, grass, gravel, limestone_rough, riverstone_wall, slate_roof, thatch, plaster_clean, plaster_stained, plaster_cracked, plaster_whitewash, mine_rock, mine_rock_wet, elder_stone, canvas, canvas_tarred, tar_paper | 0.25 |
| 2 m | 1024 | oak_new, oak_weathered | 0.5 |
| 1 m | 2048 | iron_worn, brass, wool, linen, leather (props, fittings, clothes) | 1 |
| 4 m sheet | 512 | trim_timber, trim_stone (bands repeat along U only) | U 0.25, V per band |

Direction conventions: **V is up** on walls and roofs (slate and thatch courses run along U, each course's tail at its
bottom; whitewash's damp at V = 0, the ground); **wood grain runs along U**.

| Material | Tile (m) | Smoothness (2% / median / 98%) | Metal (2% / 98%) | Relief (mm) | Used for |
|---|---|---|---|---|---|
| `brass` | 1 | 0.44 / 0.51 / 0.59 | 0.78 / 0.97 | 1 | Brass: Compact tags, lamp fittings, scales, buckles, the counting house. Tarnished, bright where rubbed. |
| `canvas` | 4 | 0.07 / 0.08 / 0.08 | 0.00 / 0.00 | 5 | (2.2) The Diggings: heavy cream duck canvas for tents, wall tents, awnings, wagon covers. Sewn widths of 0.8 m with flat-felled seams along V (ridge to eave), U across them; the U wrap falls mid-width. |
| `canvas_tarred` | 4 | 0.08 / 0.11 / 0.30 | 0.00 / 0.00 | 6 | (2.2) Tarpaulin: canvas dressed with tar and oil, dark brown, glossy pools and drips; lean-to sheets, shack roofs, cart covers. Seams like canvas. |
| `cobbles` | 4 | 0.06 / 0.26 / 0.40 | 0.00 / 0.00 | 36 | Streets and yards in Old Dell; the market square. |
| `elder_stone` | 4 | 0.57 / 0.60 / 0.62 | 0.00 / 0.00 | 1 | ELDER AGE ONLY (the Breach, the Vigil, the Touched): seamless green-black stone, faint pearl sheen. |
| `grass` | 4 | 0.10 / 0.13 / 0.15 | 0.00 / 0.00 | 19 | Village greens, verges, the road's edge, yards (with the 3D grass clumps on top). |
| `gravel` | 4 | 0.04 / 0.26 / 0.28 | 0.00 / 0.00 | 14 | Paths, the mine yard, the chapel walk, drainage strips. |
| `iron_worn` | 1 | 0.20 / 0.40 / 0.42 | 0.26 / 0.85 | 2 | Wrought iron fittings: straps, hinges, bands, tools, grilles. Rust in patches, polish where handled. |
| `leather` | 1 | 0.30 / 0.32 / 0.41 | 0.00 / 0.00 | 1 | Brown vegetable-tanned leather: belts, straps, aprons (the Compact), saddlery, book covers, boots. |
| `limestone_rough` | 4 | 0.06 / 0.21 / 0.22 | 0.00 / 0.00 | 48 | Rough-coursed limestone walls: Old Dell plinths, the chapel, the guildhall, garden walls. |
| `linen` | 1 | 0.08 / 0.10 / 0.10 | 0.00 / 0.00 | 1 | Undyed linen (plain weave, slubby): shirts, aprons, bed sheets, awnings, sacking. Tint in Unity. |
| `mine_rock` | 4 | 0.09 / 0.12 / 0.12 | 0.00 / 0.00 | 96 | Dry mine walls and cut faces in the Upper Workings; the Breach edge's rough side. |
| `mine_rock_wet` | 4 | 0.14 / 0.41 / 0.66 | 0.00 / 0.00 | 96 | Damp rock in the Deep Works: water film running down, wet sheen, pale lime traces. |
| `mud_packed` | 4 | 0.12 / 0.12 / 0.14 | 0.00 / 0.00 | 9 | Dry trodden earth: main streets and lanes, yard floors, the edges of paths. Dull brown-grey, calm. |
| `mud_wet` | 4 | 0.32 / 0.43 / 0.86 | 0.00 / 0.00 | 19 | The Diggings' churned lanes, wet hollows, the mine gate after rain. |
| `oak_new` | 2 | 0.29 / 0.30 / 0.35 | 0.00 / 0.00 | 2 | Fresh-cut oak: new doors, furniture, the mill's new work. Grain runs along U. |
| `oak_weathered` | 2 | 0.05 / 0.17 / 0.17 | 0.00 / 0.00 | 11 | Old Dell's silvered framing, posts, fences, old doors. Grain runs along U. |
| `plaster_clean` | 4 | 0.14 / 0.14 / 0.14 | 0.00 / 0.00 | 5 | Ochre limewashed plaster between timbers, freshly kept houses, the guildhall. |
| `plaster_cracked` | 4 | 0.09 / 0.13 / 0.13 | 0.00 / 0.00 | 12 | Neglected plaster: crack lines and fallen patches showing the daub; ruins, sheds, Lowmere later. |
| `plaster_stained` | 4 | 0.13 / 0.13 / 0.14 | 0.00 / 0.00 | 5 | Weathered plaster: rain streaks, damp and smoke; the Diggings side of town, backs of houses. |
| `plaster_whitewash` | 4 | 0.12 / 0.12 / 0.14 | 0.00 / 0.00 | 5 | Lime-white whitewash: the chapel, its outbuildings, a few kept houses. Damp and splash at the bottom (V = 0 at the ground). |
| `riverstone_wall` | 4 | 0.01 / 0.38 / 0.38 | 0.00 / 0.00 | 44 | Field-stone and river-cobble walls: cottages' lower walls, yard walls, the mill race. |
| `slate_roof` | 4 | 0.26 / 0.35 / 0.42 | 0.00 / 0.00 | 13 | Old Dell slate roofs. V runs up the slope; 32 courses of 0.125 m per tile. |
| `tar_paper` | 4 | 0.18 / 0.28 / 0.30 | 0.00 / 0.00 | 7 | (2.2) Tarred roofing felt in 0.8 m courses (5 per tile), lapped and nailed, blisters, cracks and a grey bloom; shack roofs. V runs up the slope (each course laps over the one below). |
| `thatch` | 4 | 0.02 / 0.07 / 0.08 | 0.00 / 0.00 | 30 | Old Dell thatch (cottages, the mill). V runs up the slope; straws run down it; 16 courses of 0.25 m per tile. |
| `wool` | 1 | 0.04 / 0.06 / 0.06 | 0.00 / 0.00 | 1 | Undyed woollen cloth (2/2 twill): cloaks, blankets, coats, sacks of better quality. Tint in Unity. |


## Trim sheets

Both sheets are 4 m x 4 m at 512 px/m. Bands run the full width and repeat seamlessly along U (period 4 m). Across V a
band does not tile: its two long edges are already rounded (beam arrises, stone edges), so map one face of a beam or
stone onto one band. Gutters of 8 px separate bands: keep UVs 2 px inside the band (the V ranges below are the bands
without gutters; v = 0 is the bottom of the image). `matlib.band(sheet, band)` returns them; trims.json has them too.

**trim_timber** (`maps/trim_timber/`): Timber trim sheet: beams, boards, carved edges (Old Dell weathered oak, Diggings raw timber).

| Band | V range (v0 to v1) | Pixel rows from top | Height (m) | Use |
|---|---|---|---|---|
| `beam_wide_weathered` | 0.9180 to 0.9961 | 8 to 168 | 0.312 | Old Dell framing: posts, sills, wall plates, tie beams (faces up to ~0.3 m). |
| `beam_wide_dark` | 0.8359 to 0.9141 | 176 to 336 | 0.312 | Sooted or tarred beams: smithy, inn taproom, chimney breasts, old interiors. |
| `beam_wide_raw` | 0.7539 to 0.8320 | 344 to 504 | 0.312 | The Diggings: raw pale sawn timber, still sappy. |
| `beam_narrow_weathered` | 0.7031 to 0.7500 | 512 to 608 | 0.188 | Studs, braces, rafters, door frames (faces ~0.19 m). |
| `beam_narrow_raw` | 0.6523 to 0.6992 | 616 to 712 | 0.188 | Diggings studs, props, scaffold, fence rails. |
| `boards_weathered` | 0.5078 to 0.6484 | 720 to 1008 | 0.562 | Three weathered boards (0.19 m each) with butt joints and nails: cladding, floors, shutters, gables. |
| `boards_raw` | 0.3633 to 0.5039 | 1016 to 1304 | 0.562 | Three raw boards: Diggings shack walls, plank walks, crates at building scale. |
| `boards_oak_new` | 0.2812 to 0.3594 | 1312 to 1472 | 0.312 | Two new oak boards (0.16 m): new doors, the guildhall floor, furniture tops. |
| `door_strap` | 0.2148 to 0.2773 | 1480 to 1608 | 0.250 | Boards running ACROSS the band with an iron strap and rivets along it: map across a door at hinge height. |
| `carved_rope` | 0.1641 to 0.2109 | 1616 to 1712 | 0.188 | Rope-twist moulding (rounded): bressummers, jetty fascia, porch beams on better houses. |
| `carved_dentil` | 0.1133 to 0.1602 | 1720 to 1816 | 0.188 | Dentil course over a bead: eaves boards, the guildhall cornice. |
| `carved_chip` | 0.0625 to 0.1094 | 1824 to 1920 | 0.188 | Chip-carved zigzag of triangles: Old Dell folk carving on lintels and gable boards. |
| `strip_weathered` | 0.0352 to 0.0586 | 1928 to 1976 | 0.094 | Thin strips (~0.09 m): window frames, mullions, laths, trims. |
| `strip_raw` | 0.0078 to 0.0312 | 1984 to 2032 | 0.094 | Raw thin strips: Diggings battens and frames. |

**trim_stone** (`maps/trim_stone/`): Stone trim sheet: dressed limestone sills, quoins, coping, lintels, mouldings, steps, kerbs.

| Band | V range (v0 to v1) | Pixel rows from top | Height (m) | Use |
|---|---|---|---|---|
| `sill` | 0.9336 to 0.9961 | 8 to 136 | 0.250 | Window sills and thresholds (0.25 m face): dressed limestone, rounded top arris. |
| `sill_thin` | 0.8906 to 0.9297 | 144 to 224 | 0.156 | Thin sills, door steps' faces, shelf stones (0.16 m). |
| `quoin` | 0.7617 to 0.8867 | 232 to 488 | 0.500 | Dressed corner stones, alternating long and short (0.5 m): map vertically up a corner. |
| `quoin_rough` | 0.6328 to 0.7578 | 496 to 752 | 0.500 | Rock-faced quoins with a smooth margin: the guildhall, the counting house, the mill. |
| `coping` | 0.5508 to 0.6289 | 760 to 920 | 0.312 | Wall coping (0.31 m): weathered rounded top and a drip groove near the bottom. |
| `coping_mossy` | 0.4688 to 0.5469 | 928 to 1088 | 0.312 | Coping with moss and damp on top: garden walls, the mill race, the churchyard. |
| `lintel` | 0.3711 to 0.4648 | 1096 to 1288 | 0.375 | Long lintel and jamb stones (0.375 m) with a chamfer. |
| `plinth` | 0.2734 to 0.3672 | 1296 to 1488 | 0.375 | Base course: big rough blocks, damp and splash dirt at the bottom of the band. |
| `moulding` | 0.2227 to 0.2695 | 1496 to 1592 | 0.188 | Roll moulding with fillets: chapel doors and windows, the guildhall. |
| `string_course` | 0.1875 to 0.2188 | 1600 to 1664 | 0.125 | Plain string course with a chamfered lower edge (0.125 m). |
| `step` | 0.1055 to 0.1836 | 1672 to 1832 | 0.312 | Step treads (0.31 m): dished and polished in the middle by feet. |
| `kerb` | 0.0391 to 0.1016 | 1840 to 1968 | 0.250 | Kerb and edging stones (0.25 m): rounded top, for cobble edges and gutters. |

## Using a library material in Blender (later workers)

```python
import sys; sys.path.insert(0, r"C:/Users/antho/CRPG-blender-out/materials")
import matlib
matlib.apply(obj, "plaster_clean")                  # UVs in metres
matlib.apply(obj, "slate_roof", mapping="box")      # no UVs: object-space box projection (quick renders only)
v0, v1 = matlib.band("trim_timber", "beam_wide_weathered")
```

For a bake onto a kit piece's own atlas, put the library material on the high-poly (metric UVs or box mapping) and
bake BaseColor/Normal/Mask down as usual; or keep the library material in Unity and tile it.

## Review rounds

Checked as contact sheets (`previews/_sheet_{flat,sphere,tile}_{1,2}.png`) and single renders; seven rounds in all.
1. First pass: limestone read as brick, plaster and packed mud speckled, cracked plaster's crack lines formed shapes
   like letters (removed), puddles too black, grass dotted, rock like crazy paving, brass blotchy.
2. Irregular rubble limestone (uneven insets, knocked corners), Voronoi crack network for plaster, wider-set grass
   clumps with bent blade strokes, softer puddles, calmer brass tarnish.
3. A better per-block hash (neighbouring slates and stones had correlated colours, giving chevrons); curvature is no
   longer stretched on near-smooth surfaces (it had turned faint ripples into speckle); rock rebuilt from ledged lumps
   and pick strokes without cells; trim demo UVs fixed.
4. Plaster occlusion softened; larger spalls; wet-rock streaks warped; leather creases softer; lighter limestone mortar.
5. River stones larger with narrower joints; PNGs without wasted alpha (Height as 16-bit grey).
6. River stones as rounded pillows (no creases from centre to corners); packed mud colour calmed.
7. (14 December fix) The V wrap of the coursed maps: a doubled course line ran through the middle of the limestone
   2 x 2 render, and slate and thatch had a joint on the wrap. Fixed as above (whole courses, wrap mid-course, joints
   clear of the U wrap, no paired thin courses); wrap rows checked as crops across the edge for limestone, slate,
   thatch, cobbles and whitewash. `mud_packed` recoloured to a dull brown-grey and calmed (big, faint pressed patches
   instead of the clod network). New `plaster_whitewash`.

## Anything off

- **Not baked from Cycles node trees.** The spec says "baked from procedural shaders in Blender"; the recipes are procedural
  but evaluated in numpy inside Blender, because Blender's noise nodes do not repeat and a seamless bake would need
  edge blending. Same look tools (noise, cells, ramps), exact tiling. Cycles renders the previews.
- **Seam check**: see "How seamless is guaranteed"; every map within 2x on both axes since the 14 December fix. (The
  earlier claim here that every map passed was wrong: the check only tracked U.)
- **Painterly, not hand-painted.** Colour carries soft value and warm/cool shifts, darker cool crevices and lighter warm
  edges, and a soft Kuwahara pass flattens it into patches. It is still procedural: a texture artist's pass over the
  BaseColors (stains, a few hand strokes) would lift the hero surfaces (plaster, cobbles, timber) further.
- `mud_packed` is now a calm, dull brown-grey trodden earth for main streets: broad soft undulation, big faint pressed
  patches, drier grey and damper brown areas, no clod network. From the game camera it is close to plain; ruts, wheel
  tracks and edges should come from decals or vertex-colour blends with `mud_wet`, `gravel` and `grass`. `mud_wet`
  reads as churned mud with puddles (puddle smoothness 0.86, the only near-mirror surface in the library).
- `thatch` shows its courses as ragged steps every 0.25 m; from the game camera on a big roof they may read as faint
  stripes. If so, use the thatch with a vertex-colour or decal break-up, or ask for a variant with longer courses.
- `plaster_clean/stained/cracked` are Old Dell's warm ochre limewash. `plaster_whitewash` (the chapel) is lime-white,
  slightly warm, with thin-coat patches, faint rain streaks and soft greenish-grey rising damp with a ragged tide line
  at the bottom (strongest ~0.3 m up, gone by ~0.8 m; V = 0 is the ground). To keep the V wrap seamless the top 0.4 m
  of the tile darkens slightly to meet the damp, which reads as grime under the eaves on a 4 m wall; on walls taller
  than 4 m start the UVs at the ground and expect a faint band every 4 m. Plaster smoothness is nearly flat (0.12–0.14).
- `slate_roof` and `thatch`: the tile's bottom edge now runs through the middle of a course (not along a course line),
  so there is no "eaves course" at V = 0; the eaves edge comes from the roof model's own trim.
- `elder_stone` is green-black with a faint pale pearl veil in the colour and slightly higher smoothness in the veils.
  URP Lit has no true pearlescent (angle-dependent) sheen: the Breach shader or a fresnel rim would add it in Unity.
  No rings, no joints: the rings and channels belong to the Elder models, not this ground material.
- Metals and cloth are 1 m tiles for props: on buildings use the trim sheet's `door_strap` band or a 0.5 tiling.
- `iron_worn` is darker than real bare iron (painted look); `brass` reads ochre-gold under grey light and only shines
  with an environment to reflect.
- The trim sheets' bands repeat along U only; a band's two long edges are already rounded, so don't tile a band in V.
  Sill, coping and kerb have their rounded or weathered top at the band's top (v1); the plinth's damp is at the bottom (v0).
- Map size on disk: about 18 MB per material (BaseColor and Normal RGB, Mask RGBA, Height 16-bit grey), 400 MB in all.
  Unity's import compresses them; drop the Height maps if nobody uses them.
- A reference photo or painting from the owner would have helped for: Old Dell's plaster colour (how ochre?), the slate
  colour (blue-grey or green-grey?), and how worn the cobbles should be.
