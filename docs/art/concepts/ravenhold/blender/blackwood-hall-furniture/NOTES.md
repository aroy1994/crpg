Scope: Ravenhold

# Blackwood hall furniture: concept sheets for Claude Code (Blender)

Queue row D4 (Track D, Ravenhold). Made 2026-12-14 (box, Graphic Design). Personal CRPG work for Anthony Roy (approved via Wesley 2026-12-14 9:11 AM CT). Concept reference only: painted references for modelling, not models; draft, not canon. Nothing was copied to Assets.

Source concept: /workspace/crpg/concepts/ravenhold/blackwood-hall-furniture-01.png and /workspace/crpg/concepts/ravenhold/NOTES.md (that file has no Scope line; the line above is the one used in the Ravenhold model NOTES, /workspace/crpg/models/*/NOTES.md). Look: art-direction.md (Owlcat Pathfinder bar), dark slate stone, black iron, silver raven on black.

## Sheets (2048 x 2048 PNG)
| File | Contents |
|---|---|
| blackwood-hall-furniture-A-views.png | A1-A2 hall table 3/4 and side; A3-A5 high-backed chair 3/4, front, side; A6-A7 stone hearth 3/4 and front; A8 drawn elevations at one scale; A9 materials and palette with hexes |
| blackwood-hall-furniture-B-kit-pieces.png | B1 iron candle stand (unlit), B2 round wine table with jug and cups, B3 black banner with silver raven, B4 raven crest callout, B5 hearth detail, B6 layout on the 2 m grid, B7 kit breakdown table |
Rough dimensions on each sheet are in metres, drawn along the picture edges (red). Labels sit beside the pictures; there is no text on any object. Dimensions are estimated from the concept (the human silhouettes are 1.8 m) and rounded to the 2 m grid; tiles marked 'to build to' are the sizes to use. Source 1024 px generated views are in _src/ (box only), with compose.py, which builds the sheets.

## Grid and pivots (pending Unity confirmation)
- 1 unit = 1 m; 2 m grid. Hall table 2.4 x 1.0 x 0.8 m (top 0.1 m thick); chair 0.55 x 0.55 x 1.4 m, seat 0.5 m; candle stand about 0.5 m across the feet x 1.6 m; round wine table 0.7 m dia x 0.7 m; banner cloth 0.9 x 2.2 m on a pole with a 1.1 m cross rod; stone hearth 2.0 x 0.9 x 1.3 m with a 1.0 x 0.8 m arched opening. All estimated from the concept (human 1.8 m); confirm in Unity.\n- Pivots: table, chair, stand and wine table at floor centre; banner at pole base; hearth at floor level, back centre, so it sits flush to a wall (open side faces -Y).\n- Jug and cups are separate small meshes on the wine table so they can be dropped for a low-detail version.

## Materials and colours
Painterly hand-painted look: soft value shifts, edge wear, darker crevices, no outlines, no plastic shine. Hexes are sampled (median of matching pixels) from the painted views in _src/ and are approximate; they also appear on the palette tile of the sheet.
| Material | Hex |
|---|---|
| Dark stained oak | #4C4032 |
| Black iron straps and stand | #27221B |
| Hearth stone, grey | #3D3831 |
| Pewter jug and cups | #5E5C5A |
| Banner cloth, black | #1D1C1C |
| Candle tallow (unlit) | #B19D85 |

## Triangle budget (proposed per piece; Ravenhold classes are not in PLAN.md section 4, so these are proposals)
- Hall table 0.6-1k; chair 0.5-0.9k; candle stand 0.3-0.6k; wine table with jug and 2 cups 0.4-0.8k; banner on pole 0.2-0.4k (crest as a texture, not geometry); stone hearth 0.8-1.5k.
- LOD1 (about 50 percent) for any piece over 2k.

## LODs and colliders (build both; owner-approved Track D fix)
Build LODs and simple colliders for every piece. Rough guide (adjust to the proposed budgets above):
- LOD0: full detail within the budget, used up close.
- LOD1: about 50 percent of LOD0 tris; bevels and small trim removed or baked into the normal map; same silhouette and UVs.
- LOD2: about 15-25 percent of LOD0 tris (often 100-500 tris); silhouette only, big forms, no small parts; for far camera distances.
Name them <piece>_LOD0 / _LOD1 / _LOD2 in one LOD group. Colliders are separate, very low-poly meshes (box or convex hull, never the render mesh): name them <piece>_col, keep each under about 50 tris per convex part, and do not give clutter or thin decor a collider.
| Piece | Collider |
|---|---|
| Hall table | one box 2.4 x 1.0 x 0.8 |
| High-backed chair | one box 0.55 x 0.55 x 0.5 (seat) plus one thin box for the back, or a single box 0.55 x 0.55 x 1.4 |
| Candle stand | one cylinder or box 0.3 x 0.3 x 1.6 |
| Wine table | one cylinder 0.7 dia x 0.7; jug and cups none |
| Banner on pole | none for cloth; one thin box on the pole base if it stands free |
| Stone hearth | one box 2.0 x 0.9 x 1.3 (fill the opening, or two side boxes and a lintel if actors walk in) |

## Guardrails (12/14)
- Fictional faction crests are OK. The Blackwood raven must read as a raven: heavy straight beak, shaggy throat, wedge tail (see the crest callout in the gatehouse set, tile A8, and /workspace/crpg/blender-concepts/ravenhold-gatehouse/_src/crest-sq-2.jpg).
- No text on objects. No glow, no emissive: candles, hearths and lamps are unlit; any flame is a separate Unity light.
- W17: no concentric rings, no seamless dark stone (stone is coursed or rough, with joints, lichen and value shifts), no blue-white light, no violet or purple, no gore. Teen rating.
- Never write to C:\Users\antho\CRPG\Assets; Unity is never opened by this work.
- The Blackwood raven on the banner reads as a raven: heavy straight beak, shaggy throat, wedge tail. Reference crest is tile B4 and /workspace/crpg/blender-concepts/ravenhold-gatehouse/_src/crest-sq-2.jpg. Fictional faction crest only.
- The candle stand and hearth are unlit: no flame, no glow or emissive. Fire and light come later from Unity effects, not from these models.
- No text on any object.

## Notes for the modeller
- Painted views are for look; build to the drawn elevations and the grid.
- The table's end view is the same as its side on the painted sheet; the table is 1.0 m wide, so build to the numbers.
- Iron straps are small separate shapes or a texture; the same iron material is used on all pieces.
