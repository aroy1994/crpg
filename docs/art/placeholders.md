# Placeholders in the story scenes (U-4)

Everything still drawn as a capsule, a primitive or greybox in the story scenes, and what replaces it. ✅ means done in U-4. The other entries are either waiting on a download (see `needs.md`) or on an owner decision.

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
| Wren (as an ally in Silverdell's fight) | Silverdell | capsule | Capsule kept in that fight. Party members' bodies come from the party, not the scene (see "main character" above). |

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

## How it's built

- Figures: `Tools/Blender/build_figures.py` writes `Assets/_Project/Art/Generated/Figures/*.fbx` and `Tools/Blender/Sources/figures.blend`.
- Shaders: `Crpg/Effects/Ghost`, `Crpg/Effects/FrostOverlay` and `Crpg/Effects/SumpSlime` in `Art/Shaders/`.
- The greybox builder (`GreyboxBuilder.Figures.cs`) puts the right body on each combatant. The capsule stays, invisible, for clicks and highlights. When it's hidden, spell-area highlights show on the ring under the figure instead.
- AA-2: `GreyboxBuilder.BlenderTown.cs` and `GreyboxBuilder.BlenderRoad.cs` place the Blender sets (`Art/Generated/Blender/<set>`) in Silverdell and at the Burnt Mill, straight from the FBX models. Every such piece is named "BM ..."; `BlenderTownSceneTests` checks they block nothing.
