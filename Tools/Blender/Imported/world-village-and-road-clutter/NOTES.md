# World Village & Road Clutter Pack (CRPG) - NOTES

Scope: world (generic world dressing); no Elder Age or Skarn faction motifs.
Pack tag: world (generic world dressing). No Elder Age or Skarn faction motifs.

Personal CRPG world-dressing pack for Anthony Roy. Wesley relayed the request on 2026-12-13. This is a DRAFT for Quality Control.
Built 2026-12-13, about 12:10–12:35 AM CT, in Blender 4.2.5 LTS (/workspace/tools/blender).

## Build and verify commands
1. Build, render, bake and export: `/workspace/tools/blender --threads 4 --background --factory-startup --python build_village_road_clutter.py -- --render --export`. Add `--only=<render-name-part>` to re-render one view, and `--quick` for 16 samples.
2. Re-import check: `/workspace/tools/blender --background --factory-startup --python verify_village_road_clutter_reimport.py`. It writes reimport_verify.json.
3. The shared helpers are copied verbatim from the post-C1 Kit 7 script (elder-stair-and-bridge), between the CLUTTER COMMON markers. They cover the C1 clean_bmesh pass, mesh_checks, lights, bake, export and verify.
4. Cycles is kept polite on the shared box: threads_mode FIXED, 4 threads, 28 samples with OpenImageDenoise for renders, and 1 sample for bakes.

## Conventions (same as Kit 7 and the ravenhold kit)
1. 1 BU = 1 m. Z is up in Blender, and the .glb and .fbx exports are Y-up (FBX axis_forward -Z, axis_up Y, FBX_SCALE_ALL).
2. Pivot: every piece sits on the ground (min Z = 0) at (0,0,0). The pivot is the centre of the piece's base, post or footprint, as listed per piece below.
3. Every piece runs this cleanup before UV: merge by distance (1e-5), dissolve degenerate (2e-4), beauty triangulate, collapse the shortest edge of any tri under 1e-6 m² (up to 6 passes), then recalculate normals outward.
4. Each piece has a single UVMap inside 0–1 with 0 overlap. Most use smart_project plus pack_islands. coiled_rope uses explicit arc-length strip UVs, packed and then fit to 0–1, because smart_project overlapped the stacked coils.
5. Textures are in exports/textures/T_<piece>_BaseColor.png and T_<piece>_Normal.png (tangent space, Non-Color), all 1024×1024.
   - T_campfire_ring_Emissive.png exists for the embers only. Ember emission strength is 2.5, and the colour is warm orange-red.
   - Textures are embedded in both the .glb and the .fbx. Metallic is 0 and roughness is set per piece.
6. Content: no text, letters, numbers, runes or watermarks; no violet; no faces, skulls, gore or blood. The signpost boards are blank wood, and the milestone has only one blank horizontal notch.

## Pieces
"Built dims" is X × Y × Z in metres. "Tris" is the triangle count after the C1 cleanup, and it matches on re-import.

| # | Piece (file) | Built dims (m) | Tris | Pivot / notes |
|---|---|---|---|---|
| 1 | road-signpost | 1.26 × 0.81 × 2.30 | 1,084 | Post centre on the ground. Post is 2.3 m tall with 3 blank arrow boards (0.58–0.72 m) at different headings, iron nails and 6 packing stones. |
| 2 | wooden-cartwheel | 1.10 × 0.28 × 1.10 | 1,824 | Upright in the XZ plane (axle along Y). Pivot is the tire's ground contact. 12 spokes, wooden felloe, iron tire, hub and 2 hub bands. |
| 3 | hitching-post | 2.00 × 0.15 × 1.10 | 1,368 | Centre between the posts. 2 posts 1.1 m tall, a rail at 0.97 m, and 2 iron tie rings with staples. |
| 4 | stone-well | 1.96 × 1.50 × 2.21 | 6,272 | Pivot is the shaft centre. The masonry base is 1.5 m in diameter, the wall is 0.86 m and the coping top is 0.96 m. Total height 2.21 m. The A-frame shingle roof is 4 rows per side. Windlass axle at 1.55 m with a rope wrap; the iron crank reaches X +1.0, which makes X 1.96 m. Rope and a small hanging bucket. |
| 5 | campfire-ring | 1.29 × 1.28 × 1.15 | 3,208 | Pivot is the ring centre. 12 field stones, an ash bed, 5 teepee and 3 fallen charred logs, and 18 ember chunks, which are the only emissive parts. Tripod of 3 sticks with rope lashing and a hanging iron pot. |
| 6 | firewood-stack | 1.40 × 0.62 × 0.64 | 856 | Pivot is the stack centre. 22 split and round logs in rows of 7, 6, 5 and 4. Bark is material 0, and the pale split and end-grain faces are material 1. All of it is baked into one texture set. |
| 7 | wooden-bucket | 0.37 × 0.33 × 0.38 | 1,088 | Pivot is the base centre. Stave body 0.38 m tall, with 2 iron bands, ears, and an iron bail laid back at 72° (overall 0.384 m). |
| 8 | coiled-rope | 0.53 × 0.53 × 0.07 | 6,252 | Pivot is the coil centre. 4.5 flat turns plus 1.6 turns on top. The tube is 36 mm in diameter. |
| 9 | travel-chest | 0.98 × 0.58 × 0.63 | 1,516 | Pivot is the body centre. The body is 0.95 × 0.55 × 0.44 m and the domed lid rises to 0.62 m. 2 iron straps, 16 corner brackets, a lock plate and hasp (no keyhole), and 2 side ring handles. The extra width is the handles. |
| 10 | road-milestone | 0.50 × 0.32 × 0.95 | 334 | Pivot is the plinth centre. Round-topped stone 0.95 m tall on a plinth. One blank horizontal notch on the -Y face (exact boolean, then cleaned). Moss on upward faces. |
| — | world-village-and-road-clutter-showcase | about 14.15 × 4.98 m (actual GLB/FBX: 14.149 × 4.982 × 2.30 m) | 23,802 | 10 linked instances in a 5×2 grid, 3.2 m pitch in X and 3.6 m in Y. Back row: signpost, well, hitching post, cartwheel, firewood. Front row: campfire, chest, bucket, rope, milestone. |

## Re-import verification (reimport_verify.json)
1. All 22 files were checked (11 .glb and 11 .fbx), which is 40 meshes.
2. Every one has:
   - 0 degenerate tris (< 1e-9 m²) and 0 slivers (< 1e-6 m²)
   - 0 non-manifold edges and 0 inward shells, checked after welding UV and normal attribute splits by position
   - 1 UV map inside 0–1 with 0 overlap cells
   - 1024×1024 BaseColor and Normal maps that are not blank (campfire also has the Emissive map)
   - 0.000% violet pixels in the BaseColor and Emissive maps
3. The re-imported bounds match the build, and min Z is 0 on every piece.

## Renders (renders/, Cycles, three-sun studio from Kit 7 and ravenhold)
1. preview-showcase-grid.png (1920×1080): all 10 pieces separated, with no occlusion.
2. preview-scale-figure.png (1920×1080): the same grid plus a plain 1.8 m silhouette (no face) at left, for render only.
3. preview-closeup-well-campfire-chest.png (1600×900): the masonry courses, shingle roof, windlass, hanging bucket, chest straps and lock plate, and the ember glow.
4. preview-closeup-small-props.png (1600×900): firewood, bucket, rope and milestone. The milestone slightly overlaps the end of the firewood stack in this close-up only.

## Alt text
1. Grid: ten weathered medieval village props on a grey studio floor: a blank wooden signpost, a stone well with a shingle roof, a hitching rail, a spoked cartwheel, a firewood stack, a stone campfire ring with glowing embers and a hanging pot, a domed iron-strapped chest, a wooden bucket, a coiled rope and a blank stone milestone.
2. Scale figure: the same props beside a plain 1.8 m dark mannequin silhouette for size.
3. Hero close-up: a stone well with a mossy shingle roof and hanging bucket, beside an iron-strapped travel chest and a campfire under a wooden tripod and iron pot.
4. Props close-up: a pile of split firewood behind a stave bucket, a coiled hemp rope and a round-topped stone milestone with one plain horizontal notch.

## Files
build_village_road_clutter.py, verify_village_road_clutter_reimport.py, world-village-and-road-clutter.blend, world-village-and-road-clutter-baked-export.blend, build_report.json, reimport_verify.json, exports/ (22 files plus textures/), renders/, and _old/ (first-pass renders: the roof slats were flipped and the milestone occluded the props close-up).
