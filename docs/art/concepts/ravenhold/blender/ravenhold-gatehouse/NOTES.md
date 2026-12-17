Scope: Ravenhold

# Ravenhold gatehouse: concept sheets for Claude Code (Blender)

Queue row D1 (Track D, Ravenhold). Made 2026-12-14 (box, Graphic Design). Personal CRPG work for Anthony Roy (approved via Wesley 2026-12-14 9:11 AM CT). Concept reference only: painted references for modelling, not models; draft, not canon. Nothing was copied to Assets.

Source concept: /workspace/crpg/concepts/ravenhold/ravenhold-gatehouse-01.png and /workspace/crpg/concepts/ravenhold/NOTES.md (that file has no Scope line; the line above is the one used in the Ravenhold model NOTES, /workspace/crpg/models/*/NOTES.md). Look: art-direction.md (Owlcat Pathfinder bar), dark slate stone, black iron, silver raven on black.

## Sheets (2048 x 2048 PNG)
| File | Contents |
|---|---|
| ravenhold-gatehouse-A-views.png | A1 high 3/4, A2 front, A3 side, A4 roofs from above (painted); A5 drawn front elevation, A6 drawn roof plan; A7 masonry and arrow-slit detail; A8 Blackwood raven crest callout |
| ravenhold-gatehouse-B-kit-pieces.png | B1 tower body, B2 tower roof, B3 gate block, B4 portcullis, B5 banner with raven, B6 crag base; B7 kit breakdown table; B8 materials and palette with hexes |
Rough dimensions on each sheet are in metres, drawn along the picture edges (red). Labels sit beside the pictures; there is no text on any object. Dimensions are estimated from the concept (the human silhouettes are 1.8 m) and rounded to the 2 m grid; tiles marked 'to build to' are the sizes to use. Source 1024 px generated views are in _src/ (box only), with compose.py, which builds the sheets.

## Grid and pivots (pending Unity confirmation)
- 1 unit = 1 m; 2 m grid. Tower 4.0 m diameter x 6.0 m (to the flat top), roof cone 4.4 m x 3.0 m; gate block 4.0 m wide x 4.0 m deep, 6.0 m to the eaves, about 7.6 m to the ridge; gate opening 2.0 x 3.0 m; whole gatehouse 12 m wide, about 9 m to the cone tips. Estimated from the concept (human silhouette 1.8 m); confirm in Unity.\n- Pivots (match the earlier Ravenhold models, /workspace/crpg/models/ravenhold-gatehouse/NOTES.md): tower at base centre, Z=0; gate block at footprint centre, Z=0, gate faces -Y; portcullis at bottom-centre (raises along +Z, slides in a 0.2 m groove cut 0.55-0.75 m behind the gate face); banner at the top of its rod, hangs from the gate-block iron bracket, front faces -Y; crag at footprint centre.\n- Roofs are separate meshes from tower bodies so Unity can fade them for the high camera.

## Materials and colours
Painterly hand-painted look: soft value shifts, edge wear, darker crevices, no outlines, no plastic shine. Hexes are sampled (median of matching pixels) from the painted views in _src/ and are approximate; they also appear on the palette tile of the sheet.
| Material | Hex |
|---|---|
| Dark slate stone, walls | #3E3A34 |
| Slate roof shingles | #383636 |
| Black iron (portcullis) | #3B342F |
| Crag rock, brown-grey | #473C2D |
| Moss and lichen | #312F1F |
| Banner black | #1B1B1B |

## Triangle budget (proposed per piece; Ravenhold classes are not in PLAN.md section 4, so these are proposals)
- Tower body 1.5-2.5k; tower roof 0.6-1k; gate block with roof 1.5-2.5k; portcullis 0.3-0.6k; banner 0.15-0.3k; crag base 1.5-3k. Assembled gatehouse under about 12k.
- LOD1 (about 50 percent) for any piece over 2k.

## LODs and colliders (build both; owner-approved Track D fix)
Build LODs and simple colliders for every piece. Rough guide (adjust to the proposed budgets above):
- LOD0: full detail within the budget, used up close.
- LOD1: about 50 percent of LOD0 tris; bevels and small trim removed or baked into the normal map; same silhouette and UVs.
- LOD2: about 15-25 percent of LOD0 tris (often 100-500 tris); silhouette only, big forms, no small parts; for far camera distances.
Name them <piece>_LOD0 / _LOD1 / _LOD2 in one LOD group. Colliders are separate, very low-poly meshes (box or convex hull, never the render mesh): name them <piece>_col, keep each under about 50 tris per convex part, and do not give clutter or thin decor a collider.
| Piece | Collider |
|---|---|
| Tower body | one cylinder or 8-sided convex hull, 4.0 dia x 6.0 |
| Tower roof | none (not walkable); optional cone hull for camera fade tests only |
| Gate block | box 4 x 4 x 6 with the 2.0 x 3.0 gate cut as two side boxes plus a lintel box (so the gate stays passable) |
| Portcullis | one thin box 1.9 x 0.2 x 3.0; disable when raised |
| Banner | none |
| Crag base | one convex hull of the footprint, or 2-3 boxes for the stepped top |

## Guardrails (12/14)
- Fictional faction crests are OK. The Blackwood raven must read as a raven: heavy straight beak, shaggy throat, wedge tail (see the crest callout in the gatehouse set, tile A8, and /workspace/crpg/blender-concepts/ravenhold-gatehouse/_src/crest-sq-2.jpg).
- No text on objects. No glow, no emissive: candles, hearths and lamps are unlit; any flame is a separate Unity light.
- W17: no concentric rings, no seamless dark stone (stone is coursed or rough, with joints, lichen and value shifts), no blue-white light, no violet or purple, no gore. Teen rating.
- Never write to C:\Users\antho\CRPG\Assets; Unity is never opened by this work.
- The gate block on sheet B shows plain black banners; the raven emblem is the crest on B5/A8. The painted concept banners show a spread-winged bird that does NOT meet the raven rule: use the A8 raven instead.

## Notes for the modeller
- Painted side and top views (A3, A4) are oblique, like the concept; use A5 and A6 for exact layout. Exactly two towers: no courtyard, no rear wall, no keep.
- Stone is coursed rough slate masonry with joints, batter at the base, moss and lichen; never seamless dark stone.
- Concept QC (2026-12-12) asked for a standalone two-tower gatehouse with the same layout in every view; that is what these sheets show.
