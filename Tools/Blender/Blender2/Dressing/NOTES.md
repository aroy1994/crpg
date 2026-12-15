# Section 2.6: Dressing (15 pieces)

All 15 old Dressing pieces (`Tools/Blender/build_kit.py`, the Dressing section) rebuilt for Old Dell, keeping each
piece's **name, size (exact: every piece is fitted to the old bounding box) and pivot** (lowest point and footprint
centre as `old_sizes.md` measured them; front = -y as in the old kit). Built in Blender 5.3.1 from scripts on the
14 December clutter kit's pattern: a low mesh with UVs and a detailed high mesh, baked (Cycles) into per-piece maps.

**Skipped: none.** Checked against `docs/art/blender-models.md`: the 14 December sets have near relatives but none at
the old size, so none can stand in without moving things in scenes: `fences` fence_rail_panel is 2.24 m (old fence
3.10 m); `guild-interior` guild_bench 2.0 m and work_table 1.20 m (old bench and table 1.60 m), quench_trough 1.0 m (old
trough 2.0 m); `clutter` sacks and baskets are single small props (old sacks, sack pile and market goods are groups).

## Files

```
Dressing/
  common.py    loads ../_props/props.py (the clutter kit chain copied from Tools/Blender/Models, re-pathed, plus 2.6's
               helpers and materials: silvered oak, bark, end grain, cloth colours, Thorne green, rubble, roof slate ...)
  pieces.py    the 15 pieces
  build.py     builds pieces in one Blender process (../_props/propbuild.py: fit, bake, LOD, export, previews, report)
  run.sh       ./run.sh [piece ...] [--norender]   ONE Blender process; log in log/build.log
  fbx/<piece>.fbx   1 unit = 1 m, Y up (same export axes as the old kit); <piece>, or <piece>_LOD0 + <piece>_LOD1
  glb/<piece>.glb   same meshes with the maps embedded (ORM packed)
  maps/T_<piece>_{BaseColor,Normal,Mask,ORM}.png   Normal OpenGL; Mask R metal, G AO, B detail, A smoothness
  blend/<piece>.blend    the built scene
  previews/<piece>.png   three-quarter (50 deg down), front, side, with the 1.8 m figure (4th true-scale panel under 0.8 m)
  review/<piece>_LOD1.png   LOD1 renders (review only)
  report/<piece>.json    sizes, deviation from the old piece, fit scale, triangles, texel density, maps
```

## Pieces

Size is x wide × y tall × z deep in Unity metres; every piece matches the old one within 0.1 % (pivots unchanged).
Texel density is px per metre of surface on the piece's own map.

| Piece | Old size = new size | Tris old → LOD0 / LOD1 | Map | px/m | What it is |
|---|---|---|---|---|---|
| bench | 1.60 × 0.50 × 0.40 | 36 → 256 | 512 | 249 | Silvered-oak bench: a thick plank seat on two slab legs with through-tenons, a low stretcher. |
| table | 1.60 × 0.83 × 0.90 | 60 → 548 | 1K | 313 | Outdoor plank table: four boards on two cleats, square legs, aprons and low stretchers. |
| fence_section | 3.10 × 1.20 × 0.18 | 48 → 272 | 1K | 421 | Post-and-rail fence: two hewn posts, two split rails through their mortises, ends running past. |
| stone_wall_section | 3.06 × 1.17 × 0.62 | 652 → 430 | 1K | 218 | Dry-stone field wall: battered rubble faces in rough courses, flat ends so sections join, cock-and-hen coping stones on edge. |
| trough | 2.00 × 0.55 × 0.60 | 24 → 488 | 1K | 258 | Plank water trough with iron bands on two sleepers, water inside. |
| firewood_stack | 1.01 × 0.56 × 1.00 | 240 → 840 | 1K | 281 | Twelve split logs stacked 5-4-3, bark and ringed end grain. |
| well | 2.40 × 3.00 × 2.14 | 240 → 1,680 | 1K | 137 | Rubble well head with water, two posts, windlass and crank, rope and bucket, a small slate roof. |
| cart | 3.15 × 1.15 × 1.38 | 148 → 2,116 / 1,058 | 1K | 228 | Two-wheeled handcart: plank bed and sides, shafts with a cross bar and a prop leg, iron-tyred spoked wheels. |
| wagon | 5.35 × 2.50 × 1.91 | 268 → 5,646 / 2,822 | 1K | 105 | Covered wagon: plank bed, stake sides, four spoked wheels (small front, large rear), five bows under a sagging cream canvas cover, tongue and double tree. |
| sacks | 1.03 × 0.81 × 1.09 | 240 → 800 | 1K | 472 | Three grain sacks: two standing tied, one lying. |
| sack_pile | 1.83 × 1.36 × 1.46 | 640 → 2,696 / 1,348 | 1K | 219 | Sacks stacked three high (4 lying, 2 across, 1 on top) with standing sacks at the ends. |
| market_goods | 2.18 × 0.55 × 1.39 | 420 → 5,514 / 2,756 | 1K | 235 | Three wicker baskets heaped with apples, onions and pears, and a slatted crate of cabbages. |
| tools_rack | 1.80 × 1.60 × 0.16 | 96 → 1,598 | 1K | 521 | Yard tool rack: two posts and a top rail with pegs; a shovel, hay fork and rake lean on it, a saw and a rope coil hang from the pegs. |
| banner_pole | 1.05 × 4.00 × 0.12 | 52 → 432 | 1K | 344 | Pole and arm with House Thorne's banner (green #2F5233, three white #E8E4D8 thorns points up, pointed foot), both faces. |
| laundry_line | 5.10 × 2.20 × 0.10 | 96 → 1,550 | 1K | 296 | Posts and line with a sheet (blue stripe), a blue shirt, a canvas cloth, brown trousers and a second sheet (red stripe), pegged. |

LOD1 on the four over 2k triangles (50 %: fewer wheel and bow segments, cover and fruit simplified). No emission
(nothing here is lit). No `wear` attribute: each piece has its own baked maps, so mud and damp at the feet, moss on
the wall and well, grime and sun-bleach are painted into BaseColor and Mask (Unity needs no blend).

## Review rounds

1. First build: stone wall failed (a missing helper name); the wagon cover showed dark stripes (the old kit's striped
   cover read as a zebra); bark and rubble too dark; sack pile stretched 66 % in height by the fit; fruit read as smooth
   pies (the fruit sank into the filler mound); banner thorns small; garments on the line had dashed stripes.
2. Plain cream cover with a sag between the bows; lighter bark and rubble; the sack pile restacked three high
   (fit now within 15 %); fruit sitting half proud of a lower mound; bigger thorns; wall built.
3. Wagon cover ends: black bake misses where the puckered ends left the cage (more low rings at the ends); denser coping
   on the wall; cloth cages widened and stripes and painted shapes subdivided so they follow the folds. All re-checked.

## Still off

- `wagon` is a big piece on one 1K map (105 px/m): it reads at game distance but is softer than the small props up close;
  a 2K map is a one-word change (`size=2048`) if the owner wants it.
- `banner_pole`: the cloth's folds still nick the edge of the left thorn very slightly (only visible in the front close-up).
- `tools_rack`: the saw hangs from the top rail at an angle; fine at game distance.
- The fit keeps the old boxes exactly, so a few pieces carry small non-uniform scales (sacks 7 %, sack_pile 15 %, the
  rest under 5 %; scale per axis in `report/*.json` as `fit_scale`). Two thin pieces are squeezed in depth to the old
  box: `tools_rack` to 46 % (the leaning tools stand nearly upright: the old rack was only 0.16 m deep) and
  `laundry_line` to 71 %.

## FBX check

`"blender.exe" --background --factory-startup --python ../_props/check_fbx.py -- <set folder>` re-imports every FBX as
`old_sizes.md` was measured: every piece matches its old size, lowest point and centre (the tithe barn within 2 %,
see above); one UV layer each; no colour layer except the tithe barn's `wear`.
