# Blackwood Hall Furniture kit (Sheet 6)

Scope: Ravenhold

Personal CRPG work for Anthony Roy (approved via Wesley, 2026-12-12). Not City work. Draft look-test assets.
Source concept: /workspace/crpg/concepts/ravenhold/blackwood-hall-furniture-01.png
Built 2026-12-12, about 11:00-11:40 PM CT, Blender 4.2.5 LTS headless.

## Rebuild
cd /workspace/crpg/models/blackwood-hall-furniture && /workspace/tools/blender --background --factory-startup --threads 4 --python build_blackwood_hall_furniture.py -- --render --export
Then audit: /workspace/tools/blender --background --factory-startup --threads 4 --python verify_glb.py -- .
kitlib.py (shared helpers; identical copy in each Section A kit) must sit beside the script.

## Files
- build_blackwood_hall_furniture.py, kitlib.py, verify_glb.py
- blackwood-hall-furniture.blend (procedural materials, collections Kit_Pieces_AtOrigin / Layout_Separated, cameras)
- blackwood-hall-furniture-baked-export.blend (baked single-material state used for export)
- exports/: one .glb + .fbx per piece at origin, blackwood-hall-furniture-showcase.glb/.fbx (all pieces laid out)
- exports/textures/: T_<piece>_BaseColor.png (1024, sRGB) + T_<piece>_Normal.png (1024, tangent space, Non-Color), embedded in GLB and FBX
- renders/: preview-iso-overview.png, preview-alt-view.png, preview-baked-export-check.png, preview-chair-closeup.png (1600x900, Cycles CPU, OIDN denoised)
- build_report.json, verify_report.json, build.log, verify.log; _old/ holds the quick 20-sample check renders

## Conventions
- 1 Blender unit = 1 m (Unity 1:1). Z up in Blender; GLB/FBX exported Y-up (FBX -Z forward). Front of each piece faces -Y.
- Every piece: footprint centre on the ground, Z=0, at world origin. Chair faces -Y (back at +Y). Hearth firebox opening (rectangular) faces -Y, back flat at Y=+0.35 for wall placement. Banner stand: a 0.4 m iron foot plate was added so it stands on its own.

## Pieces (Blender = mesh verts in .blend; GLB = vertex count after UV seam / sharp-normal splits, read from the GLB accessors)
| Piece | File | Blender verts | GLB verts | Tris (Blender / GLB / FBX) | Degenerate tris | Size X x Y x Z (m) |
|---|---|---|---|---|---|---|
| blackwood_stone_hearth | blackwood-stone-hearth.glb/.fbx | 112 | 336 | 204 / 204 / 204 | 0 | 2.50 x 1.23 x 2.00 |
| blackwood_banner_stand | blackwood-banner-stand.glb/.fbx | 216 | 641 | 396 / 396 / 396 | 0 | 1.30 x 0.40 x 2.40 |
| blackwood_candle_stand | blackwood-candle-stand.glb/.fbx | 209 | 537 | 370 / 370 / 370 | 0 | 0.44 x 0.50 x 1.50 |
| blackwood_long_table | blackwood-long-table.glb/.fbx | 400 | 1200 | 712 / 712 / 712 | 0 | 3.00 x 1.00 x 0.78 |
| blackwood_wine_table | blackwood-wine-table.glb/.fbx | 236 | 572 | 428 / 428 / 428 | 0 | 0.90 x 0.60 x 0.98 |
| blackwood_high_chair | blackwood-high-chair.glb/.fbx | 214 | 690 | 368 / 368 / 368 | 0 | 0.57 x 0.55 x 1.35 |
| **Total (unique pieces)** | | **1387** | **3976** | **2478** | | |

## GLB / FBX re-import audit (verify_glb.py)
| File | Objects | GLB verts | GLB tris | Degenerate | UV0 | UV range | BaseColor tex | Normal tex | Images | FBX tris | FBX normal-map mats | Bounds min -> max (m, Blender Z-up) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| blackwood-banner-stand.glb | 1 | 641 | 396 | 0 | True | [0.005, 0.995] | True | True | 2 | 396 | 1 | [-0.65, -0.2, 0.0] -> [0.65, 0.2, 2.4] |
| blackwood-candle-stand.glb | 1 | 537 | 370 | 0 | True | [0.006, 0.994] | True | True | 2 | 370 | 1 | [-0.153, -0.251, 0.003] -> [0.285, 0.251, 1.5] |
| blackwood-hall-furniture-showcase.glb | 6 | 3976 | 2478 | 0 | True | [0.005, 0.995] | True | True | 12 | 2478 | 6 | [-3.137, -1.622, 0.0] -> [3.137, 1.622, 2.4] |
| blackwood-high-chair.glb | 1 | 690 | 368 | 0 | True | [0.007, 0.993] | True | True | 2 | 368 | 1 | [-0.287, -0.275, 0.0] -> [0.287, 0.27, 1.35] |
| blackwood-long-table.glb | 1 | 1200 | 712 | 0 | True | [0.008, 0.992] | True | True | 2 | 712 | 1 | [-1.5, -0.498, 0.0] -> [1.5, 0.498, 0.78] |
| blackwood-stone-hearth.glb | 1 | 336 | 204 | 0 | True | [0.005, 0.995] | True | True | 2 | 204 | 1 | [-1.25, -0.85, 0.0] -> [1.25, 0.38, 2.0] |
| blackwood-wine-table.glb | 1 | 572 | 428 | 0 | True | [0.006, 0.994] | True | True | 2 | 428 | 1 | [-0.45, -0.3, 0.0] -> [0.45, 0.3, 0.98] |

## Materials
- Render .blend: procedural Principled BSDF on a world-scaled shader UV (BoxUV): irregular dark slate masonry (noise-distorted blocks, dark mortar, bump), dressed coping, faceted rock with moss on up-facing faces, slate roofing laid along the eaves, weathered timber, dark oak, dark iron, black banner cloth, flat silver device, wool, peat, moor grass, bark/foliage and a muted rust-ochre accent.
- Export: per piece, the Base Color chain is baked through an emission pass (lighting-free colour incl. AO/edge wear/moss) and the procedural bump is baked to a tangent-space normal map, both 1024 px with 8 px margin on the Smart-UV 'UVMap'. One Principled material per piece: BaseColor texture + Normal Map node (tangent, UVMap), roughness 0.85 (0.6 with metallic 0.5-0.6 on the mostly-iron pieces). BoxUV is removed before export; GLB includes tangents.

## Renders: alt text
1. preview-iso-overview.png: Six dark-wood and stone hall furnishings spaced out on a mid-grey floor with a dark human figure for scale: a long heavy plank table with iron-banded legs, a stern high-backed chair with a peaked crest and dark iron panel, a three-legged iron candle stand with a cream candle, a small oval wine table with a pewter jug and two cups, a black banner on a pole with a plain silver bird, and a plain grey stone hearth surround with a rectangular firebox.
2. preview-alt-view.png: Lower front-left view of the same six pieces and the human figure.
3. preview-baked-export-check.png: The furniture rendered with the exported baked colour and normal maps, in the new two-row layout with the chair clearly visible at the front right.
4. preview-chair-closeup.png: Close three-quarter view of the plain high-backed dark-oak chair with a peaked crest, an iron back panel, four legs with a stretcher rail and no arms, on the mid-grey floor.

## QC fix round 1 (2026-12-12, ~11:35-11:50 PM CT)
- **H1 fixed (hearth bake artifact).** The old hearth had an extra arch-cylinder cutter that ran through the back of the body, plus a separate black "void" back box. After the boolean, the cut faces and that box left void-material islands in the hearth atlas, and some exterior stone faces landed on them in the bake (a dark floating trapezoid and a dark patch on the front face). The hearth is rebuilt with one clean rectangular boolean cut (no arch cutter, no back box): Blender verts 154 -> 112, GLB verts 436 -> 336, tris 288 -> 204, 0 degenerate. Colour + normal maps re-baked at 1024 px and GLB + FBX re-exported. Baked-export render vs procedural render: 0 pixels differ by more than 45 grey levels (was 3,020 in QC's check).
- **R1 fixed (chair visibility).** The showcase is now a two-row grid: back row hearth, banner stand, candle stand; front row long table, wine table, high-backed chair (chair at the front right, nothing in front of it). The chair is fully visible in iso, alt and baked-export previews. Added renders/preview-chair-closeup.png (close three-quarter view of the chair).
- **D1 fixed (notes).** The firebox is described as rectangular (1.3 m wide x 0.85 m high x 0.75 m deep opening, 2.5 x 1.23 x 2.0 m surround). Banner stand size reconciled to the measured mesh bounds: 1.30 x 0.40 x 2.40 m (1.30 m is the cross-bar with its end caps, 0.40 m is the foot plate depth and width, 2.40 m is the finial height; the black cloth itself is 1.0 m wide).
- Previous renders/exports/script/notes/.blend files are in _old/v1-before-qc-fixes/. Unchanged pieces (table, chair, candle stand, wine table, banner stand) have the same geometry and counts as before.
- Totals now: Blender verts 1,387, GLB verts 3,976, tris 2,478 (was 1,429 / 4,076 / 2,562).
- Dimensions (measured): table 3.00 x 1.00 x 0.78 m; chair 0.57 x 0.55 x 1.35 m; candle stand 0.44 x 0.50 x 1.50 m (pivot on the ground at the stand centre; the leg splay makes the bounds slightly off-centre); wine table 0.90 x 0.60 m, 0.75 m top, 0.98 m with jug; banner stand 1.30 x 0.40 x 2.40 m; hearth 2.50 x 1.23 x 2.00 m.
- Visual QA (Read, all four renders): no floating parts, no stray dark patches on the hearth in any render, the chair is plain, high-backed, no arms, no clipping with neighbours.
- Not changed (QC optional notes): N2 candle stand and banner-stand normal maps are nearly flat; N5 candle stand bbox is off-centre.
