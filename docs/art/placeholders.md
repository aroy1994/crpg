# Placeholders in the story scenes (U-4)

Everything still drawn as a capsule, a primitive or greybox in the story scenes, and what replaces it. ✅ means done in U-4. The other entries are either waiting on a download (see `needs.md`) or on an owner decision.

**AA-1 (2026-12-14): Meshy characters.** Where a person below has a Meshy model built on this computer, that model replaces the Polytope figure; the Polytope figure (or capsule) described here is what a computer without the models still shows. Who has a model, the town extras' models and tints, and every fallback are in `meshy-characters.md`. In short: Rook, Lady Thorne, Hale, Penn, Sir Garrick, Father Tobin, Brunna, Elsa Reed, Tobs, Vance and the Ironvein smith as people; Wren, Tobs and Vance in the party; the Hollow Banner thug, cutthroat, archer and sergeant, Mags Vettel, the Blackwood man-at-arms and Raven Knight, the Grey Company veteran, and Wren and Rook as allies in fights; the four trapped miners; and 31 of the 35 town extras (the four children have no model). Still Polytope: Bishop Anselm, Edwin Harrow, Bea Holloway and the other named people without a model. Still the creation figure: the main character.

Scenes: Opening_Deepdelve, Chapel_StWendel, Silverdell, Mine_UpperWorkings, Mine_DeepWorks, Mine_Breach, Road_BurntMill.

## People

| What | Where | Was | Now / replacement |
|---|---|---|---|
| Named NPCs with a settled look (Lady Thorne, Rook, Brunna, Tobin, Vane, Holloway and 18 more) | Silverdell, Chapel, Burnt Mill | Polytope figure (T-4) | ✅ Faction colors from `heraldry-and-symbols.md`: Rook in grey with Ashen red trim; Lady Thorne in Thorne green and white; Sir Garrick and Harrow in Blackwood black, red and silver; Holloway in a Hollow Banner coat with the cut-out banner on her back; Hale in Grey Company grey; the Bishop and his steward in cream, brown and wine. Brunna is dwarf-sized (0.75). |
| Captain Hale, Bishop Anselm, Captain Edwin Harrow | Silverdell | capsule | ✅ Polytope figures; the docs give their pronouns (he/his). |
| Factor Lucan Teague, Nab Fletch | Silverdell | capsule | Capsule kept: the docs don't settle their look. **Owner:** pick a look and I'll add them. |
| Shopkeepers: Maren's Outfitters, Dunstan's Forge, St. Wendel's Stores, Fennick's Alchemicals | Silverdell | capsule | Capsule kept for the same reason (no look in the docs). **Owner:** settle a look for each and they get figures. |
| Dace Hollin, the injured miner | Opening | capsule lying down | Capsule kept: no look in the docs, and lying down needs a lying pose (in `needs.md`). |
| The trapped miners (four) | Mine_UpperWorkings | capsules | ✅ Polytope miners in work clothes (unnamed, like the townsfolk). |
| **The main character** (and any party member without a model) | every scene | primitive figure (AppearanceView: body, head, hair from character creation) | Needs character creation to choose a Polytope body and parts. That is a creation-screen change, beyond U-4. In `needs.md` as a future task. |

## Foes and allies in fights

| Creature | Where | Was | Now |
|---|---|---|---|
| Hollow Banner thug, cutthroat, sergeant; Mags Vettel | Mine, Burnt Mill, Test_Allies | capsule | ✅ Polytope figures in faded browns with Hollow Banner red. The sergeants and Vettel carry the cut-out war banner. |
| Blackwood man-at-arms (and the Raven Knight) | Silverdell | capsule | ✅ Polytope figures in Blackwood black, red and silver. The silver raven badge is too small to read at the game camera; it's in `needs.md` as a decal. |
| Grey Company veteran, Edwin Harrow (C1 fight) | Silverdell, Test_Allies | capsule | ✅ Polytope, Grey Company grey (Harrow with Thorne green trim, as Silverdell's guard captain). |
| Vigil warden | Breach | capsule | ✅ Blender `vigil_warden`: a tall robe, a smooth eyeless mask with the closed ring on its brow, and a ring-topped staff. It uses the translucent blue-white ghost shader and drifts slowly. |
| Ward-frame (`vigil-armor`) | Breach | capsule | ✅ Blender `ward_frame`: pale alloy bands in a standing outline and a ring-bladed staff. It turns slowly. |
| The Hands (`vigil-stone-guardian`) | not placed yet | n/a | ✅ Blender `vigil_hands`: a dark pillar with two great stone hands. Ready for when an encounter uses it. |
| Vigil sentinel (`vigil-phantom-knight`) | not placed yet | n/a | ✅ Blender `vigil_sentinel`: a warden with a bladed ring-staff and a quiver of ward-bolts, in the ghost shader. |
| Stood-up (`touched-wretch`) | Mine | capsule | ✅ Blender `stood_up`: a miner's coat, rope and timber props with no body inside, under the violet frost overlay. |
| Touched horror | Breach | capsule | ✅ Blender `touched_horror`: a crawler's empty shell wrapped in shadow, violet frost spikes and shards of stolen ward-light, under the frost overlay. |
| Ward-wraith | Breach | capsule | ✅ Blender `ward_wraith`: a lantern-shaped scrap of ward-light, in the ghost shader, drifting. |
| Sump slime | Deep Works | capsule | ✅ Blender `sump_slime`: a low lumpy skin with the animated sump-slime shader. |
| Touched rat, hollowling (bat), sluggard (crawler) | Mine, Breach | capsule | Capsule **with the violet frost overlay**. Animal bodies are in `needs.md`. |
| Giant rat, giant centipede | Opening, Mine | capsule | Capsule kept. Animal bodies are in `needs.md`. |
| Wren (as an ally in Silverdell's fight) | Silverdell | capsule | AA-1: her Meshy model when it's built here; otherwise the capsule is kept in that fight. Party members' bodies come from the party, not the scene: companions wear their Meshy models there too (`PartyFigures`); see "main character" above. |

## Surfaces and props

| What | Where | Now |
|---|---|---|
| The sump | Deep Works | ✅ An animated slime skin on the water (it heaves, crawls and catches the light). |
| Greybox boxes for walls, floors and buildings | all | Most are dressed with the Blender kit (T-2 to T-6). The rest are listed in `docs/art/prop-kit.md`. |
| Kit split-rail fence sections (6) | Silverdell, Old Dell | AA-2: replaced by picket runs from the Blender `fences` set on the same lines (plus a wattle garden fence and rail fences at the mine gate). |
| Kit track pieces (8) and two kit crates | Silverdell, mine gate | AA-2: replaced by `mine-kit` rails with a buffer, two ore carts on the rails, a hand cart, a crate stack and a lantern post. |
| Bot stand-ins for the forge (hearth, anvil, quench trough, bellows) | Silverdell, Durgan's forge | AA-2: replaced by the `clutter` smithy pieces (forge hearth, anvil on a stump, trough, bellows, grindstone, bar stock, tools). |
| Greybox boxes for the mill's walls | Road_BurntMill | AA-2: hidden (they still block); soot-tinted `house-interior` walls, corner posts, a hearth and chimney stand on the footing as a burnt shell. |
| Timber-framed houses | Silverdell, Old Dell | AA-2: three shells built from the `house-interior` kit were **added** on empty lots. The T-2 kit cottages stay. |

## The mine scenes: the Blender mine kit (AA-2)

Placed by `GreyboxBuilder.BlenderMine.cs` from `Art/Generated/Blender/mine-kit` and `clutter`. Layout, routes, exits, quest objects, lore books and encounters are unchanged. Where a model file is missing (they are laptop-only), the old prop is used instead.

| What | Where | Was | Now |
|---|---|---|---|
| Timber frames across the 4 m tunnels | Opening, Upper Workings, Deep Works (south tunnel) | T-2 `mine_support_frame` (Upper Workings tunnel, Opening tunnel); nothing in the other tunnels | ✅ `mine_timber_frame`, stretched to 3.75 m wide and 3 m tall |
| Posts in the entrance gallery | Upper Workings | greybox timber boxes | ✅ `mine_timber_post` (the boxes stay, unseen) |
| The mine gate | Opening | T-2 `mine_support_frame`, scaled up | ✅ `mine_timber_double_frame`, scaled to the 5 m mouth |
| Track | Opening (yard and deep gallery), Upper Workings, Deep Works | T-2 `rail_straight` (yard, Upper Workings tunnel) | ✅ `mine_rail_straight`, a `mine_rail_curve` siding in the Upper Workings, `mine_rail_end_stop` at each line's end |
| Ore carts | Opening, Upper Workings, Deep Works | T-2 `ore_cart` (two) | ✅ `mine_cart_loaded`, `mine_cart_empty`, `mine_cart_wrecked`, `mine_hand_cart` |
| Crates | Opening, Upper Workings, Deep Works | T-2 `crate`, `crate_small` | ✅ `mine_crate_stack`, `mine_crate_large`, `mine_crate_small` |
| Lantern posts under the lamps | all three | T-2 `lantern_post` | ✅ `mine_lantern_post`; the lamp's own light now sits in the lantern (no light added) |
| The shaft winch | Upper Workings | T-2 `winch` | ✅ `mine_windlass` inside a `mine_timber_box` |
| Ladders | Opening (the way out), Deep Works, the Breach's crack | T-2 `ladder` | ✅ `mine_ladder` |
| Shoring on the walls | all three | nothing | ✅ `mine_shoring_panel` on north and east walls (the ones the camera faces) |
| Tools and camp things | all three, and the Breach's crack | T-2 `pickaxe` (one) | ✅ clutter set: picks, shovels, buckets, bottles, packs, bedrolls, a crate table |
| Rock walls | all three | T-2 rock chunks on greybox blocks | Kept. The kit's tunnel modules are one mesh each (floor and both walls), so a wall can't fade on its own; see the AA-2 Result. |
| Bedrolls | Upper Workings (Tobs), Deep Works (hideout) | greybox boxes | Kept: the clutter set only has a rolled bedroll (two of those lie beside them). |
| Barrels, sacks, tool rack, powder kegs, rubble | all three | T-2 kit | Kept: the mine kit has no piece for them. |
| The Breach past the breach line | Mine_Breach | Elder kit only | Unchanged: nothing of the mine is placed there. |
## Chapel_StWendel: the Blender chapel kit (AA-2)

Built by `GreyboxBuilder.BlenderChapel.cs` from Y-1's models (`chapel-interior`, `sun-artifacts`, `sun-shrine-and-guild-sign`, `clutter`). The room, spawn points, door, people and lore-text spots are unchanged. If the model files are missing (they are laptop-only), the chapel stays greybox and the builder logs a warning.

| What | Was | Now |
|---|---|---|
| Floor | greybox slab | ✅ `chapel_floor_flagstone` tiles. The slab stays, unseen, for walking and clicks. |
| North and east walls (far from the camera) | greybox boxes, glowing glass boxes for windows | ✅ Full-height kit walls: `chapel_wall_plain_2m`, three `chapel_wall_lancet` on the east, a `chapel_arcade_bay` as the chancel arch with the `chapel_apse` behind it (seen, not entered). The boxes stay, unseen, as the blockers. The glass boxes are gone. |
| South and west walls (between the camera and the room) | greybox boxes that faded | ✅ The kit's low cut-away pieces (`chapel_wall_plain_low`, `chapel_wall_plain_2m_low`, `chapel_wall_doorway_low`), 0.9 m high, so nothing needs to fade. The boxes stay, unseen, as the blockers. |
| The door to Old Dell | timber block | ✅ `chapel_door` in the low doorway. Same click box, name and exit; it still never fades. |
| Roof | none | None. The kit's `chapel_roof_truss_bay` carries its slates and would hide the nave; `chapel_apse_roof` and `chapel_bell_turret` are left for the outside of the chapel. |
| Altar | T-2 `table`, two `candle_cluster` | ✅ `chapel_altar` with `chapel_sun_relief` on its front; on it `sun_plaque_standing`, `sun_chalice`, `book_open`. Two `chapel_candle_stand` beside it carry the two clusters' lights. |
| Bench across the aisle | T-2 `bench` | ✅ `chapel_pew`, stood along the aisle (the bench left 0.9 m either side of it). Two more pews stand against the north wall. |
| Candles in the nave | three T-2 `candle_cluster` | ✅ Three `chapel_candle_stand`, each with one cluster's light. |
| Stands under the primer and the commonplace book | plain boxes | ✅ `chapel_lectern` and `writing_desk` (with a `stool`). |
| Miners' Prayer | a sheet on the wall | The same sheet, on a plain timber board (a primitive): the west wall is now 0.9 m high. **Still a placeholder.** |
| New | n/a | ✅ `chapel_font` and `chapel_offering_table` (with `sun_casket` and `sun_censer`) by the door; `sun_emblem` on the north wall; two `chapel_buttress` and three plain end caps (primitives) where a wall's open end shows; small things between the cots (stools, buckets, bedrolls, a basin, jugs, bowls, a pack, a satchel, herbs, books, a chest). |
| Cots | T-2 `chapel_cot` (eight) | Kept: the Blender sets have a rolled `bedroll` but no cot or bed. |
| St. Wendel's pick on the wall, the firewood | T-2 `pickaxe`, `firewood_stack` | Kept. The pick moved from the middle of the north wall (now the arch) to its east side. |
| Father Tobin, the miner's wife, Inquisitor Rook | Polytope figures | Unchanged here (AA-1's job). |

## How it's built

- Figures: `Tools/Blender/build_figures.py` writes `Assets/_Project/Art/Generated/Figures/*.fbx` and `Tools/Blender/Sources/figures.blend`.
- Shaders: `Crpg/Effects/Ghost`, `Crpg/Effects/FrostOverlay` and `Crpg/Effects/SumpSlime` in `Art/Shaders/`.
- The greybox builder (`GreyboxBuilder.Figures.cs`) puts the right body on each combatant. The capsule stays, invisible, for clicks and highlights. When it's hidden, spell-area highlights show on the ring under the figure instead.
- AA-2: `GreyboxBuilder.BlenderTown.cs` and `GreyboxBuilder.BlenderRoad.cs` place the Blender sets (`Art/Generated/Blender/<set>`) in Silverdell and at the Burnt Mill, straight from the FBX models. Every such piece is named "BM ..."; `BlenderTownSceneTests` checks they block nothing.
