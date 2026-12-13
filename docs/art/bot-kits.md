# The bot computer's kits in Unity (W-1)

Made by **CRPG > Art > Import Bot Kits** (`Code/Editor/BotKitImporter.cs`). Sizes are Unity's, in metres (1 unit = 1 m). "Pivot" is where the bottom-centre of the piece sits relative to its origin. None of the pieces has colliders: add them when a piece goes into a real scene.

## Skarn

### barrow-no-one-enters

`Assets/_Project/Art/Generated/Bot/Skarn/barrow-no-one-enters`. Pieces: 5, triangles in all: 26,962.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| barrow-cutaway-section | 9.51 × 3.73 × 18.04 | 4.29, -0.05, -0.24 | 6,572 | M_barrow_cutaway_section (T_barrow_cutaway_section_BaseColor, T_barrow_cutaway_section_Normal) | none |
| barrow-mound-closed-exterior | 18.53 × 3.78 × 18.04 | -0.22, -0.05, -0.24 | 7,202 | M_barrow_mound_closed (T_barrow_mound_closed_BaseColor, T_barrow_mound_closed_Normal) | none |
| barrow-mound-open-walkable | 18.53 × 3.78 × 18.04 | -0.22, -0.05, -0.24 | 6,900 | M_barrow_mound_open (T_barrow_mound_open_BaseColor, T_barrow_mound_open_Normal) | none |
| barrow-offerings-set | 2.67 × 1.36 × 1.04 | -0.55, 0.00, 0.00 | 676 | M_barrow_offerings (T_barrow_offerings_BaseColor, T_barrow_offerings_Normal) | none |
| barrow-passage-chamber-lining | 3.50 × 2.30 × 6.80 | 0.00, 0.00, 1.90 | 5,612 | M_barrow_passage_chamber (T_barrow_passage_chamber_BaseColor, T_barrow_passage_chamber_Normal) | none |

### skarn-hall

`Assets/_Project/Art/Generated/Bot/Skarn/skarn-hall`. Pieces: 3, triangles in all: 2,504.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| skarn-hall-building | 16.40 × 7.22 × 7.97 | 0.00, 0.00, 0.00 | 1,468 | M_skarn_hall_building (T_skarn_hall_building_BaseColor, T_skarn_hall_building_Normal) | none |
| skarn-hall-door | 0.22 × 1.93 × 1.08 | -0.07, 0.00, -0.54 | 116 | M_skarn_hall_door (T_skarn_hall_door_BaseColor, T_skarn_hall_door_Normal) | none |
| skarn-hall-snowdrift-windward | 15.80 × 0.91 × 1.90 | 0.00, -0.02, 4.40 | 920 | M_skarn_hall_snowdrift (T_skarn_hall_snowdrift_BaseColor, T_skarn_hall_snowdrift_Normal) | none |

### skarn-longship

`Assets/_Project/Art/Generated/Bot/Skarn/skarn-longship`. Pieces: 2, triangles in all: 8,616.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| skarn-longship-hull | 15.14 × 3.69 × 3.92 | 0.00, 0.00, 0.00 | 7,968 | M_skarn_longship_hull (T_skarn_longship_hull_BaseColor, T_skarn_longship_hull_Normal) | none |
| skarn-longship-mast-sail-rig | 14.52 × 9.58 × 7.00 | 0.00, 0.56, 0.00 | 648 | M_skarn_longship_mast_sail_rig (T_skarn_longship_mast_sail_rig_BaseColor, T_skarn_longship_mast_sail_rig_Normal) | pivot is 0.56 m from the bottom (not on the ground) |

### skarn-props

`Assets/_Project/Art/Generated/Bot/Skarn/skarn-props`. Pieces: 8, triangles in all: 2,700.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| skarn-prop-boat-shed-doors | 2.60 × 2.30 × 0.22 | 0.00, 0.00, 0.01 | 292 | M_skarn_prop_boat_shed_doors (T_skarn_prop_boat_shed_doors_BaseColor, T_skarn_prop_boat_shed_doors_Normal) | none |
| skarn-prop-fire-basket | 0.84 × 1.10 × 0.82 | 0.00, 0.00, 0.00 | 436 | M_skarn_prop_fire_basket (T_skarn_prop_fire_basket_BaseColor, T_skarn_prop_fire_basket_Normal) | none |
| skarn-prop-fish-drying-rack | 2.20 × 1.92 × 1.08 | 0.00, -0.01, 0.00 | 396 | M_skarn_prop_fish_rack (T_skarn_prop_fish_rack_BaseColor, T_skarn_prop_fish_rack_Normal) | none |
| skarn-prop-high-seat | 0.86 × 1.55 × 0.61 | 0.00, 0.00, 0.00 | 152 | M_skarn_prop_high_seat (T_skarn_prop_high_seat_BaseColor, T_skarn_prop_high_seat_Normal) | none |
| skarn-prop-sail-rolled-on-yard | 3.20 × 0.62 × 0.61 | 0.00, 0.00, 0.03 | 500 | M_skarn_prop_sail_roll (T_skarn_prop_sail_roll_BaseColor, T_skarn_prop_sail_roll_Normal) | none |
| skarn-prop-sea-chest | 1.10 × 0.56 × 0.62 | 0.00, 0.00, 0.02 | 256 | M_skarn_prop_sea_chest (T_skarn_prop_sea_chest_BaseColor, T_skarn_prop_sea_chest_Normal) | none |
| skarn-prop-sledge | 2.31 × 0.56 × 0.76 | -0.16, 0.00, 0.00 | 350 | M_skarn_prop_sledge (T_skarn_prop_sledge_BaseColor, T_skarn_prop_sledge_Normal) | none |
| skarn-prop-standing-stone | 0.96 × 2.22 × 0.56 | 0.00, 0.00, 0.00 | 318 | M_skarn_prop_standing_stone (T_skarn_prop_standing_stone_BaseColor, T_skarn_prop_standing_stone_Normal) | none |

## Ravenhold

### blackwood-hall-furniture

`Assets/_Project/Art/Generated/Bot/Ravenhold/blackwood-hall-furniture`. Pieces: 6, triangles in all: 2,478.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| blackwood-banner-stand | 1.30 × 2.40 × 0.40 | 0.00, 0.00, 0.00 | 396 |  | none |
| blackwood-candle-stand | 0.44 × 1.50 × 0.50 | -0.07, 0.00, 0.00 | 370 |  | none |
| blackwood-high-chair | 0.57 × 1.35 × 0.55 | 0.00, 0.00, 0.00 | 368 |  | none |
| blackwood-long-table | 3.00 × 0.78 × 1.00 | 0.00, 0.00, 0.00 | 712 |  | none |
| blackwood-stone-hearth | 2.50 × 2.00 × 1.23 | 0.00, 0.00, 0.23 | 204 |  | none |
| blackwood-wine-table | 0.90 × 0.98 × 0.60 | 0.00, 0.00, 0.00 | 428 |  | none |

### moor-and-slate-props

`Assets/_Project/Art/Generated/Bot/Ravenhold/moor-and-slate-props`. Pieces: 9, triangles in all: 4,762.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| moor-drystone-wall | 2.50 × 1.28 × 0.64 | 0.00, 0.00, -0.01 | 1,552 |  | none |
| moor-field-gate | 2.54 × 1.33 × 0.14 | 0.00, 0.00, 0.00 | 380 |  | none |
| moor-peat-spade | 0.24 × 1.08 × 0.06 | 0.00, 0.00, 0.00 | 134 |  | none |
| moor-shepherds-crook | 0.27 × 1.60 × 0.06 | -0.10, 0.00, 0.00 | 184 |  | none |
| moor-slate-quarry-cart | 2.00 × 1.08 × 1.24 | 0.00, 0.00, 0.00 | 804 |  | none |
| moor-split-slate-stack | 1.06 × 0.50 × 0.74 | -0.03, 0.00, 0.01 | 352 |  | none |
| moor-wayside-marker | 1.32 × 1.40 × 1.12 | -0.02, 0.00, 0.00 | 310 |  | none |
| moor-wool-bale | 0.98 × 0.78 × 0.77 | 0.00, -0.03, 0.00 | 716 |  | none |
| moor-wool-scales | 0.55 × 0.50 × 0.26 | 0.00, 0.00, 0.00 | 330 |  | none |

### moor-farmstead

`Assets/_Project/Art/Generated/Bot/Ravenhold/moor-farmstead`. Pieces: 6, triangles in all: 7,040.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| moor-farmstead-assembled | 26.86 × 5.15 × 19.86 | -0.02, -0.12, -0.06 | 3,520 |  | none |
| moor-ground-patch | 26.86 × 0.33 × 19.86 | -0.02, -0.12, -0.06 | 336 |  | none |
| moor-longhouse | 11.54 × 5.13 × 6.33 | 0.00, -0.10, 0.01 | 1,590 |  | none |
| moor-peat-stack | 2.98 × 1.66 × 2.87 | -0.01, 0.00, 0.00 | 278 |  | none |
| moor-sheepfold | 7.54 × 1.31 × 5.12 | 0.00, 0.00, -0.12 | 936 |  | none |
| moor-thorn-tree | 4.18 × 4.51 × 3.30 | -1.30, -0.11, -0.11 | 380 |  | none |

### raven-tower-top

`Assets/_Project/Art/Generated/Bot/Ravenhold/raven-tower-top`. Pieces: 5, triangles in all: 7,078.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| raven-perch-ledge | 1.30 × 1.12 × 1.00 | -0.65, 0.00, 0.00 | 144 |  | none |
| raven-perched | 0.62 × 0.36 × 0.21 | 0.02, 0.00, 0.00 | 282 |  | none |
| raven-tower-ladder | 0.25 × 4.40 × 0.60 | 0.08, 0.00, 0.00 | 308 |  | none |
| raven-tower-top-assembled | 6.71 × 9.30 × 7.30 | 0.00, 0.00, 0.00 | 4,172 |  | none |
| raven-tower-top | 6.71 × 9.30 × 7.30 | 0.00, 0.00, 0.00 | 2,172 |  | none |

### ravenhold-gatehouse

`Assets/_Project/Art/Generated/Bot/Ravenhold/ravenhold-gatehouse`. Pieces: 6, triangles in all: 6,018.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| ravenhold-banner-wall | 1.14 × 2.06 × 0.06 | 0.00, 0.00, 0.07 | 324 |  | none |
| ravenhold-crag | 28.79 × 3.31 × 25.73 | 0.20, -0.20, 2.53 | 524 |  | pivot is -0.20 m from the bottom (not on the ground) |
| ravenhold-gate-block | 7.10 × 10.22 × 7.50 | 0.00, 0.00, 0.00 | 496 |  | none |
| ravenhold-gate-tower | 6.30 × 16.60 × 6.30 | 0.00, 0.00, 0.00 | 870 |  | none |
| ravenhold-gatehouse-assembled | 28.79 × 19.80 × 25.73 | 0.20, -0.20, 2.53 | 3,606 |  | pivot is -0.20 m from the bottom (not on the ground) |
| ravenhold-portcullis | 2.76 × 4.00 × 0.14 | 0.00, 0.00, 0.02 | 198 |  | none |

### ravenhold-wall-kit

`Assets/_Project/Art/Generated/Bot/Ravenhold/ravenhold-wall-kit`. Pieces: 6, triangles in all: 6,908.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| ravenhold-buttress | 2.08 × 4.15 × 2.04 | 0.00, 0.00, 1.92 | 376 |  | none |
| ravenhold-corner-tower | 6.25 × 8.58 × 6.25 | 0.00, 0.00, 0.00 | 1,642 |  | none |
| ravenhold-parapet-crenellated | 4.00 × 1.90 × 0.68 | 0.00, -0.34, 0.79 | 396 |  | pivot is -0.34 m from the bottom (not on the ground) |
| ravenhold-wall-rock-outcrop | 4.00 × 5.30 × 5.38 | 0.00, -0.30, 1.44 | 1,718 |  | pivot is -0.30 m from the bottom (not on the ground) |
| ravenhold-wall-stair | 7.18 × 6.27 × 2.01 | -0.25, 0.00, -1.98 | 1,832 |  | none |
| ravenhold-wall-straight | 8.00 × 6.06 × 2.50 | 0.00, 0.00, 0.00 | 944 |  | none |

## Elder

### elder-reliquary-plinth

`Assets/_Project/Art/Generated/Bot/Elder/elder-reliquary-plinth`. Pieces: 1, triangles in all: 6,664.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| elder-reliquary-plinth | 1.32 × 0.95 × 1.29 | 0.00, 0.00, -0.02 | 6,664 |  | none |

### elder-stair-and-bridge

`Assets/_Project/Art/Generated/Bot/Elder/elder-stair-and-bridge`. Pieces: 2, triangles in all: 7,360.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| elder-bridge-narrow | 8.00 × 1.73 × 1.51 | -4.00, -1.30, 0.00 | 2,028 |  | pivot is -1.30 m from the bottom (not on the ground) |
| elder-stair-curved | 4.78 × 4.15 × 4.78 | 0.00, 0.00, 0.00 | 5,332 |  | none |

### elder-vault-door

`Assets/_Project/Art/Generated/Bot/Elder/elder-vault-door`. Pieces: 1, triangles in all: 6,424.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| elder-vault-door | 7.00 × 7.10 × 1.22 | 0.00, 0.00, 0.01 | 6,424 |  | none |

### regalia-crown-of-rings

`Assets/_Project/Art/Generated/Bot/Elder/regalia-crown-of-rings`. Pieces: 2, triangles in all: 14,416.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| regalia-crown-of-rings | 0.27 × 0.11 × 0.27 | 0.00, 0.00, 0.00 | 6,144 |  | none |
| regalia-crown-plinth | 0.48 × 0.23 × 0.48 | 0.00, 0.00, 0.00 | 8,272 |  | none |

### regalia-hand-of-ash-and-shadow-glass

`Assets/_Project/Art/Generated/Bot/Elder/regalia-hand-of-ash-and-shadow-glass`. Pieces: 2, triangles in all: 12,120.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| regalia-hand-of-ash-reliquary | 0.18 × 0.34 × 0.18 | 0.00, 0.00, 0.00 | 7,704 |  | none |
| regalia-shadow-glass-mirror | 0.60 × 0.84 × 0.31 | 0.00, 0.00, 0.00 | 4,416 |  | none |

### regalia-voice-stone

`Assets/_Project/Art/Generated/Bot/Elder/regalia-voice-stone`. Pieces: 2, triangles in all: 3,872.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| regalia-voice-stone-slab | 0.33 × 0.03 × 0.33 | 0.00, 0.00, 0.00 | 1,280 |  | none |
| regalia-voice-stone | 0.13 × 0.18 × 0.10 | 0.00, 0.00, 0.00 | 2,592 |  | none |

## World

### world-biomes-expanded

`Assets/_Project/Art/Generated/Bot/World/world-biomes-expanded`. Pieces: 60, triangles in all: 85,718.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| boulder-mossy-lg | 1.88 × 1.15 × 1.68 | 0.00, 0.00, 0.00 | 196 | M_stone_field (tex_stone_field_color, tex_stone_field_normal); M_moss_earth (tex_moss_earth_color, tex_moss_earth_normal) | none |
| boulder-mossy-sm | 0.96 × 0.53 × 0.78 | 0.00, 0.00, 0.00 | 214 | M_stone_field (tex_stone_field_color, tex_stone_field_normal); M_moss_earth (tex_moss_earth_color, tex_moss_earth_normal) | none |
| bracken-cluster-01 | 1.68 × 0.58 × 1.66 | 0.00, 0.00, 0.00 | 3,348 | M_foliage_forest (tex_foliage_forest_color, tex_foliage_forest_normal) | none |
| bracken-cluster-02 | 1.59 × 0.49 × 1.79 | 0.00, 0.00, 0.00 | 4,092 | M_autumn_leaf (tex_autumn_leaf_color, tex_autumn_leaf_normal) | none |
| cattails-cluster-01 | 1.06 × 1.56 × 1.02 | 0.00, 0.00, 0.00 | 1,746 | M_cattail_brown (tex_cattail_brown_color, tex_cattail_brown_normal); M_grass_meadow (tex_grass_meadow_color, tex_grass_meadow_normal) | none |
| cattails-cluster-02 | 1.07 × 1.48 × 1.18 | 0.00, 0.00, 0.00 | 2,328 | M_cattail_brown (tex_cattail_brown_color, tex_cattail_brown_normal); M_grass_meadow (tex_grass_meadow_color, tex_grass_meadow_normal) | none |
| cliff-outcrop-01 | 5.47 × 3.53 × 2.35 | 0.00, 0.00, 0.00 | 1,595 | M_moss_earth (tex_moss_earth_color, tex_moss_earth_normal); M_stone_slate (tex_stone_slate_color, tex_stone_slate_normal) | none |
| cliff-outcrop-02 | 5.85 × 4.02 × 2.53 | 0.00, 0.00, 0.00 | 2,839 | M_stone_field (tex_stone_field_color, tex_stone_field_normal); M_moss_earth (tex_moss_earth_color, tex_moss_earth_normal) | none |
| dead-branches-01 | 1.74 × 0.20 × 1.42 | 0.00, 0.00, 0.00 | 648 | M_bark_grey (tex_bark_grey_color, tex_bark_grey_normal) | none |
| dead-branches-02 | 1.52 × 0.26 × 1.74 | 0.00, 0.00, 0.00 | 864 | M_bark_grey (tex_bark_grey_color, tex_bark_grey_normal) | none |
| exposed-roots-01 | 1.82 × 0.51 × 1.60 | 0.00, 0.00, 0.00 | 826 | M_wood_cut (tex_wood_cut_color, tex_wood_cut_normal); M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal) | none |
| exposed-roots-02 | 2.46 × 0.51 × 2.29 | 0.00, 0.00, 0.00 | 982 | M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal); M_wood_cut (tex_wood_cut_color, tex_wood_cut_normal) | none |
| fallen-log-01 | 2.65 × 0.56 × 0.64 | 0.00, 0.00, 0.00 | 422 | M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal); M_wood_cut (tex_wood_cut_color, tex_wood_cut_normal); M_moss_earth (tex_moss_earth_color, tex_moss_earth_normal) | none |
| fallen-log-02 | 2.11 × 0.39 × 0.65 | 0.00, 0.00, 0.00 | 192 | M_wood_cut (tex_wood_cut_color, tex_wood_cut_normal); M_bark_grey (tex_bark_grey_color, tex_bark_grey_normal) | none |
| fallen-log-hollow | 3.05 × 0.75 × 0.83 | 0.00, 0.00, 0.00 | 602 | M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal); M_wood_cut (tex_wood_cut_color, tex_wood_cut_normal); M_moss_earth (tex_moss_earth_color, tex_moss_earth_normal) | none |
| ground-vine-patch | 1.62 × 0.03 × 1.84 | 0.00, 0.00, 0.00 | 2,842 | M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal); M_foliage_forest (tex_foliage_forest_color, tex_foliage_forest_normal) | none |
| leaf-pile-01 | 1.72 × 0.18 × 1.33 | 0.00, 0.00, 0.00 | 1,838 | M_autumn_leaf (tex_autumn_leaf_color, tex_autumn_leaf_normal) | none |
| leaf-pile-02 | 2.58 × 0.21 × 1.36 | 0.00, 0.00, 0.00 | 2,283 | M_autumn_leaf (tex_autumn_leaf_color, tex_autumn_leaf_normal) | none |
| moss-pad-01 | 1.39 × 0.16 × 0.91 | 0.00, 0.00, 0.00 | 264 | M_moss_earth (tex_moss_earth_color, tex_moss_earth_normal) | none |
| moss-pad-02 | 1.33 × 0.11 × 1.10 | 0.00, 0.00, 0.00 | 440 | M_moss_earth (tex_moss_earth_color, tex_moss_earth_normal) | none |
| mossy-driftwood-log | 2.90 × 0.42 × 0.67 | 0.00, 0.00, 0.00 | 452 | M_wood_cut (tex_wood_cut_color, tex_wood_cut_normal); M_bark_grey (tex_bark_grey_color, tex_bark_grey_normal); M_moss_earth (tex_moss_earth_color, tex_moss_earth_normal) | none |
| mushroom-cluster-forest | 0.68 × 0.19 × 0.57 | 0.00, 0.00, 0.00 | 1,024 | M_mushroom_cap (tex_mushroom_cap_color, tex_mushroom_cap_normal); M_mushroom_tan (tex_mushroom_tan_color, tex_mushroom_tan_normal); M_moss_earth (tex_moss_earth_color, tex_moss_earth_normal) | none |
| pebble-cluster-01 | 1.57 × 0.10 × 1.44 | 0.00, 0.00, 0.00 | 790 | M_stone_field (tex_stone_field_color, tex_stone_field_normal); M_stone_granite (tex_stone_granite_color, tex_stone_granite_normal) | none |
| pebble-cluster-02 | 1.89 × 0.11 × 0.93 | 0.00, 0.00, 0.00 | 973 | M_stone_field (tex_stone_field_color, tex_stone_field_normal); M_stone_granite (tex_stone_granite_color, tex_stone_granite_normal) | none |
| reeds-cluster-01 | 1.05 × 1.79 × 1.01 | 0.00, 0.00, 0.00 | 1,656 | M_grass_dry (tex_grass_dry_color, tex_grass_dry_normal); M_cattail_brown (tex_cattail_brown_color, tex_cattail_brown_normal); M_grass_meadow (tex_grass_meadow_color, tex_grass_meadow_normal) | none |
| reeds-cluster-02 | 1.07 × 1.81 × 1.23 | 0.00, 0.00, 0.00 | 1,944 | M_grass_dry (tex_grass_dry_color, tex_grass_dry_normal); M_cattail_brown (tex_cattail_brown_color, tex_cattail_brown_normal); M_grass_meadow (tex_grass_meadow_color, tex_grass_meadow_normal) | none |
| rock-granite-01 | 1.55 × 1.13 × 1.24 | 0.00, 0.00, 0.00 | 158 | M_stone_granite (tex_stone_granite_color, tex_stone_granite_normal) | none |
| rock-granite-02 | 1.60 × 1.34 × 1.43 | 0.00, 0.00, 0.00 | 240 | M_stone_granite (tex_stone_granite_color, tex_stone_granite_normal) | none |
| rock-slate-ridge-01 | 1.94 × 1.34 × 0.81 | 0.00, 0.00, 0.00 | 276 | M_stone_slate (tex_stone_slate_color, tex_stone_slate_normal) | none |
| rock-slate-ridge-02 | 2.61 × 1.46 × 0.83 | 0.00, 0.00, 0.00 | 384 | M_stone_slate (tex_stone_slate_color, tex_stone_slate_normal) | none |
| scree-pile-01 | 2.74 × 0.51 × 2.02 | 0.00, 0.00, 0.00 | 1,187 | M_stone_field (tex_stone_field_color, tex_stone_field_normal); M_stone_granite (tex_stone_granite_color, tex_stone_granite_normal) | none |
| scree-pile-02 | 3.44 × 0.45 × 1.71 | 0.00, 0.00, 0.00 | 1,053 | M_stone_field (tex_stone_field_color, tex_stone_field_normal); M_stone_granite (tex_stone_granite_color, tex_stone_granite_normal) | none |
| scrub-bush-gnarled | 1.39 × 0.86 × 1.28 | 0.00, 0.00, 0.00 | 1,176 | M_bark_grey (tex_bark_grey_color, tex_bark_grey_normal); M_foliage_moor (tex_foliage_moor_color, tex_foliage_moor_normal) | none |
| split-firewood-log | 1.31 × 0.49 × 0.97 | 0.00, 0.00, 0.00 | 116 | M_wood_cut (tex_wood_cut_color, tex_wood_cut_normal); M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal) | none |
| tall-grass-dry | 1.16 × 0.62 × 1.29 | 0.00, 0.00, 0.00 | 2,016 | M_grass_dry (tex_grass_dry_color, tex_grass_dry_normal) | none |
| tall-grass-tuft-01 | 1.27 × 0.65 × 1.07 | 0.00, 0.00, 0.00 | 1,800 | M_grass_meadow (tex_grass_meadow_color, tex_grass_meadow_normal) | none |
| tall-grass-tuft-02 | 1.29 × 0.78 × 1.26 | 0.00, 0.00, 0.00 | 2,304 | M_grass_dry (tex_grass_dry_color, tex_grass_dry_normal); M_grass_meadow (tex_grass_meadow_color, tex_grass_meadow_normal) | none |
| tree-birch-01 | 3.04 × 6.60 × 2.40 | 0.11, 0.00, 0.21 | 928 | M_foliage_olive (tex_foliage_olive_color, tex_foliage_olive_normal); M_bark_birch (tex_bark_birch_color, tex_bark_birch_normal) | none |
| tree-birch-02 | 4.10 × 7.30 × 3.39 | 0.11, 0.00, 0.06 | 1,856 | M_foliage_olive (tex_foliage_olive_color, tex_foliage_olive_normal); M_bark_birch (tex_bark_birch_color, tex_bark_birch_normal) | none |
| tree-birch-03 | 3.36 × 5.80 × 3.46 | 0.11, 0.00, 0.03 | 2,784 | M_foliage_olive (tex_foliage_olive_color, tex_foliage_olive_normal); M_bark_birch (tex_bark_birch_color, tex_bark_birch_normal) | none |
| tree-dead-01 | 3.79 × 5.60 × 3.99 | 0.44, 0.00, 0.16 | 1,276 | M_bark_grey (tex_bark_grey_color, tex_bark_grey_normal) | none |
| tree-dead-02 | 4.28 × 6.30 × 4.80 | 0.49, 0.00, 0.36 | 1,276 | M_bark_grey (tex_bark_grey_color, tex_bark_grey_normal) | none |
| tree-dead-03 | 2.60 × 4.80 × 2.11 | -0.47, 0.00, -0.22 | 1,276 | M_bark_grey (tex_bark_grey_color, tex_bark_grey_normal) | none |
| tree-moor-thorn-01 | 3.81 × 3.70 × 2.56 | -1.38, 0.00, 0.09 | 1,012 | M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal); M_foliage_moor (tex_foliage_moor_color, tex_foliage_moor_normal) | none |
| tree-moor-thorn-02 | 6.01 × 4.30 × 4.24 | -2.35, 0.00, -1.34 | 1,012 | M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal); M_foliage_moor (tex_foliage_moor_color, tex_foliage_moor_normal) | none |
| tree-moor-thorn-03 | 3.81 × 3.30 × 3.10 | -1.42, 0.00, 0.68 | 1,012 | M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal); M_foliage_moor (tex_foliage_moor_color, tex_foliage_moor_normal) | none |
| tree-oak-01 | 7.09 × 7.40 × 7.51 | -0.16, 0.00, 0.16 | 1,348 | M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal); M_foliage_forest (tex_foliage_forest_color, tex_foliage_forest_normal) | none |
| tree-oak-02 | 8.85 × 8.30 × 8.95 | -0.75, 0.00, -0.64 | 1,484 | M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal); M_foliage_forest (tex_foliage_forest_color, tex_foliage_forest_normal) | none |
| tree-oak-03 | 7.53 × 6.80 × 7.06 | -0.32, 0.00, 0.07 | 1,348 | M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal); M_foliage_forest (tex_foliage_forest_color, tex_foliage_forest_normal) | none |
| tree-pine-01 | 3.82 × 8.20 × 4.05 | -0.06, 0.00, 0.01 | 460 | M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal); M_foliage_pine (tex_foliage_pine_color, tex_foliage_pine_normal) | none |
| tree-pine-02 | 4.59 × 9.30 × 4.93 | 0.07, 0.00, 0.12 | 494 | M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal); M_foliage_pine (tex_foliage_pine_color, tex_foliage_pine_normal) | none |
| tree-pine-03 | 3.62 × 7.40 × 3.94 | -0.11, 0.00, 0.03 | 528 | M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal); M_foliage_pine (tex_foliage_pine_color, tex_foliage_pine_normal) | none |
| tree-stump-01 | 1.07 × 0.53 × 1.08 | 0.00, 0.00, 0.00 | 278 | M_wood_cut (tex_wood_cut_color, tex_wood_cut_normal); M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal) | none |
| tree-stump-02 | 0.82 × 1.17 × 0.82 | 0.00, 0.00, 0.00 | 662 | M_bark_grey (tex_bark_grey_color, tex_bark_grey_normal); M_wood_cut (tex_wood_cut_color, tex_wood_cut_normal); M_moss_earth (tex_moss_earth_color, tex_moss_earth_normal) | none |
| tree-stump-rotted | 1.28 × 1.07 × 1.28 | 0.00, 0.00, 0.00 | 1,098 | M_wood_cut (tex_wood_cut_color, tex_wood_cut_normal); M_mushroom_cap (tex_mushroom_cap_color, tex_mushroom_cap_normal); M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal); M_moss_earth (tex_moss_earth_color, tex_moss_earth_normal) | none |
| tree-willow-01 | 6.92 × 6.50 × 6.59 | 0.01, 0.00, 0.03 | 5,260 | M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal); M_foliage_willow (tex_foliage_willow_color, tex_foliage_willow_normal) | none |
| tree-willow-02 | 7.93 × 7.10 × 7.59 | 0.01, 0.00, 0.00 | 5,260 | M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal); M_foliage_willow (tex_foliage_willow_color, tex_foliage_willow_normal) | none |
| tree-willow-03 | 6.12 × 5.80 × 6.04 | -0.02, 0.00, 0.03 | 5,260 | M_bark_oak (tex_bark_oak_color, tex_bark_oak_normal); M_foliage_willow (tex_foliage_willow_color, tex_foliage_willow_normal) | none |
| wildflowers-cream-02 | 0.82 × 0.56 × 0.65 | 0.00, 0.00, 0.00 | 2,328 | M_flower_cream (tex_flower_cream_color, tex_flower_cream_normal); M_foliage_forest (tex_foliage_forest_color, tex_foliage_forest_normal); M_grass_meadow (tex_grass_meadow_color, tex_grass_meadow_normal) | none |
| wildflowers-ochre-01 | 0.72 × 0.55 × 0.63 | 0.00, 0.00, 0.00 | 1,368 | M_foliage_forest (tex_foliage_forest_color, tex_foliage_forest_normal); M_cattail_brown (tex_cattail_brown_color, tex_cattail_brown_normal); M_flower_ochre (tex_flower_ochre_color, tex_flower_ochre_normal); M_grass_meadow (tex_grass_meadow_color, tex_grass_meadow_normal) | none |

### world-camp-ruins-study

`Assets/_Project/Art/Generated/Bot/World/world-camp-ruins-study`. Pieces: 65, triangles in all: 63,904.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| alchemy-alembic-stand | 0.36 × 0.42 × 0.16 | 0.00, 0.00, 0.00 | 764 | M_alchemy_alembic_stand (T_alchemy_alembic_stand_BaseColor, T_alchemy_alembic_stand_Normal) | none |
| alchemy-apothecary-cabinet | 1.30 × 1.66 × 0.52 | 0.00, 0.00, 0.00 | 1,540 | M_alchemy_apothecary_cabinet (T_alchemy_apothecary_cabinet_BaseColor, T_alchemy_apothecary_cabinet_Normal) | none |
| alchemy-bottles-amber | 0.42 × 0.29 × 0.34 | 0.00, 0.00, 0.00 | 872 | M_alchemy_bottles_amber (T_alchemy_bottles_amber_BaseColor, T_alchemy_bottles_amber_Normal) | none |
| alchemy-bottles-clear | 0.42 × 0.25 × 0.35 | 0.00, 0.00, 0.00 | 872 | M_alchemy_bottles_clear (T_alchemy_bottles_clear_BaseColor, T_alchemy_bottles_clear_Normal) | none |
| alchemy-bottles-green | 0.39 × 0.31 × 0.34 | 0.00, 0.00, 0.00 | 872 | M_alchemy_bottles_green (T_alchemy_bottles_green_BaseColor, T_alchemy_bottles_green_Normal) | none |
| alchemy-brass-scales | 0.65 × 0.48 × 0.24 | 0.00, 0.00, 0.00 | 536 | M_alchemy_brass_scales (T_alchemy_brass_scales_BaseColor, T_alchemy_brass_scales_Normal) | none |
| alchemy-flasks-rack | 0.38 × 0.15 × 0.11 | 0.00, 0.00, 0.00 | 1,164 | M_alchemy_flasks_rack (T_alchemy_flasks_rack_BaseColor, T_alchemy_flasks_rack_Normal) | none |
| alchemy-mortar-pestle | 0.25 × 0.26 × 0.24 | 0.00, 0.00, 0.00 | 368 | M_alchemy_mortar_pestle (T_alchemy_mortar_pestle_BaseColor, T_alchemy_mortar_pestle_Normal) | none |
| alchemy-worktable | 1.80 × 0.91 × 0.85 | 0.00, 0.00, 0.00 | 1,080 | M_alchemy_worktable (T_alchemy_worktable_BaseColor, T_alchemy_worktable_Normal) | none |
| camp-backpack-satchel | 0.45 × 0.60 × 0.30 | 0.00, 0.00, 0.00 | 716 | M_camp_backpack_satchel (T_camp_backpack_satchel_BaseColor, T_camp_backpack_satchel_Normal) | none |
| camp-bedroll-rolled | 0.76 × 0.27 × 0.27 | 0.00, 0.00, 0.00 | 464 | M_camp_bedroll_rolled (T_camp_bedroll_rolled_BaseColor, T_camp_bedroll_rolled_Normal) | none |
| camp-bedroll-unrolled | 0.78 × 0.15 × 1.90 | 0.00, 0.00, 0.00 | 320 | M_camp_bedroll_unrolled (T_camp_bedroll_unrolled_BaseColor, T_camp_bedroll_unrolled_Normal) | none |
| camp-canteen | 0.46 × 0.08 × 0.32 | 0.00, 0.00, 0.00 | 444 | M_camp_canteen (T_camp_canteen_BaseColor, T_camp_canteen_Normal) | none |
| camp-cooking-pot-tripod | 1.07 × 1.49 × 1.05 | 0.00, 0.00, 0.00 | 956 | M_camp_cooking_pot_tripod (T_camp_cooking_pot_tripod_BaseColor, T_camp_cooking_pot_tripod_Emissive, T_camp_cooking_pot_tripod_Normal) | none |
| camp-lean-to-shelter | 2.65 × 1.78 × 2.51 | 0.00, 0.00, 0.00 | 424 | M_camp_lean_to_shelter (T_camp_lean_to_shelter_BaseColor, T_camp_lean_to_shelter_Normal) | none |
| camp-stool | 0.44 × 0.45 × 0.48 | 0.00, 0.00, 0.00 | 248 | M_camp_stool (T_camp_stool_BaseColor, T_camp_stool_Normal) | none |
| camp-tent-aframe | 3.97 × 1.31 × 1.79 | 0.00, 0.00, 0.00 | 328 | M_camp_tent_aframe (T_camp_tent_aframe_BaseColor, T_camp_tent_aframe_Normal) | none |
| crypt-floor-grate | 0.80 × 0.05 × 0.80 | 0.00, 0.00, 0.00 | 576 | M_crypt_floor_grate (T_crypt_floor_grate_BaseColor, T_crypt_floor_grate_Normal) | none |
| crypt-hanging-iron-cage | 0.96 × 1.87 × 0.96 | 0.00, -1.87, 0.00 | 1,152 | M_crypt_hanging_iron_cage (T_crypt_hanging_iron_cage_BaseColor, T_crypt_hanging_iron_cage_Normal) | pivot is -1.87 m from the bottom (not on the ground) |
| crypt-iron-door-broken | 1.50 × 1.85 × 1.10 | 0.00, 0.00, 0.00 | 1,248 | M_crypt_iron_door_broken (T_crypt_iron_door_broken_BaseColor, T_crypt_iron_door_broken_Normal) | none |
| crypt-iron-door-intact | 1.20 × 2.31 × 0.14 | 0.00, 0.00, 0.00 | 1,332 | M_crypt_iron_door_intact (T_crypt_iron_door_intact_BaseColor, T_crypt_iron_door_intact_Normal) | none |
| crypt-iron-portcullis | 2.41 × 3.01 × 0.15 | 0.00, 0.00, 0.00 | 660 | M_crypt_iron_portcullis (T_crypt_iron_portcullis_BaseColor, T_crypt_iron_portcullis_Normal) | none |
| crypt-standing-brazier-tall | 0.77 × 1.26 × 0.75 | 0.00, 0.00, 0.00 | 788 | M_crypt_standing_brazier_tall (T_crypt_standing_brazier_tall_BaseColor, T_crypt_standing_brazier_tall_Emissive, T_crypt_standing_brazier_tall_Normal) | none |
| crypt-stone-altar | 1.80 × 1.04 × 1.00 | 0.00, 0.00, 0.00 | 324 | M_crypt_stone_altar (T_crypt_stone_altar_BaseColor, T_crypt_stone_altar_Normal) | none |
| crypt-stone-bench | 1.60 × 0.47 × 0.46 | 0.00, 0.00, 0.00 | 324 | M_crypt_stone_bench (T_crypt_stone_bench_BaseColor, T_crypt_stone_bench_Normal) | none |
| crypt-urn-stone | 0.48 × 1.00 × 0.48 | 0.00, 0.00, 0.00 | 732 | M_crypt_urn_stone (T_crypt_urn_stone_BaseColor, T_crypt_urn_stone_Normal) | none |
| crypt-wall-brazier | 0.44 × 0.35 × 0.50 | 0.00, -0.18, 0.25 | 508 | M_crypt_wall_brazier (T_crypt_wall_brazier_BaseColor, T_crypt_wall_brazier_Emissive, T_crypt_wall_brazier_Normal) | pivot is -0.18 m from the bottom (not on the ground) |
| crypt-wall-torch-sconce | 0.12 × 0.65 × 0.25 | 0.00, -0.12, 0.12 | 208 | M_crypt_wall_torch_sconce (T_crypt_wall_torch_sconce_BaseColor, T_crypt_wall_torch_sconce_Emissive, T_crypt_wall_torch_sconce_Normal) | none |
| road-barricade | 2.40 × 1.10 × 0.96 | 0.00, 0.00, 0.00 | 344 | M_road_barricade (T_road_barricade_BaseColor, T_road_barricade_Normal) | none |
| road-cairn-stacked | 0.73 × 0.93 × 0.57 | 0.00, 0.00, 0.00 | 640 | M_road_cairn_stacked (T_road_cairn_stacked_BaseColor, T_road_cairn_stacked_Normal) | none |
| road-fence-broken | 2.93 × 1.28 × 1.22 | 0.00, 0.00, 0.00 | 764 | M_road_fence_broken (T_road_fence_broken_BaseColor, T_road_fence_broken_Normal) | none |
| road-fence-picket-rough | 2.52 × 1.31 × 0.13 | 0.00, 0.00, 0.00 | 1,936 | M_road_fence_picket_rough (T_road_fence_picket_rough_BaseColor, T_road_fence_picket_rough_Normal) | none |
| road-fence-post-rail | 2.52 × 1.20 × 0.18 | 0.00, 0.00, 0.00 | 780 | M_road_fence_post_rail (T_road_fence_post_rail_BaseColor, T_road_fence_post_rail_Normal) | none |
| road-horse-trough | 1.80 × 0.63 × 0.70 | 0.00, 0.00, 0.00 | 840 | M_road_horse_trough (T_road_horse_trough_BaseColor, T_road_horse_trough_Normal) | none |
| road-lamp-post | 0.88 × 2.69 × 0.45 | 0.00, 0.00, 0.00 | 608 | M_road_lamp_post (T_road_lamp_post_BaseColor, T_road_lamp_post_Emissive, T_road_lamp_post_Normal) | none |
| road-milestone-tall | 0.50 × 1.51 × 0.38 | 0.00, 0.00, 0.00 | 332 | M_road_milestone_tall (T_road_milestone_tall_BaseColor, T_road_milestone_tall_Normal) | none |
| road-noticeboard | 1.80 × 2.34 × 0.64 | 0.00, 0.00, 0.00 | 804 | M_road_noticeboard (T_road_noticeboard_BaseColor, T_road_noticeboard_Normal) | none |
| road-stone-bridge-parapet | 2.40 × 0.90 × 1.23 | 0.00, 0.00, 0.00 | 2,064 | M_road_stone_bridge_parapet (T_road_stone_bridge_parapet_BaseColor, T_road_stone_bridge_parapet_Normal) | none |
| road-wagon-body | 4.16 × 1.33 × 1.76 | 0.00, 0.00, 0.00 | 5,180 | M_road_wagon_body (T_road_wagon_body_BaseColor, T_road_wagon_body_Normal) | none |
| road-wooden-footbridge | 3.59 × 1.50 × 1.22 | 0.00, 0.00, 0.00 | 3,932 | M_road_wooden_footbridge (T_road_wooden_footbridge_BaseColor, T_road_wooden_footbridge_Normal) | none |
| ruin-broken-stone-arch | 3.20 × 3.22 × 1.39 | 0.00, 0.00, 0.00 | 2,300 | M_ruin_broken_stone_arch (T_ruin_broken_stone_arch_BaseColor, T_ruin_broken_stone_arch_Normal) | none |
| ruin-cobblestone-cluster | 1.72 × 0.07 × 1.56 | 0.00, 0.00, 0.00 | 1,020 | M_ruin_cobblestone_cluster (T_ruin_cobblestone_cluster_BaseColor, T_ruin_cobblestone_cluster_Normal) | none |
| ruin-column-drum-short | 0.78 × 0.56 × 0.82 | 0.00, 0.00, 0.00 | 224 | M_ruin_column_drum_short (T_ruin_column_drum_short_BaseColor, T_ruin_column_drum_short_Normal) | none |
| ruin-column-drum-split | 0.93 × 0.38 × 1.14 | 0.00, 0.00, 0.00 | 300 | M_ruin_column_drum_split (T_ruin_column_drum_split_BaseColor, T_ruin_column_drum_split_Normal) | none |
| ruin-column-drum-tall | 1.01 × 0.72 × 0.93 | 0.00, 0.00, 0.00 | 332 | M_ruin_column_drum_tall (T_ruin_column_drum_tall_BaseColor, T_ruin_column_drum_tall_Normal) | none |
| ruin-flagstone-cracked-a | 0.99 × 0.10 × 0.99 | 0.00, 0.00, 0.00 | 376 | M_ruin_flagstone_cracked_a (T_ruin_flagstone_cracked_a_BaseColor, T_ruin_flagstone_cracked_a_Normal) | none |
| ruin-flagstone-cracked-b | 0.79 × 0.10 × 1.19 | 0.00, 0.00, 0.00 | 488 | M_ruin_flagstone_cracked_b (T_ruin_flagstone_cracked_b_BaseColor, T_ruin_flagstone_cracked_b_Normal) | none |
| ruin-flagstone-mossy | 0.90 × 0.11 × 0.90 | 0.00, 0.00, 0.00 | 148 | M_ruin_flagstone_mossy (T_ruin_flagstone_mossy_BaseColor, T_ruin_flagstone_mossy_Normal) | none |
| ruin-rubble-scatter-beams | 2.44 × 0.65 × 1.53 | 0.00, 0.00, 0.00 | 632 | M_ruin_rubble_scatter_beams (T_ruin_rubble_scatter_beams_BaseColor, T_ruin_rubble_scatter_beams_Normal) | none |
| ruin-rubble-scatter-medium | 1.59 × 0.38 × 1.72 | 0.00, 0.00, 0.00 | 340 | M_ruin_rubble_scatter_medium (T_ruin_rubble_scatter_medium_BaseColor, T_ruin_rubble_scatter_medium_Normal) | none |
| ruin-rubble-scatter-small | 0.87 × 0.09 × 0.92 | 0.00, 0.00, 0.00 | 280 | M_ruin_rubble_scatter_small (T_ruin_rubble_scatter_small_BaseColor, T_ruin_rubble_scatter_small_Normal) | none |
| ruin-stone-steps-stub | 1.55 × 0.72 × 1.84 | 0.00, 0.00, 0.00 | 640 | M_ruin_stone_steps_stub (T_ruin_stone_steps_stub_BaseColor, T_ruin_stone_steps_stub_Normal) | none |
| ruin-wall-corner | 2.60 × 2.08 × 3.27 | 0.00, 0.00, 0.00 | 5,476 | M_ruin_wall_corner (T_ruin_wall_corner_BaseColor, T_ruin_wall_corner_Normal) | none |
| ruin-wall-stub | 1.80 × 1.04 × 1.31 | 0.00, 0.00, 0.00 | 1,956 | M_ruin_wall_stub (T_ruin_wall_stub_BaseColor, T_ruin_wall_stub_Normal) | none |
| study-books-stack | 0.32 × 0.27 × 0.26 | 0.00, 0.00, 0.00 | 240 | M_study_books_stack (T_study_books_stack_BaseColor, T_study_books_stack_Normal) | none |
| study-bookshelf-empty | 1.04 × 2.00 × 0.38 | 0.00, 0.00, 0.00 | 984 | M_study_bookshelf_empty (T_study_bookshelf_empty_BaseColor, T_study_bookshelf_empty_Normal) | none |
| study-bookshelf-stocked | 1.04 × 2.00 × 0.38 | 0.00, 0.00, 0.00 | 1,836 | M_study_bookshelf_stocked (T_study_bookshelf_stocked_BaseColor, T_study_bookshelf_stocked_Normal) | none |
| study-candelabra | 0.28 × 0.62 × 0.28 | 0.00, 0.00, 0.00 | 1,104 | M_study_candelabra (T_study_candelabra_BaseColor, T_study_candelabra_Emissive, T_study_candelabra_Normal) | none |
| study-chest-ironbound | 0.84 × 0.53 × 0.52 | 0.00, 0.00, 0.00 | 348 | M_study_chest_ironbound (T_study_chest_ironbound_BaseColor, T_study_chest_ironbound_Normal) | none |
| study-chest-open-empty | 0.92 × 0.99 × 0.68 | 0.00, 0.00, 0.00 | 1,168 | M_study_chest_open_empty.001 (T_study_chest_open_empty_BaseColor, T_study_chest_open_empty_Normal) | none |
| study-inkwell-tray | 0.30 × 0.24 × 0.18 | 0.00, 0.00, 0.00 | 336 | M_study_inkwell_tray (T_study_inkwell_tray_BaseColor, T_study_inkwell_tray_Normal) | none |
| study-scroll-rack | 0.90 × 1.02 × 0.43 | 0.00, 0.00, 0.00 | 2,296 | M_study_scroll_rack (T_study_scroll_rack_BaseColor, T_study_scroll_rack_Normal) | none |
| study-strongbox-small | 0.43 × 0.33 × 0.32 | 0.00, 0.00, 0.00 | 492 | M_study_strongbox_small (T_study_strongbox_small_BaseColor, T_study_strongbox_small_Normal) | none |
| study-wooden-chair | 0.45 × 1.05 × 0.42 | 0.00, 0.00, 0.00 | 1,296 | M_study_wooden_chair (T_study_wooden_chair_BaseColor, T_study_wooden_chair_Normal) | none |
| study-writing-desk | 1.30 × 1.02 × 0.66 | 0.00, 0.00, 0.00 | 1,248 | M_study_writing_desk (T_study_writing_desk_BaseColor, T_study_writing_desk_Normal) | none |

### world-dungeon-and-ruins-clutter

`Assets/_Project/Art/Generated/Bot/World/world-dungeon-and-ruins-clutter`. Pieces: 10, triangles in all: 23,918.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| broken-stone-pillar | 1.43 × 2.40 × 1.58 | -0.10, 0.00, 0.18 | 818 |  | none |
| clay-jars-cluster | 0.86 × 0.80 × 0.71 | -0.11, 0.00, 0.03 | 1,768 |  | none |
| iron-brazier | 0.89 × 1.20 × 0.90 | 0.00, 0.00, -0.06 | 3,482 |  | none |
| iron-candle-sconce | 0.31 × 0.34 × 0.24 | 0.00, -0.17, 0.12 | 2,204 |  | pivot is -0.17 m from the bottom (not on the ground) |
| iron-grate-panel | 2.00 × 2.20 × 0.11 | 0.00, 0.00, 0.01 | 3,348 |  | none |
| iron-wall-chains | 0.62 × 1.17 × 0.13 | 0.00, -1.07, 0.06 | 5,076 |  | pivot is -1.07 m from the bottom (not on the ground) |
| stone-rubble-pile | 1.80 × 0.88 × 1.79 | 0.00, 0.00, 0.00 | 2,026 |  | none |
| stone-tomb-slab | 2.20 × 0.85 × 1.00 | 0.00, 0.00, 0.00 | 1,480 |  | none |
| wooden-lectern | 0.64 × 1.25 × 0.62 | 0.00, 0.00, 0.00 | 1,552 |  | none |
| wooden-weapon-rack | 1.36 × 1.40 × 0.56 | 0.00, 0.00, 0.00 | 2,164 |  | none |

### world-nature-foliage

`Assets/_Project/Art/Generated/Bot/World/world-nature-foliage`. Pieces: 10, triangles in all: 16,572.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| dead-branches-pile | 1.24 × 0.28 × 1.01 | 0.04, 0.00, 0.03 | 1,116 | M_dead_branches_pile (dead-branches-pile_color, dead-branches-pile_normal) | none |
| fallen-mossy-log | 2.59 × 0.55 × 0.41 | -0.09, 0.00, 0.00 | 544 | M_fallen_mossy_log (fallen-mossy-log_color, fallen-mossy-log_normal) | none |
| forest-fern-cluster | 0.95 × 0.52 × 0.93 | -0.01, 0.00, -0.02 | 2,880 | M_forest_fern_cluster (forest-fern-cluster_color, forest-fern-cluster_normal) | none |
| leaf-litter-patch | 1.46 × 0.06 × 1.20 | 0.06, 0.00, 0.00 | 5,400 | M_leaf_litter_patch (leaf-litter-patch_color, leaf-litter-patch_normal) | none |
| moor-heather-tuft | 0.79 × 0.47 × 0.71 | 0.03, 0.00, -0.02 | 2,656 | M_moor_heather_tuft (moor-heather-tuft_color, moor-heather-tuft_normal) | none |
| mossy-fieldstone-boulder | 1.16 × 0.87 × 0.98 | -0.01, 0.00, 0.00 | 360 | M_mossy_fieldstone_boulder (mossy-fieldstone-boulder_color, mossy-fieldstone-boulder_normal) | none |
| scrub-bush | 0.93 × 0.95 × 0.98 | 0.00, 0.00, 0.00 | 1,472 | M_scrub_bush (scrub-bush_color, scrub-bush_normal) | none |
| slate-rock-cluster | 1.64 × 0.92 × 1.16 | 0.00, 0.00, 0.06 | 752 | M_slate_rock_cluster (slate-rock-cluster_color, slate-rock-cluster_normal) | none |
| stepping-stones | 1.51 × 0.12 × 1.00 | 0.03, 0.00, 0.05 | 464 | M_stepping_stones (stepping-stones_color, stepping-stones_normal) | none |
| tree-stump-with-mushrooms | 0.73 × 0.64 × 0.78 | -0.03, 0.00, 0.00 | 928 | M_tree_stump_with_mushrooms (tree-stump-with-mushrooms_color, tree-stump-with-mushrooms_normal) | none |

### world-tavern-and-home-furniture

`Assets/_Project/Art/Generated/Bot/World/world-tavern-and-home-furniture`. Pieces: 10, triangles in all: 10,372.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| grain-sack-cluster | 0.87 × 0.78 × 0.99 | 0.00, 0.00, 0.00 | 1,104 | M_grain_sack_cluster (grain-sack-cluster_color, grain-sack-cluster_normal) | none |
| hanging-iron-lantern | 0.26 × 0.70 × 0.26 | 0.00, 0.00, 0.00 | 868 | M_hanging_iron_lantern (hanging-iron-lantern_color, hanging-iron-lantern_normal) | none |
| rustic-bed | 2.00 × 0.89 × 1.00 | 0.00, 0.00, 0.00 | 956 | M_rustic_bed (rustic-bed_color, rustic-bed_normal) | none |
| shelf-with-clutter | 1.20 × 1.65 × 0.38 | 0.00, 0.00, 0.00 | 3,168 | M_shelf_with_clutter (shelf-with-clutter_color, shelf-with-clutter_normal) | none |
| tavern-bench | 1.60 × 0.46 × 0.42 | 0.00, 0.00, 0.00 | 356 | M_tavern_bench (tavern-bench_color, tavern-bench_normal) | none |
| wall-torch-sconce | 0.24 × 0.72 × 0.33 | 0.00, 0.00, 0.16 | 696 | M_wall_torch_sconce (wall-torch-sconce_color, wall-torch-sconce_normal) | none |
| wooden-barrel | 0.62 × 0.85 × 0.63 | 0.00, 0.00, 0.00 | 896 | M_wooden_barrel (wooden-barrel_color, wooden-barrel_normal) | none |
| wooden-crate | 0.76 × 0.75 × 0.76 | 0.00, 0.00, 0.00 | 1,044 | M_wooden_crate (wooden-crate_color, wooden-crate_normal) | none |
| wooden-cupboard | 1.10 × 1.85 × 0.53 | 0.00, 0.00, 0.00 | 828 | M_wooden_cupboard (wooden-cupboard_color, wooden-cupboard_normal) | none |
| wooden-stool | 0.36 × 0.49 × 0.36 | 0.00, 0.00, 0.00 | 456 | M_wooden_stool (wooden-stool_color, wooden-stool_normal) | none |

### world-town-tavern-craft

`Assets/_Project/Art/Generated/Bot/World/world-town-tavern-craft`. Pieces: 60, triangles in all: 49,488.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| ale-keg-small | 0.51 × 0.45 × 0.38 | 0.00, 0.00, 0.00 | 1,580 | M_ale-keg-small (ale-keg-small_color, ale-keg-small_normal) | none |
| barrel-broken-staves | 1.42 × 0.78 × 1.08 | 0.00, 0.00, 0.00 | 748 | M_barrel-broken-staves (barrel-broken-staves_color, barrel-broken-staves_normal) | none |
| barrel-cluster-three | 1.28 × 0.85 × 1.11 | 0.00, 0.00, 0.00 | 3,936 | M_barrel-cluster-three (barrel-cluster-three_color, barrel-cluster-three_normal) | none |
| barrel-half-tub | 0.78 × 0.42 × 0.77 | 0.00, 0.00, 0.00 | 1,212 | M_barrel-half-tub (barrel-half-tub_color, barrel-half-tub_normal) | none |
| barrel-open-empty | 0.65 × 0.85 × 0.65 | 0.00, 0.00, 0.00 | 1,504 | M_barrel-open-empty (barrel-open-empty_color, barrel-open-empty_normal) | none |
| barrel-tall-closed | 0.74 × 1.00 × 0.74 | 0.00, 0.00, 0.00 | 1,344 | M_barrel-tall-closed (barrel-tall-closed_color, barrel-tall-closed_normal) | none |
| bench-short-hearth | 0.90 × 0.41 × 0.32 | 0.00, 0.00, 0.00 | 80 | M_bench-short-hearth (bench-short-hearth_color, bench-short-hearth_normal) | none |
| blacksmith-anvil | 0.71 × 0.86 × 0.53 | 0.00, 0.00, 0.00 | 740 | M_blacksmith-anvil (blacksmith-anvil_color, blacksmith-anvil_normal) | none |
| candelabra-iron-standing | 0.48 × 1.58 × 0.40 | 0.00, 0.00, 0.00 | 764 | M_candelabra-iron-standing (candelabra-iron-standing_color, candelabra-iron-standing_normal) | none |
| carpenter-workbench | 1.80 × 0.94 × 0.90 | 0.00, 0.00, 0.00 | 624 | M_carpenter-workbench (carpenter-workbench_color, carpenter-workbench_normal) | none |
| chair-armchair-rustic | 0.60 × 1.00 × 0.52 | 0.00, 0.00, 0.00 | 532 | M_chair-armchair-rustic (chair-armchair-rustic_color, chair-armchair-rustic_normal) | none |
| chair-tavern-simple | 0.44 × 0.95 × 0.42 | 0.00, 0.00, 0.00 | 388 | M_chair-tavern-simple (chair-tavern-simple_color, chair-tavern-simple_normal) | none |
| chair-tavern-spindle | 0.46 × 1.02 × 0.47 | 0.00, 0.00, 0.00 | 444 | M_chair-tavern-spindle (chair-tavern-spindle_color, chair-tavern-spindle_normal) | none |
| cooking-pot-copper | 0.48 × 0.29 × 0.37 | 0.00, 0.00, 0.00 | 832 | M_cooking-pot-copper (cooking-pot-copper_color, cooking-pot-copper_normal) | none |
| crate-large-closed | 0.91 × 0.80 × 0.92 | 0.00, 0.00, 0.00 | 596 | M_crate-large-closed (crate-large-closed_color, crate-large-closed_normal) | none |
| crate-medium-open | 0.71 × 0.59 × 0.69 | 0.00, 0.00, 0.00 | 572 | M_crate-medium-open (crate-medium-open_color, crate-medium-open_normal) | none |
| crate-narrow-long | 1.41 × 0.40 × 0.47 | 0.00, 0.00, 0.00 | 596 | M_crate-narrow-long (crate-narrow-long_color, crate-narrow-long_normal) | none |
| crate-slatted-produce | 0.60 × 0.35 × 0.45 | 0.00, 0.00, 0.00 | 1,772 | M_crate-slatted-produce (crate-slatted-produce_color, crate-slatted-produce_normal) | none |
| crate-stack-pair | 0.77 × 1.25 × 0.77 | 0.00, 0.00, 0.00 | 1,192 | M_crate-stack-pair (crate-stack-pair_color, crate-stack-pair_normal) | none |
| earthenware-bowls-set | 0.51 × 0.08 × 0.46 | 0.00, 0.00, 0.00 | 720 | M_earthenware-bowls-set (earthenware-bowls-set_color, earthenware-bowls-set_normal) | none |
| forge-bellows | 1.44 × 0.67 × 0.60 | 0.00, 0.00, 0.00 | 524 | M_forge-bellows (forge-bellows_color, forge-bellows_normal) | none |
| hay-bale-round | 0.92 × 0.92 × 0.92 | 0.00, 0.00, 0.00 | 720 | M_hay-bale-round (hay-bale-round_color, hay-bale-round_normal) | none |
| hay-bale-stacked | 0.99 × 0.76 × 0.66 | 0.00, 0.00, 0.00 | 136 | M_hay-bale-stacked (hay-bale-stacked_color, hay-bale-stacked_normal) | none |
| hearth-tools-rack | 0.31 × 0.93 × 0.30 | 0.00, 0.00, 0.00 | 464 | M_hearth-tools-rack (hearth-tools-rack_color, hearth-tools-rack_normal) | none |
| iron-cauldron | 0.65 × 0.63 × 0.59 | 0.00, 0.00, 0.00 | 1,160 | M_iron-cauldron (iron-cauldron_color, iron-cauldron_normal) | none |
| lantern-hanging-chain | 0.21 × 0.65 × 0.21 | 0.00, 0.00, 0.00 | 1,072 | M_lantern-hanging-chain (lantern-hanging-chain_color, lantern-hanging-chain_normal) | none |
| lantern-post-standing | 0.95 × 2.10 × 0.75 | 0.00, 0.00, 0.00 | 540 | M_lantern-post-standing (lantern-post-standing_color, lantern-post-standing_normal) | none |
| lantern-table-iron | 0.17 × 0.33 × 0.17 | 0.00, 0.00, 0.00 | 328 | M_lantern-table-iron (lantern-table-iron_color, lantern-table-iron_normal) | none |
| lantern-wall-bracket | 0.17 × 0.43 × 0.37 | 0.00, 0.00, 0.00 | 424 | M_lantern-wall-bracket (lantern-wall-bracket_color, lantern-wall-bracket_normal) | none |
| market-stall-awning-01 | 2.46 × 2.32 × 1.43 | 0.00, 0.00, 0.00 | 1,448 | M_market-stall-awning-01 (market-stall-awning-01_color, market-stall-awning-01_normal) | none |
| market-stall-awning-02 | 2.56 × 2.37 × 1.67 | 0.00, 0.00, 0.00 | 1,640 | M_market-stall-awning-02 (market-stall-awning-02_color, market-stall-awning-02_normal) | none |
| pier-dock-post | 0.71 × 1.20 × 0.41 | 0.00, 0.00, 0.00 | 1,012 | M_pier-dock-post (pier-dock-post_color, pier-dock-post_normal) | none |
| plank-stack-lumber | 2.17 × 0.34 × 1.24 | 0.00, 0.00, 0.00 | 1,200 | M_plank-stack-lumber (plank-stack-lumber_color, plank-stack-lumber_normal) | none |
| quench-trough | 1.25 × 0.52 × 0.54 | 0.00, 0.00, 0.00 | 304 | M_quench-trough (quench-trough_color, quench-trough_normal) | none |
| rolled-fishing-net | 1.19 × 0.48 × 0.47 | 0.00, 0.00, 0.00 | 784 | M_rolled-fishing-net (rolled-fishing-net_color, rolled-fishing-net_normal) | none |
| sack-flat-pile | 0.85 × 0.57 × 0.69 | 0.00, 0.00, 0.00 | 948 | M_sack-flat-pile (sack-flat-pile_color, sack-flat-pile_normal) | none |
| sack-leaning-pair | 0.79 × 0.74 × 0.48 | 0.00, 0.00, 0.00 | 632 | M_sack-leaning-pair (sack-leaning-pair_color, sack-leaning-pair_normal) | none |
| sack-open-grain | 0.70 × 0.63 × 0.53 | 0.00, 0.00, 0.00 | 380 | M_sack-open-grain (sack-open-grain_color, sack-open-grain_normal) | none |
| sack-single-upright | 0.48 × 0.73 × 0.47 | 0.00, 0.00, 0.00 | 316 | M_sack-single-upright (sack-single-upright_color, sack-single-upright_normal) | none |
| stone-forge-hearth | 1.51 × 1.10 × 1.08 | 0.00, 0.00, 0.00 | 528 | M_stone-forge-hearth (stone-forge-hearth_color, stone-forge-hearth_normal) | none |
| stone-wall-low-segment | 2.20 × 1.07 × 0.60 | 0.00, 0.00, 0.00 | 1,584 | M_stone-wall-low-segment (stone-wall-low-segment_color, stone-wall-low-segment_normal) | none |
| stool-bar-tall | 0.42 × 0.76 × 0.42 | 0.00, 0.00, 0.00 | 480 | M_stool-bar-tall (stool-bar-tall_color, stool-bar-tall_normal) | none |
| stool-four-leg-square | 0.36 × 0.46 × 0.36 | 0.00, 0.00, 0.00 | 268 | M_stool-four-leg-square (stool-four-leg-square_color, stool-four-leg-square_normal) | none |
| stool-three-leg-low | 0.32 × 0.30 × 0.33 | 0.00, 0.00, 0.00 | 140 | M_stool-three-leg-low (stool-three-leg-low_color, stool-three-leg-low_normal) | none |
| table-broken-tavern | 1.33 × 0.78 × 1.18 | 0.00, 0.00, 0.00 | 320 | M_table-broken-tavern (table-broken-tavern_color, table-broken-tavern_normal) | none |
| table-long-feast | 2.20 × 0.77 × 0.85 | 0.00, 0.00, 0.00 | 572 | M_table-long-feast (table-long-feast_color, table-long-feast_normal) | none |
| table-round-tavern | 1.20 × 0.76 × 1.20 | 0.00, 0.00, 0.00 | 456 | M_table-round-tavern (table-round-tavern_color, table-round-tavern_normal) | none |
| table-square-tavern | 0.95 × 0.76 × 0.95 | 0.00, 0.00, 0.00 | 400 | M_table-square-tavern (table-square-tavern_color, table-square-tavern_normal) | none |
| tallow-candle-cluster | 0.30 × 0.20 × 0.30 | 0.00, 0.00, 0.00 | 744 | M_tallow-candle-cluster (tallow-candle-cluster_color, tallow-candle-cluster_normal) | none |
| tankard-cluster | 0.28 × 0.14 × 0.29 | 0.00, 0.00, 0.00 | 1,092 | M_tankard-cluster (tankard-cluster_color, tankard-cluster_normal) | none |
| tavern-bottles-cluster | 0.47 × 0.31 × 0.26 | 0.00, 0.00, 0.00 | 1,036 | M_tavern-bottles-cluster (tavern-bottles-cluster_color, tavern-bottles-cluster_normal) | none |
| two-wheel-handcart | 1.78 × 0.86 × 1.12 | 0.00, 0.00, 0.00 | 1,992 | M_two-wheel-handcart (two-wheel-handcart_color, two-wheel-handcart_normal) | none |
| wine-cask-horizontal | 1.06 × 0.96 × 0.84 | 0.00, 0.00, 0.00 | 1,636 | M_wine-cask-horizontal (wine-cask-horizontal_color, wine-cask-horizontal_normal) | none |
| wood-fence-gate | 1.35 × 1.05 × 0.12 | 0.00, 0.00, 0.00 | 312 | M_wood-fence-gate (wood-fence-gate_color, wood-fence-gate_normal) | none |
| wood-fence-section | 2.00 × 1.05 × 0.18 | 0.00, 0.00, 0.00 | 244 | M_wood-fence-section (wood-fence-section_color, wood-fence-section_normal) | none |
| wooden-plates-stack | 0.56 × 0.10 × 0.29 | 0.00, 0.00, 0.00 | 1,280 | M_wooden-plates-stack (wooden-plates-stack_color, wooden-plates-stack_normal) | none |
| wooden-sawhorse | 1.10 × 0.69 × 0.59 | 0.00, 0.00, 0.00 | 148 | M_wooden-sawhorse (wooden-sawhorse_color, wooden-sawhorse_normal) | none |
| wooden-wheelbarrow | 1.54 × 0.67 × 0.67 | 0.00, 0.00, 0.00 | 960 | M_wooden-wheelbarrow (wooden-wheelbarrow_color, wooden-wheelbarrow_normal) | none |
| woven-rug-rectangular | 2.12 × 0.01 × 1.31 | 0.00, 0.00, 0.00 | 620 | M_woven-rug-rectangular (woven-rug-rectangular_color, woven-rug-rectangular_normal) | none |
| woven-rug-runner | 2.52 × 0.01 × 0.76 | 0.00, 0.00, 0.00 | 468 | M_woven-rug-runner (woven-rug-runner_color, woven-rug-runner_normal) | none |

### world-village-and-road-clutter

`Assets/_Project/Art/Generated/Bot/World/world-village-and-road-clutter`. Pieces: 10, triangles in all: 23,802.

| Piece | Size (x × y × z m) | Pivot (x, y, z) | Triangles | Materials and textures | Problems |
|---|---|---|---|---|---|
| campfire-ring | 1.29 × 1.15 × 1.28 | 0.00, 0.00, -0.01 | 3,208 |  | none |
| coiled-rope | 0.53 × 0.07 × 0.53 | 0.01, 0.00, 0.00 | 6,252 |  | none |
| firewood-stack | 1.40 × 0.64 × 0.62 | 0.00, 0.00, 0.00 | 856 |  | none |
| hitching-post | 2.00 × 1.10 × 0.15 | 0.00, 0.00, 0.00 | 1,368 |  | none |
| road-milestone | 0.50 × 0.95 × 0.32 | 0.00, 0.00, 0.00 | 334 |  | none |
| road-signpost | 1.26 × 2.30 × 0.81 | -0.05, 0.00, 0.12 | 1,084 |  | none |
| stone-well | 1.96 × 2.21 × 1.50 | -0.02, 0.00, 0.00 | 6,272 |  | none |
| travel-chest | 0.98 × 0.63 × 0.58 | 0.00, 0.00, 0.00 | 1,516 |  | none |
| wooden-bucket | 0.37 × 0.38 × 0.33 | 0.00, 0.00, 0.00 | 1,088 |  | none |
| wooden-cartwheel | 1.10 × 1.10 × 0.28 | 0.00, 0.00, 0.00 | 1,824 |  | none |

No piece has LODs. The heaviest are listed by triangle count above; the game's own props run 200–2,000 triangles.
