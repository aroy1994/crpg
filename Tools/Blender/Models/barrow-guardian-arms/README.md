# Barrow guardian arms (queue item C2b)

**Scope: Skarn.** The notched bronze sword and round plank shield carried by the 2.5 m barrow guardian. Pitted green-brown bronze, rusted iron, dark weathered boards, old cord. As the NOTES require, neither piece has any carving: no spirals, knotwork, runes, emblem or painted pattern. The pommel is a solid flat button (no ring, no hole) and the boss is one plain dome (no flange, steps or rings).

Concept: `docs/art/concepts/skarn/blender/barrow-guardian-arms/` (sheets 1 and 2, NOTES.md). The sheets are marked "Draft, not approved"; the queue lists the item as ready. Built 2026-12-14.

## What is here

`barrow-guardian-arms.blend`, `blend/`, `fbx/`, `glb/`, `textures/`, `renders/`, `report/`. Rebuild with `bash run.sh` then `blender --background --python ../_lib/assemble.py -- .`. The scripts reuse the part builders in `../weapons-by-tier/common.py` and `../shields/common.py`.

## Pieces

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| guardian_shield | 1128 / 564 | 2048 | 1.00 x 0.16 x 1.00 | 1138 |
| guardian_sword | 956 / 478 | 1024 | 0.19 x 1.14 x 0.12 | 1507 |

- `guardian_sword`: 1.15 m overall; leaf blade 0.85 m long, 0.14 m wide at the belly, 0.02 m thick at the flat midrib; nine chips on each edge, 1 to 2 cm deep at uneven spacing; plain flat guard, cord grip, button pommel. Pivot at the grip centre, tip toward +Y, flats toward +Z and −Z.
- `guardian_shield`: 0.95 m across, 3 cm boards, bronze rim band, rusted-iron dome 0.20 × 0.08 m, iron grip bar and two leather arm straps on the back. Faces +Y, top toward +Z; pivot at the centre of the grip bar.

## Departures from the concept and the brief

1. **Upright boards, not radial ones** (same reason as the C2 shields: radial joints draw a wheel).
2. **No moss or peat staining** is painted in; the materials are pitted bronze, rust and dark wood only. It can be added in Unity or in a later pass.
3. **The rim is a plain rounded band without modelled chips**; its wear is in the texture.
4. **Chips are 1 to 2 cm deep** (the NOTES allow up to 3 cm); deeper ones made the blade read as a saw.
5. No trim sheets; scripted, baked detail; no LOD2 (both pieces are near 1k triangles).

## What a reference would have improved

- The Meshy guardian's hand and forearm sizes, to check the grip (0.2 m long, 5 cm across) and the strap spacing.
