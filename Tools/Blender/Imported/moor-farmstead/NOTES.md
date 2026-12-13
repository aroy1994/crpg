# Moor Farmstead kit (Sheet 4)

Scope: Ravenhold

Personal CRPG work for Anthony Roy (approved via Wesley, 2026-12-12). Not City work. Draft look-test assets.
Source concept: /workspace/crpg/concepts/ravenhold/moor-farmstead-01.png
Built 2026-12-12, about 11:00-11:40 PM CT, Blender 4.2.5 LTS headless.

## Rebuild
cd /workspace/crpg/models/moor-farmstead && /workspace/tools/blender --background --factory-startup --threads 4 --python build_moor_farmstead.py -- --render --export
Then audit: /workspace/tools/blender --background --factory-startup --threads 4 --python verify_glb.py -- .
kitlib.py (shared helpers; identical copy in each Section A kit) must sit beside the script.

## Files
- build_moor_farmstead.py, kitlib.py, verify_glb.py
- moor-farmstead.blend (procedural materials, collections Kit_Pieces_AtOrigin / Layout_Separated / Layout_Assembled, cameras)
- moor-farmstead-baked-export.blend (baked single-material state used for export)
- exports/: one .glb + .fbx per piece at origin, moor-farmstead-showcase.glb/.fbx (all pieces laid out), moor-farmstead-assembled.glb/.fbx
- exports/textures/: T_<piece>_BaseColor.png (1024, sRGB) + T_<piece>_Normal.png (1024, tangent space, Non-Color), embedded in GLB and FBX
- renders/: preview-iso-overview.png, preview-alt-view.png, preview-baked-export-check.png (1600x900, Cycles CPU, OIDN denoised)
- build_report.json, verify_report.json, build.log, verify.log; _old/ holds the quick 20-sample check renders

## Conventions
- 1 Blender unit = 1 m (Unity 1:1). Z up in Blender; GLB/FBX exported Y-up (FBX -Z forward). Front of each piece faces -Y.
- Every piece: footprint centre at ground, Z=0 (longhouse footing and tree roots sink to -0.1, ground-patch edges dip to -0.12). Longhouse: main door faces -Y, second door in the +X gable. Sheepfold opening faces +X/-Y. Assembled: ground at origin, longhouse (-2,4,0), sheepfold (-5.5,-4.2,0), peat stack (5.5,-3,0), thorn tree (5.6,5,0) rotated -10 deg.

## Pieces (Blender = mesh verts in .blend; GLB = vertex count after UV seam / sharp-normal splits, read from the GLB accessors)
| Piece | File | Blender verts | GLB verts | Tris (Blender / GLB / FBX) | Degenerate tris | Size X x Y x Z (m) |
|---|---|---|---|---|---|---|
| moor_longhouse | moor-longhouse.glb/.fbx | 955 | 3383 | 1590 / 1590 / 1590 | 0 | 11.54 x 6.33 x 5.13 |
| moor_sheepfold | moor-sheepfold.glb/.fbx | 564 | 1532 | 936 / 936 / 936 | 0 | 7.54 x 5.12 x 1.31 |
| moor_peat_stack | moor-peat-stack.glb/.fbx | 161 | 370 | 278 / 278 / 278 | 0 | 2.98 x 2.87 x 1.66 |
| moor_thorn_tree | moor-thorn-tree.glb/.fbx | 216 | 590 | 380 / 380 / 380 | 0 | 4.18 x 3.30 x 4.51 |
| moor_ground_patch | moor-ground-patch.glb/.fbx | 202 | 315 | 336 / 336 / 336 | 0 | 26.86 x 19.86 x 0.33 |
| **Total (unique pieces)** | | **2098** | **6190** | **3520** | | |

## GLB / FBX re-import audit (verify_glb.py)
| File | Objects | GLB verts | GLB tris | Degenerate | UV0 | UV range | BaseColor tex | Normal tex | Images | FBX tris | FBX normal-map mats | Bounds min -> max (m, Blender Z-up) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| moor-farmstead-assembled.glb | 5 | 6190 | 3520 | 0 | True | [0.002, 0.998] | True | True | 10 | 3520 | 5 | [-13.407, -9.87, -0.12] -> [13.449, 9.99, 5.03] |
| moor-farmstead-showcase.glb | 5 | 6190 | 3520 | 0 | True | [0.002, 0.998] | True | True | 10 | 3520 | 5 | [-29.549, -9.93, -0.12] -> [29.549, 9.93, 5.03] |
| moor-ground-patch.glb | 1 | 315 | 336 | 0 | True | [0.002, 0.998] | True | True | 2 | 336 | 1 | [-13.407, -9.87, -0.12] -> [13.449, 9.99, 0.209] |
| moor-longhouse.glb | 1 | 3383 | 1590 | 0 | True | [0.008, 0.992] | True | True | 2 | 1590 | 1 | [-5.768, -3.17, -0.1] -> [5.769, 3.156, 5.03] |
| moor-peat-stack.glb | 1 | 370 | 278 | 0 | True | [0.005, 0.995] | True | True | 2 | 278 | 1 | [-1.481, -1.44, 0.0] -> [1.503, 1.432, 1.66] |
| moor-sheepfold.glb | 1 | 1532 | 936 | 0 | True | [0.009, 0.991] | True | True | 2 | 936 | 1 | [-3.768, -2.442, 0.0] -> [3.775, 2.674, 1.309] |
| moor-thorn-tree.glb | 1 | 590 | 380 | 0 | True | [0.007, 0.993] | True | True | 2 | 380 | 1 | [-0.789, -1.535, -0.113] -> [3.388, 1.76, 4.394] |

## Materials
- Render .blend: procedural Principled BSDF on a world-scaled shader UV (BoxUV): irregular dark slate masonry (noise-distorted blocks, dark mortar, bump), dressed coping, faceted rock with moss on up-facing faces, slate roofing laid along the eaves, weathered timber, dark oak, dark iron, black banner cloth, flat silver device, wool, peat, moor grass, bark/foliage and a muted rust-ochre accent.
- Export: per piece, the Base Color chain is baked through an emission pass (lighting-free colour incl. AO/edge wear/moss) and the procedural bump is baked to a tangent-space normal map, both 1024 px with 8 px margin on the Smart-UV 'UVMap'. One Principled material per piece: BaseColor texture + Normal Map node (tangent, UVMap), roughness 0.85 (0.6 with metallic 0.5-0.6 on the mostly-iron pieces). BoxUV is removed before export; GLB includes tangents.

## Renders: alt text
1. preview-iso-overview.png: High three-quarter view of a moor farmstead on a patch of olive-brown moor grass on a mid-grey floor: a long low rough-stone longhouse with stone gables and a dark slate roof weighted with rows of stones, an oval dry-stone sheepfold with on-edge coping stones and a gap entrance, a rounded dark-brown peat stack and a wind-bent thorn tree. A small dark human figure stands in the yard for scale.
2. preview-alt-view.png: Low front-left view of the same farmstead showing the longhouse front door and small windows, the sheepfold, the peat stack and the leaning thorn tree, with the human figure.
3. preview-baked-export-check.png: The farmstead rendered with the exported baked colour and normal maps.

## QA notes
- Degenerate check: finalize() collapses degenerate geometry, triangulates, and drops any tri under 1 mm² (1e-6 m²). Report and GLB re-import both show 0.
- verify_glb.py re-imported every GLB and FBX: GLB tris match the Blender tris, UV0 is inside 0-1, each material carries a BaseColor and a Normal texture (2 embedded images per piece), FBX re-imports with a Normal Map node, and single-piece files have their object at the origin with min Z = 0 (exceptions are listed above).
- Renders checked with Read: longhouse with stone gables, weighted slate roof, doors and windows; oval dry-stone sheepfold with on-edge coping; peat stack; bent thorn tree; ground patch; scale figure in the yard. No floating parts.
- Known gaps: thorn-tree foliage clumps are faceted blobs (stylized); windows are small; the moor ground is a gentle grid (no heather tufts).
