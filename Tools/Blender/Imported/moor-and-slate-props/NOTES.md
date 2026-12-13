# Moor and Slate Props kit (Sheet 5)

Scope: Ravenhold

Personal CRPG work for Anthony Roy (approved via Wesley, 2026-12-12). Not City work. Draft look-test assets.
Source concept: /workspace/crpg/concepts/ravenhold/moor-and-slate-props-01.png
Built 2026-12-12, about 11:00-11:40 PM CT, Blender 4.2.5 LTS headless.

## Rebuild
cd /workspace/crpg/models/moor-and-slate-props && /workspace/tools/blender --background --factory-startup --threads 4 --python build_moor_and_slate_props.py -- --render --export
Then audit: /workspace/tools/blender --background --factory-startup --threads 4 --python verify_glb.py -- .
kitlib.py (shared helpers; identical copy in each Section A kit) must sit beside the script.

## Files
- build_moor_and_slate_props.py, kitlib.py, verify_glb.py
- moor-and-slate-props.blend (procedural materials, collections Kit_Pieces_AtOrigin / Layout_Separated, cameras)
- moor-and-slate-props-baked-export.blend (baked single-material state used for export)
- exports/: one .glb + .fbx per piece at origin, moor-and-slate-props-showcase.glb/.fbx (all pieces laid out)
- exports/textures/: T_<piece>_BaseColor.png (1024, sRGB) + T_<piece>_Normal.png (1024, tangent space, Non-Color), embedded in GLB and FBX
- renders/: preview-iso-overview.png, preview-alt-view.png, preview-baked-export-check.png (1600x900, Cycles CPU, OIDN denoised)
- build_report.json, verify_report.json, build.log, verify.log; _old/ holds the quick 20-sample check renders

## Conventions
- 1 Blender unit = 1 m (Unity 1:1). Z up in Blender; GLB/FBX exported Y-up (FBX -Z forward). Front of each piece faces -Y.
- Every prop: footprint centre on the ground, Z=0, at world origin. Wool bale ropes dip 3 cm below Z=0 (bale settles into the ground). Accent: the sheet's heather violet is replaced with muted rust/ochre (leather wraps, dye mark, lichen, weights) so violet stays Elder-Age only.

## Pieces (Blender = mesh verts in .blend; GLB = vertex count after UV seam / sharp-normal splits, read from the GLB accessors)
| Piece | File | Blender verts | GLB verts | Tris (Blender / GLB / FBX) | Degenerate tris | Size X x Y x Z (m) |
|---|---|---|---|---|---|---|
| moor_drystone_wall | moor-drystone-wall.glb/.fbx | 848 | 3384 | 1552 / 1552 / 1552 | 0 | 2.50 x 0.64 x 1.28 |
| moor_field_gate | moor-field-gate.glb/.fbx | 216 | 656 | 380 / 380 / 380 | 0 | 2.54 x 0.14 x 1.33 |
| moor_slate_quarry_cart | moor-slate-quarry-cart.glb/.fbx | 436 | 1000 | 804 / 804 / 804 | 0 | 2.00 x 1.24 x 1.08 |
| moor_split_slate_stack | moor-split-slate-stack.glb/.fbx | 192 | 768 | 352 / 352 / 352 | 0 | 1.06 x 0.74 x 0.50 |
| moor_wool_bale | moor-wool-bale.glb/.fbx | 368 | 748 | 716 / 716 / 716 | 0 | 0.98 x 0.77 x 0.78 |
| moor_shepherds_crook | moor-shepherds-crook.glb/.fbx | 98 | 214 | 184 / 184 / 184 | 0 | 0.27 x 0.06 x 1.60 |
| moor_wayside_marker | moor-wayside-marker.glb/.fbx | 191 | 539 | 310 / 310 / 310 | 0 | 1.32 x 1.12 x 1.40 |
| moor_peat_spade | moor-peat-spade.glb/.fbx | 77 | 193 | 134 / 134 / 134 | 0 | 0.24 x 0.06 x 1.08 |
| moor_wool_scales | moor-wool-scales.glb/.fbx | 195 | 440 | 330 / 330 / 330 | 0 | 0.55 x 0.26 x 0.50 |
| **Total (unique pieces)** | | **2621** | **7942** | **4762** | | |

## GLB / FBX re-import audit (verify_glb.py)
| File | Objects | GLB verts | GLB tris | Degenerate | UV0 | UV range | BaseColor tex | Normal tex | Images | FBX tris | FBX normal-map mats | Bounds min -> max (m, Blender Z-up) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| moor-and-slate-props-showcase.glb | 9 | 7942 | 4762 | 0 | True | [0.002, 0.998] | True | True | 18 | 4762 | 9 | [-5.744, -1.511, -0.032] -> [5.744, 1.511, 1.598] |
| moor-drystone-wall.glb | 1 | 3384 | 1552 | 0 | True | [0.01, 0.99] | True | True | 2 | 1552 | 1 | [-1.248, -0.315, 0.001] -> [1.255, 0.328, 1.286] |
| moor-field-gate.glb | 1 | 656 | 380 | 0 | True | [0.006, 0.994] | True | True | 2 | 380 | 1 | [-1.27, -0.07, 0.0] -> [1.27, 0.07, 1.33] |
| moor-peat-spade.glb | 1 | 193 | 134 | 0 | True | [0.005, 0.995] | True | True | 2 | 134 | 1 | [-0.12, -0.03, 0.0] -> [0.12, 0.03, 1.082] |
| moor-shepherds-crook.glb | 1 | 214 | 184 | 0 | True | [0.002, 0.998] | True | True | 2 | 184 | 1 | [-0.03, -0.03, 0.0] -> [0.237, 0.03, 1.598] |
| moor-slate-quarry-cart.glb | 1 | 1000 | 804 | 0 | True | [0.007, 0.993] | True | True | 2 | 804 | 1 | [-1.0, -0.62, 0.0] -> [1.0, 0.62, 1.08] |
| moor-split-slate-stack.glb | 1 | 768 | 352 | 0 | True | [0.006, 0.994] | True | True | 2 | 352 | 1 | [-0.5, -0.379, 0.0] -> [0.561, 0.359, 0.497] |
| moor-wayside-marker.glb | 1 | 539 | 310 | 0 | True | [0.008, 0.992] | True | True | 2 | 310 | 1 | [-0.643, -0.561, 0.0] -> [0.678, 0.562, 1.4] |
| moor-wool-bale.glb | 1 | 748 | 716 | 0 | True | [0.005, 0.995] | True | True | 2 | 716 | 1 | [-0.492, -0.386, -0.032] -> [0.491, 0.386, 0.752] |
| moor-wool-scales.glb | 1 | 440 | 330 | 0 | True | [0.005, 0.995] | True | True | 2 | 330 | 1 | [-0.275, -0.13, 0.0] -> [0.275, 0.13, 0.5] |

## Materials
- Render .blend: procedural Principled BSDF on a world-scaled shader UV (BoxUV): irregular dark slate masonry (noise-distorted blocks, dark mortar, bump), dressed coping, faceted rock with moss on up-facing faces, slate roofing laid along the eaves, weathered timber, dark oak, dark iron, black banner cloth, flat silver device, wool, peat, moor grass, bark/foliage and a muted rust-ochre accent.
- Export: per piece, the Base Color chain is baked through an emission pass (lighting-free colour incl. AO/edge wear/moss) and the procedural bump is baked to a tangent-space normal map, both 1024 px with 8 px margin on the Smart-UV 'UVMap'. One Principled material per piece: BaseColor texture + Normal Map node (tangent, UVMap), roughness 0.85 (0.6 with metallic 0.5-0.6 on the mostly-iron pieces). BoxUV is removed before export; GLB includes tangents.

## Renders: alt text
1. preview-iso-overview.png: Nine moor props spaced out in two rows on a mid-grey floor with a dark human figure for scale: a short dry-stone wall with coping stones, a timber field gate with cross braces, a slate quarry cart on a short rail track, a stack of split slates, a roped cream wool bale with a rust dye mark, a shepherd's crook with a rust leather wrap, a tapered wayside marker stone ringed with small stones and grass tufts, a peat-cutting spade and a small wool merchant's balance with rust-coloured weights.
2. preview-alt-view.png: Lower front-left view of the same nine props and the human figure.
3. preview-baked-export-check.png: The props rendered with the exported baked colour and normal maps.

## QA notes
- Degenerate check: finalize() collapses degenerate geometry, triangulates, and drops any tri under 1 mm² (1e-6 m²). Report and GLB re-import both show 0.
- verify_glb.py re-imported every GLB and FBX: GLB tris match the Blender tris, UV0 is inside 0-1, each material carries a BaseColor and a Normal texture (2 embedded images per piece), FBX re-imports with a Normal Map node, and single-piece files have their object at the origin with min Z = 0 (exceptions are listed above).
- Renders checked with Read: all 9 props separated, real-world sized against the 1.8 m figure (wall 2.50 x 1.29 m incl. coping, gate 2.54 x 1.33 m incl. post caps, cart 2.0 m with rails, slate stack 1.06 m, bale 0.98 m, crook 1.60 m, marker 1.40 m, spade 1.08 m, scales 0.50 m tall).
- Accent swap done: rust/ochre on the crook wrap, spade collar, bale dye mark, marker lichen and scale weights; no violet anywhere.
- Known gaps: wool-bale ropes dip 3 cm below Z=0; showcase layout runs in a long diagonal row rather than a tidy grid.
