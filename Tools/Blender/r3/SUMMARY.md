# r3 — summary (Blender-only art pass, 2026-12-17)

Rebuilds of models the feature batches made in a hurry, plus missing props, to the Blender 2 standard
(`../SUMMARY.md`, `../BRIEF.md`). Nothing in `C:\Users\antho\CRPG` was changed. The feature batch imports from here.

Conventions as Blender 2: FBX 1 unit = 1 m, old export axes (-Z forward, Y up: Unity reads x wide, y tall, z deep),
pivots on the base centre unless a row says otherwise. Sizes below are Unity order **x × y(up) × z**.

## Status

| Part | Status |
|---|---|
| 1 Ground cover (12) | done, 3 review rounds |
| 2 Missing props (19) | done, 2–3 review rounds |
| 3 Banners (3) | done, 2 review rounds |
| 4 Model queue (2026-12-18) | MQ-2 to MQ-6 and MQ-12 done (9 pieces), plus the graveyard's lychgate and shrine (FF-0), 2–3 review rounds; MQ-1 and MQ-7 then made through Meshy (section 5) |
| 5 Meshy animals (2026-12-18) | MQ-7, MQ-13 (all 14 companions) and MQ-1 done: 27 pieces, 9 of the companions rigged with idle, walk, attack and hit; 695 credits; 3 review rounds |

## 1. Ground cover — replaces `Assets/_Project/Art/Generated/GroundCover/gc_*.fbx` (EE-2, `Tools/Blender/build_ground_cover.py`)

All 12 keep their name and origin (base centre on the ground), so they swap in place. Soft painted alpha cards on one
shared 2K atlas `ground_cover` (BaseColor+alpha, Normal, Mask), one material slot `ground_cover`, UV0 on the atlas,
custom normals bent up and out of the clump, one vertex-colour layer `sway` (R bend 0 root → 1 tip, G phase per card,
B flutter 0 root edge → 1 far edge). No LODs (all far under 2k). Autumn: turning and straw grass with seed heads, late
flowers with some heads gone to seed, bracken going rust, dock gone to rusty seed, ripe wheat.

| Piece | New size | Old size | Tris (old) | Material | Path |
|---|---|---|---|---|---|
| gc_grass_tuft | 0.41 × 0.38 × 0.38 | 0.37 × 0.34 × 0.32 | 48 (90) | ground_cover | `r3/groundcover/fbx/gc_grass_tuft.fbx` |
| gc_grass_short | 0.29 × 0.18 × 0.29 | 0.26 × 0.17 × 0.24 | 24 (70) | ground_cover | `r3/groundcover/fbx/gc_grass_short.fbx` |
| gc_grass_dry | 0.43 × 0.49 × 0.43 | 0.47 × 0.48 × 0.51 | 48 (80) | ground_cover | `r3/groundcover/fbx/gc_grass_dry.fbx` |
| gc_flowers_white | 0.43 × 0.44 × 0.42 | 0.42 × 0.40 × 0.27 | 40 (99) | ground_cover | `r3/groundcover/fbx/gc_flowers_white.fbx` |
| gc_flowers_yellow | 0.39 × 0.43 × 0.37 | 0.31 × 0.40 × 0.40 | 40 (99) | ground_cover | `r3/groundcover/fbx/gc_flowers_yellow.fbx` |
| gc_flowers_blue | 0.41 × 0.43 × 0.40 | 0.38 × 0.39 × 0.38 | 40 (90) | ground_cover | `r3/groundcover/fbx/gc_flowers_blue.fbx` |
| gc_fern | 0.72 × 0.32 × 0.74 | 0.71 × 0.24 × 0.69 | 48 (84) | ground_cover | `r3/groundcover/fbx/gc_fern.fbx` |
| gc_weeds | 0.45 × 0.58 × 0.52 | 0.43 × 0.60 × 0.51 | 36 (72) | ground_cover | `r3/groundcover/fbx/gc_weeds.fbx` |
| gc_moss | 0.29 × 0.02 × 0.27 | 0.25 × 0.08 × 0.26 | 16 (60) | ground_cover | `r3/groundcover/fbx/gc_moss.fbx` |
| gc_reeds | 0.50 × 1.28 × 0.47 | 0.49 × 1.31 × 0.39 | 56 (88) | ground_cover | `r3/groundcover/fbx/gc_reeds.fbx` |
| gc_wheat | 0.36 × 0.99 × 0.31 | 0.30 × 1.08 × 0.32 | 32 (250) | ground_cover | `r3/groundcover/fbx/gc_wheat.fbx` |
| gc_kale | 0.37 × 0.17 × 0.35 | 0.33 × 0.23 × 0.33 | 68 (36) | ground_cover | `r3/groundcover/fbx/gc_kale.fbx` |

Maps: `r3/groundcover/maps/ground_cover/T_ground_cover_{BaseColor,Normal,Mask}.png` (+ `ground_cover.json`, cell
layout). Previews: `r3/previews/gc_<name>.png` (close three-quarter at 50°, front, side, and a field of 60 copies
beside the 1.8 m figure from the game camera), contact sheet `r3/previews/ground_cover_contact.png`, atlas
`r3/previews/ground_cover_atlas.png`. Scripts: `r3/groundcover/gc_atlas.py`, `gc_build.py`, `run.sh`.

**What the batch must change when importing (the old pieces were vertex-colour only):**
- `Crpg/World/GroundCover` (`Assets/_Project/Art/Shaders/CrpgGroundCover.shader`) took its colour from the vertex
  colours. With these pieces it must sample `_BaseMap` (T_ground_cover_BaseColor, sRGB) on UV0 and **alpha-clip at
  0.5** (Cull Off is already set; it also needs the clip in its ShadowCaster/DepthOnly passes). The vertex colour is
  now `sway`, not a colour: use `sway.r` as the bend weight in place of `pow(height, 1.5)` (keep `_Wind` 0 on moss)
  and optionally `sway.b` for a little flutter. Normal and Mask maps are optional; the shader's lean-up normal still
  works with the custom normals. Mipmaps with coverage preserved (alpha-to-coverage or "Mip Maps Preserve Coverage",
  cutoff 0.5) keep distant clumps from thinning out.
- Import settings: Normals "Import", no lightmap UVs needed (instanced, unlit by lightmaps).

Defaults chosen (ground cover): flowers are yarrow/late daisy (white), tansy/hawkweed (yellow), devil's-bit scabious
and Michaelmas aster (blue), about a quarter gone to seed; kale is a grey-green rosette with a faint purple edge;
reeds carry brown bulrush heads like the old ones; wheat is ripe gold (stands in fields until harvest). gc_wheat and
gc_reeds are squeezed to the old footprint so field rows keep their spacing. gc_moss is now a thin flat cushion
(2 cm; old 8 cm lumps). gc_kale is lower than the old (0.17 vs 0.23 m).

Still off (ground cover): close up, dock and kale leaves are flat painted cards (fine from the game camera); card
edges can show on a level close view; the previews use Cycles, so the shader change above is needed before Unity
shows them right.

## 2–3. Props and banners (22 pieces), all new (no old model; stand-ins for `PH_` placeholders / missing models)

Built with Blender 2's prop pipeline (`../Props/newbuild.py`): low mesh + high mesh baked to BaseColor, Normal
(OpenGL), Mask (R metal, G AO, B curvature, A smoothness) and ORM; LOD1 for pieces over 2k tris; FBX + GLB. Each piece
has **one material named after the piece** (e.g. `toy_horse`), maps in `r3/props/maps/T_<name>_*.png`. FBX
`r3/props/fbx/<name>.fbx`, GLB `r3/props/glb/`, report `r3/props/report/<name>.json`, previews `r3/previews/<name>.png`
(three-quarter at 50°, front, side, with the 1.8 m figure), LOD previews `r3/props/review/`. Scripts:
`r3/props/{common,build,pieces_misc,pieces_camp,pieces_banners}.py`, `run.sh` (`./run.sh --g=<group>` or piece names).
Contact sheet: `r3/previews/props_contact.png`. Pivot: base centre on the ground unless noted.

| Piece | Size (x × y × z) | Tris LOD0/LOD1 | Tex | Stands in for | Pivot / notes |
|---|---|---|---|---|---|
| toy_horse | 0.46 × 0.25 × 0.12 | 838 | 512 | child's toy: wooden pull-horse | board centre; pull cord trails to +x |
| toy_rag_doll | 0.23 × 0.07 × 0.44 | 840 | 512 | child's toy: rag doll | lying on its back, head to +z(Unity) |
| toy_hoop | 0.57 × 0.02 × 0.61 | 358 | 512 | child's toy: hoop and stick | lying flat |
| broom | 0.23 × 1.42 × 0.51 | 270 | 512 | broom | leans on a wall behind it (+z); pivot on the floor at the wall face |
| mop | 0.18 × 1.40 × 0.44 | 210 | 512 | mop | as broom, head down |
| mop_bucket | 0.36 × 1.39 × 0.44 | 822 | 1024 | mop standing in a bucket | bucket centre |
| wheelbarrow | 1.72 × 0.64 × 0.64 | 1228 | 1024 | wheelbarrow | wheel toward +x, handles toward -x; stands on wheel and back legs |
| wheelbarrow_spoil | 1.72 × 0.66 × 0.64 | 1652 | 1024 | wheelbarrow with stone spoil (mine, works) | same as wheelbarrow |
| hen_coop | 1.62 × 1.27 × 1.53 | 3520 / 1760 | 1024 | hen coop, no hens | ramp and pop-hole at the front |
| wash_stand_shaving | 0.66 × 1.42 × 0.47 | 2088 / 1044 | 1024 | shaving mirror and razor on a wash-stand | basin, jug, towel, mirror on a post |
| eel_trap | 1.12 × 0.31 × 0.31 | 876 | 1024 | eel / fish trap | wicker cone lying along x |
| campfire_ring | 1.43 × 0.18 × 1.46 | 864 | 1024 | campfire ring with ash | cold: no glow (add the fire effect in Unity if lit) |
| bread_oven | 2.11 × 1.73 × 1.72 | 873 | 1024 | domed outdoor bread oven (mill bakehouse) | mouth faces -z (front); peel and door board lean on the plinth |
| cooling_rack | 1.15 × 1.55 × 0.50 | 2448 / 1224 | 1024 | bread cooling racks | three shelves of loaves, cloth on top |
| cart_wheel_loose | 1.37 × 0.15 × 1.00 | 544 | 1024 | loose cart wheel | hub centre; one spoke broken, the piece beside it |
| cart_wheel_off | 3.15 × 1.15 × 1.83 | 2232 / 1116 | 1024 | cart with a wheel off (smithy) | same footprint and pivot as Dressing `cart`; -z wheel off, leaning on the side; axle on blocks |
| spear | 2.21 × 0.06 × 0.04 | 272 | 1024 | a single spear | lying along x, head +x; pivot mid-shaft |
| spear_stack | 0.91 × 2.15 × 0.92 | 1540 | 1024 | spears stacked by the tent door, heads together | five spears, cord where they cross |
| spear_stand | 1.44 × 2.33 × 0.64 | 1704 | 1024 | spear stand (Banners' racks, Deep Works `banner-spears`) | no shields, no badge |
| banner_grey_company | 1.06 × 4.00 × 0.12 | 352 | 1024 | Grey Company banner | pole at the origin, cloth to +x (Dressing `banner_pole` layout) |
| hollow_banner_hanging | 1.24 × 1.77 × 0.06 | 1180 | 1024 | Hollow Banner war banner, middle cut out (Hideout crates) | **pivot = the hanging point**, everything below y = 0 |
| hollow_banner_strip | 0.10 × 0.48 × 0.10 | 280 | 512 | tie-back strip of old banner (Banners' tent flap) | **pivot = knot centre on a 6 cm pole at the origin** (pole not included), hangs below |

Also usable, built earlier in r2: `r2/thornvale-road` `camp_flag` (the Company flag on a cairn-set pole) and
`weapon_rack` (spear rack with Company shields).

Defaults chosen (props):
- Toys: painted pull-horse with a worn red saddle cloth; doll in a blue dress with a red kerchief and yarn plaits,
  thread-stitch eyes, no mouth; hoop of bent ash with a cord-bound joint.
- Spears: 2.2 m ash shafts, leaf-shaped steel heads, iron butt caps, leather grip.
- Campfire: twelve fieldstones, an ash bed with a charcoal centre, three half-burnt logs. Cold, nothing glows (BRIEF:
  warm glows only, and the game adds fire as an effect).
- Oven: clay dome on a rubble-stone plinth, stone arched mouth with a sooted face, a flue stub, peel and door board.
- Cart wheel off: Dressing's handcart, so it matches the cart already in town.
- Grey Company banner: undyed grey, one white stripe down the middle, a paler unpicked square by the pole where the
  old colours were (no red border, nothing on it), frayed foot.
- Hollow Banner: faded red cloth, square hole slightly above centre with a darker hacked hem, foot torn into tails,
  nailed to a crossbar hung from a cord loop. The empty square is the only mark (no text, logo or other badge).
- Skipped as asked: the cat, the dog and the hens.

Still off (props):
- Thin things (spear shafts, broom handle, pull cord) are true to size, so they read thin from the game camera.
- hollow_banner_strip looks like a cup of cloth on its own because the pole it wraps is not part of the piece.
- Oven plinth stones are rather regular courses (baked detail on a box); fine from the camera, plain up close.
- cart_wheel_off's tilt is slight (6 cm drop at the bare axle).
- Not yet checked in Unity from the game camera under scene light (Unity was off-limits in this pass).
- A reference picture would have helped for: the Grey Company's banner proportions, the Hollow Banners' banner shape
  and hole size, and the mill bakehouse's oven.

## 4. Model queue

On 2026-12-17 there was no queue yet. On 2026-12-18 the "Model queue" in `docs/world-objects.md` (origin/main 0454de39)
listed MQ-1 to MQ-7; this round built MQ-2 to MQ-6 and the graveyard's lychgate and shrine, which stand in from the old
kit today (TASKS.md FF-0, "For the owner" 3; `GreyboxBuilder.DellValley.cs` `Graveyard()`).

Same pipeline and conventions as section 2–3. Script `r3/props/pieces_mq.py` (`./run.sh --g=mq`); previews
`r3/previews/<name>.png`; contact sheet `r3/previews/model_queue_contact.png` (three-quarter and front views).

**Hinged pieces pivot on the hinge line** (the hinge knuckles' or eyes' vertical axis, at the foot), so the game swings
them by rotating about their own origin's up axis: `house_shutter_leaf_l`, `house_shutter_leaf_r`, `field_gate_hinged`.

**Glass slot (MQ-3).** `lantern_post` and `lychgate` have **two material slots**: `M_<name>` and `M_<name>_Glass`, the
four horn panes of the lamp. Both slots read the same baked maps (`r3/props/maps/T_<name>_*.png`); the glow is the extra `T_<name>_Emission.png` (amber on the panes only, black elsewhere)
like every Blender 2 lamp. In Unity make the Glass material twice: **lit** (emission map on, warm, as the preview) and
**dark** (emission off, base colour × 0.6), and swap `renderer.sharedMaterials[1]`. Import with "Material Creation Mode:
by name". (`r3/props/build.py` adds the slot when a piece is registered with `glass_slot`.)

| ID | Piece | Size (x × y × z) | Tris LOD0/LOD1 | Tex | Pivot / notes |
|---|---|---|---|---|---|
| MQ-2 | house_shutters_open | 2.18 × 1.20 × 0.13 | 1152 | 1024 | **Same origin as `house_shutters`** (window centre, sill height). The pair folded back flat either side of the 1.0 × 1.2 m window, plain faces out, ledges toward the wall; hinge pins at x = ±0.5 run 5 cm into the wall (+z Unity is into the wall, the wall face is z = 0); iron shutter dogs hold the outer edges. Wider than the queue's 2.0 because of the dogs. |
| MQ-2 | house_shutter_leaf_l | 0.51 × 1.20 × 0.06 | 492 | 1024 | **Pivot on the hinge line** at the sill: closed, the leaf runs to +x from its hinge; rotate −180° about up to fold it open onto the wall (it then matches `house_shutters_open`). Ledges, Z-brace and strap hinges on the outer face. |
| MQ-2 | house_shutter_leaf_r | 0.51 × 1.20 × 0.07 | 492 | 1024 | **Pivot on the hinge line**: the left leaf's mirror, running to −x; rotate +180° to open. Place the pair's pivots at x = ±0.5 from the window centre. |
| MQ-3 | lantern_post | 0.50 × 2.60 × 0.26 | 752 | 1024 | Base centre. Oak post on a chamfered foot, iron bands, a cross-arm for the lamplighter's ladder, a square iron lantern with four horn panes (**Glass slot**), iron hood and brass finial. The light itself stays a Unity light. |
| MQ-4 | field_gate_hinged | 3.07 × 1.12 × 0.12 | 948 | 1024 | **Pivot on the hinge axis at the ground**; the gate runs to +x (head at x = 3.0, latch pin to 3.04) and its bottom rail is 0.12 m up. Five bars, heel and head stiles, a diagonal brace from the heel's foot to the top rail, a middle stile, strap hinges with eyes round the axis. No posts: the fence's gate posts hang it. |
| MQ-12 | field_gate_wicket | 1.43 × 1.10 × 0.10 | 648 | 1024 | **Pivot on the hinge axis at the ground**, running to +x like MQ-4. A three-bar oak wicket (oak_weathered, iron_worn) for Old Dell's 1.35 m field gaps. The leaf is 1.35 m from the axis to the head stile; the hinge eyes and the latch tip take the size to 1.43. Bars at 0.2, 0.6 and 1.05 m (the top one heavier), the bottom of the leaf 0.06 m off the ground. One brace from the heel's foot up to the head's top. Strap hinges with eyes round the axis. A flat drop-latch bar at 0.95 m. |
| MQ-12 | field_gate_wicket_posts | 1.72 × 1.37 × 0.17 | 336 | 1024 | **Same origin as the leaf** (the hinge axis at the ground): place both at one transform and swing only the leaf. Two 0.14 m oak posts standing 1.3 m out of the ground, 0.04 m below it, with end-grain caps. The hanging post's inner face is at x = −0.03, carrying two iron pintles on the axis at the hinge heights. The shutting post's face is at x = 1.38, carrying the iron latch catch, so the clear opening is 1.41 m. Fit checked shut and swung 65° open (`props/review/mq12_wicket_set.png`). |
| MQ-5 | job_board | 1.64 × 2.23 × 0.45 | 1352 | 1024 | Base centre. Boarded panel on two oak posts under a little boarded gable roof; eight blank notices (paper and linen) nailed up, four torn stubs. No text. The notices are baked into the board's maps (no separate meshes). |
| MQ-6 | memorial_board | 0.86 × 1.30 × 0.14 | 1144 | 1024 | Base centre between the two stakes, which go **into Brannoc Stone's cairn** (set the stakes' feet among the stones, about 0.3 m down). Dark painted board, pegged; pale paint: a border, St. Wendel's pick crossed with a wheat stalk, and seven short strokes for the seven names (no letters). Dried posy and a tallow stub at its foot. |
| FF-0 | lychgate | 3.39 × 3.76 × 2.68 | 7348 / 3674 | 2048 | Base centre. **The path runs along z (Unity) through it; the graveyard wall meets it along x at z = 0.** Four oak posts on stone pads 2.5 m apart across the gap (the greybox's posts are 2.4 m apart: scale x by 0.96 or leave it), stone-slated gable roof, open trusses, bearers' benches each side. St. Corvin's niche with his iron key on the outer left post (−x, −z); on the outer right post an iron bracket and a small lamp (**Glass slot**; the greybox's "St. Corvin's Lamp" light belongs at its panes, about (1.25, 1.7, −1.25) local). Replaces the two `fence_gate_post`s and the `house_roof_ridge`. |
| FF-0 | graveyard_shrine | 0.80 × 1.75 × 0.71 | 1043 | 1024 | Base centre, niche facing −z (Unity). St. Corvin's shrine: rubble-stone pillar on a step, niche with his key (ring-shaped bow) cut in the back wall, tallow stubs in a clay dish and a dried posy on the ledge, gabled cap stone. Cold. The greybox has no shrine yet: set it by the yew or inside the lychgate's line of sight. |

**MQ-1 and MQ-7** were held here for the owner, who chose Meshy ("Use Meshy"): they are built in section 5.

**Defaults picked (no questions asked):**
- Shutters: ledged, Z-braced oak with strap hinges, 3 boards a leaf. When open, the plain face shows and the ledges face the wall.
- The lantern panes are amber horn, not glass. The post is oak (`oak_weathered`) with iron (`iron_worn`) and a brass finial (`brass`).
- The gate is a five-bar gate with one brace (Old Dell field gates); bars are sawn, not riven.
- Wicket (MQ-12): the posts are a second piece sharing the leaf's origin, so the leaf can swing on its own. The clear opening between the posts is 1.41 m: the hinge eyes need a 0.03 m gap at the hanging post and the latch needs one at the shutting post. Post caps are flat oak blocks; a sloped or pointed top was the alternative.
- The job board has a gable roof (rain off both faces); all notices are blank.
- The memorial board is dark green-black paint with pale strokes; St. Wendel's sign because he is the miners' saint and the chapel's.
- Lychgate: the ridge runs along the path so a gable faces the visitor. The roof is stone slate in three tones, matching Old Dell's stone; the alternative was thatch.
- No lychgate gate leaves: the greybox has none. If wanted, a pair of 1.2 m leaves can be built like `field_gate_hinged`.
- The shrine is St. Corvin's (keeper of the dead, key emblem) and freestanding, separate from the lychgate niche.

**Still off / to check in Unity:**
- The lychgate's LOD1 keeps only 18 glass faces, because decimation merges the panes. Check the lamp still reads as lit at LOD1 distance.
- The shrine's base corners still carry a faint dark line from the bake.
- The memorial's posy is small at game distance.
- Nothing here has been seen from the game camera under scene lighting.


## 5. Meshy animals — MQ-7, MQ-13, MQ-1 (2026-12-18)

Made through the **Meshy API v2** (not the web app), then cleaned up in Blender: scale, pivot, triangle budget, LOD1 and
our export axes. Nothing was modelled, posed or animated in Blender. Everything is in `r3\meshy\`:

- `meshy.ps1`: the API runner (Text to 3D, then Rigging, then Animations; resumes a paid rig with `-RigTaskId`).
- `run_batch.ps1` and `jobs_b*.ps1`: the exact prompts and clip ids.
- `animals.py`: rigged and static cleanup. `wildlife_parts.py`: MQ-1's moving parts.
- `<slug>\`: Meshy's own downloads (model, rig and clip GLB/FBX, thumbnails), plus `tasks.json` with every task id,
  its `consumed_credits` and the balance before and after.
- `credits.log`: one line per call. `out\<slug>\<slug>.fbx` (+ `.glb` for the statics) and `.json` reports.
- `out\maps\T_<slug>_BaseColor.png` (2048 px; wildlife wings `T_<name>_Wing_BaseColor.png`).
- Previews: `previews\<slug>.png` and `<slug>_clips.png` (each clip at 4 moments), plus the wildlife's `<name>_parts.png`.
- Contact sheet: `r3\previews\meshy_animals_contact.png`.

Meshy deletes API results after 3 days, so the downloads in `<slug>\` are the only copy.

**Credits: 695 of the 800 allowed** (balance 1,610 → 915), as follows:
- **36 Text to 3D at 15:** 540. 31 models are used. 5 were discarded: two cats that wouldn't rig, and the first
  crow, dromaeosaur and squirrel.
- **13 Rigging at 5:** 65. Three of these were the failed cat rigs.
- **30 animations at 3:** 90.

All generation used `ai_model: meshy-t2.5` with `texture_model: meshy-7` and a painted-texture prompt. `meshy-n1`, the
pipeline doc's texture model, only textures from reference images, so the API refused it for a text prompt.

### Rigging result
Meshy's API **now rigs quadrupeds**: `animation_type: quadruped`, added 2026-11-18. Its animation library has 127
quadruped clips (cat, dog, wolf, leopard, horse and others), and a rig takes clips of its own type. Birds, snakes,
scorpions and other body plans have no rig type.

| Result | Pieces |
|---|---|
| Quadruped rig + clips | dog, wolf, bear, lynx, boar, badger, crocodile, horse, riding drake |
| Biped rig (Mixamo bones) + clips | ape |
| **Static** (no rig type) | hawk, bat, snake, scorpion, dromaeosaur, all of MQ-1, the hen |
| **Static** (rig failed) | **cat**: Meshy rigged two different cat models three times and returned a generic `joint_NN` skeleton with no walk each time, and then refuses clips. MQ-7 only asks for the cat asleep and sitting, so those are two static models. |

**Clips in each rigged FBX** (one take each, named `<slug>|<clip>`; Meshy's walk comes free with the rig):

| Pieces | idle | attack | hit |
|---|---|---|---|
| wolf | Wolf-Idle01 | Leopard-Pounce01 | Leopard-Cower |
| bear, boar, badger, crocodile, drake | Leopard-Idle01 | Leopard-Pounce01 | Leopard-Cower |
| lynx | Cat-Idle | Leopard-Pounce01 | Leopard-Cower |
| horse | Horse-Idle01 | Horse-Walk Jump (stand-in) | Leopard-Cower |
| ape | Idle | Punch Forward with Both Fists | Hit Reaction |
| dog | Dog-Idle03 | — | — |

- **Hit is always Leopard-Cower**, because the quadruped library has no hit reaction.
- The dog also has `lie` (Leopard-Lie Down, held on its side; MQ-7's "lying") and `wag` (Dog-Wag Tail). Its standing
  pose is the rest pose and `idle`.
- Every rigged FBX also has `walk`, in place.
- No clip shows blood or wounds.
- Unity import: **Generic** rig (Humanoid only for the ape), avatar from this model, no root motion.

### Pieces (Unity x × y(up) × z, metres; triangles LOD0 / LOD1)
Every piece faces Unity +Z (Blender −Y) with its **pivot at the base centre** unless noted. The rigged pieces export
like the Meshy characters: armature + `<slug>_LOD0` / `_LOD1` skinned to `<slug>_Rig`, Y up, −Z forward, no leaf bones.

| Queue | Piece | Size | Tris | Notes |
|---|---|---|---|---|
| MQ-7 | dog (rigged) | 0.29 × 0.62 × 0.80 | 8000 / 4000 | Brown mutt; 41 bones. Standing = rest / idle; lying = `lie`. |
| MQ-7 | cat_sitting | 0.15 × 0.30 × 0.20 | 5246 / 2623 | Grey tabby, tail round its feet. For the bakehouse stool. |
| MQ-7 | cat_asleep | 0.39 × 0.23 × 0.36 | 3917 / 1958 | Curled on its side. |
| MQ-7 | hen | 0.13 × 0.40 × 0.26 | 4000 / 2000 | Standing. |
| MQ-7 | hen_pecking | 0.16 × 0.32 × 0.40 | 3697 / 1848 | A second Meshy model, head down to the ground, so nothing was posed in Blender. |
| MQ-13 | wolf (rigged) | 0.63 × 0.80 × 1.10 | 10479 / 5239 | The level-1 druid's companion. 34 bones. |
| MQ-13 | bear | 0.76 × 0.87 × 1.30 | 10183 / 5091 | Half-grown brown bear. |
| MQ-13 | lynx (the "cat") | 0.48 × 0.85 × 0.95 | 9363 / 4681 | Rigged first try, unlike the house cat. |
| MQ-13 | boar | 0.32 × 0.66 × 1.10 | 8210 / 4105 | Short tusks. |
| MQ-13 | badger | 0.27 × 0.44 × 0.80 | 8396 / 4198 | |
| MQ-13 | ape (biped) | 0.89 × 1.10 × 0.69 | 9999 / 4998 | Young great ape, 28 Mixamo bones. |
| MQ-13 | crocodile | 0.41 × 0.75 × 1.80 | 10303 / 5151 | Walks high on its legs; **the mouth is open** although the prompt asked for it closed (teeth show, no gore). |
| MQ-13 | horse (Medium) | 0.60 × 1.60 × 1.40 | 11991 / 5995 | Young bay, no tack; 1.60 m to the ears. |
| MQ-13 | drake (Large) | 1.54 × 1.57 × 3.60 | 12362 / 6180 | **Has wings** although the prompt said wingless; the quadruped rig doesn't drive them, so they stay folded up stiffly. |
| MQ-13 | hawk (static) | 0.25 × 0.55 × 0.35 | 6201 / 3099 | Perched, wings folded. |
| MQ-13 | bat (static, parts) | 1.40 × 0.43 × 0.32 | 6525 total | Wings spread; its own wings are cut into `WingL` / `WingR` (pivots at the shoulders, ±0.154 m), so `CreatureParts` can flap them. One FBX: `Body` + wings. |
| MQ-13 | snake (static) | 1.25 × 0.51 × 1.00 | 6283 / 3140 | Coiled, head raised; size is the coil's footprint. |
| MQ-13 | scorpion (static) | 0.80 × 0.65 × 1.00 | 8262 / 4131 | Eight legs, tail over the back. |
| MQ-13 | dromaeosaur (static) | 0.30 × 0.79 × 1.60 | 10156 / 5078 | Second try. Reads more like a small theropod than a feathered raptor. |
| MQ-1 | crow | 0.12 × 0.34 × 0.29 (span 0.69) | 3477 | Head, WingL, WingR. |
| MQ-1 | sparrow | 0.05 × 0.10 × 0.15 (span 0.32) | 1936 | Head, WingL, WingR. |
| MQ-1 | owl | 0.21 × 0.40 × 0.21 (span 0.60) | 3644 | Head (pivot under it, for its slow turn), WingL, WingR. |
| MQ-1 | chicken | 0.14 × 0.42 × 0.27 (span 0.58) | 3318 | Body is the MQ-7 hen; Head, WingL, WingR. |
| MQ-1 | heron | 0.26 × 1.00 × 0.54 (span 1.49) | 4525 | Head (for its strike), WingL, WingR. |
| MQ-1 | squirrel | 0.14 × 0.21 × 0.40 | 3182 | **Tail only**: its head sits low between the front paws, where no clean cut separates them. AnimalLife finds forward from the tail. |
| MQ-1 | fish | 0.05 × 0.12 × 0.35 | 2164 | **Pivot at the body centre** (MQ-1); Tail. |
| MQ-1 | frog | 0.07 × 0.06 × 0.10 | 1574 | Body only (as before). |

**MQ-1 structure.** The names stay the same: `<name>.fbx` with the root `Body` and its children `Head`, `WingL`, `WingR`
and `Tail`, each pivoted where it joins and with the cut faces capped.
- **Body:** the Meshy model at rest, with its own folded wings.
- **WingL / WingR:** the spread wings of a second Meshy model of the same bird in flight, set on the shoulders. AnimalLife
  shows them only in flight.
- **No `Folded` part:** AnimalLife treats it as optional. In flight, the folded wings stay visible inside the body.
- **Facing:** −Y in Blender (Unity +Z), as every other r3 piece. FF-1's wildlife faced +Y, but AnimalLife works out
  forward from `Head` against `Body` (or from `Tail`), so it doesn't matter.
- **Export:** same settings as FF-1's `wildlife.py` (`bake_space_transform`).
- **Materials:** two for birds (`M_<name>` and `M_<name>_Wing`), one texture each.
- **Files:** they replace `Assets/_Project/Art/Generated/Wildlife/Resources/Wildlife/*.fbx` with the same names.

**Defaults picked (no questions asked):**
- Young companions are Small:
  - wolf 1.1 m long;
  - bear 1.3;
  - lynx 0.95;
  - boar 1.1;
  - badger 0.8;
  - crocodile 1.8;
  - dromaeosaur 1.6;
  - scorpion 1.0;
  - ape 1.1 tall;
  - hawk 0.55 tall;
  - bat 1.4 wingspan.
- Horse (Medium): 1.6 m to the ears. Drake (Large): 3.6 m long.
- Wildlife sizes as MQ-1, except the crow, which is scaled to 0.34 m tall: the new model stands upright, so 0.46 m in
  length would have made it 0.55 m tall.
- Colours: grey tabby cat, brown mutt, brown hen, grey wolf, bay horse, green-brown drake.
- Static companions are in neutral standing poses; the bat is hovering with its wings spread.

**Still off / to check in Unity:**
- **Nothing has been imported or seen from the game camera.**
- Cross-species clips are retargeted by Meshy:
  - the horse's "attack" is a jump;
  - "hit" is a cower on every quadruped;
  - the dog's "lie" lies on its side with its head raised.
  Judge them in play.
- Some textures are not as painterly as the Blender props: they read closer to realistic. The hen_pecking texture has
  a few light seams.
- In flight, the birds' folded wings stay visible.
- The chicken's comb has a thin spike above it, from Meshy's own model.
- The rigged animals' clips have no root motion: walk is in place.
- A reference image from the owner would have helped the drake (wings or none) and the dromaeosaur.
