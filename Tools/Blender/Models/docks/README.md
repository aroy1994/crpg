# Dock kit (queue item B7)

**Scope: world.** Weathered grey plank decks on dark wet piles, hemp rope, rusty iron, a small crane and a plain rowing boat. No Elder Age or Skarn motifs. The boat carries no name, flag or symbol. Water and banks are not modelled.

Concept: `docs/art/concepts/world/blender/docks/` (sheet A, NOTES.md). Built 2026-12-13.

## What is here

Same layout as the other kits: `docks.blend`, `blend/`, `fbx/`, `glb/`, `textures/`, `renders/` (per piece, plus `_demo_level.png` and `_demo_close.png`), `report/`. Rebuild with `bash run.sh` then `blender --background --python ../_lib/assemble.py -- .`.

## Pieces

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| dock_berth | 2144 / 1072 | 2048 | 4.02 x 3.46 x 2.81 | 232 |
| dock_bollard | 236 / 118 | 1024 | 0.39 x 0.37 x 1.11 | 608 |
| dock_crane | 548 / 274 | 2048 | 2.81 x 1.60 x 2.81 | 560 |
| dock_deck | 496 / 248 | 2048 | 2.00 x 2.06 x 0.27 | 423 |
| dock_pile | 156 / 78 | 1024 | 0.32 x 0.31 x 3.50 | 425 |
| dock_pile_short | 36 / 18 | 1024 | 0.30 x 0.30 x 2.00 | 572 |
| dock_rowboat | 600 / 300 | 2048 | 3.62 x 1.20 x 0.71 | 448 |
| dock_steps | 280 / 140 | 2048 | 1.26 x 1.66 x 1.61 | 562 |

## Grid and pivots

- 2 m module. `dock_deck`: 2 × 2 m, thirteen planks on three beams; pivot at the centre of its **underside**, as the NOTES ask. The walking surface is 0.26 m above the pivot.
- `dock_pile`: 0.3 m round, 2.5 m above its pivot (the water line), iron strap; it also runs 1.0 m below the pivot so it never floats over deeper water. `dock_pile_short`: the same, cut flat 1.0 m above the water line to carry a deck. Piles go at the module corners, inset 0.15 m (±0.85 m from a deck's centre).
- In the demo the deck underside is 1.0 m above the water, so short piles and deck pivots meet. The height above water is the NOTES' open assumption.
- `dock_steps`: five treads down 1.0 m, 1.2 m wide, descending toward −Y; pivot at the centre of the footprint at the foot. Its top tread is level with a deck surface 1.0 m above the pivot.
- `dock_bollard`: 0.3 × 0.8 m with rope turns; pivot at the deck surface (it runs 0.3 m down through the deck).
- `dock_crane`: 2.8 m post on crossed sole beams, 2.0 m jib toward +X, block, rope and hook; pivot at the centre of its base.
- `dock_berth`: two 4 m finger decks 0.8 m wide with a 1.6 m slip, joined at the +X end, on eight piles; pivot at the centre at deck-underside level (same as `dock_deck`).
- `dock_rowboat`: 3.5 m, bow toward +X; pivot at the water line amidships (keel 0.15 m below).

## Departures from the concept and the brief

1. **No shared trim sheets**; scripted (not sculpted) surface detail, as in the earlier kits.
2. **Piles extend 1 m below their pivot** (the NOTES give 2.5 m from the water-line base). The berth's piles go 1.8 m below its deck.
3. **A short pile piece was added** to carry decks; sheet A1 paints four piles under the deck as part of it.
4. **The crane has timber sole beams, not the stone plinth and crates** of sheet A5; it stands on a deck or quay. Crates are in the mine and clutter kits.
5. **Rope is wound turns only**; the loose coils on A4 and A9 and the cleat are left out. (A flat rope coil is a spiral of near-rings, which I kept clear of.)
6. **The pier post has no stone collar** (A2) and no notch.
7. **The steps have no rope-wrapped post**; a `dock_pile` beside them does that job.
8. **The rowing boat's planking is baked** (clinker lines in the normal map), with two thwarts, a stern seat and two oars; no rowlocks or bottom boards.

## What a reference would have improved

- The deck height above the water plane in Unity (it fixes pile lengths and the step drop).
- A top view of the boat with its beam, to confirm 1.2 m.
