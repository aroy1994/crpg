Scope: Ravenhold

# Raven tower top: concept sheets for Claude Code (Blender)

Queue row D3 (Track D, Ravenhold). Made 2026-12-14 (box, Graphic Design). Personal CRPG work for Anthony Roy (approved via Wesley 2026-12-14 9:11 AM CT). Concept reference only: painted references for modelling, not models; draft, not canon. Nothing was copied to Assets.

Source concept: /workspace/crpg/concepts/ravenhold/raven-tower-top-01.png and /workspace/crpg/concepts/ravenhold/NOTES.md (that file has no Scope line; the line above is the one used in the Ravenhold model NOTES, /workspace/crpg/models/*/NOTES.md). Look: art-direction.md (Owlcat Pathfinder bar), dark slate stone, black iron, silver raven on black.

## Sheets (2048 x 2048 PNG)
| File | Contents |
|---|---|
| raven-tower-top-A-views.png | A1 high 3/4, A2 front, A3 side with ladder frame, A4 from above (painted); A5 drawn front elevation, A6 drawn plan with 8 ledges; A7 materials and palette with hexes |
| raven-tower-top-B-kit-pieces.png | B1 roof cone, B2 timber gallery ring, B3 perch ledge, B4 ladder frame, B5-B7 raven side, front and back; B8 kit breakdown table |
Rough dimensions on each sheet are in metres, drawn along the picture edges (red). Labels sit beside the pictures; there is no text on any object. Dimensions are estimated from the concept (the human silhouettes are 1.8 m) and rounded to the 2 m grid; tiles marked 'to build to' are the sizes to use. Source 1024 px generated views are in _src/ (box only), with compose.py, which builds the sheets.

## Grid and pivots (pending Unity confirmation)
- 1 unit = 1 m; 2 m grid. Stone drum 4.0 m diameter x 3.0 m (battered slightly at the base), timber gallery ring 1.2 m tall (8 oak posts), roof cone 4.4 m at the eaves x 3.0 m, total about 7.2 m; eight perch ledges, 1.2 m wide x 0.6 m deep, 0.6 m deep (projecting 0.6 m from the drum) on two diagonal braces, spaced 45 degrees apart at about 2.0 m high on the drum. Raven about 0.6 m long. Estimated from the concept (human 1.8 m); confirm in Unity.\n- Pivots: drum, gallery ring and roof at the tower axis (base centre of each part, Z=0 for its own part); perch ledge at the centre of its back plate; ladder at base centre; raven at the centre between its feet.\n- Roof, gallery and drum are separate meshes so Unity can fade the roof for the high camera. The tower top sits on top of a taller tower or on the wall kit's corner tower; it is not a free-standing building.

## Materials and colours
Painterly hand-painted look: soft value shifts, edge wear, darker crevices, no outlines, no plastic shine. Hexes are sampled (median of matching pixels) from the painted views in _src/ and are approximate; they also appear on the palette tile of the sheet.
| Material | Hex |
|---|---|
| Grey coursed stone | #393633 |
| Slate roof | #3B3935 |
| Weathered oak (perches, posts) | #3C342B |
| Iron straps | #1F1B15 |
| Raven plumage (black, no blue or purple sheen) | #232224 |
| Lichen at stone base | #201F17 |

## Triangle budget (proposed per piece; Ravenhold classes are not in PLAN.md section 4, so these are proposals)
- Stone drum 1-1.8k; timber gallery ring 0.6-1k; roof cone 0.6-1k; perch ledge 0.1-0.25k; ladder frame 0.15-0.3k; raven 0.6-1.2k (instanced; several ravens share one mesh).
- LOD1 (about 50 percent) for any piece over 2k.

## LODs and colliders (build both; owner-approved Track D fix)
Build LODs and simple colliders for every piece. Rough guide (adjust to the proposed budgets above):
- LOD0: full detail within the budget, used up close.
- LOD1: about 50 percent of LOD0 tris; bevels and small trim removed or baked into the normal map; same silhouette and UVs.
- LOD2: about 15-25 percent of LOD0 tris (often 100-500 tris); silhouette only, big forms, no small parts; for far camera distances.
Name them <piece>_LOD0 / _LOD1 / _LOD2 in one LOD group. Colliders are separate, very low-poly meshes (box or convex hull, never the render mesh): name them <piece>_col, keep each under about 50 tris per convex part, and do not give clutter or thin decor a collider.
| Piece | Collider |
|---|---|
| Stone drum | one cylinder or 8-sided convex hull 4.0 dia x 3.0 |
| Timber gallery ring | none, or four thin boxes if the gallery is walkable |
| Roof cone | none (decor); optional cone hull for fade tests |
| Perch ledge | none (decor, the ravens do not collide) |
| Ladder frame | one thin box 0.8 x 0.2 x 4.0 (climb trigger separate) |
| Raven | none; a sphere trigger of 0.4 m if it must be clickable |

## Guardrails (12/14)
- Fictional faction crests are OK. The Blackwood raven must read as a raven: heavy straight beak, shaggy throat, wedge tail (see the crest callout in the gatehouse set, tile A8, and /workspace/crpg/blender-concepts/ravenhold-gatehouse/_src/crest-sq-2.jpg).
- No text on objects. No glow, no emissive: candles, hearths and lamps are unlit; any flame is a separate Unity light.
- W17: no concentric rings, no seamless dark stone (stone is coursed or rough, with joints, lichen and value shifts), no blue-white light, no violet or purple, no gore. Teen rating.
- Never write to C:\Users\antho\CRPG\Assets; Unity is never opened by this work.
- Ravens must read as ravens: heavy straight beak, shaggy throat feathers, wedge-shaped tail. Plumage is black with no blue or purple sheen. The crest version for banners is in /workspace/crpg/blender-concepts/ravenhold-gatehouse/ (tile A8).

## Notes for the modeller
- Painted views are for look and construction; build to the drawn tiles and the grid above.
- The painted tower in A1-A4 shows a battered drum with several ledges; build exactly 8 ledges.
- No flames, torches or glow.
