# barrow-no-one-enters – Section C (The Skarn North) Blender kit
Scope: Skarn — weathered northern hewn-stone & turf burial-mound faction kit (W17-compliant: spirals/knotwork only, no Elder motifs, empty chamber).

Personal CRPG concept work for Anthony Roy (approved via Wesley, 2026-12-12). Not City work.
Source: /workspace/crpg/concepts/skarn/ Sheet 15 barrow-no-one-enters-01.png (QC redo version)
Built 2026-12-12, around 11:15–11:45 PM CT, with Blender 4.2.5 LTS (/workspace/tools/blender).

## Rebuild
`cd /workspace/crpg/models/barrow-no-one-enters && /workspace/tools/blender --background --factory-startup --threads 4 --python build_barrow_no_one_enters.py -- --render --export --quick`
Then `-- --verify` re-imports every GLB and FBX and writes verify_report.json. `--quick` = 20-sample renders. Full 72-sample renders took about 6 min per frame on the shared box, so this round used --quick.
The script is self-contained: the shared helper block is also saved at /workspace/crpg/models/_skarn_common_src.py.

## Conventions
- 1 unit = 1 m. Z-up in Blender; GLB/FBX are exported Y-up (FBX: FBX_SCALE_ALL, −Z forward).
- Every piece sits at the world origin with its pivot on the ground (Z = 0). Small parts sink up to 5 cm below ground on purpose: kerb stones, drift bottoms and rack pole feet.
- Meshes are fully triangulated in Blender, so Blender tris = GLB tris. A clean pass rotates sliver edges and drops any tri under 1e-6 m². Build check: 0 degenerate tris and 0 non-tri faces on every piece.
- UVs: one non-overlapping Smart UV map (UVMap) per piece. The BoxUV and CarveUV shader layers are removed before export.
- Textures: exports/textures/T_<piece>_BaseColor.png and T_<piece>_Normal.png. Both are 1024 px; the normal map is tangent-space, baked from the procedural bump (grain, mortar, carvings). They are wired into one Principled BSDF per piece (normal map node → Normal) and embedded in the GLB and FBX. Roughness is a constant 0.85 and metallic is 0 in the export material.
- Carvings (triskele spirals and braided knotwork only; no concentric rings since W17) are shader detail baked into the colour and normal maps, not geometry.

## Renders: alt text
- preview-overview-iso.png: High isometric view of a snow-covered grass burial mound ringed by an irregular kerb of granite stones carved alternately with triskele spirals and knotwork bands (W17) with deep drifts against them, a stone-lined doorway under a heavy lintel set in a notch, and at a distance a ribboned wooden post, three bowls and a spear snapped in two, with a small dark human figure for scale.
- preview-closeup-portal-kerb-carvings.png: close-up of triskele and braided-knotwork kerb stones with straight chisel marks.
- preview-closeup-empty-chamber-cutaway.png: empty hewn-granite chamber.
- See the render folder for the alternate and close-up views (1600×900, Cycles CPU, OIDN denoise, 1.8 m dark scale figure).

## W17 recarve (2026-12-13, CT)

Archived pre-W17 state: _old/pre-W17/ (script, .blend, build/verify reports and logs, exports/, renders/), copied with cp -n.

Rebuild: `/workspace/tools/blender --background --factory-startup --threads 4 --python build_barrow_no_one_enters.py -- --render --export --quick`; verify: `/workspace/tools/blender --background --factory-startup --threads 4 --python verify_w17_reimport.py` (writes w17_reimport_verify.json). Helper module: w17_checks.py. Cycles CPU threads_mode FIXED, 4 threads; renders 24 samples with OpenImageDenoise; texture bakes 1 sample.

### What changed

1. Kerb stones: the single-arm 'spiral' groove (read as concentric arcs in the old close-up) is gone. Kerbs now alternate a triskele (three open spirals) and a horizontal three-strand braided knotwork band. The kerb is hand-set and irregular (radius and angle jitter), and the snow drift edge is wind-blown and irregular, so there is no clean ring.
2. Entrance portal: the jamb stones now carry vertical braided knotwork, and the lintel carries a triskele boss with braided knotwork on each side. Before, these were plain dark blocks.
3. Stone: every stone material (kerbs, portal, passage and chamber lining, floor flags) is now weathered grey granite with mineral speckle, straight tool marks, lichen, visible joints and white snow. The old near-black lining and floor stone is gone.
4. Closed mound: the black 'door_void' box is replaced by a rough stacked-fieldstone seal.
5. Cutaway: the chamber is a clean, empty hewn-granite room (walls, cap stones and flag floor only). The offerings set (bowls, ribboned post, broken spears, which stay outside the door) is no longer placed in the cutaway layout or render.
6. Snow and lighting: snow and its shadow tint are now neutral white/grey (the old tint was slightly blue). The render fill and rim lights are warm-neutral. Nothing in the kit emits light.
7. Geometry: post-C1 cleanup runs per part before UV unwrap (merge by distance 1e-5, dissolve degenerate, collapse the shortest edge of any tri < 1e-6 m2, fill open holes, orient every shell outward, 0.4 mm inset so touching parts never share coincident faces). The ring-drift seam had a doubled internal wall, which caused 12 non-manifold edges; it is removed. UV islands that carry carvings get 3x texel density before re-packing.

### Pieces after W17 (Blender verts / tris, before -> after)

| Piece | Blender verts (before -> after) | Tris (before -> after) | Size after (m) | Normal-map RG std |
|---|---|---|---|---|
| barrow_mound_closed | 3,641 -> 3,857 | 6,816 -> 7,202 | 18.53 x 18.04 x 3.78 | 0.0635 |
| barrow_mound_open | 3,686 -> 3,686 | 6,910 -> 6,900 | 18.53 x 18.04 x 3.78 | 0.0616 |
| barrow_passage_chamber | 3,064 -> 3,064 | 5,612 -> 5,612 | 3.50 x 6.80 x 2.30 | 0.0618 |
| barrow_offerings | 376 -> 376 | 676 -> 676 | 2.67 x 1.04 x 1.36 | 0.0201 |
| barrow_cutaway_section | 3,524 -> 3,524 | 6,572 -> 6,572 | 9.51 x 18.04 x 3.73 | 0.0536 |
| Total | 14,291 -> 14,507 | 26,586 -> 26,962 | | |

### Re-import verification (w17_reimport_verify.json)

Every .glb and .fbx was re-imported in Blender 4.2.5. Positions were welded at 1e-6 m (to merge UV/normal seam splits only) before the topology checks.

| File | Objects | Tris | Degenerate <1e-9 | Slivers <1e-6 | Non-manifold (welded) | Inward shells | UV layers / overlap cells | 1024 px maps + normal wired | Violet % | Blue-white emissive |
|---|---|---|---|---|---|---|---|---|---|---|
| barrow-assembly-exterior.fbx | 2 | 7878 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| barrow-assembly-exterior.glb | 2 | 7878 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| barrow-assembly-interior-walkable.fbx | 3 | 13188 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| barrow-assembly-interior-walkable.glb | 3 | 13188 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| barrow-cutaway-section.fbx | 1 | 6572 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| barrow-cutaway-section.glb | 1 | 6572 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| barrow-mound-closed-exterior.fbx | 1 | 7202 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| barrow-mound-closed-exterior.glb | 1 | 7202 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| barrow-mound-open-walkable.fbx | 1 | 6900 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| barrow-mound-open-walkable.glb | 1 | 6900 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| barrow-offerings-set.fbx | 1 | 676 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| barrow-offerings-set.glb | 1 | 676 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| barrow-passage-chamber-lining.fbx | 1 | 5612 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| barrow-passage-chamber-lining.glb | 1 | 5612 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |

Texture files (exports/textures):

| Texture | Size | Check |
|---|---|---|
| T_barrow_cutaway_section_BaseColor.png | 1024x1024 | non-blank=True, violet 0.0000% |
| T_barrow_cutaway_section_Normal.png | 1024x1024 | RG std 0.0536, 32.6% pixels tilted > 0.02, genuine=True |
| T_barrow_mound_closed_BaseColor.png | 1024x1024 | non-blank=True, violet 0.0000% |
| T_barrow_mound_closed_Normal.png | 1024x1024 | RG std 0.0635, 32.4% pixels tilted > 0.02, genuine=True |
| T_barrow_mound_open_BaseColor.png | 1024x1024 | non-blank=True, violet 0.0000% |
| T_barrow_mound_open_Normal.png | 1024x1024 | RG std 0.0616, 29.7% pixels tilted > 0.02, genuine=True |
| T_barrow_offerings_BaseColor.png | 1024x1024 | non-blank=True, violet 0.0000% |
| T_barrow_offerings_Normal.png | 1024x1024 | RG std 0.0201, 15.5% pixels tilted > 0.02, genuine=True |
| T_barrow_passage_chamber_BaseColor.png | 1024x1024 | non-blank=True, violet 0.0000% |
| T_barrow_passage_chamber_Normal.png | 1024x1024 | RG std 0.0618, 56.7% pixels tilted > 0.02, genuine=True |

Verification failures: 0.

## Pieces (current; Blender verts / tris from build_report.json after the 2026-12-13 polish pass)

Superseded pre-recarve tables were removed on 2026-12-13; the old numbers are in _old/pre-W17/NOTES.md (and _old/pre-W17-polish/NOTES.md for the first recarve).

| Piece | Blender verts | Tris | Size (m) |
|---|---|---|---|
| barrow_mound_closed | 3,857 | 7,202 | 18.53 x 18.04 x 3.78 |
| barrow_mound_open | 3,686 | 6,900 | 18.53 x 18.04 x 3.78 |
| barrow_passage_chamber | 3,064 | 5,612 | 3.50 x 6.80 x 2.30 |
| barrow_offerings | 376 | 676 | 2.67 x 1.04 x 1.36 |
| barrow_cutaway_section | 3,524 | 6,572 | 9.51 x 18.04 x 3.73 |
| Total | 14,507 | 26,962 | |

## Re-import verification (current, w17_reimport_verify.json)

Every .glb/.fbx re-imported in Blender 4.2.5; positions welded at 1e-6 m before topology checks. Bounds are the re-imported world bounds in Blender Z-up (X x Y x Z, m); assembly/showcase files list the whole assembly.

| File | Tris | Degenerate <1e-9 | Slivers <1e-6 | Non-manifold | Inward shells | UV overlap cells | Violet % | Blue-white emissive | Bounds (m) |
|---|---|---|---|---|---|---|---|---|---|
| barrow-assembly-exterior.fbx | 7878 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 18.53 x 20.18 x 3.78 |
| barrow-assembly-exterior.glb | 7878 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 18.53 x 20.18 x 3.78 |
| barrow-assembly-interior-walkable.fbx | 13188 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 18.53 x 20.18 x 3.78 |
| barrow-assembly-interior-walkable.glb | 13188 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 18.53 x 20.18 x 3.78 |
| barrow-cutaway-section.fbx | 6572 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 9.51 x 18.04 x 3.73 |
| barrow-cutaway-section.glb | 6572 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 9.51 x 18.04 x 3.73 |
| barrow-mound-closed-exterior.fbx | 7202 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 18.53 x 18.04 x 3.78 |
| barrow-mound-closed-exterior.glb | 7202 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 18.53 x 18.04 x 3.78 |
| barrow-mound-open-walkable.fbx | 6900 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 18.53 x 18.04 x 3.78 |
| barrow-mound-open-walkable.glb | 6900 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 18.53 x 18.04 x 3.78 |
| barrow-offerings-set.fbx | 676 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 2.67 x 1.04 x 1.36 |
| barrow-offerings-set.glb | 676 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 2.67 x 1.04 x 1.36 |
| barrow-passage-chamber-lining.fbx | 5612 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 3.50 x 6.80 x 2.30 |
| barrow-passage-chamber-lining.glb | 5612 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 3.50 x 6.80 x 2.30 |

Textures: barrow_cutaway_section_Normal RG std 0.0536 / 32.6% tilted (genuine=True); barrow_mound_closed_Normal RG std 0.0635 / 32.4% tilted (genuine=True); barrow_mound_open_Normal RG std 0.0616 / 29.7% tilted (genuine=True); barrow_offerings_Normal RG std 0.0201 / 15.5% tilted (genuine=True); barrow_passage_chamber_Normal RG std 0.0618 / 56.7% tilted (genuine=True). All BaseColor maps 1024 px, violet 0.000%. Verification failures: 0.

## W17 polish (2026-12-13, second pass after QC report 2026-12-13-crpg-skarn-w17-recarve-wesley.md)

Archived before this pass: _old/pre-W17-polish/ (script, NOTES, exports, renders, reports, logs, .blend; cp -n). Verify: `/workspace/tools/blender --background --factory-startup --threads 4 --python verify_w17_reimport.py`.

1. BF1 tool marks: the granite chisel marks were a world-space wave texture, whose planar bands became nested contour loops around each curved kerb stone. They now use the per-face planar BoxUV coordinates with no distortion, so every mark is a straight, parallel line on each face (a mark changes direction only where one projected face meets the next, as a straight chevron, never a closed loop). Applies to every stone material in the kit.
2. BF1b stray glyph: the braided-band carve mask ended on the sloped top face of the right-hand kerb stone, leaving a rounded-rectangle outline with a mark in it. Kerb carvings are now limited to side faces (|normal z| < 0.5), so nothing is stamped on the stone tops. Gone in preview-closeup-doorway-offerings.png.
3. C2 door seal: the notch's earth face (y -5.5) sat in front of the old seal box and showed as a flat brown panel. Three courses of individual granite blocks (about 0.28-0.46 m wide, 12 mm joints) now stand proud of that face between the jambs; the old box stays behind them as backing. Closed-mound and exterior-assembly tris rise by the block count (see the table).
4. C1 notes: stale pre-recarve tris tables removed; old verify.log and verify_report.json moved to _old/pre-W17-polish/.

Tris before -> after this pass: barrow_mound_closed 6,806 -> 7,202.

