# World Nature & Foliage clutter pack

Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Personal CRPG work for Anthony Roy (approved via Wesley). Not City work. Draft game assets for QC.
Built 2026-12-13 (about 12:10-12:50 AM CT), Blender 4.2.5 LTS headless, Cycles CPU, --threads 4.

## Rebuild
cd /workspace/crpg/models/world-nature-foliage && /workspace/tools/blender --background --factory-startup --threads 4 --python build_world_nature_foliage.py -- --render --export
Audit: /workspace/tools/blender --background --factory-startup --threads 4 --python verify_glb.py -- .  then  python3 make_notes.py
Self-contained: kitlib.py (local copy of _shared/kitlib.py; bake_piece takes stem= so maps are named <piece>_color.png / <piece>_normal.png), verify_glb.py, make_notes.py all sit in this folder.

## Files
- build_world_nature_foliage.py, kitlib.py, verify_glb.py, make_notes.py
- world-nature-foliage.blend (procedural shaders; collections Kit_Pieces_AtOrigin / Layout_Grid_2x5 / Layout_Closeup; cameras Cam_Overview, Cam_Alt, Cam_Closeup)
- world-nature-foliage-baked-export.blend (baked single-material state used for export)
- exports/: 10 x <piece>.glb + .fbx at world origin, world-nature-foliage-showcase.glb/.fbx (all 10 in the 2 x 5 grid, no scale figure)
- exports/textures/: <piece>_color.png (1024, sRGB, baked Base Color) + <piece>_normal.png (1024, Non-Color, tangent space) -> Normal Map node (tangent, UVMap) -> Principled BSDF; embedded in GLB and FBX
- renders/: preview-iso-overview.png, preview-alt-view.png, preview-closeup-detail.png, preview-baked-export-check.png (1600x900, Cycles CPU, OIDN denoised, mid-grey backdrop, 1.8 m dark scale figure)
- build_report.json, verify_report.json, build.log, verify.log; _old/ holds superseded quick-check and first-pass renders (copied with cp -n, nothing deleted)

## Conventions / pivot spec
- 1 Blender unit = 1 m (Unity 1:1). Z up in Blender; GLB/FBX exported Y-up (FBX -Z forward).
- Every piece: object origin at world (0,0,0) = footprint centre on the ground; lowest vertex exactly Z = 0 (no floating, no sinking). The log's origin is the centre of its 2.4 m body; the splinters add 0.19 m on +X.
- Every mesh closed (0 open edges), normals recalculated outward; per-shell signed-volume check = 0 flipped shells. Degenerate tris (<1e-6 m2) removed and re-checked = 0.
- Palette: moss greens, timber browns, bark greys, dark slate, muted ochre/russet. Heather uses sage green, brown-grey stems and rust-ochre dry buds. Violet pixel check (hue 255-330 deg, sat > 0.2) on every baked colour map and every render = 0.0%. (Normal maps read as blue-violet by nature; they are data, not colour.)
- Zero text, letters, numbers, labels or watermarks; no gore. Teen-safe.

## Pieces (Blender = mesh verts in .blend; GLB = verts after UV seam / sharp-normal / tangent splits, from the GLB accessors)
| # | Piece | File | Blender verts | GLB verts | Tris (Blender / GLB / FBX) | Degenerate | Flipped shells | Open edges | Measured X x Y x Z (m) | Brief target (m) |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | mossy_fieldstone_boulder | mossy-fieldstone-boulder.glb/.fbx | 186 | 452 | 360 / 360 / 360 | 0 / 0 | 0 / 0 | 0 | 1.16 x 0.98 x 0.87 | ~1.2 x ~0.85 h |
| 2 | slate_rock_cluster | slate-rock-cluster.glb/.fbx | 402 | 1314 | 752 / 752 / 752 | 0 / 0 | 0 / 0 | 0 | 1.64 x 1.16 x 0.92 | ~1.6 x ~0.95 h |
| 3 | fallen_mossy_log | fallen-mossy-log.glb/.fbx | 288 | 629 | 544 / 544 / 544 | 0 / 0 | 0 / 0 | 0 | 2.59 x 0.41 x 0.55 | ~2.4 L x 0.42 dia |
| 4 | scrub_bush | scrub-bush.glb/.fbx | 786 | 1787 | 1472 / 1472 / 1472 | 0 / 0 | 0 / 0 | 0 | 0.93 x 0.98 x 0.94 | ~1.0 x ~0.95 h |
| 5 | tree_stump_with_mushrooms | tree-stump-with-mushrooms.glb/.fbx | 506 | 1188 | 928 / 928 / 928 | 0 / 0 | 0 / 0 | 0 | 0.73 x 0.78 x 0.64 | ~0.75 w x ~0.65 h |
| 6 | stepping_stones | stepping-stones.glb/.fbx | 250 | 779 | 464 / 464 / 464 | 0 / 0 | 0 / 0 | 0 | 1.51 x 1.00 x 0.12 | ~1.4 footprint, 0.08-0.12 thick |
| 7 | dead_branches_pile | dead-branches-pile.glb/.fbx | 594 | 1488 | 1116 / 1116 / 1116 | 0 / 0 | 0 / 0 | 0 | 1.24 x 1.01 x 0.28 | ~1.3 x ~0.35 h |
| 8 | leaf_litter_patch | leaf-litter-patch.glb/.fbx | 2892 | 5942 | 5400 / 5400 / 5400 | 0 / 0 | 0 / 0 | 0 | 1.46 x 1.20 x 0.06 | ~1.5 x 0.06-0.08 h |
| 9 | moor_heather_tuft | moor-heather-tuft.glb/.fbx | 1530 | 4140 | 2656 / 2656 / 2656 | 0 / 0 | 0 / 0 | 0 | 0.79 x 0.71 x 0.47 | ~0.85 x ~0.45 h |
| 10 | forest_fern_cluster | forest-fern-cluster.glb/.fbx | 1464 | 3466 | 2880 / 2880 / 2880 | 0 / 0 | 0 / 0 | 0 | 0.95 x 0.93 x 0.52 | ~0.95 x ~0.55 h |
| | **Total** | | **8898** | **21185** | **16572** | | | | | |

Degenerate / flipped columns: Blender build / GLB re-import (re-import merges UV-seam splits before the signed-volume test).

## GLB / FBX re-import audit (verify_glb.py)
| File | Objects | GLB verts | GLB tris | FBX tris | Dup tris / dup directed edges | UV0 range | Tangents | BaseColor + Normal tex | Images (1024 sq) | Min colour std | Normal relief: min max-delta / min mean tilt (deg) | FBX normal-map mats | Origin | Bounds min -> max (m, Z-up) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| dead-branches-pile.glb | 1 | 1488 | 1116 | 1116 | 0 / 0 | [0.0077, 0.9923] | True | True / True | 2 (True) | 0.1654 | 77 / 9.59 (PASS) | 1 | [[0.0, 0.0, 0.0]] | [-0.658, -0.528, 0.0] -> [0.581, 0.478, 0.285] |
| fallen-mossy-log.glb | 1 | 629 | 544 | 544 | 0 / 0 | [0.0051, 0.9949] | True | True / True | 2 (True) | 0.1423 | 97 / 14.76 (PASS) | 1 | [[0.0, 0.0, 0.0]] | [-1.2, -0.202, 0.0] -> [1.386, 0.204, 0.55] |
| forest-fern-cluster.glb | 1 | 3466 | 2880 | 2880 | 0 / 0 | [0.0091, 0.9909] | True | True / True | 2 (True) | 0.1555 | 25 / 1.40 (PASS) | 1 | [[0.0, 0.0, 0.0]] | [-0.469, -0.449, 0.0] -> [0.482, 0.483, 0.524] |
| leaf-litter-patch.glb | 1 | 5942 | 5400 | 5400 | 0 / 0 | [0.0092, 0.9908] | True | True / True | 2 (True) | 0.163 | 27 / 1.71 (PASS) | 1 | [[0.0, 0.0, 0.0]] | [-0.794, -0.6, 0.0] -> [0.666, 0.603, 0.059] |
| moor-heather-tuft.glb | 1 | 4140 | 2656 | 2656 | 0 / 0 | [0.01, 0.99] | True | True / True | 2 (True) | 0.1635 | 50 / 1.99 (PASS) | 1 | [[0.0, 0.0, 0.0]] | [-0.429, -0.335, 0.0] -> [0.363, 0.379, 0.466] |
| mossy-fieldstone-boulder.glb | 1 | 452 | 360 | 360 | 0 / 0 | [0.005, 0.995] | True | True / True | 2 (True) | 0.174 | 59 / 6.87 (PASS) | 1 | [[0.0, 0.0, 0.0]] | [-0.568, -0.487, 0.0] -> [0.591, 0.491, 0.867] |
| scrub-bush.glb | 1 | 1787 | 1472 | 1472 | 0 / 0 | [0.0097, 0.9903] | True | True / True | 2 (True) | 0.1426 | 66 / 3.65 (PASS) | 1 | [[0.0, 0.0, 0.0]] | [-0.461, -0.494, 0.0] -> [0.47, 0.491, 0.945] |
| slate-rock-cluster.glb | 1 | 1314 | 752 | 752 | 0 / 0 | [0.007, 0.993] | True | True / True | 2 (True) | 0.1292 | 84 / 10.16 (PASS) | 1 | [[0.0, 0.0, 0.0]] | [-0.817, -0.637, 0.0] -> [0.825, 0.527, 0.922] |
| stepping-stones.glb | 1 | 779 | 464 | 464 | 0 / 0 | [0.0059, 0.9941] | True | True / True | 2 (True) | 0.1847 | 55 / 1.58 (PASS) | 1 | [[0.0, 0.0, 0.0]] | [-0.787, -0.552, 0.0] -> [0.727, 0.445, 0.12] |
| tree-stump-with-mushrooms.glb | 1 | 1188 | 928 | 928 | 0 / 0 | [0.0076, 0.9924] | True | True / True | 2 (True) | 0.1804 | 97 / 13.53 (PASS) | 1 | [[0.0, 0.0, 0.0]] | [-0.332, -0.387, 0.0] -> [0.4, 0.395, 0.644] |
| world-nature-foliage-showcase.glb | 10 | 21185 | 16572 | 16572 | 0 / 0 | [0.005, 0.995] | True | True / True | 20 (True) | 0.1292 | 25 / 1.40 (PASS) | 10 | multi | [-5.612, -1.843, 0.0] -> [5.612, 1.824, 0.945] |

## Texture check
Colour maps: RGB std (0-1; non-blank > 0.05) and violet fraction. Normal maps: deviation from flat (128,128,255): max channel delta (0-255, must be > 15), % of pixels off flat by > 3 and > 10 levels, mean and p99 tilt (deg, mean must be > 1.0; includes unused flat UV space).
| Map | Size | Colour std | Violet | Normal max delta | % > 3 / % > 10 | Mean / p99 tilt (deg) | Result |
|---|---|---|---|---|---|---|---|
| dead-branches-pile_color.png | [1024, 1024] | 0.1654 | 0.0 | | | | PASS |
| dead-branches-pile_normal.png | [1024, 1024] | | | 77 | 46.2 / 43.5 | 9.59 / 34.3 | PASS |
| fallen-mossy-log_color.png | [1024, 1024] | 0.1423 | 0.0 | | | | PASS |
| fallen-mossy-log_normal.png | [1024, 1024] | | | 97 | 69.8 / 60.2 | 14.76 / 44.4 | PASS |
| forest-fern-cluster_color.png | [1024, 1024] | 0.1555 | 0.0 | | | | PASS |
| forest-fern-cluster_normal.png | [1024, 1024] | | | 25 | 33.4 / 1.8 | 1.40 / 5.6 | PASS |
| leaf-litter-patch_color.png | [1024, 1024] | 0.163 | 0.0 | | | | PASS |
| leaf-litter-patch_normal.png | [1024, 1024] | | | 27 | 40.6 / 4.1 | 1.71 / 6.7 | PASS |
| moor-heather-tuft_color.png | [1024, 1024] | 0.1635 | 0.0 | | | | PASS |
| moor-heather-tuft_normal.png | [1024, 1024] | | | 50 | 33.1 / 12.9 | 1.99 / 11.6 | PASS |
| mossy-fieldstone-boulder_color.png | [1024, 1024] | 0.174 | 0.0 | | | | PASS |
| mossy-fieldstone-boulder_normal.png | [1024, 1024] | | | 59 | 65.5 / 54.9 | 6.87 / 20.9 | PASS |
| scrub-bush_color.png | [1024, 1024] | 0.1426 | 0.0 | | | | PASS |
| scrub-bush_normal.png | [1024, 1024] | | | 66 | 45.7 / 19.4 | 3.65 / 24.2 | PASS |
| slate-rock-cluster_color.png | [1024, 1024] | 0.1292 | 0.0 | | | | PASS |
| slate-rock-cluster_normal.png | [1024, 1024] | | | 84 | 62.5 / 45.6 | 10.16 / 35.8 | PASS |
| stepping-stones_color.png | [1024, 1024] | 0.1847 | 0.0 | | | | PASS |
| stepping-stones_normal.png | [1024, 1024] | | | 55 | 18.3 / 7.7 | 1.58 / 13.8 | PASS |
| tree-stump-with-mushrooms_color.png | [1024, 1024] | 0.1804 | 0.0 | | | | PASS |
| tree-stump-with-mushrooms_normal.png | [1024, 1024] | | | 97 | 55.4 / 45.9 | 13.53 / 44.9 | PASS |

## Renders
- renders/preview-alt-view.png: [1600, 900], violet fraction 0.0
- renders/preview-baked-export-check.png: [1600, 900], violet fraction 0.0
- renders/preview-closeup-detail.png: [1600, 900], violet fraction 0.0
- renders/preview-iso-overview.png: [1600, 900], violet fraction 0.0

## Alt text (per piece)
- mossy_fieldstone_boulder: A rounded, faceted grey fieldstone boulder about 1.2 m across with green moss on its upper faces and two small stones at its foot.
- slate_rock_cluster: A low cluster of jagged dark-grey slate fins in leaning layers, with a few flat slate slabs and patches of dark earth and moss at the base.
- fallen_mossy_log: A 2.4 m weathered fallen log with ridged grey-brown bark, moss patches on top, a short broken branch stub, a pale cut end and a splintered tapered end.
- scrub_bush: A knee-to-waist-high woody bush with several twisted brown stems rising into rounded clumps of dark-green foliage.
- tree_stump_with_mushrooms: A weathered tree stump with a jagged broken top, flared roots, ochre shelf fungi on its side and a few small cream-stemmed ochre mushrooms at its base.
- stepping_stones: Four flat grey flagstones with moss on top, laid in a short curving path, with small moss tufts between them.
- dead_branches_pile: A low pile of grey, gnarled fallen branches and twigs crossing one another on the ground.
- leaf_litter_patch: A low patch of dark earth covered with scattered ochre, russet and brown fallen leaves.
- moor_heather_tuft: A low moorland heather tuft with brown-grey woody stems, sage-green foliage and rust-ochre dry flower tips, with a few grass blades. No purple.
- forest_fern_cluster: A green fern with eleven arching serrated fronds radiating from a dark crown at ground level.

## Alt text (renders)
1. preview-iso-overview.png: High three-quarter view of ten nature clutter pieces in two spaced rows on a mid-grey floor, with a dark 1.8 m human figure at the front left for scale. Back row: a mossy fieldstone boulder, a jagged dark slate outcrop, a long fallen mossy log, a dark-green scrub bush and a broken tree stump with ochre mushrooms. Front row: four mossy stepping stones, a pile of grey dead branches, a patch of ochre and russet fallen leaves, a sage-green and rust-ochre heather tuft and a green fern.
2. preview-alt-view.png: Low front view of the same two rows, showing each piece's silhouette and height against the human figure.
3. preview-closeup-detail.png: Close three-quarter view of the boulder, fern, leaf-litter patch, stump with mushrooms and fallen log, showing moss, bark ridges, end grain, fern fronds and leaf detail, with the human figure at the left.
4. preview-baked-export-check.png: The same overview as image 1 rendered with the exported baked 1024 px colour and normal maps, to show what Unity receives.

## QA notes
- Layout: back row holds the taller pieces and front row the low ground pieces, columns sized to the widest piece plus 0.9 m and rows 1.3 m apart, so no piece overlaps another in any render. The scale figure stands at the front left, outside every sight line.
- Bake: Base Color baked through an emission pass (lighting-free colour incl. AO, edge wear and moss); procedural bump baked to a tangent-space normal map; 8 px margin on the Smart-UV 'UVMap' (0.012 island margin). Roughness 0.85, metallic 0. Shader-only BoxUV removed before export.
- Leaf litter (5,400 tris), fern (2,880) and heather (2,656) are the heaviest pieces because every leaf, frond and blade is a closed solid strip (no single-sided cards, so nothing flips or vanishes in Unity). For a lighter mobile LOD they could become alpha cards later.
- QC F2 fix (2026-12-13, about 12:50 AM-1:30 AM CT): the boulder's fieldstone bump was near-flat (baked normal max delta 8/255, mean tilt 0.72 deg). boost_bump() now layers Voronoi pitting (scale 9) + fine grain noise (scale 28) + the original noise into the Bump node (strength 0.5, distance 0.03). Only mossy-fieldstone-boulder (colour + normal) and the showcase were re-baked/re-exported with --only=mossy-fieldstone-boulder; the other 9 pieces' exports and maps are untouched and their existing maps were reused in the showcase. All 4 renders were re-rendered so the procedural previews match the new bump. Pre-fix files are in _old/pre-F2-2026-12-13/.
- Moss: this pack sets a greener moss tint on its own materials (add_ao_moss default changed inside nature_mats only); the shared kitlib is untouched.
