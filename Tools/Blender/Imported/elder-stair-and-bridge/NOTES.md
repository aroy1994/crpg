# Elder Stair & Bridge – Blender kit (Section B, Sheet 7)

Scope: Elder

Personal CRPG concept work for Anthony Roy (approved via Wesley, 2026-12-12). Not City work. DRAFT for Quality Control review.
Built 2026-12-12, about 10:55 PM–11:35 PM CT by Software Developer, Blender 4.2.5 LTS (/workspace/tools/blender).
Conventions copied from /workspace/crpg/models/ravenhold-wall-kit/ (1 BU = 1 m, Z up in Blender, exported Y up; ortho preview cameras, mid-grey backdrop, 3 suns, Cycles CPU + OIDN, AgX).

Source concept: /workspace/crpg/concepts/elder-age/elder-stair-and-bridge-01.png

## Rebuild
`cd /workspace/crpg/models/elder-stair-and-bridge && /workspace/tools/blender --background --factory-startup --python build_elder_stair_and_bridge.py -- --render --export`
(`--quick` = 16-sample renders; `--only=<name part>` renders only matching previews.)

## Files
1. build_elder_stair_and_bridge.py – self-contained builder (shared Elder Age helpers, stair + bridge builders, assembly, bake, export, re-import verify)
2. elder-stair-and-bridge.blend (procedural), elder-stair-and-bridge-baked-export.blend (baked export state)
3. build_report.json – counts, bounds, normal/UV checks, snap notes, GLB/FBX re-import results
4. exports/: elder-stair-curved.glb/.fbx, elder-bridge-narrow.glb/.fbx, elder-stair-and-bridge-assembly-demo.glb/.fbx (stair + bridge + mirrored stair)
5. exports/textures/: T_elder_stair_curved_{BaseColor,Normal,Emissive}.png, T_elder_bridge_narrow_{BaseColor,Normal,Emissive}.png (1024 px, embedded in GLB/FBX)
6. renders/: preview-hero-assembly.png and preview-stair-scale.png (40 samples), preview-closeup-light-channels.png (16 samples + OIDN; re-rendered fast because the shared box was overloaded)

## Pieces
| Piece | Verts | Tris | Bounds min → max (m) | Pivot |
|---|---|---|---|---|
| elder_stair_curved | 2,697 | 5,332 | (−2.39, −2.39, 0) → (2.39, 2.39, 4.15) | helix centre on ground |
| elder_bridge_narrow | 1,024 | 2,028 | (0, −0.757, −1.30) → (8.0, 0.757, 0.43) | start-end centre at deck level |

1. Curved stair: 180° helical U-turn stair around a central column. 11 steps of 0.25 m rise (slightly too tall) and about 0.30 m run on the centre line, then a 30° landing at 3.0 m. Tread band radius 0.5–2.0 m (1.5 m wide). Round base plinth (r 2.39) with a full light ring, column (r 0.51) to 4.15 m with a light band near its rounded cap, ring-shaped railing (helical handrail on the outer edge + 5 upright oval ring balusters), thin light channel under every nosing.
2. Narrow bridge: 8 m span, 1.5 m wide, gentle arched deck (rises 0.30 m at mid-span), deep curved arch soffit (1.3 m thick at the ends, 0.35 m mid-span), rounded curbs, two deck light channels and two side light channels.
3. Snap: the stair's top exit face is the local plane x = 0, y 0.5–2.0 (centre y 1.25), deck z 3.0, facing −X. Place the bridge at (0, 1.25, 3.0) rotated 180° about Z; a second stair rotated 180° goes at (−8, 2.5, 0). Re-import shows bridge y 0.493–2.007 against the stair face 0.5–2.0.
4. Checks: 0 inward shells, 0 non-manifold edges, 0 degenerate (< 1e-9 m²) and 0 sliver (< 1e-6 m²) triangles on both pieces; one UVMap each, all in 0–1, 0 overlapping cells (256 grid), about 30% coverage.

## Materials
1. Render: very dark green-black polished stone (coat + thin film + faint sheen = pearly), object-space hairline seams (stair: 16 radial + every 0.75 m in height; bridge: every 1.6 m) as dark hairlines + groove bump. Light: emission (0.62, 0.82, 1.0) strength 6.
2. Export: one material per piece with BaseColor + Normal (hairline grooves) + Emissive maps, roughness 0.28, emission strength 6. Coat/thin-film sheen is not baked.
3. Zero faces, letters or text.

## Verification
1. All 6 files re-imported in an empty scene: same tris, bounds and UVMap; each mesh has 3 embedded 1024 px images. The assembly demo keeps 3 objects (A_stair_1, A_bridge, A_stair_2).
2. FBX not opened in Unity yet.

## Renders – alt text and QA (checked with Read)
1. preview-hero-assembly.png: two dark polished spiral stairs, each round with a central column and ring railing, joined at the top by a narrow arched bridge with glowing edge lines; one mannequin on the bridge, one on the floor.
2. preview-stair-scale.png: single curved stair with glowing step nosings, oval ring balusters under a curved rail, column with a glowing band, and a mannequin by the base ring.
3. preview-closeup-light-channels.png: close view of the treads, nosing light strips, hairline block seams on the curved outer wall and the oval ring balusters.
QA: no floating parts, gaps at the bridge joints, clipping or inverted normals; form, seams, sheen and light all read.

## Known gaps vs the sheet
1. Treads and risers are necessarily right-angled (softened with a 15 mm bevel); everything else is curved.
2. The sheet's stair has big oval cut-outs in a solid curved body; here the body is solid and the ovals are free-standing ring balusters.
3. The second stair in the assembly shows its back (solid side) to the hero camera.
4. Bridge end caps were triangulated with Blender's default method; they are hidden against the stair faces, but check them in Unity.

## QC Condition C1 cleanup (2026-12-12, about 11:35–11:50 PM CT)
1. Problem (QC report /workspace/qc/reports/2026-12-12-crpg-section-b-3d-wesley.md): elder-stair-curved.glb had 965 degenerate triangles (area < 1e-9 m²) and 222 slivers (< 1e-6 m²) out of 6,508. The assembly demo had 1,930 of 15,044. Cause: the stair-mass side walls are ngons with collinear vertices (where step heights change), and the angle-limited bevel left zero-width faces and coincident vertices there.
2. Fix in build_elder_stair_and_bridge.py: new clean_bmesh(), run in finalize() on every piece after bevel and join. It merges by distance (1e-5 m), dissolves degenerate edges (< 0.2 mm), triangulates (beauty), then collapses the shortest edge of any triangle under 1e-6 m² until none is left. UVs are unwrapped after the cleanup and textures re-baked, so the maps match the new UVs. mesh_checks() and the export re-import now count degenerate and sliver triangles.
3. Triangles: stair 6,508 → 5,332 (verts 3,286 → 2,697). Bridge unchanged at 2,028. Assembly demo 15,044 → 12,692. Bounds, silhouette, light channels and bridge snap unchanged (re-import bridge y 0.493–2.007, z 1.7–3.43; stairs at the same bounds). Smallest triangle is now 1.44e-4 m² (stair) and 1.0e-4 m² (bridge). Renders were not redone, because the shape did not visibly change (only sub-0.2 mm edges were collapsed).
4. Re-import check (verify_c1_reimport.py → c1_reimport_verify.json): elder-stair-curved.glb/.fbx and elder-stair-and-bridge-assembly-demo.glb/.fbx all show 0 degenerate, 0 slivers, 0 non-manifold edges and 0 inward shells. The topology check welds positions first, because glTF splits vertices along UV seams. Each mesh has one UVMap, all in 0–1, 0 overlapping cells, and 3 embedded 1024 px maps.
5. Superseded exports, .blend files, report and script are in _old/pre-C1/.
