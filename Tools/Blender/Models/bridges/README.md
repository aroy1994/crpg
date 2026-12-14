# Bridge kit (queue item B6)

**Scope: world.** Weathered oak footbridges, a log bridge, a timber trestle and a humpbacked rubble-stone arch. No Elder Age or Skarn motifs. Banks and water are not modelled.

Concept: `docs/art/concepts/world/blender/bridges/` (sheet A, NOTES.md). Built 2026-12-13.

## What is here

Same layout as the other kits: `bridges.blend`, `blend/`, `fbx/`, `glb/`, `textures/`, `renders/` (per piece, plus `_demo_level.png` and `_demo_close.png`), `report/`. Rebuild with `bash run.sh` then `blender --background --python ../_lib/assemble.py -- .`.

## Pieces

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| bridge_foot_abutment | 60 / 30 | 2048 | 1.50 x 2.36 x 1.70 | 333 |
| bridge_foot_deck | 424 / 212 | 2048 | 2.00 x 1.30 x 0.29 | 533 |
| bridge_foot_pier | 20 / 10 | 2048 | 0.68 x 1.58 x 1.02 | 611 |
| bridge_foot_rail | 204 / 102 | 1024 | 2.00 x 0.12 x 1.34 | 505 |
| bridge_log | 752 / 376 | 2048 | 4.36 x 1.34 x 1.36 | 300 |
| bridge_stone_arch | 684 / 342 | 2048 | 6.00 x 3.08 x 3.26 | 154 |
| bridge_stone_ramp | 84 / 41 | 2048 | 2.04 x 3.08 x 1.27 | 353 |
| bridge_trestle | 1604 / 802 | 2048 | 4.00 x 3.20 x 3.79 | 198 |

## Grid and pivots

- Bridges run along X. **z = 0 is the walking surface at the bridge ends**, so a piece dropped at ground level meets the path; everything structural hangs below. Pivots are on the bridge centre line.
- `bridge_foot_deck`: 2.0 m long, deck 1.2 m wide, on two stringers; pivot at the centre of the section. Chain them in 2 m steps.
- `bridge_foot_rail`: 2.0 m of handrail, 1.0 m high, for the −Y side of a deck (same pivot as the deck). Turn it 180° for the +Y side.
- `bridge_foot_pier`: a stone pier for under a joint between sections; top at −0.28 m, bottom at −1.3 m.
- `bridge_foot_abutment`: the bank end. Pivot at the end of the span (x = 0); it runs 1.2 m back toward +X. Turn it 180° for the other bank.
- `bridge_log`: 4 m, three logs, plank deck 1.2 m wide, pole rail on the −Y side; pivot at its centre.
- `bridge_trestle`: 4 m long, deck 2.5 m wide, two bents on stone pads 2.4 m below the deck, rails both sides; pivot at the centre of the deck.
- `bridge_stone_arch`: about 6 m long, 3.0 m wide overall (2.4 m road between 0.3 m parapets, 0.8 m high), one 4 m arch. The road rises 0.5 m to the crown. Masonry goes 1.9 m below the road; the arch springs at −1.3 m. Pivot at the centre, at road-end level.
- `bridge_stone_ramp`: 2 m of approach road between stepped wing walls. Pivot at the bridge end (x = 0), running toward +X.

## Departures from the concept and the brief

1. **No shared trim sheets**; scripted (not sculpted) surface detail, as in the earlier kits.
2. **Pivot height is the walking surface, not the underside.** The NOTES say bottom-centre for footbridge sections; I used deck level for every piece so that bridges of different depth all sit on the path without offsets. Say if the underside is needed and I will move them.
3. **The footbridge section has no footings of its own** (sheet A1 paints stone blocks under each section): piers and abutments are separate pieces, as the NOTES ask.
4. **The stone arch is segmental** (rise 1.4 m over the 4 m span), flatter than the near-semicircle on A6, so the hump stays walkable.
5. **The arch bridge's abutment (sheet A7) is built as a simple ramp piece** with stepped wing walls, without the grass bank or the plank insert.
6. **The log bridge and trestle are single pieces** (not split into 2 m sections); longer spans need them placed end to end.
7. **No moss clumps or grass** as geometry; moss is in the stone colour only. No drain hole in the arch face (A9).

## What a reference would have improved

- The water level and bank height in the Vale scenes (they set how deep piers, bents and the arch must go).
- Cart width, to confirm the 2.5 m trestle deck and 2.4 m stone road.
