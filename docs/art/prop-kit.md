# Prop kit (T-2)

Every model here is built by a script, so any of them can be changed and rebuilt. No pack or paid assets went into them.

## Rebuilding

1. **Models:** `blender.exe --background --python Tools/Blender/build_kit.py -- [--only Mine,Town]`
   - Blender 5.3 writes one FBX per prop to `Assets/_Project/Art/Generated/<Category>/<name>.fbx`.
   - It also writes a `.blend` per category to `Tools/Blender/Sources/kit_<category>.blend`, and the triangle and size report to `Tools/Blender/Sources/kit_report.txt`.
   - Shapes and colors live in `build_kit.py`; the shared helpers are in `Tools/Blender/kitlib.py`.
2. **Prefabs:** *CRPG > Art > Build Kit Prefabs* (`KitLibrary.Build`). Prefabs go to `Art/Generated/Prefabs/<Category>/`.
   - The greybox build runs this first, so step 3 alone is enough after step 1.
   - Prefabs are rebuilt in place, so scenes keep their links.
3. **Scenes:** *CRPG > Build Greybox (Silverdell and the Mine)* places the kit in Silverdell and the three mine levels.

## Conventions

- **Scale:** 1 Unity unit = 1 m (5 ft in rules). A prop's origin is the middle of its footprint, on the ground.
- **Facing:** in Unity a building's front (its door) faces **+Z**. The FBX arrives turned half a circle from Blender's -Y front.
- **Color:** per-vertex color. Each color is a flat painted tone with a slight dark-to-light gradient up the piece and a little noise per face.
  - Colors are picked in sRGB and exported as linear.
  - The ground mesh converts its own colors the same way.
- **Materials:** three shared materials, all on the `Crpg/World/Painted` shader (T-1), so everything fades the same way when it hides the party:
  - *Kit Paint* (vertex colors),
  - *Kit Glow* (warm lit windows, lantern glass, candle flames),
  - *Kit Rune* (violet Elder runes).
- **Colliders:** one box from the model's bounds. A building's box stops at the eaves and leaves the roof's overhang out. The exceptions:
  - No collider: grass, flowers, puddles, track, the fuse, small table props, hanging lanterns, timber frames (their posts stand against the walls), ladders.
  - Trunk only: trees, banner poles, lantern posts.
  - Lucky Strike: the back, the sides and the bar block; the open front doesn't.
  - Elder arch: only the two piers block.
- **Fading:** anything 1.8 m or taller gets a `Fadeable`.
- **Extras:**
  - Lanterns and candles carry a flickering warm light (`LightFlicker`).
  - Buildings with chimneys carry "Smoke Point" markers, where the scene builder puts smoke.
  - The mill wheel turns (`SlowSpin`).
- **Triangle budget:** small props stay under about 1,000 triangles and whole buildings under about 1,700.

## How the scenes use it

**The rule that keeps gameplay stable:** every greybox piece that blocks movement keeps its collider, name and place.
- Kit art either replaces a piece outright (a building, with its own collider) or *dresses* it.
- Dressing means the kit model stands where the box was, the box's renderer goes, and the box keeps blocking.
- Scattered dressing never blocks.

**Silverdell:**
- A painted ground mesh: grass in two greens with dry patches, and worn roads and paths. It rises into hills past the playable edge and behind the mine gate.
- Kit buildings and stone walls, market stalls and shacks.
- The dusk grade (A-1's `Preset_TownDusk`), chimney smoke, and the campfire's flames and smoke.
- Scattered grass, flowers, bushes and stones, kept off the paths and away from anything solid.
- Polytope figures for the NPCs whose look the world docs settle, and five townsfolk walking rounds (`TownsfolkRound`).

**The mine:**
- Kit rock chunks over the wall blocks, and timber frames across the tunnel.
- Track, an ore cart and stores, powder kegs and a fuse at the saboteurs' working, a winch over the shaft.
- The evidence room's table, ledger, letters, sealed order and silver chest.
- Drifting dust and the dungeon grade.

**The Breach:**
- Elder masonry walls, carved pillars, arches at both ends of the ward passage, and carved panels.
- Shattered ward stones throwing violet sparks, and the sealed door.

## Third-party packs in the story scenes

The figures and townsfolk use the free Polytope and Kevin Iglesias packs, the same ones the A-1 look test used.
- Those packs are git-ignored, so a clean clone without them has no figures: the builder skips them and the NPCs stay as capsules.
- Everything else in the kit is ours.

## Props

### Mine (24)

Timber, track, stores and rock for the Deepdelve mine's three levels.

| Prop | Triangles | Size (m, x × depth × height) | Notes |
|---|---:|---|---|
| `mine_support_frame` | 60 | 3.42 x 0.32 x 2.9 | Two posts and a cap beam: the frame that holds up a tunnel roof (3 m wide, 2.8 m tall). |
| `mine_beam` | 12 | 3.0 x 0.28 x 0.28 |  |
| `rubble_small` | 400 | 0.76 x 1.08 x 0.38 |  |
| `rubble_medium` | 640 | 2.04 x 1.98 x 0.67 |  |
| `rubble_large` | 880 | 3.85 x 3.8 x 1.21 |  |
| `collapse_pile` | 984 | 4.2 x 4.12 x 2.58 | A tunnel choked with fallen rock and a snapped beam: blocks a passage 3 m wide. |
| `collapse_beams` | 356 | 2.6 x 2.67 x 0.98 | Broken timbers lying where a frame gave way. |
| `ore_cart` | 248 | 1.4 x 1.08 x 1.28 |  |
| `rail_straight` | 72 | 1.1 x 2.0 x 0.22 | Two meters of track: two rails on four sleepers. |
| `rail_end` | 84 | 1.1 x 2.1 x 0.6 |  |
| `lantern_hanging` | 72 | 0.22 x 0.22 x 0.85 | A lantern on a hook, hung from a beam: its glass glows. |
| `lantern_post` | 120 | 0.61 x 0.22 x 2.23 |  |
| `ladder` | 204 | 0.78 x 0.73 x 3.14 |  |
| `barrel` | 320 | 0.72 x 0.72 x 0.95 |  |
| `crate` | 72 | 0.94 x 0.95 x 0.92 |  |
| `crate_small` | 72 | 0.56 x 0.57 x 0.55 |  |
| `winch` | 148 | 2.36 x 1.59 x 1.98 | A hand winch over a shaft: two A-frames, a drum, a crank and rope. |
| `powder_keg` | 240 | 0.52 x 0.54 x 0.6 |  |
| `powder_kegs_stack` | 720 | 1.02 x 0.64 x 1.22 |  |
| `fuse_coil` | 188 | 1.22 x 0.44 x 0.12 |  |
| `pickaxe` | 24 | 0.9 x 0.6 x 0.21 |  |
| `rock_wall_a` | 320 | 2.83 x 2.76 x 4.0 | A chunk of tunnel wall, about 2 m wide and 3.5 m tall, to stand in a 2 m grid. |
| `rock_wall_b` | 320 | 2.73 x 2.96 x 4.48 |  |
| `rock_wall_c` | 320 | 2.91 x 2.87 x 5.26 |  |

### Elder (19)

Elder Age stonework for the Breach (T-6, per `docs/world/elder-age-look.md`): seamless dark green-black stone (#1E2622) with a pearly sheen, cold blue-white ward-light (#BFD8FF), violet (#7A4FB0) where the Prisoner passed. Rings everywhere, no corners. The Breach uses this kit only.

| Prop | Triangles | Size (m, x × depth × height) | Notes |
|---|---:|---|---|
| `elder_pillar` | 276 | 1.04 x 1.02 x 5.4 | Smooth, seamless, with a spiral ward channel that glows faintly (Ward material). |
| `elder_pillar_broken` | 420 | 1.25 x 2.69 x 2.05 | A fallen pillar, the channel dark. |
| `elder_arch` | 912 | 4.95 x 1.05 x 4.97 | A ring arch: the opening is a closed ring, 4 m across. Box colliders on the two legs only. |
| `elder_wall_panel` | 36 | 4.0 x 0.81 x 4.5 | A plain 4 m wall section, seamless. |
| `elder_wall_cartouche` | 648 | 4.0 x 0.99 x 4.5 | A wall section with an oval scraped flat and rough: a name unmade on purpose. |
| `elder_wall_script` | 804 | 4.0 x 0.84 x 4.5 | A wall section with bands of ring script (rings opened and sealed). |
| `elder_wall_block` | 24 | 2.01 x 2.01 x 4.2 | Plain Elder masonry for the Breach's walls: a 2 m block, no seams. |
| `elder_floor_rings` | 876 | 4.0 x 4.0 x 0.14 | Concentric ring channels set into the floor. No collider (walk over it). |
| `elder_floor_rings_cracked` | 756 | 4.0 x 3.98 x 0.61 | The same, cracked and lifted, violet where the Prisoner passed. No collider. |
| `ward_stone_whole` | 996 | 1.15 x 1.17 x 1.83 | An intact ward stone, cold blue-white light (a light is added in the prefab). |
| `ward_stone_cracked` | 1008 | 1.15 x 1.2 x 1.83 | Cracked; its light flickers (prefab light flickers). |
| `ward_stone_shattered` | 704 | 2.06 x 1.98 x 1.76 | Broken apart, dark. |
| `ward_stone_hero` | 1572 | 3.4 x 3.4 x 2.75 | M6's ward stone, mended (shown after the player mends it). Strong cold light. |
| `ward_stone_hero_broken` | 1184 | 3.4 x 3.4 x 2.64 | M6's ward stone split on its dais, violet frost in the crack. |
| `elder_sealed_door` | 660 | 5.0 x 1.0 x 5.0 | A round door, sealed: a closed ring. |
| `elder_door_open` | 672 | 5.26 x 2.52 x 5.0 | The round door cracked open from the inside, where the Prisoner went out. |
| `warden_alcove` | 520 | 1.95 x 1.42 x 5.12 | A tall niche with a smooth, eyeless mask on a stand. |
| `dark_well` | 668 | 3.15 x 3.15 x 0.46 | A shallow round well, dark water with a faint shimmer (a light in the scene). |
| `breach_edge` | 1064 | 3.07 x 2.63 x 5.15 | Rough mine rock meeting smooth Elder stone in a jagged line: the Breach's signature shot. |

### Story (12)

Props the quests point at (orders, ledgers, the silver chest, the chapel cot), plus the tithe barn and market stalls.

| Prop | Triangles | Size (m, x × depth × height) | Notes |
|---|---:|---|---|
| `sealed_order` | 52 | 0.33 x 0.13 x 0.13 | Lady Thorne's order: a rolled letter tied with a ribbon and a red wax seal. |
| `strongbox` | 60 | 0.72 x 0.51 x 0.54 |  |
| `ledger` | 24 | 0.31 x 0.4 x 0.07 |  |
| `letters` | 60 | 0.39 x 0.41 x 0.06 |  |
| `silver_chest` | 256 | 1.44 x 1.35 x 0.71 | A chest of Blackwood silver, lid open, coins heaped inside. |
| `banner_badge` | 64 | 0.1 x 0.12 x 0.02 | A Hollow Banner badge: a tin shield with an empty ring stamped on it. |
| `chapel_cot` | 84 | 0.8 x 2.0 x 0.7 |  |
| `candle_cluster` | 148 | 0.34 x 0.36 x 0.39 |  |
| `tithe_barn` | 96 | 16.6 x 8.8 x 8.0 | The tithe barn's shell: long stone walls, big doors in the gable end, a steep thatched roof (16 x 8 m). |
| `market_stall_produce` | 492 | 2.7 x 1.59 x 2.5 |  |
| `market_stall_cloth` | 120 | 2.7 x 1.59 x 2.5 |  |
| `market_stall_tools` | 108 | 2.7 x 1.59 x 2.5 |  |

### Town (20)

Modular timber-frame pieces, and Silverdell's named buildings put together from them.

| Prop | Triangles | Size (m, x × depth × height) | Notes |
|---|---:|---|---|
| `wall_timber_frame` | 96 | 4.0 x 0.3 x 3.0 | A 4 m by 3 m timber-framed plaster wall. |
| `wall_timber_window` | 132 | 4.0 x 0.6 x 3.0 |  |
| `wall_timber_door` | 108 | 4.0 x 0.4 x 3.0 |  |
| `wall_plaster_panel` | 24 | 4.0 x 0.34 x 3.0 |  |
| `wall_stone` | 132 | 4.0 x 0.52 x 3.0 |  |
| `roof_thatch` | 20 | 4.0 x 7.0 x 3.05 | A 4 m length of thatched gable roof for a 6 m deep house, with a heavy eave. |
| `roof_shingle` | 20 | 4.1 x 7.0 x 2.8 |  |
| `chimney` | 36 | 1.05 x 1.05 x 4.7 |  |
| `porch` | 48 | 4.2 x 2.27 x 3.19 | A 4 m roofed porch on posts, for a door or a tavern front. |
| `house_small_a` | 576 | 6.8 x 6.2 x 6.7 |  |
| `house_small_b` | 456 | 5.8 x 6.2 x 6.7 |  |
| `house_long` | 1056 | 10.8 x 7.2 x 9.7 |  |
| `thorne_manor` | 1686 | 18.0 x 11.27 x 12.5 | Lady Thorne's modest fortified house: a stone two-storey hall with a round tower and a walled forecourt. |
| `chapel_st_wendel` | 272 | 11.85 x 7.0 x 14.6 | The miners' chapel: a stone nave with a bell tower at the far end and a carved pick over the door. |
| `mill` | 684 | 7.8 x 7.5 x 9.0 | The mill: a stone and timber house on the race, with a hub for its wheel on the -Y side. |
| `mill_wheel` | 540 | 1.75 x 5.8 x 5.8 | The wheel (turns about its local X axis in Unity): 5 m across, 16 paddles. |
| `lucky_strike` | 1692 | 11.7 x 9.2 x 9.7 | The Lucky Strike: a two-storey tavern whose taproom opens to the street (-Y) under a deep porch. |
| `assay_house` | 476 | 6.8 x 7.2 x 5.52 | A squat stone house with barred windows and a scale over the door. |
| `counting_house` | 1140 | 9.8 x 9.77 x 9.7 | House Fennimore's counting-house: smooth plaster, three storeys, a shingle roof and a blue banner. |
| `guildhall` | 1280 | 11.8 x 10.72 x 9.7 | The Deepdelve Compact's guildhall: a broad stone hall, a crossed-picks shield over the door. |

### Boomtown (8)

The Diggings' rough edge: tents, shacks, a lean-to, signs and the mine-gate headframe.

| Prop | Triangles | Size (m, x × depth × height) | Notes |
|---|---:|---|---|
| `tent_canvas` | 44 | 3.28 x 2.6 x 2.1 |  |
| `tent_large` | 56 | 5.3 x 4.0 x 3.1 | A big wall tent (a store or a mess tent): walls under a pitched canvas roof. |
| `shack_a` | 240 | 4.5 x 3.78 x 2.93 |  |
| `shack_b` | 216 | 3.9 x 3.58 x 2.92 |  |
| `lean_to` | 276 | 3.2 x 2.16 x 2.23 |  |
| `signboard` | 48 | 2.2 x 0.17 x 2.2 | A boomtown sign on two posts (the board is blank: text is added in Unity if needed). |
| `hitching_rail` | 48 | 2.9 x 0.14 x 1.12 |  |
| `headframe` | 232 | 4.74 x 3.23 x 9.73 | The mine-gate headframe: a tall timber A-frame over the shaft with a sheave wheel at the top (6 x 4 x 9 m). |

### Dressing (15)

Set dressing for streets and yards.

| Prop | Triangles | Size (m, x × depth × height) | Notes |
|---|---:|---|---|
| `fence_section` | 48 | 3.1 x 0.18 x 1.2 | 3 m of split-rail fence. |
| `stone_wall_section` | 652 | 3.06 x 0.62 x 1.17 |  |
| `cart` | 148 | 3.15 x 1.38 x 1.15 | A two-wheeled handcart. |
| `wagon` | 268 | 5.35 x 1.91 x 2.5 | A four-wheeled freight wagon with a canvas cover. |
| `sacks` | 240 | 1.03 x 1.09 x 0.81 |  |
| `sack_pile` | 640 | 1.83 x 1.46 x 1.36 |  |
| `firewood_stack` | 240 | 1.01 x 1.0 x 0.56 |  |
| `tools_rack` | 96 | 1.8 x 0.16 x 1.6 |  |
| `market_goods` | 420 | 2.18 x 1.39 x 0.55 | Baskets and crates of produce for a stall front. |
| `well` | 240 | 2.4 x 2.14 x 3.0 |  |
| `trough` | 24 | 2.0 x 0.6 x 0.55 |  |
| `laundry_line` | 96 | 5.1 x 0.1 x 2.2 |  |
| `banner_pole` | 52 | 1.05 x 0.12 x 4.0 |  |
| `bench` | 36 | 1.6 x 0.4 x 0.5 |  |
| `table` | 60 | 1.6 x 0.9 x 0.83 |  |

### Nature (14)

Rocks, trees, bushes, grass and mud.

| Prop | Triangles | Size (m, x × depth × height) | Notes |
|---|---:|---|---|
| `rock_a` | 160 | 1.01 x 0.99 x 0.57 |  |
| `rock_b` | 160 | 1.64 x 1.55 x 0.76 |  |
| `rock_c` | 160 | 0.76 x 0.71 x 0.77 |  |
| `boulder` | 160 | 3.1 x 2.91 x 2.3 |  |
| `stump` | 92 | 1.0 x 1.1 x 0.52 |  |
| `log` | 56 | 3.0 x 0.6 x 0.6 |  |
| `bush_a` | 100 | 1.68 x 1.72 x 0.8 |  |
| `bush_b` | 100 | 2.46 x 2.16 x 1.27 |  |
| `tree_a` | 196 | 4.12 x 4.15 x 5.92 |  |
| `tree_b` | 236 | 5.69 x 5.12 x 7.95 |  |
| `tree_c` | 76 | 4.0 x 4.0 x 6.95 | A dark fir for the deep woods' edge: stacked cones. |
| `grass_patch` | 96 | 1.46 x 1.38 x 0.55 |  |
| `flower_patch` | 296 | 1.46 x 1.38 x 0.55 |  |
| `mud_puddle` | 80 | 2.0 x 1.4 x 0.04 |  |

**102 props** in all.
