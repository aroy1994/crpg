# Staves and wands (queue item C4)

**Scope: world.** Six staves and five wands. No Elder Age or Skarn motifs. Carving is straight engraved bands and plain lozenges only; no spirals, knotwork, runes or letters. Gems sit in open claw prongs, never a ring. No glow meshes; warm gem colours only (amber, emerald green, ruby red).

Concept: `docs/art/concepts/world/blender/staves-and-wands/` (sheet 1, NOTES.md). The sheet is marked "Draft, not approved"; the queue lists the item as ready. Built 2026-12-14.

## What is here

`staves-and-wands.blend`, `blend/`, `fbx/`, `glb/`, `textures/` (BaseColor, Normal, ORM per piece; Emission as well on the three gem pieces), `renders/`, `report/`. Rebuild with `bash run.sh` then `blender --background --python ../_lib/assemble.py -- .`. The scripts reuse `../weapons-magic/` and `../weapons-by-tier/`, so those folders must be present.

## Pieces

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| staff_carved | 252 / 126 | 2048 | 0.04 x 1.75 x 0.04 | 3642 |
| staff_forked | 508 / 254 | 2048 | 0.18 x 1.55 x 0.06 | 3372 |
| staff_ornate | 784 / 392 | 2048 | 0.05 x 1.81 x 0.05 | 3154 |
| staff_shod | 276 / 138 | 2048 | 0.05 x 1.70 x 0.05 | 3639 |
| staff_walking | 188 / 94 | 2048 | 0.05 x 1.60 x 0.05 | 3941 |
| staff_wrapped | 348 / 174 | 2048 | 0.05 x 1.65 x 0.05 | 3270 |
| wand_bone | 192 / 96 | 512 | 0.02 x 0.30 x 0.02 | 3560 |
| wand_brass | 316 / 158 | 512 | 0.02 x 0.30 x 0.02 | 3355 |
| wand_gem | 380 / 190 | 512 | 0.02 x 0.33 x 0.02 | 3253 |
| wand_ornate | 612 / 306 | 512 | 0.02 x 0.35 x 0.02 | 2815 |
| wand_wood | 164 / 82 | 512 | 0.02 x 0.32 x 0.02 | 3564 |

| Piece | Length m | Notes |
|---|---|---|
| staff_walking | 1.60 | plain peeled pole, slightly crooked |
| staff_shod | 1.70 | iron spike shoe |
| staff_forked | 1.55 | natural fork, leather lashing below it, one branch stub |
| staff_wrapped | 1.65 | long leather grip with a band at each end |
| staff_carved | 1.75 | club head, groups of engraved bands, rows of lozenges on two sides |
| staff_ornate | 1.80 | dark shaft, bronze shoe and bands, leather grip, amber gem in four bronze prongs |
| wand_bone | 0.30 | knobbly bone, four straight notches |
| wand_wood | 0.32 | dark twig |
| wand_brass | 0.30 | brass cap at each end |
| wand_gem | 0.33 | emerald in four prongs |
| wand_ornate | 0.35 | bronze butt cap and bands, ruby in four prongs |

## Pivots

- Staves: grip point at the origin (one third up from the foot; the leather grip on the ornate staff), head toward +Y.
- Wands: grip centre at the origin (0.07 m from the butt), tip toward +Y.

## Emissive

Only the three gems emit, in their own colour, at material strength 1.0 (the NOTES' cap). It is optional: leave the Emission map unassigned in Unity for no glow.

## Departures from the concept and the brief

1. **Triangle counts are below the NOTES' ranges** (staves 188 to 784, wands 164 to 612). These are thin sticks seen from the game camera; the detail is in the baked maps.
2. **Staves use 2K maps**, not 1K, because a 1.8 m staff on a 1K map falls well under the texel density target. Wands use 512 px maps.
3. **Ornate staff is plainer than the sheet**: no engraved panels on the shaft, and no gem set into the collar. The gold lozenges I tried on the shaft baked into a shape that could be read as a letter, so I removed them.
4. **Fittings on the wands are plain**: the sheet's engraved lozenge rows on the brass caps are left off at this size.
5. **Gems are six-sided cut stones** like the magic weapons', not the sheet's rounder faceted stones.
6. No LOD2 and no trim sheets.

## What a reference would have improved

- Which staff or wand goes with which game item, so the right ones get the gems and colours.
- Whether the gems should glow at all (same open question as the magic weapons).
