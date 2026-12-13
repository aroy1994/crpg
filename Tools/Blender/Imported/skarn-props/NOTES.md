# skarn-props – Section C (The Skarn North) Blender kit
Scope: Skarn — weathered northern timber, iron & fieldstone faction prop kit (W17-compliant: spirals/knotwork only, no Elder motifs).

Personal CRPG concept work for Anthony Roy (approved via Wesley, 2026-12-12). Not City work.
Source: /workspace/crpg/concepts/skarn/ Sheet 16 skarn-props-01.png
Built 2026-12-12, around 11:15–11:45 PM CT, with Blender 4.2.5 LTS (/workspace/tools/blender).

## Rebuild
`cd /workspace/crpg/models/skarn-props && /workspace/tools/blender --background --factory-startup --threads 4 --python build_skarn_props.py -- --render --export --quick`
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
- preview-showcase-iso.png: Eight Nordic props on a mid-grey floor in two rows beside a 1.8 m dark human figure: a carved high seat, an iron-banded sea chest, a drying rack with five hanging fish, a tall weathered granite standing stone carved with a triskele over a braided knotwork band (W17), a wooden sledge, an iron fire basket with coals, heavy timber double doors and a rust-red sail rolled on a yard.
- See the render folder for the alternate and close-up views (1600×900, Cycles CPU, OIDN denoise, 1.8 m dark scale figure).

## W17 recarve (2026-12-13, CT)

Archived pre-W17 state: _old/pre-W17/ (script, .blend, build/verify reports and logs, exports/, renders/), copied with cp -n.

Rebuild: `/workspace/tools/blender --background --factory-startup --threads 4 --python build_skarn_props.py -- --render --export --quick`; verify: `/workspace/tools/blender --background --factory-startup --threads 4 --python verify_w17_reimport.py` (writes w17_reimport_verify.json). Helper module: w17_checks.py. Cycles CPU threads_mode FIXED, 4 threads; renders 24 samples with OpenImageDenoise; texture bakes 1 sample.

### What changed

1. Standing stone: the concentric-ring carving is gone. It now has a triskele (three open spirals) over a vertical braided knotwork band. The stone is weathered grey granite with speckle, straight tool marks, lichen and a white snow cap (before: a smooth grey-green monolith).
2. High seat: the diamond-lattice 'knot' is replaced by true braided knotwork. The back panel has a vertical three-strand braid, the apron a horizontal braid band, and the crest a triskele.
3. Iron rings removed: the sea-chest ring pull is now a bar handle, and the two boat-shed door ring pulls are now D-bar pulls.
4. Fire basket: the coals keep their warm amber/orange ember emission in the render scene only. The exported material has no emission channel, so 0 blue-white emissive.
5. Snow and lighting: snow is neutral white/grey, and the render fill and rim lights are warm-neutral.
6. Geometry: same post-C1 per-part cleanup and outward-shell pass as barrow-no-one-enters; carved UV islands get 2x texel density.

### Pieces after W17 (Blender verts / tris, before -> after)

| Piece | Blender verts (before -> after) | Tris (before -> after) | Size after (m) | Normal-map RG std |
|---|---|---|---|---|
| skarn_prop_high_seat | 100 -> 100 | 152 -> 152 | 0.86 x 0.61 x 1.55 | 0.0427 |
| skarn_prop_sea_chest | 178 -> 152 | 312 -> 256 | 1.10 x 0.62 x 0.56 | 0.0337 |
| skarn_prop_fish_rack | 246 -> 246 | 396 -> 396 | 2.20 x 1.08 x 1.93 | 0.0094 |
| skarn_prop_standing_stone | 161 -> 161 | 318 -> 318 | 0.96 x 0.56 x 2.22 | 0.1212 |
| skarn_prop_sledge | 217 -> 217 | 350 -> 350 | 2.31 x 0.76 x 0.56 | 0.0096 |
| skarn_prop_fire_basket | 272 -> 272 | 436 -> 436 | 0.84 x 0.82 x 1.10 | 0.0408 |
| skarn_prop_boat_shed_doors | 236 -> 184 | 404 -> 292 | 2.60 x 0.22 x 2.30 | 0.0317 |
| skarn_prop_sail_roll | 266 -> 266 | 500 -> 500 | 3.20 x 0.61 x 0.62 | 0.0208 |
| Total | 1,676 -> 1,598 | 2,868 -> 2,700 | | |

### Re-import verification (w17_reimport_verify.json)

Every .glb and .fbx was re-imported in Blender 4.2.5. Positions were welded at 1e-6 m (to merge UV/normal seam splits only) before the topology checks.

| File | Objects | Tris | Degenerate <1e-9 | Slivers <1e-6 | Non-manifold (welded) | Inward shells | UV layers / overlap cells | 1024 px maps + normal wired | Violet % | Blue-white emissive |
|---|---|---|---|---|---|---|---|---|---|---|
| skarn-prop-boat-shed-doors.fbx | 1 | 292 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| skarn-prop-boat-shed-doors.glb | 1 | 292 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| skarn-prop-fire-basket.fbx | 1 | 436 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| skarn-prop-fire-basket.glb | 1 | 436 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| skarn-prop-fish-drying-rack.fbx | 1 | 396 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| skarn-prop-fish-drying-rack.glb | 1 | 396 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| skarn-prop-high-seat.fbx | 1 | 152 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| skarn-prop-high-seat.glb | 1 | 152 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| skarn-prop-sail-rolled-on-yard.fbx | 1 | 500 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| skarn-prop-sail-rolled-on-yard.glb | 1 | 500 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| skarn-prop-sea-chest.fbx | 1 | 256 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| skarn-prop-sea-chest.glb | 1 | 256 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| skarn-prop-sledge.fbx | 1 | 350 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| skarn-prop-sledge.glb | 1 | 350 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| skarn-prop-standing-stone.fbx | 1 | 318 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| skarn-prop-standing-stone.glb | 1 | 318 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| skarn-props-showcase.fbx | 8 | 2700 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |
| skarn-props-showcase.glb | 8 | 2700 | 0 | 0 | 0 | 0 | 1 / 0 | yes | 0.000 | 0 |

Texture files (exports/textures):

| Texture | Size | Check |
|---|---|---|
| T_skarn_prop_boat_shed_doors_BaseColor.png | 1024x1024 | non-blank=True, violet 0.0000% |
| T_skarn_prop_boat_shed_doors_Normal.png | 1024x1024 | RG std 0.0317, 17.4% pixels tilted > 0.02, genuine=True |
| T_skarn_prop_fire_basket_BaseColor.png | 1024x1024 | non-blank=True, violet 0.0000% |
| T_skarn_prop_fire_basket_Normal.png | 1024x1024 | RG std 0.0408, 56.5% pixels tilted > 0.02, genuine=True |
| T_skarn_prop_fish_rack_BaseColor.png | 1024x1024 | non-blank=True, violet 0.0000% |
| T_skarn_prop_fish_rack_Normal.png | 1024x1024 | RG std 0.0094, 12.4% pixels tilted > 0.02, genuine=True |
| T_skarn_prop_high_seat_BaseColor.png | 1024x1024 | non-blank=True, violet 0.0000% |
| T_skarn_prop_high_seat_Normal.png | 1024x1024 | RG std 0.0427, 25.1% pixels tilted > 0.02, genuine=True |
| T_skarn_prop_sail_roll_BaseColor.png | 1024x1024 | non-blank=True, violet 0.0000% |
| T_skarn_prop_sail_roll_Normal.png | 1024x1024 | RG std 0.0208, 13.6% pixels tilted > 0.02, genuine=True |
| T_skarn_prop_sea_chest_BaseColor.png | 1024x1024 | non-blank=True, violet 0.0000% |
| T_skarn_prop_sea_chest_Normal.png | 1024x1024 | RG std 0.0337, 44.7% pixels tilted > 0.02, genuine=True |
| T_skarn_prop_sledge_BaseColor.png | 1024x1024 | non-blank=True, violet 0.0000% |
| T_skarn_prop_sledge_Normal.png | 1024x1024 | RG std 0.0096, 13.5% pixels tilted > 0.02, genuine=True |
| T_skarn_prop_standing_stone_BaseColor.png | 1024x1024 | non-blank=True, violet 0.0000% |
| T_skarn_prop_standing_stone_Normal.png | 1024x1024 | RG std 0.1212, 44.5% pixels tilted > 0.02, genuine=True |

Verification failures: 0.

## Pieces (current; Blender verts / tris from build_report.json after the 2026-12-13 polish pass)

Superseded pre-recarve tables were removed on 2026-12-13; the old numbers are in _old/pre-W17/NOTES.md (and _old/pre-W17-polish/NOTES.md for the first recarve).

| Piece | Blender verts | Tris | Size (m) |
|---|---|---|---|
| skarn_prop_high_seat | 100 | 152 | 0.86 x 0.61 x 1.55 |
| skarn_prop_sea_chest | 152 | 256 | 1.10 x 0.62 x 0.56 |
| skarn_prop_fish_rack | 246 | 396 | 2.20 x 1.08 x 1.93 |
| skarn_prop_standing_stone | 161 | 318 | 0.96 x 0.56 x 2.22 |
| skarn_prop_sledge | 217 | 350 | 2.31 x 0.76 x 0.56 |
| skarn_prop_fire_basket | 272 | 436 | 0.84 x 0.82 x 1.10 |
| skarn_prop_boat_shed_doors | 184 | 292 | 2.60 x 0.22 x 2.30 |
| skarn_prop_sail_roll | 266 | 500 | 3.20 x 0.61 x 0.62 |
| Total | 1,598 | 2,700 | |

## Re-import verification (current, w17_reimport_verify.json)

Every .glb/.fbx re-imported in Blender 4.2.5; positions welded at 1e-6 m before topology checks. Bounds are the re-imported world bounds in Blender Z-up (X x Y x Z, m); assembly/showcase files list the whole assembly.

| File | Tris | Degenerate <1e-9 | Slivers <1e-6 | Non-manifold | Inward shells | UV overlap cells | Violet % | Blue-white emissive | Bounds (m) |
|---|---|---|---|---|---|---|---|---|---|
| skarn-prop-boat-shed-doors.fbx | 292 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 2.60 x 0.22 x 2.30 |
| skarn-prop-boat-shed-doors.glb | 292 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 2.60 x 0.22 x 2.30 |
| skarn-prop-fire-basket.fbx | 436 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 0.84 x 0.82 x 1.10 |
| skarn-prop-fire-basket.glb | 436 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 0.84 x 0.82 x 1.10 |
| skarn-prop-fish-drying-rack.fbx | 396 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 2.20 x 1.08 x 1.93 |
| skarn-prop-fish-drying-rack.glb | 396 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 2.20 x 1.08 x 1.93 |
| skarn-prop-high-seat.fbx | 152 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 0.86 x 0.61 x 1.55 |
| skarn-prop-high-seat.glb | 152 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 0.86 x 0.61 x 1.55 |
| skarn-prop-sail-rolled-on-yard.fbx | 500 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 3.20 x 0.61 x 0.62 |
| skarn-prop-sail-rolled-on-yard.glb | 500 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 3.20 x 0.61 x 0.62 |
| skarn-prop-sea-chest.fbx | 256 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 1.10 x 0.62 x 0.56 |
| skarn-prop-sea-chest.glb | 256 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 1.10 x 0.62 x 0.56 |
| skarn-prop-sledge.fbx | 350 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 2.31 x 0.76 x 0.56 |
| skarn-prop-sledge.glb | 350 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 2.31 x 0.76 x 0.56 |
| skarn-prop-standing-stone.fbx | 318 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 0.96 x 0.56 x 2.22 |
| skarn-prop-standing-stone.glb | 318 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 0.96 x 0.56 x 2.22 |
| skarn-props-showcase.fbx | 2700 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 11.60 x 4.35 x 2.31 |
| skarn-props-showcase.glb | 2700 | 0 | 0 | 0 | 0 | 0 | 0.000 | 0 | 11.60 x 4.35 x 2.31 |

Textures: skarn_prop_boat_shed_doors_Normal RG std 0.0317 / 17.4% tilted (genuine=True); skarn_prop_fire_basket_Normal RG std 0.0408 / 56.5% tilted (genuine=True); skarn_prop_fish_rack_Normal RG std 0.0094 / 12.4% tilted (genuine=True); skarn_prop_high_seat_Normal RG std 0.0427 / 25.1% tilted (genuine=True); skarn_prop_sail_roll_Normal RG std 0.0208 / 13.6% tilted (genuine=True); skarn_prop_sea_chest_Normal RG std 0.0337 / 44.7% tilted (genuine=True); skarn_prop_sledge_Normal RG std 0.0096 / 13.5% tilted (genuine=True); skarn_prop_standing_stone_Normal RG std 0.1212 / 44.5% tilted (genuine=True). All BaseColor maps 1024 px, violet 0.000%. Verification failures: 0.

## W17 polish (2026-12-13, second pass after QC report 2026-12-13-crpg-skarn-w17-recarve-wesley.md)

Archived before this pass: _old/pre-W17-polish/ (script, NOTES, exports, renders, reports, logs, .blend; cp -n). Verify: `/workspace/tools/blender --background --factory-startup --threads 4 --python verify_w17_reimport.py`.

1. BF1b check: the standing stone uses the same granite shader, so it got the same straight-mark fix (BoxUV, no distortion). The narrow top edges now show straight parallel marks; the former nested chevrons are gone. Geometry, triskele and braid are unchanged.
2. C1 notes: stale pre-recarve tris and verify tables removed; old verify.log and verify_report.json moved to _old/pre-W17-polish/.

Tris before -> after this pass: no tri changes.

