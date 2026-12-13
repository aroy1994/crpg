# World Town, Tavern & Craft Pack (CRPG) - NOTES

Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Personal CRPG world-dressing pack for Anthony Roy, requested through Wesley on 2026-12-13 (Wave 3). DRAFT for Quality Control. First built 2026-12-13 about 12:40-1:20 AM CT; rebuilt as QC v2 about 1:45-2:30 AM CT after the Quality Control report (/workspace/qc/reports/2026-12-13-crpg-wave3-world-town-tavern-craft-wesley.md), in Blender 4.2.5 LTS (/workspace/tools/blender).

## Build and verify
1. Build, bake, export and render: `/workspace/tools/blender --background --factory-startup --threads 4 --python build_world_town_tavern_craft.py -- --render --export` (add `--quick` for 16-sample half-size test renders; with no flags it only builds and prints per-piece stats). Needs `kitlib.py` (copy of the Wave 1 helper library) and `qa_geom.py` (strict coplanar and floating-part checks, also used by the verifier) beside it. The build prints a QA_ISSUE line for any piece with a coplanar or floating problem; there are none.
2. Re-import audit: `/workspace/tools/blender --background --factory-startup --threads 4 --python verify_world_town_tavern_craft.py` writes `verify_report.json`. `make_notes.py` writes this file.
3. Fully parametric and seeded (random.seed per piece), so a rebuild gives identical meshes.

## Conventions
- 1 BU = 1 m; Z up in Blender, exports Y-up (glTF default; FBX axis_forward -Z, axis_up Y, FBX_SCALE_ALL). Front of each piece faces -Y.
- Every piece is one mesh object at world origin (0,0,0); pivot = centre of the footprint at ground, min Z = 0.
- Cleanup on every piece: dissolve degenerate, beauty triangulate, delete any tri < 1e-6 m2, recalc normals outward. Parts interpenetrate or sit with small offsets so no faces are coincident (rug and awning stripes are single multi-material slabs, not stacked strips).
- One `UVMap` per piece (Smart UV project, 0.012 island margin) inside 0-1, non-overlapping.
- Textures: per-piece 512x512 baked maps in `exports/textures/<piece>_color.png` (sRGB, lighting-free emission bake of the procedural colour incl. AO and edge wear) and `<piece>_normal.png` (tangent space, Non-Color) -> Normal Map node (UVMap) -> Principled BSDF. Roughness 0.8, metallic 0. Embedded in both .glb and .fbx; GLB exported with tangents. Palette families: aged oak, weathered pine, barrel staves, forged iron, pewter, dark bronze, earthenware, stoneware, green/amber glass, burlap, unbleached/ochre/rust canvas, ochre/rust/olive/charcoal wool, straw, grain, mortared and rough fieldstone, coal, dull ember, rope, net, cork, tallow wax.
- Lantern and bottle glass is opaque warm amber or dark green (no transparency, no emission, no blue-white light). Forge embers are a dull orange colour only.
- Content: no text, letters, numbers, runes or watermarks; no violet/purple; no concentric-ring motifs, no seamless dark stone (stone is rough, lighter grey-brown fieldstone); no gore. Teen.

## Tavern & Kitchen (15 pieces)

| # | Piece (file stem) | Blender verts | GLB verts | Tris | Degenerate | Flipped | Dup tris / dup edges / coplanar same-facing | Floating parts | Size X x Y x Z (m) |
|---|---|---|---|---|---|---|---|---|---|
| 1 | table-round-tavern | 244 | 596 | 456 | 0 | 0 | 0 / 0 / 0 | 0 | 1.20 x 1.20 x 0.76 |
| 2 | table-square-tavern | 224 | 736 | 400 | 0 | 0 | 0 / 0 / 0 | 0 | 0.95 x 0.95 x 0.76 |
| 3 | table-long-feast | 312 | 920 | 572 | 0 | 0 | 0 / 0 / 0 | 0 | 2.20 x 0.85 x 0.77 |
| 4 | table-broken-tavern | 176 | 552 | 320 | 0 | 0 | 0 / 0 / 0 | 0 | 1.33 x 1.18 x 0.79 |
| 5 | tankard-cluster | 558 | 1345 | 1092 | 0 | 0 | 0 / 0 / 0 | 0 | 0.28 x 0.29 x 0.14 |
| 6 | wooden-plates-stack | 656 | 976 | 1280 | 0 | 0 | 0 / 0 / 0 | 0 | 0.56 x 0.29 x 0.10 |
| 7 | earthenware-bowls-set | 370 | 820 | 720 | 0 | 0 | 0 / 0 / 0 | 0 | 0.51 x 0.46 x 0.08 |
| 8 | tavern-bottles-cluster | 538 | 1002 | 1036 | 0 | 0 | 0 / 0 / 0 | 0 | 0.47 x 0.26 x 0.31 |
| 9 | wine-cask-horizontal | 832 | 1804 | 1636 | 0 | 0 | 0 / 0 / 0 | 0 | 1.06 x 0.84 x 0.96 |
| 10 | ale-keg-small | 802 | 1718 | 1580 | 0 | 0 | 0 / 0 / 0 | 0 | 0.51 x 0.38 x 0.45 |
| 11 | iron-cauldron | 592 | 1260 | 1160 | 0 | 0 | 0 / 0 / 0 | 0 | 0.65 x 0.59 x 0.63 |
| 12 | cooking-pot-copper | 422 | 868 | 832 | 0 | 0 | 0 / 0 / 0 | 0 | 0.48 x 0.37 x 0.29 |
| 13 | hearth-tools-rack | 248 | 656 | 464 | 0 | 0 | 0 / 0 / 0 | 0 | 0.31 x 0.30 x 0.93 |
| 14 | woven-rug-rectangular | 400 | 1160 | 620 | 0 | 0 | 0 / 0 / 0 | 0 | 2.12 x 1.31 x 0.01 |
| 15 | woven-rug-runner | 288 | 792 | 468 | 0 | 0 | 0 / 0 / 0 | 0 | 2.52 x 0.76 x 0.01 |

## Market & Craft (18 pieces)

| # | Piece (file stem) | Blender verts | GLB verts | Tris | Degenerate | Flipped | Dup tris / dup edges / coplanar same-facing | Floating parts | Size X x Y x Z (m) |
|---|---|---|---|---|---|---|---|---|---|
| 1 | market-stall-awning-01 | 824 | 2454 | 1448 | 0 | 0 | 0 / 0 / 0 | 0 | 2.46 x 1.43 x 2.32 |
| 2 | market-stall-awning-02 | 886 | 2443 | 1640 | 0 | 0 | 0 / 0 / 0 | 0 | 2.56 x 1.67 x 2.37 |
| 3 | blacksmith-anvil | 386 | 921 | 740 | 0 | 0 | 0 / 0 / 0 | 0 | 0.70 x 0.53 x 0.86 |
| 4 | stone-forge-hearth | 312 | 1078 | 528 | 0 | 0 | 0 / 0 / 0 | 0 | 1.51 x 1.08 x 1.10 |
| 5 | forge-bellows | 286 | 834 | 524 | 0 | 0 | 0 / 0 / 0 | 0 | 1.44 x 0.60 x 0.67 |
| 6 | quench-trough | 176 | 568 | 304 | 0 | 0 | 0 / 0 / 0 | 0 | 1.25 x 0.54 x 0.52 |
| 7 | carpenter-workbench | 344 | 1032 | 624 | 0 | 0 | 0 / 0 / 0 | 0 | 1.80 x 0.90 x 0.94 |
| 8 | wooden-sawhorse | 88 | 272 | 148 | 0 | 0 | 0 / 0 / 0 | 0 | 1.10 x 0.59 x 0.69 |
| 9 | plank-stack-lumber | 672 | 2208 | 1200 | 0 | 0 | 0 / 0 / 0 | 0 | 2.17 x 1.24 x 0.34 |
| 10 | wooden-wheelbarrow | 518 | 1298 | 960 | 0 | 0 | 0 / 0 / 0 | 0 | 1.54 x 0.68 x 0.67 |
| 11 | two-wheel-handcart | 1060 | 2676 | 1992 | 0 | 0 | 0 / 0 / 0 | 0 | 1.78 x 1.12 x 0.86 |
| 12 | hay-bale-round | 362 | 852 | 720 | 0 | 0 | 0 / 0 / 0 | 0 | 0.92 x 0.92 x 0.92 |
| 13 | hay-bale-stacked | 80 | 260 | 136 | 0 | 0 | 0 / 0 / 0 | 0 | 0.99 x 0.66 x 0.76 |
| 14 | wood-fence-section | 136 | 392 | 244 | 0 | 0 | 0 / 0 / 0 | 0 | 2.00 x 0.18 x 1.05 |
| 15 | wood-fence-gate | 176 | 576 | 312 | 0 | 0 | 0 / 0 / 0 | 0 | 1.35 x 0.12 x 1.05 |
| 16 | stone-wall-low-segment | 864 | 2868 | 1584 | 0 | 0 | 0 / 0 / 0 | 0 | 2.20 x 0.60 x 1.07 |
| 17 | pier-dock-post | 510 | 1216 | 1012 | 0 | 0 | 0 / 0 / 0 | 0 | 0.71 x 0.41 x 1.20 |
| 18 | rolled-fishing-net | 408 | 918 | 784 | 0 | 0 | 0 / 0 / 0 | 0 | 1.19 x 0.47 x 0.48 |

## Storage, Seating & Lighting (27 pieces)

| # | Piece (file stem) | Blender verts | GLB verts | Tris | Degenerate | Flipped | Dup tris / dup edges / coplanar same-facing | Floating parts | Size X x Y x Z (m) |
|---|---|---|---|---|---|---|---|---|---|
| 1 | crate-large-closed | 328 | 1088 | 596 | 0 | 0 | 0 / 0 / 0 | 0 | 0.91 x 0.92 x 0.80 |
| 2 | crate-medium-open | 322 | 914 | 572 | 0 | 0 | 0 / 0 / 0 | 0 | 0.71 x 0.69 x 0.59 |
| 3 | crate-narrow-long | 328 | 1088 | 596 | 0 | 0 | 0 / 0 / 0 | 0 | 1.41 x 0.47 x 0.40 |
| 4 | crate-slatted-produce | 956 | 2033 | 1772 | 0 | 0 | 0 / 0 / 0 | 0 | 0.60 x 0.45 x 0.35 |
| 5 | crate-stack-pair | 656 | 2176 | 1192 | 0 | 0 | 0 / 0 / 0 | 0 | 0.77 x 0.78 x 1.25 |
| 6 | barrel-tall-closed | 676 | 1432 | 1344 | 0 | 0 | 0 / 0 / 0 | 0 | 0.74 x 0.74 x 1.00 |
| 7 | barrel-open-empty | 754 | 1494 | 1504 | 0 | 0 | 0 / 0 / 0 | 0 | 0.65 x 0.65 x 0.85 |
| 8 | barrel-half-tub | 610 | 1126 | 1212 | 0 | 0 | 0 / 0 / 0 | 0 | 0.78 x 0.77 x 0.42 |
| 9 | barrel-cluster-three | 1974 | 4239 | 3936 | 0 | 0 | 0 / 0 / 0 | 0 | 1.28 x 1.11 x 0.85 |
| 10 | barrel-broken-staves | 410 | 1026 | 748 | 0 | 0 | 0 / 0 / 0 | 0 | 1.42 x 1.08 x 0.78 |
| 11 | sack-single-upright | 160 | 336 | 316 | 0 | 0 | 0 / 0 / 0 | 0 | 0.48 x 0.47 x 0.73 |
| 12 | sack-leaning-pair | 320 | 685 | 632 | 0 | 0 | 0 / 0 / 0 | 0 | 0.79 x 0.48 x 0.73 |
| 13 | sack-flat-pile | 480 | 1017 | 948 | 0 | 0 | 0 / 0 / 0 | 0 | 0.85 x 0.69 x 0.57 |
| 14 | sack-open-grain | 204 | 398 | 380 | 0 | 0 | 0 / 0 / 0 | 0 | 0.69 x 0.53 x 0.63 |
| 15 | stool-three-leg-low | 78 | 210 | 140 | 0 | 0 | 0 / 0 / 0 | 0 | 0.32 x 0.33 x 0.30 |
| 16 | stool-four-leg-square | 152 | 448 | 268 | 0 | 0 | 0 / 0 / 0 | 0 | 0.36 x 0.36 x 0.46 |
| 17 | stool-bar-tall | 258 | 682 | 480 | 0 | 0 | 0 / 0 / 0 | 0 | 0.42 x 0.42 x 0.76 |
| 18 | chair-tavern-simple | 216 | 688 | 388 | 0 | 0 | 0 / 0 / 0 | 0 | 0.44 x 0.42 x 0.95 |
| 19 | chair-tavern-spindle | 252 | 742 | 444 | 0 | 0 | 0 / 0 / 0 | 0 | 0.46 x 0.47 x 1.02 |
| 20 | chair-armchair-rustic | 296 | 944 | 532 | 0 | 0 | 0 / 0 / 0 | 0 | 0.60 x 0.52 x 1.00 |
| 21 | bench-short-hearth | 48 | 152 | 80 | 0 | 0 | 0 / 0 / 0 | 0 | 0.90 x 0.32 x 0.41 |
| 22 | lantern-post-standing | 310 | 904 | 540 | 0 | 0 | 0 / 0 / 0 | 0 | 0.95 x 0.75 x 2.10 |
| 23 | lantern-table-iron | 184 | 540 | 328 | 0 | 0 | 0 / 0 / 0 | 0 | 0.17 x 0.17 x 0.33 |
| 24 | lantern-hanging-chain | 556 | 1444 | 1072 | 0 | 0 | 0 / 0 / 0 | 0 | 0.21 x 0.21 x 0.65 |
| 25 | lantern-wall-bracket | 238 | 676 | 424 | 0 | 0 | 0 / 0 / 0 | 0 | 0.17 x 0.37 x 0.43 |
| 26 | candelabra-iron-standing | 418 | 1012 | 764 | 0 | 0 | 0 / 0 / 0 | 0 | 0.48 x 0.40 x 1.58 |
| 27 | tallow-candle-cluster | 404 | 876 | 744 | 0 | 0 | 0 / 0 / 0 | 0 | 0.30 x 0.29 x 0.20 |

**Totals (60 pieces):** 26338 Blender verts, 66441 GLB verts, 49488 tris.

Showcase: `exports/world-town-tavern-craft-showcase.glb` and `.fbx` hold all 60 pieces as placed on contact sheets 1-3 (66441 GLB verts, 49488 tris). Sheets are 40 m apart in Y. The hanging chain lantern and the wall-bracket lantern are raised to their display heights as on the render-only display posts; the display posts, wall and scale figures are not exported.

## Verification (verify_report.json, re-imported GLB + FBX)
- Files checked: 61 .glb + 61 .fbx (60 pieces + showcase). Files failing any check: none.
- Showcase (60 meshes, GLB and FBX): 0 degenerate, 0 inverted shells, 0 duplicate tris, 0 duplicate directed edges, 0 same-facing coplanar overlaps (GLB) and 0 (FBX).
- Every file: 0 degenerate tris (< 1e-6 m2) in GLB and FBX, 0 inverted shells, 0 inconsistent-winding edges, 0 exact duplicate tris, 0 duplicate directed edges, 0 same-facing coplanar overlaps (strict test: after welding at 1e-5 m, every pair of same-facing triangles in the same plane is checked with a 2D separating-axis test, overlap width > 0.2 mm counts; down-facing pairs on the ground count too), 0 floating parts (welded islands are linked when they intersect, are within 0.5 mm, or touch the ground; any island group not linked to the ground group is a floating part, 0 over 5 mm and 0 under 5 mm; checked on every piece GLB and FBX; the showcase is checked per piece only because the hanging lanterns sit at display height), TEXCOORD_0 inside 0-1, TANGENT present, baseColorTexture + normalTexture embedded at 512x512, FBX tri count equals GLB, FBX carries the images and a Normal Map node, ground pivot min Z = 0 after re-import (glTF Y-up converted back to Blender Z-up) and FBX min Z = 0.
- Normal maps vs flat (128,128,255), over baked texels: mean tilt 2.1-32.1 deg, mean channel delta 3.9-60.2/255, max channel delta 26-119/255 (all > 15/255).
- Lowest-relief normal maps (mean delta < 8/255; smooth iron, pewter, glass, clay, wax): candelabra-iron-standing 3.9/255, 2.1 deg, max 47; candelabra-iron-standing 3.9/255, 2.1 deg, max 47; stone-wall-low-segment 4.1/255, 2.1 deg, max 26; stone-wall-low-segment 4.1/255, 2.1 deg, max 26; earthenware-bowls-set 6.8/255, 3.5 deg, max 40; earthenware-bowls-set 6.8/255, 3.5 deg, max 40; hearth-tools-rack 7.1/255, 3.7 deg, max 47; hearth-tools-rack 7.1/255, 3.7 deg, max 47; iron-cauldron 7.2/255, 3.7 deg, max 41; iron-cauldron 7.2/255, 3.7 deg, max 41; cooking-pot-copper 7.4/255, 3.8 deg, max 42; cooking-pot-copper 7.4/255, 3.8 deg, max 42. Real but subtle detail; all above the 15/255 max-delta line.
- Colour maps: non-blank; violet/purple texels (hue 252-324 deg, sat > 0.2): max 0.000%.

## Renders (renders/, 1600x900, Cycles CPU 48 samples + OpenImageDenoise, rendered with the baked 512 px export textures)
1. sheet-1-tavern-and-kitchen.png: Three rows of tavern and kitchen props on a mid-grey floor with a dark 1.8 m figure at back left. Front: three tankards, a stack of wooden plates, clay bowls, green and amber bottles with a stoneware jug, a bronze lidded pot and a small ale keg. Middle: a striped ochre, rust and olive rug, an iron cauldron, an iron hearth tool stand and a striped runner rug. Back: a horizontal wine cask on a cradle, a broken tilted table, and round, square and long feast tables.
2. sheet-2-market-and-craft.png: Four rows of market and craft props with a 1.8 m figure. Front: rolled fishing net, plank stack, quench trough, wheelbarrow, bellows, sawhorse. Next: anvil on a stump, round hay bale, stacked hay bales, two-wheel handcart, carpenter's bench, mooring post with rope. Next: fence section, gate, fieldstone wall, stone forge with embers. Back: an ochre-awning stall and a rust and cream striped-awning stall.
3. sheet-3-storage-seating-and-lights.png: Four rows of storage, seating and lighting props with a 1.8 m figure. Front: candle dish, table lantern, flat sack pile, produce crate, water tub, low stool, open grain sack, long crate. Next: upright sack, leaning sacks, open straw crate, broken barrel with loose staves and hoop, square stool, hearth bench, open barrel, large crate. Next: tall barrel, three barrels, stacked crates, bar stool, three chairs. Back: hanging lantern on a grey display gallows, wall lantern on a grey display wall, iron candelabra, street lantern post.
4. sheet-4-closeup-detail.png: Closer view of the baked 512 px colour and normal detail: tankards, bottles and jug, plates, bowls, candles and a table lantern in front; a large crate, iron-hooped barrel and produce crate in the middle; anvil, stone forge and ochre market stall at the back, with the 1.8 m figure.

## Alt text (pieces)
- table-round-tavern: A round weathered oak tavern table on four splayed turned legs joined by crossed stretchers.
- table-square-tavern: A square four-plank oak tavern table with straight legs and a plain apron.
- table-long-feast: A long three-plank oak feast table on two angled trestle leg pairs with a low stretcher.
- table-broken-tavern: A broken oak tavern table: one leg snapped short so the two-plank top tilts down to one corner, with a split plank lying on the ground.
- tankard-cluster: Three tavern tankards: one iron-hooped wooden tankard and two grey pewter tankards with loop handles.
- wooden-plates-stack: A stack of seven turned wooden trencher plates with one more plate set beside it.
- earthenware-bowls-set: Three nested terracotta clay bowls plus a single clay bowl and a pale stoneware bowl.
- tavern-bottles-cluster: Four corked glass bottles in dark green and warm amber beside a pale stoneware jug with a handle.
- wine-cask-horizontal: A large iron-hooped wine cask lying on two timber cradle saddles with a wooden tap at one end.
- ale-keg-small: A small iron-hooped ale keg lying on two wooden chocks with a pewter tap and a top bung.
- iron-cauldron: A dark cast-iron cauldron on three short legs with a swing bail handle and dark stew inside.
- cooking-pot-copper: A weathered dark bronze stew pot with an iron lid, knob and two side loop handles.
- hearth-tools-rack: A forged iron hearth stand on a round base with a hanging poker, tongs and small shovel.
- woven-rug-rectangular: A flat rectangular woven wool rug in straight stripes of muted ochre, rust, olive and charcoal with charcoal edges and short tassels.
- woven-rug-runner: A long narrow woven runner rug with repeating rust, ochre and charcoal straight cross stripes and tasselled ends.
- market-stall-awning-01: A timber market stall with a pitched ochre canvas awning and scalloped valance over a plank counter holding a small crate and baskets of apples and cabbages.
- market-stall-awning-02: A timber market stall with a sloped awning of rust and unbleached canvas stripes carried on two side rafters, an angled display board, clay jugs on the counter and a crate at the side.
- blacksmith-anvil: A dark forged-iron horn anvil on an iron-banded oak stump with a hammer resting on the stump.
- stone-forge-hearth: A rough mortared fieldstone blacksmith forge with a raised back wall, a dark coal bed with dull orange embers, rough corner stones and an iron air pipe.
- forge-bellows: A teardrop-shaped blacksmith bellows: two oak boards with a leather bag between them, an iron nozzle at the point, two handles at the back and a timber frame underneath.
- quench-trough: A rectangular plank quench trough on skids with iron corner straps, filled with dark water.
- carpenter-workbench: A heavy plank joiner's workbench with a wooden front vise and screw, a lower shelf, and a mallet and plane on top.
- wooden-sawhorse: A timber trestle sawhorse with a square beam on four splayed legs and cross braces.
- plank-stack-lumber: Four layers of sawn pine planks stacked on spacer battens.
- wooden-wheelbarrow: A single-wheel wooden wheelbarrow with a flared plank tray, long handles, two legs and a spoked iron-tired wheel.
- two-wheel-handcart: A two-wheeled wooden market handcart with plank sides, spoked iron-tired wheels, pull shafts with a crossbar grip and a rear prop.
- hay-bale-round: A round straw hay bale lying on its side, bound with two twine bands.
- hay-bale-stacked: Two twine-bound rectangular straw hay bales, one resting crosswise on the other.
- wood-fence-section: A weathered post-and-rail fence section with two capped posts and three rough rails.
- wood-fence-gate: A braced plank yard gate with a diagonal brace, iron strap hinges and latch, hung on a timber post.
- stone-wall-low-segment: A low dry-laid fieldstone wall of rough grey-brown stones in uneven courses with rough cap stones.
- pier-dock-post: A weathered timber mooring piling with an iron band and a coil of rope wrapped around it, its tail trailing to the ground.
- rolled-fishing-net: A rolled rope fishing net tied with two rope bands, with cork floats along it and a loose fold of net at one end.
- crate-large-closed: A large closed plank crate with oak corner posts, edge battens and diagonal braces.
- crate-medium-open: An open plank crate with a bed of straw on its floor and its lid leaning against the front.
- crate-narrow-long: A long narrow closed plank crate with corner posts, battens and diagonal braces.
- crate-slatted-produce: A slatted produce crate with gaps between the boards, filled with two layers of round red apples and pale turnips.
- crate-stack-pair: Two closed plank crates stacked, the smaller top crate turned at an angle.
- barrel-tall-closed: A tall closed staved barrel with four iron hoops and a top bung.
- barrel-open-empty: An open empty staved barrel with iron hoops, its hollow inside visible.
- barrel-half-tub: A half-barrel tub with two iron hoops, filled with dark water.
- barrel-cluster-three: Three iron-hooped barrels grouped together: two full-size and one smaller in front.
- barrel-broken-staves: A broken barrel of uneven standing staves on its base with one hoop, a fallen hoop and loose staves on the ground.
- sack-single-upright: A single upright burlap sack tied at the neck with twine.
- sack-leaning-pair: Two tied burlap sacks, one upright and one leaning against it.
- sack-flat-pile: A low pile of three flattened burlap sacks lying on top of each other.
- sack-open-grain: An open burlap sack with a rolled rim full of golden grain, with a little grain spilled beside it.
- stool-three-leg-low: A low round wooden stool on three splayed legs.
- stool-four-leg-square: A square wooden stool on four slightly splayed legs with rungs.
- stool-bar-tall: A tall round-seated wooden bar stool on four splayed legs with an iron footrest ring.
- chair-tavern-simple: A simple wooden tavern chair with a two-slat back and rungs.
- chair-tavern-spindle: A wooden tavern chair with a curved top rail and five spindles in the back.
- chair-armchair-rustic: A wide rustic wooden armchair with a slat back and flat arm rests.
- bench-short-hearth: A short low wooden hearth bench with solid tapered end boards and a stretcher.
- lantern-post-standing: A tall timber street lantern post on cross feet and braces, with an iron arm holding a square iron lantern with amber glass.
- lantern-table-iron: A small square iron table lantern with warm amber glass, a pyramid cap and a round lifting ring on top.
- lantern-hanging-chain: A square iron lantern with warm amber glass and a vented cap, hanging from a short chain of interlocking iron links ending in a hook ring.
- lantern-wall-bracket: A forged iron wall plate and bracket arm with a brace, with a small square amber-glass lantern hanging from the end of the arm.
- candelabra-iron-standing: A tall iron floor candelabra on three curved feet holding three pale tallow candles in drip cups.
- tallow-candle-cluster: Five pale tallow candles of different heights with wax drips on a shallow pewter dish.

## QC v2 fix summary (2026-12-13)
Backups of the previous exports, showcase, renders, scripts and NOTES are in `_old/pre-qc-v2-2026-12-13/`.
1. Same-facing coplanar overlaps (104 exposed in the QC report): all removed, 0 now on every piece and the showcase.
   - All four lanterns (hanging, post, table, wall) share one rebuilt lantern: base plate 4 mm wider than the corner posts, glass 12 mm in from the edge so it sits inside the posts, posts 5 mm shorter than the top plate, so no frame and pane faces share a plane.
   - table-long-feast: the two legs of each trestle are now 80 mm and 70 mm wide, so their side faces no longer coincide. two-wheel-handcart: back board now 5 mm shorter than the side rails. market-stall-awning-01: the two awning slabs differ by 20 mm in width so their end faces no longer coincide.
   - Also cleared the hidden ground-facing pairs (barrel-broken-staves 28, wine-cask-horizontal 16) and one in barrel-cluster-three, which the new strict test counts.
2. Floating parts: every part is now seated with a 2-5 mm overlap into its parent, or touches the ground. 0 floating parts remain, checked at a 0.5 mm link distance (the QC report's threshold was 10 mm).
   - lantern-table-iron: the floating bail is replaced by a lifting ring seated 2 mm into the cap top, like the other lanterns. table-long-feast: two stretcher bars at the leg positions run into both trestles. crate-medium-open: the straw bed sits on the crate floor. crate-slatted-produce: 12 + 6 fruit in two layers resting on the floor and each other, rebuilt from 20-tri shapes to 320-tri rounded fruit.
   - market-stall-awning-02: awning slab sits on two rafters that now rest on the front and back posts. market-stall-awning-01: the 8 valance flaps overlap the awning front edge. Counter, front board and shelf of both stalls run 10 mm into the posts. stool-bar-tall and the other stools and chairs: rungs now end in the splayed legs. stone-forge-hearth air pipe starts inside the forge body. forge-bellows rebuilt as two boards with leather between them, nozzle in the leather and handles on the boards.
   - Beyond the QC list, fixed everything the stricter test found: lantern chain links now interlock and run from the lantern ring to the hook (hanging-chain lantern is 0.15 m shorter), wall-bracket lantern now hangs from the arm with no chain, plank-stack battens and planks overlap, plate stack and bowls nest in contact, wheelbarrow and handcart legs and props reach the ground, rope coils on the pier post sit on the post, and a few small gaps in the workbench, gate, hearth tools, quench trough water, hay, net, candelabra arms and fieldstone wall.
3. Verifier: `qa_geom.py` adds a strict same-facing coplanar test (2D separating-axis on every same-plane triangle pair) and a floating-part test; `verify_world_town_tavern_craft.py` runs both on every GLB and FBX.

## QA notes
- All 4 sheets inspected with Read: every one of the 60 pieces is on a sheet and unobstructed (rows ordered low to tall, front to back); no text, letters, numbers or runes; no violet; no concentric-ring motifs, seamless dark stone or blue-white light (lights are neutral-warm, glass is amber/green); no gore. Teen.
- The smallest tableware (tankards, plates, bowls, bottles, candles) reads small on sheets 1 and 3 at true scale; sheet 4 shows it larger.
- Render-only helpers (grey gallows, grey display wall, dark 1.8 m figure, floor) are not in any export.
- Superseded first-run renders and the first broken-table export are in `_old/run1-2026-12-13/` (copied with cp -n, nothing deleted).
