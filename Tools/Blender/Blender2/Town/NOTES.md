# Section 2.1: Town (20 pieces)

All 20 old Town pieces rebuilt for the new look (semi-realistic painterly Old Dell: timber framing, warm ochre plaster,
slate and thatch, rubble limestone with dressed quoins), keeping each piece's **name, size (all within 3 %) and pivot**,
and the doors where the old kit had them. Built in Blender 5.3.1 from scripts; no unique per-building bakes: every
surface uses the shared library in `..\materials\` (tileable 2K maps and the two trim sheets) plus one small shared
1K detail atlas for this set.

**Touch-up, 14 December (after Boomtown):** every piece and LOD now carries the vertex-colour `wear` attribute as
Boomtown does (Old Dell meanings, below); the Lucky Strike's sign is repainted as **a pick striking a star** (owner's
lore, 2026-12-14); Thorne Manor's tower cone keeps its slates at real size to the top under a new lead finial collar,
so it no longer reads as rings. Sizes and pivots unchanged (FBX re-import check below).

**Skipped: none.** `docs/art/blender-models.md` lists no 14 December set that replaces a Town exterior piece; the
`house-interior`, `chapel-interior` and `guild-interior` kits are interiors (2 m wall modules, interior roof parts), so
all 20 exterior pieces were rebuilt.

## Files

```
Town/
  townlib.py   geometry (faces in world space through a transform stack, planar metric UVs, trim-band beams,
               stone bands, boards, cylinders, cones, lathes, cone_courses), mesh/LOD/FBX export, the `wear` attribute
               (wear_at, cuts, sources; code copied from Boomtown/boomlib.py), Cycles previews with the wear blend
  parts.py     timber-framed walls (sole plate, posts, jambs, studs, rail, braces, recessed plaster, stone sill wall),
               rubble walls (plinth, quoins, lintels, sills, jambs), windows (leaded glass, mullion, shutters), doors
               (boards, strap hinges, ring pull), gable roofs (slate / thatch with block-cut ridge), gables, chimney
  pieces.py    the 20 pieces (old layouts from Tools/Blender/build_kit.py) and the house() builder
  detail.py    the town_detail atlas (procedural, numpy)
  build.py     build one or more pieces: LOD0 (+ LOD1 when over 2k triangles), FBX, preview, report/<piece>.json  [--lod1]
  run.sh       ./run.sh [atlas] [piece ...] [--norender] [--lod1]  (ONE Blender process); ./run.sh sheet; ./run.sh check
  sheet.py, tables.py, check_fbx.py   review sheets, the table below, FBX re-import check (sizes, slots, wear colours)
  review_zoom.py   close-up review renders from the game camera (the sign, the tower cone); not a deliverable
  fbx/<piece>.fbx          1 unit = 1 m, Y up (same export axes as the old kit), objects <piece> or <piece>_LOD0/_LOD1
  maps/town_detail/        T_town_detail_{BaseColor,Normal,Mask,Emission}.png (1024)
  previews/<piece>.png     four panels: three-quarter (50 deg down), front, side, all with the wear blended in; then the
                           three-quarter again showing the raw wear attribute (R damp, G soot/grime, B moss); 1.8 m figure
  review/_sheet_<n>.png    contact sheets used for the review rounds
  report/<piece>.json      sizes, deviation from the old piece, triangles, material slots
```

No GLB: a GLB would embed the 2K library maps per building (tens of MB each); the FBX is what Batch 11 imports.

## Materials and UVs (for Batch 11)

- **Material slot names in the FBX are the library material names**: `plaster_clean`, `plaster_stained`,
  `plaster_whitewash`, `limestone_rough`, `slate_roof`, `thatch`, `oak_weathered`, `iron_worn`, `brass`, `trim_timber`,
  `trim_stone`, plus this set's `town_detail` and `town_glow`. Make one Unity material per name and share it across
  every Town piece (and later sets).
- **UV0 (`UVMap`) only.** For every library material and both trim sheets UV0 is **in metres**: Unity tiling =
  1 / tile size (0.25 for the 4 m materials and the trim sheets, 0.5 for `oak_weathered`, 1 for `iron_worn`/`brass`).
  Walls: U along the wall, V up, **V = 0 at the ground** (whitewash's damp band sits at the foot). Roofs: U along the
  ridge, V up the slope from the eave. Trim sheets: U along the member in metres, V inside one band (sheet metres,
  i.e. band v0..v1 x 4) so each beam face shows the band that fits its width (wide 0.31 m, narrow 0.19 m, strip 0.09 m).
- **`town_detail`**: atlas UVs (0..1), tiling 1, maps in `maps/town_detail/` (BaseColor sRGB; Normal OpenGL; Mask R
  metal, G AO, B curvature, A smoothness). Cells: leaded glass (dark), painted boards (green, ox-red, blue-grey, ochre,
  Fennimore purple), soot, Thorne banner (three white thorns on green), Fennimore banner (gold scales on purple),
  Compact plaque (grey crossed picks under a three-peaked mountain on black), Church plaque (gold seven-rayed sun
  ring on white), the Lucky Strike sign (a gold pick whose point strikes a pale five-pointed star, three short sparks,
  dark outline, on dark green boards; no text), St. Wendel's carved pick-and-wheat panel.
  No text or letters anywhere.
- **`town_glow`**: the same atlas, lit-glass cell, **plus `T_town_detail_Emission.png`** (warm amber; previews use
  strength 6). Only on the pieces whose old version had a Glow slot: chapel, counting house, guildhall, house_long,
  house_small_a, the Lucky Strike, the mill, Thorne Manor, wall_timber_window. A separate slot so night lighting can
  switch windows. assay_house and house_small_b have dark glass only (their old pieces had no Glow).
- No lightmap UVs exported: tick **Generate Lightmap UVs** on import if the buildings are baked.
- Normals: hard edges on boxes, smooth across shallow angles (towers, cones, wheel, thatch roll) via smooth-by-angle 35°.

## The `wear` attribute (new 14 Dec; for Batch 11's shader)

Same mechanism as Boomtown (`Boomtown/NOTES.md`): every piece and LOD carries a colour attribute **`wear`** (Blender:
face corner, float colour; exported as the FBX's only vertex colour, `colors_type = LINEAR`, so Unity gets the values
unconverted in `mesh.colors`; 8-bit in the FBX). **0 = clean.** Front = -y in Blender (the doors), which is taken as
**north** for the moss, as the task asked; scenes that turn a building should not expect the moss to follow the sun.

| Channel | Meaning (Old Dell) | Where it is |
|---|---|---|
| **R** | rising damp and rain splash | at the wall feet, lower than the Diggings (paved, drained): on stone (rubble, plinths, quoins, whitewash) solid to about 55 % of a 0.3–0.5 m ragged height (`damp_h` 0.4 m, 0.5 on the mill on its race, 1.1 on the wheel's paddles) at 0.85 strength; timber and plaster only get splash under ~0.2 m at 0.6. Stone steps and post pads at the ground are damp. None on `roof_shingle` and `roof_thatch` (they sit up on a building). |
| **G** | soot and grime | soot over every chimney top (strong) and washed down the stack's sides 1.8 m, soot settled on the roof round the stack's foot; grime streaks down the wall tops under every eave (about 1 m, broken into vertical runs), round every door (hands, boots), streaks running down ~1 m from every window sill; under the Lucky Strike's jetty (lamp and pipe smoke), under the tower eaves, grease at the mill wheel's hub and below its bearing; plus 0.35 on every face that looks down (soffits, jetty undersides). |
| **B** | moss and weathering | faces that look up: north-facing (-y) roof slopes strongest (also the north side of the manor's cone), flat sills, copings, steps and wall tops at about 0.6, south slopes a trace; in patches (noise); weaker on timber/plaster ledges (x0.7) and on iron, brass, glass and painted atlas parts (x0.25); less where damp; **sheltered faces** (anything above them: porch decks, the taproom floor, sills under a jetty) keep only 10 %. |

Vertices for the gradients: every piece is cut at 0.2 m, walls (plaster, rubble, whitewash) also at 0.6 m and just
under each eave line, and roof tops on a 1.5 m grid (2 m on the chapel; LOD1 twice as coarse), so moss and soot can
form patches. That is part of the triangle counts below (about +20 % over the first Town build; see the table).

**How the previews blend it** (`townlib.render_material`; please match in the URP shader), in linear colour, applied to
BaseColor after sampling, in this order:

```
c = lerp(c, moss (0.085, 0.10, 0.030), 0.75 * B)   // olive moss and lichen: lighter than wet slate, darker than limestone
c = lerp(c, soot (0.020, 0.018, 0.016), 0.85 * G)
c = lerp(c, damp (0.050, 0.044, 0.036), 0.60 * R)  // dark earthy grey-brown
roughness = lerp(roughness, 0.5, 0.4 * R)          // damp stone a little shinier
```

Suggestions for the shader: break B with a world-space noise or a moss mask (vertex density limits the patches to
about the roof grid), and the R edge with a world-space noise; let G also lower smoothness. The fourth panel of each
preview shows the raw attribute, to check placement. (Its colours look brighter than the values: the sun lights a flat
diffuse; read `log/check_summary.txt` for real maxima and means per piece.)

## Pieces

Sizes are Unity's (x wide, y tall, z deep, m), measured by re-importing the FBX as `old_sizes.md` was; centre is the
bounds' centre in x and Blender y relative to the pivot (same sign convention as `old_sizes.md`). Front = old front.

| Piece | Old size (x × y × z) | New size | Δ % | Centre old → new (x, z) | Tris old → LOD0 / LOD1 | Materials (slots) |
|---|---|---|---|---|---|---|
| assay_house | 6.80 × 5.52 × 7.20 | 6.80 × 5.54 × 7.33 | +0.0, +0.3, +1.8 | 0.00, 0.00 → 0.00, 0.00 | 476 → 996 | limestone_rough, slate_roof, trim_timber, trim_stone, iron_worn, brass, town_detail |
| chapel_st_wendel | 11.85 × 14.60 × 7.00 | 12.00 × 14.45 × 7.16 | +1.3, -1.0, +2.3 | -0.03, 0.00 → -0.10, 0.00 | 272 → 2,192 / 1,644 | plaster_whitewash, limestone_rough, slate_roof, trim_timber, trim_stone, iron_worn, brass, town_detail, town_glow |
| chimney | 1.05 × 4.70 × 1.05 | 1.05 × 4.70 × 1.05 | -0.0, -0.0, -0.0 | 0.00, 0.00 → 0.00, 0.00 | 36 → 56 | limestone_rough, trim_stone, town_detail |
| counting_house | 9.80 × 9.70 × 9.77 | 9.80 × 9.70 × 9.88 | +0.0, -0.0, +1.2 | 0.00, -0.79 → 0.00, -0.74 | 1140 → 4,034 / 2,146 | plaster_clean, limestone_rough, slate_roof, trim_timber, trim_stone, iron_worn, town_detail, town_glow |
| guildhall | 11.80 × 9.70 × 10.72 | 11.80 × 9.70 × 10.83 | +0.0, -0.0, +1.0 | 0.00, -0.76 → 0.00, -0.72 | 1280 → 4,362 / 2,406 | plaster_clean, limestone_rough, slate_roof, trim_timber, trim_stone, iron_worn, town_detail, town_glow |
| house_long | 10.80 × 9.70 × 7.20 | 10.80 × 9.70 × 7.39 | +0.0, -0.0, +2.7 | 0.00, 0.00 → 0.00, 0.00 | 1056 → 4,376 / 2,308 | plaster_clean, limestone_rough, slate_roof, trim_timber, trim_stone, iron_worn, town_detail, town_glow |
| house_small_a | 6.80 × 6.70 × 6.20 | 6.80 × 6.70 × 6.22 | +0.0, -0.0, +0.3 | 0.00, 0.00 → 0.00, 0.00 | 576 → 1,748 | plaster_clean, limestone_rough, thatch, trim_timber, trim_stone, iron_worn, town_detail, town_glow |
| house_small_b | 5.80 × 6.70 × 6.20 | 5.80 × 6.70 × 6.33 | +0.0, -0.0, +2.1 | 0.00, 0.00 → 0.00, 0.00 | 456 → 1,568 | plaster_stained, limestone_rough, slate_roof, trim_timber, trim_stone, iron_worn, town_detail |
| lucky_strike | 11.70 × 9.70 × 9.20 | 11.70 × 9.70 × 9.42 | +0.0, -0.0, +2.4 | -0.45, 0.00 → -0.45, -0.04 | 1692 → 4,430 / 2,446 | plaster_stained, limestone_rough, slate_roof, trim_timber, trim_stone, oak_weathered, iron_worn, town_detail, town_glow |
| mill | 7.80 × 9.00 × 7.50 | 7.80 × 9.00 × 7.66 | +0.0, +0.0, +2.1 | 0.00, -0.15 → 0.00, -0.13 | 684 → 2,812 / 1,408 | plaster_stained, limestone_rough, thatch, trim_timber, trim_stone, iron_worn, town_detail, town_glow |
| mill_wheel | 1.75 × 5.80 × 5.80 | 1.75 × 5.78 × 5.78 | +0.0, -0.4, -0.4 | 0.33, 0.00 → 0.33, 0.00 | 540 → 1,396 | trim_timber, oak_weathered, iron_worn |
| porch | 4.20 × 3.19 × 2.27 | 4.20 × 3.17 × 2.27 | -0.0, -0.6, -0.0 | 0.00, 0.01 → 0.00, 0.00 | 48 → 218 | slate_roof, trim_timber |
| roof_shingle | 4.10 × 2.80 × 7.00 | 4.00 × 2.80 × 7.00 | -2.4, -0.0, +0.0 | 0.00, 0.00 → 0.00, 0.00 | 20 → 94 | slate_roof, trim_timber, trim_stone |
| roof_thatch | 4.00 × 3.05 × 7.00 | 4.00 × 3.05 × 7.02 | +0.0, +0.0, +0.3 | 0.00, 0.00 → 0.00, 0.00 | 20 → 258 | thatch, trim_timber |
| thorne_manor | 18.00 × 12.50 × 11.27 | 18.00 × 12.50 × 11.25 | +0.0, +0.0, -0.2 | 1.60, -0.04 → 1.60, -0.06 | 1686 → 7,142 / 4,302 | plaster_clean, limestone_rough, slate_roof, trim_timber, trim_stone, iron_worn, town_detail, town_glow |
| wall_plaster_panel | 4.00 × 3.00 × 0.34 | 4.00 × 3.00 × 0.34 | +0.0, +0.0, -0.0 | 0.00, 0.00 → 0.00, -0.00 | 24 → 60 | plaster_clean, trim_timber, trim_stone |
| wall_stone | 4.00 × 3.00 × 0.52 | 4.00 × 3.00 × 0.52 | +0.0, +0.0, +0.0 | 0.00, 0.00 → 0.00, 0.00 | 132 → 78 | limestone_rough, trim_stone |
| wall_timber_door | 4.00 × 3.00 × 0.40 | 4.00 × 3.00 × 0.40 | +0.0, +0.0, -0.0 | 0.00, 0.00 → 0.00, -0.00 | 108 → 428 | plaster_clean, trim_timber, iron_worn |
| wall_timber_frame | 4.00 × 3.00 × 0.30 | 4.00 × 3.00 × 0.30 | +0.0, +0.0, +0.0 | 0.00, 0.00 → 0.00, 0.00 | 96 → 180 | plaster_clean, trim_timber |
| wall_timber_window | 4.00 × 3.00 × 0.60 | 4.00 × 3.00 × 0.61 | +0.0, +0.0, +2.4 | 0.00, -0.12 → 0.00, -0.16 | 132 → 328 | plaster_clean, trim_timber, town_detail, town_glow |

| Piece | What it is now |
|---|---|
| wall_timber_frame | 4 x 3 m close-framed panel: sole plate, wall plate, end posts, studs, mid rail, two down braces, ochre plaster recessed 3.5 cm. |
| wall_timber_window | Same frame with a leaded window (lit), mullion, drip sill and half-open board shutters (the shutters give the old 0.6 m depth). |
| wall_timber_door | Same frame with a boarded door (strap hinges, ring pull) and casings on both faces (old 0.4 m depth). |
| wall_plaster_panel | Plain ochre plaster on a dressed-stone footing course, with a thin timber drip strip. |
| wall_stone | Rubble limestone, 0.48 m, plinth course both faces, string-course coping. |
| roof_thatch | 4 m of thatched gable (0.46 m thick, cut-back rounded eaves, sloped verges), block-cut ridge with liggers and a roll. |
| roof_shingle | 4 m of slate gable (name kept; Old Dell roofs are slate): rafters' soffit, eaves fascia, dressed-stone ridge cap. |
| chimney | Rubble stack, dressed coping, flue block with a soot top. |
| porch | Boarded deck on bearers, two posts with knee braces, rafters, slate lean-to falling to the front (the old roof sloped the wrong way). |
| house_small_a | One-storey thatched cottage on a stone sill wall, lit leaded window with green shutters, chimney. |
| house_small_b | One-storey slate cottage, stained plaster, ox-red door; small dark side windows added (the old piece had none). |
| house_long | Two storeys, upper floor jettied 0.25 m front and back on a rope-carved bressummer with joist ends, blue shutters. |
| thorne_manor | Rubble ground floor with rough quoins, jettied framed upper floor under a dentil plate, green door and shutters, round tower (string courses, arrow slits, conical slate roof whose slates keep their real size to the top, under a lead finial collar with a small ball on the iron rod), porch, Thorne banner on a pole. |
| chapel_st_wendel | Whitewashed rubble nave with dressed quoins and buttresses, three lit lancets each side, west door with moulded surround, the sun plaque on the door and St. Wendel's carved panel above, stone bell tower with open belfry, bronze bell, slate spire, gilt seven-rayed sun finial (replaces the old cross-like finial). |
| mill | Rubble ground floor, jettied framed upper floor, thatch, the wheel's bearing block at the old hub position. |
| mill_wheel | Undershot wheel: two rims of 16 felloes, 8 spokes a rim, 16 paddles, iron-banded hub, axle stub on +x (turns about local x). |
| lucky_strike | Open-fronted taproom between four raw-timber posts on stone pads with knee braces and rails, close-studded upper floor jettied over it, red shutters, slate roof, chimney, bar, barrels, board floor and ceiling inside, iron bracket sign: a gold pick striking a pale star, with sparks (owner's lore, 14 Dec; no text). |
| assay_house | Squat rubble strongroom, dressed quoins, stone gables, small barred side windows, strapped door, brass balance hung over the door. |
| counting_house | Rubble ground floor, close-studded jettied upper floor, purple door and shutters, porch, Fennimore banner on an iron rod. |
| guildhall | Rubble ground floor with rough quoins, jettied framed upper floor under a dentil plate, porch, the Compact's plaque over the door. |

## Review rounds

1. First build: checked `wall_timber_window` and `house_small_a` singly. Added a stone sill wall under the frame
   walls, thicker thatch.
2. All 20 on contact sheets: fixed the door wall's depth (casings), the stone wall's depth (plinth 2 cm), the thatch
   roof's height (ridge layer now inside the old height), plaster showing at rail/stud crossings (rails now run
   through, studs are cut), dark gaps at the corners of stone walls (plinth and quoins now cover the wall's full
   thickness), and LOD1 too close to LOD0 (LOD1 now drops studs, joists, gable struts, hinges and small trim).
3. Re-rendered and re-checked all 20; re-imported every FBX to confirm sizes, pivots, LOD names and slot names;
   `roof_shingle`'s eaves fascia dipped 14 cm below the pivot (lifted).

Touch-up rounds (14 Dec, one Blender process):

4. Wear added to `lucky_strike`, `thorne_manor`, `house_small_a` first. Global height cuts on every face put
   +35–55 % triangles on the houses and the moss could only follow a few vertices per roof slope (whole slopes one
   colour, a soot "streak" along the ridge from the chimney): cuts are now 0.2 m on everything, 0.6 m and the eave
   line on walls only, and a 1.5 m grid on roof tops only. The moss colour was too dark to read on slate (now olive).
   Sign first paint: shapes too thin, a spark off the cell; bolder pick, star and sparks moved in. Cone close-up from
   the game camera (`review_zoom.py`): slates full size up to the collar, no rings at the tip.
5. All 20: the sill, eave and chimney streaks missed the vertex at the ledge itself (now count up to 15 cm above the
   streak's top); soot and sill grime strengthened; damp on timber doors and posts smeared upward between distant
   vertices (timber and plaster now only get splash under 0.2 m); the chapel crossed 2k triangles (it now has a LOD1,
   75 %, with a coarser bell and sun finial).
6. Moss on the porch deck and the taproom floor (sheltered): faces with anything above them now keep 10 % of B.
   Re-rendered all 20, contact sheets `review/_sheet_1..5.png`; every FBX re-imported (`log/check_summary.txt`):
   sizes, pivots, LOD names and slots unchanged, the `wear` layer (CORNER colour) present on all 20 and every LOD.

## Anything off

- The wear lives in the `wear` colours: without Batch 11's shader the buildings still look as clean as before. Patches
  are only as fine as the vertices (1.5 m roof grid, cuts at 0.2 / 0.6 m and the eaves), and the moss is baked to
  -y = north, so a building turned in a scene keeps its moss on its front roof.
- Triangles went up about 20 % for the wear cuts and the new cone and collar: 36.8k LOD0 for the 20 (was 30.7k);
  Thorne Manor 7.1k (LOD1 4.3k, 60 %), the other LOD pieces 50–55 %, the chapel 75 %.
- Plaster panels show the library's soft blotches; on a long wall the 4 m tile can repeat. The manor cone's courses
  still read as concentric courses from above (true of any round slate roof); the tip no longer shrinks to rings.
  The collar uses `iron_worn` (reads as old lead/iron with rust spots). Thatch courses read as faint stripes on
  `roof_thatch` (library note).
- Interiors are closed except the Lucky Strike's taproom (open front, as before); other doors are shut leaves.
- The chapel's carved panel and the Compact plaque read mostly as shapes from the game camera; the banners and the
  sign read by colour. A reference picture of an Old Dell house and of St. Wendel's emblem would have helped.
- The mill's bearing block is on the -y face (old position) while the wheel's axle is on its +x: scenes place and
  rotate the wheel as before.
- The sign reads as a gold pick and a pale star from the game camera; a reference picture from the owner (star colour,
  four- or five-pointed) would settle it.
