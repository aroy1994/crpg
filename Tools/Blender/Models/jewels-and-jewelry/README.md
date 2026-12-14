# Jewels and jewelry (queue item C8)

**Scope: world.** 56 loose cut stones and 26 pieces of jewelry: 6 rings, 6 amulets, 5 brooches, 4 circlets, 5 crowns. Stones are opaque and painted (no see-through, no sparkle, no glow, nothing emissive). No amethyst, violet, diamond or blue-white stone. Settings are plain collars or four claws. Filigree is open S-curves and small beads only: no closed rings, no concentric patterns, no engraving, symbols or text. Brooches are solid plates or a bar.

Concept: `docs/art/concepts/world/blender/jewels-and-jewelry/` (NOTES.md and three sheets). The sheets are marked "Draft, not approved"; the queue lists the item as ready. Built 2026-12-14.

## What is here

`jewels-and-jewelry.blend`, `blend/`, `fbx/`, `glb/`, `textures/` (BaseColor, Normal, ORM per piece), `renders/`, `report/`. Rebuild with `bash run.sh` then `blender --background --python ../_lib/assemble.py -- .`. The scripts reuse `../sun-artifacts/common.py` and the kits under it; `common.py` here adds the gem cutter, settings, bands, wire, plates and cords.

## Loose stones (56)

Named `gem_<cut>_<colour>`. Cuts: round, oval, cushion, emerald, pear, cabochon, rose. Colours: ruby, emerald, amber, topaz, garnet, jade, onyx, sapphire (plain blue). Pivot at the centre of the girdle, table toward +Z. Each has a 256 px texture set. The low mesh is the exact cut (one triangle fan per facet); each facet is painted its own tone.

| Cut | Size mm (w x l x depth) | Tris LOD0 / LOD1 |
|---|---|---|
| round | 8 x 8 x 5 | 110 / 54 |
| oval | 7 x 10 x 5 | 110 / 54 |
| cushion | 8 x 8 x 5 | 110 / 54 |
| emerald (step cut, cut corners) | 7 x 10 x 4 | 92 / 46 |
| pear | 7 x 10 x 5 | 110 / 54 |
| cabochon (smooth dome, flat base) | 8 x 8 x 4 | 214 / 106 |
| rose (flat base, triangle-faceted dome) | 8 x 8 x 3 | 34 / 16 |

## Jewelry (26)

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| amulet_bone_tooth | 524 / 262 | 1024 | 0.08 x 0.01 x 0.24 | 12231 |
| amulet_caged_stone | 1148 / 574 | 1024 | 0.08 x 0.02 x 0.24 | 11310 |
| amulet_crescent_pearl | 636 / 318 | 1024 | 0.08 x 0.01 x 0.24 | 13070 |
| amulet_hex_ruby | 712 / 356 | 1024 | 0.08 x 0.01 x 0.23 | 11913 |
| amulet_shield_bronze | 676 / 338 | 1024 | 0.08 x 0.01 x 0.24 | 11466 |
| amulet_teardrop_emerald | 880 / 440 | 1024 | 0.08 x 0.01 x 0.24 | 12168 |
| brooch_bar_emerald | 1032 / 516 | 512 | 0.06 x 0.01 x 0.01 | 7590 |
| brooch_kite_amber | 444 / 222 | 512 | 0.04 x 0.01 x 0.06 | 6987 |
| brooch_leaf_gold | 260 / 130 | 512 | 0.05 x 0.00 x 0.04 | 8496 |
| brooch_round_garnet | 556 / 278 | 512 | 0.04 x 0.01 x 0.04 | 6915 |
| brooch_trefoil_ruby | 804 / 402 | 512 | 0.04 x 0.01 x 0.04 | 6656 |
| circlet_emerald_silver | 964 / 482 | 1024 | 0.17 x 0.18 x 0.01 | 6118 |
| circlet_filigree_garnet | 2016 / 1008 | 1024 | 0.17 x 0.18 x 0.02 | 8130 |
| circlet_leaf_bronze | 1792 / 896 | 1024 | 0.17 x 0.17 x 0.03 | 4765 |
| circlet_plain_gold | 576 / 288 | 1024 | 0.17 x 0.17 x 0.01 | 6648 |
| crown_filigree_garnet | 2772 / 1386 | 1024 | 0.18 x 0.19 x 0.13 | 4138 |
| crown_four_points | 704 / 352 | 1024 | 0.18 x 0.18 x 0.08 | 3655 |
| crown_leaf_bronze | 2704 / 1352 | 1024 | 0.19 x 0.19 x 0.06 | 3481 |
| crown_six_points_ruby | 3240 / 1620 | 1024 | 0.20 x 0.19 x 0.10 | 3165 |
| crown_tall_point_silver | 2248 / 1124 | 1024 | 0.19 x 0.19 x 0.15 | 3785 |
| ring_amber_bronze | 588 / 294 | 512 | 0.02 x 0.01 x 0.03 | 12175 |
| ring_plain_gold | 384 / 192 | 512 | 0.02 x 0.01 x 0.02 | 13385 |
| ring_ruby_silver | 644 / 322 | 512 | 0.02 x 0.01 x 0.02 | 14411 |
| ring_signet_gold | 512 / 256 | 512 | 0.02 x 0.01 x 0.02 | 12306 |
| ring_three_garnet | 1032 / 516 | 512 | 0.02 x 0.01 x 0.02 | 11020 |
| ring_twist_emerald | 904 / 452 | 512 | 0.02 x 0.00 x 0.03 | 14978 |

Amulet sizes include the cord loop (0.2 drop, about 0.5 round); the pendants are 20 to 45 mm.

| Group | Pieces | Pivot |
|---|---|---|
| Rings (18 mm inner diameter) | plain gold band; silver with a claw-set oval ruby; gold signet with a plain flat oval top; two twisted gold wires with a small emerald; bronze with a raised ridge and a domed amber; wide gold with three garnets | centre of the hole, axis along Y, top at +Z |
| Amulets | gold teardrop with a domed emerald; plain bronze shield; silver open crescent with a pearl, on a silver chain; grey stone in a cage of gold wire; plain bone tooth; gold hexagon with a domed ruby | top of the cord loop, hanging along -Z, face toward -Y |
| Brooches | round gold plate with a garnet; gold bar with three emeralds; silver kite plate with an amber; gold leaf with plain veins; bronze trefoil plate with a ruby | centre of the back, face toward -Y |
| Circlets (0.17 inner) | plain gold; silver with one emerald; bronze with sixteen leaf points; open gold filigree with six garnets | centre of the head opening on the base plane, +Z up, front toward -Y |
| Crowns (0.18 inner) | gold with four points; gold with six tall and six low points and rubies; bronze leaf wreath with ambers, open at the back; silver with a tall front point and emeralds; gold wire arches meeting under a plain round knob, with scrolls and a garnet | as circlets |

## Departures from the concept

1. **Stones are painted, not refractive.** Facet light and dark, and the highlight on cabochons, are painted into the base colour as the notes ask (opaque, no alpha). They will not flash as the camera moves.
2. **The silver chain is a plain cord-shaped strand**, not separate links. Links at this size would cost several thousand triangles for something two pixels wide in game.
3. **The filigree circlet is two wire rails joined by S-scrolls** rather than a pierced sheet, and has six scrolls and six garnets. It sits at 2016 triangles, 16 over the circlet budget.
4. **The arched crown** has six arches, one S-scroll between each pair of arches above the band, and one garnet on the front of the band. The sheet's finer scrollwork inside the arches was left out to stay in budget and readable.
5. **Set stones have no pavilion** (the hidden lower half is left off) and small ones use a simpler collar.
6. **Crown and circlet stones are domed cabochons** throughout, not faceted cuts, because facets vanish at 6 to 10 mm on a head-sized piece.
7. **Pendant cords hang as a closed loop** with no knot or clasp.

## Known limits

- Loose cabochons show a pale speck at the very top of the dome (a bake artifact at the pole), visible only in extreme close-up.
- Everything here is far smaller than anything else in the kits. At the game camera a ring is a few pixels; these are for inventory art, close-up loot shots and worn pieces. Texel density is therefore very high and maps could be halved without visible loss.
- Jade is the pale green of the sheet's hex and reads lighter than the other stones.
- `_lib/mk.py` changed in two small ways: the preview camera's near clip now scales down for tiny objects, and there is a `drop` preview view that frames whatever hangs at the bottom of a piece. Older kits are unaffected.

## What a reference would have improved

- A close drawing of the filigree pattern wanted on the circlet and the arched crown.
- Whether crowns should carry faceted or domed stones.
- How the amulet cords should close (knot, clasp, or left as a loop).
