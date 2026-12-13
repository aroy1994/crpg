# skarn-hall – Section C (The Skarn North) Blender kit

Scope: Skarn

Personal CRPG concept work for Anthony Roy (approved via Wesley, 2026-12-12). Not City work.
Source: /workspace/crpg/concepts/skarn/ Sheet 14 skarn-hall-01.png (brief override: elongated longhouse)
Built 2026-12-12, around 11:15–11:45 PM CT, with Blender 4.2.5 LTS (/workspace/tools/blender).

## Rebuild
`cd /workspace/crpg/models/skarn-hall && /workspace/tools/blender --background --factory-startup --threads 4 --python build_skarn_hall.py -- --render --export --quick`
Then `-- --verify` re-imports every GLB and FBX and writes verify_report.json. `--quick` = 20-sample renders. Full 72-sample renders took about 6 min per frame on the shared box, so this round used --quick.
The script is self-contained: the shared helper block is also saved at /workspace/crpg/models/_skarn_common_src.py.

## Conventions
- 1 unit = 1 m. Z-up in Blender; GLB/FBX are exported Y-up (FBX: FBX_SCALE_ALL, −Z forward).
- Every piece sits at the world origin with its pivot on the ground (Z = 0). Small parts sink up to 5 cm below ground on purpose: kerb stones, drift bottoms and rack pole feet.
- Meshes are fully triangulated in Blender, so Blender tris = GLB tris. A clean pass rotates sliver edges and drops any tri under 1e-6 m². Build check: 0 degenerate tris and 0 non-tri faces on every piece.
- UVs: one non-overlapping Smart UV map (UVMap) per piece. The BoxUV and CarveUV shader layers are removed before export.
- Textures: exports/textures/T_<piece>_BaseColor.png and T_<piece>_Normal.png. Both are 1024 px; the normal map is tangent-space, baked from the procedural bump (grain, mortar, carvings). They are wired into one Principled BSDF per piece (normal map node → Normal) and embedded in the GLB and FBX. Roughness is a constant 0.85 and metallic is 0 in the export material.
- Carvings (knotwork and spirals only; W17: no concentric rings anywhere) are shader detail baked into the colour and normal maps, not geometry.

## Renders: alt text
- preview-overview-iso.png: High isometric view of a long timber Nordic longhouse on a stone footing, steep turf-and-shingle roof with snow on the windward side, a small hooded smoke hole on the ridge glowing warm amber like hearth firelight, crossed carved bargeboards at both gables, a plank door in the gable end, and a small dark human figure by the door for scale.
- See the render folder for the alternate and close-up views (1600×900, Cycles CPU, OIDN denoise, 1.8 m dark scale figure).

## W17 audit and fix (2026-12-13, about 1:00 AM CT)
Pre-W17 files are archived unchanged in _old/pre-W17/ (exports, renders, script, NOTES, reports, logs, .blend).
1. Result before fix: FAIL on one point. The smoke-hole glow material (M_SmokeHole_IceGlow, emission 0.45/0.72/1.0, strength 4) was pale ice-blue, i.e. blue-white light. The snow tint (0.74, 0.77, 0.82) was also faintly blue.
2. Fix: the glow is now M_SmokeHole_HearthGlow (warm amber, emission 1.0/0.45/0.12, strength 4), and the snow tint is neutral-warm (0.77, 0.77, 0.75).
3. Other W17 rules, checked and passing: no concentric rings (carvings are knotwork braces and crossed bargeboards only; the door uses a forged D-bar pull with zero rings anywhere), no seamless dark stone (the footing is lichen-grey fieldstone with clear mortar joints), no violet (0.000% violet pixels in all BaseColor maps).
4. Blue check on the new maps: 0.000% blue-dominant pixels (b > r + 0.10) in all three BaseColor maps; the largest blue-minus-red of any pixel is 0.063 (neutral snow). Re-baked 1024 px colour + tangent-space normal maps, re-exported .glb + .fbx, fresh Cycles --quick renders (3 images, inspected with Read; the smoke hole now glows amber).
5. Re-import check (see current table below and w17_reimport_verify.json; pre-H1 verify.log and verify_report.json are archived in _old/pre-W17-polish/): 0 degenerate tris (< 1e-9 m²) and 0 slivers (< 1e-6 m²) on building (1,468 tris), door (116), snowdrift (920) and full (2,504).

## Pieces (current; Blender verts / tris from build_report.json after the 2026-12-13 polish pass)

Superseded pre-recarve tables were removed on 2026-12-13; the old numbers are in _old/pre-W17/NOTES.md (and _old/pre-W17-polish/NOTES.md for the first recarve).

| Piece | Blender verts | Tris | Size (m) |
|---|---|---|---|
| skarn_hall_building | 834 | 1,468 | 16.40 x 7.97 x 7.22 |
| skarn_hall_door | 72 | 116 | 0.22 x 1.08 x 1.93 |
| skarn_hall_snowdrift | 462 | 920 | 15.80 x 1.90 x 0.91 |
| Total | 1,368 | 2,504 | |

## Re-import verification (current, w17_reimport_verify.json)

Every .glb/.fbx re-imported in Blender 4.2.5; positions welded at 1e-6 m before topology checks. Bounds are the re-imported world bounds in Blender Z-up (X x Y x Z, m); assembly/showcase files list the whole assembly.

| File | Tris | Degenerate <1e-9 | Slivers <1e-6 | Non-manifold | Inward shells | UV overlap cells | Violet % | Blue-white emissive | Bounds (m) |
|---|---|---|---|---|---|---|---|---|---|
| skarn-hall-building.fbx | 1468 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 16.40 x 7.97 x 7.22 |
| skarn-hall-building.glb | 1468 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 16.40 x 7.97 x 7.22 |
| skarn-hall-door.fbx | 116 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 0.22 x 1.08 x 1.93 |
| skarn-hall-door.glb | 116 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 0.22 x 1.08 x 1.93 |
| skarn-hall-full.fbx | 2504 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 16.40 x 9.33 x 7.24 |
| skarn-hall-full.glb | 2504 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 16.40 x 9.33 x 7.24 |
| skarn-hall-snowdrift-windward.fbx | 920 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 15.80 x 1.90 x 0.91 |
| skarn-hall-snowdrift-windward.glb | 920 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 15.80 x 1.90 x 0.91 |

Textures: skarn_hall_building_Normal RG std 0.0688 / 39.1% tilted (genuine=True); skarn_hall_door_Normal RG std 0.0336 / 16.5% tilted (genuine=True); skarn_hall_snowdrift_Normal RG std 0.0440 / 30.7% tilted (genuine=True). All BaseColor maps 1024 px, violet 0.000%. Verification failures: 0.

## W17 polish (2026-12-13, second pass after QC report 2026-12-13-crpg-skarn-w17-recarve-wesley.md)

Archived before this pass: _old/pre-W17-polish/ (script, NOTES, exports, renders, reports, logs, .blend; cp -n). Verify: `/workspace/tools/blender --background --factory-startup --threads 4 --python verify_w17_reimport.py`.

1. H1 door pull: the single iron ring pull (torus) is replaced by a forged D-bar pull (polyrod, 6-sided, 14 mm radius, 0.08 to 0.165 m off the leaf). Door tris 172 -> 116, Blender verts 98 -> 72. Skarn now has no rings in any kit.
2. Housekeeping needed to pass the same checks as the other kits: each part is pulled in 0.4 mm before joining so touching parts no longer share edges (the building had 12 non-manifold edges after the export weld; now 0), and the snow material gained a finer grain so the snowdrift normal map is genuine (it was nearly flat). Cycles uses FIXED 4 threads and texture bakes use 1 sample. Geometry is otherwise unchanged (building 1,468 tris, snowdrift 920).
3. New render preview-closeup-door-bar-pull.png comes from render_door_closeup.py (renders the exported door GLB). The glow in the smoke hole is render-scene only; no exported file carries emission.

Tris before -> after this pass: skarn_hall_door 172 -> 116.

