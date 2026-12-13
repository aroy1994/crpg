# Elder Reliquary Plinth – Blender kit (Section B, Sheet 9)

Scope: Elder

Personal CRPG concept work for Anthony Roy (approved via Wesley, 2026-12-12). Not City work. DRAFT for Quality Control review.
Built 2026-12-12, about 10:55 PM–11:35 PM CT by Software Developer, Blender 4.2.5 LTS (/workspace/tools/blender).
Conventions copied from /workspace/crpg/models/ravenhold-wall-kit/ (1 BU = 1 m, Z up in Blender, exported Y up; ortho preview cameras, mid-grey backdrop, 3 suns, Cycles CPU + OIDN, AgX).

Source concept: /workspace/crpg/concepts/elder-age/elder-reliquary-plinth-01.png (sheet reads chest-high; brief says waist-high, so built at 0.95 m per the concept NOTES fix).

## Rebuild
`cd /workspace/crpg/models/elder-reliquary-plinth && /workspace/tools/blender --background --factory-startup --python build_elder_reliquary_plinth.py -- --render --export`
(`--quick` = 16-sample renders; `--only=<name part>` renders only matching previews; no flags = rebuild + save .blend only. Renders use 4 threads.)

## Files
1. build_elder_reliquary_plinth.py – self-contained builder (shared Elder Age helpers + plinth builder, bake, export, re-import verify)
2. elder-reliquary-plinth.blend – procedural materials; elder-reliquary-plinth-baked-export.blend – baked single-material state used for export
3. build_report.json – counts, bounds, normals/UV checks, bake list, GLB/FBX re-import results
4. exports/elder-reliquary-plinth.glb / .fbx (textures embedded)
5. exports/textures/T_elder_reliquary_plinth_BaseColor.png, _Normal.png, _Emissive.png (1024 px)
6. renders/preview-hero.png, preview-front-scale-figure.png, preview-closeup-top-hollow.png (1600×900, 40 samples)

## Piece
| Piece | Verts | Tris | Bounds min → max (m) |
|---|---|---|---|
| elder_reliquary_plinth | 3,336 | 6,664 | (−0.66, −0.628, 0) → (0.66, 0.66, 0.952) |

1. Plinth body: 0.952 m tall, max diameter 0.66 m at the top lip, 0.60 m at the base, 0.40 m at the waist. Eight stacked stone rings in an hourglass (narrow waist), hairline V-grooves between rings, flared rounded top lip.
2. Top hollow: empty bowl, inner rim radius 0.238 m, floor at z 0.803 m (about 0.15 m deep). Nothing inside.
3. Broken light ring: flat cold blue-white emissive ring on the floor, radius 0.60–0.66 m, 13 mm high, one 36° gap facing −Y (front). It is part of the same mesh (2 shells), so the bounds include it.
4. Pivot: ground centre (0,0,0). Normals: 0 inward shells, 0 non-manifold edges. UV: one UVMap, all in 0–1, 0 overlapping cells (256 grid check), about 32% texture coverage.

## Materials
1. Render: very dark green-black stone (Principled, coat 0.35 + thin film 260 nm + faint sheen for the pearly look), low roughness, faint pale clouding. Light ring: emission (0.62, 0.82, 1.0) strength 6.
2. Export: one material, BaseColor + Normal + Emissive maps, roughness 0.28, emission strength 6 (glTF KHR_materials_emissive_strength). The coat/thin-film sheen is not baked, so Unity will look slightly less pearly. The normal map is flat for this piece (its seams are real geometry grooves).
3. Zero faces, letters or text. No right angles on the body (all lathe curves).

## Verification
1. GLB and FBX re-imported in an empty scene: 1 mesh, 6,664 tris, UVMap, same bounds, 3 embedded 1024 px images.
2. FBX has not been opened in Unity yet.

## Renders – alt text and QA (checked with Read)
1. preview-hero.png: high three-quarter view of a dark polished hourglass pedestal of stacked rings with an empty bowl on top, standing inside a glowing pale-blue broken ring on a mid-grey floor.
2. preview-front-scale-figure.png: front view beside the 1.8 m mannequin; the top is at the figure's waist/hip; the ring gap is visible at the front.
3. preview-closeup-top-hollow.png: top-down close view into the empty polished bowl with its rolled rim and the ring grooves below.
QA: no clipping, floating parts or inverted normals; form, ring grooves and sheen read clearly; light ring is bright (as on the sheet). Known gap: ring grooves are subtler than on the sheet.
