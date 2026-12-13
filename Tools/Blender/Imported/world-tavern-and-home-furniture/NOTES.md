# World Tavern & Home Furniture clutter pack

Scope: world (generic world dressing); no Elder Age or Skarn motifs.

Personal CRPG work for Anthony Roy (approved via Wesley, 2026-12-12/13). Not City work. Draft assets for QC.
Built Sun 2026-12-13, about 12:10-12:35 AM CT, Blender 4.2.5 LTS headless, `--threads 4`, Cycles CPU.
Revised Sun 2026-12-13, about 1:00-1:15 AM CT: QC fixes F1-F3 (see "QC fixes F1-F3" below). Pre-fix files are in `_old/pre-F2F3-2026-12-13/`.

## Rebuild (standalone)
```
cd /workspace/crpg/models/world-tavern-and-home-furniture
/workspace/tools/blender --background --factory-startup --threads 4 --python build_world_tavern_and_home_furniture.py -- --render --export
/workspace/tools/blender --background --factory-startup --threads 4 --python verify_pack.py -- .
```
`kitlib.py` here is a local copy of `/workspace/crpg/models/_shared/kitlib.py` (materials, finalize/cleanup, Smart-UV, bake, GLB/FBX export); the pack script adds its own pack materials, ground-pivot normalising, flipped-face audit, 2x5 showcase layout and `<piece>_color.png` / `<piece>_normal.png` texture naming.

## Files
- `build_world_tavern_and_home_furniture.py`, `kitlib.py`, `verify_pack.py` (now with the F2 normal-deviation and duplicate/coplanar checks)
- `world-tavern-and-home-furniture.blend` (procedural shaders; collections Kit_Pieces_AtOrigin / Layout_Showcase / Display_RenderOnly, 3 cameras)
- `world-tavern-and-home-furniture-baked-export.blend` (baked single-material export state)
- `exports/`: 10 piece `.glb` + `.fbx` (each object at world origin) + `world-tavern-and-home-furniture-showcase.glb/.fbx` (10 pieces in the 2x5 layout; display posts and scale figure are render-only and not exported)
- `exports/textures/`: `<piece>_color.png` (1024x1024 sRGB baked base colour) + `<piece>_normal.png` (1024x1024 tangent-space, Non-Color -> Normal Map node -> Principled BSDF Normal), embedded in GLB and FBX
- `renders/`: preview-iso-overview.png, preview-alt-view.png, preview-closeup-detail.png, preview-baked-export-check.png (1600x900, 64/48 samples, OIDN denoised)
- `build_report.json`, `verify_report.json`, `build.log`, `verify.log`; `_old/quick-check/` holds the superseded 20-sample check renders (copied with cp -n)

## Conventions & pivots
- 1 Blender unit = 1 m (Unity 1:1). Z up in Blender; GLB/FBX exported Y-up (FBX -Z forward). Front of every piece faces -Y.
- Floor pieces: pivot = footprint centre on the ground (X/Y centred, lowest point Z = 0), object at (0,0,0).
- `wall-torch-sconce`: pivot = bottom-centre of the wall plate's BACK face (X centred, back face at Y = 0, lowest point Z = 0); torch leans out toward -Y. Place against a wall facing -Y; showcase mounts it on a render-only post with the plate bottom at Z = 1.05 (torch collar about 1.3 m, head top about 1.8 m).
- `hanging-iron-lantern`: pivot = centre of the base plate bottom (Z = 0); hook top at Z = 0.695 m (hook eye about (0, -0.02, 0.69)). To hang, put the object at hook-point height minus 0.69 m. Showcase hangs it from a render-only gallows arm at Z = 2.25.

## Pieces (Blender verts = mesh in .blend; GLB verts = after UV-seam / sharp-normal / tangent splits, read from GLB accessors)
| Piece | Files | Blender verts | GLB verts | Tris (Blender / GLB / FBX) | Degenerate (<1e-6 m²) | Flipped (inverted islands / bad winding edges) | Dup tris / dup directed edges | Measured X x Y x Z (m) |
|---|---|---|---|---|---|---|---|---|
| tavern-bench | exports/tavern-bench.glb/.fbx | 200 | 656 | 356 / 356 / 356 | 0 (GLB 0, FBX 0) | 0/0 (GLB 0/0) | 0 / 0 | 1.60 x 0.42 x 0.46 |
| wooden-stool | exports/wooden-stool.glb/.fbx | 248 | 542 | 456 / 456 / 456 | 0 (GLB 0, FBX 0) | 0/0 (GLB 0/0) | 0 / 0 | 0.36 x 0.36 x 0.49 |
| rustic-bed | exports/rustic-bed.glb/.fbx | 516 | 1308 | 956 / 956 / 956 | 0 (GLB 0, FBX 0) | 0/0 (GLB 0/0) | 0 / 0 | 2.00 x 1.00 x 0.89 |
| wooden-cupboard | exports/wooden-cupboard.glb/.fbx | 456 | 1360 | 828 / 828 / 828 | 0 (GLB 0, FBX 0) | 0/0 (GLB 0/0) | 0 / 0 | 1.10 x 0.53 x 1.85 |
| shelf-with-clutter | exports/shelf-with-clutter.glb/.fbx | 1660 | 3368 | 3168 / 3168 / 3168 | 0 (GLB 0, FBX 0) | 0/0 (GLB 0/0) | 0 / 0 | 1.20 x 0.38 x 1.65 |
| wooden-barrel | exports/wooden-barrel.glb/.fbx | 462 | 922 | 896 / 896 / 896 | 0 (GLB 0, FBX 0) | 0/0 (GLB 0/0) | 0 / 0 | 0.62 x 0.63 x 0.85 |
| wooden-crate | exports/wooden-crate.glb/.fbx | 600 | 1800 | 1044 / 1044 / 1044 | 0 (GLB 0, FBX 0) | 0/0 (GLB 0/0) | 0 / 0 | 0.76 x 0.76 x 0.75 |
| grain-sack-cluster | exports/grain-sack-cluster.glb/.fbx | 564 | 1034 | 1104 / 1104 / 1104 | 0 (GLB 0, FBX 0) | 0/0 (GLB 0/0) | 0 / 0 | 0.87 x 0.99 x 0.78 |
| wall-torch-sconce | exports/wall-torch-sconce.glb/.fbx | 374 | 867 | 696 / 696 / 696 | 0 (GLB 0, FBX 0) | 0/0 (GLB 0/0) | 0 / 0 | 0.24 x 0.33 x 0.72 |
| hanging-iron-lantern | exports/hanging-iron-lantern.glb/.fbx | 476 | 1240 | 868 / 868 / 868 | 0 (GLB 0, FBX 0) | 0/0 (GLB 0/0) | 0 / 0 | 0.26 x 0.26 x 0.69 |
| **Total (10 unique pieces)** | | **5556** | **13097** | **10372** | 0 | 0 | 0 / 0 | |
| showcase | exports/world-tavern-and-home-furniture-showcase.glb/.fbx | (instances) | 13097 | 10372 / 10372 / 10372 | 0 | 0/0 | 0 / 0 | 9.47 x 3.70 x 2.25 |

## Re-import audit (verify_pack.py, all 11 GLB + 11 FBX)
Normal-map test (F2): over baked texels only (bake background ignored), max channel delta from flat (128,128,255) must be > 15/255 and mean tilt > 1.0°. Colour maps: per-channel std.
| File | Objects | Tangents | UV0 range | Normal map: max delta /255, mean tilt °, p99 tilt °, % texels > 10, pass | Coplanar overlaps same-facing / opposite-facing | FBX images / normal-map mats | GLB bounds min -> max (m, Z-up) | Origin |
|---|---|---|---|---|---|---|---|---|
| grain-sack-cluster.glb | 1 | true | 0.0057-0.9943 | 66, 6.47, 25.57, 52.4%, PASS | 0 / 0 | 2 / 1 | [-0.436,-0.495,0] -> [0.436,0.495,0.781] | [0,0,0] |
| hanging-iron-lantern.glb | 1 | true | 0.0084-0.9916 | 33, 5.24, 12.55, 53.4%, PASS | 156 / 77 | 2 / 1 | [-0.13,-0.13,0] -> [0.13,0.13,0.695] | [0,0,0] |
| rustic-bed.glb | 1 | true | 0.0073-0.9927 | 32, 3.42, 11.59, 23.9%, PASS | 4 / 64 | 2 / 1 | [-1,-0.5,0] -> [1,0.5,0.89] | [0,0,0] |
| shelf-with-clutter.glb | 1 | true | 0.0088-0.9912 | 36, 3.38, 12.02, 30%, PASS | 18 / 243 | 2 / 1 | [-0.6,-0.19,0] -> [0.6,0.19,1.65] | [0,0,0] |
| tavern-bench.glb | 1 | true | 0.0062-0.9938 | 33, 5.4, 12.26, 53.3%, PASS | 16 / 28 | 2 / 1 | [-0.8,-0.21,0] -> [0.8,0.21,0.46] | [0,0,0] |
| wall-torch-sconce.glb | 1 | true | 0.0073-0.9927 | 59, 3.78, 24.95, 23.3%, PASS | 0 / 16 | 2 / 1 | [-0.122,-0.328,0] -> [0.122,0,0.725] | [0,0,0] |
| wooden-barrel.glb | 1 | true | 0.0055-0.9945 | 63, 5.96, 27.62, 29.1%, PASS | 0 / 0 | 2 / 1 | [-0.31,-0.317,0] -> [0.31,0.317,0.85] | [0,0,0] |
| wooden-crate.glb | 1 | true | 0.0086-0.9914 | 32, 3.81, 11.07, 35.8%, PASS | 0 / 0 | 2 / 1 | [-0.381,-0.381,0] -> [0.381,0.381,0.753] | [0,0,0] |
| wooden-cupboard.glb | 1 | true | 0.0066-0.9934 | 31, 4.91, 11.75, 50%, PASS | 12 / 51 | 2 / 1 | [-0.55,-0.266,0] -> [0.55,0.266,1.85] | [0,0,0] |
| wooden-stool.glb | 1 | true | 0.0061-0.9939 | 31, 5.12, 12.18, 48.3%, PASS | 0 / 0 | 2 / 1 | [-0.18,-0.181,0] -> [0.18,0.181,0.49] | [0,0,0] |
| world-tavern-and-home-furniture-showcase.glb | 10 | true | 0.0055-0.9945 | 10 maps, all PASS (min max-delta 31, min mean tilt 3.38°) | 206 / 479 | 20 / 10 | [-4.736,-1.745,0] -> [4.736,1.95,2.255] | "multi" |

Duplicate method (F2/F3): seam-split verts welded by position (1e-5 m); exact duplicate triangles = same 3 welded verts; duplicate directed edges = an ordered vertex pair used by more than one triangle; coplanar overlaps = triangle pairs on the same plane (normal to 1e-3, offset to 1e-4 m) whose 2D overlap area is > 1e-7 m². The non-zero coplanar counts on other pieces are hidden contact faces (books standing on boards, hinge straps on doors, lantern bands on the glass block) and buried part ends. None are exact duplicates and none are visible. QC did not flag them. Only wooden-crate was required to reach 0.

Flipped-face method: every mesh's normals are recalculated outward after join/cleanup; the audit welds seam-split verts (1e-5 m) on the re-imported GLB, then per connected island checks signed volume > 0 and counts shared edges with inconsistent winding. All zero. (Island counts differ slightly from Blender where touching parts weld together.)

## Materials
- Render .blend: procedural Principled BSDF: aged oak, weathered pine, barrel staves, dark forged iron, straw-ticking linen, grey-green wool, burlap, twine, earthenware, dark green bottle glass, four plain book covers (brown leather, rust leather, grey-green cloth, ochre cloth), charred/ember torch wrap, warm amber glass. AO + light edge wear in the colour chain. No violet/purple, no text.
- Export: per piece, Base Color chain baked via emission (lighting-free) + procedural bump baked to tangent-space normal, both 1024 px, 8 px margin, Smart-UV `UVMap` inside 0-1 (non-overlapping). One Principled material per piece: colour texture + Non-Color normal texture -> Normal Map (tangent, UVMap); roughness 0.8, metallic 0 (procedural iron is also non-metallic, so the baked look matches). GLB includes tangents.

## Alt text (pieces)
- tavern-bench: A long weathered two-plank oak bench on two angled trestle leg pairs joined by a low stretcher bar.
- wooden-stool: A small round-seated wooden stool on three splayed legs with pegged stretcher rungs.
- rustic-bed: A sturdy timber bed frame with a tall headboard, a plump pale straw-ticking mattress and pillow, and a folded grey-green wool blanket with a rolled blanket at the foot.
- wooden-cupboard: A tall rustic plank cupboard with paneled double doors, dark forged-iron strap hinges, ring pulls and latch bar, and a simple cornice.
- shelf-with-clutter: A four-shelf wooden bookcase holding plain blank leather and cloth books (standing, leaning and stacked, no writing), clay jugs, a crock and dark green glass bottles.
- wooden-barrel: A bulging staved wooden barrel with four dark iron hoops, recessed ends and a side bung.
- wooden-crate: A cube-shaped plank shipping crate with corner battens, top and bottom battens, recessed plank faces and a diagonal brace on each side.
- grain-sack-cluster: Three lumpy burlap grain sacks tied at the neck with twine: one upright, one leaning against it and one slumped on its side in front.
- wall-torch-sconce: A forged-iron wall plate with small scrolls and a bracket arm and collar holding a wooden torch with a charred, ember-orange wrapped head.
- hanging-iron-lantern: A square dark-iron lantern with warm amber glass panes, a vented pyramid cap, a top ring, two chain links and a hook.

## Alt text (renders)
1. preview-iso-overview.png: High three-quarter view of ten tavern and home furnishings in two neat rows on a plain mid-grey floor with a dark 1.8 m human figure at the left. Back row: a timber bed with pale mattress and grey-green blanket, a tall plank cupboard with iron strap hinges, a bookcase with plain books, jugs and dark bottles, a wall torch sconce on a dark grey display post, and an iron lantern with amber glass hanging from a dark grey gallows post. Front row: a plank bench, a three-legged stool, a braced plank crate, an iron-hooped barrel and three tied burlap sacks.
2. preview-alt-view.png: Lower front-left view of the same ten pieces and the human figure, showing the bookcase shelves, sconce, lantern and stool clearly.
3. preview-closeup-detail.png: Close three-quarter view of the bookcase with plain blank books, clay jugs and green bottles, the braced crate, the iron-hooped barrel, the three burlap sacks, the torch sconce on its post and the hanging amber lantern.
4. preview-baked-export-check.png: The overview again, rendered with the exported baked 1024 px colour and normal maps; it matches the procedural render with no visible bake artifacts.

## QC fixes F1-F3 (QC report /workspace/qc/reports/2026-12-13-crpg-wave1-world-packs-1-2-wesley.md)
- **F1 resolved:** scope line added at the top of this file. There is no separate notes-generator script in this folder; NOTES.md was written directly.
- **F2 resolved:** hanging-iron-lantern now uses its own materials. M_Iron_Forged_Lantern keeps the same dark-iron colour chain and adds hammered relief: Voronoi dents about 2.5 cm (bump 0.9 / 4 mm) plus fine noise (0.5 / 2 mm). M_Amber_Glass_Ripple keeps the same amber colour and adds a wave ripple (bump 0.35 / 4 mm). Baked hanging-iron-lantern_normal.png went from max delta 7/255 and mean tilt 0.61° (QC) to **max delta 33/255, mean tilt 5.24°, p99 12.55°, 53.4% of texels > 10 levels**. Verified on disk with PIL and on the GLB re-import. verify_pack.py now tests deviation from flat instead of pooled RGB std, and also counts duplicate triangles, duplicate directed edges and coplanar overlaps. Result: all 10 normal maps PASS, and **0 duplicate tris / 0 duplicate directed edges across all 10 pieces + showcase**.
- **F3 resolved:** wooden-crate rebuilt so no two parts share a plane. Side battens are inset 3 mm from the corner-post faces and their ends are buried 4 mm inside the posts; planks, lid planks and braces penetrate their neighbours instead of touching them; the lid battens sit 3 mm above the post tops. wooden-crate now has **0 duplicate tris, 0 duplicate directed edges, 0 coplanar overlaps (same- and opposite-facing), 0 degenerate, 0 flipped**. GLB verts went 1848 -> 1800. Tris unchanged at 1044 (Blender verts 600). Size is now 0.76 x 0.76 x 0.75 m.
- Rebuild: the full pack was re-baked and re-exported with --threads 4. That was needed because the showcase embeds every piece's baked material, and it keeps the pack reproducible from one script. All 4 renders were re-rendered and inspected. The baked check matches the procedural view; the lantern and crate show no artifacts; 0 violet pixels.
- Side effect: mathutils noise was not seeded, so the grain-sack jitter changed slightly on every rebuild. The script now calls noise.seed_set(7). grain-sack-cluster keeps 564 Blender verts / 1104 tris; its GLB verts went 1078 -> 1034 and its size is now 0.87 x 0.99 x 0.78 m. The showcase GLB verts went 13189 -> 13097 (tris unchanged at 10372). All other pieces are unchanged in counts.

## QA notes
- All 4 final renders inspected: every one of the 10 pieces is unobstructed in the overview, alt and baked-check views; no text, letters, numbers or runes (book spines are blank); automated hue scan found 0 violet/purple pixels in all 4 renders; no gore. Rated Teen.
- Measured sizes vs. brief: bench 1.60 x 0.42 (trestle feet splay past the 0.38 seat) x 0.46; stool 0.36 dia x 0.49 (incl. seat pegs); bed 2.00 x 1.00 x 0.89 (headboard post caps); cupboard 1.10 x 0.53 (door hardware) x 1.85; shelf 1.20 x 0.38 x 1.65; barrel 0.62 x 0.63 (bung) x 0.85; crate 0.76 x 0.76 x 0.75 (braces sit 6 mm proud, lid battens 3 mm above the posts); sacks 0.87 x 0.99 x 0.78; sconce 0.24 x 0.33 x 0.73; lantern 0.26 x 0.26 x 0.70.
- Torch head is a charred ember-orange colour only (no emission) so Unity matches the baked look; add a light/emissive in-engine if wanted. Lantern glass is opaque amber (no transparency) for the same reason.
- Display posts, gallows and the scale figure are render-only and are not in any export.
