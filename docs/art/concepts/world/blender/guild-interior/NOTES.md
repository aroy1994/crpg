Scope: world (generic world dressing); no Elder Age or Skarn motifs.

# Guild hall interior: concept sheets for Claude Code (Blender)

Queue row B4. Made 2026-12-13 (box, Graphic Design). Concept reference only: painted references for modelling, not models. Nothing was copied to Assets.

## Sheets (2048 x 2048 PNG)
| File | Contents |
|---|---|
| guild-interior-A-architecture.png | A1 hall wall, A2 long-window wall, A3 oak column and bracket, A4 roof truss, A5 roof bay cutaway, A6 plank floor, A7 double doors, A8 carpentry detail; A9 drawn window wall, A10 drawn door wall, A11 drawn column |
| guild-interior-B-interior-features.png | B1 gallery section, B2 dais, B3 gallery stairs, B4 long hearth, B5 trestle table, B6 bench, B7 master chair, B8 hall overview cutaway; B9 drawn gallery section, B10 drawn stair section, B11 drawn bay plan |
Dimensions on each sheet are in metres, drawn along the picture edges (red). Labels sit beside the pictures; there is no text on any object. Dimensions on painted views are approximate and come from the design brief; the drawn plan, section and elevation tiles marked 'to build to' are the sizes to use. Source 1024 px generated views are in _src/ (box only), with compose.py, which builds the sheets.

## Grid and pivots (pending Unity confirmation)
- 2 m module; hall walls 4 m wide, wall height 4.0 m, wall thickness 0.4 m; gallery floor at 3.0 m with a 1.0 m rail; stairs 3.0 m rise = 17 risers of about 0.176 m, run 0.28 m, width 1.2 m; double doors opening 2.0 x 2.6 m; long window 2.4 x 1.4 m with sill at 1.5 m; 4 m structural bays with a column at each bay line. Truss span about 6 m is a working assumption: hall width is not fixed, confirm in Unity.\n- Pivots: wall segments at bottom-centre on the grid line, outer face toward -Y at rotation 0; floors, dais and roof bays at bottom-centre of the footprint; stairs at bottom-centre of the footprint rising toward +Y (Blender); furniture at floor-centre.\n- Roofs, trusses and the gallery are separate meshes so Unity can fade them for the high camera. Wall variants: full height and a 0.9 m cutaway ('-low').

## Materials and colours
Painterly hand-painted look (Owlcat Pathfinder bar, see /workspace/crpg/docs/art-direction.md): soft value shifts, edge wear, darker crevices, no outlines, no plastic shine.
| Material | Hex |
|---|---|
| Oak, old dark | #4E3E30 |
| Ochre lime plaster | #B99A67 |
| Limestone / rubble | #766F65 |
| Slate roof | #6D6A62 |
| Black iron | #2B2721 |
| Wool cushion, undyed | #A59886 |

## Triangle budget (per piece, from PLAN.md section 4)
- Guild hall truss, column, gallery piece: 1-2k each.\n- Hall wall 4 m plain / window: 300-800. Floor tile 2 m: 50-200. Stair flight (3 m rise): 600-1k. Double doors: 500-900. Hearth: 800-1.5k. Dais: 100-300. Roof bay: 800-1.5k.\n- Table, bench, chair: 150-600 each.
- LOD1 (about 50 percent) for any piece over 2k.

## Guardrails
- W17: no concentric rings, no seamless dark stone, no blue-white light, no violet, no glow, no gore.
- Warm magic only; none is needed here. No amethyst or diamond. No torcs. Teen rating.
- No text, letters or numbers on any object.
- No heraldry, banners, crests or signs on the painted views. The guild sign and Sun artifacts are Track C items and are not part of this kit.

## Notes for the modeller
- Hex values are sampled (median of matching pixels) from the painted views in _src/ and approximate; the lime/rubble value includes some grey. Palette per art-direction.md: oak, plaster, slate, limestone.
- The painted pieces show mood and construction; build to the grid above. Hall overview B8 is for layout mood only (about 8 x 14 m in the prompt, not a fixed size).
- Hearth is unlit; any fire is a separate Unity light, never glow geometry.
