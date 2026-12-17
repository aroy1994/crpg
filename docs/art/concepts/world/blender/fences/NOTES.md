Scope: world (generic world dressing); no Elder Age or Skarn motifs.

# Fences: concept sheets for Claude Code (Blender)

Queue row B5. Made 2026-12-13 (box, Graphic Design). Concept reference only: painted references for modelling, not models. Nothing was copied to Assets.

## Sheets (2048 x 2048 PNG)
| File | Contents |
|---|---|
| fences-A-fence-kit.png | A1 picket panel, A2 post-and-rail, A3 wattle panel, A4 single gate, A5 double gate, A6 corner post, A7 end post, A8 run with corner and gate, A9-A10 details (post cap and joint, strap hinge and latch); A11 drawn picket panel, A12 drawn gate |
Dimensions on each sheet are in metres, drawn along the picture edges (red). Labels sit beside the pictures; there is no text on any object. Dimensions on painted views are approximate and come from the design brief; the drawn plan, section and elevation tiles marked 'to build to' are the sizes to use. Source 1024 px generated views are in _src/ (box only), with compose.py, which builds the sheets.

## Grid and pivots (pending Unity confirmation)
- 2 m module: fence panels 2 m between post centres; height about 1.1-1.2 m (working assumption, not set in PLAN.md: confirm against character scale in Unity); posts 0.12-0.15 m; single gate leaf 1.2 m; double gate 3.0 m (can be built as 2 x 1.5 m leaves; a 4 m double is two panels wide); gateposts 1.4 m.\n- Pivots: panels at bottom-centre of the 2 m span on the fence line; gates at the bottom-centre of the opening; posts at the centre of the post at ground level. Posts sit 0.3 m into the ground in the model (hidden by turf).\n- Corner and end posts are separate pieces so panels snap on the 2 m grid.

## Materials and colours
Painterly hand-painted look (Owlcat Pathfinder bar, see /workspace/crpg/docs/art-direction.md): soft value shifts, edge wear, darker crevices, no outlines, no plastic shine.
| Material | Hex |
|---|---|
| Oak, weathered grey-brown | #6D6450 |
| Oak, dark (rails, posts) | #453E2B |
| Hazel wattle | #65533E |
| Black iron (hinges, nails) | #29261F |
| Turf and moss at post foot | #514B25 |
| Stone (end post footing) | #9E968A |

## Triangle budget (per piece, from PLAN.md section 4)
- Fence 2 m panel / gate: 200-600 / 500-900 (PLAN.md section 4). Corner and end posts: 100-300.
- LOD1 (about 50 percent) for any piece over 2k.

## Guardrails
- W17: no concentric rings, no seamless dark stone, no blue-white light, no violet, no glow, no gore.
- Warm magic only; none is needed here. No amethyst or diamond. No torcs. Teen rating.
- No text, letters or numbers on any object.

## Notes for the modeller
- Hex values are sampled (median of matching pixels) from the painted views in _src/ and approximate.
- Turf bases in the painted views are ground presentation only; do not model a ground patch with the panels.
- Wear: edges lighter and rounder, crevices darker, moss on north faces outdoors (art-direction.md).
