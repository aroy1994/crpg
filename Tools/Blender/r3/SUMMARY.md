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
| 4 Model queue (2026-12-18) | MQ-2 to MQ-6 done (7 pieces), plus the graveyard's lychgate and shrine (FF-0), 2–3 review rounds; MQ-1 and MQ-7 **held for the owner** |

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
| MQ-5 | job_board | 1.64 × 2.23 × 0.45 | 1352 | 1024 | Base centre. Boarded panel on two oak posts under a little boarded gable roof; eight blank notices (paper and linen) nailed up, four torn stubs. No text. The notices are baked into the board's maps (no separate meshes). |
| MQ-6 | memorial_board | 0.86 × 1.30 × 0.14 | 1144 | 1024 | Base centre between the two stakes, which go **into Brannoc Stone's cairn** (set the stakes' feet among the stones, about 0.3 m down). Dark painted board, pegged; pale paint: a border, St. Wendel's pick crossed with a wheat stalk, and seven short strokes for the seven names (no letters). Dried posy and a tallow stub at its foot. |
| FF-0 | lychgate | 3.39 × 3.76 × 2.68 | 7348 / 3674 | 2048 | Base centre. **The path runs along z (Unity) through it; the graveyard wall meets it along x at z = 0.** Four oak posts on stone pads 2.5 m apart across the gap (the greybox's posts are 2.4 m apart: scale x by 0.96 or leave it), stone-slated gable roof, open trusses, bearers' benches each side. St. Corvin's niche with his iron key on the outer left post (−x, −z); on the outer right post an iron bracket and a small lamp (**Glass slot**; the greybox's "St. Corvin's Lamp" light belongs at its panes, about (1.25, 1.7, −1.25) local). Replaces the two `fence_gate_post`s and the `house_roof_ridge`. |
| FF-0 | graveyard_shrine | 0.80 × 1.75 × 0.71 | 1043 | 1024 | Base centre, niche facing −z (Unity). St. Corvin's shrine: rubble-stone pillar on a step, niche with his key (ring-shaped bow) cut in the back wall, tallow stubs in a clay dish and a dried posy on the ledge, gabled cap stone. Cold. The greybox has no shrine yet: set it by the yew or inside the lychgate's line of sight. |

**Held for the owner** (animals need rigs or animation, which this Blender pass does not do):
- **MQ-1** wildlife set (crow, sparrow, owl, chicken, heron, squirrel, fish, frog): rebuild at the Blender 2 standard
  with the moving parts `Head`, `WingL`, `WingR`, `Tail`. Whether that is a separate-parts Blender build or Meshy is the
  owner's call.
- **MQ-7** cat (asleep, sitting), dog (lying, standing), hen (standing, pecking): the owner decides Blender or Meshy.

**Defaults picked (no questions asked):**
- Shutters: ledged, Z-braced oak with strap hinges, 3 boards a leaf. When open, the plain face shows and the ledges face the wall.
- The lantern panes are amber horn, not glass. The post is oak (`oak_weathered`) with iron (`iron_worn`) and a brass finial (`brass`).
- The gate is a five-bar gate with one brace (Old Dell field gates); bars are sawn, not riven.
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
