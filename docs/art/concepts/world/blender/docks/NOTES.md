Scope: world (generic world dressing); no Elder Age or Skarn motifs.

# Docks: concept sheets for Claude Code (Blender)

Queue row B7. Made 2026-12-13 (box, Graphic Design). Concept reference only: painted references for modelling, not models. Nothing was copied to Assets.

## Sheets (2048 x 2048 PNG)
| File | Contents |
|---|---|
| docks-A-dock-kit.png | A1 dock deck section, A2 pier post, A3 steps, A4 mooring bollard, A5 small crane, A6 rowing-boat berth, A7 assembled 6 m pier, A8-A9 details (pile and strap, rope and cleat); A10 drawn dock module plan, A11 drawn pier post |
Dimensions on each sheet are in metres, drawn along the picture edges (red). Labels sit beside the pictures; there is no text on any object. Dimensions on painted views are approximate and come from the design brief; the drawn plan, section and elevation tiles marked 'to build to' are the sizes to use. Source 1024 px generated views are in _src/ (box only), with compose.py, which builds the sheets.

## Grid and pivots (pending Unity confirmation)
- 2 m module: dock plank sections 2 x 2 m on a 2 m post spacing (piles at the corners, inset about 0.15 m); steps drop 1.0 m in 5 treads; mooring bollard 0.3 m x 0.8 m; pier post 0.3 m x 2.5 m; crane post 2.8 m with a 2.0 m jib; boat berth 4 m slip for a 3.5 m rowing boat. Deck height above water is not set (assumption: confirm with the water plane in Unity).\n- Pivots: deck sections at bottom-centre of the 2 m module at deck underside level; posts at the centre of the pile at the water-line base; steps at bottom-centre of the footprint; crane at the centre of its base.\n- Pile tops, decks and furniture (bollards, crane) are separate pieces so a pier can be lengthened in 2 m steps.

## Materials and colours
Painterly hand-painted look (Owlcat Pathfinder bar, see /workspace/crpg/docs/art-direction.md): soft value shifts, edge wear, darker crevices, no outlines, no plastic shine.
| Material | Hex |
|---|---|
| Oak/pine planks, weathered grey | #7D766D |
| Wet dark wood | #363124 |
| Hemp rope | #655C48 |
| Rusty iron | #3B3328 |
| Stone base | #797165 |

## Triangle budget (per piece, from PLAN.md section 4)
- Dock plank section 2 m: 200-600 (about PLAN dock plank class). Pier post 100-300. Steps 300-600. Mooring post 100-300. Small crane 600-1.2k. Rowing-boat berth 1-2k (boat about 1.5k).
- LOD1 (about 50 percent) for any piece over 2k.

## Guardrails
- W17: no concentric rings, no seamless dark stone, no blue-white light, no violet, no glow, no gore.
- Warm magic only; none is needed here. No amethyst or diamond. No torcs. Teen rating.
- No text, letters or numbers on any object.
- The rowing boat carries no name, flag or symbol.

## Notes for the modeller
- Hex values are sampled (median of matching pixels) from the painted views in _src/ and approximate.
- Water and stone bank in the painted views are presentation only; do not model them with the dock pieces.
- Heights above water and piling depth are working assumptions.
