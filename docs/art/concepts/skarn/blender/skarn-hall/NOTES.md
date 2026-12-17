Scope: Skarn

# Skarn hall (D11) - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Made 2026-12-14 by Graphic Design (Blender Track D, approved by Anthony 12/14, relayed by Wesley). Nothing is posted or sent. Concept reference only; nothing was copied to Assets.

## Sheets (each 2048 x 2048 PNG)
- `skarn-hall-01-views-and-plan.png`: whole hall front and rear 3/4, gable and long-side elevations, roof top view, and drawn floor plan, cross-section, gable elevation and long section to build to
- `skarn-hall-02-kit-pieces.png`: modular kit: stone footing, plain wall bay, window bay, door bay, corner post, roof bay, ridge bay with a shut smoke hatch, gable end piece, and the long wall assembled on the 2 m grid
- `skarn-hall-03-interior-detail-specs.png`: interior with end wall cut away, gable beam, door, roof build-up and hearth-post-bench details, palette with hexes, triangle budget, grid and pivots, guardrails

How to read a sheet: captions sit under each picture (labels never on objects); red dimension lines are metres and are design targets (AI-painted proportions are approximate, so build to the numbers and to the tiles marked "to build to", not to pixel ratios); the green dot on a kit tile is the pivot. No object carries text, a rune-like mark or a logo. 1024 px painted views are in _src/ (box only, upscaled with Lanczos in _src/up/), with compose.py, which builds the sheets.

## Source and look
- Based on /workspace/crpg/concepts/skarn/skarn-hall-01.png (Skarn concept NOTES item 14, Scope: Skarn) and its notes: a steep turf-and-shingle roof, crossed carved gable beams and a stone footing. Changes for the modelling set: the concept's glowing blue smoke hole is replaced by a plain shut wooden smoke hatch on the ridge (no glow, no blue light); the hall is drawn longer (about 2.3 : 1) as the concept NOTES suggested; snow is left off the geometry (a texture overlay later); the beam carvings are open plait bands only.
- Style: semi-realistic painterly per /workspace/crpg/docs/art-direction.md. Reuses the approved Skarn plait band motif (see /workspace/crpg/blender-concepts/skarn-artifacts-and-wayside-stones/NOTES.md).

## Dimensions (metres, design targets)

| Part | Size |
|---|---|
| Footprint (walls) | 14.0 long x 6.0 wide (7 x 3 cells of 2 m) |
| Roof with eaves | 14.6 long x 7.2 wide (0.6 m eave overhang each side, about 0.3 m at the gables) |
| Stone footing | 0.5 high x 0.6 deep; floor at Z = 0.5 |
| Wall height | 2.5 from ground to wall plate (footing 0.5 + planks 2.0) |
| Ridge height | 6.0 from ground (roof about 45 degrees, turf cap about 0.35 thick) |
| Door (gable end) | 1.2 wide x 2.0 high in a 2.0 m door bay |
| Windows (long walls) | 0.5 x 0.4, sill at 1.7 m, in bays S2 and S5 on each long side |
| Smoke hatch | 1.6 x 0.8 curb with a 0.8 x 0.6 plank lid, on the ridge over the hearth |
| Hearth pit | 4.0 x 1.0, stone-lined, cold ash |
| Roof-support posts | 0.25 x 0.25 at 2 m spacing, two rows 2.4 m apart (6 pairs) |
| Benches | 1.2 deep, 0.5 high along both long walls from x = 1.5 to 12.5 |
| High seat | 0.8 x 0.8 at the far end, plain with an open plait band only |

## Materials and colour hexes (base colours)

| Material | Hex |
|---|---|
| weathered oak planks | #4A3A2C |
| aged oak, lighter wear | #6E5438 |
| granite footing | #7C766A |
| moss | #5E6B3E |
| turf and peat | #4A3A28 |
| wood shingle | #5A4A38 |
| rust iron strap | #8B4A2A |
| dry earth floor | #78604A |
| ash and stone hearth | #6E6A62 |
| plait band, carved oak | #5A4630 |

## Modular kit breakdown (2 m grid)

| Piece | Module | Triangle budget (LOD0) |
|---|---|---|
| K1 stone footing | 2.0 x 0.6 x 0.5 | 300-800 |
| K2 wall bay, plain | 2.0 x 0.3 x 2.5 (includes its footing) | 500-1200 |
| K3 wall bay, window | 2.0 x 0.3 x 2.5 | 700-1500 |
| K4 door bay | 2.0 x 0.3 x 2.5, door 1.2 x 2.0 | 800-1800 |
| K5 corner post joint | 0.6 x 0.6 x 2.5 | 200-500 |
| K6 roof bay | 2.0 long, 7.2 span, 3.5 rise | 800-2000 |
| K7 ridge bay with shut hatch | 2.0 long, same span | 600-1500 |
| K8 gable end with crossed beams | 7.2 x 0.3 x 6.0 | 1500-3500 |
| Interior set (benches, posts, hearth curb, high seat) | on the 2 m grid | 3000-6000 total |
- Whole hall assembled: under 20000 triangles; LOD1 at about 50 percent for any piece over 2k. Textures: one 1K trim sheet plus tiling plank, shingle and turf at 512 px per metre.
- Layout from the kit: long wall = S1 plain, S2 window, S3 plain, S4 plain, S5 window, S6 plain, S7 plain (7 bays); gable end = K4 door bay + K8; 6 roof bays K6 with K7 replacing the middle one (bay 4).

## Grid and pivots (proposal)

- Grid 2 m; 1 Blender unit = 1 m; Z up; exports Y up. Footing bottom at Z = 0, floor at Z = 0.5.
- Wall bay (K1-K4): pivot at bottom centre of the bay, outer face toward -Y. K5 corner post: bottom centre of the post. K6 and K7 roof bays: pivot at the module centre on the wall-plate plane (Z = 2.5), ridge along +X. K8 gable: bottom centre of the end wall.
- The hall's own pivot: centre of the footprint at Z = 0, door end toward -X.

## Fix 12/14: no blue-white light (owner)

- The source concept (skarn-hall-01.png) showed a glowing ice-blue smoke hole. That blue-white light belongs only to the Elder Age, so this set shows a shut plain wooden hatch lid; there is no light, no glow and no blue anywhere on the hall.
- Re-check done 2026-12-14 on every painted view in _src/ with a pixel test (bright pixels with blue dominant, and violet pixels): 0.000 percent in all 18 views. The interior and roof-layer views were regenerated to remove small snow-like white patches (v1 in _old/). Hearth is cold grey ash; no embers, no fire light.
- Snow, if wanted, is a warm-white texture overlay later, never an emissive or blue-tinted layer.

## LODs and colliders (Claude Code to build)

- Build LODs for every mesh over about 1k triangles: LOD0 at the budget below, LOD1 at about 50 percent of LOD0 triangles, LOD2 at about 20 to 25 percent (silhouette only: drop carving relief, small parts and rivets; merge strakes or planks into flat bands). Rough Unity LOD Group screen heights: LOD0 above 30 percent, LOD1 10 to 30 percent, LOD2 3 to 10 percent, culled below 3 percent. Pieces under 1k triangles need LOD0 only.
- Colliders: simple only. Use a box collider or a low-poly convex collider (about 12 to 32 triangles, separate mesh named <piece>_col, no render material). No mesh colliders, no colliders on small decoration, trim or carved detail, and no collider across a doorway or other opening.
- Hall: K2-K4 wall and door bays get one box collider each (door bay: two post boxes and a lintel box, nothing across the 1.2 x 2.0 m opening); K1 footing one box; K5 corner post one box; K6 and K7 roof bays no collider; K8 gable none.
- Interior: posts one box each, benches one box each, hearth curb four boxes, high seat one box; the floor is a single plane.
- Whole hall LOD2: footprint block with roof and the gable beam silhouette; walls 12 to 20 triangles per bay.

## Guardrails (all of them apply)
- W17: no concentric rings (spirals stay open, never ring-like), no seamless dark stone, no blue-white light, no violet, no glow (no glow meshes, halo planes or baked bloom sprites), no gore.
- No emissive on any model; warm colours are painted base colour only; any glow is a later Unity VFX. Never blue-white or violet.
- No amethyst, no blue-white diamond. No torcs or penannular brooches (they read as near-closed rings).
- No text, letters, numbers, writing-like runes or logos on any object. Skarn open spirals, the open triskele and plait or twist bands are the only carved marks; nothing may read as a letter, number or rune.
- Rating: Teen (no blood, wounds, gore, nudity; no bones on display). Original designs only; do not copy Owlcat, Paizo, other games or any artist.
- Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no Voronoi crazy-paving, no hard black ink cracks, no visible tiling, no closed oval or nested-arch shapes inside textures. Embed PNG (not JPEG) normals in GLB; backface culling on; no coplanar overlaps or floating parts; no absolute paths in FBX.
- Never write to C:\Users\antho\CRPG\Assets; concept reference only, nothing was copied to Assets.

## Flags and open questions
- The concept sheet (skarn-hall-01.png) had a glowing blue smoke hole. This set shows a shut plain hatch instead, per the no glow and no blue-white light rules.
- The window shutters and interior posts were AI-painted; dimensions come from the numbers above, not pixel ratios. Painted views show slightly different proportions between tiles; build to the drawn tiles marked 'to build to'.
- The door is in the gable end only; no side door is drawn. Ask Anthony if the hall needs a second door.
- Eave overhang and the roof pitch (about 45 degrees) are assumptions; the painted rear and front views differ slightly in pitch.

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\skarn\blender\skarn-hall\ (copied from /workspace/crpg/blender-concepts/skarn-hall/, SHA-256 checked file by file)
