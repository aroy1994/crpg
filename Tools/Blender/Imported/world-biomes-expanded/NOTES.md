# World Biomes Expanded (60 pieces) - NOTES

Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Personal CRPG work for Anthony Roy (requested via Wesley, 2026-12-13). Built headless with Blender 4.2.5 LTS (--threads 4) by build_world_biomes_expanded.py (parametric, seeded per piece name, so re-running it gives the same output).

## Files
- build_world_biomes_expanded.py: reproducible build script (textures, 60 meshes, exports, renders, showcase, .blend)
- world-biomes-expanded.blend: showcase scene (Pieces collection at origin + 4 sheet collections), textures packed
- exports/: 61 x .glb + 61 x .fbx: 60 pieces (each at origin, ground pivot Z=0) + world-biomes-expanded-showcase.glb/.fbx (all 60 laid out)
- exports/textures/: 21 shared 512x512 Base Color + 21 matching 512x512 tangent-space Normal PNGs
- renders/: sheet-1-trees.png, sheet-2-rocks-and-cliffs.png, sheet-3-wood-and-foliage.png, sheet-4-closeup-detail.png (1600x900, Cycles CPU 64 spp, OpenImageDenoise, 1.8 m dark scale figure on every sheet)
- verify_glb.py / verify_report.json / build_report.json: automated QA; _old/: superseded preview renders and first-pass reports (copied with cp -n, nothing deleted)

## Texture approach
Shared pack palette: 21 tileable 512 px materials (bark_oak, bark_birch, bark_grey, wood_cut, foliage_forest/olive/moor/pine/willow, moss_earth, stone_field/granite/slate, autumn_leaf, grass_meadow/dry, flower_ochre/cream, mushroom_tan/cap, cattail_brown). Generated in the script from FFT noise height fields; normals are taken from the height gradient (OpenGL/glTF +Y green). Each material is wired Image (sRGB) to Base Color and Image (Non-Color) to Normal Map (tangent, UVMap) to Principled BSDF. GLBs are exported with tangents; FBX uses use_tspace and embedded textures. UVs are one Smart UV Project layout per mesh, non-overlapping and inside 0-1. Renders use the same exported materials, so the sheets show the real export shading.

## Category counts
| Category | Pieces | Blender verts | GLB verts | Tris |
|---|---|---|---|---|
| Trees | 18 | 18309 | 42184 | 33874 |
| Rocks | 12 | 5287 | 15248 | 9905 |
| Wood | 12 | 3845 | 8548 | 7142 |
| Foliage | 18 | 19786 | 49448 | 34797 |
| **Total** | 60 | 47227 | 115428 | 85718 |

Showcase GLB + FBX: 115428 GLB verts, 85718 tris (FBX re-import 85718 tris, 42 embedded images, 21 materials with a Normal Map node), 21 materials, 42 embedded images, 0 degenerate, 0 flipped, 0 duplicate tris/edges.

## Pieces
| Piece | Category | Blender verts | GLB verts | Tris | Degenerate tris | Flipped shells | X x Y x Z (m) | Alt text |
|---|---|---|---|---|---|---|---|---|
| tree-oak-01 | Trees | 716 | 1538 | 1348 | 0 | 0 | 7.09 x 7.51 x 7.40 | Low-poly broad oak tree with a thick dark-brown trunk and a wide, rounded canopy of muted forest-green leaf clumps (variant 1). |
| tree-oak-02 | Trees | 788 | 1711 | 1484 | 0 | 0 | 8.85 x 8.95 x 8.30 | Low-poly broad oak tree with a thick dark-brown trunk and a wide, rounded canopy of muted forest-green leaf clumps (variant 2). |
| tree-oak-03 | Trees | 716 | 1542 | 1348 | 0 | 0 | 7.53 x 7.06 x 6.80 | Low-poly broad oak tree with a thick dark-brown trunk and a wide, rounded canopy of muted forest-green leaf clumps (variant 3). |
| tree-pine-01 | Trees | 254 | 633 | 460 | 0 | 0 | 3.83 x 4.05 x 8.20 | Low-poly tall northern pine with a straight brown trunk and stacked conical tiers of dark green needles (variant 1). |
| tree-pine-02 | Trees | 273 | 672 | 494 | 0 | 0 | 4.59 x 4.93 x 9.30 | Low-poly tall northern pine with a straight brown trunk and stacked conical tiers of dark green needles (variant 2). |
| tree-pine-03 | Trees | 292 | 788 | 528 | 0 | 0 | 3.62 x 3.94 x 7.40 | Low-poly tall northern pine with a straight brown trunk and stacked conical tiers of dark green needles (variant 3). |
| tree-birch-01 | Trees | 492 | 1043 | 928 | 0 | 0 | 3.04 x 2.40 x 6.60 | Low-poly slender birch with pale cream bark marked by dark bands and an airy olive-gold crown (variant 1). |
| tree-birch-02 | Trees | 984 | 2130 | 1856 | 0 | 0 | 4.10 x 3.39 x 7.30 | Low-poly slender birch with pale cream bark marked by dark bands and an airy olive-gold crown (variant 2). |
| tree-birch-03 | Trees | 1476 | 3201 | 2784 | 0 | 0 | 3.36 x 3.46 x 5.80 | Low-poly slender birch with pale cream bark marked by dark bands and an airy olive-gold crown (variant 3). |
| tree-moor-thorn-01 | Trees | 542 | 1232 | 1012 | 0 | 0 | 3.81 x 2.56 x 3.70 | Low-poly low windswept moorland thorn tree with a leaning twisted trunk and flattened dark green foliage swept to one side (variant 1). |
| tree-moor-thorn-02 | Trees | 542 | 1194 | 1012 | 0 | 0 | 6.01 x 4.24 x 4.30 | Low-poly low windswept moorland thorn tree with a leaning twisted trunk and flattened dark green foliage swept to one side (variant 2). |
| tree-moor-thorn-03 | Trees | 542 | 1271 | 1012 | 0 | 0 | 3.81 x 3.10 x 3.30 | Low-poly low windswept moorland thorn tree with a leaning twisted trunk and flattened dark green foliage swept to one side (variant 3). |
| tree-dead-01 | Trees | 706 | 1819 | 1276 | 0 | 0 | 3.79 x 3.99 x 5.60 | Low-poly leafless dead snag with weathered silver-grey bark and gnarled bare branches (variant 1). |
| tree-dead-02 | Trees | 706 | 1784 | 1276 | 0 | 0 | 4.28 x 4.80 x 6.30 | Low-poly leafless dead snag with weathered silver-grey bark and gnarled bare branches (variant 2). |
| tree-dead-03 | Trees | 706 | 1799 | 1276 | 0 | 0 | 2.60 x 2.11 x 4.80 | Low-poly leafless dead snag with weathered silver-grey bark and gnarled bare branches (variant 3). |
| tree-willow-01 | Trees | 2858 | 6625 | 5260 | 0 | 0 | 6.92 x 6.59 x 6.50 | Low-poly willow with a broad gnarled trunk and sage-green foliage hanging in long drooping curtains (variant 1). |
| tree-willow-02 | Trees | 2858 | 6606 | 5260 | 0 | 0 | 7.93 x 7.59 x 7.10 | Low-poly willow with a broad gnarled trunk and sage-green foliage hanging in long drooping curtains (variant 2). |
| tree-willow-03 | Trees | 2858 | 6596 | 5260 | 0 | 0 | 6.12 x 6.04 x 5.80 | Low-poly willow with a broad gnarled trunk and sage-green foliage hanging in long drooping curtains (variant 3). |
| boulder-mossy-lg | Rocks | 102 | 249 | 196 | 0 | 0 | 1.89 x 1.68 x 1.15 | Large rounded grey-brown fieldstone boulder with a cushion of green moss on top. |
| boulder-mossy-sm | Rocks | 111 | 286 | 214 | 0 | 0 | 0.95 x 0.78 x 0.53 | Small rounded fieldstone boulder with a moss cap. |
| rock-granite-01 | Rocks | 81 | 216 | 158 | 0 | 0 | 1.55 x 1.24 x 1.13 | Weathered angular speckled-grey granite boulder with sharp facets. |
| rock-granite-02 | Rocks | 124 | 343 | 240 | 0 | 0 | 1.59 x 1.44 x 1.34 | Tall angular granite boulder with a smaller broken rock at its base. |
| rock-slate-ridge-01 | Rocks | 148 | 344 | 276 | 0 | 0 | 1.94 x 0.81 x 1.34 | Low jagged outcrop of tilted dark slate slabs. |
| rock-slate-ridge-02 | Rocks | 206 | 477 | 384 | 0 | 0 | 2.60 x 0.83 x 1.46 | Longer jagged ridge of tilted dark slate slabs. |
| scree-pile-01 | Rocks | 658 | 2444 | 1187 | 0 | 0 | 2.73 x 2.02 x 0.51 | Low mound of loose grey talus stones. |
| scree-pile-02 | Rocks | 584 | 2172 | 1053 | 0 | 0 | 3.44 x 1.71 x 0.45 | Long low scree spill of loose broken rock. |
| cliff-outcrop-01 | Rocks | 822 | 1844 | 1595 | 0 | 0 | 5.47 x 2.35 x 3.53 | Craggy layered dark slate cliff face stepping back in ledges, with moss on two ledges. |
| cliff-outcrop-02 | Rocks | 1462 | 3521 | 2839 | 0 | 0 | 5.84 x 2.53 x 4.02 | Taller craggy layered fieldstone cliff outcrop with tightly seated ledges on a solid rock core, with mossy ledges. |
| pebble-cluster-01 | Rocks | 441 | 1492 | 790 | 0 | 0 | 1.57 x 1.44 x 0.10 | Round scatter of small grey and brown pebbles. |
| pebble-cluster-02 | Rocks | 548 | 1860 | 973 | 0 | 0 | 1.89 x 0.93 x 0.11 | Winding streambed strip of small cobbles and pebbles. |
| fallen-log-01 | Wood | 221 | 411 | 422 | 0 | 0 | 2.65 x 0.64 x 0.56 | Weathered fallen oak log with pale cut ends, moss patches and a broken branch stub. |
| fallen-log-02 | Wood | 102 | 202 | 192 | 0 | 0 | 2.11 x 0.65 x 0.39 | Thinner grey weathered fallen log with two snapped branch stubs. |
| fallen-log-hollow | Wood | 307 | 541 | 602 | 0 | 0 | 3.04 x 0.83 x 0.75 | Large hollow fallen log with pale inner wood and moss on top. |
| tree-stump-01 | Wood | 151 | 330 | 278 | 0 | 0 | 1.07 x 1.07 x 0.53 | Cut oak stump with a flat pale top and flared roots. |
| tree-stump-02 | Wood | 361 | 754 | 662 | 0 | 0 | 0.82 x 0.82 x 1.17 | Tall grey snapped stump with a jagged splintered top and a moss patch. |
| tree-stump-rotted | Wood | 587 | 1213 | 1098 | 0 | 0 | 1.27 x 1.28 x 1.07 | Wide rotted stump with a splintered top, moss and brown shelf fungus on its side. |
| exposed-roots-01 | Wood | 441 | 1025 | 826 | 0 | 0 | 1.82 x 1.60 x 0.51 | Four gnarled, tapering tree roots fanning one way from a cut root crown, each arching up out of the ground and diving back in. |
| exposed-roots-02 | Wood | 525 | 1196 | 982 | 0 | 0 | 2.46 x 2.29 x 0.51 | Five longer gnarled tree roots fanning from a cut root crown, each arching out of the ground and back down. |
| dead-branches-01 | Wood | 360 | 928 | 648 | 0 | 0 | 1.74 x 1.42 x 0.20 | Pile of fallen grey gnarled branches and twigs. |
| dead-branches-02 | Wood | 480 | 1242 | 864 | 0 | 0 | 1.52 x 1.74 x 0.26 | Larger tangle of fallen dead limbs and twigs. |
| split-firewood-log | Wood | 68 | 174 | 116 | 0 | 0 | 1.31 x 0.97 x 0.49 | Short round log with four split firewood quarters showing pale inner wood. |
| mossy-driftwood-log | Wood | 242 | 532 | 452 | 0 | 0 | 2.90 x 0.67 x 0.42 | Bleached grey twisted driftwood log with splayed root ends and moss. |
| reeds-cluster-01 | Foliage | 928 | 2244 | 1656 | 0 | 0 | 1.05 x 1.01 x 1.79 | Tall green waterside reeds with a few brown seed tips. |
| reeds-cluster-02 | Foliage | 1088 | 2624 | 1944 | 0 | 0 | 1.07 x 1.23 x 1.81 | Wider clump of green and straw-colored reeds. |
| cattails-cluster-01 | Foliage | 945 | 2126 | 1746 | 0 | 0 | 1.06 x 1.02 x 1.56 | Marsh cattails with brown seed heads on tall stalks among long leaves. |
| cattails-cluster-02 | Foliage | 1260 | 2832 | 2328 | 0 | 0 | 1.07 x 1.19 x 1.48 | Denser stand of marsh cattails. |
| tall-grass-tuft-01 | Foliage | 1000 | 2522 | 1800 | 0 | 0 | 1.27 x 1.07 x 0.65 | Arching tuft of muted green meadow grass. |
| tall-grass-tuft-02 | Foliage | 1280 | 3216 | 2304 | 0 | 0 | 1.29 x 1.26 x 0.78 | Taller moor grass tuft with some straw blades. |
| tall-grass-dry | Foliage | 1120 | 2794 | 2016 | 0 | 0 | 1.16 x 1.29 x 0.62 | Tuft of dry straw-colored grass. |
| moss-pad-01 | Foliage | 138 | 298 | 264 | 0 | 0 | 1.39 x 0.91 x 0.16 | Low cushion of green ground moss with two smaller pads. |
| moss-pad-02 | Foliage | 230 | 482 | 440 | 0 | 0 | 1.33 x 1.10 x 0.11 | Scattered small cushions of ground moss. |
| leaf-pile-01 | Foliage | 1066 | 2638 | 1838 | 0 | 0 | 1.72 x 1.33 x 0.18 | Low drift of ochre, russet and brown autumn leaves. |
| leaf-pile-02 | Foliage | 1326 | 3369 | 2283 | 0 | 0 | 2.58 x 1.36 x 0.21 | Longer drift of fallen autumn leaves. |
| wildflowers-ochre-01 | Foliage | 800 | 2232 | 1368 | 0 | 0 | 0.72 x 0.63 x 0.55 | Clump of meadow wildflowers with warm ochre flower heads on thin green stems. |
| wildflowers-cream-02 | Foliage | 1376 | 3931 | 2328 | 0 | 0 | 0.82 x 0.65 x 0.56 | Clump of meadow wildflowers with small pale cream flower clusters. |
| bracken-cluster-01 | Foliage | 1980 | 5374 | 3348 | 0 | 0 | 1.68 x 1.66 x 0.58 | Patch of green woodland bracken fronds arching outward. |
| bracken-cluster-02 | Foliage | 2420 | 6570 | 4092 | 0 | 0 | 1.59 x 1.79 x 0.49 | Patch of russet-brown autumn bracken fronds. |
| mushroom-cluster-forest | Foliage | 546 | 971 | 1024 | 0 | 0 | 0.68 x 0.57 x 0.19 | Cluster of small tan-stemmed, ochre-brown capped forest toadstools on a moss pad. |
| ground-vine-patch | Foliage | 1659 | 3850 | 2842 | 0 | 0 | 1.62 x 1.84 x 0.03 | Mat of creeping brown vines with small green ivy leaves along the ground. |
| scrub-bush-gnarled | Foliage | 624 | 1375 | 1176 | 0 | 0 | 1.39 x 1.28 x 0.86 | Low gnarled moorland bush with grey woody stems and dark green leaf clumps. |

## QA summary (automated re-import of every exported GLB + FBX)
- Issues found across 61 GLB + 61 FBX (incl. showcase): none
- 0 degenerate tris (<1e-6 m^2), 0 flipped shells (signed volume per shell), 0 exact duplicate triangles, 0 duplicate directed edges on every exported mesh
- Tri counts match: Blender = GLB = FBX re-import for all 60; GLB verts are higher than Blender verts because of UV seams and sharp-edge normal splits
- Every GLB has TEXCOORD_0 + TANGENT, a baseColorTexture + normalTexture on every material, all images 512x512; every FBX re-imports with embedded images and a Normal Map node
- Normal maps are not flat: smallest max channel delta from (128,128,255) is 112/255 (needed >15), smallest mean X/Y delta 20.8/255, mean tilt 18.5 to 57.2 degrees
- Ground pivot: every piece's bbox min Z = 0.000 and object origin (0,0,0); trees are pivoted at the trunk base, other pieces at the footprint centre
- UVs are inside [0,1] on all pieces
- Violet check: 0.0 violet pixel fraction on all 21 colour maps and all 4 renders. No text, letters, numbers, watermarks, gore, concentric rings, seamless dark stone or blue-white glow (stump tops use plain fibrous cut wood with no ring pattern)
- Visual QA: all 4 sheets inspected; all 60 pieces visible and unobstructed (sheets 1-3 cover every piece once; sheet 4 is a close-up subset)

## Known limits / notes for QC
- cliff-outcrop-01 reads as layered slate strata (intended). cliff-outcrop-02 was rebuilt as a solid mass in F1.
- The hollow in fallen-log-hollow faces the log ends, so it is only partly visible from the sheet camera angle.
- Thin foliage (grass, reeds, fronds, willow curtains) is built from closed thin ribbons, not alpha cards, so it is Unity-ready with no alpha clip, at a higher vert count.

## QC fixes F1-F3 (2026-12-13; QC report /workspace/qc/reports/2026-12-13-crpg-wave2-world-biomes-expanded-wesley.md)
Pre-fix files are backed up in _old/pre-F1F2F3-2026-12-13/ (cp -n). The other 57 pieces rebuilt with unchanged geometry (same seeds; tris and dimensions identical).
- F1 cliff-outcrop-02: rebuilt as a solid fieldstone core mass with 3 overlapping slabs per ledge. Each slab is 1.7x the ledge height, so the ledges interlock. The ledge height was reduced to keep the piece inside the 3.0-4.2 m brief. No see-through gaps on renders/sheet-2-rocks-and-cliffs.png. Now 1462 Blender verts / 3521 GLB verts / 2839 tris, 5.84 x 2.53 x 4.02 m (was 951 / 2202 / 1842, 5.60 x 2.42 x 4.20 m).
- F2 showcase FBX: exports/world-biomes-expanded-showcase.fbx exported next to the GLB (same 60-piece layout, embedded textures, tangent space). Re-imports with 85718 tris (GLB 85718), 42 embedded images, 21 Normal Map materials, ground min Z 0. exports/ now has 61 .glb + 61 .fbx.
- F3 exposed-roots-01/02: rebuilt from scattered chips into one root system each: a cut root crown with 4 (01) / 5 (02) gnarled, tapering roots fanned in one direction (115 / 150 degree spread). Each root rises from the crown, arches to about 0.5 m and dives back below Z=0 (ground-cut and sealed), with knot bulges. No loose fragments. 01: 441 / 1025 / 826 tris, 1.82 x 1.60 x 0.51 m. 02: 525 / 1196 / 982 tris, 2.46 x 2.29 x 0.51 m (were 398/1061/724 and 470/1251/856, 0.22 m tall).
- Re-verified all 61 GLB + 61 FBX: 0 degenerate tris, 0 flipped shells, 0 duplicate tris, 0 duplicate directed edges, UVs inside 0-1, tangents and 512 px colour + normal maps present, smallest normal-map max delta 112/255 (needed >15), 0.0 violet on colour maps and all 4 renders, ground min Z = 0 on every GLB and FBX. Sheets 2 and 3 re-inspected.
