# Regalia: the Voice-Stone (Section B, Sheet 11). Blender kit, DRAFT

Scope: Elder

Personal CRPG concept work for Anthony Roy (approved via Wesley, 2026-12-12). Not City work, not canon.
Source: /workspace/crpg/concepts/elder-age/regalia-voice-stone-01.png and concept-art-prompts-2026-12-12.md §B.11.
Built 2026-12-12, about 10:55–11:30 PM CT, by Software Developer.

## Tools and rebuild
- Blender 4.2.5 LTS at /workspace/tools/blender (same install as ravenhold-wall-kit).
- Exports and bakes: `/workspace/tools/blender --background --factory-startup --python build_voice_stone.py -- --export`
- Preview renders: `... --python build_voice_stone.py -- --render --quick`. Add `--only=hero,scale,close` to pick renders. The final previews used `--quick` (24 samples plus OIDN denoise, 1280×720, 4 threads), because about 12 Blender jobs were sharing the box at the time. Drop `--quick` for 64 samples.
- Export check: `/workspace/tools/blender --background --factory-startup --python verify_exports.py -- <kit folder>` re-imports every .glb and .fbx and writes export_verify.json.
- build_report_export.json: counts, bounding boxes, UV check, signed-volume normal check, hierarchy, texture and export paths (from the export run). build_report.json is from the render run.

## Conventions (matched to ravenhold-wall-kit)
- 1 Blender unit = 1 m (Unity 1:1). Z is up in Blender; glTF and FBX are exported Y-up (FBX: FBX_SCALE_ALL, −Z forward, embedded textures).
- One clean UVMap per piece, from Smart UV Project plus pack islands. It sits fully inside 0–1, and the rasterised overlap check found 0% overlap.
- Normals: recalculated outward. A positive signed volume on every piece confirms it.
- Materials: render .blend uses procedural Principled BSDF (polished green-black Elder stone with coat, sheen and thin-film for the faint pearly sheen; hairline seams are a bump). Export: each piece is baked to 1024 px **BaseColor** (sRGB, baked through an emission pass so metals keep their colour), **Normal** (tangent space; carries the hairline seams and carved rings) and **Emission** where it glows. Each original material slot becomes one glTF-clean Principled material sharing those maps, with its own constant metallic and roughness values.
- Render-only items (mid-grey backdrop, 1.8 m human silhouette, grey pedestal) live only in the Layout_* collections and are never exported.
- Zero faces, letters or text. Curved forms use beveled lathes and tori, with no right-angle corners.

## Pieces
| Object | Export | Verts | Tris | Size X×Y×Z (m) | Pivot |
|---|---|---|---|---|---|
| regalia_voice_stone | exports/regalia-voice-stone.glb/.fbx | 1,298 | 2,592 | 0.131 × 0.100 × 0.180 | bottom contact point (ground centre) |
| regalia_voice_stone_slab | exports/regalia-voice-stone-slab.glb/.fbx | 642 | 1,280 | 0.331 × 0.331 × 0.030 | ground centre; top at Z 0.030 |
| regalia_voice_stone_set (empty) | exports/regalia-voice-stone-set.glb/.fbx | | 3,872 | 0.331 × 0.331 × 0.208 | ground centre; stone at (0,0,0.028), sunk 2 mm into the slab so it does not float |

- Stone: a smooth, dark, egg-shaped stone (narrower top, fuller base) about the size of two fists (0.18 m long; two adult fists are roughly 0.17–0.19 m, approximate). Long axis upright, as on the sheet. Fine concentric elliptical carved rings sit on both broad faces (−Y front and +Y back), baked into the normal map.
- **Violet appears only here:** a faint inner glow (soft core plus glow in the carved grooves, fading outward), emission strength 0.9. Map: T_regalia_voice_stone_Emission.png.
- Slab: cold, dark grey resting slab with a ring groove and hairline cracks. No violet and no light. It is optional; the stone exports on its own.
- Textures: exports/textures/T_regalia_voice_stone_{BaseColor,Normal,Emission}.png and T_regalia_voice_stone_slab_{BaseColor,Normal}.png (1024 px).
- UV: stone 59.1% coverage, slab 60.5%. 0% overlap on both.

## Renders (renders/)
1. preview-hero-3q.png: 3/4 view of the stone upright on its slab.
2. preview-scale-figure.png: the set on a render-only 0.85 m pedestal beside the 1.8 m silhouette.
3. preview-closeup-rings-glow.png: front close-up of the concentric rings and the violet glow.

## Known gaps
- In Unity, keep emission intensity low (about 0.9) so the glow stays faint. Bloom will brighten it.
- The "cold northern burial chamber" setting is not modelled; only the slab is included.

## QA log
1. Final renders (24 samples, quick, because the box was shared) were checked with Read: no clipping, no floating parts (the stone and crown each sink 0.5-2 mm into their bases), no inverted normals, readable silhouettes, and the glow reads.
