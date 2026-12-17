Scope: Skarn

# Skarn longship (D12) - concept sheets for Claude Code (NOTES)

Status: Draft concept sheets, not approved, not a model. Made 2026-12-14 by Graphic Design (Blender Track D, approved by Anthony 12/14, relayed by Wesley). Nothing is posted or sent. Concept reference only; nothing was copied to Assets.

## Sheets (each 2048 x 2048 PNG)
- `skarn-longship-01-views-and-plans.png`: front and rear 3/4, side elevation, bow-on elevation, deck top view, plus drawn profile, deck plan, midship section and rig to build to
- `skarn-longship-02-kit-parts.png`: parts: prow stem, plain stern post, 2 m rail section, shields, oars and oar port, mast, sail, interior with thwarts, and the rig drawing
- `skarn-longship-03-details-and-specs.png`: details (clinker planks, prow scroll, shields), midship section, palette with hexes, triangle budget, pivots, guardrails, deck plan

How to read a sheet: captions sit under each picture (labels never on objects); red dimension lines are metres and are design targets (AI-painted proportions are approximate, so build to the numbers and to the tiles marked "to build to", not to pixel ratios); the green dot on a kit tile is the pivot. No object carries text, a rune-like mark or a logo. 1024 px painted views are in _src/ (box only), with compose.py, which builds the sheets.

## Source and look
- Based on /workspace/crpg/concepts/skarn/skarn-longship-01.png (Skarn concept NOTES item 13, Scope: Skarn): clinker-built hull, square rust-red sail, knot-scroll prow (no dragon head), round shields along the rail, plain tapered stern post.
- Owner fix 12/14: shields are plain round shields: flat discs of painted boards in one solid colour (rust-red or ochre) with only plank seams and ONE iron dome boss. No rim band, no painted rings or bands, no emblem. The prow scroll is one open spiral with a free end (no ring). The bow-on view has no knot ornament on the stem.
- Style: semi-realistic painterly per /workspace/crpg/docs/art-direction.md; reuses the Skarn open spiral and plait band motifs (see /workspace/crpg/blender-concepts/skarn-artifacts-and-wayside-stones/NOTES.md).

## Dimensions (metres, design targets)

| Part | Size |
|---|---|
| Overall length | 18.0 (keel about 14.5 straight) |
| Beam (widest, at the rail) | 4.2 |
| Depth, keel to rail amidships | 1.6; waterline 0.7 above the keel |
| Prow stem top above keel | 3.4 |
| Stern post top above keel | 2.8 |
| Mast, above keel | 8.0, stepped 8.0 m from the bow end (just forward of amidships) |
| Yard / sail | yard 6.8 long; sail 6.0 wide x 5.0 high, 7 vertical panels, plain |
| Strakes | 9 per side, clinker, lap 0.03, iron rivets about every 0.12 |
| Shields | 12 per side, 0.8 diameter, 0.025 thick, spaced 1.0 m, centred 0.35 below the rail |
| Oars | 8 per side, 3.8 long, blade 0.18 wide; oar ports every 1.6 m with a leather collar |
| Thwarts | 10, every 1.5 m, 0.95 above the keel |
| Steering oar | starboard quarter on a pivot block, 3.2 long |

## Shields (owner fix 12/14)

- Plain round shield: a flat disc of vertical painted planks (plank seams only), one colour per shield (rust-red #8B4A2A or ochre #B8923E), and one small plain iron dome boss at the centre (about 0.14 across, 0.05 high), nothing else.
- No rim band, no painted ring, no stripe, no concentric line, no emblem. The very thin darker edge in the painted references is just the plank edge: model it flush, in the same material as the boards, not as a separate ring.
- Same plain shield pieces are the 24 rail shields; hang them on iron hooks (not rings) outside the rail.

## Materials and colour hexes (base colours)

| Material | Hex |
|---|---|
| oak planks, tarred | #4A3A2C |
| oak, weathered grey | #6A5E50 |
| wool sail, rust-red | #8A3A2A |
| shield ochre | #B8923E |
| shield rust-red | #8B4A2A |
| iron rivets and boss | #4A4440 |
| rope, tarred hemp | #6A5A3A |
| bronze fitting, patina | #7A6638 |
| moss stain | #5E6B3E |
| floorboard pale oak | #8A6E4A |

## Part breakdown and triangle budget (LOD0)

| Piece | Triangles |
|---|---|
| K1 hull (keel, 9 strakes per side, ribs, thwarts) | 6000-12000 |
| K2 prow stem with open scroll | 1200-2800 |
| K3 stern post | 500-1200 |
| K4 rail section, 2 m, instanced | 600-1500 |
| K5 shield, plain disc with boss | 100-250 each, 24 total |
| K6 oar | 150-300 each, 16 total |
| K7 mast with step and yard | 400-1000 |
| K8 sail with rope | 800-1500 |
| K9 steering oar and pivot | 300-700 |
- Whole ship under 28000 triangles. 1K maps at about 512 px per metre; one trim sheet for planks plus a cloth sheet for the sail.

## Pivots and orientation (proposal)

- 1 Blender unit = 1 m; Z up; hull length along X with the bow toward -X, port at +Y. Not a 2 m grid kit: one hull plus parts; rail sections repeat every 2.0 m.
- Hull pivot: centre of the keel at midship, Z = 0 at the keel bottom, waterline Z = 0.7. Prow and stern pivots where the post meets the keel line. Mast pivot: base of the step. Sail pivot: top centre on the yard. Oar pivot at the oar port, blade aft. Shields and oars are separate meshes so they can be toggled.

## LODs and colliders (Claude Code to build)

- Build LODs for every mesh over about 1k triangles: LOD0 at the budget below, LOD1 at about 50 percent of LOD0 triangles, LOD2 at about 20 to 25 percent (silhouette only: drop carving relief, small parts and rivets; merge strakes or planks into flat bands). Rough Unity LOD Group screen heights: LOD0 above 30 percent, LOD1 10 to 30 percent, LOD2 3 to 10 percent, culled below 3 percent. Pieces under 1k triangles need LOD0 only.
- Colliders: simple only. Use a box collider or a low-poly convex collider (about 12 to 32 triangles, separate mesh named <piece>_col, no render material). No mesh colliders, no colliders on small decoration, trim or carved detail, and no collider across a doorway or other opening.
- Hull: one convex collider (about 24 triangles, a hull-shaped block under the rail) or three boxes along the length; rail, shields, oars, thwarts, rope and the prow scroll get no collider.
- Mast: one box or capsule collider if it must block; sail and yard none.
- Whole-ship LOD2: single hull shell with the stem, stern and a flat sail plane, shields as one painted band texture, no oars, about 600 to 900 triangles.

## Guardrails (all of them apply)
- W17: no concentric rings (spirals stay open, never ring-like), no seamless dark stone, no blue-white light, no violet, no glow (no glow meshes, halo planes or baked bloom sprites), no gore.
- No emissive on any model; warm colours are painted base colour only; any glow is a later Unity VFX. Never blue-white or violet.
- No amethyst, no blue-white diamond. No torcs or penannular brooches (they read as near-closed rings).
- No text, letters, numbers, writing-like runes or logos on any object. Skarn open spirals, the open triskele and plait or twist bands are the only carved marks; nothing may read as a letter, number or rune.
- Rating: Teen (no blood, wounds, gore, nudity; no bones on display). Original designs only; do not copy Owlcat, Paizo, other games or any artist.
- Art bar: Owlcat Pathfinder minimum per /workspace/crpg/docs/art-direction.md: hand-painted value shifts, edge wear lighter, crevices darker, no Voronoi crazy-paving, no hard black ink cracks, no visible tiling, no closed oval or nested-arch shapes inside textures. Embed PNG (not JPEG) normals in GLB; backface culling on; no coplanar overlaps or floating parts; no absolute paths in FBX.
- Never write to C:\Users\antho\CRPG\Assets; concept reference only, nothing was copied to Assets.

## Flags and open questions
- Shield look changed 12/14: the old painted references had a rim band, so the sheets were redrawn with plain painted boards and an iron boss; old versions are in _src and _old (v1).
- The painted shield edge still shows a very thin dark plank edge at small size; model it flush, not as a ring.
- Hull proportions are from the painted concept (about 4.3:1 length to beam), not a historic plan; the rail drawings and profile numbers are the sizes to use. The midship section tile does not draw the strakes.
- Prow scroll is one open spiral of about 1.5 turns with a free end; the carved plait band on the stem is open. No dragon head. The stern post is plain.
- Sail is plain (no emblem); furled and unfurled variants and animation are a later rig task.

## Laptop copy

C:\Users\antho\CRPG\docs\art\concepts\skarn\blender\skarn-longship\ (copied from /workspace/crpg/blender-concepts/skarn-longship/, SHA-256 checked file by file)
