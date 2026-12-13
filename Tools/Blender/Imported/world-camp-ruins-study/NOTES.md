# World Camp, Ruins & Study Pack (CRPG, Wave 4) - NOTES

Scope: world (generic world dressing); no Elder Age or Skarn faction motifs.
Pack tag: world (generic world dressing). No Elder Age or Skarn faction motifs.

Personal CRPG world-dressing pack for Anthony Roy, relayed by Wesley. DRAFT for Quality Control. Built 2026-12-13 (about 12:35-1:05 AM CT) in Blender 4.2.5 LTS.

## Build and verify commands
1. Build, render, bake and export: `/workspace/tools/blender --threads 4 --background --factory-startup --python build_world_camp_ruins_study.py -- --render --export` (add `--quick` for 12 samples).
2. Re-import check: `/workspace/tools/blender --background --factory-startup --python verify_world_camp_ruins_study_reimport.py` writes reimport_verify.json. `write_notes.py` regenerates this file from build_report.json + reimport_verify.json.
3. Shared helpers (C1 clean_bmesh, mesh_checks, three-sun lights, bake, GLB/FBX export) are copied verbatim from the Wave 1 village script (itself from post-C1 Kit 7).
4. Cycles is kept polite: threads_mode FIXED, 4 threads, 22 samples + OpenImageDenoise for renders, 1-sample bakes.

## Conventions
1. 1 BU = 1 m. Z up in Blender; .glb and .fbx are Y-up (FBX axis_forward -Z, axis_up Y, FBX_SCALE_ALL).
2. Pivots: floor pieces are ground-centre (bbox XY centre at 0,0; min Z = 0). Wall props (crypt-wall-torch-sconce, crypt-wall-brazier) are back-centre: back face on Y = 0, mount point Z = 0, prop projects toward -Y. The hanging cage pivots at the top of its top chain link and hangs below Z = 0.
3. Cleanup on every piece before UV: each part gets a tiny 0.1-0.3 % scale about its own centre (so exactly touching parts never weld into non-manifold edges), then the C1 pass: merge 1e-5, dissolve degenerate 2e-4, beauty triangulate, collapse slivers under 1e-6 m2, recalculate normals outward.
4. One UVMap per piece (smart_project + pack_islands), inside 0-1, 0 overlap cells.
5. Textures (re-baked for F7 with stronger procedural relief: every Bump node strength 1.0, height distance 15 mm, 60 mm on cut/mossy/rubble stone, 37.5 mm on glass): per-piece 512x512 baked maps (Wesley-approved for 100+ scale) in exports/textures/T_<piece>_BaseColor.png and T_<piece>_Normal.png (tangent space, Non-Color); T_<piece>_Emissive.png only on the 6 warm-light pieces (lamp-post lantern, pot-tripod embers, torch flame, both braziers' coals, candelabra flames). Embedded in both .glb and .fbx. Metallic 0; roughness 0.8 default, 0.15 bottle sets, 0.3 rack and alembic, 0.5-0.6 iron/brass-heavy pieces.
6. Glass is baked as opaque tinted glass (muted amber, muted green, clear smoky grey), low roughness, no transmission; assign a transparent shader in Unity if see-through glass is wanted.
7. Content (W17): no concentric-ring motifs, no dark green-black seamless stone, no blue-white light, no violet; no text, letters, numbers, runes or watermarks; no faces, skulls, bones, gore or blood. Sheets, scrolls and books are blank; the milestone notch is a plain slot.
8. Render-only items (not exported): 1.8 m faceless scale figure on each sheet, plain grey display walls behind the 2 wall props, and a grey display gallows for the hanging cage.

## Pieces (65)
Built dims are X x Y x Z in metres. Tris and Blender verts are after cleanup; tris match on re-import.

| # | Piece (exports/<name>.glb/.fbx) | Built dims (m) | Tris | Blender verts | Pivot | Alt text |
|---|---|---|---|---|---|---|
| 1 | camp-tent-aframe | 3.97 x 1.79 x 1.31 | 328 | 194 | Ground-centre (0,0,0) | Worn canvas A-frame tent on a ridge pole with two end poles, guy ropes and stakes; one front flap folded open. |
| 2 | camp-lean-to-shelter | 2.65 x 2.51 x 1.78 | 424 | 248 | Ground-centre (0,0,0) | Bark-pole lean-to on two forked posts, seven sloping roof poles under a canvas sheet, a few stones in front. |
| 3 | camp-bedroll-rolled | 0.76 x 0.27 x 0.27 | 464 | 234 | Ground-centre (0,0,0) | Rolled muted-green wool bedroll tied with two leather straps. |
| 4 | camp-bedroll-unrolled | 0.78 x 1.90 x 0.14 | 320 | 168 | Ground-centre (0,0,0) | Unrolled wool bedroll with a rolled pillow end and a folded canvas blanket. |
| 5 | camp-stool | 0.44 x 0.48 x 0.45 | 248 | 138 | Ground-centre (0,0,0) | Three-legged round wooden camp stool with stretchers. |
| 6 | camp-cooking-pot-tripod | 1.07 x 1.05 x 1.49 | 956 | 520 | Ground-centre (0,0,0) | Iron cooking pot hanging by a chain from a lashed bark-pole tripod over charred logs and warm embers. (emissive) |
| 7 | camp-backpack-satchel | 0.45 x 0.30 x 0.60 | 716 | 382 | Ground-centre (0,0,0) | Leather backpack with green leather flap, front pocket, canvas side pockets, shoulder straps and a wool roll. |
| 8 | camp-canteen | 0.46 x 0.32 x 0.08 | 444 | 230 | Ground-centre (0,0,0) | Flat leather-wrapped canteen lying down with brass neck, cork and a loose leather strap. |
| 9 | road-lamp-post | 0.88 x 0.45 x 2.69 | 608 | 330 | Ground-centre (0,0,0) | Timber lamp post on a stone footing with an iron arm and a hanging lantern with a warm amber glow. (emissive) |
| 10 | road-noticeboard | 1.80 x 0.64 x 2.34 | 804 | 424 | Ground-centre (0,0,0) | Roofed plank noticeboard on two posts with four blank parchment sheets. |
| 11 | road-barricade | 2.40 x 0.96 x 1.10 | 344 | 184 | Ground-centre (0,0,0) | Timber X-frame road barricade with two crossbeams. |
| 12 | road-wooden-footbridge | 3.59 x 1.22 x 1.50 | 3,932 | 2,032 | Ground-centre (0,0,0) | Arched plank footbridge with two stringers, posts and curved handrails. |
| 13 | road-stone-bridge-parapet | 2.40 x 1.23 x 0.90 | 2,064 | 1,072 | Ground-centre (0,0,0) | Cut-stone bridge parapet section with coping slabs, one slab fallen in front. |
| 14 | road-horse-trough | 1.80 x 0.70 x 0.63 | 840 | 448 | Ground-centre (0,0,0) | Plank horse trough with iron bands on two stone trestles, filled with dark water. |
| 15 | road-wagon-body | 4.16 x 1.76 x 1.33 | 5,180 | 2,720 | Ground-centre (0,0,0) | Weathered plank wagon body with stakes, four spoked iron-tired wheels and a draw tongue. |
| 16 | road-fence-post-rail | 2.52 x 0.18 x 1.20 | 780 | 410 | Ground-centre (0,0,0) | Post-and-rail fence: three pointed posts and four rails. |
| 17 | road-fence-picket-rough | 2.52 x 0.13 x 1.31 | 1,936 | 1,006 | Ground-centre (0,0,0) | Rough split-timber picket fence with uneven pointed pickets on two rails between bark posts. |
| 18 | road-fence-broken | 2.93 x 1.22 x 1.28 | 764 | 398 | Ground-centre (0,0,0) | Broken fence: one upright post, one leaning, one fallen, rails sagging and lying on the ground. |
| 19 | road-cairn-stacked | 0.73 x 0.57 x 0.93 | 640 | 342 | Ground-centre (0,0,0) | Mossy stacked-stone trail cairn of seven stones with loose stones at its base. |
| 20 | road-milestone-tall | 0.50 x 0.38 x 1.51 | 332 | 170 | Ground-centre (0,0,0) | Tall round-topped mossy stone waymarker on a plinth with one blank vertical notch. |
| 21 | ruin-broken-stone-arch | 3.20 x 1.39 x 3.23 | 2,300 | 1,204 | Ground-centre (0,0,0) | Cut-stone arch on two block piers with a gap where voussoirs have fallen; a fallen block and rubble in front. |
| 22 | ruin-wall-corner | 2.60 x 3.27 x 2.08 | 5,476 | 2,856 | Ground-centre (0,0,0) | L-shaped ruined block wall corner with stepped broken tops and rubble. |
| 23 | ruin-wall-stub | 1.80 x 1.31 x 1.04 | 1,956 | 1,016 | Ground-centre (0,0,0) | Short mossy broken block wall with three fallen blocks in front. |
| 24 | ruin-column-drum-tall | 1.01 x 0.93 x 0.72 | 332 | 176 | Ground-centre (0,0,0) | Fallen fluted column drum lying on its side with small rubble. |
| 25 | ruin-column-drum-short | 0.78 x 0.82 x 0.56 | 224 | 114 | Ground-centre (0,0,0) | Short octagonal column drum standing slightly tilted. |
| 26 | ruin-column-drum-split | 0.93 x 1.14 x 0.38 | 300 | 164 | Ground-centre (0,0,0) | Half of a split fluted drum lying flat side down, a quarter chunk and chips beside it. |
| 27 | ruin-cobblestone-cluster | 1.72 x 1.56 x 0.07 | 1,020 | 612 | Ground-centre (0,0,0) | Irregular patch of rounded cobblestones. |
| 28 | ruin-flagstone-cracked-a | 0.99 x 0.99 x 0.10 | 376 | 194 | Ground-centre (0,0,0) | Square flagstone cracked into three pieces. |
| 29 | ruin-flagstone-cracked-b | 0.79 x 1.19 x 0.10 | 488 | 252 | Ground-centre (0,0,0) | Rectangular flagstone cracked into four pieces. |
| 30 | ruin-flagstone-mossy | 0.90 x 0.90 x 0.11 | 148 | 76 | Ground-centre (0,0,0) | Mossy flagstone with chipped corners. |
| 31 | ruin-rubble-scatter-small | 0.87 x 0.92 x 0.09 | 280 | 168 | Ground-centre (0,0,0) | Small scatter of stone rubble. |
| 32 | ruin-rubble-scatter-medium | 1.59 x 1.72 x 0.38 | 340 | 208 | Ground-centre (0,0,0) | Medium scatter of tilted cut blocks and stone rubble. |
| 33 | ruin-rubble-scatter-beams | 2.44 x 1.53 x 0.65 | 632 | 344 | Ground-centre (0,0,0) | Two fallen timber beams, one propped on a rubble pile, with cut blocks. |
| 34 | ruin-stone-steps-stub | 1.55 x 1.84 x 0.72 | 640 | 340 | Ground-centre (0,0,0) | Broken four-step stone stair stub, narrowing at the top, with a fallen block. |
| 35 | crypt-stone-altar | 1.80 x 1.00 x 1.04 | 324 | 168 | Ground-centre (0,0,0) | Plain block stone altar on a plinth with an overhanging top slab. |
| 36 | crypt-iron-portcullis | 2.41 x 0.15 x 3.01 | 660 | 446 | Ground-centre (0,0,0) | Riveted iron portcullis with nine spiked bars and four cross straps. |
| 37 | crypt-hanging-iron-cage | 0.96 x 0.96 x 1.87 | 1,152 | 612 | Hanging: top-centre at top of chain (hangs below Z=0) | Empty octagonal iron cage with cone cap and three chain links (shown on a render-only gallows). |
| 38 | crypt-floor-grate | 0.80 x 0.80 x 0.05 | 576 | 320 | Ground-centre (0,0,0) | Square iron floor drain grate with a frame and crossed bars. |
| 39 | crypt-wall-torch-sconce | 0.12 x 0.25 x 0.65 | 208 | 116 | Wall: back-centre (back face Y=0, mount Z=0, faces -Y) | Wall-mounted iron torch bracket holding a wooden torch with a warm flame (shown on a render-only wall). (emissive) |
| 40 | crypt-standing-brazier-tall | 0.77 x 0.75 x 1.26 | 788 | 446 | Ground-centre (0,0,0) | Tall three-legged iron brazier with a bowl of warm glowing coals. (emissive) |
| 41 | crypt-wall-brazier | 0.44 x 0.50 x 0.35 | 508 | 286 | Wall: back-centre (back face Y=0, mount Z=0, faces -Y) | Wall-mounted iron brazier bowl on brackets with warm glowing coals (shown on a render-only wall). (emissive) |
| 42 | crypt-iron-door-intact | 1.20 x 0.14 x 2.31 | 1,332 | 720 | Ground-centre (0,0,0) | Heavy oak plank door with three riveted iron straps and a ring pull. |
| 43 | crypt-iron-door-broken | 1.50 x 1.10 x 1.85 | 1,248 | 662 | Ground-centre (0,0,0) | Splintered oak door with a missing plank, a bent strap and plank fragments on the ground. |
| 44 | crypt-stone-bench | 1.60 x 0.46 x 0.47 | 324 | 168 | Ground-centre (0,0,0) | Plain stone slab bench on two block legs. |
| 45 | crypt-urn-stone | 0.48 x 0.48 x 1.00 | 732 | 370 | Ground-centre (0,0,0) | Plain lidded stone funerary urn on a square plinth. |
| 46 | study-bookshelf-empty | 1.04 x 0.38 x 2.00 | 984 | 512 | Ground-centre (0,0,0) | Tall empty oak bookshelf with four shelves. |
| 47 | study-bookshelf-stocked | 1.04 x 0.38 x 2.00 | 1,836 | 1,080 | Ground-centre (0,0,0) | Tall oak bookshelf stocked with blank brown, green and oxblood leather books. |
| 48 | study-writing-desk | 1.30 x 0.66 x 1.02 | 1,248 | 652 | Ground-centre (0,0,0) | Oak writing desk with a three-drawer pedestal, brass knobs and a back gallery. |
| 49 | study-scroll-rack | 0.90 x 0.43 x 1.02 | 2,296 | 1,222 | Ground-centre (0,0,0) | Oak 3x3 cubby rack holding blank rolled parchment scrolls. |
| 50 | alchemy-apothecary-cabinet | 1.30 x 0.52 x 1.66 | 1,540 | 928 | Ground-centre (0,0,0) | Oak apothecary cabinet with 36 small drawers, brass knobs and two lower doors. |
| 51 | alchemy-worktable | 1.80 x 0.85 x 0.91 | 1,080 | 560 | Ground-centre (0,0,0) | Heavy oak worktable with a lower plank shelf. |
| 52 | alchemy-bottles-amber | 0.42 x 0.34 x 0.29 | 872 | 458 | Ground-centre (0,0,0) | Set of six muted amber glass flasks, bottles, vials and a jar, with corks. |
| 53 | alchemy-bottles-green | 0.39 x 0.34 x 0.31 | 872 | 458 | Ground-centre (0,0,0) | Set of six muted green glass flasks, bottles, vials and a jar, with corks. |
| 54 | alchemy-bottles-clear | 0.42 x 0.35 x 0.25 | 872 | 458 | Ground-centre (0,0,0) | Set of six clear smoky glass flasks, bottles, vials and a jar, with corks. |
| 55 | alchemy-flasks-rack | 0.38 x 0.11 x 0.15 | 1,164 | 616 | Ground-centre (0,0,0) | Small oak test rack holding six corked vials in amber, green and clear glass. |
| 56 | alchemy-mortar-pestle | 0.25 x 0.24 x 0.26 | 368 | 188 | Ground-centre (0,0,0) | Weathered stone mortar with a pestle leaning in it. |
| 57 | alchemy-brass-scales | 0.65 x 0.24 x 0.48 | 536 | 292 | Ground-centre (0,0,0) | Muted brass balance scales with an iron beam and two hanging pans. |
| 58 | study-candelabra | 0.28 x 0.28 x 0.62 | 1,104 | 592 | Ground-centre (0,0,0) | Iron five-candle candelabra with brass cups, cream wax candles and small warm flames. (emissive) |
| 59 | study-books-stack | 0.32 x 0.26 x 0.27 | 240 | 160 | Ground-centre (0,0,0) | Stack of five closed blank leather books. |
| 60 | study-chest-ironbound | 0.84 x 0.52 x 0.53 | 348 | 196 | Ground-centre (0,0,0) | Medium plank chest with iron bands, lock plate and side handles. |
| 61 | study-strongbox-small | 0.43 x 0.32 x 0.33 | 492 | 280 | Ground-centre (0,0,0) | Compact oak strongbox with iron corner caps, bands, lock plate and top handle. |
| 62 | study-chest-open-empty | 0.92 x 0.68 x 0.99 | 1,168 | 612 | Ground-centre (0,0,0) | Empty wooden supply chest with its iron-strapped lid open on hinges. |
| 63 | study-wooden-chair | 0.45 x 0.42 x 1.05 | 1,296 | 672 | Ground-centre (0,0,0) | Simple oak study chair with a three-slat ladder back. |
| 64 | alchemy-alembic-stand | 0.36 x 0.16 x 0.42 | 764 | 398 | Ground-centre (0,0,0) | Iron ring stand holding a green glass flask with a clear alembic head and spout into an amber vial, over a small brass burner. |
| 65 | study-inkwell-tray | 0.30 x 0.18 x 0.24 | 336 | 186 | Ground-centre (0,0,0) | Oak tray with a dark stoneware inkwell, a feather quill and a blank parchment sheet. |

Total: 65 pieces, 63,904 tris.

## Showcases (exports/)
1. world-camp-ruins-study-showcase-camp-road / -ruins-crypt-a / -ruins-crypt-b / -study-alchemy (.glb and .fbx): the contact-sheet layouts (pieces only).
2. world-camp-ruins-study-showcase.glb and .fbx: master showcase, the four layouts side by side along Y at 14 m pitch.

Exact showcase bounding dimensions from the exported files:
1. world-camp-ruins-study-showcase-camp-road.glb: 17.25 x 10.67 x 2.69 m (X x Y x Z, Blender axes, re-imported file)
2. world-camp-ruins-study-showcase-ruins-crypt-a.glb: 10.80 x 9.15 x 3.22 m (X x Y x Z, Blender axes, re-imported file)
3. world-camp-ruins-study-showcase-ruins-crypt-b.glb: 10.49 x 6.05 x 3.01 m (X x Y x Z, Blender axes, re-imported file)
4. world-camp-ruins-study-showcase-study-alchemy.glb: 8.30 x 4.39 x 2.00 m (X x Y x Z, Blender axes, re-imported file)
5. world-camp-ruins-study-showcase.glb: 17.25 x 47.17 x 3.22 m (X x Y x Z, Blender axes, re-imported file)
6. world-camp-ruins-study-showcase.fbx: 17.25 x 47.17 x 3.22 m (X x Y x Z, Blender axes, re-imported file)

## Re-import verification (reimport_verify.json)
1. Files checked: 136 (65 .glb, 65 .fbx, 4 group showcase .glb, master showcase .glb + .fbx), 325 meshes, 319,520 tris.
2. Degenerate tris (< 1e-9 m2): 0. Slivers (< 1e-6 m2): 0. Non-manifold edges (after welding UV-seam splits): 0. Inward shells: 0.
3. UV failures (not exactly 1 map, outside 0-1, or overlap): 0. Texture failures (missing or blank BaseColor/Normal): 0.
4. Max violet pixel % in BaseColor/Emissive maps: 0.0. Max blue-white pixel % in Emissive maps: 0.0.
5. The four group-showcase .fbx files were exported too but not re-imported (same meshes as the checked .glb files).

## Renders (renders/, 1600x900, Cycles)
1. contact-sheet-01-camp-road.png: 20 pieces + scale figure.
2. contact-sheet-02-ruins-crypt-a.png: 13 pieces + scale figure.
3. contact-sheet-03-ruins-crypt-b.png: 12 pieces + scale figure; wall props on display walls, cage on a display gallows.
4. contact-sheet-04-study-alchemy.png: 20 pieces + scale figure.
Pieces are at true scale, so the smallest props (canteen, inkwell tray, vials) read small on the sheets.

## F1-F7 fix log (2026-12-13, about 1:25-2:10 AM CT, after QC report 2026-12-13-crpg-wave4-world-camp-ruins-study-wesley.md)
Pre-fix files are archived in _old/pre-F1-F7/ (script, NOTES.md, exports/, renders/, logs, build_report.json, reimport_verify.json).
Gap check (build_report.json f1_f6_gaps at build time, reimport_verify.json f1_f6_islands on the re-imported .glb): a part/island counts as connected when it rests on Z = 0 (within 1 mm) or its triangles intersect another part (BVH overlap); otherwise its gap is the nearest distance from its vertices and face centres to any other island.

| # | Piece | QC before | Fix | After (re-imported .glb) |
|---|---|---|---|---|
| 1 | ruin-broken-stone-arch | F1: tilted top voussoir on left pier 137 mm clear | Pier blocks 321.5 mm on a 320 mm course and voussoirs overlapping 1.5 mm (no open joints); the broken top voussoir is lowered in the build in 1 mm steps until it bears on the pier voussoir, plus 6 mm bearing | 27 islands, 0 floating > 1 mm, max gap 0.00 mm, min Z 0.000 m |
| 2 | crypt-iron-door-broken | F2: rivet 89 mm in mid-air (no plank behind) | Rivets are only placed where a plank exists behind them (plank height checked) | 19 islands, 0 floating > 1 mm, max gap 0.00 mm, min Z -0.000 m |
| 3 | camp-lean-to-shelter | F3: canvas 41 mm off poles; right post + front stones 21 mm above ground; one stone 97 mm from anything | Canvas aligned to the roof-pole plane and lowered in 1 mm steps onto the poles (+6 mm bearing); roof-pole feet raised so posts, poles and stones all share Z = 0 | 18 islands, 0 floating > 1 mm, max gap 0.00 mm, min Z 0.000 m |
| 4 | road-barricade | F4: crossbeams 16 mm and 53 mm clear of the X-frames | Top beam lowered in 1 mm steps until it rests in the V of both X-frames; front beam pushed back until it meets the front legs (+6 mm bearing each) | 6 islands, 0 floating > 1 mm, max gap 0.00 mm, min Z 0.000 m |
| 5 | camp-tent-aframe | F5: end poles 14 mm and stakes 15 mm above ground; guy ropes 9-45 mm from stakes | Canvas raised 13 mm so its edge sits on Z = 0 with poles, stakes and pegs; stakes made upright; guy ropes end inside the stake tops; back panel and front flap span the full width and sit on Z = 0 | 15 islands, 0 floating > 1 mm, max gap 0.00 mm, min Z 0.000 m |
| 6 | study-scroll-rack | F6: 17 scrolls 6-18.5 mm above cubby floors | Every scroll rests on its cubby floor (1 mm bearing) | 37 islands, 0 floating > 1 mm, max gap 0.00 mm, min Z 0.000 m |
| 7 | alchemy-worktable | F6: lower shelf 33 mm from legs | Lower shelf sized to butt the legs' inner faces (1.478 m) | 10 islands, 0 floating > 1 mm, max gap 0.00 mm, min Z 0.000 m |
| 8 | road-fence-broken | F6: splinter 25 mm off the post | Splinter moved onto the post top (2 mm bearing) | 8 islands, 0 floating > 1 mm, max gap 0.00 mm, min Z 0.000 m |
| 9 | road-wooden-footbridge | F6: 10 planks 14-15.5 mm above stringers | Stringers follow the deck arc radially, top 1 mm into every plank; handrails lengthened to the end posts (QC O4) | 33 islands, 0 floating > 1 mm, max gap 0.00 mm, min Z 0.000 m |
| 10 | ruin-rubble-scatter-medium | F6: one block 16 mm clear; 12 stones 9 mm above ground | Blocks rest exactly on Z = 0 (sharp-cornered); stones share the same ground | 19 islands, 0 floating > 1 mm, max gap 0.00 mm, min Z 0.000 m |
| 11 | camp-bedroll-rolled | F6: roll 8 mm above ground, 12 mm inside straps | Straps overlap the roll and are clipped above Z = 0.003, so the roll rests on the ground | 3 islands, 0 floating > 1 mm, max gap 0.00 mm, min Z 0.000 m |
| 12 | alchemy-brass-scales | F6: pivot piece 2.4-16 mm clear | Beam rests on the column top, finial sits on the beam, pan strings end in the beam | 12 islands, 0 floating > 1 mm, max gap 0.00 mm, min Z 0.000 m |

F7 normal maps (all 65, metric as QC: share of pixels more than 10 levels off flat (128,128,255), and mean tilt over the whole 512 px map):
1. Pixels > 10 levels off flat: min 25.48 %, median 57.78 %, max 86.67 %.
2. Mean tilt: min 4.69 deg, median 9.06 deg, max 23.26 deg. Max deviation: min 51, median 96, max 115 levels.
3. Pieces under 5 % or under 3 deg: 0. Lowest five by tilt: crypt-hanging-iron-cage 4.69 deg, crypt-iron-portcullis 4.73 deg, study-bookshelf-stocked 5.13 deg, alchemy-brass-scales 5.19 deg, road-wooden-footbridge 5.30 deg.

## C1 fix: study-chest-open-empty coplanar overlap (QC v2, 2026-12-13)
1. Cause: the bottom board and the four feet had outer faces flush with the chest wall outer faces (front z = 0.34 m and sides x = +/-0.451 m in glTF). That gave 32 same-facing coplanar overlap pairs (138.48 cm2). Our new test on the archived pre-C1 file finds the same 32 pairs and 138.48 cm2.
2. Fix (p_chest_open in build_world_camp_ruins_study.py): the bottom board is now W-4 mm x D-4 mm, which insets it 2 mm per side. The feet are inset 2 mm from the outer wall faces. All 14 parts still interlock, so there are 0 floating parts.
3. Scope: only the chest was rebuilt and re-baked at 512 px (BaseColor and Normal, with F7 bump boost). This was done in world-camp-ruins-study-baked-export.blend with rebuild_c1_chest_open.py. Re-exported: study-chest-open-empty .glb/.fbx, world-camp-ruins-study-showcase-study-alchemy .glb/.fbx and world-camp-ruins-study-showcase .glb/.fbx. The other 64 pieces were not touched.
4. Note: world-camp-ruins-study.blend (the pre-bake procedural scene) still holds the pre-C1 chest. A full build_world_camp_ruins_study.py run would regenerate it with the fix.
5. Verify (verify_c1_chest_open.py, which runs the full re-import checks plus a coplanar test; output in reimport_verify_c1.json): 6 files, 172 meshes, 168,976 tris. Results: 0 degenerate, 0 sliver, 0 non-manifold, 0 inward shells, 0 UV fails, 0 texture fails, 0% violet and 0% blue-white emissive.
6. Coplanar test (normal dot > 0.9999, plane distance < 0.5 mm, 2D overlap > 1 mm2, different parts, ground undersides excluded): 0 pairs and 0 cm2 on the chest .glb/.fbx and on its instances in both showcases (.glb and .fbx). With the distance limit widened to 1.0 mm and 1.5 mm there are still 0 pairs. The nearest same-facing overlapping faces between parts are now 1.5-2 mm apart.
7. Floating parts: 0 (14 parts, max gap 0 mm, min z 0) in all 6 files.
8. Chest normal map: 54.08% of pixels >10 levels off flat, 8.45 deg mean tilt, max deviation 105.
9. Chest: 1,168 tris, 612 Blender verts, 0.92 x 0.68 x 0.99 m (with the lid open). Pack total is unchanged at 63,904 tris.
10. Showcase bounds are unchanged: study-alchemy 8.30 x 4.39 x 2.00 m; master 17.25 x 47.17 x 3.22 m.
11. Renders: renders/contact-sheet-04-study-alchemy.png and renders/closeup-study-chest-open-empty.png (from the baked scene, Cycles 22 samples, OIDN, 4 threads FIXED). Both were inspected: there is no z-fighting, and the feet show visibly inset under the walls.
12. Archive: superseded files are in _old/pre-C1/ (copied with cp -n).
