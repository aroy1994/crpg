# Section 2.3: Market (4 pieces)

The four old market stalls rebuilt for the new look (semi-realistic painterly Old Dell market: worn, squared timber
frames, trestle counters, faded striped or plain canvas awnings with sag, a scalloped valance and sewn-on patches),
keeping each piece's **name, size (all within 1.5 %) and pivot** (origin in the middle of the footprint on the ground,
customer side facing -y, awning high at the front and falling to the back, as before). Built in Blender 5.3.1 from
scripts, with the Town worker's conventions: library material slot names, metric UVs, trim-sheet bands for the timber,
and one small 1K atlas (`market_detail`) for the canvas and the goods.

**Skipped: none.** No 14 December set replaces a market stall. The old stalls had their goods built in, so the new
ones do too (produce, cloth, tools, pottery), modelled simply on the atlas; the `clutter` set can dress around them.

## Files

```
Market/
  marketlib.py  copy of Town/townlib.py plus: Geo.cell() (map a group onto one atlas cell), Geo.cloth() (two-sided
                sheet from a point function, optional explicit grid lines), the `wear` colours (add_wear), preview
                materials that show the wear, a 4th preview panel with the raw wear colours, FBX export of the colours
  atlas.py      the market_detail atlas (procedural, numpy): four awning cells + 28 small cells for goods
  pieces.py     the frame, counter, bench, awning, valance, patches and the goods of the four stalls
  build.py      build pieces: LOD0 + LOD1 (all four are over 2k), FBX, previews, report/<piece>.json
  run.sh        ./run.sh [atlas] [piece ...] [--norender]   (ONE Blender process);  ./run.sh check  (FBX re-import)
  check_fbx.py  re-imports every FBX: size, lowest point, centre, objects, UV layers, colour layers, slots
  measure_old.py  bounds of the old FBX in Blender axes (front/back sign check); crop.py  review crops
  fbx/<piece>.fbx           1 unit = 1 m, Y up (old export axes), objects <piece>_LOD0 and <piece>_LOD1
  maps/market_detail/       T_market_detail_{BaseColor,Normal,Mask}.png (1024)
  previews/<piece>.png      three-quarter (50 deg down), front, side with the 1.8 m figure, then the wear colours
  previews/lod1/<piece>_LOD1.png   the same for LOD1
  review/                   crops used in the review rounds
```

No GLB: the FBX is what Batch 11 imports, and the slots point at shared materials.

## Materials and UVs (for Batch 11)

- Slots: `trim_timber` (posts, rails, braces, trestles, planks, bench, crates, tool handles; UV0 in metres along each
  member, across into the band that fits its width, Unity tiling U 0.25 as the library says), `iron_worn` (tool heads,
  pots, lantern frame; metric UVs, tiling 1), `market_detail` (atlas UVs 0..1, tiling 1). Same material names as the
  Town set, so the Unity materials are shared.
- **`market_detail`** (1024 x 1024; BaseColor sRGB, Normal OpenGL, Mask R metal / G AO / B curvature / A smoothness;
  no Emission): top half = four awning cells, 256 x 512 px each (`awn_red` produce, `awn_blue` cloth, `awn_plain`
  tools, `awn_green` pottery). One cell is one sewn width of canvas (about 1.03 m: a dyed stripe and a cream stripe;
  the tool seller's is one heavy oiled canvas) from the back edge (v = 0) to the front edge (v = 0.84), then the
  valance with its stitched fold and dark bound hem (v 0.84..1). Sun fading toward the front, water tide-marks,
  mildew along the back edge, seam stitching at the width joins. Bottom half = 128 px cells: rope, wicker, sacking,
  straw, heaped apples, heaped turnips, cabbage, clay, dark clay, green glaze, dyed cloth (red, blue, green, ochre,
  cream), horn panes, three patch cloths, nails, single apple and turnip skins, tar. No text anywhere.
- About 250 px/m on the canvas, which is plenty from the game camera; the three widths of one awning share a cell, and
  the repeat is broken by the sewn-on patches (separate little cloth pieces) and the `wear` colours.
- Cloth is two-sided geometry (top and underside 6 mm apart; the valance and hung cloth too), so back-face culling
  is fine. Hard edges on boxes, smooth by angle (35°) on round goods and the sagging canvas.
- No lightmap UVs exported (tick Generate Lightmap UVs if the stalls are baked).

## The `wear` vertex colours

Every piece (both LODs) has a point-domain colour attribute **`wear`**, exported in the FBX as the mesh's vertex
colours (linear, the only colour layer, so Unity reads it as `mesh.colors`). **0 = clean** on every channel:

| Channel | Meaning | How it is made |
|---|---|---|
| **R** | damp and mud splashed up from the ground | 1 at z = 0, fading out by about 0.42 m, broken by noise. Posts and trestle legs are split at 0.35 m so the line has vertices to sit on. |
| **G** | grime | more low down (fades out by 1.3 m), more on down-facing faces and under shelter, plus broken noise patches everywhere. |
| **B** | weathering on top faces | faces turned up to the sky that nothing shelters (an upward ray from the vertex hits nothing: the awning top, post feet, the bench ends), scaled by noise; sheltered tops (the counter, the goods) get only 15 %. |

Suggested use in the Unity shader (what the previews do): base colour → mix toward dark mud (0.075, 0.055, 0.035
linear) by 0.8 R; multiply toward (0.55, 0.50, 0.44) by 0.85 G; mix toward a bleached grey (0.42, 0.41, 0.38) by 0.4 B.
The 4th preview panel shows the raw colours (red/yellow feet = mud, green = grime, blue = weathered tops).

## Pieces

Sizes are Unity's (x wide, y tall, z deep, m), measured by re-importing the FBX as `old_sizes.md` was; centre is the
bounds' centre in x and Blender y (same sign convention as `old_sizes.md`; checked against the old FBX: the old back
shelf is at +y, and so is the new bench).

| Piece | Old size (x × y × z) | New size | Δ % | Centre old → new (x, z) | Tris old → LOD0 / LOD1 | Slots |
|---|---|---|---|---|---|---|
| stall_cloth | 3.11 × 2.50 × 1.84 | 3.10 × 2.54 × 1.85 | -0.3, +1.5, +0.7 | 0.00, 0.08 → 0.00, 0.09 | 704 → 2,664 / 1,160 | market_detail, trim_timber |
| stall_pottery | 3.11 × 2.50 × 1.84 | 3.10 × 2.54 × 1.85 | -0.3, +1.5, +0.7 | 0.00, 0.08 → 0.00, 0.09 | 1248 → 4,162 / 2,304 | market_detail, trim_timber |
| stall_produce | 3.11 × 2.50 × 1.90 | 3.10 × 2.54 × 1.92 | -0.3, +1.5, +1.2 | 0.00, 0.11 → 0.00, 0.12 | 1568 → 3,852 / 1,752 | market_detail, trim_timber |
| stall_tools | 3.11 × 2.50 × 1.84 | 3.10 × 2.54 × 1.85 | -0.3, +1.5, +0.7 | 0.00, 0.08 → 0.00, 0.09 | 900 → 3,086 / 1,672 | iron_worn, market_detail, trim_timber |

Lowest point -0.001 m on all four (the splayed trestle legs' corners), as the old ones (-0.005).

| Piece | What it is now |
|---|---|
| all four | Four squared, weathered posts (slightly out of true) on cross-feet with struts (a stall can't be dug into cobbles); front and back rails over the post tops, side rails lapped over them, rope lashings at the joints, knee braces, a light ridge pole; a counter of four planks (uneven ends) on two splayed trestles with cross-bars and a stretcher, a fascia board along the front; a low two-plank stock bench behind on little horses. Awning: three sewn widths of canvas resting on the rails, sagging 9 cm between them and drooping past them, a scalloped valance (12 tongues) with a bound hem, two or three patches sewn on top. |
| stall_produce | Faded madder-red and cream stripes. Baskets heaped with apples and turnips (a few loose ones on top), five cabbages, a small apple basket; behind: a sack on the ground, a smaller sack and two baskets on the bench. |
| stall_cloth | Faded indigo and cream stripes. Piles of folded cloth (blue, green, cream, red, a contrasting fold every third), two bolts lying on the counter, four lengths folded over the back rail and hanging (red, green, ochre, blue), three spare bolts standing on the bench. |
| stall_tools | One heavy oiled canvas, tan with darker patches, three patches. Two picks, three hammers, a lantern (horn panes, unlit), two crates of nails on the counter; four iron pots on the bench; four tools hung from hooks on the back rail. |
| stall_pottery | Faded green and cream stripes. Three jugs, stacked bowls (clay and green glaze), a crate in straw with jug necks, storage jars under and on the bench. |

## Review rounds

1. First build (produce, then all four): rail ends and side rails showed through the drooping canvas at the corners;
   tide-mark stains too strong; fruit heaps read as rings (lathe UVs); sag too slight. Fixed: rails shortened and the
   droop starts past them, stains calmer, heaps and cabbages mapped top-down, sag 6.5 → 9 cm.
2. Folded cloth read as books (now thicker piles of uneven folds), hung cloth ended in a swallowtail (now a plain
   uneven hem), the ridge pole showed through the sag (lowered), patches dipped under the canvas between grid points
   (lifted). LOD1 canvas let the rails show through between its coarse grid lines.
3. The canvas grid now always has lines over every rail and where the droop starts (both LODs); a script check found
   no frame vertex above the canvas underside; LOD1 grid made coarser (LOD1 at 44–55 % of LOD0); valance tongues
   kept round on LOD1. Re-imported every FBX: sizes, pivots, LOD names, `UVMap`, `wear` colours and slots confirmed.

## Anything off

- The goods are simple shapes on atlas cells (heaped-fruit textures on domes with a few loose fruit on top); they read
  from the game camera but not up close. The `clutter` set has better goods if a stall is ever seen close.
- The tool stall's iron goods are dark on grey wood and read mainly by silhouette (the hung tools help).
- The three widths of one awning share their texture; patches and wear break it, but the tide-marks repeat if you look
  for them. The lantern is unlit (the old one had no Glow slot); add a light in Unity for night scenes if wanted.
- A reference picture of an Old Dell market stall (awning colours, how stalls are anchored) would have helped.
