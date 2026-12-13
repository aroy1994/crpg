# Ravenhold Gatehouse kit (Sheet 1)

Scope: Ravenhold

Personal CRPG work for Anthony Roy (approved via Wesley, 2026-12-12). Not City work. Draft look-test assets.
Source concept: /workspace/crpg/concepts/ravenhold/ravenhold-gatehouse-01.png
Built 2026-12-12, about 11:00-11:40 PM CT, Blender 4.2.5 LTS headless.

## Rebuild
cd /workspace/crpg/models/ravenhold-gatehouse && /workspace/tools/blender --background --factory-startup --threads 4 --python build_ravenhold_gatehouse.py -- --render --export
Then audit: /workspace/tools/blender --background --factory-startup --threads 4 --python verify_glb.py -- .
kitlib.py (shared helpers; identical copy in each Section A kit) must sit beside the script.

## Files
- build_ravenhold_gatehouse.py, kitlib.py, verify_glb.py
- ravenhold-gatehouse.blend (procedural materials, collections Kit_Pieces_AtOrigin / Layout_Separated / Layout_Assembled, cameras)
- ravenhold-gatehouse-baked-export.blend (baked single-material state used for export)
- exports/: one .glb + .fbx per piece at origin, ravenhold-gatehouse-showcase.glb/.fbx (all pieces laid out), ravenhold-gatehouse-assembled.glb/.fbx
- exports/textures/: T_<piece>_BaseColor.png (1024, sRGB) + T_<piece>_Normal.png (1024, tangent space, Non-Color), embedded in GLB and FBX
- renders/: preview-iso-overview.png, preview-alt-view.png, preview-baked-export-check.png (1600x900, Cycles CPU, OIDN denoised)
- build_report.json, verify_report.json, build.log, verify.log; _old/ holds the quick 20-sample check renders

## Conventions
- 1 Blender unit = 1 m (Unity 1:1). Z up in Blender; GLB/FBX exported Y-up (FBX -Z forward). Front of each piece faces -Y.
- Tower: centre of base, Z=0. Gate block: footprint centre, Z=0, gate faces -Y. Portcullis: bottom-centre (raise along +Z, slides in the 0.2 m groove cut 0.55-0.75 m behind the gate face). Wall banner: bottom-centre, hangs from the gate-block iron bracket, front faces -Y. Crag: footprint centre on ground, plateau top at Z=3.0 (building placement height), skirt sinks to Z=-0.2. Assembled: crag at origin; gate block at (0,0,3); towers at (+/-5.6,-1.2,3), left rotated 180 deg; portcullis at (0,-2.75,4.7) shown half raised; banners at (+/-2.15,-3.4,5.75).

## Pieces (Blender = mesh verts in .blend; GLB = vertex count after UV seam / sharp-normal splits, read from the GLB accessors)
| Piece | File | Blender verts | GLB verts | Tris (Blender / GLB / FBX) | Degenerate tris | Size X x Y x Z (m) |
|---|---|---|---|---|---|---|
| ravenhold_gate_tower | ravenhold-gate-tower.glb/.fbx | 447 | 977 | 870 / 870 / 870 | 0 | 6.30 x 6.30 x 16.60 |
| ravenhold_gate_block | ravenhold-gate-block.glb/.fbx | 266 | 674 | 496 / 496 / 496 | 0 | 7.10 x 7.50 x 10.22 |
| ravenhold_portcullis | ravenhold-portcullis.glb/.fbx | 139 | 424 | 198 / 198 / 198 | 0 | 2.76 x 0.14 x 4.00 |
| ravenhold_banner_wall | ravenhold-banner-wall.glb/.fbx | 170 | 496 | 324 / 324 / 324 | 0 | 1.14 x 0.06 x 2.06 |
| ravenhold_crag | ravenhold-crag.glb/.fbx | 282 | 1003 | 524 / 524 / 524 | 0 | 28.79 x 25.73 x 3.31 |
| **Total (unique pieces)** | | **1304** | **3574** | **2412** | | |

## GLB / FBX re-import audit (verify_glb.py)
| File | Objects | GLB verts | GLB tris | Degenerate | UV0 | UV range | BaseColor tex | Normal tex | Images | FBX tris | FBX normal-map mats | Bounds min -> max (m, Blender Z-up) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| ravenhold-banner-wall.glb | 1 | 496 | 324 | 0 | True | [0.003, 0.997] | True | True | 2 | 324 | 1 | [-0.57, -0.105, 0.0] -> [0.57, -0.045, 2.06] |
| ravenhold-crag.glb | 1 | 1003 | 524 | 0 | True | [0.007, 0.993] | True | True | 2 | 524 | 1 | [-14.598, -15.4, -0.2] -> [14.19, 10.333, 3.109] |
| ravenhold-gate-block.glb | 1 | 674 | 496 | 0 | True | [0.006, 0.994] | True | True | 2 | 496 | 1 | [-3.55, -3.75, 0.0] -> [3.55, 3.75, 10.22] |
| ravenhold-gate-tower.glb | 1 | 977 | 870 | 0 | True | [0.006, 0.994] | True | True | 2 | 870 | 1 | [-3.15, -3.15, 0.0] -> [3.15, 3.15, 16.6] |
| ravenhold-gatehouse-assembled.glb | 7 | 3574 | 2412 | 0 | True | [0.003, 0.997] | True | True | 10 | 3606 | 5 | [-14.598, -15.4, -0.2] -> [14.19, 10.333, 19.6] |
| ravenhold-gatehouse-showcase.glb | 5 | 3574 | 2412 | 0 | True | [0.003, 0.997] | True | True | 10 | 2412 | 5 | [-27.044, -12.866, -0.2] -> [27.044, 12.866, 16.6] |
| ravenhold-portcullis.glb | 1 | 424 | 198 | 0 | True | [0.006, 0.994] | True | True | 2 | 198 | 1 | [-1.38, -0.09, 0.0] -> [1.38, 0.05, 4.0] |

## Materials
- Render .blend: procedural Principled BSDF on a world-scaled shader UV (BoxUV): irregular dark slate masonry (noise-distorted blocks, dark mortar, bump), dressed coping, faceted rock with moss on up-facing faces, slate roofing laid along the eaves, weathered timber, dark oak, dark iron, black banner cloth, flat silver device, wool, peat, moor grass, bark/foliage and a muted rust-ochre accent.
- Export: per piece, the Base Color chain is baked through an emission pass (lighting-free colour incl. AO/edge wear/moss) and the procedural bump is baked to a tangent-space normal map, both 1024 px with 8 px margin on the Smart-UV 'UVMap'. One Principled material per piece: BaseColor texture + Normal Map node (tangent, UVMap), roughness 0.85 (0.6 with metallic 0.5-0.6 on the mostly-iron pieces). BoxUV is removed before export; GLB includes tangents.

## Renders: alt text
1. preview-iso-overview.png: High three-quarter view of a dark slate-stone gatehouse on a single grey rocky crag on a plain mid-grey floor. Two squat round towers with tall conical slate roofs and arrow slits flank a gate block with a hipped slate roof, an arched passage with an iron and timber portcullis half raised, and two black banners with a plain silver bird. An earth ramp climbs the front of the crag to the gate. A small dark human figure stands on the ground in front for scale.
2. preview-alt-view.png: Low front-left view of the same gatehouse on its crag, showing the towers' string courses and slits, the arched gate with its stone voussoir ring, the banners and the ramp, with the human figure for scale.
3. preview-baked-export-check.png: The same three-quarter view rendered with the exported baked 1024 px colour and normal maps instead of the procedural materials, to show what Unity will receive.

## QC fix round 1 (2026-12-12, ~11:35-11:50 PM CT)
- **G1 fixed.** Cause: the earth-ramp prism's top face (Z 3.0) was exactly coplanar with the crag's plateau cap (Z 3.0). The overlapping coplanar faces shaded pure black in a strip each side of the ramp head. The ramp prism top now sits at Z 2.96, buried 4 cm under the plateau, so only the path slab (Z 2.95-3.03) and the plateau are visible at the threshold. No holes, gaps or open voids remain. Only the crag changed (GLB verts 999 -> 1003, tris unchanged at 524; Blender verts 282 unchanged); all other pieces are byte-for-byte the same geometry.
- Re-run headless (--threads 4), re-baked 1024 px colour + normal maps, re-exported GLB + FBX for all pieces, showcase and assembled, and re-rendered all three previews. verify_glb.py re-import: 0 degenerate tris, UV range 0.003-0.997, 2 embedded 1024 px textures per piece, FBX re-imports with a Normal Map node. Baked-export render vs procedural render: 0 pixels differ by more than 45 grey levels.
- Previous renders/exports/script/notes/.blend files are in _old/v1-before-qc-fixes/.
- Totals now: Blender verts 1,304, GLB verts 3,574, tris 2,412 (assembled GLB 2,412 tris with shared instances, 3,606 when expanded in the FBX).
- Not changed (QC optional notes): N1 towers tall and slim (16.6 m on a 6.3 m base), N2 near-flat crag/banner/portcullis normal maps (crag normal relief is minimal), N6 crag texture density.
