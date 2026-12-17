Scope: world (generic world dressing); no Elder Age or Skarn motifs.

# Chapel interior: concept sheets for Claude Code (Blender)

Queue row B3. Made 2026-12-13 (box, Graphic Design). Concept reference only: painted references for modelling, not models. Nothing was copied to Assets.

## Sheets (2048 x 2048 PNG)
| File | Contents |
|---|---|
| chapel-interior-A-architecture.png | A1 nave wall, A2 arcade bay, A3 lancet window wall, A4 apse, A5 buttress, A6 pointed doorway, A7 floor, A8 roof truss bay, A9 bell turret, A10 whitewash detail; A11 drawn nave wall, A12 drawn arcade bay |
| chapel-interior-B-furnishings.png | B1 pew, B2 pew rows with aisle, B3 font, B4 offering table, B5 altar table, B6 lectern, B7 candle stand, B8 interior overview cutaway; B9 drawn Sun motif (solid disc, exactly 7 rays), B10 drawn pew elevation |
Dimensions on each sheet are in metres, drawn along the picture edges (red). Labels sit beside the pictures; there is no text on any object. Dimensions on painted views are approximate and come from the design brief; the drawn plan, section and elevation tiles marked 'to build to' are the sizes to use. Source 1024 px generated views are in _src/ (box only), with compose.py, which builds the sheets.

## Grid and pivots (pending Unity confirmation)
- 2 m module; chapel wall segments 4 m wide (also 2 m), nave wall height 4.5 m, wall thickness about 0.5 m (0.6 m at arcade piers); doorway pointed arch with a door about 1.2 x 2.6 m; lancet window 0.8 x 2.4 m; arcade bay 4 m with a 2.6 m opening; nave width is not fixed (the overview shows about 5 m; confirm in Unity).\n- Pivots: wall segments at bottom-centre on the grid line, outer face toward -Y at rotation 0; floor tiles and roof bays at bottom-centre of the footprint; furniture at floor-centre under the body.\n- Roofs, bell turret and upper walls are separate meshes from walls and floors so Unity can fade them for the high camera. Wall variants: full height and a 0.9 m cutaway ('-low').

## Materials and colours
Painterly hand-painted look (Owlcat Pathfinder bar, see /workspace/crpg/docs/art-direction.md): soft value shifts, edge wear, darker crevices, no outlines, no plastic shine.
| Material | Hex |
|---|---|
| Whitewash plaster | #C1BCB8 |
| Pale limestone | #B7AE9F |
| Oak (pews, door) | #514032 |
| Slate roof | #6F7274 |
| Black iron | #382F28 |
| Undyed linen | #C8BFB3 |
| Beeswax candle (unlit) | #B99A72 |
| Sun gold (flat relief; APPROVED via Wesley 2026-12-13 9:10 PM CT) | #C9A44C |

## Triangle budget (per piece, from PLAN.md section 4)
- Chapel arcade bay, window, apse piece: 1-2k each.\n- Nave wall plain 4 m: 300-600. Buttress, doorway: 400-1k. Floor tile 2 m: 50-200. Roof truss bay: 1-2k.\n- Pew 200-500; font, altar, offering table, lectern, candle stand: 200-700 each. Bell turret: 500-1k.
- LOD1 (about 50 percent) for any piece over 2k.

## Guardrails
- W17: no concentric rings, no seamless dark stone, no blue-white light, no violet, no glow, no gore.
- Warm magic only; none is needed here. No amethyst or diamond. No torcs. Teen rating.
- No text, letters or numbers on any object.
- Sun motif: where one is used it is a SOLID DISC with EXACTLY 7 rays, flat relief or flat paint, no ring around it, no halo, no glow (see tile B9). No Sun motif appears on the painted views; add it only as a separate flat decal or relief.
- No rose window; windows are plain lancets. No crosses. Candles are unlit; any flame is a Unity light, never glow geometry.

## Notes for the modeller
- Hex values are sampled (median of matching pixels) from the painted views in _src/ except the Sun gold, which is a proposal. Palette per art-direction.md: whitewash, candle gold, oak; light is candlelight and one high window.
- The painted pieces show mood and construction; build to the grid above.
- Dimensions on painted tiles A8-A10 and B2, B8 are rough (roof span about 5 m, bell turret about 2.2 m tall); the drawn tiles are the sizes to use.
