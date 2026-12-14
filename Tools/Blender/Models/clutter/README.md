# Clutter (queue item C9)

**Scope: world.** 151 small props for dressing interiors, markets and workshops, from six concept sheets: tableware, food and cookware (27); books, scrolls and lights (22); tools, sacks and containers (27); coins, potions and bottles (27); alchemy gear, ingredients and workshop furniture (24); smithy props, tools, stock and finished goods (24). Nothing is lit, glowing or emissive: candles, lamps, the lantern, the torch, the brazier and the forge are all cold. Liquids are plain warm colours. No text, labels, marks or logos anywhere: books and letters are blank, coins are plain discs, wax seals are plain blobs. No Elder Age or Skarn motifs.

Concept: `docs/art/concepts/world/blender/clutter/` (NOTES.md and six sheets). The sheets are marked "Draft, not approved"; the queue lists the item as ready. Built 2026-12-14.

## What is here

`clutter.blend`, `blend/`, `fbx/`, `glb/`, `textures/` (BaseColor, Normal, ORM per piece), `renders/`, `report/`. Rebuild with `bash run.sh` then `blender --background --python ../_lib/assemble.py -- .`. The scripts reuse `../jewels-and-jewelry/common.py` and the kits under it. One file per sheet: `pieces_table.py`, `pieces_books.py`, `pieces_tools.py`, `pieces_coins.py`, `pieces_alchemy.py`, `pieces_smithy.py`.

Pivots follow the notes: ground props at the centre of the footprint with the lowest point at Z = 0 and the front toward -Y; table items at the centre of the base; hanging items (`herbs_hanging`, `drying_rack`) at the top of the hanger. 1 unit = 1 m, Y up on export. Every piece has LOD0 and LOD1; nothing is over 5k so there is no LOD2.

## Pieces

| Piece | Tris LOD0 / LOD1 | Texture | Size m (x, y, z) | px per m |
|---|---|---|---|---|
| alembic | 542 / 270 | 512 | 0.30 x 0.23 x 0.40 | 781 |
| anvil_on_stump | 340 / 170 | 1024 | 0.79 x 0.56 x 0.75 | 540 |
| apples_three | 474 / 236 | 512 | 0.16 x 0.10 x 0.15 | 1731 |
| axe_felling | 146 / 72 | 512 | 0.20 x 0.75 x 0.04 | 1123 |
| backpack | 440 / 220 | 512 | 0.37 x 0.33 x 0.47 | 380 |
| balance_scale | 612 / 306 | 512 | 0.40 x 0.12 x 0.30 | 1274 |
| bar_stock | 140 / 70 | 512 | 0.94 x 0.11 x 0.06 | 582 |
| barrel | 588 / 294 | 512 | 0.40 x 0.39 x 0.55 | 396 |
| basin_stone | 364 / 182 | 512 | 0.50 x 0.49 x 0.33 | 416 |
| basket_lidded | 364 / 182 | 512 | 0.36 x 0.35 x 0.34 | 611 |
| basket_open | 364 / 182 | 512 | 0.41 x 0.40 x 0.25 | 489 |
| bedroll | 200 / 100 | 512 | 0.55 x 0.20 x 0.21 | 601 |
| bellows | 568 / 284 | 1024 | 0.82 x 0.46 x 0.84 | 509 |
| blade_blank | 140 / 70 | 512 | 0.28 x 0.04 x 0.01 | 2981 |
| book_clasped | 168 / 84 | 512 | 0.15 x 0.22 x 0.04 | 822 |
| book_open | 160 / 80 | 512 | 0.40 x 0.33 x 0.03 | 591 |
| book_plain | 112 / 56 | 512 | 0.15 x 0.22 x 0.04 | 837 |
| book_small | 112 / 56 | 256 | 0.10 x 0.15 x 0.03 | 612 |
| book_stack | 336 / 168 | 512 | 0.18 x 0.24 x 0.12 | 492 |
| bottle_clear | 282 / 140 | 512 | 0.08 x 0.08 x 0.29 | 1619 |
| bottle_wicker | 426 / 212 | 512 | 0.15 x 0.15 x 0.28 | 950 |
| bottle_wine_green | 240 / 120 | 512 | 0.07 x 0.07 x 0.30 | 1650 |
| bowl_clay | 308 / 154 | 512 | 0.15 x 0.15 x 0.08 | 1523 |
| bowl_powder | 300 / 150 | 512 | 0.16 x 0.16 x 0.07 | 1321 |
| bowl_wood | 308 / 154 | 512 | 0.20 x 0.20 x 0.09 | 1195 |
| brazier_iron | 790 / 394 | 512 | 0.40 x 0.30 x 0.19 | 672 |
| bucket | 460 / 230 | 512 | 0.30 x 0.35 x 0.30 | 511 |
| cabbage | 604 / 302 | 512 | 0.23 x 0.23 x 0.14 | 860 |
| candelabra_iron | 748 / 374 | 512 | 0.25 x 0.12 x 0.28 | 1474 |
| candle_dish_clay | 450 / 224 | 256 | 0.16 x 0.16 x 0.11 | 701 |
| candlestick_brass | 354 / 176 | 512 | 0.10 x 0.09 x 0.23 | 2007 |
| candlestick_iron | 354 / 176 | 512 | 0.10 x 0.09 x 0.21 | 2027 |
| carrots_bunch | 368 / 184 | 512 | 0.06 x 0.29 x 0.04 | 1760 |
| cauldron_small | 816 / 408 | 512 | 0.35 x 0.35 x 0.41 | 535 |
| chain_length | 840 / 420 | 512 | 0.52 x 0.04 x 0.04 | 2125 |
| chamberstick_pewter | 614 / 306 | 512 | 0.21 x 0.16 x 0.12 | 1554 |
| cheese_wedge | 44 / 22 | 256 | 0.10 x 0.13 x 0.09 | 929 |
| cheese_wheel | 160 / 80 | 512 | 0.28 x 0.28 x 0.10 | 924 |
| chest_wood | 280 / 140 | 1024 | 0.71 x 0.42 x 0.41 | 416 |
| chisel | 100 / 50 | 256 | 0.03 x 0.24 x 0.03 | 1653 |
| coal_heap | 654 / 326 | 512 | 0.29 x 0.29 x 0.18 | 617 |
| coin_box | 84 / 42 | 512 | 0.20 x 0.13 x 0.10 | 1012 |
| coin_copper | 100 / 50 | 128 | 0.03 x 0.02 x 0.00 | 3153 |
| coin_gold | 100 / 50 | 128 | 0.03 x 0.02 x 0.00 | 3153 |
| coin_heap_copper | 1960 / 980 | 512 | 0.09 x 0.09 x 0.02 | 2461 |
| coin_pile_mixed | 1820 / 910 | 512 | 0.10 x 0.11 x 0.02 | 2554 |
| coin_silver | 100 / 50 | 128 | 0.03 x 0.02 x 0.00 | 3153 |
| coin_stack_gold | 500 / 250 | 256 | 0.03 x 0.03 x 0.01 | 2820 |
| crate_large | 448 / 224 | 1024 | 0.60 x 0.45 x 0.41 | 529 |
| crate_open | 168 / 84 | 512 | 0.45 x 0.49 x 0.34 | 316 |
| crate_small | 448 / 224 | 512 | 0.35 x 0.35 x 0.36 | 352 |
| crucible_tongs | 248 / 124 | 512 | 0.28 x 0.09 x 0.09 | 1706 |
| dish_bone_feather | 374 / 186 | 512 | 0.24 x 0.23 x 0.04 | 1202 |
| drying_rack | 3180 / 1590 | 1024 | 0.66 x 0.14 x 0.68 | 1148 |
| file_rasp | 76 / 38 | 512 | 0.25 x 0.02 x 0.02 | 3539 |
| fish_on_board | 244 / 122 | 512 | 0.42 x 0.20 x 0.07 | 823 |
| flask_on_stand | 400 / 200 | 512 | 0.22 x 0.16 x 0.30 | 1037 |
| flask_stoneware | 282 / 140 | 512 | 0.12 x 0.12 x 0.20 | 1689 |
| forge_hearth | 410 / 204 | 2048 | 1.36 x 1.06 x 1.90 | 464 |
| fork_pewter | 352 / 176 | 256 | 0.02 x 0.18 x 0.00 | 3090 |
| fowl_on_plate | 1032 / 516 | 512 | 0.28 x 0.28 x 0.13 | 826 |
| funnel_glass | 144 / 72 | 256 | 0.12 x 0.12 x 0.14 | 1063 |
| goblet_pewter | 312 / 156 | 512 | 0.09 x 0.09 x 0.17 | 1732 |
| grindstone | 344 / 172 | 1024 | 0.53 x 0.44 x 0.70 | 808 |
| hammer | 146 / 72 | 512 | 0.11 x 0.30 x 0.03 | 2105 |
| hammer_smith | 48 / 24 | 512 | 0.35 x 0.12 x 0.05 | 1727 |
| handles_pair | 352 / 176 | 512 | 0.10 x 0.16 x 0.04 | 2818 |
| hay_bale | 84 / 42 | 512 | 0.80 x 0.46 x 0.37 | 271 |
| herb_bundle | 1152 / 576 | 512 | 0.12 x 0.26 x 0.11 | 1295 |
| herbs_hanging | 1166 / 582 | 512 | 0.12 x 0.12 x 0.28 | 1346 |
| hinge_strap | 208 / 104 | 512 | 0.22 x 0.08 x 0.01 | 2385 |
| hoe | 122 / 60 | 512 | 0.17 x 1.40 x 0.13 | 923 |
| hook_s | 166 / 82 | 256 | 0.07 x 0.14 x 0.01 | 1942 |
| hook_wall | 166 / 82 | 256 | 0.07 x 0.14 x 0.01 | 2406 |
| horseshoe | 204 / 102 | 256 | 0.13 x 0.14 x 0.01 | 1527 |
| horseshoes_pair | 408 / 204 | 512 | 0.18 x 0.17 x 0.03 | 2160 |
| ingot_stack | 168 / 84 | 512 | 0.22 x 0.21 x 0.12 | 793 |
| inkpot_quill | 420 / 210 | 512 | 0.14 x 0.06 x 0.24 | 2206 |
| jar_clay_lidded | 288 / 144 | 512 | 0.14 x 0.14 x 0.15 | 1554 |
| jar_clay_tall | 776 / 388 | 512 | 0.34 x 0.27 x 0.40 | 513 |
| jar_glass_corked | 258 / 128 | 512 | 0.10 x 0.10 x 0.18 | 1485 |
| jar_herbs_glass | 258 / 128 | 512 | 0.10 x 0.10 x 0.20 | 1411 |
| jar_powder | 348 / 174 | 512 | 0.16 x 0.16 x 0.16 | 1109 |
| joint_on_plate | 476 / 238 | 512 | 0.29 x 0.28 x 0.11 | 919 |
| jug_clay | 656 / 328 | 512 | 0.19 x 0.16 x 0.22 | 916 |
| jug_stoneware | 640 / 320 | 512 | 0.21 x 0.17 x 0.25 | 807 |
| kettle_copper | 592 / 296 | 512 | 0.27 x 0.20 x 0.26 | 1076 |
| knife_table | 220 / 110 | 256 | 0.02 x 0.21 x 0.00 | 2371 |
| ladle_iron | 340 / 170 | 256 | 0.36 x 0.09 x 0.15 | 1168 |
| lantern_iron | 296 / 148 | 512 | 0.13 x 0.13 x 0.28 | 828 |
| letter_sealed | 88 / 44 | 256 | 0.14 x 0.10 x 0.01 | 1144 |
| loaf_round | 144 / 72 | 512 | 0.21 x 0.20 x 0.11 | 1302 |
| mallet | 134 / 66 | 256 | 0.12 x 0.30 x 0.08 | 806 |
| mortar_pestle | 358 / 178 | 512 | 0.16 x 0.15 x 0.15 | 1299 |
| mug_pewter | 412 / 206 | 512 | 0.12 x 0.09 x 0.11 | 1571 |
| mushroom_box | 696 / 348 | 512 | 0.26 x 0.21 x 0.08 | 620 |
| oil_lamp_clay | 252 / 126 | 256 | 0.14 x 0.12 x 0.04 | 1020 |
| padlock_key | 252 / 126 | 512 | 0.13 x 0.11 x 0.03 | 2763 |
| pan_iron | 412 / 206 | 512 | 0.48 x 0.28 x 0.06 | 975 |
| parchment_sheet | 140 / 70 | 512 | 0.30 x 0.22 x 0.01 | 1116 |
| pickaxe | 184 / 92 | 512 | 0.52 x 0.90 x 0.05 | 998 |
| pitchfork | 190 / 94 | 512 | 0.18 x 1.50 x 0.04 | 1020 |
| plane_wood | 372 / 186 | 512 | 0.07 x 0.25 x 0.10 | 1319 |
| plate_pewter | 352 / 176 | 512 | 0.26 x 0.26 x 0.02 | 1200 |
| plate_wood | 288 / 144 | 512 | 0.24 x 0.24 x 0.03 | 1291 |
| pot_clay_lidded | 572 / 286 | 512 | 0.33 x 0.24 x 0.23 | 897 |
| pot_glazed | 360 / 180 | 512 | 0.15 x 0.15 x 0.14 | 1136 |
| pot_iron | 578 / 288 | 512 | 0.33 x 0.31 x 0.31 | 614 |
| potion_cone_yellow | 258 / 128 | 256 | 0.07 x 0.07 x 0.12 | 1336 |
| potion_pear_yellow | 282 / 140 | 256 | 0.05 x 0.05 x 0.09 | 2026 |
| potion_round_amber | 282 / 140 | 256 | 0.08 x 0.08 x 0.11 | 1283 |
| potion_round_red | 282 / 140 | 256 | 0.08 x 0.08 x 0.11 | 1283 |
| potion_round_red_large | 282 / 140 | 256 | 0.10 x 0.10 x 0.14 | 1069 |
| potion_stout_dark | 258 / 128 | 256 | 0.07 x 0.07 x 0.14 | 1089 |
| potion_stout_green | 258 / 128 | 256 | 0.07 x 0.07 x 0.14 | 1089 |
| potion_tall_amber | 258 / 128 | 256 | 0.03 x 0.03 x 0.12 | 1727 |
| potion_vial_empty | 258 / 128 | 256 | 0.03 x 0.03 x 0.09 | 2302 |
| pouch_cloth | 202 / 100 | 512 | 0.12 x 0.11 x 0.12 | 1880 |
| punches_three | 204 / 102 | 512 | 0.09 x 0.18 x 0.02 | 2566 |
| purse_open | 756 / 378 | 512 | 0.15 x 0.15 x 0.08 | 1376 |
| quench_trough | 280 / 140 | 1024 | 1.00 x 0.40 x 0.50 | 395 |
| retort_glass | 332 / 166 | 512 | 0.22 x 0.17 x 0.24 | 1143 |
| roots_on_cloth | 166 / 82 | 512 | 0.26 x 0.24 x 0.03 | 974 |
| rope_coil | 752 / 376 | 512 | 0.42 x 0.38 x 0.15 | 616 |
| sack_seeds | 324 / 162 | 512 | 0.22 x 0.22 x 0.16 | 842 |
| sack_slumped | 324 / 162 | 512 | 0.53 x 0.35 x 0.24 | 554 |
| sack_tied | 264 / 132 | 512 | 0.40 x 0.34 x 0.55 | 525 |
| satchel | 280 / 140 | 512 | 0.33 x 0.12 x 0.30 | 621 |
| sausages_string | 480 / 240 | 512 | 0.17 x 0.29 x 0.03 | 1666 |
| saw | 88 / 44 | 512 | 0.11 x 0.60 x 0.02 | 1225 |
| scroll_case | 308 / 154 | 512 | 0.10 x 0.40 x 0.10 | 991 |
| scroll_roll | 224 / 112 | 512 | 0.05 x 0.37 x 0.05 | 1762 |
| scroll_tied | 220 / 110 | 512 | 0.10 x 0.30 x 0.05 | 1834 |
| scrolls_bundle | 640 / 319 | 512 | 0.10 x 0.38 x 0.09 | 1037 |
| shelf_unit | 244 / 122 | 1024 | 0.90 x 0.31 x 1.60 | 308 |
| shovel | 226 / 112 | 512 | 0.20 x 1.10 x 0.04 | 887 |
| slate_tablet | 140 / 70 | 512 | 0.18 x 0.25 x 0.01 | 1137 |
| sledge | 48 / 24 | 512 | 0.80 x 0.18 x 0.07 | 1003 |
| spikes_bundle | 60 / 30 | 512 | 0.20 x 0.07 x 0.03 | 2147 |
| spoon_pewter | 220 / 110 | 256 | 0.03 x 0.17 x 0.00 | 2842 |
| spoon_wood | 220 / 110 | 256 | 0.04 x 0.18 x 0.01 | 2129 |
| stool | 240 / 120 | 512 | 0.34 x 0.34 x 0.45 | 579 |
| strongbox_iron | 140 / 70 | 512 | 0.51 x 0.38 x 0.31 | 299 |
| tankard_wood | 444 / 222 | 512 | 0.15 x 0.11 x 0.13 | 1260 |
| tongs_smith | 176 / 88 | 512 | 0.50 x 0.08 x 0.03 | 1903 |
| torch_unlit | 432 / 216 | 512 | 0.11 x 0.56 x 0.11 | 1237 |
| tripod_pot | 510 / 254 | 512 | 0.21 x 0.21 x 0.25 | 865 |
| waterskin | 236 / 118 | 512 | 0.34 x 0.20 x 0.12 | 1073 |
| work_bench_vise | 396 / 198 | 1024 | 1.40 x 0.76 x 0.93 | 392 |
| work_table | 296 / 148 | 1024 | 1.20 x 0.60 x 0.85 | 392 |
| writing_desk | 224 / 112 | 1024 | 0.90 x 0.53 x 1.03 | 308 |

## Departures from the concept

1. **One texture set per piece, not shared atlases.** The notes suggest 25 to 40 items per 2K atlas. This pipeline bakes each piece on its own (128 to 512 px for small items, 1K for furniture, 2K for the forge). Packing into atlases is a later step if draw calls matter.
2. **Glass is painted and opaque** with a faint grey-green tint; potion liquid is a painted band of colour on the bottle. There is no see-through glass and no separate liquid mesh.
3. **Dropped or merged items:** the horn lantern (sheet 2), and a few near-duplicates on sheets 1 and 3. Sheet 4's nine potions and nine bottles and jars, sheet 5's 24 items and sheet 6's 24 items are all built.
4. **Simplified shapes:** the saw has no cut teeth; herb bundles are fans of flat ragged sprigs, not individual leaves; mushrooms, seeds and coals are small lumps; the chain is ten open links; the padlock has no keyhole; the balance pans hang on straight wires; the bellows have no pull rope; the vise is two jaw blocks and a screw.
5. **The forge hearth has a plain brick base** (no wood store arch under it) and a plain tapered stone hood.
6. **The stone basin is 0.5 m across at the rim** (0.35 inside) so that it reads beside the furniture.
7. **Coins are 8 to 10 sided** to stay inside 30 to 100 triangles; piles are 26 to 28 separate coins.
8. **The torch head** is a plain wrapped bundle and reads a little like a paddle from above.

9. **Over budget:** `drying_rack` is 3,180 triangles (alchemy budget tops out at 2,500) because it carries five herb bundles.

## Known limits

- Round potion flasks pick up a pale reflection on their lower half in the preview renders; the texture itself is the liquid colour.
- Thin parts (book covers, the letter, the rag under the roots) are 3 to 4 mm slabs; from a low camera their edges look sharp.
- Herb bundles are the weakest pieces in the set and are the first candidates for a second pass.

## For the owner

Pictures that would have helped: a real blacksmith's leg vise and bellows frame, and how you want potions to look in the inventory against the world (painted glass as here, or true transparent glass with a liquid mesh, which costs a transparent material per bottle).
