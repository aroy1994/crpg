# Nature (section 2.5)

All 14 old Nature pieces are rebuilt, and 2 new clumps are added (`fern_clump`, `reed_clump`). No 14 December set replaces a Nature piece, so none was skipped. The only Nature-like items in `docs/art/blender-models.md` are `anvil_on_stump` and `bridge_log`, and both are separate props.

Each piece keeps its name and pivot: tree and bush trunks at the origin, rocks centred on the origin, and the log's pivot at one end (x runs from 0 to 3) as before. Sizes are within 5 % of the old pieces; the worst is tree_b's depth at +4.6 %.

## Files
- `fbx/<name>.fbx`: 1 unit = 1 m, Y-up. LODs are child objects named `<name>_LOD0` and `<name>_LOD1`. Each mesh has one UV set and custom split normals.
- `maps/<name>/T_<name>_*` for solids and `maps/<name>/T_<name>_bark_*` for tree and bush bark. Each set has BaseColor, Normal (OpenGL), Mask (R metal, G AO, B curvature, A smoothness) and ORM. Raw AO and curvature bakes are in `bake/`.
- `maps/nature_foliage/`: the shared leaf atlas (see below) and `nature_foliage.json` with the cell layout.
- `previews/<name>.png` has four panels: a three-quarter view (50° down), front, side, and a fourth panel showing the raw vertex colour (or, for pieces without one, a top view). Alpha clip is rendered at 0.5. `previews/nature_foliage_atlas.png` shows the atlas.
- Build scripts: `atlas.py`, `natlib.py`, `pieces.py` and `build.py`. `run.sh` takes `atlas | check | [pieces] [--norender] [--lods]`. It uses `_lib/mk.py` and `materials/texgen.py`.

## Pieces

| Piece | Replaces (old) | Old size (x × y × z) | New size | Tris LOD0 / LOD1 (old) | Maps |
|---|---|---|---|---|---|
| tree_a | blob tree → **birch**, autumn gold | 4.12 × 5.92 × 4.15 | 4.13 × 5.91 × 4.16 | 2124 / 1117 (196) | bark 1K + atlas |
| tree_b | blob tree → **oak**, autumn rust/gold/green | 5.69 × 7.95 × 5.12 | 5.84 × 8.04 × 5.35 | 2824 / 1483 (236) | bark 1K + atlas |
| tree_c | stacked-cone fir → **pine/spruce**, dark green | 4.00 × 6.95 × 4.00 | 4.00 × 6.92 × 4.00 | 2686 / 1418 (76) | bark 1K + atlas |
| bush_a | low bush, brown and red | 1.68 × 0.80 × 1.72 | 1.68 × 0.80 × 1.72 | 724 (100) | bark 512 + atlas |
| bush_b | larger bush, red, brown, a little green | 2.46 × 1.27 × 2.16 | 2.47 × 1.27 × 2.19 | 1136 (100) | bark 512 + atlas |
| grass_patch | dry and olive grass tufts | 1.46 × 0.55 × 1.38 | 1.46 × 0.55 × 1.37 | 240 (96) | atlas |
| flower_patch | grass with cream, yellow and mauve flowers | 1.46 × 0.55 × 1.38 | 1.46 × 0.55 × 1.37 | 240 (296) | atlas |
| fern_clump | **new**: bracken, rust and olive | – | 1.28 × 0.70 × 1.27 | 120 | atlas |
| reed_clump | **new**: reeds with brown seed heads, plus grass at the foot | – | 1.09 × 1.70 × 0.99 | 104 | atlas |
| rock_a | rock | 1.01 × 0.57 × 0.99 | same | 320 (160) | 512 |
| rock_b | rock | 1.64 × 0.76 × 1.55 | same | 1280 (160) | 1K |
| rock_c | rock | 0.76 × 0.77 × 0.71 | same | 320 (160) | 512 |
| boulder | boulder | 3.10 × 2.30 × 2.91 | same | 1280 (160) | 1K |
| log | fallen log, two snapped branch stubs, sawn end grain | 3.00 × 0.60 × 0.60 | 3.01 × 0.60 × 0.59 | 256 (56) | 1K |
| stump | sawn stump with four roots | 1.00 × 0.52 × 1.10 | 1.00 × 0.50 × 1.09 | 244 (92) | 1K |
| mud_puddle | puddle with a muddy rim | 2.00 × 0.04 × 1.40 | 2.02 × 0.04 × 1.40 | 240 (80) | 1K |

Sizes are in Unity order (x, y up, z). Totals: 14 138 triangles LOD0 across the 16 pieces; the three trees have LOD1 at 52–53 % of LOD0. No tree is over 5k triangles, so none has an LOD2; the code makes LOD2 at 30 % of the cards if one ever is. Budgets: trees 2–6k, bushes ≤ 1.5k, clumps ≤ 600, rocks ≤ 1.5k.

## How the foliage is built
- **Trunks and branches** are tapered swept tubes with flared bases. The bark is baked from a displaced high poly into a per-tree map, and the sawn ends use an end-grain material. Each tree gets its own bark bake rather than a library bark, because the bark changes with height (birch: white with dark lenticels, dark at the foot; pine: grey low, orange-red high).
- **Leaf masses** are clumps of alpha-cut cards on the shared atlas. Each card has 3 columns and a few rows and is folded slightly along its spine. Clumps sit on a lumpy shell inside an ellipsoid crown, and a twig runs from the skeleton to each clump. Card normals are bent outward from the crown centre (for the pine, from the trunk axis on a cone), so a crown shades as one mass.
- **LODs**: LOD1 keeps 55 % of the cards, scaled by 1.3 so coverage holds, and the bark is decimated to 50 %.
- **Grass, flower, fern and reed clumps** are tufts of crossed or arching cards. Their bottom row sits at y = 0.

### Unity material: needs alpha clip
`nature_foliage` (and nothing else) needs an **alpha-clipped, double-sided** material. In URP Lit: Alpha Clipping on, threshold 0.5, Render Face Both. Use the mesh's custom normals as they are: they are already bent outward, so don't flip normals on back faces. On import, turn on mip maps with "Mip Maps Preserve Coverage" (alpha 0.5), or crowns thin out at distance. The bark and the solid pieces are opaque.

### Atlas `nature_foliage` (2048 × 2048, 4 × 4 cells of 512 px, row 0 at the bottom, i.e. V = 0)
Each picture has its stem or root at the middle of the cell's bottom edge and grows upward (+V). There is a 2 px inset in each cell.

| Row \ Col | 0 | 1 | 2 | 3 |
|---|---|---|---|---|
| 3 (top) | oak_rust | oak_gold | oak_green | birch_gold |
| 2 | birch_lime | bush_red | bush_brown | pine_a |
| 1 | pine_b | grass_dry | grass_olive | reed (rows 0–1) |
| 0 | fern_rust | fern_olive | flowers | (reed) |

- Alpha holds coverage.
- The Normal map comes from a painted height: a leaf spine and a bulge.
- Mask: R 0, G AO (leaf shadows plus depth), B curvature, A smoothness (about 0.3 on leaves, lower on needles and grass).
- Colour is bled into the transparent texels so mips don't make dark fringes.

## Vertex colours (linear corner colour; each FBX has only one layer)
- **`sway`** on trees, bushes and clumps:
  - **R** = bend weight. 0 at the trunk base, rising to 1 at the branch and card tips (path length / maximum, to the power 1.3). On clumps it rises from 0 at the root to 1 at the tip.
  - **G** = phase, a random 0–1 value per limb (per card on clumps), so the limbs don't move together.
  - **B** = leaf flutter: 0 at a card's stem edge, rising to 1 at its far edge. It is 0 on bark.
  - A wind shader would bend by R × wind, offset the time by G, and add a small fast flutter scaled by B.
- **`wear`** on rocks only:
  - **R** = damp at the foot, in patches, gone by 0.35 m.
  - **B** = moss in patches on up-facing and north-facing (−y in Blender, Unity −z) faces, none in the bottom 5–25 cm.
  - G is unused (0).
  - Preview blend: darken × (0.35, 0.32, 0.28) by R × 0.55; moss colour (0.075, 0.095, 0.035) by B × 0.9.
- log, stump and mud_puddle carry no colour attribute. Their damp and moss are painted into the bake.

## Look
- Deciduous trees and bushes are **autumn by default**, as the road calls for: oak in rust, dull gold and some dark green; birch in gold with a little lime; bushes in red-brown and brown. The pine stays dark green.
- Grass is dry straw and olive; bracken is rust and olive; reeds are pale straw with brown heads.
- Rocks are pale grey-buff limestone with large flat facets, sparse grey lichen and ochre staining.
- The puddle is dark still water in a wet brown rim.

## Still off
- Crowns are built from repeated atlas sprays. Up close at the side, some card edges show, and the oak's crown reads as a rounded mass more than as separate limbs. Both are fine from the game camera.
- The birch is a little lighter in the crown than a painter would make it.
- The oak is 4.6 % deeper than the old piece; the crown layout moves slightly as the fit scales it.
- The log's bark is very dark in the preview light, and its stubs are small.
- The puddle's edge is a hard ellipse, so a decal or terrain blend would soften it.
- The rocks share one fieldstone look rather than matching `limestone_rough` exactly. A library material could replace the baked colour if the owner wants them tied to the cliffs.
- The fourth panel in the foliage previews shows the raw `sway` colour (magenta/yellow), not the look.
