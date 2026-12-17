Scope: Ravenhold

# Moor farmstead: concept sheets for Claude Code (Blender)

Queue row D5 (Track D, Ravenhold). Made 2026-12-14 (box, Graphic Design). Personal CRPG work for Anthony Roy (approved via Wesley 2026-12-14 9:11 AM CT). Concept reference only: painted references for modelling, not models; draft, not canon. Nothing was copied to Assets.

Source concept: /workspace/crpg/concepts/ravenhold/moor-farmstead-01.png and /workspace/crpg/concepts/ravenhold/NOTES.md (that file has no Scope line; the line above is the one used in the Ravenhold model NOTES, /workspace/crpg/models/*/NOTES.md). Look: art-direction.md (Owlcat Pathfinder bar), dark slate stone, black iron, silver raven on black.

## Sheets (2048 x 2048 PNG)
| File | Contents |
|---|---|
| moor-farmstead-A-views.png | A1 longhouse high 3/4, A2 gable end, A3 long side, A4 roof from above; A5 drawn elevations; A6 wall and door detail; A7 slate roof and ridge detail; A8 materials and palette with hexes |
| moor-farmstead-B-kit-pieces.png | B1 dry-stone sheepfold, B2 peat stack, B3 wind-bent thorn tree, B4 drawn elevations, B5 site plan on the 2 m grid, B6 drawn sheepfold plan, B7 dry-stone wall detail, B8 kit breakdown table |
Rough dimensions on each sheet are in metres, drawn along the picture edges (red). Labels sit beside the pictures; there is no text on any object. Dimensions are estimated from the concept (the human silhouettes are 1.8 m) and rounded to the 2 m grid; tiles marked 'to build to' are the sizes to use. Source 1024 px generated views are in _src/ (box only), with compose.py, which builds the sheets.

## Grid and pivots (pending Unity confirmation)
- 1 unit = 1 m; 2 m grid. Longhouse 9.0 x 5.0 m, walls 2.4 m, ridge 4.0 m (slate roof 9.4 x 5.4 m with 0.2 m overhang, pitch about 33 degrees); door 0.8 x 1.6 m in a gable end; two windows 0.3 x 0.3 m at 1.4 m in the long wall. Sheepfold about 6.0 x 4.6 m, wall 0.5 m thick x 1.0 m high, 1.2 m gap, heart-shaped as painted. Peat stack 2.0 m dia x 1.4 m. Thorn tree 5.0 m tall, 3.0 m crown, trunk 0.3 m. All estimated from the concept (human 1.8 m); confirm in Unity.\n- Pivots: longhouse at the footprint centre on the ground; roof is a separate mesh with its pivot at the ridge centre so it can be hidden or faded; fold at footprint centre; peat stack and tree at base centre.\n- The painted moorgrass patch under each object is presentation only; an optional 16 x 11 m ground patch is in the breakdown.

## Materials and colours
Painterly hand-painted look: soft value shifts, edge wear, darker crevices, no outlines, no plastic shine. Hexes are sampled (median of matching pixels) from the painted views in _src/ and are approximate; they also appear on the palette tile of the sheet.
| Material | Hex |
|---|---|
| Grey fieldstone walls | #51483D |
| Dark slate roof | #403F3E |
| Moorgrass, olive | #312C1B |
| Peat, rust-brown | #3F2E1F |
| Thorn bark, dark brown | #362C1E |
| Door timber | #383125 |

## Triangle budget (proposed per piece; Ravenhold classes are not in PLAN.md section 4, so these are proposals)
- Longhouse shell 1.2-2.2k; slate roof 0.6-1.2k; sheepfold wall 0.8-1.6k; peat stack 0.2-0.4k; thorn tree 0.8-1.5k (leaves as alpha cards); optional ground patch 0.1-0.3k.
- LOD1 (about 50 percent) for any piece over 2k.

## LODs and colliders (build both; owner-approved Track D fix)
Build LODs and simple colliders for every piece. Rough guide (adjust to the proposed budgets above):
- LOD0: full detail within the budget, used up close.
- LOD1: about 50 percent of LOD0 tris; bevels and small trim removed or baked into the normal map; same silhouette and UVs.
- LOD2: about 15-25 percent of LOD0 tris (often 100-500 tris); silhouette only, big forms, no small parts; for far camera distances.
Name them <piece>_LOD0 / _LOD1 / _LOD2 in one LOD group. Colliders are separate, very low-poly meshes (box or convex hull, never the render mesh): name them <piece>_col, keep each under about 50 tris per convex part, and do not give clutter or thin decor a collider.
| Piece | Collider |
|---|---|
| Longhouse shell | one box 9.0 x 5.0 x 2.4 (door is not enterable unless the interior is built) |
| Slate roof | none; or one box on top for a high camera |
| Sheepfold wall | three or four boxes along the wall, leaving the 1.2 m gap open |
| Peat stack | one cylinder 2.0 dia x 1.4 |
| Thorn tree | one thin cylinder 0.4 dia x 5.0 on the trunk only; the crown has none |
| Ground patch | none |

## Guardrails (12/14)
- Fictional faction crests are OK. The Blackwood raven must read as a raven: heavy straight beak, shaggy throat, wedge tail (see the crest callout in the gatehouse set, tile A8, and /workspace/crpg/blender-concepts/ravenhold-gatehouse/_src/crest-sq-2.jpg).
- No text on objects. No glow, no emissive: candles, hearths and lamps are unlit; any flame is a separate Unity light.
- W17: no concentric rings, no seamless dark stone (stone is coursed or rough, with joints, lichen and value shifts), no blue-white light, no violet or purple, no gore. Teen rating.
- Never write to C:\Users\antho\CRPG\Assets; Unity is never opened by this work.
- No fire, smoke or glow; the longhouse has no lit windows.
- No people and no text on the models; the human silhouettes in the concept are scale marks only.
- Palette is grey stone, dark slate, olive moorgrass and rust peat; no purple or heather tint.

## Notes for the modeller
- Painted views are for look; build to the drawn elevations and the grid.
- The concept shows the fold as a heart shape; the entrance gap is the notch at the top.
- The concept's iso, gable and side views are close but not exactly the same scale; the numbers above win.
