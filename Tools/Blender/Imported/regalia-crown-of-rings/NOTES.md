# Regalia: the Crown of Rings (Section B, Sheet 10). Blender kit, DRAFT

Scope: Elder

Personal CRPG concept work for Anthony Roy (approved via Wesley, 2026-12-12). Not City work, not canon.
Source: /workspace/crpg/concepts/elder-age/regalia-crown-of-rings-01.png and concept-art-prompts-2026-12-12.md §B.10.
Built 2026-12-12, about 10:55–11:30 PM CT, by Software Developer.

## Tools and rebuild
- Blender 4.2.5 LTS at /workspace/tools/blender (same install as ravenhold-wall-kit).
- Exports and bakes: `/workspace/tools/blender --background --factory-startup --python build_crown_of_rings.py -- --export`
- Preview renders: `... --python build_crown_of_rings.py -- --render --quick`. Add `--only=hero,scale,close` to pick renders. The final previews used `--quick` (24 samples plus OIDN denoise, 1280×720, 4 threads), because about 12 Blender jobs were sharing the box at the time. Drop `--quick` for 64 samples.
- Export check: `/workspace/tools/blender --background --factory-startup --python verify_exports.py -- <kit folder>` re-imports every .glb and .fbx and writes export_verify.json.
- build_report_export.json: counts, bounding boxes, UV check, signed-volume normal check, hierarchy, texture and export paths (from the export run). build_report.json is from the render run.

## Conventions (matched to ravenhold-wall-kit)
- 1 Blender unit = 1 m (Unity 1:1). Z is up in Blender; glTF and FBX are exported Y-up (FBX: FBX_SCALE_ALL, −Z forward, embedded textures).
- One clean UVMap per piece, from Smart UV Project plus pack islands. It sits fully inside 0–1, and the rasterised overlap check found 0% overlap.
- Normals: recalculated outward. A positive signed volume on every piece confirms it.
- Materials: render .blend uses procedural Principled BSDF (polished green-black Elder stone with coat, sheen and thin-film for the faint pearly sheen; hairline seams are a bump). Export: each piece is baked to 1024 px **BaseColor** (sRGB, baked through an emission pass so metals keep their colour), **Normal** (tangent space; carries the hairline seams and carved rings) and **Emission** where it glows. Each original material slot becomes one glTF-clean Principled material sharing those maps, with its own constant metallic and roughness values.
- Render-only items (mid-grey backdrop, 1.8 m human silhouette, grey pedestal) live only in the Layout_* collections and are never exported.
- Zero faces, letters or text. Curved forms use beveled lathes and tori, with no right-angle corners.

## Pieces (separate meshes)
| Object | Export | Verts | Tris | Size X×Y×Z (m) | Pivot |
|---|---|---|---|---|---|
| regalia_crown_of_rings | exports/regalia-crown-of-rings.glb/.fbx | 3,072 | 6,144 | 0.265 × 0.272 × 0.106 | centre of the lowest contact plane (sits flat on the plinth top) |
| regalia_crown_plinth | exports/regalia-crown-plinth.glb/.fbx | 4,146 | 8,272 | 0.477 × 0.477 × 0.234 | ground centre; resting surface at Z 0.232 |
| regalia_crown_of_rings_set (empty) | exports/regalia-crown-of-rings-set.glb/.fbx | | 14,416 | 0.477 × 0.477 × 0.339 | ground centre; children: plinth at (0,0,0), crown at (0,0,0.232) |

- Crown: 3 thin, flat, dull pale-metal bands (13 mm wide × 6 mm thick), each tilted 22° about a horizontal axis 60° apart, so they weave and interlock. Inner diameter is about 0.239 m. An adult head is roughly 0.18–0.19 m across (approximate, not measured), so the crown is slightly too large, as the brief asks. **No jewels, no points, no spikes.** Metallic 1, roughness 0.38.
- Plinth: stepped round dark green-black Elder stone with hairline radial and ring seams, an empty shallow hollow in the top, and cold blue-white light channels: a top ring, a collar ring and 4 half-ring arches on the sides (emission strength 7).
- Textures: exports/textures/T_regalia_crown_of_rings_{BaseColor,Normal}.png and T_regalia_crown_plinth_{BaseColor,Normal,Emission}.png (1024 px).
- UV: crown 9.7% coverage (thin ring strips pack poorly, but the texel density is still fine for a 0.27 m prop). Plinth 43.5%. 0% overlap on both.

## Renders (renders/)
1. preview-hero-3q.png: 3/4 high view of the crown on its plinth.
2. preview-scale-figure.png: the set on a render-only 0.85 m grey pedestal beside the 1.8 m silhouette.
3. preview-closeup-rings.png: close 3/4 view of the interlocked bands and the top light ring.

## Files
build_crown_of_rings.py, verify_exports.py, regalia-crown-of-rings.blend (procedural), regalia-crown-of-rings-baked-export.blend (baked state used for export), build_report_export.json, build_report.json, export_verify.json, build.log, build-export.log, exports/, renders/, _old/.

## Known gaps
- The sheet's plinth has a recessed dark arch "door" under each light arch. Here the arches are light channels only.
- The crown bands are slightly rounder in section than the sheet's flat ribbons.
- Not opened in Unity yet.

## QA log
1. Final renders (24 samples, quick, because the box was shared) were checked with Read: no clipping, no floating parts (the stone and crown each sink 0.5-2 mm into their bases), no inverted normals, readable silhouettes, and the glow reads.
