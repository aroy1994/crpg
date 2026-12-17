Scope: world (generic world dressing); no Elder Age or Skarn motifs.

# Bridges: concept sheets for Claude Code (Blender)

Queue row B6. Made 2026-12-13 (box, Graphic Design). Concept reference only: painted references for modelling, not models. Nothing was copied to Assets.

## Sheets (2048 x 2048 PNG)
| File | Contents |
|---|---|
| bridges-A-bridge-kit.png | A1 footbridge section, A2 footbridge 6 m, A3 handrail, A4 log bridge, A5 trestle bridge, A6 stone arch bridge, A7 bridge end/abutment, A8 deck detail, A9 arch detail; A10 drawn footbridge elevation, A11 drawn arch bridge elevation |
Dimensions on each sheet are in metres, drawn along the picture edges (red). Labels sit beside the pictures; there is no text on any object. Dimensions on painted views are approximate and come from the design brief; the drawn plan, section and elevation tiles marked 'to build to' are the sizes to use. Source 1024 px generated views are in _src/ (box only), with compose.py, which builds the sheets.

## Grid and pivots (pending Unity confirmation)
- 2 m module: footbridge sections, decks and plank runs are 2 m long; spans in 2 m steps; deck 1.2 m wide for footbridges (working assumption) and 2.5-3.0 m for cart bridges (working assumption: PLAN.md sets only the 2 m steps); handrail 1.0 m; stone arch bridge 4 m arch, about 6 m long, parapets 0.8 m.\n- Pivots: footbridge sections and rails at bottom-centre of the 2 m section on the bridge centre line; arch bridge and abutments at bottom-centre of the footprint at deck-start level; bridge ends pivot at the end of the span. Rotating 90 degrees keeps the grid.\n- Decks, rails and abutments are separate pieces so spans can be lengthened in 2 m steps.

## Materials and colours
Painterly hand-painted look (Owlcat Pathfinder bar, see /workspace/crpg/docs/art-direction.md): soft value shifts, edge wear, darker crevices, no outlines, no plastic shine.
| Material | Hex |
|---|---|
| Oak, weathered deck and rails | #4D4536 |
| Limestone and rubble masonry | #776F60 |
| Moss and grass | #3D3C1E |
| Dark wet wood | #312C21 |

## Triangle budget (per piece, from PLAN.md section 4)
- Footbridge 2 m section: 400-900. Stone arch bridge: 3-6k. Abutment / bridge end: 500-1.5k. Handrail section: 100-300. Log and trestle bridge: 800-2k.\n- LOD1 for the arch bridge.
- LOD1 (about 50 percent) for any piece over 2k.

## Guardrails
- W17: no concentric rings, no seamless dark stone, no blue-white light, no violet, no glow, no gore.
- Warm magic only; none is needed here. No amethyst or diamond. No torcs. Teen rating.
- No text, letters or numbers on any object.

## Notes for the modeller
- Hex values are sampled (median of matching pixels) from the painted views in _src/ and approximate.
- Bank patches and water strips in the painted views are presentation only; do not model them with the bridges.
- Bridge widths and arch span are working assumptions drawn from the painted views, not from a spec: confirm against character and cart scale in Unity.
