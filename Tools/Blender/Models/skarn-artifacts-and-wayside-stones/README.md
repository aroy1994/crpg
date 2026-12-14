# Skarn artifacts and wayside stones (queue item C7)

**Scope: Skarn.** Two carved wayside stones and six small Skarn objects. Carving is open spirals, the open three-arm triskele, and open plait or twist bands only: no closed or concentric rings, no runes, letters or pictures, no torcs or penannular brooches, no gems, no glow.

Concept: `docs/art/concepts/skarn/blender/skarn-artifacts-and-wayside-stones/` (four sheets, NOTES.md). The sheets are marked "Draft, not approved"; the queue lists the item as ready. Built 2026-12-14.

## What is here

`skarn-artifacts-and-wayside-stones.blend`, `blend/`, `fbx/`, `glb/`, `textures/` (BaseColor, Normal, ORM per piece), `renders/`, `report/`. Rebuild with `bash run.sh` then `blender --background --python ../_lib/assemble.py -- .`. The scripts reuse `../sun-artifacts/common.py` and the kits under it, so those folders must be present. `carve.py` holds the carving maths (spiral, triskele, plait, twist, braided sleeve).

## Pieces

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| skarn_axe_head | 324 / 162 | 1024 | 0.22 x 0.04 x 0.13 | 3641 |
| skarn_bone_comb | 504 / 252 | 1024 | 0.14 x 0.01 x 0.11 | 4418 |
| skarn_drinking_horn | 796 / 397 | 1024 | 0.13 x 0.44 x 0.11 | 2246 |
| skarn_stave_head | 288 / 144 | 1024 | 0.13 x 0.13 x 0.45 | 2166 |
| skarn_story_stone | 352 / 176 | 1024 | 0.41 x 0.29 x 0.06 | 1785 |
| skarn_triskele_amulet | 1068 / 534 | 1024 | 0.05 x 0.01 x 0.17 | 13699 |
| skarn_wayside_stone_a | 2850 / 1424 | 2048 | 1.11 x 0.45 x 1.77 | 873 |
| skarn_wayside_stone_b | 2850 / 1425 | 2048 | 0.91 x 0.52 x 1.26 | 1019 |

| Piece | What it is | Pivot |
|---|---|---|
| skarn_wayside_stone_a | leaning slab 0.70 x 0.30 x 1.6 above the turf, top broken at an angle; one open spiral (1.5 turns, radius 0.15, groove 20 mm) over a three-strand plait band in a shallow channel; turf and peat collar with loose stones | footprint centre at ground level; collar skirt sinks 0.06; carved face toward -Y |
| skarn_wayside_stone_b | round-topped stone 0.60 x 0.36 x 1.1 above the turf; open triskele (three arms, 0.65 turn each, radius 0.15, groove 18 mm, 24 mm deep, 43 mm of stone between arms, empty hub) over a two-strand twist band; turf collar | as stone A |
| skarn_drinking_horn | carved horn lying on its side, bronze rim band with a rolled lip, dark mouth, plain bronze tip cap, three-strand plait panel along the upper side | centre of the curve; mouth toward +Y |
| skarn_axe_head | socketed bronze axe head with a drooping blade and a raised three-strand plait band on both faces | socket centre; blade toward +X |
| skarn_bone_comb | bone comb, one row of 15 teeth between two end guards, rope-twist band and a bead under the top edge, both faces | centre of the top edge; stands in the XZ plane, teeth down |
| skarn_stave_head | top 0.45 of a dark oak stave: egg-shaped knob over a sleeve of plaited strands, plain shaft below | base of the shaft on the axis; stave runs up +Z (Y-up after export) |
| skarn_triskele_amulet | flat bronze triskele 0.05 across (arms 5 mm wide, 6 mm apart, 0.65 turn, free tips) on a leather cord from a lug behind one arm | top of the cord; hangs along -Z, faces -Y |
| skarn_story_stone | oval river slab with one open spiral (1.5 turns) and a three-strand plait band on top, lichen at the rim | centre of the underside |

## Carving rules as built

- **Spirals** are single lines with two free ends. **The triskele** is three separate arms a third of a turn apart; the hub is left empty and no arm touches another. Checked in the front renders: stone B reads as three arms, not rings.
- **Plait and twist bands** are open strands that dip under at each crossing; the gaps are long lenses. The stave sleeve is eight open helices (four each way) passing over and under.
- Strata, edge chips and stone A's broken top are in the low mesh as well as the bake. Moss sits on the tops and low on the faces; pale and rust lichen is in the colour map.

## Departures from the concept and the brief

1. **Amulet has a small brace behind the hub.** The sheet draws three arms that do not touch. A thin three-spoke bronze brace sits 2 mm behind the hub so the piece is one casting; the front of the hub stays open. The lug is a plain tab behind the top arm, not a loop.
2. **Stave head is slimmer than drawn.** The sheet's knob is about 0.17 m across; built at 0.13 m across (shaft 0.055) so it fits a hand-held stave. The strands end under the knob with no collar ring.
3. **Horn is 0.44 m over all.** The curve's chord is 0.40; the slanted mouth adds the rest. The plait is a carved panel on the upper side only, so it shows from the game camera when the horn lies on its side.
4. **Axe head edge is slightly blunt** (about 2 mm) and the lower corner is rounded. The socket is a blind hole 30 mm deep.
5. **Stone surfaces are calmer than the sheet.** Large chips are kept to the edges so the low mesh follows the bake; the faces carry strata lines and fine pitting only.
6. **Small pieces are 290 to 1070 triangles** with 1K maps; stones are 2850 with 2K maps (872 and 1019 px per m, above the 512 asked for, so the carving stays crisp).

## Known limits

- Stone A has a thin dark seam at the lowest corner of the broken top; stone B has a small bump at the crown. Both are under the moss.
- Demo renders (`renders/_level.png`, `_close.png`) put the ground at the bottom of the turf skirts, so the small pieces look a few centimetres off the ground there.
- A reference photo of a real horn rim mount and of a Skarn-style carved stave would improve the fittings.
