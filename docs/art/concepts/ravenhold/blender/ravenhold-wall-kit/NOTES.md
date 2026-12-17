Scope: Ravenhold

# Ravenhold wall kit: concept sheets for Claude Code (Blender)

Queue row D2 (Track D, Ravenhold). Made 2026-12-14 (box, Graphic Design). Personal CRPG work for Anthony Roy (approved via Wesley 2026-12-14 9:11 AM CT). Concept reference only: painted references for modelling, not models; draft, not canon. Nothing was copied to Assets.

Source concept: /workspace/crpg/concepts/ravenhold/ravenhold-wall-kit-01.png and /workspace/crpg/concepts/ravenhold/NOTES.md (that file has no Scope line; the line above is the one used in the Ravenhold model NOTES, /workspace/crpg/models/*/NOTES.md). Look: art-direction.md (Owlcat Pathfinder bar), dark slate stone, black iron, silver raven on black.

## Sheets (2048 x 2048 PNG)
| File | Contents |
|---|---|
| ravenhold-wall-kit-A-views.png | A1 wall segment high 3/4, A2 front, A3 end, A4 top (painted); A5 drawn cross-section, A6 drawn merlon pitch; A7 merlon and paving detail; A8 materials and palette with hexes |
| ravenhold-wall-kit-B-kit-pieces.png | B1 square corner tower, B2 wall stair, B3 parapet section, B4 buttress, B5 wall on rock outcrop; B6 kit breakdown table |
Rough dimensions on each sheet are in metres, drawn along the picture edges (red). Labels sit beside the pictures; there is no text on any object. Dimensions are estimated from the concept (the human silhouettes are 1.8 m) and rounded to the 2 m grid; tiles marked 'to build to' are the sizes to use. Source 1024 px generated views are in _src/ (box only), with compose.py, which builds the sheets.

## Grid and pivots (pending Unity confirmation)
- 1 unit = 1 m; 2 m grid. Wall segment 4 m long (two grid cells), 2.4 m thick on the centre line (outer face battered about 0.3 m, base about 2.7 m), 5.0 m to the paved walkway, merlons 0.6 m wide with 0.4 m gaps (pitch 1.0 m), 0.5 m thick and 1.0 m high on both edges, walkway about 1.4 m clear. Corner tower 4 x 4 m footprint, about 7 m high with a parapet. Wall stair 2 m wide, 5 m rise, about 8 m run. Buttress 1 m wide x 2 m deep x 5 m. All estimated from the concept (human 1.8 m); confirm in Unity.\n- Pivots: wall segment at base centre on the wall centre line, outer face toward -Y at rotation 0; corner tower at base centre; stair at the centre of its foot; parapet and buttress at base centre; wall-on-outcrop at footprint centre. Segments snap end to end on the 2 m grid.\n- The painted wall-front shows a denser merlon row than A6; build to A6.

## Materials and colours
Painterly hand-painted look: soft value shifts, edge wear, darker crevices, no outlines, no plastic shine. Hexes are sampled (median of matching pixels) from the painted views in _src/ and are approximate; they also appear on the palette tile of the sheet.
| Material | Hex |
|---|---|
| Slate-stone masonry | #3D3D3C |
| Dressed cap stone, lighter | #585653 |
| Walkway paving | #4C4D50 |
| Rock outcrop | #353531 |
| Turf, moss and lichen at base | #312E22 |

## Triangle budget (proposed per piece; Ravenhold classes are not in PLAN.md section 4, so these are proposals)
- Wall straight 4 m 1.2-2k; corner tower 2-3k; wall stair 1-1.8k; parapet 2 m 0.2-0.4k; buttress 0.4-0.8k; wall on outcrop 2-3.5k.
- LOD1 (about 50 percent) for any piece over 2k.

## LODs and colliders (build both; owner-approved Track D fix)
Build LODs and simple colliders for every piece. Rough guide (adjust to the proposed budgets above):
- LOD0: full detail within the budget, used up close.
- LOD1: about 50 percent of LOD0 tris; bevels and small trim removed or baked into the normal map; same silhouette and UVs.
- LOD2: about 15-25 percent of LOD0 tris (often 100-500 tris); silhouette only, big forms, no small parts; for far camera distances.
Name them <piece>_LOD0 / _LOD1 / _LOD2 in one LOD group. Colliders are separate, very low-poly meshes (box or convex hull, never the render mesh): name them <piece>_col, keep each under about 50 tris per convex part, and do not give clutter or thin decor a collider.
| Piece | Collider |
|---|---|
| Wall straight 4 m | box 4 x 2.4 x 5 (walkable top); merlons: one long thin box along each edge 4 x 0.5 x 1 |
| Corner tower | box 4 x 4 x 7, with the top as a walkable box plus four edge boxes for the parapet |
| Wall stair | convex hull of the sloped solid (ramp collider) plus a thin box per parapet wall |
| Parapet 2 m | one box 2 x 0.5 x 1 |
| Buttress | one tapered convex hull or box 1 x 2 x 5 |
| Wall on outcrop | one convex hull for the rock plus the wall box 4 x 2.4 x 2.5 on top |

## Guardrails (12/14)
- Fictional faction crests are OK. The Blackwood raven must read as a raven: heavy straight beak, shaggy throat, wedge tail (see the crest callout in the gatehouse set, tile A8, and /workspace/crpg/blender-concepts/ravenhold-gatehouse/_src/crest-sq-2.jpg).
- No text on objects. No glow, no emissive: candles, hearths and lamps are unlit; any flame is a separate Unity light.
- W17: no concentric rings, no seamless dark stone (stone is coursed or rough, with joints, lichen and value shifts), no blue-white light, no violet or purple, no gore. Teen rating.
- Never write to C:\Users\antho\CRPG\Assets; Unity is never opened by this work.
- No torches, fires or lamps in any view (a torch in an early painted outcrop view was removed and regenerated).

## Notes for the modeller
- Painted views are for look and construction; build to the drawn tiles A5, A6 and the grid above.
- Stone is coursed rough slate masonry with a lighter dressed cap, joints, moss and lichen; never seamless dark stone.
- The concept corner tower is square-ish (not round) and the single human on the walkway shows the scale.
