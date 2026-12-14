# Weapons by tier (queue item C1)

**Scope: world.** Plain soldiers' and hunters' weapons in four quality tiers, with one Blackwood Company crossbow and one Hollow Banner mace. No Elder Age or Skarn motifs, no glow, no text or runes. Pommels are solid (no ring pommels); masterwork engraving is straight lines and short strokes only.

Concept: `docs/art/concepts/world/blender/weapons-by-tier/` (sheets 1 to 5, NOTES.md). The sheets are marked "Draft, not approved"; the queue lists the item as ready. Built 2026-12-13.

## What is here

Same layout as the other kits: `weapons-by-tier.blend`, `blend/`, `fbx/`, `glb/`, `textures/` (BaseColor, Normal, ORM per piece), `renders/` (per piece: three-quarter, top-down, beside the 1.8 m figure; plus `_level.png` and `_close.png` of the whole set), `report/`. Rebuild with `bash run.sh` then `blender --background --python ../_lib/assemble.py -- .`.

51 pieces. Four tiers (crude, common, fine, masterwork) of: dagger, short sword, arming sword, great sword, battle axe, war mace, spear. Common and masterwork: halberd, glaive. Common only: hand axe, great axe, warhammer, maul, short bow, long bow, light and heavy crossbow. Variants: `crossbow_blackwood`, `mace_hollow_banner`. Also `scabbard_short`, three arrows, a bolt, and the quiver empty and with 6, 12 and 24 arrows.

## Tiers

| Tier | Blade / head | Fittings | Grip |
|---|---|---|---|
| crude | dark lumpy iron, uneven edge | same iron, lump pommel; heads lashed on with cord | cord |
| common | clean iron, fuller on swords | iron, rounded pommel, straight guard | leather bands |
| fine | steel | bronze guard, pommel and bands | leather bands |
| masterwork | bright steel, engraved border lines | bronze guard, steel pommel, gold bands | dark leather, cross-stitched |

## Pieces

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| arrow_blunt | 70 | 512 | 0.03 x 0.75 x 0.03 | 2535 |
| arrow_bodkin | 44 | 512 | 0.03 x 0.75 x 0.03 | 2619 |
| arrow_broadhead | 96 | 512 | 0.03 x 0.75 x 0.03 | 2598 |
| axe_battle_common | 338 / 168 | 1024 | 0.20 x 0.83 x 0.05 | 2135 |
| axe_battle_crude | 250 / 124 | 1024 | 0.20 x 0.82 x 0.04 | 2205 |
| axe_battle_fine | 530 / 264 | 1024 | 0.20 x 0.83 x 0.05 | 2090 |
| axe_battle_masterwork | 530 / 264 | 1024 | 0.20 x 0.83 x 0.05 | 2090 |
| axe_great | 338 / 168 | 2048 | 0.28 x 1.57 x 0.06 | 2988 |
| axe_hand | 338 / 168 | 1024 | 0.14 x 0.47 x 0.05 | 2793 |
| bolt | 40 | 512 | 0.03 x 0.40 x 0.02 | 3150 |
| bow_long | 344 / 172 | 2048 | 0.22 x 1.80 x 0.04 | 3946 |
| bow_short | 344 / 172 | 1024 | 0.17 x 1.10 x 0.03 | 2647 |
| crossbow_blackwood | 546 / 272 | 2048 | 0.80 x 0.90 x 0.09 | 3127 |
| crossbow_heavy | 524 / 262 | 2048 | 0.80 x 0.90 x 0.09 | 3172 |
| crossbow_light | 496 / 248 | 2048 | 0.60 x 0.70 x 0.09 | 3896 |
| dagger_common | 288 / 144 | 1024 | 0.08 x 0.29 x 0.03 | 5488 |
| dagger_crude | 296 / 148 | 1024 | 0.10 x 0.30 x 0.03 | 5199 |
| dagger_fine | 540 / 270 | 1024 | 0.09 x 0.30 x 0.03 | 4760 |
| dagger_masterwork | 652 / 326 | 1024 | 0.09 x 0.30 x 0.03 | 4677 |
| glaive_common | 372 / 186 | 2048 | 0.17 x 2.01 x 0.04 | 3401 |
| glaive_masterwork | 564 / 282 | 2048 | 0.17 x 2.01 x 0.05 | 3174 |
| halberd_common | 526 / 262 | 2048 | 0.30 x 2.11 x 0.04 | 3068 |
| halberd_masterwork | 718 / 358 | 2048 | 0.30 x 2.11 x 0.05 | 2898 |
| mace_hollow_banner | 694 / 346 | 1024 | 0.12 x 0.67 x 0.11 | 1865 |
| mace_war_common | 566 / 282 | 1024 | 0.11 x 0.67 x 0.09 | 2047 |
| mace_war_crude | 238 / 119 | 1024 | 0.12 x 0.68 x 0.11 | 2270 |
| mace_war_fine | 802 / 400 | 1024 | 0.10 x 0.67 x 0.10 | 1954 |
| mace_war_masterwork | 846 / 422 | 1024 | 0.11 x 0.67 x 0.11 | 1905 |
| maul | 330 / 164 | 2048 | 0.25 x 1.21 x 0.12 | 2625 |
| quiver_12 | 576 / 288 | 1024 | 0.12 x 0.13 x 0.74 | 1279 |
| quiver_24 | 816 / 408 | 1024 | 0.12 x 0.13 x 0.74 | 1102 |
| quiver_6 | 456 / 228 | 1024 | 0.12 x 0.13 x 0.74 | 1409 |
| quiver_empty | 336 / 168 | 1024 | 0.12 x 0.13 x 0.55 | 1586 |
| scabbard_short | 416 / 208 | 1024 | 0.06 x 0.53 x 0.03 | 2603 |
| spear_common | 390 / 194 | 2048 | 0.05 x 1.91 x 0.04 | 3693 |
| spear_crude | 286 / 142 | 2048 | 0.07 x 1.90 x 0.04 | 3558 |
| spear_fine | 550 / 274 | 2048 | 0.05 x 1.91 x 0.04 | 3617 |
| spear_masterwork | 550 / 274 | 2048 | 0.05 x 1.91 x 0.04 | 3617 |
| sword_arming_common | 288 / 144 | 1024 | 0.18 x 0.94 x 0.05 | 2699 |
| sword_arming_crude | 296 / 148 | 1024 | 0.21 x 0.94 x 0.06 | 2604 |
| sword_arming_fine | 540 / 270 | 1024 | 0.19 x 0.95 x 0.04 | 2536 |
| sword_arming_masterwork | 652 / 326 | 1024 | 0.19 x 0.95 x 0.04 | 2512 |
| sword_great_common | 288 / 144 | 2048 | 0.27 x 1.44 x 0.06 | 4017 |
| sword_great_crude | 296 / 148 | 2048 | 0.30 x 1.44 x 0.07 | 3950 |
| sword_great_fine | 540 / 270 | 2048 | 0.28 x 1.45 x 0.05 | 3813 |
| sword_great_masterwork | 652 / 326 | 2048 | 0.28 x 1.45 x 0.05 | 3784 |
| sword_short_common | 288 / 144 | 1024 | 0.14 x 0.59 x 0.04 | 3537 |
| sword_short_crude | 296 / 148 | 1024 | 0.16 x 0.59 x 0.04 | 3387 |
| sword_short_fine | 540 / 270 | 1024 | 0.14 x 0.60 x 0.04 | 3262 |
| sword_short_masterwork | 652 / 326 | 1024 | 0.14 x 0.60 x 0.04 | 3217 |
| warhammer | 394 / 196 | 1024 | 0.21 x 0.71 x 0.05 | 2272 |

## Pivots and orientation

- Held weapons: pivot at the grip centre, long axis +Y (tip or head toward +Y), blade flats toward +Z and −Z. Axe and glaive edges face +X.
- Spears and polearms: pivot 0.75 to 0.8 m up from the butt, where the rear hand holds.
- Bows: pivot at the grip; the bow stands along Y, limbs curve back toward −X, where the string is.
- Crossbows: pivot at the fore-grip under the lock; they shoot along +Y, the bow lies along X, top toward +Z. Unspanned, no bolt.
- Arrows and bolt: pivot at the nock, point toward +Y.
- Quivers: pivot at the bottom centre, standing along +Z.
- `scabbard_short`: pivot at the centre of its mouth, tip toward +Y. A short sword moved 0.065 m back along Y sits sheathed.

## Departures from the concept and the brief

1. **Triangle counts are below the NOTES' ranges** (swords 250 to 650 against 900 to 2000, for example). The silhouettes hold at game distance; say if you want heavier meshes.
2. **No LOD2 and, for arrows and the bolt, no LOD1**; nothing is over 2k.
3. **No trim sheets**; each piece has its own 1K map (2K on the long pieces, 512 on arrows). Detail is scripted and baked, not sculpted.
4. **The great axe is the battle axe scaled up** (as the NOTES allow), common tier only.
5. **Faction marks:** the Blackwood crossbow carries a small flat silver raven on each side of the butt, built from simple angular shapes, and thin red lines along the stock. The Hollow Banner mace has no emblem: old red-brown paint, a red cloth grip and a pale bare band where a mark was cut away. Both wait on the "no logos" question the NOTES flag.
6. **The crossbow stirrup is a squared loop**, not a round one, to stay clear of ring shapes.
7. **Masterwork engraving is fine and reads only close up.**
8. **Bowstrings and crossbow strings are thin solid rods**; they will not bend when drawn.

## What a reference would have improved

- The Unity hand, back and hip socket positions, to confirm pivots (especially polearms, bows and the scabbard).
- An approved raven silhouette as a flat vector shape.
- Whether tiers beyond common are wanted for the hand axe, hammers, bows and crossbows.
