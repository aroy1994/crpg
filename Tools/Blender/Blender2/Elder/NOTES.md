# Section 2.4: Elder (19 pieces, the Breach)

All 19 old Elder pieces rebuilt in the Elder Age look (`docs/world/elder-age-look.md`, the art direction's Breach row,
the closed ring from `heraldry-and-symbols.md`, and the concept sheets `docs/art/concepts/elder-age/` for the vault
door's concentric face and the plinth's stacked rings): seamless green-black stone with no blocks, mortar or tool
marks; rings, arcs and curves; crisp geometry a little too tall and narrow; cold blue-white ward-light only in carved
channels; violet frost only where the Prisoner passed. A polish pass (14 Dec, see "Polish pass" below) made it
read ancient rather than glossy: matte-to-satin aged stone, worn chamfered channel lips, softer and uneven ward-light,
worked (not egg-shaped) ward stones with chipped edges, and a redesigned closed ring. Each piece keeps its **name, size (all within 4 %) and pivot**,
and the old snapping grid: walls 4 m wide with the face on y = 0 looking to -y (0.8 m deep toward +y, 4.5 m tall),
floors 4 x 4 m centred, the wall block 2 x 2 x 4.2 m centred. Built in Blender 5.3.1 from scripts, with the Town
worker's conventions (library slot names, metric UVs, one small 1K detail atlas, a separate glow slot, old export axes,
`<piece>` / `<piece>_LOD0` / `_LOD1` names) and the `wear` colours as Boomtown/Market have them.

**Skipped: none.** `docs/art/blender-models.md` (the 14 December sets) has no Elder, Vigil or Breach set.

## Files

```
Elder/
  elderlib.py  copy of Market/marketlib.py: Geo (faces through a transform stack, metric UVs, atlas cells), mesh and LOD
               export, the `wear` colours (Elder version, see below), z cuts, Cycles previews with a 5th "dim" panel
  shapes.py    Elder shapes: relief() (a face carved with real recessed or proud features, holes cut by tessellation),
               lathe() with one material per profile band (real ring grooves), grooved() egg/pillar profiles,
               spiral_column() (a twisting grid so the helical channel is a real groove), the closed ring, rock masses,
               crisp Elder shards, frost patches and crystals, strips laid on curved surfaces
  pieces.py    the 19 pieces (old layouts from Tools/Blender/build_kit.py, "Elder Age")
  atlas.py     the elder_detail atlas (procedural, numpy)
  build.py     build pieces: LOD0 (+ LOD1 when over 2k triangles), FBX, preview, report/<piece>.json
  run.sh       ./run.sh [atlas] [piece ...] [--norender]  (ONE Blender process);  ./run.sh check  (FBX re-import)
  check_fbx.py, measure_old.py, tables.py   FBX re-import check, the old pieces' bounds and material placement, the table
  fbx/<piece>.fbx         1 unit = 1 m, Y up (old export axes), objects <piece> or <piece>_LOD0 / <piece>_LOD1
  maps/elder_detail/      T_elder_detail_{BaseColor,Normal,Mask,Emission}.png (1024)
  previews/<piece>.png    five panels: three-quarter (50 deg down), front, side (with the 1.8 m figure, wear blended
                          in), the three-quarter again under dim cold light (the Breach's own light: the ward-light and
                          frost doing the work), then the raw `wear` colours
  previews/lod1/          the same for each LOD1
  report/<piece>.json     sizes, deviation from the old piece, triangles, slots
```

No GLB (it would embed the 2K library maps per piece); the FBX is what Batch 11 imports.

## Materials and UVs (for Batch 11)

| Slot | What | UVs | Old material it replaces |
|---|---|---|---|
| `elder_stone` | the library's Elder stone (4 m tile) | UV0 in metres, planar, Unity tiling 0.25. Walls: U = x, V = z; floors: U = x, V = y, measured from the piece's pivot, so neighbouring 4 m walls and floors (and 2 m blocks) continue the texture across the joint | Paint |
| `mine_rock` | the library's mine rock (breach edge only) | metres, per-face planar | Paint |
| `elder_detail` | 1K atlas: scraped cartouche, fracture (broken Elder stone), dead channel, still water, pale alloy | atlas 0..1, tiling 1 | Paint |
| `elder_glow` | same atlas, the `glow` cell, **plus `T_elder_detail_Emission.png`** (blue-white #BFD8FF; previews use strength 5) | atlas | **Ward** |
| `elder_frost` | same atlas, the `frost` cell (violet #7A4FB0 crystals, white tips), **plus the same Emission map** (faint violet shimmer) | atlas | **Rune** |

- `elder_detail` now also appears on `elder_wall_script`, `ward_stone_whole` and `ward_stone_hero` (the `channel` cell
  is the dark carved bed under each lit stroke of script and seal).
- `elder_glow` is only on the pieces whose old version had the Ward material, and only in carved channels, signs and
  script; `elder_frost` only on pieces whose old version had Rune. Two slots so Unity can flicker the ward-light on the
  cracked stone (and dim it near broken ones) without touching the frost.
- Atlas cells (`atlas.CELLS`): `scraped` (512 px), `fracture`, `frost`, `glow`, `channel`, `water`, `alloy`, plus a
  spare `scraped_b` (no half-ground ridges) for a second cartouche variant. No letters or legible symbols anywhere.
- The pearl sheen is only colour and smoothness in the library map; a fresnel rim in the Breach shader would add the
  grazing-angle sheen the look doc asks for.
- Normals: hard edges on crisp faces, smooth across shallow angles (smooth by angle 35°). No lightmap UVs (tick
  Generate Lightmap UVs if baked).

## The `wear` colours (Elder version)

Same attribute and blend as `Boomtown/NOTES.md`: colour attribute **`wear`**, face corner, linear, exported as the FBX
vertex colour; 0 = clean; the previews blend it exactly as Boomtown's (B dust, then G grime, then R mud/damp). Elder
stone is mostly clean, so the values are small:

| Channel | Elder meaning | Where |
|---|---|---|
| R | damp | at the floor join only: up to 0.18 at z = 0, gone by 0.22 m, broken by noise |
| G | grime | 0.02 everywhere, up to about 0.1 at the floor join and on down-facing faces |
| B | pale stone dust | up-facing faces, more near the floor (floors, the dais, sills, plinths, rubble tops); about 0.1 to 0.4 |

Glow and frost faces carry none (frost-white is not wear). Every mesh is cut at z = 0.22 and 0.6 m so the floor-join
values have vertices to sit on (adds a few percent of triangles). **Edge wear is not in the colours** (these big crisp
faces have vertices only at their edges, so a per-vertex edge term smeared over whole faces): use the library Mask's
curvature (B) in the shader for worn edges.

## Pieces

| Piece | Old size (width × height × depth, Unity axes) | New size | Δ % | Lowest old → new | Centre old → new (x, depth) | Tris old → LOD0 / LOD1 | Slots |
|---|---|---|---|---|---|---|---|
| elder_wall_panel | 4.00 × 4.50 × 0.82 | 4.00 × 4.50 × 0.80 | +0.0, +0.0, -2.4 | -0.00 → 0.00 | 0.00, 0.39 → 0.00, 0.40 | 36 → 236 | elder_stone |
| elder_wall_cartouche | 4.00 × 4.50 × 0.99 | 4.00 × 4.50 × 0.97 | +0.0, +0.0, -2.0 | -0.00 → 0.00 | 0.00, 0.30 → 0.00, 0.32 | 648 → 932 | elder_stone, elder_detail |
| elder_wall_script | 4.00 × 4.50 × 0.84 | 4.00 × 4.50 × 0.85 | +0.0, +0.0, +0.9 | -0.00 → 0.00 | 0.00, 0.38 → 0.00, 0.38 | 804 → 1,214 | elder_stone, elder_detail, elder_glow |
| elder_wall_block | 2.01 × 4.20 × 2.01 | 2.00 × 4.20 × 2.00 | -0.5, -0.0, -0.5 | -0.00 → 0.00 | 0.00, 0.00 → 0.00, 0.00 | 24 → 58 | elder_stone, elder_detail |
| elder_floor_rings | 4.00 × 0.14 × 4.00 | 4.00 × 0.14 × 4.00 | +0.0, +0.0, +0.0 | -0.00 → 0.00 | 0.00, 0.00 → 0.00, 0.00 | 876 → 3,272 / 1,640 | elder_stone, elder_detail, elder_glow |
| elder_floor_rings_cracked | 4.00 × 0.61 × 3.98 | 4.00 × 0.63 × 4.03 | +0.0, +2.8, +1.3 | 0.00 → 0.00 | 0.00, -0.01 → 0.00, 0.02 | 756 → 4,469 / 2,491 | elder_stone, elder_detail, elder_frost |
| elder_pillar | 1.04 × 5.40 × 1.02 | 1.03 × 5.40 × 1.03 | -1.0, +0.0, +1.0 | -0.00 → 0.00 | -0.00, -0.01 → 0.00, 0.00 | 276 → 2,169 / 657 | elder_stone, elder_glow |
| elder_pillar_broken | 1.25 × 2.05 × 2.69 | 1.21 × 2.03 × 2.65 | -3.2, -1.2, -1.3 | -0.05 → -0.03 | 0.07, 0.21 → 0.10, 0.22 | 420 → 1,588 | mine_rock, elder_stone, elder_detail, elder_frost |
| elder_arch | 4.95 × 4.97 × 1.05 | 4.95 × 4.95 × 1.04 | -0.0, -0.4, -1.0 | -0.08 → -0.07 | 0.00, -0.01 → 0.00, 0.00 | 912 → 2,788 / 1,512 | elder_stone, elder_glow |
| elder_sealed_door | 5.00 × 5.00 × 1.00 | 5.00 × 5.00 × 1.00 | +0.0, +0.0, +0.0 | -0.20 → -0.20 | 0.00, 0.00 → 0.00, 0.00 | 660 → 4,502 / 2,334 | elder_stone, elder_detail, elder_glow |
| elder_door_open | 5.26 × 5.00 × 2.52 | 5.23 × 5.00 × 2.50 | -0.5, +0.0, -0.7 | -0.20 → -0.20 | 0.13, 0.76 → 0.12, 0.75 | 672 → 4,702 / 2,454 | elder_stone, elder_detail, elder_frost |
| warden_alcove | 1.95 × 5.12 × 1.42 | 1.95 × 5.12 × 1.42 | +0.0, +0.1, -0.0 | -0.00 → 0.00 | 0.00, 0.19 → 0.00, 0.19 | 520 → 2,032 / 1,160 | elder_stone, elder_detail, elder_glow |
| dark_well | 3.15 × 0.46 × 3.15 | 3.15 × 0.46 × 3.15 | +0.0, +0.0, +0.0 | -0.00 → 0.00 | 0.00, 0.00 → 0.00, 0.00 | 668 → 1,846 | elder_stone, elder_detail, elder_glow |
| ward_stone_whole | 1.15 × 1.83 × 1.17 | 1.15 × 1.83 × 1.15 | -0.0, +0.0, -1.6 | -0.00 → 0.00 | 0.00, 0.00 → 0.00, -0.00 | 996 → 3,304 / 1,736 | elder_stone, elder_detail, elder_glow |
| ward_stone_cracked | 1.15 × 1.83 × 1.20 | 1.15 × 1.83 × 1.15 | -0.0, +0.0, -4.1 | -0.00 → 0.00 | 0.00, 0.00 → 0.00, -0.00 | 1008 → 3,370 / 1,802 | elder_stone, elder_detail, elder_glow, elder_frost |
| ward_stone_shattered | 2.06 × 1.76 × 1.98 | 2.00 × 1.69 × 1.95 | -2.9, -3.9, -1.6 | -0.08 → -0.10 | 0.00, -0.02 → -0.04, -0.02 | 704 → 3,618 / 2,110 | elder_stone, elder_detail, elder_frost |
| ward_stone_hero | 3.40 × 2.75 × 3.40 | 3.40 × 2.75 × 3.40 | +0.0, -0.2, +0.0 | -0.00 → 0.00 | 0.00, -0.00 → 0.00, 0.00 | 1572 → 5,224 / 2,696 | elder_stone, elder_detail, elder_glow |
| ward_stone_hero_broken | 3.40 × 2.64 × 3.40 | 3.40 × 2.54 × 3.40 | +0.0, -3.9, +0.0 | -0.12 → -0.15 | 0.00, -0.00 → 0.00, 0.00 | 1184 → 5,628 / 3,128 | elder_stone, elder_detail, elder_frost |
| breach_edge | 3.07 × 5.15 × 2.63 | 3.13 × 4.96 × 2.56 | +1.9, -3.6, -2.6 | -0.03 → -0.05 | 0.46, -0.24 → 0.44, -0.26 | 1064 → 3,444 / 1,352 | mine_rock, elder_stone, elder_detail |

LOD0 total: 54,396 (was 42,439 before the polish pass: chamfered channel lips, the seal's carved beds, the ward stones' turned shoulder bead)



| Piece | What it is now |
|---|---|
| elder_wall_panel | Plain 4 m panel; one tall, shallow (3.5 cm) round-headed field 1.8 m wide rising to 4.1 m, the wall rhythm a little too tall for people. |
| elder_wall_cartouche | The panel with an oval cartouche: a proud rounded oval frame (17 cm at the crown), its inner lip chipped and gouged where the grinder bit, the field ground flat and dished, paler and matte, with crossing grinder strokes and a few half-ground arc ridges (nothing legible). |
| elder_wall_script | The panel with a 0.8 m band standing 4 cm proud, carrying a line of circle-and-arc writing in ward-light between two lit guide lines: interlocking rings, rings holding rings, arcs turned to each other, crescents, joining strokes. No letters (checked: no 8s, no faces). |
| elder_wall_block | Seamless 2 x 2 x 4.2 m block; a dead channel runs round it at 2.6 m (the old sheen line) and lines up block to block. |
| elder_floor_rings | 4 m tile carved with four concentric ring channels: the innermost (0.25 m) and outermost (1.6 m) lit, the middle two dead. |
| elder_floor_rings_cracked | The ring tile (all four channels dead) split along a jagged line; the back half heaved up 13.6° on its far edge (the far edge stays at floor height, so it still meets the next tile), broken bedding under it, violet frost creeping out of the crack with a few frost crystals. |
| elder_pillar | Round pillar, no capital, no base; one helical channel (two turns, real groove) carrying ward-light from floor to top. |
| elder_pillar_broken | The stump (r 0.5 m) with an uneven break at 1.6-2.0 m, its spiral channel crusted with violet frost; a fallen drum lying behind it, both ends broken; Elder shards, a little mine rock and a frost patch in front. |
| elder_arch | A ring arch: the ring's silhouette (r 2.475 m) standing on two flanks below 1 m, a tall narrow round-headed opening (2.3 m wide, 4.15 m high) through it, a lit channel tracing the ring on both faces, the closed ring over the opening. The old version's 0.47 m ring sill across the doorway is gone (the opening reaches the floor). |
| elder_sealed_door | Stepped ring frame (dead channel on its face) and a one-piece round door 0.4 m thick: two concentric dead grooves and the closed ring in ward-light. |
| elder_door_open | The same frame; the door shoved aside behind it and resting on the floor (the old one floated 0.33 m up), its closed ring dark under violet frost; frost on the frame's left reveal and two patches on the floor behind. |
| warden_alcove | Round-headed niche 1.2 m wide in a 1.95 m slab, a lit channel round its mouth, the closed ring on its back wall (the old one floated in front of the niche), a step at its foot; a smooth eyeless mask of pale alloy on a slender alloy stand. |
| dark_well | Low parapet with a rounded lip and a lit channel round its top; still black water 6 cm above the floor inside (the piece's height leaves no room for a deep shaft). |
| ward_stone_whole | A worked standing stone on a round foot (chamfered, chipped rim): it flares out of the foot, swells to its widest a little below the middle, narrows as a long cone to a turned bead at the shoulder (1.52-1.6 m) and is closed by a low spherical crown. Three lit ring channels (real grooves with worn chamfered lips), the closed ring carved into its front; a few chips on the foot, the shoulder bead and the body (none on the front). |
| ward_stone_cracked | The same with a jagged fissure down its front-right side: dark broken edges and violet frost inside. Its rings stay in `elder_glow` (flicker them in Unity). |
| ward_stone_shattered | Split in two halves leaning apart (top sheared off as a fracture), channels dead, violet frost crusting the lower breaks, frost crystals between the halves and frost patches round it. |
| ward_stone_hero | The M6 stone (1.5x the ward stone) on a 3.4 m round dais with two lit ring channels and a chipped, chamfered rim. |
| ward_stone_hero_broken | The broken M6 stone (1.5x) on the dais, its rings dead, frost on the dais and crystals between the halves. |
| breach_edge | A 1.2 m thick section of Elder wall ending in a jagged, uneven break (fracture cell), cracks running a little way into the polished face; a mass of mine rock (one big noisy mass and three lumps) piled against and over the break to 5 m; mine rubble and Elder shards spilling forward onto the floor. |

## Review rounds

Three rounds, every piece rendered (Cycles, five panels) each round; LOD1s rendered into `previews/lod1/`.

1. **Round 1** (first build): the closed ring with its bar laid across the gap read like a power-button icon (sealed
   door, ward stones, alcove), so the bar is now a short clasp *across* the gap, outside the ring. Two script glyphs
   read as an "8" and as a face, so they were replaced. The pillar's spiral channel hid in its groove (now 12 cm wide
   and shallow). The broken pillar's top looked crumpled (now a smooth uneven break). The `wear` colours turned whole
   faces blue and smeared up tall faces, so the edge term was dropped and every mesh is cut at 0.22 / 0.6 m.
   ward_stone_shattered and ward_stone_hero_broken were more than 5 % off (top now sheared at 1.6x the stone's
   scale); the cartouche read like an oval mirror (more and deeper chips).
2. **Round 2**: the breach's rock pile read as stacked balls (now one big noisy mass with three lumps, ledges in
   metres); the open door floated 0.33 m up (now rests on the floor); the frost on the door frame was a stripy band
   (now a smooth wavy patch); the hero broken stone's frost sat under the dais (lifted onto it); the egg needed more
   rings near its top (cosine spacing). The cartouche's grinding marks were too faint (atlas strokes and gouges
   deepened); the broken pillar's top had one spike (removed).
3. **Round 3**: the denser egg profile had lost the ward stones' ring grooves (profile points inside a groove split
   it): fixed in `grooved()`, rings back. All 19 checked again: sizes, glow in the dim panel, frost only where Rune
   was, wear subtle and at the foot. `./run.sh check` re-imports every FBX: sizes, pivots, object names, UVMap,
   `wear`, slots all as listed.


## Polish pass (14 Dec): ancient, not plastic

Review of the first build: the set read like smooth glossy plastic sci-fi (a shiny black egg with neat glowing stripes,
and the closed ring still suggested a power-button icon). Changed, for all 19 pieces and Props' two mended stones:

- **Library `elder_stone`** (`materials/recipes.py`; maps rebuilt, seam check worst 1.11, library render redone):
  smoothness 0.57-0.62 -> **0.25-0.38** (matte to satin; the pearl veils only a little smoother), broad value
  clouds (two value drifts), a dull green age bloom in patches and a paler dried mineral film, fine pitting (thin
  scattered 3-7 mm pits, thicker in patches, plus pin-pricks) that dulls the shine, a gentle hand-finished undulation
  in the height. Base colours stay on the look doc's #1E2622 / #6E8A86.
- **Atlas `elder_detail`**: `glow` is softer and alive: it fades toward the channel's lips (light sitting in the
  bottom of the groove), swells and ebbs along the channel (about 0.35-0.95 of full), whiter where strong and bluer
  where weak; smoothness 0.85 -> 0.5; base colour dimmer. Dead `channel` smoothness 0.55 -> 0.34.
- **Channels carved, not drawn**: every lathed channel (floor rings, dais, well lip, frame, door rings, ward stones)
  has worn 45 deg chamfered lips (`shapes.hgroove`, `grooved(bev=)`) whose edges wander a few mm with noise as they go
  round; relief channels (arch, alcove, panel field, seals) get an irregular chamfered mouth (`relief(bevel=)`); the
  pillar's spiral channel has uneven chamfers along both lips and is a little deeper. Inlaid strokes that can't be
  cut (the script, the seal on the ward stones) lie in a dark carved bed (`channel` cell) wider than the light.
- **Ward stones reshaped** (same 1.15 x 1.83 m bounds and pivot): from an egg to a worked standing stone (see the
  table above), chips knocked out of the foot rim, shoulder and body (`pieces._chips`); the dais rim and the well lip
  are chipped too. Props' `ward_stone_mended` / `ward_stone_hero_mended` call the same `pieces.ward_body()`.
- **The closed ring redesigned** (`shapes.seal_arcs`): the gap is at the **bottom**, sealed by a **keystone** (a wedge
  of the ring, broader than the ring, set off from its ends by hairlines), and a thin concentric **brow arc** rides
  over the top. Only rings and arcs; no gap at the top and no bar into the centre, so it no longer reads as a power
  button (it is still "a ring with one gap sealed by a short bar"). Same sign on doors, arch, alcove and stones.
- Three rounds of renders (all pieces, five panels including the dim cold-light one): 1. material and glow; the first
  new shape had a pointed conical cap, and the broken stone's deeper grooves read as barrel hoops; 2. turned bead and
  spherical crown, shallower grooves, wider brow arc, more glow variation; pits read as speckle up close and the bead
  as a lid; 3. fewer and softer pits, a flatter bead. `./run.sh check` passes (sizes, pivots, names, UVMap, `wear`,
  slots). Arch and alcove are now just over 2k triangles, so they have LOD1s too.

## Anything off

- (Polish pass) The broken stones' halves still read a little like barrel staves from the side (dead grooves on a
  flat-sheared drum); the intact stones' shoulder bead can read as a lid close up. From the game camera both read as
  carved stone.
- (Polish pass) The ward-light is still the brightest thing in the daylight previews (strength 5); in the Breach's own
  dim light it reads right. Tune Emission strength in Unity; the variation along the channels is in the map.
- (Polish pass) Polish "where hands and feet wore it" can't live in a tiling map: use the Mask's curvature (B) and the
  `wear` dust (B) in the Breach shader to raise smoothness a little on worn edges and the floor's walking line.
- (Polish pass) The pillar shows faint horizontal banding in flat light (its twisting grid's triangulation); a normal
  bake would hide it.

- The pearl sheen is only the library map's colour and (now low) smoothness: add a faint fresnel rim in the Breach
  shader, kept subtle so the stone stays matte.
- Edge wear is left to the library Mask's curvature (B), not the `wear` colours.
- Ward-light is a steady Emission; the flicker on the cracked stone, the dimming near broken stones, and the frost's
  shimmer are for Unity (separate `elder_glow` / `elder_frost` slots make that easy).
- elder_arch's outline has short straight flanks below 1 m (the ring's foot would otherwise be a point); its old
  0.47 m sill ring is gone.
- warden_alcove: the closed ring moved from floating in front of the niche to the niche's back wall; the mask is a
  smooth eyeless oval (no face, per the brief).
- elder_pillar_broken was redesigned: the fallen drum no longer passes through the stump; its break still has one
  tall tooth, which reads fine from the game camera.
- dark_well: the water sits only 6 cm above the floor inside the parapet (pieces can't go below 0 with this pivot); a
  separate shaft piece or a dark decal would sell depth.
- ward_stone_shattered is 3–4 % smaller than before in plan (halves lean less).
- `scraped_b` atlas cell is spare (a second cartouche variant).
- A reference picture of the Breach (how much sheen, how bright the ward-light, how much frost) would have helped,
  and one of the Warden's mask.

