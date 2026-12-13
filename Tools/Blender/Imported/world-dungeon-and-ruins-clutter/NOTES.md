# World Dungeon & Ruins Clutter Pack (10 pieces + showcase)

Scope: world (generic world dressing); no Elder Age or Skarn faction motifs.
Pack tag: world (generic world dressing). No Elder Age or Skarn faction motifs.

Personal CRPG world-dressing pack for Anthony Roy (via Wesley, 2026-12-12). DRAFT for Quality Control. Built 2026-12-13 around 12:10–12:35 AM CT.
These are the same post-C1 conventions as Kit 7 (elder-stair-and-bridge) and ravenhold-wall-kit.

## Tools and commands
1. Blender 4.2.5 LTS: /workspace/tools/blender
2. Build + bake + export: `/workspace/tools/blender --threads 4 --background --factory-startup --python build_dungeon_ruins_clutter.py -- --export` (log: build-export.log)
3. Renders: `... --python build_dungeon_ruins_clutter.py -- --render` (log: build-render.log). Cycles CPU, threads FIXED 4, 28 samples, OpenImageDenoise, 1600×900, AgX, three-sun studio plus a mid-grey backdrop (the ravenhold setup).
4. Re-import check: `/workspace/tools/blender --background --factory-startup --python verify_reimport.py` writes reimport_verify.json (log: verify.log).
5. The script is deterministic (fixed seeds). Its COMMON block is copied from Kit 7 post-C1, including clean_bmesh, mesh_checks, bake_piece and export_sel.

## Conventions
1. 1 Blender unit = 1 m. Z up in Blender; GLB is exported Y up, FBX with axis_up Y / forward −Z, FBX_SCALE_ALL.
2. Floor pieces: the pivot is the footprint centre on the ground (0,0,0), with min Z = 0.
3. Wall pieces (iron-wall-chains, iron-candle-sconce): the pivot (0,0,0) is the **back-centre of the wall plate**. The wall plane is y = 0 and the prop projects toward −Y. Snap the pivot to the wall surface with the prop facing out.
   1. iron-wall-chains: the plate spans z −0.10..+0.10, and the chains hang to z −1.074. The showcase mounts the plate at 1.45 m.
   2. iron-candle-sconce: the plate spans z −0.17..+0.17. The showcase mounts it at 1.25 m.
4. Each piece is one joined mesh with one material (M_<piece>) and one UV map "UVMap" (smart project + pack, 0 overlap). Textures are 1024×1024 BaseColor + tangent-space Normal, plus Emissive for iron-brazier (coals, strength 6) and iron-candle-sconce (flames, strength 5). They are in exports/textures/ and embedded in both GLB and FBX.
5. Cleanup pass runs on every piece before UV unwrapping: merge by distance 1e-5, dissolve degenerate 2e-4, beauty triangulate, collapse the shortest edge of any tri < 1e-6 m² (up to 6 passes), then recalculate normals outward.
6. Content: no text, letters, numbers, runes, emblems or watermarks; no violet; no faces, skulls, gore or blood. The tome is closed and blank, the swords and spear are plain, and the tomb is plain cut stone.
7. Render-only items (not exported): grey stands behind the wall props and 1.8 m scale mannequins.

## Pieces (dimensions X × Y × Z in m; tris after cleanup)
| Piece | Dims (m) | Tris | Degenerate / sliver tris before → after | Blender verts |
|---|---|---|---|---|
| broken-stone-pillar | 1.429 × 1.579 × 2.4 | 818 | 0 / 0 → 0 / 0 | 423 |
| stone-rubble-pile | 1.8 × 1.79 × 0.876 | 2026 | 0 / 0 → 0 / 0 | 1075 |
| iron-wall-chains | 0.62 × 0.129 × 1.174 | 5076 | 0 / 0 → 0 / 0 | 2556 |
| wooden-weapon-rack | 1.36 × 0.56 × 1.398 | 2164 | 0 / 0 → 0 / 0 | 1132 |
| iron-brazier | 0.886 × 0.897 × 1.2 | 3482 | 0 / 0 → 0 / 0 | 1793 |
| iron-grate-panel | 2 × 0.105 × 2.2 | 3348 | 0 / 0 → 0 / 0 | 1778 |
| stone-tomb-slab | 2.2 × 1 × 0.85 | 1480 | 0 / 0 → 0 / 0 | 768 |
| wooden-lectern | 0.642 × 0.622 × 1.25 | 1552 | 0 / 192 → 0 / 0 | 802 |
| clay-jars-cluster | 0.855 × 0.705 × 0.8 | 1768 | 0 / 0 → 0 / 0 | 896 |
| iron-candle-sconce | 0.314 × 0.237 × 0.34 | 2204 | 0 / 0 → 0 / 0 | 1152 |
| **Showcase (10 instances in a 5×2 grid, 3 m × 4 m spacing)** | — | 23,918 | 0 / 0 | — |

Uniform normalise scale applied: stone-rubble-pile ×1.16454 (to 1.8 m width), iron-brazier ×1.02916 (to 1.2 m), wooden-lectern ×1.00328 (to 1.25 m). The tallest jar in clay-jars-cluster (the amphora) is 0.80 m. broken-stone-pillar is 2.40 m to its highest jagged point, and its X/Y extent includes 3 fallen fragments on the ground.

## Re-import verification (reimport_verify.json)
1. All 22 exports (11 .glb + 11 .fbx) PASS: 0 degenerate tris (< 1e-9 m²), 0 slivers (< 1e-6 m²), 0 non-manifold edges and 0 inward shells after welding UV-seam splits (1e-6), 1 UV map in 0–1 with 0 overlap cells, 1024×1024 non-blank textures attached, 0% violet in BaseColor/Emissive.
2. The smallest triangle in any export is 2.7e-6 m² (sconce wick cap).
3. Note: the shell-volume (inward) test re-centres each mesh first. Tiny wick/flame shells 6 m from the origin in the showcase gave float32 sign noise otherwise.

## Renders (renders/)
1. preview-showcase-grid.png: all 10 pieces separated, with no occlusion. The back row has the grate, pillar, rack, chains on a stand and sconce on a stand; the front row has the tomb, rubble, brazier, lectern and jars.
2. preview-scale-figure.png: the same grid with two 1.8 m mannequins.
3. preview-closeup-brazier-rack-chains.png
4. preview-closeup-lectern-jars-sconce.png

## Alt text
1. broken-stone-pillar: weathered grey octagonal stone column stump on a stepped plinth, with a jagged broken top and fallen fragments.
2. stone-rubble-pile: low mound of fallen cut masonry blocks and stone shards.
3. iron-wall-chains: riveted forged-iron wall plate with two pegs and rings, from which two heavy iron chains of different lengths hang.
4. wooden-weapon-rack: weathered timber rack holding two plain iron swords and a spear.
5. iron-brazier: forged-iron tripod brazier with a bowl of glowing orange-red coals.
6. iron-grate-panel: riveted iron dungeon grate with vertical bars, three cross straps, hinge plates and a lock plate.
7. stone-tomb-slab: plain weathered cut-stone sarcophagus with recessed side panels and a bevelled hipped lid.
8. wooden-lectern: timber reading stand on a cross base, with a closed blank leather tome on its angled desk.
9. clay-jars-cluster: a terracotta two-handled amphora, a pale stoneware storage jar and a small dark terracotta jug.
10. iron-candle-sconce: oval iron wall plate with a curled arm and a bar holding three cream wax candles with small amber flames.

## Files
1. build_dungeon_ruins_clutter.py, verify_reimport.py
2. world-dungeon-and-ruins-clutter.blend (procedural materials, layouts, cameras) and world-dungeon-and-ruins-clutter-baked-export.blend (baked materials)
3. build_report.json (mesh checks, pre-clean counts, bake + export list), reimport_verify.json
4. exports/*.glb, exports/*.fbx, exports/textures/*.png
