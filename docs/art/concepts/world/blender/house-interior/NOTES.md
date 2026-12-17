Scope: world (generic world dressing); no Elder Age or Skarn motifs.

# Silverdell house interior: concept sheets for Claude Code (Blender)

Queue row B2. Made 2026-12-13 (box, Graphic Design). Concept reference only: painted references for modelling, not models. Nothing was copied to Assets.

## Sheets (2048 x 2048 PNG)
| File | Contents |
|---|---|
| house-interior-A-walls-floors.png | A1 wall plain, A2 doorway, A3 window, A4 corner, A5 T-junction, A6 plank floor, A7 flagstone floor, A8 infill variants, A9 detail; A10-A12 drawn door wall, window wall and 2 m grid plan |
| house-interior-B-stairs-roof.png | B1 straight stairs, B2 L stairs, B3 gable roof run, B4 ridge, B5 hip end, B6 valley corner, B7 eave, B8 chimney; B9 drawn stair section |
| house-interior-C-openings-fittings.png | C1 door leaf, C2 shutters, C3 casement window, C4 ceiling beams, C5 hearth, C6 room overview cutaway, C7 floor detail; C8 drawn door leaf, C9 storey section |
Dimensions on each sheet are in metres, drawn along the picture edges (red). Labels sit beside the pictures; there is no text on any object. Dimensions on painted views are approximate and come from the design brief; the drawn plan, section and elevation tiles marked 'to build to' are the sizes to use. Source 1024 px generated views are in _src/ (box only), with compose.py, which builds the sheets.

## Grid and pivots (pending Unity confirmation)
- 2 m module; wall segments 2 m and 4 m wide, 3.0 m storey height, wall thickness 0.3 m on the grid line (inner faces on the 0.1 m snap); doorway 1.1 x 2.0 m; window 1.0 x 1.2 m with sill at 1.0 m; stairs 3.0 m rise = 17 risers of about 0.176 m, run 0.28 m, width 1.0 m.\n- Pivots: wall segments at bottom-centre of the segment on its grid line, outer face toward -Y at rotation 0; floor tiles and roof cells at bottom-centre of the footprint; stairs at bottom-centre of the footprint, rising toward +Y (Blender).\n- Roofs, ceilings and upper walls are separate meshes from walls and floors so Unity can fade or hide them for the high camera. Wall variants: full height and a 0.9 m cutaway ('-low').

## Materials and colours
Painterly hand-painted look (Owlcat Pathfinder bar, see /workspace/crpg/docs/art-direction.md): soft value shifts, edge wear, darker crevices, no outlines, no plastic shine.
| Material | Hex |
|---|---|
| Ochre lime plaster | #C5A671 |
| Dark oak (frame, aged) | #504233 |
| Oak, door and floor | #5B4735 |
| Limestone plinth and flagstone | #A2967E |
| Slate roof, grey | #626669 |
| Brick nogging | #65442E |
| Iron hardware, black | #2A2823 |

## Triangle budget (per piece, from PLAN.md section 4)
- Wall 2 m plain / doorway / window / corner: 150-300 / 400-700 / 400-800 / 200-400.\n- Floor tile 2 m: 50-200. Stair flight (3 m rise): 600-1k.\n- Roof section 2 m / ridge / hip / chimney: 300-600 / 200-400 / 400-700 / 500.\n- Door leaf, shutters, window, hearth: small props, aim 200-800 each.
- LOD1 (about 50 percent) for any piece over 2k.

## Guardrails
- W17: no concentric rings, no seamless dark stone, no blue-white light, no violet, no glow, no gore.
- Warm magic only; none is needed here. No amethyst or diamond. No torcs. Teen rating.
- No text, letters or numbers on any object.

## Notes for the modeller
- Hex values are sampled (median of matching pixels) from the painted views in _src/; confirm against the trim sheet when texturing.
- The painted pieces show mood and construction; build to the grid above. Plaster is hand-painted lime plaster with chips, not flat colour.
- Sun motifs are not used on the house kit.
- Hearth is unlit: any fire is a separate light in Unity, never glow geometry.
