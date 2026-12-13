# skarn-longship – Section C (The Skarn North) Blender kit

Scope: Skarn

Personal CRPG concept work for Anthony Roy (approved via Wesley, 2026-12-12). Not City work.
Source: /workspace/crpg/concepts/skarn/ Sheet 13 skarn-longship-01.png
Built 2026-12-12, around 11:15–11:45 PM CT, with Blender 4.2.5 LTS (/workspace/tools/blender).

## Rebuild
`cd /workspace/crpg/models/skarn-longship && /workspace/tools/blender --background --factory-startup --threads 4 --python build_skarn_longship.py -- --render --export --quick`
Then `-- --verify` re-imports every GLB and FBX and writes verify_report.json. `--quick` = 20-sample renders. Full 72-sample renders took about 6 min per frame on the shared box, so this round used --quick.
The script is self-contained: the shared helper block is also saved at /workspace/crpg/models/_skarn_common_src.py.

## Conventions
- 1 unit = 1 m. Z-up in Blender; GLB/FBX are exported Y-up (FBX: FBX_SCALE_ALL, −Z forward).
- Every piece sits at the world origin with its pivot on the ground (Z = 0). Small parts sink up to 5 cm below ground on purpose: kerb stones, drift bottoms and rack pole feet.
- Meshes are fully triangulated in Blender, so Blender tris = GLB tris. A clean pass rotates sliver edges and drops any tri under 1e-6 m². Build check: 0 degenerate tris and 0 non-tri faces on every piece.
- UVs: one non-overlapping Smart UV map (UVMap) per piece. The BoxUV and CarveUV shader layers are removed before export.
- Textures: exports/textures/T_<piece>_BaseColor.png and T_<piece>_Normal.png. Both are 1024 px; the normal map is tangent-space, baked from the procedural bump (grain, mortar, carvings). They are wired into one Principled BSDF per piece (normal map node → Normal) and embedded in the GLB and FBX. Roughness is a constant 0.85 and metallic is 0 in the export material.
- Carvings (knotwork and spirals only; W17: no concentric rings anywhere) are shader detail baked into the colour and normal maps, not geometry.

## Pieces (Blender vertex counts from build_report.json; GLB vertex counts after UV/normal splits are in verify_report.json once --verify runs)
| Piece | File | Blender verts | Tris | Size |
|---|---|---|---|---|
| skarn_longship_hull | skarn-longship-hull.glb/.fbx | 4,132 | 7,968 | 15.14 × 3.92 × 3.69 m |
| skarn_longship_mast_sail_rig | skarn-longship-mast-sail-rig.glb/.fbx | 348 | 648 | 14.52 × 7.0 × 9.58 m (mast top 10.14 m) |
| Total | skarn-longship-full.glb/.fbx (both, assembled at origin) | 4,480 | 8,616 | |

## Renders: alt text
- preview-overview-iso.png: High isometric view of a dark clinker-built longship on a mid-grey floor, a rust-red square sail on mast and yard, alternating rust-red and wood round shields along both rails, rowing benches inside, curling knot prows at both ends, rigging lines to bow and stern, and a small dark human figure beside the hull for scale.
- See the render folder for the alternate and close-up views (1600×900, Cycles CPU, OIDN denoise, 1.8 m dark scale figure).

## QA status
- Build: 0 degenerate tris on every piece.
- Renders, bake and export ran in the background (build.log), followed by verify (verify.log / verify_report.json). See the final summary for what was confirmed.

## Verified re-import (verify_report.json)
| GLB | GLB verts | Tris (GLB = import) | Degenerate | Ground z min | UV range | Embedded maps | Normal map wired | FBX tris / normal map |
|---|---|---|---|---|---|---|---|---|
| skarn-longship-full.glb | 9114 | 8616 / 8616 | 0 | 0 | 0.0017,0.0017–0.997,0.9983 | 4 × 1024² | true | 8616 / true |
| skarn-longship-hull.glb | 8418 | 7968 / 7968 | 0 | 0 | 0.0052,0.0052–0.9948,0.9948 | 2 × 1024² | true | 7968 / true |
| skarn-longship-mast-sail-rig.glb | 696 | 648 / 648 | 0 | 0.56 | 0.0017,0.0017–0.997,0.9983 | 2 × 1024² | true | 648 / true |

## W17 audit and fix (2026-12-13, about 1:00 AM CT)
Pre-W17 files are archived unchanged in _old/pre-W17/ (exports, renders, script, NOTES, reports, logs, .blend).
1. Result before fix: FAIL on one point. The prow had two same-centre interlocked tori ("knot1" r 0.13 m and "knot2" r 0.11 m, perpendicular planes), which read as concentric rings.
2. Fix: both tori removed and replaced by one inward-winding spiral rod ("spiral_boss", 1.75 turns, 0.14 m to 0.03 m) continuing the prow scroll. The stem curl and the knot-braid carving on the prow are kept.
3. Other W17 rules, checked and passing: no seamless dark stone (kit has no stone at all; hull, rig, shields are weathered timber, iron and rust-red cloth), no blue-white light (no emissive materials in the script), no violet (0.000% violet pixels in both BaseColor maps; max blue-minus-red of any pixel is 0.008).
4. Re-baked 1024 px colour + tangent-space normal maps, re-exported .glb + .fbx, fresh Cycles --quick renders (3 images, all inspected with Read, nothing blocking).
5. Re-import check (own parser on the .glb, plus verify.log): 0 degenerate tris (< 1e-9 m²) and 0 slivers (< 1e-6 m²) on hull (7,968 tris), mast-sail-rig (648) and full (8,616). Tris dropped by 176 versus pre-W17 (the two tori).
6. Alt text above is still accurate (curling knot prows). The 3 renders are the same compositions as before.
