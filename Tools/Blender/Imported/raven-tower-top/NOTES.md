# Raven Tower Top kit (Sheet 3)

Scope: Ravenhold

Personal CRPG work for Anthony Roy (approved via Wesley, 2026-12-12). Not City work. Draft look-test assets.
Source concept: /workspace/crpg/concepts/ravenhold/raven-tower-top-01.png
Built 2026-12-12, about 11:00-11:40 PM CT, Blender 4.2.5 LTS headless.

## Rebuild
cd /workspace/crpg/models/raven-tower-top && /workspace/tools/blender --background --factory-startup --threads 4 --python build_raven_tower_top.py -- --render --export
Then audit: /workspace/tools/blender --background --factory-startup --threads 4 --python verify_glb.py -- .
kitlib.py (shared helpers; identical copy in each Section A kit) must sit beside the script.

## Files
- build_raven_tower_top.py, kitlib.py, verify_glb.py
- raven-tower-top.blend (procedural materials, collections Kit_Pieces_AtOrigin / Layout_Separated / Layout_Assembled, cameras)
- raven-tower-top-baked-export.blend (baked single-material state used for export)
- exports/: one .glb + .fbx per piece at origin, raven-tower-top-showcase.glb/.fbx (all pieces laid out), raven-tower-top-assembled.glb/.fbx
- exports/textures/: T_<piece>_BaseColor.png (1024, sRGB) + T_<piece>_Normal.png (1024, tangent space, Non-Color), embedded in GLB and FBX
- renders/: preview-iso-overview.png, preview-alt-view.png, preview-baked-export-check.png (1600x900, Cycles CPU, OIDN denoised)
- build_report.json, verify_report.json, build.log, verify.log; _old/ holds the quick 20-sample check renders

## Conventions
- 1 Blender unit = 1 m (Unity 1:1). Z up in Blender; GLB/FBX exported Y-up (FBX -Z forward). Front of each piece faces -Y.
- Tower top: centre of base, Z=0; drum radius 2.6 m so it can cap a 2.6 m radius tower shaft or stand on the ground. Perch ledge: wall-plate back face at X=0 (mount against a wall facing +X), lowest point Z=0. Raven: between the feet, Z=0, beak toward +X. Ladder: centre of the rails' foot, Z=0, wall stand-offs on -X. Assembled: tower top at origin, ladder at (2.8,0,0), 6 ravens on perch bars.

## Pieces (Blender = mesh verts in .blend; GLB = vertex count after UV seam / sharp-normal splits, read from the GLB accessors)
| Piece | File | Blender verts | GLB verts | Tris (Blender / GLB / FBX) | Degenerate tris | Size X x Y x Z (m) |
|---|---|---|---|---|---|---|
| raven_tower_top | raven-tower-top.glb/.fbx | 1302 | 3436 | 2172 / 2172 / 2172 | 0 | 6.71 x 7.30 x 9.30 |
| raven_perch_ledge | raven-perch-ledge.glb/.fbx | 96 | 288 | 144 / 144 / 144 | 0 | 1.30 x 1.00 x 1.12 |
| raven_perched | raven-perched.glb/.fbx | 161 | 359 | 282 / 282 / 282 | 0 | 0.62 x 0.21 x 0.36 |
| raven_tower_ladder | raven-tower-ladder.glb/.fbx | 188 | 564 | 308 / 308 / 308 | 0 | 0.25 x 0.60 x 4.40 |
| **Total (unique pieces)** | | **1747** | **4647** | **2906** | | |

## GLB / FBX re-import audit (verify_glb.py)
| File | Objects | GLB verts | GLB tris | Degenerate | UV0 | UV range | BaseColor tex | Normal tex | Images | FBX tris | FBX normal-map mats | Bounds min -> max (m, Blender Z-up) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| raven-perch-ledge.glb | 1 | 288 | 144 | 0 | True | [0.006, 0.994] | True | True | 2 | 144 | 1 | [0.0, -0.5, -0.0] -> [1.3, 0.5, 1.123] |
| raven-perched.glb | 1 | 359 | 282 | 0 | True | [0.006, 0.994] | True | True | 2 | 282 | 1 | [-0.33, -0.105, 0.0] -> [0.289, 0.106, 0.362] |
| raven-tower-ladder.glb | 1 | 564 | 308 | 0 | True | [0.004, 0.996] | True | True | 2 | 308 | 1 | [-0.2, -0.3, 0.0] -> [0.05, 0.3, 4.4] |
| raven-tower-top-assembled.glb | 8 | 4359 | 2762 | 0 | True | [0.004, 0.996] | True | True | 6 | 4172 | 3 | [-3.356, -3.65, 0.0] -> [3.356, 3.65, 9.3] |
| raven-tower-top-showcase.glb | 4 | 4647 | 2906 | 0 | True | [0.004, 0.996] | True | True | 8 | 2906 | 4 | [-5.941, -3.65, -0.0] -> [5.941, 3.65, 9.3] |
| raven-tower-top.glb | 1 | 3436 | 2172 | 0 | True | [0.009, 0.991] | True | True | 2 | 2172 | 1 | [-3.356, -3.65, 0.0] -> [3.356, 3.65, 9.3] |

## Materials
- Render .blend: procedural Principled BSDF on a world-scaled shader UV (BoxUV): irregular dark slate masonry (noise-distorted blocks, dark mortar, bump), dressed coping, faceted rock with moss on up-facing faces, slate roofing laid along the eaves, weathered timber, dark oak, dark iron, black banner cloth, flat silver device, wool, peat, moor grass, bark/foliage and a muted rust-ochre accent.
- Export: per piece, the Base Color chain is baked through an emission pass (lighting-free colour incl. AO/edge wear/moss) and the procedural bump is baked to a tangent-space normal map, both 1024 px with 8 px margin on the Smart-UV 'UVMap'. One Principled material per piece: BaseColor texture + Normal Map node (tangent, UVMap), roughness 0.85 (0.6 with metallic 0.5-0.6 on the mostly-iron pieces). BoxUV is removed before export; GLB includes tangents.

## Renders: alt text
1. preview-iso-overview.png: High three-quarter view of a round dark slate-stone tower top on a mid-grey floor: a stone drum with an open timber-posted gallery, a stone cornice and a conical slate roof with an iron finial. Weathered timber perch ledges on diagonal braces stick out around it at two heights, small black ravens sit on several perches, and a timber ladder leans on one side. A small dark human figure stands at the base for scale.
2. preview-alt-view.png: The four kit pieces laid out separately on mid-grey: the tower top, a single timber perch ledge, a small black raven, and the ladder, with a dark human figure for scale.
3. preview-baked-export-check.png: The assembled tower rendered with the exported baked colour and normal maps.

## QA notes
- Degenerate check: finalize() collapses degenerate geometry, triangulates, and drops any tri under 1 mm² (1e-6 m²). Report and GLB re-import both show 0.
- verify_glb.py re-imported every GLB and FBX: GLB tris match the Blender tris, UV0 is inside 0-1, each material carries a BaseColor and a Normal texture (2 embedded images per piece), FBX re-imports with a Normal Map node, and single-piece files have their object at the origin with min Z = 0 (exceptions are listed above).
- Renders checked with Read: drum, open timber gallery, cornice and cone roof; 8 braced perch ledges at two heights; 6 ravens on perch bars; ladder against the drum; no floating parts.
- Known gaps: ravens are real size (0.62 m), so they read small at full-tower framing; ledge planks are plain boxes; separated layout raven is tiny next to the tower.
- Assembled FBX tri count is higher than GLB because instanced ravens expand on FBX import. Not a defect.
