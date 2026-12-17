Scope: Ravenhold

# Moor and slate props: concept sheets for Claude Code (Blender)

Queue row D6 (Track D, Ravenhold). Made 2026-12-14 (box, Graphic Design). Personal CRPG work for Anthony Roy (approved via Wesley 2026-12-14 9:11 AM CT). Concept reference only: painted references for modelling, not models; draft, not canon. Nothing was copied to Assets.

Source concept: /workspace/crpg/concepts/ravenhold/moor-and-slate-props-01.png and /workspace/crpg/concepts/ravenhold/NOTES.md (that file has no Scope line; the line above is the one used in the Ravenhold model NOTES, /workspace/crpg/models/*/NOTES.md). Look: art-direction.md (Owlcat Pathfinder bar), dark slate stone, black iron, silver raven on black.

## Sheets (2048 x 2048 PNG)
| File | Contents |
|---|---|
| moor-and-slate-props-A-views.png | A1 dry-stone wall, A2-A3 field gate 3/4 and front, A4-A5 quarry cart on rail 3/4 and side, A6 split slates, A7 wool bale, A8 wayside marker stone, A9 materials and palette with hexes |
| moor-and-slate-props-B-small-props.png | B1 shepherd's crook, B2 peat spade, B3-B4 wool merchant's scales 3/4 and front, B5 drawn elevations of all props at one scale, B6 crook head detail, B7 wall face detail, B8 kit breakdown table |
Rough dimensions on each sheet are in metres, drawn along the picture edges (red). Labels sit beside the pictures; there is no text on any object. Dimensions are estimated from the concept (the human silhouettes are 1.8 m) and rounded to the 2 m grid; tiles marked 'to build to' are the sizes to use. Source 1024 px generated views are in _src/ (box only), with compose.py, which builds the sheets.

## Grid and pivots (pending Unity confirmation)
- 1 unit = 1 m; 2 m grid. Dry-stone wall 2.0 x 0.5 x 1.0 m (one 2 m module); field gate 2.2 x 0.15 x 1.3 m (2.0 m between posts); quarry cart 1.4 x 0.9 x 0.8 m on a 2.0 m piece of rail (gauge about 0.6 m); split slates 0.8 x 0.6 x 0.3 m; wool bale 0.9 x 0.6 x 0.6 m; marker stone 0.5 x 0.4 x 1.0 m inside a ring about 1.0 m across; crook 1.6 m; peat spade 1.1 m; scales 0.8 x 0.5 x 1.1 m. All estimated from the concept (human 1.8 m); confirm in Unity.\n- Pivots: wall and gate at the base end on the 2 m grid (gate at the hinge-post base); cart at rail centre; slates, bale, marker stone and scales at base centre; crook and spade at grip centre (they are held or lean on a wall, so lay them flat in the prefab).\n- Gate and cart wheels are separate pieces so Unity can open and roll them.

## Materials and colours
Painterly hand-painted look: soft value shifts, edge wear, darker crevices, no outlines, no plastic shine. Hexes are sampled (median of matching pixels) from the painted views in _src/ and are approximate; they also appear on the palette tile of the sheet.
| Material | Hex |
|---|---|
| Grey fieldstone | #3E3A32 |
| Dark slate | #494843 |
| Weathered oak | #433D34 |
| Rust-brown iron | #26221B |
| Raw wool, cream-grey | #A99D8D |
| Hemp rope, brown | #44382B |
| Moss, olive | #3B381C |

## Triangle budget (proposed per piece; Ravenhold classes are not in PLAN.md section 4, so these are proposals)
- Wall 0.4-0.9k; gate with posts 0.3-0.6k; cart with rail 0.8-1.4k; split slates 0.2-0.5k; wool bale 0.15-0.3k; marker stone with ring 0.2-0.5k; crook 0.1-0.25k; peat spade 0.1-0.25k; scales 0.5-0.9k.
- LOD1 (about 50 percent) for any piece over 2k.

## LODs and colliders (build both; owner-approved Track D fix)
Build LODs and simple colliders for every piece. Rough guide (adjust to the proposed budgets above):
- LOD0: full detail within the budget, used up close.
- LOD1: about 50 percent of LOD0 tris; bevels and small trim removed or baked into the normal map; same silhouette and UVs.
- LOD2: about 15-25 percent of LOD0 tris (often 100-500 tris); silhouette only, big forms, no small parts; for far camera distances.
Name them <piece>_LOD0 / _LOD1 / _LOD2 in one LOD group. Colliders are separate, very low-poly meshes (box or convex hull, never the render mesh): name them <piece>_col, keep each under about 50 tris per convex part, and do not give clutter or thin decor a collider.
| Piece | Collider |
|---|---|
| Dry-stone wall | one box 2.0 x 0.5 x 1.0 |
| Field gate and posts | one box 2.0 x 0.15 x 1.2 for the gate; one small box per post |
| Quarry cart | one box 1.4 x 0.9 x 0.8; rail has none |
| Split slates | one box 0.8 x 0.6 x 0.3 |
| Wool bale | one box 0.9 x 0.6 x 0.6 |
| Marker stone | one convex hull or cylinder 0.5 dia x 1.0; ring of small stones none |
| Crook, peat spade | none (hand-held props) |
| Wool scales | one box on the base 0.8 x 0.5 x 0.3 plus a thin box for the post, or one box 0.8 x 0.5 x 1.1 |

## Guardrails (12/14)
- Fictional faction crests are OK. The Blackwood raven must read as a raven: heavy straight beak, shaggy throat, wedge tail (see the crest callout in the gatehouse set, tile A8, and /workspace/crpg/blender-concepts/ravenhold-gatehouse/_src/crest-sq-2.jpg).
- No text on objects. No glow, no emissive: candles, hearths and lamps are unlit; any flame is a separate Unity light.
- W17: no concentric rings, no seamless dark stone (stone is coursed or rough, with joints, lichen and value shifts), no blue-white light, no violet or purple, no gore. Teen rating.
- Never write to C:\Users\antho\CRPG\Assets; Unity is never opened by this work.
- Palette is grey, brown, rust and olive moss only. The concept's heather purple tint on the props (marker stone, bale, spade wrap, scales weights) is dropped; no purple or violet anywhere (W17).
- No text or carving on the marker stone; no glow; no people.
- Scales and spade are plain tools; nothing is shown in use.

## Notes for the modeller
- Painted views are for look; build to the drawn elevations and the grid.
- The concept's cart is stone-sided with timber corners; the generated cart is mostly timber planks with iron bands. Either is fine: build it as a rough slate-and-timber open box.
- Hemp rope and leather wrap can be texture only.
