# Regalia: the Hand of Ash and the Shadow-Glass (Section B, Sheet 12). Blender kit, DRAFT

Scope: Elder

Personal CRPG concept work for Anthony Roy (approved via Wesley, 2026-12-12). Not City work, not canon.
Source: /workspace/crpg/concepts/elder-age/regalia-hand-of-ash-and-shadow-glass-01.png and concept-art-prompts-2026-12-12.md §B.12.
Built 2026-12-12, about 10:55–11:30 PM CT, by Software Developer.

## Tools and rebuild
- Blender 4.2.5 LTS at /workspace/tools/blender (same install as ravenhold-wall-kit).
- Exports and bakes: `/workspace/tools/blender --background --factory-startup --python build_hand_and_shadow_glass.py -- --export`
- Preview renders: `... --python build_hand_and_shadow_glass.py -- --render --quick`. Add `--only=hero,scale,close` to pick renders. The final previews used `--quick` (24 samples plus OIDN denoise, 1280×720, 4 threads), because about 12 Blender jobs were sharing the box at the time. Drop `--quick` for 64 samples.
- Export check: `/workspace/tools/blender --background --factory-startup --python verify_exports.py -- <kit folder>` re-imports every .glb and .fbx and writes export_verify.json.
- build_report_export.json: counts, bounding boxes, UV check, signed-volume normal check, hierarchy, texture and export paths (from the export run). build_report.json is from the render run.

## Conventions (matched to ravenhold-wall-kit)
- 1 Blender unit = 1 m (Unity 1:1). Z is up in Blender; glTF and FBX are exported Y-up (FBX: FBX_SCALE_ALL, −Z forward, embedded textures).
- One clean UVMap per piece, from Smart UV Project plus pack islands. It sits fully inside 0–1, and the rasterised overlap check found 0% overlap.
- Normals: recalculated outward. A positive signed volume on every piece confirms it.
- Materials: render .blend uses procedural Principled BSDF (polished green-black Elder stone with coat, sheen and thin-film for the faint pearly sheen; hairline seams are a bump). Export: each piece is baked to 1024 px **BaseColor** (sRGB, baked through an emission pass so metals keep their colour), **Normal** (tangent space; carries the hairline seams and carved rings) and **Emission** where it glows. Each original material slot becomes one glTF-clean Principled material sharing those maps, with its own constant metallic and roughness values.
- Render-only items (mid-grey backdrop, 1.8 m human silhouette, grey pedestal) live only in the Layout_* collections and are never exported.
- Zero faces, letters or text. Curved forms use beveled lathes and tori, with no right-angle corners.

## Two separate objects and two separate exports
| Object | Export | Verts | Tris | Size X×Y×Z (m) | Pivot |
|---|---|---|---|---|---|
| regalia_hand_of_ash_reliquary | exports/regalia-hand-of-ash-reliquary.glb/.fbx | 3,882 | 7,704 | 0.177 × 0.177 × 0.339 | ground centre of the round foot; palm faces −Y |
| regalia_shadow_glass_mirror | exports/regalia-shadow-glass-mirror.glb/.fbx | 2,212 | 4,416 | 0.600 × 0.311 × 0.836 | ground centre of the stand; glass faces −Y |

- Hand of Ash: a pale-metal open hand raised palm-forward on a round turned foot, with a ring-shaped window in the palm holding grey ash. Later, cruder gold work wraps the wrist (4 uneven tilted bands) and runs as one strap up to the window. Materials: pale metal (metallic 1, roughness 0.30), crude gold (metallic 1, roughness 0.32, hammered bump) and ash (roughness 0.95). Maps: T_regalia_hand_of_ash_reliquary_{BaseColor,Normal}.png.
- Shadow-Glass: a round black-glass mirror (0.49 m glass, 0.60 m pale ring frame) on a dark green-black Elder stone stand with hairline seams. Glass slot: very dark, metallic 1, roughness 0.05. Maps: T_regalia_shadow_glass_mirror_{BaseColor,Normal}.png.
- Neither object has light channels, so neither has an emission map, as on the sheet.
- "Reflects a room slightly different from the one it is in": this is not modelled. In Unity, use a planar reflection or render texture from an offset camera, or a custom reflection probe of a variant room, on the glass material slot.
- UV: hand 51.9% coverage, mirror 50.3%. 0% overlap on both.

## Renders (renders/)
1. preview-hero-3q.png: both objects side by side, 3/4 view.
2. preview-scale-figure.png: the hand on a render-only 0.9 m pedestal and the mirror on the floor, beside the 1.8 m silhouette.
3. preview-closeup-hand-window.png: close view of the palm window, ash and gold bands.

## Known gaps
- The fingers are simple capsules with no knuckle detail. The engraved lines on the sheet's fingers are not modelled.
- The tiny 4-point star motif on the mirror frame is omitted, so nothing reads as a point.
- Not opened in Unity yet.

## QA log
1. Round 1 (old renders are in _old/render-round1): the ash window read as a metal disc and the fingers were thin. The ash disc was moved forward and darkened, and the fingers were thickened. Round 2 is final. It was checked with Read: no floating parts, no inverted normals, silhouettes are readable, and the glass reads as a black mirror.
